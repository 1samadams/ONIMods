<#
.SYNOPSIS
  Assembles a mod's Steam Workshop upload kit in publish/<Mod>/, rebuilding the
  mod first only if its source has changed since the last build.

.DESCRIPTION
  Repeatable path from source to "ready to upload". The upload itself stays
  manual. Per mod, settings come from <Mod>/workshop/publish.json and art from
  <Mod>/workshop/source/.

  1. Rebuilds the mod, with its documented configuration, if dist/<Mod>/ is
     missing or older than anything under <Mod>/src or <Mod>/mod (or the shared
     Directory.Build.props). Otherwise the existing build is reused. The build
     stages the package into <Mod>/dist/<Mod>/.
  2. Copies that package to publish/<Mod>/<Mod>/, leaving out loose top-level
     images. They are not mod content, and Steam takes the preview separately.
  3. Checks the package against what the game's loader requires (repo
     CLAUDE.md, "Packaging"). Any failure stops the script and builds no kit.
  4. Adds the Steam preview, gallery images, description, change notes, the
     Workshop tags to tick, and an UPLOAD.txt checklist.

  With -All, does that for every mod marked for upload whose source has changed
  since its last release tag (<Mod>-v<version>), and skips the rest.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\package.ps1 MatureTrees
  powershell -ExecutionPolicy Bypass -File tools\package.ps1 Lumen -Rebuild
  powershell -ExecutionPolicy Bypass -File tools\package.ps1 -All
#>
[CmdletBinding(DefaultParameterSetName = 'One')]
param(
    [Parameter(ParameterSetName = 'One', Mandatory = $true, Position = 0)][string]$Mod,
    [Parameter(ParameterSetName = 'All', Mandatory = $true)][switch]$All,
    [switch]$Rebuild
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

# Folders whose source counts as "the mod" for change detection.
function Get-SourcePaths([string]$name) { @("$name/src", "$name/mod", "$name/workshop") }

# ---- -All: one child run per mod that changed since its last release --------
if ($All) {
    $results = @()
    foreach ($settings in Get-ChildItem $repo -Directory | ForEach-Object { Join-Path $_.FullName 'workshop\publish.json' } | Where-Object { Test-Path $_ }) {
        $name = Split-Path (Split-Path (Split-Path $settings -Parent) -Parent) -Leaf
        $c = Get-Content $settings -Raw | ConvertFrom-Json
        if (-not $c.upload) { $results += "SKIP   $name (not for upload)"; continue }
        Push-Location $repo
        try {
            $lastTag = git tag --list "$name-v*" --sort=-v:refname | Select-Object -First 1
            $changed = $true
            if ($lastTag) {
                git diff --quiet $lastTag HEAD -- (Get-SourcePaths $name)
                $changed = ($LASTEXITCODE -ne 0) -or [bool](git status --porcelain -- (Get-SourcePaths $name))
            }
        } finally { Pop-Location }
        if (-not $changed) { $results += "SKIP   $name (unchanged since $lastTag)"; continue }
        Write-Host ""
        Write-Host "======== $name ========" -ForegroundColor Cyan
        $childArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $PSCommandPath, $name)
        if ($Rebuild) { $childArgs += '-Rebuild' }
        & powershell @childArgs
        $since = if ($lastTag) { "since $lastTag" } else { 'never released' }
        $results += if ($LASTEXITCODE -eq 0) { "KIT    $name ($since)" } else { "FAILED $name ($since)" }
    }
    Write-Host ""
    $results | ForEach-Object { Write-Host $_ }
    if ($results -match '^FAILED') { exit 1 }
    exit 0
}

$modDir = Join-Path $repo $Mod
$settingsFile = Join-Path $modDir 'workshop\publish.json'
if (-not (Test-Path $settingsFile)) { throw "No $settingsFile. Is '$Mod' a mod folder in this repo?" }
$cfg = Get-Content $settingsFile -Raw | ConvertFrom-Json

$errors = New-Object System.Collections.Generic.List[string]
$warnings = New-Object System.Collections.Generic.List[string]
function Read-YamlValue([string]$file, [string]$key) {
    $line = Get-Content $file | Where-Object { $_ -match "^\s*$key\s*:" } | Select-Object -First 1
    if (-not $line) { return $null }
    $v = ($line -replace "^\s*$key\s*:\s*", '').Trim()
    if ($v.Length -ge 2 -and $v[0] -eq '"' -and $v[-1] -eq '"') { $v = $v.Substring(1, $v.Length - 2) }
    return $v
}

# ---- 1. Build, if anything changed --------------------------------------------
$project = Join-Path $modDir $cfg.project
$dist = Join-Path $modDir "dist\$Mod"
$builtDll = Join-Path $dist ([IO.Path]::GetFileNameWithoutExtension($project) + '.dll')

