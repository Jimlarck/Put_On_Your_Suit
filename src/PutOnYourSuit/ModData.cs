using System;
using System.Collections.Generic;
using BepInEx.Logging;

namespace PutOnYourSuit
{
    internal static class ModData
    {
        internal static void Apply(ManualLogSource log)
        {
            if (!HasRequiredData(log))
            {
                return;
            }

            int changed = 0;
            foreach (JsonCondOwner owner in DataHandler.dictCOs.Values)
            {
                if ((HasStartingCondition(owner, ModIds.EVASuitCondition) ||
                     HasStartingCondition(owner, ModIds.PSSuitCondition)) &&
                    !HasStartingCondition(owner, ModIds.DamagedCondition))
                {
                    changed += AddAction(owner, ModIds.PrepareOpener);
                }
            }

            log.LogInfo("Prepare For EVA added to " + changed + " working suit definition(s).");
        }

        private static bool HasRequiredData(ManualLogSource log)
        {
            if (DataHandler.dictCOs == null || DataHandler.dictInteractions == null || DataHandler.dictCTs == null)
            {
                log.LogError("Required game data dictionaries are unavailable.");
                return false;
            }

            if (!DataHandler.dictInteractions.ContainsKey(ModIds.PrepareOpener) ||
                !DataHandler.dictInteractions.ContainsKey(ModIds.PrepareCompletion) ||
                !DataHandler.dictInteractions.ContainsKey(ModIds.InstallComponent) ||
                !DataHandler.dictInteractions.ContainsKey(ModIds.InstallComponentCompletion) ||
                !DataHandler.dictInteractions.ContainsKey(ModIds.ReadyCheck))
            {
                log.LogError("Put On Your Suit interaction records are missing.");
                return false;
            }

            if (!DataHandler.dictCTs.ContainsKey(ModIds.SuitTrigger) ||
                !DataHandler.dictCTs.ContainsKey(ModIds.AnySuitTrigger) ||
                !DataHandler.dictCTs.ContainsKey(ModIds.HelmetTrigger) ||
                !DataHandler.dictCTs.ContainsKey(ModIds.ComponentTrigger) ||
                !DataHandler.dictCTs.ContainsKey(ModIds.AllGearTrigger) ||
                !DataHandler.dictCTs.ContainsKey(ModIds.LooseBatteryTrigger) ||
                !DataHandler.dictCTs.ContainsKey(ModIds.LooseBottleTrigger) ||
                !DataHandler.dictCTs.ContainsKey(ModIds.LooseFilterTrigger))
            {
                log.LogError("Put On Your Suit condition triggers are missing.");
                return false;
            }

            return true;
        }

        private static int AddAction(JsonCondOwner owner, string interactionId)
        {
            List<string> interactions = new List<string>(owner.aInteractions ?? new string[0]);
            if (interactions.Contains(interactionId))
            {
                return 0;
            }

            interactions.Add(interactionId);
            owner.aInteractions = interactions.ToArray();
            return 1;
        }

        private static bool HasStartingCondition(JsonCondOwner owner, string conditionId)
        {
            if (owner == null || owner.aStartingConds == null)
            {
                return false;
            }

            for (int i = 0; i < owner.aStartingConds.Length; i++)
            {
                string entry = owner.aStartingConds[i];
                if (entry == conditionId || entry.StartsWith(conditionId + "=", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
