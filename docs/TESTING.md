# Testing

The following tests have been executed and confirmed between versions 1.0.0.7 - 1.0.1.4, with the documented behavior verified in each case.

Commands below run from this source folder.

Build the plugin with the manual `dotnet build` command in the `README.md`, then copy the DLL and native mod folder into your game for testing.

## Gameplay checks

The following are expected behaviors when testing this mod:
 
- Right-clicking an undamaged EVA suit should show `Prepare For EVA` below `Equip`.
- Right-clicking a damaged EVA suit should not show a preparation prompt.
- If no usable EVA helmet is available, preparations should stop before removing clothing and report the missing helmet.
- If no usable O2 canister is available, preparations should stop before removing clothing and report the missing canister.
- If no usable EVA battery is available, preparations should stop before removing clothing and report the missing battery.
- If no usable CO2 EVA filter is available, preparations should continue and warn about the missing CO2 filter (at this time, a CO2 filter is not required for an EVA suit to work).
- Having an undamaged CO2 filter available confirms it is installed without a warning during preparation.
- All items that can not be equipped with the EVA suit will be packed into a backpack, and your character will then hold onto that backpack if you have a free hand. 
- If you do not have enough space for all your worn items, overflow items will drop to nearby valid tiles.
- If both your hands are full but you have enough space the backpack is dropped on the floor with a message informing you that the backpack has been dropped.
- Setting `dropBackpack = true` in the plugin config should set the behavior to drop the backpack every time.
- Preparations should not take equipment from crew or other NPCs
- Items that are visible but unreachable should cause the preparation to fail.
- Preparations should not look for and equip pressure suits and helmets
- Carrying two EVA suits and preparing the clicked one should replace/replace components of the clicked suit rather than the spare.




Review `BepInEx/LogOutput.log` for any issues encountered during runtime.