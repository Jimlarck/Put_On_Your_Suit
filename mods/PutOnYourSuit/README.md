# Put On Your Suit

Right-click a working EVA suit, respirator suit, or pressure suit and choose `Prepare For EVA`.

For an EVA suit it finds a helmet, a Bingham-12 EVA Battery and an O2 Bottle in reach, plus an EVA CO2 Filter if there's one. If it can't find one of the first 3 it won't take anything off you.

Respirator suits and pressure suits mostly only take a helmet, and they get an O2 Bottle and a battery too if they use them. The Bingham-12 EVA Helmet and the Respirator Suit Helmet work with any suit.

Your clothes go into the backpack you're wearing and the backpack goes back on after. With the Bingham-12 EVA Suit it goes in your hand instead (or on the floor if both hands are full) because that suit covers your back.

## Install

Requires BepInEx. Extract the ZIP into the Ostranauts game directory. Add `PutOnYourSuit` after `core` in `Ostranauts_Data/Mods/loading_order.json`. When upgrading, replace the old `PutOnYourSuit` mod folder and plugin DLL.

## Configuration

Set `dropBackpack = true` under `[General]` in `BepInEx/config/com.jimlarck.putonyoursuit.cfg` to drop the backpack instead of holding it.
