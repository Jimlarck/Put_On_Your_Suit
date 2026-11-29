# Put On Your Suit 1.2.6

Adds Prepare For EVA to working EVA suits, respirator suits, and pressure suits. Automatically collects all required items for an EVA, packs your clothes into a worn backpack and equips your suit. Requires BepInEx.

[Download ZIP](https://gitlab.com/jimlarck-src/ostranaut-mods/Put_On_Your_Suit/-/releases/permalink/latest/downloads/Put_On_Your_Suit.zip) | [Mirror](https://github.com/Jimlarck/Put_On_Your_Suit/releases/latest/download/Put_On_Your_Suit.zip)

[Mod details](mods/PutOnYourSuit/README.md)

## Install

Extract the ZIP into the Ostranauts game directory. Add `PutOnYourSuit` after `core` in `Ostranauts_Data/Mods/loading_order.json`. When upgrading, replace the old `PutOnYourSuit` mod folder and plugin DLL.

## Build

Requires Python 3, .NET SDK 10, and an Ostranauts installation. From the repository root:

```sh
python3 scripts/mod_tool.py build --game-dir /path/to/Ostranauts
```

Creates `release/1.2.6/PutOnYourSuit_1.2.6-release.zip` with the native mod and compiled plugin, ready to extract into the game directory.

## Notes

Workshop instructions are in [Blue Bottle Games' official modding guide](https://steamcommunity.com/sharedfiles/filedetails/?id=3748342946).

Original mod code is released under the [Unlicense](LICENSE). Game assets and dependencies retain their original terms.
