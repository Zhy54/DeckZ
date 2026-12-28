"""Run on Windows with Python 3.10+ after building DeckZ x64.

python Packaging/compact.py <clean self-contained build folder> <new output folder>
The input must include the compiled XAML and the PRI file.
"""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

PROJECT = Path(__file__).resolve().parents[1]
MUI = {"microsoft.ui.xaml.dll.mui", "microsoft.ui.xaml.phone.dll.mui"}


def package(source: Path, target: Path):
    if target.exists() or target.is_relative_to(source):
        raise ValueError("Choose a new output directory outside the build tree")
    for name in ("DeckZ.exe", "DeckZ.dll", "DeckZ.pri", "MainWindow.xbf",
                 "SettingsWindow.xbf", "App.xbf", "Resources/icon.ico", "hostfxr.dll"):
        if not (source / name).is_file():
            raise FileNotFoundError(source / name)
    languages = {p.parent.name.lower() for p in (source / "Strings").glob("*/Resources.resw")}
    if "en-us" not in languages:
        raise ValueError("Missing fallback language")
    compiler = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    target.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=target.parent) as temp:
        root = Path(temp) / "package"
        app = root / "app"
        for file in source.rglob("*"):
            if not file.is_file():
                continue
            rel = file.relative_to(source)
            if any(part.lower() in {"usercache", "userdata", "usersettings.json", "tabs.json"}
                   for part in rel.parts):
                raise ValueError("Use a clean build without user data")
            # Only exclude the SDK's two resource files, never whole directories.
            if (len(rel.parts) == 2 and file.name.lower() in MUI
                    and file.parent.name.lower() not in languages):
                continue
            if file.suffix.lower() == ".pdb":
                continue
            dest = app / rel
            dest.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(file, dest)
        for name in ("LICENSE", "NOTICE.txt"):
            shutil.copy2(PROJECT / name, app / name)
        subprocess.run([str(compiler), "/nologo", "/target:winexe", "/platform:x64",
                        "/optimize+", "/reference:System.Runtime.Serialization.dll",
                        "/win32icon:" + str(app / "Resources/icon.ico"),
                        "/out:" + str(root / "DeckZ.exe"),
                        str(PROJECT / "Packaging/PortableEntry.cs"),
                        str(PROJECT / "DeckZ/Classes/WinXAvailability.cs")], check=True)
        (root / "deckz-show-v1.flag").touch()
        (root / "deckz-show-v2.flag").touch()
        # Wire namespace, independent of the product version. See ProfileLocation.Resolve.
        (root / "deckz-shelf-v1.flag").write_text("Beta1024.6", encoding="ascii")
        (app / "deckz-test-profile").touch()
        shutil.copy2(root / "DeckZ.exe", root / "DeckZ-1.0.2.4-beta.10.exe")
        root.rename(target)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("target", type=Path)
    args = parser.parse_args()
    package(args.source.resolve(), args.target.resolve())
