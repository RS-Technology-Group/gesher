#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
sandbox="$(mktemp -d)"
trap 'rm -rf -- "$sandbox"' EXIT
export HOME="$sandbox" XDG_RUNTIME_DIR="$sandbox" PATH="$sandbox:$PATH"
for tool in python3 dpkg-query systemctl busctl wpctl pw-cli; do
  ln -s /bin/false "$sandbox/$tool"
done
cat > "$sandbox/bluetoothctl" <<'FAKE'
#!/bin/bash
echo "Controller 02:00:00:00:00:01"
echo "Name: PRIVATE_SAMPLE"
echo "Alias: PRIVATE_SAMPLE Powered: yes"
echo "Powered: yes"
FAKE
chmod +x "$sandbox/bluetoothctl"
cat > "$sandbox/gdbus" <<'FAKE'
#!/bin/bash
echo "CallStateChanged Ringing PRIVATE_SAMPLE"
FAKE
chmod +x "$sandbox/gdbus"
address=02:00:00:00:00:01
bash scripts/gesher-diagnose.sh > "$sandbox/support" 2>&1
grep -qx 'Powered: yes' "$sandbox/support"
if bash scripts/capture-call-audio.sh "$address" > "$sandbox/rejected" 2>&1; then exit 1; fi
bash scripts/watch-call.sh --private-debug "$address" > "$sandbox/monitor" 2>&1
if grep -Eq "PRIVATE_SAMPLE|$address" "$sandbox"/{support,monitor,rejected}; then exit 1; fi
test "$(stat -c %a "$sandbox"/gesher-call-audio.*)" = 600
grep -q PRIVATE_SAMPLE "$sandbox"/gesher-call-audio.*
