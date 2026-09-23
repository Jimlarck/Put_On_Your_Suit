# Put On Your Suit 1.2.5

Adds Prepare For EVA to working EVA suits. It selects reachable gear, packs clothing that cannot be worn with your EVA suit into the backpack, equips the chosen suit and helmet, and all necessary items for an EVA (o2 can, battery, and optionally a co2 filter). This repository contains the plugin source and native data for maintaining the mod and studying how its EVA preparation action works.

See [player instructions](mods/PutOnYourSuit/README.md) for behavior and configuration.

**If you just want to download this mod and install it, visit the [release page](https://gitlab.com/jimlarck-src/ostranaut-mods/Put_On_Your_Suit/-/releases) to download the mod zip.**

## Source layout and release

- `mods/PutOnYourSuit`: complete native data, manifest, packaged README, and distributable assets.
- `scripts`: optional packaging scripts. they are not required to compile from source.
- `docs`: [docs/NOTES.md](docs/NOTES.md): notes on how this mod works. See [docs/TESTING.md](docs/TESTING.md) for testing information and expected mod behavior. 
- `src` and `NuGet.Config`: the plugin source and restore configuration.
- `dist`: generated outputs, excluded from source releases.

## Requirements

Bash and Python 3 are required for the local helper. Plugin builds need .NET SDK 8, access to the feeds in `NuGet.Config` (or an existing package cache), and the game's `Assembly-CSharp.dll`, `UnityEngine.dll`, and `UnityEngine.CoreModule.dll` under `Ostranauts_Data/Managed`. The project targets .NET Framework 4.7.2 and declares BepInEx.Core 5.4.21, BepInEx.Analyzers 1.0.8, and Microsoft.NETFramework.ReferenceAssemblies 1.0.3. Runtime requires BepInEx 5. Compatible and tested with FFU:BR, but not required. 

## Build from source

Install .NET SDK 8 and provide the game assemblies listed under Requirements. From this source folder, run:

```bash
DOTNET_CLI_HOME=/tmp/ostranauts-dotnet dotnet build src/PutOnYourSuit/PutOnYourSuit.csproj --configuration Release --property:GameDir=/path/to/Ostranauts
```

The project restores BepInEx and the declared reference assemblies from `NuGet.Config`, then writes the plugin under `src/PutOnYourSuit/bin/Release/`. Copy the resulting DLL to `BepInEx/plugins` and the native folder under `mods/` to the game's Mods directory when testing. Do not copy the source tree into the game.

The compile command does not install the mod, change loading order, launch the game, or publish a release.

## Manual installation

1. Download the [latest release](https://gitlab.com/jimlarck-src/ostranaut-mods/Put_On_Your_Suit/-/releases) zip.
2. Extract the folders contents inside your /Ostranauts directory. The folders are already set up so that each file will be written in its respective folder to save you time.
3. Enable `PutOnYourSuit` after `core`.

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

These commands can be ran from the repository root:

```bash
bash scripts/mod.sh check
DOTNET_CLI_HOME=/tmp/ostranauts-dotnet bash scripts/mod.sh build --game-dir /path/to/Ostranauts
DOTNET_CLI_HOME=/tmp/ostranauts-dotnet bash scripts/mod.sh package --profile testing --game-dir /path/to/Ostranauts 
DOTNET_CLI_HOME=/tmp/ostranauts-dotnet bash scripts/mod.sh package --profile workshop --game-dir /path/to/Ostranauts
```

`package --profile testing` creates a nested folder structure `(dist/testing/PutOnYourSuit/Ostranauts_Data/Mods/PutOnYourSuit)` that mirrors the local game install path for direct testing. This allows you to test the packaged mod directly by dropping the folder into your game directory. 

`package --profile workshop` creates a mod directory `(dist/workshop/PutOnYourSuit)` matching the root layout required for Steam Workshop uploads.

The check command parses the JSON and checks its structure and records. It does not compile the plugin. 

Packaging replaces the selected generated output under `dist/`. The Workshop folder includes the native mod at its root and the plugin under `BepInEx/plugins`.

Original mod code is released under the Unlicense; see [LICENSE](LICENSE). Native records, game assets, and dependencies retain their original terms.

## Compatibility

This mod relies on the game's native container cleanup and limits Harmony patches to interaction methods to avoid compatibility issues with other mods. 