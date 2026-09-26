# How Put On Your Suit works

## Native data and plugin entry points

The files under `mods/PutOnYourSuit/data` define the interactions and six condtrigs. `ModData.cs` attaches to working EVA suit definitions after native data loading.

`Patches/InteractionAvailabilityPatch.cs` handles availability through `Interaction.Triggered`. `Patches/InteractionEffectsPatch.cs` handles the mod's completion effects through `Interaction.ApplyEffects`. Both files are under `src/PutOnYourSuit`. These are the plugin's two Harmony patch targets.

## Equipment selection and preparation

`EvaGear.MakePlan` checks required gear before equipment changes. It checks local gear first, then reachable world gear when needed. Gear carried by other characters or installed in other suits is excluded. `EvaGear.MinimumO2` is 0.1 mol and `MinimumBatteryCharge` is 0.02. A usable CO2 filter is optional and its absence produces a warning.

`EvaPrep.cs` manages the preparation sequence, while `SuitSlots.cs` handles conflicting slots and backpack transfers. The selected suit receives the components. The plugin uses native equip, slot, and container operations, packs clothing into the worn backpack, and drops overflow nearby. The backpack is held in a free hand when possible unless `dropBackpack` is enabled. `EvaGear.IsReady` checks the final suit state.
