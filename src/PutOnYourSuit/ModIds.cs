namespace PutOnYourSuit
{
    internal static class ModIds
    {
        internal const string PluginGuid = "com.jimlarck.putonyoursuit";
        internal const string PluginName = "Put On Your Suit";
        internal const string PluginVersion = "1.2.6";

        internal const string PrepareOpener = "PutOnYourSuit_PrepareForEVA";
        internal const string PrepareCompletion = "PutOnYourSuit_PrepareForEVAAllow";
        internal const string InstallComponent = "PutOnYourSuit_InstallEVAComponent";
        internal const string InstallComponentCompletion = "PutOnYourSuit_InstallEVAComponentAllow";
        internal const string ReadyCheck = "PutOnYourSuit_ReadyCheck";

        internal const string EVASuitCondition = "IsEVASuit";
        internal const string PSSuitCondition = "IsPSSuit";
        internal const string DamagedCondition = "IsDamaged";
        internal const string SuitTrigger = "PutOnYourSuit_TIsWorkingEVASuit";
        internal const string AnySuitTrigger = "PutOnYourSuit_TIsSuit";
        internal const string HelmetTrigger = "PutOnYourSuit_TIsSuitHelmet";
        internal const string ComponentTrigger = "PutOnYourSuit_TIsEVAComponent";
        internal const string AllGearTrigger = "PutOnYourSuit_TIsEVACandidate";
        internal const string LooseBatteryTrigger = "PutOnYourSuit_TIsLooseEVABattery";
        internal const string LooseBottleTrigger = "PutOnYourSuit_TIsLooseEVABottle";
        internal const string LooseFilterTrigger = "PutOnYourSuit_TIsLooseEVAFilter";
    }
}
