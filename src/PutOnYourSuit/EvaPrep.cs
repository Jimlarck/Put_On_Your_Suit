using System.Collections.Generic;

namespace PutOnYourSuit
{
    internal static class EvaPrep
    {
        private sealed class Session
        {
            internal string SuitId { get; set; }

            internal int PowerChecks { get; set; }

            internal CondOwner Backpack { get; set; }
        }

        private static readonly Dictionary<string, Session> Sessions =
            new Dictionary<string, Session>();

        internal static bool Start(CondOwner suit, CondOwner wearer)
        {
            if (suit == null || wearer == null)
            {
                Plugin.ModLog?.LogWarning("Prepare For EVA could not resolve its interaction roles.");
                return false;
            }

            EvaPlan plan = EvaGear.MakePlan(suit, wearer, out string failure);
            if (plan == null)
            {
                Sessions.Remove(wearer.strID);
                wearer.LogMessage("Cannot prepare for EVA: " + failure + ".", "Bad", wearer.strID);
                return false;
            }

            if (!HasActions())
            {
                Sessions.Remove(wearer.strID);
                wearer.LogMessage("Cannot prepare for EVA: required preparation actions are unavailable.", "Bad", wearer.strID);
                return false;
            }

            if (!SuitSlots.Clear(suit, plan.Helmet, wearer, out CondOwner backpack))
            {
                Sessions.Remove(wearer.strID);
                return false;
            }

            Sessions[wearer.strID] = new Session
            {
                SuitId = suit.strID,
                Backpack = backpack
            };

            if (plan.MissingFilter)
            {
                Warn(wearer, "no usable Bingham EVA CO2 filter was found. Preparation will continue without one.");
            }

            if (!plan.Kind.TakesO2)
            {
                Warn(wearer, suit.strNameFriendly + " has no O2 supply, only the air sealed inside it.");
            }
            else if (plan.MissingO2)
            {
                Warn(wearer, "no usable O2 canister was found. Preparation will continue without one.");
            }

            if (plan.MissingBattery)
            {
                Warn(wearer, "no charged battery was found for " + suit.strNameFriendly + ". Preparation will continue without one.");
            }

            Interaction previous = null;
            previous = QueueReplacement(wearer, plan.O2ToRemove, plan.O2ToInstall, previous);
            previous = QueueReplacement(wearer, plan.FilterToRemove, plan.FilterToInstall, previous);
            previous = QueueReplacement(wearer, plan.BatteryToRemove, plan.BatteryToInstall, previous);

            if (!plan.HelmetIsWorn)
            {
                previous = Queue(wearer, plan.Helmet, "EquipHelmetEvenIfSlotted", previous);
            }

            Queue(wearer, wearer, ModIds.ReadyCheck, previous);
            wearer.LogMessage("Preparing " + suit.strNameFriendly + " for EVA.", "Neutral", wearer.strID);
            Plugin.ModLog?.LogInfo("Prepare For EVA queued for " + wearer.strNameFriendly + ".");
            return true;
        }

        internal static void Install(CondOwner component, CondOwner wearer)
        {
            if (component == null || wearer == null || !Sessions.TryGetValue(wearer.strID, out Session session))
            {
                Plugin.ModLog?.LogWarning("An EVA component installation lost its preparation session.");
                return;
            }

            CondTrigger componentTrigger = DataHandler.GetCondTrigger(ModIds.ComponentTrigger);
            if (componentTrigger == null || !componentTrigger.Triggered(component))
            {
                wearer.LogMessage("Could not install " + component.strNameFriendly + ": it is not an EVA component.", "Bad", wearer.strID);
                return;
            }

            CondOwner suit = EvaGear.FindWornSuit(wearer, session.SuitId);
            if (suit == null)
            {
                wearer.LogMessage("Could not install " + component.strNameFriendly + ": the selected suit is not being worn.", "Bad", wearer.strID);
                return;
            }

            Ship originalShip = component.RemoveFromCurrentHome();
            CondOwner overflow = suit.AddCO(component, bEquip: true, bOverflow: true, bIgnoreLocks: false);
            if (overflow == null)
            {
                return;
            }

            CondOwner inventoryOverflow = wearer.AddCO(overflow, bEquip: false, bOverflow: true, bIgnoreLocks: false);
            if (inventoryOverflow != null)
            {
                DropNearby(wearer, inventoryOverflow, originalShip);
            }

            wearer.LogMessage("Could not install " + component.strNameFriendly + " in the selected suit.", "Bad", wearer.strID);
        }

