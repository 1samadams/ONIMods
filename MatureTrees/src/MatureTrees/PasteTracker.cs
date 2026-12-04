using System.Collections.Generic;
using TemplateClasses;
using UnityEngine;

namespace MatureTrees
{
    /// <summary>
    /// Knows which trees came from a template paste, for the "pasted trees" mode.
    ///
    /// Attribution chain, all verified against the installed assembly:
    ///   StampTool.Stamp(Vector2)            -- the paste tool, used by both the
    ///                                          debug "Paste Template" button and
    ///                                          the sandbox paste screen
    ///     -> TemplateLoader.Stamp(template)  -- starts an ActiveStamp
    ///        ... phases 1-3, asynchronous (sim callbacks) ...
    ///     -> TemplateLoader.BuildPhase4(template)
    ///        -> TemplateLoader.PlaceOtherEntities  -- plants are otherEntities
    ///
    /// TemplateLoader.Stamp is also called by world generation, story traits and
    /// the impactor landing; those never pass through StampTool.Stamp, so their
    /// templates are never registered here and their trees are never marked.
    ///
    /// Marks are transient (not saved) and expire after <see cref="MarkLifetime"/>
    /// seconds of game time: long enough for an Ovagro or Tower Kelp chain to
    /// finish growing one segment per native 4 s update, short enough that a
    /// branch replaced much later is not treated as part of the initial paste.
    /// </summary>
    public static class PasteTracker
    {
        public const float MarkLifetime = 300f;

        private static bool insideStampTool;
        private static bool insidePastePhase4;
        private static readonly Dictionary<TemplateContainer, int> pendingTemplates =
            new Dictionary<TemplateContainer, int>();

        // KPrefabID.InstanceID -> game time the mark expires.
        private static readonly Dictionary<int, float> marks = new Dictionary<int, float>();

        // InstanceIDs are saved with the colony, so the same ID reappears if the
        // player reloads. Tie every mark to the Game object that created it and
        // drop them all when that changes (load, new game, return to menu).
        private static Game owner;

        public static bool InsidePaste => insidePastePhase4;

        public static void BeginStampTool() => insideStampTool = true;

        public static void EndStampTool() => insideStampTool = false;

        public static void OnTemplateStamp(TemplateContainer template)
        {
            if (!insideStampTool || template == null)
            {
                return;
            }

            pendingTemplates.TryGetValue(template, out int count);
            pendingTemplates[template] = count + 1;
        }

        public static void BeginPhase4(TemplateContainer template)
        {
            insidePastePhase4 = false;
            if (template == null || !pendingTemplates.TryGetValue(template, out int count))
            {
                return;
            }

            if (count <= 1)
            {
                pendingTemplates.Remove(template);
            }
            else
            {
                pendingTemplates[template] = count - 1;
            }

            insidePastePhase4 = true;
        }

        public static void EndPhase4() => insidePastePhase4 = false;

        public static void Mark(GameObject go)
        {
            KPrefabID id = go != null ? go.GetComponent<KPrefabID>() : null;
            if (id == null || GameClock.Instance == null)
            {
                return;
            }

            CheckOwner();
            marks[id.InstanceID] = GameClock.Instance.GetTime() + MarkLifetime;
        }

        public static void Unmark(GameObject go)
        {
            KPrefabID id = go != null ? go.GetComponent<KPrefabID>() : null;
            if (id != null)
            {
                marks.Remove(id.InstanceID);
            }
        }

        public static bool IsMarked(GameObject go)
        {
            if (marks.Count == 0)
            {
                return false;
            }

            CheckOwner();
            KPrefabID id = go != null ? go.GetComponent<KPrefabID>() : null;
            if (id == null || GameClock.Instance == null || !marks.TryGetValue(id.InstanceID, out float expires))
            {
                return false;
            }

            if (GameClock.Instance.GetTime() > expires)
            {
                marks.Remove(id.InstanceID);
                return false;
            }

            return true;
        }

        private static void CheckOwner()
        {
            if (!ReferenceEquals(owner, Game.Instance))
            {
                marks.Clear();
                pendingTemplates.Clear();
                owner = Game.Instance;
            }
        }
    }
}
