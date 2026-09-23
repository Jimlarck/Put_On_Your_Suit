using System;
using System.Collections.Generic;
using HarmonyLib;

namespace PutOnYourSuit.Patches
{
    [HarmonyPatch(
        typeof(Interaction),
        nameof(Interaction.ApplyEffects),
        new Type[] { typeof(List<string>), typeof(bool) })]
    internal static class InteractionEffectsPatch
    {
        private static bool Prefix(Interaction __instance, bool isCancelIa)
        {
            if (isCancelIa || __instance == null)
            {
                return true;
            }

            if (__instance.strName == ModIds.PrepareCompletion)
            {
                return EvaPrep.Start(__instance.objUs, __instance.objThem);
            }

            if (__instance.strName == ModIds.InstallComponentCompletion)
            {
                EvaPrep.Install(__instance.objUs, __instance.objThem);
                return false;
            }

            if (__instance.strName == ModIds.ReadyCheck)
            {
                EvaPrep.Check(__instance.objUs);
                return false;
            }

            return true;
        }
    }
}
