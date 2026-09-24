import argparse
import json
import os
import shutil
import subprocess
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[1]
name = "PutOnYourSuit"
native = root / "mods" / name
project = root / "src" / name / f"{name}.csproj"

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
    if not native.is_dir():
        raise ValueError(f"Missing native mod directory: {native}")
    if not project.is_file():
        raise ValueError(f"Missing plugin project: {project}")

    manifest = json.loads((native / "mod_info.json").read_text(encoding="utf-8-sig"))
    if not isinstance(manifest, list) or len(manifest) != 1:
        raise ValueError("Expected one manifest record")
    for path in native.rglob("*.json"):
        if not isinstance(json.loads(path.read_text(encoding="utf-8-sig")), list):
            raise ValueError(f"Expected record array: {path}")
    print("Source checks passed: required paths, manifest shape, and JSON arrays")
    plugin = None
    if args.command != "check":
        if not args.game_dir:
            raise ValueError("Plugin builds require --game-dir")
        configuration = "Debug" if args.profile == "testing" else "Release"
        build_command = [
            "dotnet", "build", str(project),
            "--configuration", configuration,
            f"--property:GameDir={Path(args.game_dir).resolve()}",
        ]
        subprocess.run(build_command, check=True, cwd=root)
        plugin = project.parent / "bin" / configuration / "net472" / f"{name}.dll"
        if not plugin.is_file():
            raise ValueError(f"Missing built plugin: {plugin}")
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
        print(f"Package created: {output}")
except (OSError, ValueError, json.JSONDecodeError, subprocess.CalledProcessError) as error:
    sys.exit(f"Error: {error}")
