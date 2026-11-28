#!/bin/sh
# Kullanim: packaging/deb/build-deb.sh <surum> [amd64|arm64]   (repo kokunden calistir)
set -e
VER="${1:?surum gerekli}"; ARCH="${2:-amd64}"; RID=linux-x64; [ "$ARCH" = arm64 ] && RID=linux-arm64
OUT=build/deb; PKG="$OUT/riven-launcher_${VER}_${ARCH}"; rm -rf "$PKG"; mkdir -p "$PKG/DEBIAN" "$PKG/opt/riven-launcher" "$PKG/usr/bin" "$PKG/usr/share/applications" "$PKG/usr/share/pixmaps"
cmake -S core -B build/core -DCMAKE_BUILD_TYPE=Release && cmake --build build/core --config Release
dotnet publish app/RivenLauncher.csproj -c Release -r "$RID" --self-contained true -p:PublishSingleFile=false -o "$PKG/opt/riven-launcher"
cp build/core/libriven_core.so "$PKG/opt/riven-launcher/"
cp riven.ico "$PKG/opt/riven-launcher/riven.ico"
cat > "$PKG/usr/bin/riven-launcher" <<'X'
#!/bin/sh
exec /opt/riven-launcher/RivenLauncher "$@"
X
chmod 755 "$PKG/usr/bin/riven-launcher" "$PKG/opt/riven-launcher/RivenLauncher"
cat > "$PKG/usr/share/applications/riven-launcher.desktop" <<X
[Desktop Entry]
Name=Riven Launcher
Comment=Minecraft launcher
Exec=riven-launcher
Icon=riven-launcher
Terminal=false
Type=Application
Categories=Game;
X
cp web/favicon-512.png "$PKG/usr/share/pixmaps/riven-launcher.png" 2>/dev/null || true
cat > "$PKG/DEBIAN/control" <<X
Package: riven-launcher
Version: $VER
Architecture: $ARCH
Maintainer: Riven <noreply@example.com>
Depends: libwebkit2gtk-4.1-0 | libwebkit2gtk-4.0-37, libgtk-3-0, zlib1g, libc6
Recommends: xdg-utils
Description: Riven Launcher
 Instance'li, Modrinth entegrasyonlu Minecraft launcher (C# + C++).
X
dpkg-deb --build --root-owner-group "$PKG" "$OUT/RivenLauncher_${VER}_${ARCH}.deb"
echo "-> $OUT/RivenLauncher_${VER}_${ARCH}.deb"
