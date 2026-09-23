using System;
using System.Collections.Generic;
using HarmonyLib;

namespace PutOnYourSuit.Patches
{
    [HarmonyPatch(
        typeof(Interaction),
        nameof(Interaction.Triggered),
        new Type[]
        {
            typeof(CondOwner),
            typeof(CondOwner),
            typeof(bool),
            typeof(bool),
            typeof(bool),
            typeof(bool),
            typeof(List<string>)
        })]
    internal static class InteractionAvailabilityPatch
    {
        private static bool Prefix(
            Interaction __instance,
            CondOwner objUs,
            CondOwner objThem,
            ref bool __result)
        {
            if (__instance == null || __instance.strName != ModIds.PrepareOpener ||
                !EvaGear.IsReady(objThem, objUs))
            {
                return true;
            }

            __result = false;
            return false;
        }
    }
}
