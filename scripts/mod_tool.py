import argparse, json, os, shutil, subprocess, sys
from pathlib import Path
root = Path(__file__).resolve().parents[1]
native = next((root / "mods").iterdir())
name = native.name
parser = argparse.ArgumentParser()
parser.add_argument("command", choices=("check", "build", "package"))
parser.add_argument("--profile", choices=("testing", "workshop"))
parser.add_argument("--game-dir", default=os.environ.get("OSTRANAUTS_GAME_DIR"))
args = parser.parse_args()
if args.command == "package" and not args.profile:
    parser.error("package requires --profile")
if args.command != "package" and args.profile:
    parser.error("--profile is only valid with package")
try:
    manifest = json.loads((native / "mod_info.json").read_text(encoding="utf-8-sig"))
    if not isinstance(manifest, list) or len(manifest) != 1:
        raise ValueError("Expected one manifest record")
    for path in native.rglob("*.json"):
        if not isinstance(json.loads(path.read_text(encoding="utf-8-sig")), list):
            raise ValueError(f"Expected record array: {path}")
    print("Source input checks passed")
    projects = list((root / "src").glob("*/*.csproj"))
    plugin = None
    if args.command != "check" and projects:
        if not args.game_dir:
            raise ValueError("Plugin builds require --game-dir")
        configuration = "Debug" if args.profile == "testing" else "Release"
        subprocess.run(["dotnet", "build", str(projects[0]), "--configuration", configuration, f"--property:GameDir={Path(args.game_dir).resolve()}"], check=True, cwd=root)
        plugin = projects[0].parent / "bin" / configuration / "net472" / f"{name}.dll"
        if not plugin.is_file():
            raise ValueError(f"Missing built plugin: {plugin}")
    if args.command == "build" and not projects:
        print(f"{name} is data-only; no compilation is needed")
    if args.command == "package":
        output = root / "dist" / args.profile / name
        if output.exists():
            shutil.rmtree(output)
        target = output if args.profile == "workshop" else output / "Ostranauts_Data/Mods" / name
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copytree(native, target)
        if plugin:
            destination = output / "BepInEx/plugins"
            destination.mkdir(parents=True)
            shutil.copy2(plugin, destination / plugin.name)
        print(f"Package inspected: {output}")
except (OSError, ValueError, json.JSONDecodeError, subprocess.CalledProcessError) as error:
    sys.exit(f"Error: {error}")
