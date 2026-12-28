#!/usr/bin/env bash
set -euo pipefail
trap 'echo "FAIL: line ${LINENO}: ${BASH_COMMAND}" >&2' ERR
test -f /.dockerenv
deb=/input/gesher.deb
work="$(mktemp -d)"
step() { echo "== $*"; }

step "Lintian"
cp "${deb}" "${work}/gesher.deb"
chmod 0755 "${work}"
runuser -u nobody -- lintian --fail-on error,warning "${work}/gesher.deb"

step "Metadata and content"
test "$(dpkg-deb -f "${deb}" Homepage)" = https://github.com/RS-Technology-Group/gesher
dpkg-deb -c "${deb}" > "${work}/list"
if grep -E 'appsettings\.Development|packages\.lock|/home/' "${work}/list"; then false; fi
dpkg-deb -R "${deb}" "${work}/pkg"
if grep -rlaE '/home/[a-z]|([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}' "${work}/pkg"; then false; fi

# Simulate one logged-in user whose units are enabled, and record every call.
mkdir -p /run/systemd/system
cat > /usr/local/bin/systemctl <<'FAKE'
#!/bin/sh
case "$*" in
  *--version*) echo "systemd 259 (test)" ;;
  *"list-units user@"*) echo "user@1000.service loaded active running" ;;
  *is-enabled*) echo enabled ;;
  *is-active*) ;;
  *) echo "$*" >> /tmp/systemctl.log ;;
esac
FAKE
chmod 0755 /usr/local/bin/systemctl
ln -sf /usr/local/bin/systemctl /usr/bin/systemctl
printf '#!/bin/sh\nexit 0\n' > /usr/sbin/policy-rc.d
chmod 0755 /usr/sbin/policy-rc.d
log=/tmp/systemctl.log
# Containers have no AppArmor. Record profile loads and pass other calls to the real parser.
printf '#!/bin/sh\nexit 0\n' > /usr/local/sbin/aa-enabled
cat > /usr/local/sbin/apparmor_parser <<'FAKE'
#!/bin/sh
case "$*" in
  *--replace*) echo "apparmor $*" >> /tmp/systemctl.log ;;
  *) exec /usr/sbin/apparmor_parser "$@" ;;
esac
FAKE
chmod 0755 /usr/local/sbin/aa-enabled /usr/local/sbin/apparmor_parser
profiles_loaded() { test "$(grep -c '^apparmor .*/gesher\.\(daemon\|app\)$' "${log}")" = 2; }

step "Install"
: > "${log}"
dpkg -i "${deb}"
grep -q -- '--machine 1000@ daemon-reload' "${log}"
profiles_loaded
if grep -Eq ' (start|restart|enable) ' "${log}"; then false; fi
test "$(stat -c '%U %a' /usr/lib/gesher/Gesher.Daemon)" = "root 755"
desktop-file-validate /usr/share/applications/dev.gesher.App.desktop
apparmor_parser -Q -K /etc/apparmor.d/gesher.daemon /etc/apparmor.d/gesher.app
for unit in gesher gesher-app; do
  exe="$(sed -n 's/^ExecStart=\([^ ]*\).*/\1/p' "/usr/lib/systemd/user/${unit}.service")"
  test -x "${exe}"
  if ldd "${exe}" | grep 'not found'; then false; fi
done

step "Optional root scripts"
conf=/etc/bluetooth/main.conf
cp "${conf}" "${work}/original.conf"
/usr/lib/gesher/scripts/configure-adapter-class.sh
/usr/lib/gesher/scripts/configure-adapter-class.sh
grep -qx 'Class = 0x7c010c' "${conf}"
cmp "${conf}.bak.gesher" "${work}/original.conf"
cp "${conf}" "${work}/class.conf"
/usr/lib/gesher/scripts/configure-ancs-ble.sh > /dev/null
grep -qx 'ControllerMode = dual' "${conf}"
grep -qx 'Experimental = true' "${conf}"
cmp "${conf}.bak.gesher-ancs" "${work}/class.conf"
cp "${conf}.bak.gesher" "${conf}"
cmp "${conf}" "${work}/original.conf"
mv "${conf}" "${work}/target.conf"
ln -s "${work}/target.conf" "${conf}"
for script in configure-adapter-class configure-ancs-ble; do
  if "/usr/lib/gesher/scripts/${script}.sh" 2>/dev/null; then false; fi
done
cmp "${work}/target.conf" "${work}/original.conf"
rm "${conf}"
cp "${work}/original.conf" "${conf}"

step "Upgrade"
echo '# local change' >> /etc/apparmor.d/gesher.daemon
sed -i 's/^Version: .*/Version: 9999/' "${work}/pkg/DEBIAN/control"
dpkg-deb --root-owner-group --build "${work}/pkg" "${work}/new.deb" > /dev/null
: > "${log}"
dpkg -i "${work}/new.deb"
profiles_loaded
sed -n '/ restart gesher.service/,$p' "${log}" > "${work}/after-restart"
test -s "${work}/after-restart"
if grep '^apparmor' "${work}/after-restart"; then false; fi
if grep -Eq 'disable| stop ' "${log}"; then false; fi
grep -qx '# local change' /etc/apparmor.d/gesher.daemon

step "Remove and purge"
mkdir -p /root/.config/gesher
touch /root/.config/gesher/keep
: > "${log}"
dpkg -r gesher
grep -q -- '--machine 1000@ stop gesher-app.service gesher.service' "${log}"
test ! -e /usr/lib/gesher
dpkg -P gesher
test ! -e /etc/apparmor.d/gesher.daemon
test -e /root/.config/gesher/keep
echo "Package checks passed"
