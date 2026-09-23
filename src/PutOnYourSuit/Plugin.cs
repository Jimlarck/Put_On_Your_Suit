using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace PutOnYourSuit
{
    [BepInPlugin(ModIds.PluginGuid, ModIds.PluginName, ModIds.PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private Harmony harmony;
        private static ConfigEntry<bool> dropBackpack;

        internal static ManualLogSource ModLog { get; private set; }

        internal static bool DropBackpack => dropBackpack != null && dropBackpack.Value;

        private void Awake()
        {
            dropBackpack = Config.Bind(
                "General",
                "dropBackpack",
                false,
                "Drop the packed backpack instead of holding it after EVA preparation.");

            harmony = new Harmony(ModIds.PluginGuid);
            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
            }
            catch (Exception exception)
            {
                try
                {
                    harmony.UnpatchSelf();
                }
                catch (Exception cleanupException)
                {
                    Logger.LogError("Harmony cleanup failed: " + cleanupException);
                }

                harmony = null;
                Logger.LogError(ModIds.PluginName + " disabled because its Harmony patches could not be applied: " + exception);
                return;
            }

            ModLog = Logger;
            DataHandler.LoadComplete += OnDataLoadComplete;

            Logger.LogInfo(ModIds.PluginName + " " + ModIds.PluginVersion + " loaded.");
            if (DataHandler.bLoaded)
            {
                OnDataLoadComplete();
            }
        }

        private void OnDestroy()
        {
            DataHandler.LoadComplete -= OnDataLoadComplete;

            if (harmony != null)
            {
                harmony.UnpatchSelf();
            }

            ModLog = null;
            dropBackpack = null;
        }

        private void OnDataLoadComplete()
        {
            try
            {
                ModData.Apply(Logger);
            }
            catch (Exception exception)
            {
                Logger.LogError("Mod data setup failed: " + exception);
            }
        }
    }
}
