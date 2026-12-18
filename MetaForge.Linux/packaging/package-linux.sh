#!/usr/bin/env bash
set -euo pipefail

RID="${1:?Usage: package-linux.sh <linux-x64|linux-arm64> <publish-directory> [version]}"
PUBLISH_DIR="${2:?Missing publish directory}"
VERSION="${3:-2.0.0}"
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
STAGE="$ROOT_DIR/package-stage"
RPM_STAGE="$ROOT_DIR/rpm-package-stage"
OUT="$ROOT_DIR/packages"
APP="$STAGE/opt/metaforge"
ARCH="amd64"
RPM_ARCH="x86_64"

case "$RID" in
  linux-x64) ARCH="amd64"; RPM_ARCH="x86_64" ;;
  linux-arm64) ARCH="arm64"; RPM_ARCH="aarch64" ;;
  *) echo "Unsupported RID: $RID" >&2; exit 2 ;;
esac

test -x "$PUBLISH_DIR/MetaForge.Linux" || {
  echo "Published executable not found: $PUBLISH_DIR/MetaForge.Linux" >&2
  exit 1
}

rm -rf "$STAGE" "$RPM_STAGE"
mkdir -p "$APP" "$STAGE/usr/bin" "$STAGE/usr/share/applications" "$STAGE/usr/share/icons/hicolor/scalable/apps" "$OUT"
install -m 0755 "$PUBLISH_DIR/MetaForge.Linux" "$APP/MetaForge.Linux"
install -m 0755 /dev/stdin "$STAGE/usr/bin/metaforge" <<'LAUNCHER'
#!/usr/bin/env sh
exec /opt/metaforge/MetaForge.Linux "$@"
LAUNCHER
install -m 0644 "$ROOT_DIR/MetaForge.Linux/packaging/metaforge.desktop" "$STAGE/usr/share/applications/metaforge.desktop"
install -m 0644 "$ROOT_DIR/MetaForge.Linux/packaging/metaforge.svg" "$STAGE/usr/share/icons/hicolor/scalable/apps/metaforge.svg"

# Debian package
mkdir -p "$STAGE/DEBIAN"
cat > "$STAGE/DEBIAN/control" <<CONTROL
Package: metaforge
Version: $VERSION
Section: utils
Priority: optional
Architecture: $ARCH
Maintainer: MetaForge Project
Description: MetaForge metadata editor
 Edit file metadata with templates, batch tools, history and recovery, and file analysis.
Depends: libc6, libgcc-s1, libstdc++6, libfontconfig1, libfreetype6, libx11-6, libice6, libsm6, libxrender1, libxcursor1, libxrandr2, libxi6, libxinerama1, libxkbcommon0, libgl1
CONTROL
dpkg-deb --root-owner-group --build "$STAGE" "$OUT/MetaForge-$VERSION-$RID.deb"

# RPM package: stage only runtime files, never Debian control metadata.
mkdir -p "$RPM_STAGE"
cp -a "$STAGE/opt" "$STAGE/usr" "$RPM_STAGE/"
RPM_TOP="$ROOT_DIR/rpmbuild"
rm -rf "$RPM_TOP"
mkdir -p "$RPM_TOP"/{BUILD,BUILDROOT,RPMS,SOURCES,SPECS,SRPMS}
tar -czf "$RPM_TOP/SOURCES/metaforge-$VERSION.tar.gz" -C "$RPM_STAGE" .
cat > "$RPM_TOP/SPECS/metaforge.spec" <<SPEC
Name:           metaforge
Version:        $VERSION
Release:        1
Summary:        MetaForge metadata editor
License:        MIT
BuildArch:      $RPM_ARCH
Requires:       glibc, libgcc, libstdc++, fontconfig, freetype, libX11, libICE, libSM, libXrender, libXcursor, libXrandr, libXi, libXinerama, libxkbcommon, mesa-libGL
Source0:        metaforge-$VERSION.tar.gz

%description
View and edit embedded metadata in images and PDF files, and audio tags.

%prep
%setup -q -c -T
tar -xzf %{SOURCE0}

%build

%install
mkdir -p %{buildroot}
cp -a . %{buildroot}/

%files
/opt/metaforge/MetaForge.Linux
/usr/bin/metaforge
/usr/share/applications/metaforge.desktop
/usr/share/icons/hicolor/scalable/apps/metaforge.svg
SPEC
# Do not generate an automatic debuginfo subpackage for this self-contained application.
rpmbuild --target "$RPM_ARCH" --define "_topdir $RPM_TOP" --define "debug_package %{nil}" -bb "$RPM_TOP/SPECS/metaforge.spec"
find "$RPM_TOP/RPMS" -type f -name '*.rpm' -exec cp {} "$OUT/MetaForge-$VERSION-$RID.rpm" \;

echo "Created packages:"
ls -lh "$OUT/MetaForge-$VERSION-$RID.deb" "$OUT/MetaForge-$VERSION-$RID.rpm"
