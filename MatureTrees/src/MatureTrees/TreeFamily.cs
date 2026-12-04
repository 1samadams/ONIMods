using UnityEngine;

namespace MatureTrees
{
    public enum TreeFamily
    {
        None,
        Arbor,
        Bonbon,
        Ovagro,
        TowerKelp,
    }

    /// <summary>
    /// The allowlist. Prefab IDs are the game's own constants, read from the
    /// installed Assembly-CSharp (ForestTreeConfig.ID etc.), not remembered.
    ///
    /// These six config classes are every user of PlantBranchGrower.Def,
    /// VineMother.Def, VineBranch.Def, SeaTreeRoot.Def and SeaTreeBranch.Def in
    /// the assembly (enumerated by grep over a full decompile), so the allowlist
    /// covers every native branch-growing tree. A DLC that is not installed
    /// simply never instantiates its prefab; nothing here references DLC content
    /// that might be missing.
    /// </summary>
    public static class TreeFamilies
    {
        public static TreeFamily Of(GameObject go)
        {
            if (go == null)
            {
                return TreeFamily.None;
            }

            KPrefabID id = go.GetComponent<KPrefabID>();
            if (id == null)
            {
                return TreeFamily.None;
            }

            return Of(id.PrefabTag.Name);
        }

        public static TreeFamily Of(string prefabId)
        {
            switch (prefabId)
            {
                case ForestTreeConfig.ID:
                case ForestTreeBranchConfig.ID:
                    return TreeFamily.Arbor;
                case SpaceTreeConfig.ID:
                case SpaceTreeBranchConfig.ID:
                    return TreeFamily.Bonbon;
                case VineMotherConfig.ID:
                case VineBranchConfig.ID:
                    return TreeFamily.Ovagro;
                case SeaTreeRootConfig.ID:
                case SeaTreeBranchConfig.ID:
                    return TreeFamily.TowerKelp;
                default:
                    return TreeFamily.None;
            }
        }

        /// <summary>True for the trunk/root prefab, the thing a paste places.</summary>
        public static bool IsRoot(GameObject go)
        {
            KPrefabID id = go != null ? go.GetComponent<KPrefabID>() : null;
            if (id == null)
            {
                return false;
            }

            string name = id.PrefabTag.Name;
            return name == ForestTreeConfig.ID
                || name == SpaceTreeConfig.ID
                || name == VineMotherConfig.ID
                || name == SeaTreeRootConfig.ID;
        }
    }
}
