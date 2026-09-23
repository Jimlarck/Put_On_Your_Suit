# Put On Your Suit

Right-click a working EVA suit and choose `Prepare For EVA`.

The action first checks that the selected character can reach an undamaged EVA helmet, a charged Bingham EVA battery, and an undamaged O2 canister containing usable oxygen. Nothing is removed if one of those requirements cannot be met. An undamaged Bingham EVA CO2 filter is installed when available. If none can be found, preparation continues and the player receives a warning.

Once the check passes, conflicting clothes, shoes, headgear, and backpacks are cleared using the selected suit and helmet's native slot definitions. Removed items are packed into the worn backpack when they fit. Overflow is dropped nearby. The packed backpack is held in a free hand, or dropped nearby when both hands are unavailable. The selected suit is equipped through the game's normal equip contract. Required components are retrieved and installed into that exact suit, the EVA helmet is equipped, and the suit is switched on through its native power interaction.

Pressure suits and pressure-suit helmets are never selected. Damaged EVA suits do not show the prompt. Equipment carried by other characters or installed in other EVA suits is not taken.

## Install

1. Copy this folder into your Mods folder. You can access it through the Main Menu > Mods, and to the right you should see the option for "Open Mod Folder".
2. Enable `PutOnYourSuit` after `core`.
3. Copy `BepInEx/plugins/PutOnYourSuit.dll` from this package into the game's `BepInEx/plugins` folder.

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

**Do not keep two copies of the same mod. If you plan on installing this mod locally, unsubscribe to the workshop version**

## Configuration

After the plugin creates `BepInEx/config/com.jimlarck.putonyoursuit.cfg`, set `dropBackpack = true` under `[General]` to always drop the packed backpack. It defaults to `false`.

## Compatibility

This mod does not require FFU:BR, but it is written to be compatible with it. This mod works from 1.0.0.7 - 1.0.1.4 and has been tested with and without FFU:BR. 
