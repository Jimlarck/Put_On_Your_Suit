using System;
using System.Collections.Generic;
using Ostranauts.Inventory;

namespace PutOnYourSuit
{
    internal static class SuitSlots
    {
        private const string BackSlot = "back";

        internal static bool Clear(
            CondOwner suit,
            CondOwner helmet,
            CondOwner wearer,
            out CondOwner usedBackpack)
        {
            usedBackpack = null;
            if (suit == null || wearer == null || wearer.compSlots == null || wearer.ship == null)
            {
                Plugin.ModLog?.LogWarning("Prepare For EVA could not resolve the suit, wearer, slots, or ship.");
                return false;
            }

            if (!SuitKind.IsSuit(suit) || !wearer.HasCond("IsHuman"))
            {
                Plugin.ModLog?.LogWarning("Prepare For EVA received invalid interaction roles.");
                return false;
            }

            List<string> requiredSlots = new List<string>();
            HashSet<string> seenSlots = new HashSet<string>(StringComparer.Ordinal);
            AddItemSlots(suit, "shirt_", requiredSlots, seenSlots);
            int suitSlotCount = requiredSlots.Count;
            AddItemSlots(helmet, "head_", requiredSlots, seenSlots);
            if (requiredSlots.Count == 0)
            {
                wearer.LogMessage("Cannot wear " + suit.strNameFriendly + ": it has no compatible body slot.", "Bad", wearer.strID);
                return false;
            }

            List<CondOwner> blockers = FindBlockers(wearer.compSlots, requiredSlots, suitSlotCount, suit, helmet);
            for (int i = 0; i < blockers.Count; i++)
            {
                if (blockers[i].bSlotLocked)
                {
                    wearer.LogMessage("Cannot wear " + suit.strNameFriendly + " while " + blockers[i].strNameFriendly + " is locked in place.", "Bad", wearer.strID);
                    return false;
                }
            }

            CondOwner backpack = FindBackpack(wearer, blockers);
            bool removeBackpack = backpack != null && blockers.Contains(backpack);
            bool backpackChanged = false;
            try
            {
                for (int i = 0; i < blockers.Count; i++)
                {
                    CondOwner blocker = blockers[i];
                    if (blocker == backpack)
                    {
                        continue;
                    }

                    CondOwner removed = wearer.compSlots.UnSlotItem(blocker);
                    if (removed == null)
                    {
                        wearer.LogMessage("Could not remove " + blocker.strNameFriendly + " to wear " + suit.strNameFriendly + ".", "Bad", wearer.strID);
                        return false;
                    }

                    backpackChanged |= PackOrDrop(wearer, backpack, removed);
                }
            }
            finally
            {
                if (backpackChanged && backpack != null && backpack.objContainer != null)
                {
                    backpack.objContainer.Redraw();
                }
            }

            if (removeBackpack)
            {
                CondOwner removedBackpack = wearer.compSlots.UnSlotItem(backpack);
                if (removedBackpack == null)
                {
                    wearer.LogMessage("Could not remove " + backpack.strNameFriendly + " to wear " + suit.strNameFriendly + ".", "Bad", wearer.strID);
                    return false;
                }

                wearer.ship.AddCO(removedBackpack, bTiles: true);
            }

            usedBackpack = backpack;
            return true;
        }

        internal static void FinishBackpack(CondOwner wearer, CondOwner backpack)
        {
            if (wearer == null || backpack == null || backpack.bDestroyed ||
                IsInSlot(wearer, backpack, BackSlot))
            {
                return;
            }

            if (TryWearOnBack(wearer, backpack))
            {
                wearer.LogMessage("You put your backpack back on", "Neutral", wearer.strID);
                return;
            }

            if (!Plugin.DropBackpack && TryHold(wearer, backpack))
            {
                wearer.LogMessage(
                    "You put your clothes inside your backpack and hold onto it",
                    "Neutral",
                    wearer.strID);
                return;
            }

            wearer.LogMessage(
                "You put your clothes inside your backpack and drop it",
                "Neutral",
                wearer.strID);
        }