$reason = $null
if ($Rebuild) { $reason = 'forced with -Rebuild' }
elseif (-not (Test-Path $builtDll)) { $reason = 'no build in dist yet' }
else {
    $builtAt = (Get-Item $builtDll).LastWriteTimeUtc
    $inputs = @(Get-ChildItem (Join-Path $modDir 'src'), (Join-Path $modDir 'mod') -Recurse -File |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
    $inputs += Get-Item (Join-Path $repo 'Directory.Build.props')
    $newer = $inputs | Where-Object { $_.LastWriteTimeUtc -gt $builtAt } | Select-Object -First 1
    if ($newer) { $reason = "$($newer.FullName.Substring($repo.Length + 1)) changed since the last build" }
    else {
        foreach ($meta in 'mod.yaml', 'mod_info.yaml') {
            $a = Join-Path $modDir "mod\$meta"; $b = Join-Path $dist $meta
            if (-not (Test-Path $b) -or (Get-Content $a -Raw) -ne (Get-Content $b -Raw)) { $reason = "dist's $meta differs from mod\$meta"; break }
        }
    }
}

if ($reason) {
    Write-Host "Building $Mod ($($cfg.configuration)): $reason" -ForegroundColor Cyan
    Push-Location $repo   # NuGet sources are repo-scoped (NuGet.config here).
    try {
        & dotnet build $project -c $cfg.configuration -nologo -v minimal
        if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE); no kit produced." }
    } finally { Pop-Location }
}
else { Write-Host "$Mod is up to date; reusing the build in dist." -ForegroundColor Cyan }

# ---- 2. Kit folder ----------------------------------------------------------
$kit = Join-Path $repo "publish\$Mod"
if (Test-Path $kit) { Remove-Item $kit -Recurse -Force }   # build output only, rebuilt below
$content = Join-Path $kit $Mod
New-Item -ItemType Directory -Force $content | Out-Null

$imageExt = '.png', '.jpg', '.jpeg', '.gif'
foreach ($item in Get-ChildItem $dist -Force) {
    if (-not $item.PSIsContainer -and $imageExt -contains $item.Extension.ToLower()) {
        $warnings.Add("Left out of the package: $($item.Name) (a loose image in dist; set the Steam preview separately).")
        continue
    }
    Copy-Item $item.FullName -Destination $content -Recurse -Force
}

# ---- 3. Check the package ----------------------------------------------------
$modYaml = Join-Path $content 'mod.yaml'
$infoYaml = Join-Path $content 'mod_info.yaml'
foreach ($f in $modYaml, $infoYaml) { if (-not (Test-Path $f)) { $errors.Add("Missing $(Split-Path $f -Leaf) in the package.") } }

# The loader counts only top-level *.dll / *.po and these directories.
$contentDirs = 'strings', 'codex', 'elements', 'templates', 'worldgen', 'buildingfacades', 'anim'
$dlls = @(Get-ChildItem $content -Filter *.dll -File)
$counted = $dlls.Count + @(Get-ChildItem $content -Filter *.po -File).Count +
    @(Get-ChildItem $content -Directory | Where-Object { $contentDirs -contains $_.Name }).Count
if ($counted -eq 0) { $errors.Add('Nothing at the top level counts as content: the game would say "No compatible mod found".') }

$expectedDll = [IO.Path]::GetFileNameWithoutExtension($project) + '.dll'
if ($dlls.Count -gt 0 -and -not ($dlls | Where-Object Name -eq $expectedDll)) { $errors.Add("Expected $expectedDll at the top level of the package.") }
$extra = @($dlls | Where-Object Name -ne $expectedDll | ForEach-Object Name)
if ($extra.Count -gt 0) { $errors.Add("Unexpected DLLs in the package: $($extra -join ', '). An unmerged dependency? (ONI does not load sibling assemblies.)") }

# PLib must be merged in, not shipped beside the mod.
$csproj = Get-Content $project -Raw
$mainDll = Join-Path $content $expectedDll
if ($csproj -match 'PackageReference\s+Include="PLib"' -and (Test-Path $mainDll)) {
    $text = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($mainDll))
    if ($text -notmatch 'PeterHan\.PLib\.Options') { $errors.Add("$expectedDll references PLib but PLib is not merged into it (ILRepack did not run?).") }
}

$staticID = $null; $title = $null; $description = $null; $version = $null
if (Test-Path $modYaml) {
    $staticID = Read-YamlValue $modYaml 'staticID'
    $title = Read-YamlValue $modYaml 'title'
    $description = Read-YamlValue $modYaml 'description'
    if ($staticID -ne $cfg.staticID) {
        $errors.Add("staticID is '$staticID' but publish.json pins '$($cfg.staticID)'. Never change a published mod's staticID.")
    }
}
if (Test-Path $infoYaml) {
    if ((Read-YamlValue $infoYaml 'APIVersion') -ne '2') { $errors.Add('mod_info.yaml: APIVersion must be 2.') }
    if (-not (Read-YamlValue $infoYaml 'minimumSupportedBuild')) { $warnings.Add('mod_info.yaml has no minimumSupportedBuild.') }
    $version = Read-YamlValue $infoYaml 'version'
    if (-not $version) { $errors.Add('mod_info.yaml has no version. Every mod carries one (MAJOR.MINOR.PATCH).') }
    elseif ($version -notmatch '^\d+\.\d+\.\d+$') { $errors.Add("mod_info.yaml version '$version' is not MAJOR.MINOR.PATCH.") }
}

