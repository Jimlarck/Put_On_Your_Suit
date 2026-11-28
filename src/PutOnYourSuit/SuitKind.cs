using System;

namespace PutOnYourSuit
{
    internal sealed class SuitKind
    {
        private const string O2Pocket = "pocket_EVAO2";
        private const string FilterPocket = "pocket_EVACO2";

        internal bool EVA { get; private set; }

        internal bool TakesO2 { get; private set; }

        internal bool TakesFilter { get; private set; }

        internal CondTrigger Battery { get; private set; }

        internal static bool IsSuit(CondOwner item)
        {
            return item != null &&
                (item.HasCond(ModIds.EVASuitCondition) || item.HasCond(ModIds.PSSuitCondition));
        }

        internal static SuitKind Of(CondOwner suit)
        {
            bool eva = suit.HasCond(ModIds.EVASuitCondition);
            string[] pockets = null;
            if (DataHandler.dictCOs.TryGetValue(suit.strCODef, out JsonCondOwner definition))
            {
                pockets = definition.aSlotsWeHave;
            }

            string powerSource = suit.Pwr?.jsonPI?.strPowerSourceCT;
            return new SuitKind
            {
                EVA = eva,
                TakesO2 = pockets == null ? eva : Array.IndexOf(pockets, O2Pocket) >= 0,
                TakesFilter = pockets == null ? eva : Array.IndexOf(pockets, FilterPocket) >= 0,
                Battery = powerSource != null ? DataHandler.GetCondTrigger(powerSource) : null
            };
        }

        internal bool HasUsableO2(CondOwner suit)
        {
            return !TakesO2 || EvaGear.HasUsableO2(suit);
        }

        internal bool HasUsableBattery(CondOwner suit)
        {
            return Battery == null || EvaGear.HasUsableBattery(suit, Battery);
        }
    }
}
