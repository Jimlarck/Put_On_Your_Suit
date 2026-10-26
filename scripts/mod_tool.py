import argparse
import json
import os
import subprocess
import sys
from pathlib import Path
from xml.etree import ElementTree
from zipfile import ZIP_DEFLATED, ZipFile

root = Path(__file__).resolve().parents[1]
name = "PutOnYourSuit"
native = root / "mods" / name
project = root / "src" / name / f"{name}.csproj"

# Home folders on Linux (also through a container's /run/host), macOS and Windows, in lower case, matched against
# every file in the install ZIP.
leak_markers = (b"/home/", b"/users/", b"\\users\\")

parser = argparse.ArgumentParser(description="Build a local mod install ZIP.")
parser.add_argument("command", choices=("build", "check"))
parser.add_argument("--game-dir", default=os.environ.get("OSTRANAUTS_GAME_DIR"))
parser.add_argument("--output-dir", type=Path, help="Output directory (default: release/<version>)")
args = parser.parse_args()
try:
    manifest = json.loads((native / "mod_info.json").read_text(encoding="utf-8-sig"))
    if not isinstance(manifest, list) or len(manifest) != 1:
        raise ValueError("Expected one manifest record")
    version = manifest[0]["strModVersion"]
    project_version = ElementTree.parse(project).findtext("./PropertyGroup/Version")
    if version != project_version:
        raise ValueError(f"Manifest version {version} does not match project version {project_version}")
    tag = os.environ.get("CI_COMMIT_TAG")
    if tag and tag.removeprefix("v") != version:
        raise ValueError(f"Release tag {tag} does not match manifest version {version}")
    changelog = (root / "CHANGELOG.md").read_text(encoding="utf-8").splitlines()
    heading = f"## {version}"
    if heading not in changelog:
        raise ValueError(f"CHANGELOG.md has no '{heading}' section")
    start = changelog.index(heading) + 1
    end = next((i for i in range(start, len(changelog)) if changelog[i].startswith("## ")), len(changelog))
    notes = "\n".join(changelog[start:end]).strip()
    if not notes:
        raise ValueError(f"CHANGELOG.md's '{heading}' section is empty")
    for path in native.rglob("*.json"):
        if not isinstance(json.loads(path.read_text(encoding="utf-8-sig")), list):
            raise ValueError(f"Expected record array: {path}")
    # Placeholder text has to be replaced before anything is released. Local test builds only get a warning.
    placeholders = [str(path.relative_to(root)) for path in sorted(native.rglob("*"))
                    if path.suffix in (".json", ".md", ".txt") and "TODO" in path.read_text(encoding="utf-8-sig")]
    if placeholders:
        message = "Placeholder text (TODO) left in " + ", ".join(placeholders)
        if tag:
            raise ValueError(message)
        print(f"Warning: {message}")
    print("Source checks passed")
    if args.command == "build":
        if not args.game_dir:
            raise ValueError("Plugin builds require --game-dir")
        build_command = [
            "dotnet", "build", str(project),
            "--configuration", "Release",
            f"--property:GameDir={Path(args.game_dir).resolve()}",
        ]
        subprocess.run(build_command, check=True, cwd=root)
        plugin = project.parent / "bin" / "Release" / "net472" / f"{name}.dll"
        if not plugin.is_file():
            raise ValueError(f"Missing built plugin: {plugin}")
        output_dir = args.output_dir or root / "release" / version
        output = output_dir.resolve() / f"{name}_{version}-release.zip"
        output.parent.mkdir(parents=True, exist_ok=True)
        with ZipFile(output, "w", compression=ZIP_DEFLATED) as archive:
            for path in sorted(native.rglob("*")):
                if path.is_file():
                    archive.write(path, Path("Ostranauts_Data/Mods") / name / path.relative_to(native))
            archive.write(plugin, Path("BepInEx/plugins") / plugin.name)
        # Built files can carry the build machine's folders (a DLL's debug path, for one), and none may leave it.
        with ZipFile(output) as archive:
            leaks = [f"{member} ({marker.decode()})" for member in archive.namelist()
                     for marker in leak_markers if marker in archive.read(member).lower()]
        if leaks:
            output.unlink()
            raise ValueError("Local paths in the install ZIP: " + ", ".join(leaks))
        if os.environ.get("CI_JOB_ID"):
            artifact_path = output.relative_to(root).as_posix()
            artifact_url = f"{os.environ['CI_PROJECT_URL']}/-/jobs/{os.environ['CI_JOB_ID']}/artifacts/raw/{artifact_path}"
            (output.parent / "release.env").write_text(
                f"INSTALL_ZIP_NAME={output.name}\nINSTALL_ZIP_URL={artifact_url}\n",
                encoding="utf-8",
            )
            (output.parent / "release_notes.md").write_text(
                f"{notes}\n\nInstall ZIP built from {os.environ['CI_COMMIT_SHA']}. "
                "See the repository README for installation instructions.\n",
                encoding="utf-8",
            )
        print(f"Install ZIP created: {output}")
except (OSError, ValueError, subprocess.CalledProcessError) as error:
    sys.exit(f"Error: {error}")
