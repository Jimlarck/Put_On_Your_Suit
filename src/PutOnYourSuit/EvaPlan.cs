namespace PutOnYourSuit
{
    internal sealed class EvaPlan
    {
        internal SuitKind Kind { get; set; }

        internal CondOwner Helmet { get; set; }

        internal bool HelmetIsWorn { get; set; }

        internal CondOwner O2ToRemove { get; set; }

        internal CondOwner O2ToInstall { get; set; }

        internal CondOwner BatteryToRemove { get; set; }

        internal CondOwner BatteryToInstall { get; set; }

        internal CondOwner FilterToRemove { get; set; }

        internal CondOwner FilterToInstall { get; set; }

        internal bool MissingFilter { get; set; }

        internal bool MissingO2 { get; set; }

        internal bool MissingBattery { get; set; }
    }
}