# The package must come from committed source, and a released version is never
# reused: if <Mod>-v<version> is already tagged and the mod's source has
# changed since, the version must be bumped first.
Push-Location $repo
try {
    $dirty = git status --porcelain -- "$Mod/src" "$Mod/mod"
    $commit = (git rev-parse --short HEAD).Trim()
    if ($version) {
        $releasedTag = "$Mod-v$version"
        git rev-parse -q --verify "refs/tags/$releasedTag" | Out-Null
        if ($LASTEXITCODE -eq 0) {
            git diff --quiet $releasedTag HEAD -- "$Mod/src" "$Mod/mod"
            if ($LASTEXITCODE -ne 0 -or $dirty) {
                $errors.Add("$version was already released (tag $releasedTag) and $Mod has changed since. Bump version in $Mod/mod/mod_info.yaml.")
            }
            else { $warnings.Add("$version is already released (tag $releasedTag) and nothing has changed: this is a re-upload of the same version.") }
        }
    }
} finally { Pop-Location }
if ($dirty) { $warnings.Add("Uncommitted changes under $Mod/src or $Mod/mod: this package does not match a commit.") }
if (-not $cfg.upload) { $warnings.Add("publish.json says this mod is not meant for upload.") }

# ---- 4. Workshop page assets --------------------------------------------
$art = Join-Path $modDir 'workshop\source'
$cover = Get-ChildItem $art -Filter '*Workshop-Cover.jpg' -File -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $cover) { $errors.Add("No *Workshop-Cover.jpg in $art.") }
elseif ($cover.Length -ge 1MB) { $errors.Add("$($cover.Name) is $([int]($cover.Length / 1KB)) KB; Steam previews must be under 1 MB.") }
else { Copy-Item $cover.FullName (Join-Path $kit 'preview.jpg') }

$gallery = @(Get-ChildItem $art -Filter '*Gallery*.jpg' -File -ErrorAction SilentlyContinue)
if ($gallery.Count -gt 0) {
    $galleryDir = New-Item -ItemType Directory -Force (Join-Path $kit 'gallery')
    $gallery | Copy-Item -Destination $galleryDir
}

# Description: workshop/description.txt (BBCode) if present, else mod.yaml's.
$descFile = Join-Path $modDir 'workshop\description.txt'
$descText = if (Test-Path $descFile) { Get-Content $descFile -Raw } else { $description }
if ($descText) {
    if ($descText.Length -gt 8000) { $errors.Add("Description is $($descText.Length) characters; Steam allows 8000.") }
    Set-Content (Join-Path $kit 'description.txt') $descText -Encoding UTF8
}
if ($title -and $title.Length -gt 128) { $errors.Add('Title is over Steam''s 128 characters.') }

if ($cfg.changenote) {
    $noteFile = Join-Path $modDir $cfg.changenote
    if (Test-Path $noteFile) { Copy-Item $noteFile (Join-Path $kit 'changenote.txt') }
    else { $warnings.Add("publish.json names change notes $($cfg.changenote), which does not exist.") }
}

# ---- Verdict ------------------------------------------------------------------
foreach ($w in $warnings) { Write-Host "WARN  $w" -ForegroundColor Yellow }
if ($errors.Count -gt 0) {
    foreach ($e in $errors) { Write-Host "FAIL  $e" -ForegroundColor Red }
    Remove-Item $kit -Recurse -Force
    Write-Host "No kit produced." -ForegroundColor Red
    exit 1
}

$tag = "$Mod-v$version"
$itemLine = if ($cfg.publishedFileId) { "Update existing item https://steamcommunity.com/sharedfiles/filedetails/?id=$($cfg.publishedFileId)" } else { 'New item, or an existing one whose ID is not yet recorded in workshop/publish.json' }
$checklist = @"
$title  --  upload kit
Built from commit $commit$(if ($dirty) { ' PLUS UNCOMMITTED CHANGES' })  ($($cfg.configuration))
staticID  $staticID
version   $version

Steam item: $itemLine

1. Content folder:  $content
   (the folder itself; its top level holds $expectedDll. Never upload $Mod\mod\.)
2. Preview image:   $(Join-Path $kit 'preview.jpg')
3. Title:           $title
4. Description:     description.txt$(if (-not (Test-Path $descFile)) { ' (the short one from mod.yaml; add workshop\description.txt for a BBCode page)' })
5. Change notes:    $(if ($cfg.changenote) { 'changenote.txt (paste the relevant section)' } else { '(none: write one, or add a changenote file to publish.json)' })
6. Workshop tags:   tick $(if ($cfg.tags) { $cfg.tags -join ', ' } else { '(none listed in publish.json)' })
7. Gallery:         add the images in gallery\ on the item page after uploading.
8. After uploading: subscribe, disable the local copy in mods\Local, and check that it loads.
9. Tag the release:  git tag $tag $commit; git push origin $tag
   (the tag is what stops this version number being reused for different code)
"@
Set-Content (Join-Path $kit 'UPLOAD.txt') $checklist -Encoding UTF8

Write-Host ""
Write-Host "Kit ready: $kit" -ForegroundColor Green
Write-Host $checklist
