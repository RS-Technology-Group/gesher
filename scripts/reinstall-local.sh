#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DEB="${ROOT}/artifacts/deb/gesher_0.1.0_amd64.deb"

systemctl --user stop gesher.service gesher-app.service 2>/dev/null || true
systemctl --user disable gesher.service gesher-app.service 2>/dev/null || true
pkill -f '/usr/lib/gesher/Gesher' 2>/dev/null || true
pkill -f 'Gesher\.(App|Daemon)' 2>/dev/null || true

"${ROOT}/scripts/build-deb.sh"
test -f "${DEB}"

sudo apt remove -y gesher || true
sudo apt install -y --allow-downgrades "${DEB}"

systemctl --user daemon-reload
systemctl --user enable --now gesher.service
systemctl --user status gesher.service --no-pager -l || true

echo
echo "Abra pelo menu: Gesher"
echo "Ou: /usr/lib/gesher/Gesher.App"
