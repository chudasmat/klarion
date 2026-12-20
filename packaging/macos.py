"""Bundle a self-contained macOS publish. On a Mac, also ad-hoc sign and make a DMG."""
from pathlib import Path
from tempfile import TemporaryDirectory
import argparse
import os
import platform
import plistlib
import shutil
import struct
import subprocess
import zipfile

root = Path(__file__).resolve().parents[1]
os.chdir(root)
parser = argparse.ArgumentParser()
parser.add_argument("rid", choices=("osx-arm64", "osx-x64"))
parser.add_argument("--no-build", action="store_true")
args = parser.parse_args()
out = root / "build" / args.rid
dist = root / "dist"
dist.mkdir(exist_ok=True)
name = "Klarion-" + args.rid
if not args.no_build:
    subprocess.run(["dotnet", "publish", "Klarion.csproj", "-c", "Release", "-r", args.rid,
                    "--self-contained", "true", "-o", out], check=True)

with TemporaryDirectory() as temp:
    image = Path(temp) / "image"
    bundle = image / "Klarion.app"
    contents = bundle / "Contents"
    binaries = contents / "MacOS"
    resources = contents / "Resources"
    resources.mkdir(parents=True)
    shutil.copytree(out, binaries)
    expected = 0x0100000C if args.rid == "osx-arm64" else 0x01000007
    if struct.unpack_from("<II", (binaries / "Klarion").read_bytes()) != (0xfeedfacf, expected):
        raise ValueError("Incorrect app host architecture")
    for f in binaries.rglob("*"):
        f.chmod(0o755 if f.is_dir() or f.name in ("Klarion", "createdump") or f.suffix == ".dylib" else 0o644)
    png = (root / "assets/Klarion.png").read_bytes()
    (resources / "Klarion.icns").write_bytes(
        struct.pack(">4sI4sI", b"icns", len(png)+16, b"ic08", len(png)+8) + png)
    info = dict(CFBundleExecutable="Klarion", CFBundleName="Klarion", CFBundleDisplayName="Klarion",
                CFBundleIdentifier="app.klarion.notes", CFBundlePackageType="APPL",
                CFBundleIconFile="Klarion.icns", CFBundleInfoDictionaryVersion="6.0",
                CFBundleShortVersionString="2.0.0", CFBundleVersion="2.0.0",
                NSHighResolutionCapable=True, LSMinimumSystemVersion="14.0")
    (contents / "Info.plist").write_bytes(plistlib.dumps(info))
    if platform.system() == "Darwin":
        for f in [*binaries.glob("*.dylib"), binaries/"Klarion", bundle]:
            subprocess.run(["codesign", "--force", "--sign", "-", str(f)], check=True)
        subprocess.run(["codesign", "--verify", "--deep", "--strict", str(bundle)], check=True)
        (image / "Applications").symlink_to("/Applications")
        subprocess.run(["hdiutil", "create", "-ov", "-format", "UDZO", "-volname", "Klarion",
                        "-srcfolder", str(image), str(dist / (name + ".dmg"))], check=True)
    archive = dist / (name + ".zip")
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as z:
        for f in sorted(bundle.rglob("*")):
            if f.is_file():
                z.write(f, f.relative_to(image))
    with zipfile.ZipFile(archive) as z:
        path = "Klarion.app/Contents/"
        assert plistlib.loads(z.read(path + "Info.plist")) == info
        assert z.getinfo(path + "MacOS/Klarion").external_attr >> 16 & 0o111
        assert z.testzip() is None
    print(f"Verified {archive}")
