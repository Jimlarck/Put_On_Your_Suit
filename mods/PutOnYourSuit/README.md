# Put On Your Suit

Right-click a working EVA suit and choose `Prepare For EVA`.

The action first checks that the selected character can reach an undamaged EVA helmet, a charged Bingham EVA battery, and an undamaged O2 canister containing usable oxygen. Nothing is removed if one of those requirements cannot be met. An undamaged Bingham EVA CO2 filter is installed when available. If none can be found, preparation continues and the player receives a warning.

Once the check passes, conflicting clothes, shoes, headgear, and backpacks are removed. Removed items are packed into the worn backpack when they fit. Overflow is dropped nearby. The packed backpack is held in a free hand, or dropped nearby when both hands are unavailable. The selected suit and helmet are equipped, required components are installed into that suit, and its power is switched on.

Pressure suits and pressure-suit helmets are never selected. Damaged EVA suits do not show the prompt. Equipment carried by other characters or installed in other EVA suits is not taken.

## Install

1. From a source checkout, copy this `PutOnYourSuit` folder into the Mods folder. From an install ZIP, copy its `Ostranauts_Data` and `BepInEx` contents into the game directory. Open the Mods location from Main Menu > Mods > Open Mod Folder.
2. Enable `PutOnYourSuit` after `core`.
3. If building from source, copy the Release DLL into the game's `BepInEx/plugins` folder.

The following is an example of what your loading_order.json would look like with just this mod. 
```json
[
  {
    "strName" : "Mod Loading Order",
    "aLoadOrder" : [
      "core",
      "PutOnYourSuit"
    ],
    "CORE_MOD_NAME" : "core"
  }
]
```

Do not keep two copies of the same mod. If installing this locally, unsubscribe from the Workshop version.

## Configuration

After the plugin creates `BepInEx/config/com.jimlarck.putonyoursuit.cfg`, set `dropBackpack = true` under `[General]` to always drop the packed backpack. It defaults to `false`.

## Compatibility

This mod does not require FFU:BR. Historical testing from game versions 1.0.0.7 through 1.0.1.4, with and without FFU:BR, is recorded in the source project's testing notes.