        internal static void Check(CondOwner wearer)
        {
            if (wearer == null || !Sessions.TryGetValue(wearer.strID, out Session session))
            {
                return;
            }

            CondOwner suit = EvaGear.FindWornSuit(wearer, session.SuitId);
            if (suit == null)
            {
                Fail(wearer, "the selected suit is not being worn");
                return;
            }

            SuitKind kind = SuitKind.Of(suit);
            List<string> missing = new List<string>();
            if (suit.HasCond(ModIds.DamagedCondition))
            {
                missing.Add("an undamaged suit");
            }

            if (kind.EVA && !kind.HasUsableO2(suit))
            {
                missing.Add("usable O2");
            }

            if (kind.EVA && !kind.HasUsableBattery(suit))
            {
                missing.Add("a charged EVA battery");
            }

            if (!EvaGear.HasWornUsableHelmet(wearer))
            {
                missing.Add("an equipped helmet");
            }

            if (missing.Count > 0)
            {
                Fail(wearer, "missing " + string.Join(", ", missing));
                return;
            }

            // the plain Pathfinder suits are IsOff for good, they have no power to switch
            if (kind.Battery != null && suit.HasCond("IsOff"))
            {
                if (kind.HasUsableBattery(suit) && session.PowerChecks < 2 && TurnOn(suit))
                {
                    session.PowerChecks++;
                    Queue(wearer, wearer, ModIds.ReadyCheck, previous: null);
                    return;
                }

                if (kind.EVA)
                {
                    Fail(wearer, "the EVA suit did not power on");
                    return;
                }

                Warn(wearer, suit.strNameFriendly + " is not powered.");
            }

            if ((kind.EVA && !EvaGear.PumpReady(suit)) ||
                !wearer.HasCond("IsAirtight") || !wearer.HasCond("IsBodySealed"))
            {
                Fail(wearer, "the suit is not sealed or its air pump is not ready");
                return;
            }

            if (kind.TakesFilter && !EvaGear.HasUsableFilter(suit))
            {
                wearer.LogMessage("EVA preparation complete without a usable CO2 filter.", "Good", wearer.strID);
            }
            else
            {
                wearer.LogMessage("EVA preparation complete.", "Good", wearer.strID);
            }

            SuitSlots.FinishBackpack(wearer, session.Backpack);
            Sessions.Remove(wearer.strID);
        }

        private static bool HasActions()
        {
            return DataHandler.dictInteractions.ContainsKey("DropItem") &&
                DataHandler.dictInteractions.ContainsKey("EquipHelmetEvenIfSlotted") &&
                DataHandler.dictInteractions.ContainsKey(ModIds.InstallComponent) &&
                DataHandler.dictInteractions.ContainsKey(ModIds.ReadyCheck);
        }

        private static Interaction QueueReplacement(
            CondOwner wearer,
            CondOwner itemToRemove,
            CondOwner replacement,
            Interaction previous)
        {
            if (replacement == null)
            {
                return previous;
            }

            if (itemToRemove != null)
            {
                Interaction drop = DataHandler.GetInteraction("DropItem");
                drop.aSeekItemsForContract = new List<CondOwner> { itemToRemove };
                previous = Queue(wearer, itemToRemove, drop, previous);
            }

            return Queue(wearer, replacement, ModIds.InstallComponent, previous);
        }

        private static Interaction Queue(
            CondOwner wearer,
            CondOwner target,
            string interactionId,
            Interaction previous)
        {
            return Queue(wearer, target, DataHandler.GetInteraction(interactionId), previous);
        }

        private static Interaction Queue(
            CondOwner wearer,
            CondOwner target,
            Interaction interaction,
            Interaction previous)
        {
            if (interaction == null || !wearer.QueueInteraction(target, interaction))
            {
                Plugin.ModLog?.LogWarning("Could not queue an EVA preparation action.");
                return previous;
            }

            if (previous != null)
            {
                previous.AddDependent(interaction);
            }

            return interaction;
        }

        private static bool TurnOn(CondOwner suit)
        {
            // 1.1.0.0 suits each have their own switch, and MSEVASwitchOnAllow turns any of them into an OutfitEVA01
            string switchOn = suit.Pwr?.jsonPI?.strIntPowerOn;
            Interaction powerOn = switchOn != null ? DataHandler.GetInteraction(switchOn) : null;
            if (powerOn == null || !powerOn.Triggered(suit, suit))
            {
                return false;
            }

            return suit.QueueInteraction(suit, powerOn, bInsert: true);
        }

        private static void Warn(CondOwner wearer, string warning)
        {
            wearer.LogMessage("Warning: " + warning, "Bad", wearer.strID);
        }

        private static void Fail(CondOwner wearer, string reason)
        {
            wearer.LogMessage("EVA preparation did not complete: " + reason + ".", "Bad", wearer.strID);
            Plugin.ModLog?.LogWarning("EVA preparation did not complete for " + wearer.strNameFriendly + ": " + reason + ".");
            if (Sessions.TryGetValue(wearer.strID, out Session session))
            {
                SuitSlots.FinishBackpack(wearer, session.Backpack);
            }

            Sessions.Remove(wearer.strID);
        }

        private static void DropNearby(CondOwner wearer, CondOwner item, Ship originalShip)
        {
            Ship ship = wearer.ship ?? originalShip;
            CondOwner overflow = wearer.DropCO(item, bAllowLocked: false, ship);
            for (int range = 4; overflow != null && range < 10; range += 2)
            {
                overflow = wearer.DropCO(
                    overflow,
                    bAllowLocked: false,
                    ship,
                    maxDropRange: range,
                    ignoreZones: true);
            }

            if (overflow != null)
            {
                ship?.AddCO(overflow, bTiles: true);
            }
        }
    }
}
