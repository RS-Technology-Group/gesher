#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
if [[ -z "${VERSION:-}" ]]; then
  VERSION="$(sed -n 's/.*<Version>\([^<]*\)<\/Version>.*/\1/p' "${ROOT}/Directory.Build.props" | head -n1)"
fi
VERSION="${VERSION:-0.1.0}"
ARCH="${ARCH:-amd64}"
STAGE="${ROOT}/artifacts/deb/gesher_${VERSION}_${ARCH}"
OUT="${ROOT}/artifacts/deb"

rm -rf "${STAGE}"
mkdir -p \
  "${STAGE}/DEBIAN" \
  "${STAGE}/usr/lib/gesher/scripts" \
  "${STAGE}/usr/lib/systemd/user" \
  "${STAGE}/usr/share/applications" \
  "${STAGE}/etc/apparmor.d"

echo "Publishing framework-dependent binaries..."
dotnet publish "${ROOT}/src/Gesher.Daemon/Gesher.Daemon.csproj" -c Release -r linux-x64 --self-contained false -p:PathMap="${ROOT}=/_" -o "${STAGE}/usr/lib/gesher"
dotnet publish "${ROOT}/src/Gesher.App/Gesher.App.csproj" -c Release -r linux-x64 --self-contained false -p:PathMap="${ROOT}=/_" -o "${STAGE}/usr/lib/gesher"

install -m 0755 "${ROOT}/scripts/configure-ancs-ble.sh" "${STAGE}/usr/lib/gesher/scripts/configure-ancs-ble.sh"
install -m 0755 "${ROOT}/scripts/advertise-ancs-solicit.sh" "${STAGE}/usr/lib/gesher/scripts/advertise-ancs-solicit.sh"
install -m 0755 "${ROOT}/scripts/configure-adapter-class.sh" "${STAGE}/usr/lib/gesher/scripts/configure-adapter-class.sh"
install -m 0755 "${ROOT}/scripts/gesher-diagnose.sh" "${STAGE}/usr/lib/gesher/scripts/gesher-diagnose.sh"

sed \
  -e 's|%h/.local/share/gesher/Gesher.Daemon|/usr/lib/gesher/Gesher.Daemon|' \
  -e 's|WorkingDirectory=%h/.local/share/gesher|WorkingDirectory=/usr/lib/gesher|' \
  "${ROOT}/packaging/systemd/gesher.service" > "${STAGE}/usr/lib/systemd/user/gesher.service"
sed 's|%h/.local/share/gesher/Gesher.App|/usr/lib/gesher/Gesher.App|' \
  "${ROOT}/packaging/systemd/gesher-app.service" > "${STAGE}/usr/lib/systemd/user/gesher-app.service"

install -m 0644 "${ROOT}/packaging/usr/share/applications/dev.gesher.App.desktop" \
  "${STAGE}/usr/share/applications/dev.gesher.App.desktop"
install -m 0644 "${ROOT}/packaging/apparmor/gesher.daemon" "${STAGE}/etc/apparmor.d/gesher.daemon"
install -m 0644 "${ROOT}/packaging/apparmor/gesher.app" "${STAGE}/etc/apparmor.d/gesher.app"

echo "Installing icons..."
if [[ -x /tmp/gesher-icon-venv/bin/python ]]; then
  /tmp/gesher-icon-venv/bin/python "${ROOT}/scripts/render-icons.py"
elif python3 -c 'import cairosvg' >/dev/null 2>&1; then
  python3 "${ROOT}/scripts/render-icons.py"
elif command -v rsvg-convert >/dev/null 2>&1; then
  python3 "${ROOT}/scripts/render-icons.py"
else
  echo "warn: cairosvg/rsvg-convert missing; packing existing PNGs only" >&2
fi
while IFS= read -r -d '' icon; do
  rel="${icon#"${ROOT}/packaging/icons/"}"
  dest="${STAGE}/usr/share/icons/${rel}"
  mkdir -p "$(dirname "${dest}")"
  install -m 0644 "${icon}" "${dest}"
done < <(find "${ROOT}/packaging/icons" -type f \( -name '*.png' -o -name '*.svg' \) -print0)

# Stale build output can still embed the local checkout path.
if grep -rqaF "${ROOT}/" "${STAGE}"; then
  echo "error: package contains the local build path; clean bin/obj and retry" >&2
  exit 1
fi

SIZE_KB="$(du -sk "${STAGE}/usr" | awk '{print $1}')"
cat > "${STAGE}/DEBIAN/control" <<EOF
Package: gesher
Version: ${VERSION}
Section: misc
Priority: optional
Architecture: ${ARCH}
Maintainer: RS Technology Group <security@rsouza.dev>
Depends: dotnet-runtime-10.0, bluez, bluez-obexd, libgtk-4-1, libadwaita-1-0
Recommends: pipewire, wireplumber
Installed-Size: ${SIZE_KB}
Homepage: https://github.com/rs-technology/gesher
Description: iPhone Bluetooth bridge for Linux (daemon + GTK app)
 Framework-dependent .NET 10 package. No network used at install time.
EOF

install -m 0755 "${ROOT}/packaging/debian/postinst" "${STAGE}/DEBIAN/postinst"
install -m 0755 "${ROOT}/packaging/debian/prerm" "${STAGE}/DEBIAN/prerm"
install -m 0755 "${ROOT}/packaging/debian/postrm" "${STAGE}/DEBIAN/postrm"

mkdir -p "${OUT}"
DEB="${OUT}/gesher_${VERSION}_${ARCH}.deb"
dpkg-deb --root-owner-group --build "${STAGE}" "${DEB}"
echo "Built ${DEB}"
set +o pipefail
dpkg-deb -c "${DEB}" | head -40
set -o pipefail

if command -v lintian >/dev/null 2>&1; then
  echo "Running lintian..."
  lintian --no-tag-display-limit "${DEB}" || true
else
  echo "lintian not installed; skip (apt install lintian)"
fi
