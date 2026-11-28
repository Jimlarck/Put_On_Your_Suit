using System;
using System.Collections.Generic;
using UnityEngine;

namespace PutOnYourSuit
{
    internal static class EvaGear
    {
        internal const double MinimumO2 = 0.1;
        internal const double MinimumBatteryCharge = 0.02;
        // either helmet seals either suit, the matching one only wins a tie
        private const double MatchingHelmet = 1.0;
        private const double OtherHelmet = 0.5;

        private static CondTrigger helmetTrigger;
        private static CondTrigger evaBottleTrigger;
        private static CondTrigger evaFilterTrigger;
        private static CondTrigger allGearTrigger;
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

            if (!SuitKind.IsSuit(suit) || suit.HasCond(ModIds.DamagedCondition))
            {
                failure = "the selected suit is damaged or incompatible";
                return null;
            }

            CondOwner suitWearer = suit.RootParent("IsHuman");
            if (suitWearer != null && suitWearer != wearer)
            {
                failure = "the selected suit is being worn or carried by someone else";
                return null;
            }

            LoadTriggers();
            if (helmetTrigger == null ||
                evaBottleTrigger == null || evaFilterTrigger == null ||
                allGearTrigger == null ||
                looseBottleTrigger == null || looseFilterTrigger == null)
            {
                failure = "required native EVA definitions are unavailable";
                return null;
            }

            GearSearch gear = new GearSearch(wearer, suit);

            SuitKind kind = SuitKind.Of(suit);
            EvaPlan plan = new EvaPlan { Kind = kind };

            plan.Helmet = gear.FindBest(
                helmetTrigger,
                IsUsableHelmet,
                delegate(CondOwner helmet) { return helmet.HasCond("IsEVAHelmet") == kind.EVA ? MatchingHelmet : OtherHelmet; },
                skipPowerDevices: false);
            if (plan.Helmet == null)
            {
                failure = "no reachable undamaged helmet was found";
                return null;
            }

            plan.HelmetIsWorn = SuitSlots.IsWorn(wearer, plan.Helmet, "head_");

            List<CondOwner> installedO2 = gear.FindInSuit(evaBottleTrigger);
            CondOwner usableO2 = FindFirst(installedO2, IsUsableO2);
            if (kind.TakesO2 && usableO2 == null)
            {
                plan.O2ToRemove = FindFirst(installedO2, delegate(CondOwner item) { return item != null; });
                plan.O2ToInstall = gear.FindBest(
                    looseBottleTrigger,
                    IsUsableO2,
                    GetO2Fill,
                    skipPowerDevices: false);
                plan.MissingO2 = plan.O2ToInstall == null;
                if (plan.MissingO2 && kind.EVA)
                {
                    failure = "no reachable undamaged O2 canister with usable oxygen was found";
                    return null;
                }
            }

            if (kind.Battery != null && !kind.HasUsableBattery(suit))
            {
                plan.BatteryToRemove = FindFirst(gear.FindInSuit(kind.Battery), delegate(CondOwner item) { return item != null; });
                plan.BatteryToInstall = gear.FindBest(
                    kind.Battery,
                    IsUsableBattery,
                    GetBatteryCharge,
                    skipPowerDevices: true);
                plan.MissingBattery = plan.BatteryToInstall == null;
                if (plan.MissingBattery && kind.EVA)
                {
                    failure = "no reachable charged EVA battery was found";
                    return null;
                }
            }

            List<CondOwner> installedFilters = gear.FindInSuit(evaFilterTrigger);
            CondOwner usableFilter = FindFirst(installedFilters, IsUsableFilter);
            if (kind.TakesFilter && usableFilter == null)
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

            CondTrigger trigger = DataHandler.GetCondTrigger(ModIds.AnySuitTrigger);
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

        internal static bool HasUsableBattery(CondOwner suit, CondTrigger battery)
        {
            return suit != null && FindFirst(
                suit.GetCOsSafe(bAllowLocked: false, battery),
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

            List<CondOwner> helmets = wearer.GetCOsSafe(bAllowLocked: false, helmetTrigger);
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
                !HasWornUsableHelmet(wearer) ||
                !wearer.HasCond("IsAirtight") ||
                !wearer.HasCond("IsBodySealed"))
            {
                return false;
            }

            SuitKind kind = SuitKind.Of(suit);
            if (!kind.HasUsableO2(suit) || !kind.HasUsableBattery(suit) ||
                (kind.Battery != null && suit.HasCond("IsOff")))
            {
                return false;
            }

            return !kind.EVA || PumpReady(suit);
        }

        internal static bool PumpReady(CondOwner suit)
        {
            CondTrigger pumpTrigger = DataHandler.GetCondTrigger("TIsReadyPumpAirEVA");
            return pumpTrigger != null && pumpTrigger.Triggered(suit);
        }

        private static void LoadTriggers()
        {
            if (helmetTrigger == null && DataHandler.dictCTs != null &&
                DataHandler.dictCTs.ContainsKey(ModIds.HelmetTrigger))
            {
                helmetTrigger = DataHandler.GetCondTrigger(ModIds.HelmetTrigger);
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
                if (parent != selectedSuit && SuitKind.IsSuit(parent))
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
            return helmet != null && !helmet.HasCond(ModIds.DamagedCondition);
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
