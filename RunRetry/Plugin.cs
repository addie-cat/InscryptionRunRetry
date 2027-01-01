using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace RunRetry
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("cyantist.inscryption.api", BepInDependency.DependencyFlags.HardDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "addiecat.inscryption.runretry";
        public const string PluginName = "Run Retry";
        public const string PluginVersion = "1.0.0";

        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;

            new Harmony(PluginGuid).PatchAll(typeof(Plugin).Assembly);

            Log.LogInfo($"{PluginName} loaded.");
        }
    }
}
