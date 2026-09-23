using System;
using System.Collections.Generic;
using UnityEngine;

namespace PutOnYourSuit
{
    internal static class EvaGear
    {
        internal const double MinimumO2 = 0.1;
        internal const double MinimumBatteryCharge = 0.02;

        private static CondTrigger evaHelmetTrigger;
        private static CondTrigger evaBatteryTrigger;
        private static CondTrigger evaBottleTrigger;
        private static CondTrigger evaFilterTrigger;
        private static CondTrigger allGearTrigger;
        private static CondTrigger looseBatteryTrigger;
        private static CondTrigger looseBottleTrigger;
        private static CondTrigger looseFilterTrigger;

        internal static EvaPlan MakePlan(CondOwner suit, CondOwner wearer, out string failure)
        {
            failure = null;
            if (suit == null || wearer == null || wearer.ship == null || wearer.Pathfinder == null)
            {
                failure = "the suit, character, ship, or pathfinder is unavailable";
                return null;
            }

            if (!suit.HasCond(ModIds.SuitCondition) || suit.HasCond(ModIds.DamagedCondition))
            {
                failure = "the selected EVA suit is damaged or incompatible";
                return null;
            }

            CondOwner suitWearer = suit.RootParent("IsHuman");
            if (suitWearer != null && suitWearer != wearer)
            {
                failure = "the selected EVA suit is being worn or carried by someone else";
                return null;
            }

            LoadTriggers();
            if (evaHelmetTrigger == null || evaBatteryTrigger == null ||
                evaBottleTrigger == null || evaFilterTrigger == null ||
                allGearTrigger == null || looseBatteryTrigger == null ||
                looseBottleTrigger == null || looseFilterTrigger == null)
            {
                failure = "required native EVA definitions are unavailable";
                return null;
            }

            GearSearch gear = new GearSearch(wearer, suit);

            EvaPlan plan = new EvaPlan();

            plan.Helmet = gear.FindBest(
                evaHelmetTrigger,
                IsUsableHelmet,
                delegate { return 1.0; },
                skipPowerDevices: false);
            if (plan.Helmet == null)
            {
                failure = "no reachable undamaged EVA helmet was found";
                return null;
            }

            plan.HelmetIsWorn = SuitSlots.IsWorn(wearer, plan.Helmet, "head_");

            List<CondOwner> installedO2 = gear.FindInSuit(evaBottleTrigger);
            CondOwner usableO2 = FindFirst(installedO2, IsUsableO2);
            if (usableO2 == null)
            {
                plan.O2ToRemove = FindFirst(installedO2, delegate(CondOwner item) { return item != null; });
                plan.O2ToInstall = gear.FindBest(
                    looseBottleTrigger,
                    IsUsableO2,
                    GetO2Fill,
                    skipPowerDevices: false);
                if (plan.O2ToInstall == null)
                {
                    failure = "no reachable undamaged O2 canister with usable oxygen was found";
                    return null;
                }
            }

            List<CondOwner> installedBatteries = gear.FindInSuit(evaBatteryTrigger);
            CondOwner usableBattery = FindFirst(installedBatteries, IsUsableBattery);
            if (usableBattery == null)
            {
                plan.BatteryToRemove = FindFirst(installedBatteries, delegate(CondOwner item) { return item != null; });
                plan.BatteryToInstall = gear.FindBest(
                    looseBatteryTrigger,
                    IsUsableBattery,
                    GetBatteryCharge,
                    skipPowerDevices: true);
                if (plan.BatteryToInstall == null)
                {
                    failure = "no reachable charged EVA battery was found";
                    return null;
                }
            }

            List<CondOwner> installedFilters = gear.FindInSuit(evaFilterTrigger);
            CondOwner usableFilter = FindFirst(installedFilters, IsUsableFilter);
            if (usableFilter == null)
            {
                plan.FilterToRemove = FindFirst(installedFilters, delegate(CondOwner item) { return item != null; });
                plan.FilterToInstall = gear.FindBest(
                    looseFilterTrigger,
                    IsUsableFilter,
                    delegate { return 1.0; },
                    skipPowerDevices: false);
                plan.MissingFilter = plan.FilterToInstall == null;
            }

            return plan;
        }

