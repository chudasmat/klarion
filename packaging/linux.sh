#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
export AVALONIA_TELEMETRY_OPTOUT=1
if [[ ${1:-} != --no-build ]]; then
  dotnet publish Klarion.csproj -c Release -r linux-x64 --self-contained true -o build/linux-x64
fi
mkdir -p dist build
stage=$(mktemp -d)
trap 'rm -rf -- "$stage"' EXIT
desktop=$stage/klarion.desktop
cat > "$desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=Klarion
Comment=Local sticky notes and checklists
Categories=Office;Utility;
Icon=klarion
Exec=klarion
Terminal=false
StartupWMClass=Klarion
EOF
deb=$stage/deb
mkdir -p "$deb"/{DEBIAN,usr/bin,usr/lib/klarion}
cp -r build/linux-x64/. "$deb/usr/lib/klarion/"
find "$deb/usr/lib/klarion" -type f -exec chmod 644 {} +
find "$deb/usr/lib/klarion" -type d -exec chmod 755 {} +
chmod 755 "$deb/usr/lib/klarion/Klarion"
ln -s ../lib/klarion/Klarion "$deb/usr/bin/klarion"
install -Dm644 "$desktop" "$deb/usr/share/applications/klarion.desktop"
install -Dm644 assets/Klarion.png "$deb/usr/share/icons/hicolor/256x256/apps/klarion.png"
cat > "$deb/DEBIAN/control" <<'EOF'
Package: klarion
Version: 2.0.0
Section: utils
Priority: optional
Architecture: amd64
Maintainer: Klarion maintainers
Depends: libc6, libstdc++6, libgcc-s1, zlib1g, libssl3 | libssl3t64, libfontconfig1, libx11-6, libx11-xcb1, libxext6, libxi6, libxrender1, libxcursor1, libxrandr2, libxinerama1, libice6, libsm6, libxtst6, libicu78 | libicu76 | libicu74 | libicu72 | libicu70
Description: Desktop sticky notes and checklists with local storage
EOF
dpkg-deb --root-owner-group -Zxz -z4 --build "$deb" dist/Klarion-linux-amd64.deb
app=$stage/AppDir
mkdir -p "$app"
cp -r "$deb/usr" "$app/"
cp assets/Klarion.png "$app/klarion.png"
ln -s klarion.png "$app/.DirIcon"
cp "$desktop" "$app/klarion.desktop"
cat > "$app/AppRun" <<'EOF'
#!/bin/sh
exec "$(dirname "$(readlink -f "$0")")/usr/lib/klarion/Klarion" "$@"
EOF
chmod 755 "$app/AppRun"
# Refuse changed upstream runtimes until a maintainer verifies the new digest.
runtime=build/runtime-x86_64
if [[ ! -f $runtime ]]; then
  curl -fLsS https://github.com/AppImage/type2-runtime/releases/download/continuous/runtime-x86_64 -o "$runtime"
fi
echo "617aa77314d57c8b8e4fae9c3f0b35af7b30d5529cb69e98f64f92510ed98a46  $runtime" | sha256sum -c -
mksquashfs "$app" "$stage/app.squashfs" -root-mode 755 -noappend -no-progress -all-root -comp zstd -Xcompression-level 14 -processors 2
cat "$runtime" "$stage/app.squashfs" > dist/Klarion-linux-x86_64.AppImage
chmod +x dist/Klarion-linux-x86_64.AppImage
