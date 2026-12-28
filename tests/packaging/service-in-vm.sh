#!/usr/bin/env bash
# Check the service and the enforced AppArmor profile on a disposable Ubuntu VM.
# Needs the installed package, bluez-test-tools and passwordless sudo. Never run it on a real desktop.
set -euo pipefail
trap 'echo "FAIL: line ${LINENO}: ${BASH_COMMAND}" >&2' ERR
if [[ "${1:-}" != --disposable-vm ]] || ! systemd-detect-virt --quiet --vm; then
  echo "usage, inside a disposable VM only: $0 --disposable-vm" >&2
  exit 2
fi
call() { busctl --user call dev.gesher.Daemon /dev/gesher/Session dev.gesher.Session1 "$@"; }
main_pid() { systemctl --user show gesher.service -p MainPID --value; }
helpers() { pgrep -fc /usr/lib/gesher/scripts/advertise-ancs-solicit.sh || true; }
profile=/etc/apparmor.d/gesher.daemon

# Virtual Bluetooth adapter.
sudo modprobe hci_vhci
systemctl is-active --quiet btvirt || sudo systemd-run --quiet --unit btvirt btvirt -l2
sleep 2
sudo systemctl start bluetooth
sleep 2
bluetoothctl show | grep -q 'Powered: yes'

echo "== Package configuration replaces an outdated loaded profile"
sudo apparmor_parser --replace --skip-cache <<'OLD'
#include <tunables/global>
profile gesher.daemon /usr/lib/gesher/Gesher.Daemon flags=(attach_disconnected,complain) {
  #include <abstractions/base>
  #include <abstractions/nameservice>
}
OLD
since="$(date +%s)"
systemctl --user restart gesher.service
sleep 4
journalctl --user -u gesher.service --since "@${since}" --no-pager -o cat | grep 'AppArmor policy prevents' > /dev/null
sudo dpkg-reconfigure gesher
systemctl --user reset-failed gesher.service
systemctl --user restart gesher.service
sleep 4
test "$(systemctl --user show gesher.service -p NRestarts --value)" = 0
call GetState > /dev/null

echo "== An empty state file does not stop the daemon"
systemctl --user stop gesher.service
: > ~/.config/gesher/notification-apps.json
systemctl --user start gesher.service
sleep 4
call GetState > /dev/null

echo "== First start with an empty home"
systemctl --user stop gesher.service
rm -rf ~/.config/gesher
sed 's/,complain)/)/' "${profile}" | sudo apparmor_parser --replace
since="$(date +%s)"
systemctl --user start gesher.service
sleep 4
systemctl --user is-active --quiet gesher.service
test "$(stat -c %a ~/.config/gesher)" = 700
test "$(stat -c %a "${XDG_RUNTIME_DIR}/gesher-obex")" = 700
grep -q 'gesher\.daemon.*(enforce)' "/proc/$(main_pid)/attr/current"
grep -Eq '^NoNewPrivs:\s+1' "/proc/$(main_pid)/status"
grep -Eq '^Seccomp:\s+2' "/proc/$(main_pid)/status"
if compgen -G "/tmp/dotnet-diagnostic-$(main_pid)-*" > /dev/null; then false; fi

echo "== Enrollment window starts and stops its helper"
call RequestConnect > /dev/null
call AcceptConsent > /dev/null
sleep 5
call GetState | grep -q WindowOpen
bluetoothctl show | grep -q 'Alias: Gesher-'
test "$(helpers)" -ge 1
call CancelEnrollment > /dev/null
sleep 4
test "$(helpers)" = 0
if bluetoothctl show | grep -q 'Alias: Gesher-'; then false; fi
call SetDesktopBanners bb true true > /dev/null
test "$(stat -c %a ~/.config/gesher/notification-apps.json)" = 600
test "$(call GetAutoReconnect)" = "b true"
call SetAutoReconnect b false > /dev/null
call SetReconnectPaused b true > /dev/null
systemctl --user restart gesher.service
sleep 4
test "$(call GetAutoReconnect)" = "b false"

echo "== No normal operation was denied"
if sudo journalctl -k --since "@${since}" --no-pager -o cat | grep 'apparmor="DENIED"' | grep gesher.daemon; then false; fi

echo "== The profile blocks personal files"
secret=~/gesher-vm-secret
echo synthetic > "${secret}"
if aa-exec -p gesher.daemon//tools -- /usr/bin/bash -c 'read -r _ < "$1"' _ "${secret}" 2> /dev/null; then false; fi
rm "${secret}"

sudo apparmor_parser --replace "${profile}"
systemctl --user restart gesher.service
echo "Service checks passed"