        internal static CondOwner FindWornSuit(CondOwner wearer, string suitId)
        {
            if (wearer == null)
            {
                return null;
            }

            CondTrigger trigger = DataHandler.GetCondTrigger("TIsEVASuit");
            List<CondOwner> suits = wearer.GetCOsSafe(bAllowLocked: false, trigger);
            for (int i = 0; i < suits.Count; i++)
            {
                CondOwner suit = suits[i];
                if (suit != null && suit.strID == suitId &&
                    SuitSlots.IsWorn(wearer, suit, "shirt_"))
                {
                    return suit;
                }
            }

            return null;
        }

        internal static bool HasUsableO2(CondOwner suit)
        {
            LoadTriggers();
            return suit != null && FindFirst(
                suit.GetCOsSafe(bAllowLocked: false, evaBottleTrigger),
                IsUsableO2) != null;
        }

        internal static bool HasUsableBattery(CondOwner suit)
        {
            LoadTriggers();
            return suit != null && FindFirst(
                suit.GetCOsSafe(bAllowLocked: false, evaBatteryTrigger),
                IsUsableBattery) != null;
        }

        internal static bool HasUsableFilter(CondOwner suit)
        {
            LoadTriggers();
            return suit != null && FindFirst(
                suit.GetCOsSafe(bAllowLocked: false, evaFilterTrigger),
                IsUsableFilter) != null;
        }

