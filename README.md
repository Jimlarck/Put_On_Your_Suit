# Put On Your Suit 1.2.5

Adds **Prepare For EVA** to working EVA suits. It finds reachable gear, packs conflicting clothing into a backpack, and equips the suit, helmet, oxygen, battery, and an optional CO2 filter. Requires BepInEx 5; FFU:BR is optional.

[Download ZIP](release/1.2.5/PutOnYourSuit_1.2.5-release.zip)

[Mod details and configuration](mods/PutOnYourSuit/README.md)

## Install

Extract the ZIP into the Ostranauts game directory. Add `PutOnYourSuit` after `core` in `Ostranauts_Data/Mods/loading_order.json`.

## Build

Requires Python 3, .NET SDK 10, and an Ostranauts installation. From the repository root:

```sh
python3 scripts/mod_tool.py build --game-dir /path/to/Ostranauts
```

Creates `release/1.2.5/PutOnYourSuit_1.2.5-release.zip` with the native mod and compiled plugin, ready to extract into the game directory.

## How it works

`mods/PutOnYourSuit/data` defines the interactions and conditions. `src/PutOnYourSuit` contains the gear selection, equipment sequence, and Harmony patches. See [implementation notes](docs/NOTES.md) for the entry points and selection rules.

Workshop instructions are in [Blue Bottle Games' official modding guide](https://steamcommunity.com/sharedfiles/filedetails/?id=3748342946).

Original mod code is released under the [Unlicense](LICENSE). Game assets and dependencies retain their original terms.
