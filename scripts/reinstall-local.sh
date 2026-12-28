#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="$(sed -n 's/.*<Version>\([^<]*\)<\/Version>.*/\1/p' "${ROOT}/Directory.Build.props" | head -n1)"
test -n "${VERSION}"
DEB="${ROOT}/artifacts/deb/gesher_${VERSION}_amd64.deb"

VERSION="${VERSION}" "${ROOT}/scripts/build-deb.sh"
test -f "${DEB}"

systemctl --user stop gesher.service gesher-app.service 2>/dev/null || true
systemctl --user disable gesher.service gesher-app.service 2>/dev/null || true
pkill -f '/usr/lib/gesher/Gesher' 2>/dev/null || true
pkill -f 'Gesher\.(App|Daemon)' 2>/dev/null || true

sudo apt remove -y gesher || true
sudo apt install -y --allow-downgrades "${DEB}"

systemctl --user daemon-reload
systemctl --user enable --now gesher.service
systemctl --user status gesher.service --no-pager -l || true

echo
echo "Abra pelo menu: Gesher"
echo "Ou: /usr/lib/gesher/Gesher.App"