        internal static bool IsWorn(CondOwner wearer, CondOwner item, string slotMarker)
        {
            if (wearer == null || wearer.compSlots == null || item == null || item.mapSlotEffects == null)
            {
                return false;
            }

            foreach (KeyValuePair<string, JsonSlotEffects> entry in item.mapSlotEffects)
            {
                JsonSlotEffects effect = entry.Value;
                if (effect == null || String.IsNullOrEmpty(effect.strSlotPrimary) ||
                    effect.strSlotPrimary.IndexOf(slotMarker, StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                Slot slot = wearer.compSlots.GetSlot(effect.strSlotPrimary);
                if (slot == null || slot.aCOs == null)
                {
                    return false;
                }

                for (int i = 0; i < slot.aCOs.Length; i++)
                {
                    if (slot.aCOs[i] == item)
                    {
                        return true;
                    }
                }

                return false;
            }

            return false;
        }

        private static void AddItemSlots(
            CondOwner item,
            string slotMarker,
            List<string> requiredSlots,
            HashSet<string> seen)
        {
            if (item == null || item.mapSlotEffects == null)
            {
                return;
            }

            foreach (KeyValuePair<string, JsonSlotEffects> entry in item.mapSlotEffects)
            {
                JsonSlotEffects effect = entry.Value;
                if (effect == null || String.IsNullOrEmpty(effect.strSlotPrimary) ||
                    effect.strSlotPrimary.IndexOf(slotMarker, StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                AddSlot(requiredSlots, seen, effect.strSlotPrimary);
                if (effect.aSlotsSecondary != null)
                {
                    for (int i = 0; i < effect.aSlotsSecondary.Length; i++)
                    {
                        AddSlot(requiredSlots, seen, effect.aSlotsSecondary[i]);
                    }
                }

                return;
            }
        }

        private static void AddSlot(List<string> slots, HashSet<string> seen, string slotName)
        {
            if (!String.IsNullOrEmpty(slotName) && seen.Add(slotName))
            {
                slots.Add(slotName);
            }
        }

        // the CDA suit takes heldL too, so a helmet held there has to move like anything else
        private static List<CondOwner> FindBlockers(
            Slots slots,
            List<string> requiredSlots,
            int suitSlotCount,
            CondOwner suit,
            CondOwner helmet)
        {
            List<CondOwner> blockers = new List<CondOwner>();
            HashSet<CondOwner> seen = new HashSet<CondOwner>();

            for (int i = 0; i < requiredSlots.Count; i++)
            {
                Slot slot = slots.GetSlot(requiredSlots[i]);
                if (slot == null || slot.aCOs == null)
                {
                    continue;
                }

                CondOwner helmetStays = i >= suitSlotCount ? helmet : null;
                for (int itemIndex = 0; itemIndex < slot.aCOs.Length; itemIndex++)
                {
                    CondOwner item = slot.aCOs[itemIndex];
                    if (item != null && item != suit && item != helmetStays && seen.Add(item))
                    {
                        blockers.Add(item);
                    }
                }
            }

            return blockers;
        }

        private static CondOwner FindBackpack(CondOwner wearer, List<CondOwner> blockers)
        {
            for (int i = 0; i < blockers.Count; i++)
            {
                CondOwner item = blockers[i];
                if (item.objContainer != null && item.HasCond("IsBackpack"))
                {
                    return item;
                }
            }

            List<CondOwner> wornItems = wearer.compSlots.GetCOs(
                strSlot: null,
                bAllowLocked: true,
                objCondTrig: null);
            HashSet<CondOwner> seen = new HashSet<CondOwner>();
            CondOwner heldBackpack = null;
            for (int i = 0; i < wornItems.Count; i++)
            {
                CondOwner item = wornItems[i];
                if (item == null || !seen.Add(item) || item.slotNow == null ||
                    item.objContainer == null || !item.HasCond("IsBackpack"))
                {
                    continue;
                }

                if (!item.slotNow.bHoldSlot && item.objCOParent == wearer)
                {
                    return item;
                }

                if (item.slotNow.bHoldSlot && heldBackpack == null)
                {
                    heldBackpack = item;
                }
            }

            return heldBackpack;
        }

        private static bool PackOrDrop(CondOwner wearer, CondOwner backpack, CondOwner item)
        {
            if (backpack != null && TryPack(backpack, item))
            {
                return true;
            }

            DropNearby(wearer, item);
            return false;
        }

        private static bool TryPack(CondOwner backpack, CondOwner item)
        {
            Container container = backpack.objContainer;
            if (container == null)
            {
                LogPackFailure(item, "backpack has no container");
                return false;
            }

            if (container.Locked)
            {
                LogPackFailure(item, "backpack is locked");
                return false;
            }

            if (!container.AllowedCO(item))
            {
                LogPackFailure(item, "backpack does not accept the item");
                return false;
            }

            if (!container.CanAddSimple(item, out PairXY position))
            {
                LogPackFailure(item, "backpack has no free grid space");
                return false;
            }

            if (item.coStackHead != null)
            {
                LogPackFailure(item, "item is part of another stack");
                return false;
            }

            item.RemoveFromCurrentHome();
            container.AddCOSimple(item, position);
            if (item.objCOParent == backpack)
            {
                return true;
            }

            if (item.objCOParent != null || item.ship != null)
            {
                item.RemoveFromCurrentHome();
            }

            LogPackFailure(item, "game did not keep the item in the backpack");
            return false;
        }

        private static bool TryHold(CondOwner wearer, CondOwner backpack)
        {
            if (IsInSlot(wearer, backpack, "heldL") ||
                IsInSlot(wearer, backpack, "heldR"))
            {
                return true;
            }

            Detach(backpack);
            if (TryHoldInSlot(wearer, backpack, "heldL") ||
                TryHoldInSlot(wearer, backpack, "heldR"))
            {
                return true;
            }

            Detach(backpack);
            DropNearby(wearer, backpack);
            return false;
        }

        private static bool TryWearOnBack(CondOwner wearer, CondOwner backpack)
        {
            Slot back = wearer.compSlots.GetSlot(BackSlot);
            if (back == null || back.OpenSpaces(backpack, bAuto: false) < backpack.StackCount)
            {
                return false;
            }

            Detach(backpack);
            if (wearer.compSlots.SlotItem(BackSlot, backpack, bAuto: false) &&
                IsInSlot(wearer, backpack, BackSlot))
            {
                return true;
            }

            Detach(backpack);
            return false;
        }

        private static bool IsInSlot(
            CondOwner wearer,
            CondOwner backpack,
            string slotName)
        {
            Slot slot = wearer.compSlots.GetSlot(slotName);
            return slot != null && backpack.objCOParent != null &&
                backpack.objCOParent.compSlots == slot.compSlots &&
                backpack.slotNow == slot;
        }

        private static bool TryHoldInSlot(
            CondOwner wearer,
            CondOwner backpack,
            string slotName)
        {
            Slot slot = wearer.compSlots.GetSlot(slotName);
            if (slot == null || !slot.bHoldSlot ||
                !wearer.compSlots.SlotItem(slotName, backpack, bAuto: false))
            {
                return false;
            }

            if (IsInSlot(wearer, backpack, slotName))
            {
                return true;
            }

            Detach(backpack);
            return false;
        }

        private static void LogPackFailure(CondOwner item, string reason)
        {
            Plugin.ModLog?.LogDebug(
                "Prepare For EVA could not pack " + item.strNameFriendly + ": " + reason + ".");
        }

        private static void DropNearby(CondOwner wearer, CondOwner item)
        {
            CondOwner overflow = DropOnce(wearer, item, maxDropRange: 2, ignoreZones: false);
            for (int range = 4; overflow != null && range < 10; range += 2)
            {
                overflow = DropOnce(wearer, overflow, range, ignoreZones: true);
            }

            if (overflow != null)
            {
                wearer.ship.AddCO(overflow, bTiles: true);
                Plugin.ModLog?.LogWarning("No nearby fit was found for " + overflow.strNameFriendly + "; it was placed at the wearer position.");
            }
        }

        private static CondOwner DropOnce(
            CondOwner wearer,
            CondOwner item,
            int maxDropRange,
            bool ignoreZones)
        {
            CondOwner overflow = wearer.DropCO(
                item,
                bAllowLocked: false,
                wearer.ship,
                maxDropRange: maxDropRange,
                ignoreZones: ignoreZones);

            if (overflow == null && item.objCOParent != null)
            {
                Detach(item);
                return item;
            }

            return overflow;
        }

        private static void Detach(CondOwner item)
        {
            Slot slot = item.slotNow;
            if (slot != null && slot.compSlots != null &&
                slot.compSlots.UnSlotItem(slot.strName, item, bForce: true) != null)
            {
                return;
            }

            if (item.objCOParent != null || item.ship != null)
            {
                item.RemoveFromCurrentHome();
            }
        }
    }
}
