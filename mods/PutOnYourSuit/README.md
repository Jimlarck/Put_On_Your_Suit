# Put On Your Suit

Right-click a working EVA suit and choose `Prepare For EVA`.

The action first checks that the selected character can reach an undamaged EVA helmet, a charged Bingham EVA battery, and an undamaged O2 canister containing usable oxygen. Nothing is removed if one of those requirements cannot be met. An undamaged Bingham EVA CO2 filter is installed when available. If none can be found, preparation continues and the player receives a warning.

Once the check passes, conflicting clothes, shoes, headgear, and backpacks are removed. Removed items are packed into the worn backpack when they fit. Overflow is dropped nearby. The packed backpack is held in a free hand, or dropped nearby when both hands are unavailable. The selected suit and helmet are equipped, required components are installed into that suit, and its power is switched on.

Pressure suits and pressure-suit helmets are never selected. Damaged EVA suits do not show the prompt. Equipment carried by other characters or installed in other EVA suits is not taken.

## Install

Requires BepInEx 5. Extract the ZIP into the Ostranauts game directory. Add `PutOnYourSuit` after `core` in `Ostranauts_Data/Mods/loading_order.json`.

## Configuration

After the plugin creates `BepInEx/config/com.jimlarck.putonyoursuit.cfg`, set `dropBackpack = true` under `[General]` to always drop the packed backpack. It defaults to `false`.

## Compatibility

Tested with game versions 1.0.0.7 to 1.0.1.4, with and without FFU:BR.