        internal static bool HasWornUsableHelmet(CondOwner wearer)
        {
            LoadTriggers();
            if (wearer == null)
            {
                return false;
            }

            List<CondOwner> helmets = wearer.GetCOsSafe(bAllowLocked: false, evaHelmetTrigger);
            for (int i = 0; i < helmets.Count; i++)
            {
                if (IsUsableHelmet(helmets[i]) &&
                    SuitSlots.IsWorn(wearer, helmets[i], "head_"))
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool IsReady(CondOwner suit, CondOwner wearer)
        {
            if (suit == null || wearer == null || suit.HasCond(ModIds.DamagedCondition) ||
                !SuitSlots.IsWorn(wearer, suit, "shirt_") ||
                suit.HasCond("IsOff") ||
                !HasUsableO2(suit) ||
                !HasUsableBattery(suit) ||
                !HasWornUsableHelmet(wearer) ||
                !wearer.HasCond("IsAirtight") ||
                !wearer.HasCond("IsBodySealed"))
            {
                return false;
            }

            CondTrigger pumpTrigger = DataHandler.GetCondTrigger("TIsReadyPumpAirEVA");
            return pumpTrigger != null && pumpTrigger.Triggered(suit);
        }

        private static void LoadTriggers()
        {
            if (evaHelmetTrigger == null)
            {
                evaHelmetTrigger = DataHandler.GetCondTrigger("TIsEVAHelmet");
            }

            if (evaBatteryTrigger == null)
            {
                evaBatteryTrigger = DataHandler.GetCondTrigger("TIsFitContainerEVABattery");
            }

            if (evaBottleTrigger == null)
            {
                evaBottleTrigger = DataHandler.GetCondTrigger("TIsFitContainerEVABottle");
            }

            if (evaFilterTrigger == null)
            {
                evaFilterTrigger = DataHandler.GetCondTrigger("TIsFitContainerEVAFilter");
            }

            if (allGearTrigger == null && DataHandler.dictCTs != null &&
                DataHandler.dictCTs.ContainsKey(ModIds.AllGearTrigger))
            {
                allGearTrigger = DataHandler.GetCondTrigger(ModIds.AllGearTrigger);
            }

            if (looseBatteryTrigger == null)
            {
                looseBatteryTrigger = DataHandler.GetCondTrigger(ModIds.LooseBatteryTrigger);
            }

            if (looseBottleTrigger == null)
            {
                looseBottleTrigger = DataHandler.GetCondTrigger(ModIds.LooseBottleTrigger);
            }

            if (looseFilterTrigger == null)
            {
                looseFilterTrigger = DataHandler.GetCondTrigger(ModIds.LooseFilterTrigger);
            }
        }

        private sealed class GearSearch
        {
            private readonly CondOwner wearer;
            private readonly CondOwner selectedSuit;
            private readonly List<CondOwner> localGear = new List<CondOwner>();
            private readonly List<CondOwner> suitGear;
            private readonly HashSet<CondOwner> seenGear = new HashSet<CondOwner>();
            private List<CondOwner> worldGear;
            private Room wearerRoom;
            private bool airlockPermission;

            internal GearSearch(CondOwner wearer, CondOwner selectedSuit)
            {
                this.wearer = wearer;
                this.selectedSuit = selectedSuit;

                AddGear(
                    localGear,
                    seenGear,
                    wearer.GetCOsSafe(bAllowLocked: false, allGearTrigger));

                suitGear = selectedSuit.GetCOsSafe(bAllowLocked: false, allGearTrigger) ??
                    new List<CondOwner>();
                AddGear(localGear, seenGear, suitGear);
            }

            internal List<CondOwner> FindInSuit(CondTrigger trigger)
            {
                List<CondOwner> matches = new List<CondOwner>();
                for (int i = 0; i < suitGear.Count; i++)
                {
                    CondOwner item = suitGear[i];
                    if (item != null && trigger.Triggered(item))
                    {
                        matches.Add(item);
                    }
                }

                return matches;
            }

            internal CondOwner FindBest(
                CondTrigger trigger,
                Func<CondOwner, bool> usable,
                Func<CondOwner, double> quality,
                bool skipPowerDevices)
            {
                CondOwner best = FindBestIn(
                    localGear,
                    trigger,
                    usable,
                    quality,
                    skipPowerDevices,
                    allowWorld: false);
                if (best != null)
                {
                    return best;
                }

                FindWorldGear();
                return FindBestIn(
                    worldGear,
                    trigger,
                    usable,
                    quality,
                    skipPowerDevices,
                    allowWorld: true);
            }

            private CondOwner FindBestIn(
                List<CondOwner> items,
                CondTrigger trigger,
                Func<CondOwner, bool> usable,
                Func<CondOwner, double> quality,
                bool skipPowerDevices,
                bool allowWorld)
            {
                CondOwner best = null;
                double bestScore = Double.MaxValue;
                for (int i = 0; i < items.Count; i++)
                {
                    CondOwner item = items[i];
                    if (item == null || !trigger.Triggered(item) || !usable(item) ||
                        !CanUse(item, wearer, selectedSuit, skipPowerDevices))
                    {
                        continue;
                    }

                    double itemQuality = Math.Max(0.0, Math.Min(1.0, quality(item)));
                    double score;
                    if (IsInside(item, wearer))
                    {
                        score = -10000.0 - itemQuality;
                    }
                    else if (IsInside(item, selectedSuit))
                    {
                        score = -9000.0 - itemQuality;
                    }
                    else
                    {
                        if (!allowWorld)
                        {
                            continue;
                        }

                        float pathLength = FindPathLength(wearer, item, airlockPermission);
                        if (pathLength < 0f)
                        {
                            continue;
                        }

                        score = pathLength + (1.0 - itemQuality) * 10.0;
                        Room itemRoom = wearer.ship.GetRoomAtWorldCoords1(
                            item.GetPos("use"),
                            bAllowDocked: true);
                        if (wearerRoom != itemRoom)
                        {
                            score += 50.0;
                        }

                        if (itemRoom != null && itemRoom.Void &&
                            wearerRoom != null && !wearerRoom.Void)
                        {
                            score += 50.0;
                        }
                    }

                    if (score < bestScore)
                    {
                        best = item;
                        bestScore = score;
                    }
                }

                return best;
            }

            private void FindWorldGear()
            {
                if (worldGear != null)
                {
                    return;
                }

                worldGear = new List<CondOwner>();
                wearerRoom = wearer.ship.GetRoomAtWorldCoords1(
                    wearer.tfVector2Position,
                    bAllowDocked: true);
                airlockPermission = wearer.HasAirlockPermission(bManual: true);

                List<Ship> ships = FindShips(wearer);
                for (int i = 0; i < ships.Count; i++)
                {
                    AddGear(
                        worldGear,
                        seenGear,
                        ships[i].GetCOs(
                            allGearTrigger,
                            bSubObjects: true,
                            bAllowDocked: false,
                            bAllowLocked: false));
                }
            }
        }

        private static List<Ship> FindShips(CondOwner wearer)
        {
            List<Ship> ships = new List<Ship> { wearer.ship };
            bool shoreLeave = true;
            if (wearer.Company != null && wearer.Company.mapRoster != null &&
                wearer.Company.mapRoster.TryGetValue(wearer.strID, out JsonCompanyRules rules))
            {
                shoreLeave = rules.bShoreLeave;
            }

            if (!shoreLeave)
            {
                return ships;
            }

            foreach (Ship docked in wearer.ship.GetAllDockedShips())
            {
                if (docked != null && docked != wearer.ship && wearer.OwnsShip(docked.strRegID))
                {
                    ships.Add(docked);
                }
            }

            return ships;
        }

        private static bool CanUse(
            CondOwner item,
            CondOwner wearer,
            CondOwner selectedSuit,
            bool skipPowerDevices)
        {
            if (item == null || item.HasCond("IsInstalled"))
            {
                return false;
            }

            CondOwner human = item.RootParent("IsHuman");
            if (human != null && human != wearer)
            {
                return false;
            }

            CondOwner parent = item.objCOParent;
            while (parent != null)
            {
                if (parent != selectedSuit && parent.HasCond(ModIds.SuitCondition))
                {
                    return false;
                }

                if (skipPowerDevices && parent != selectedSuit &&
                    parent.HasCond("IsPowerObservable"))
                {
                    bool chargedInCharger = parent.HasCond("IsRechargingContainer") &&
                        GetBatteryCharge(item) >= 0.95;
                    if (!chargedInCharger)
                    {
                        return false;
                    }
                }

                parent = parent.objCOParent;
            }

            return true;
        }

        private static float FindPathLength(
            CondOwner wearer,
            CondOwner target,
            bool airlockPermission)
        {
            if (wearer.Pathfinder == null || wearer.ship == null || target == null)
            {
                return -1f;
            }

            Vector2 position = target.GetPos("use");
            Tile tile = wearer.ship.GetTileAtWorldCoords1(position.x, position.y, bAllowDocked: true);
            if (tile == null)
            {
                return -1f;
            }

            return wearer.Pathfinder.CheckGoal(
                tile,
                1f,
                target,
                airlockPermission).PathLength;
        }

        private static bool IsUsableHelmet(CondOwner helmet)
        {
            return helmet != null && helmet.HasCond("IsEVAHelmet") && !helmet.HasCond(ModIds.DamagedCondition);
        }

        private static bool IsUsableO2(CondOwner bottle)
        {
            return bottle != null && !bottle.HasCond(ModIds.DamagedCondition) &&
                bottle.GetCondAmount("StatGasMolO2") > MinimumO2;
        }

        private static bool IsUsableBattery(CondOwner battery)
        {
            return battery != null && !battery.HasCond(ModIds.DamagedCondition) &&
                GetBatteryCharge(battery) > MinimumBatteryCharge;
        }

        private static bool IsUsableFilter(CondOwner filter)
        {
            return filter != null && filter.HasCond("IsFilterCO2") && filter.HasCond("IsBingham") &&
                !filter.HasCond(ModIds.DamagedCondition);
        }

        private static double GetO2Fill(CondOwner bottle)
        {
            double amount = bottle.GetCondAmount("StatGasMolO2");
            return amount / Math.Max(amount, bottle.GetCondAmount("StatRef"));
        }

        private static double GetBatteryCharge(CondOwner battery)
        {
            double maximum = battery.GetCondAmount("StatPowerMax");
            if (maximum <= 0.0)
            {
                return 0.0;
            }

            return battery.GetCondAmount("StatPower") / maximum;
        }

        private static CondOwner FindFirst(List<CondOwner> items, Func<CondOwner, bool> predicate)
        {
            if (items == null)
            {
                return null;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (predicate(items[i]))
                {
                    return items[i];
                }
            }

            return null;
        }

        private static void AddGear(
            List<CondOwner> gear,
            HashSet<CondOwner> seen,
            List<CondOwner> items)
        {
            if (items == null)
            {
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && seen.Add(items[i]))
                {
                    gear.Add(items[i]);
                }
            }
        }

        private static bool IsInside(CondOwner item, CondOwner ancestor)
        {
            if (item == null || ancestor == null)
            {
                return false;
            }

            CondOwner current = item;
            while (current != null)
            {
                if (current == ancestor)
                {
                    return true;
                }

                current = current.objCOParent;
            }

            return false;
        }
    }
}
