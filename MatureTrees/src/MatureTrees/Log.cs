using UnityEngine;

namespace MatureTrees
{
    internal static class Log
    {
        // Fully qualified: ONI declares its own global Debug class too.
        public static void Info(string message) => UnityEngine.Debug.Log("[MatureTrees] " + message);

        public static void Warn(string message) => UnityEngine.Debug.LogWarning("[MatureTrees] " + message);

        public static void Warn(GameObject go, string message) => Warn(Describe(go) + " " + message);

        public static void Verbose(GameObject go, string message)
        {
            if (Options.Current.VerboseLogging)
            {
                Info(Describe(go) + " " + message);
            }
        }

        public static string Describe(GameObject go)
        {
            if (go == null)
            {
                return "<null>";
            }

            KPrefabID id = go.GetComponent<KPrefabID>();
            string name = id != null ? id.PrefabTag.Name + "#" + id.InstanceID : go.name;
            return name + " @" + Grid.PosToCell(go);
        }
    }
}
