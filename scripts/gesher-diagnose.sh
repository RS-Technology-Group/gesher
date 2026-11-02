#!/usr/bin/env bash
set -euo pipefail

echo "=== Gesher diagnose (no personal content) ==="
echo "date_utc: $(date -u +%Y-%m-%dT%H:%M:%SZ)"
echo "host: $(uname -srm)"
echo "pretty_name: $(. /etc/os-release 2>/dev/null; echo "${PRETTY_NAME:-unknown}")"

echo
echo "--- packages ---"
for pkg in bluez bluez-obexd libgtk-4-1 libadwaita-1-0 dotnet-runtime-10.0 pipewire; do
  if command -v dpkg-query >/dev/null 2>&1; then
    ver="$(dpkg-query -W -f='${Version}' "$pkg" 2>/dev/null || echo missing)"
    echo "$pkg: $ver"
  fi
done

echo
echo "--- bluetoothd ---"
if command -v bluetoothctl >/dev/null 2>&1; then
  bluetoothctl show 2>/dev/null | awk '
    /Controller/ {print}
    /Name:/ {print}
    /Alias:/ {print}
    /Powered:/ {print}
    /Discoverable:/ {print}
    /Class:/ {print}
  ' || true
fi

echo
echo "--- registered device (flags only) ---"
python3 - <<'PY' 2>/dev/null || echo "python3/dbus unavailable"
import json, os, dbus
reg = os.path.expanduser("~/.config/gesher/phone-registration.json")
print("registration_file:", "present" if os.path.isfile(reg) else "absent")
if os.path.isfile(reg):
    try:
        data = json.load(open(reg, encoding="utf-8"))
        print("registration_keys:", ",".join(sorted(data.keys())))
    except Exception:
        print("registration_keys: unreadable")
bus = dbus.SystemBus()
om = dbus.Interface(bus.get_object("org.bluez", "/"), "org.freedesktop.DBus.ObjectManager")
count = 0
for path, ifaces in om.GetManagedObjects().items():
    if "org.bluez.Device1" not in ifaces:
        continue
    count += 1
    d = ifaces["org.bluez.Device1"]
    print(
        f"device_{count}:",
        "paired=", bool(d.get("Paired", False)),
        "connected=", bool(d.get("Connected", False)),
        "services_resolved=", bool(d.get("ServicesResolved", False)),
        "uuids=", len(list(d.get("UUIDs", []))),
    )
    if "org.bluez.Bearer.LE1" in ifaces:
        print(f"device_{count}_le_connected=", bool(ifaces["org.bluez.Bearer.LE1"].get("Connected", False)))
print("bluez_device_objects:", count)
PY

echo
echo "--- gesher session (safe fields) ---"
python3 - <<'PY' 2>/dev/null || echo "session dbus unavailable"
import dbus
try:
    bus = dbus.SessionBus()
    obj = bus.get_object("dev.gesher.Daemon", "/dev/gesher/Session")
    iface = dbus.Interface(obj, "dev.gesher.Session1")
    # GetState returns a struct; unpack positionally without printing names
    # Order: Enrollment, TempName, SessionCode, RegName, PendingName,
    # PhoneConnected, WindowSec, AdapterClass, AdapterClassIsComputer,
    # ContactsAuth, MessagesAuth, NotificationsAuth, counts (see GesherSessionDBusHost)
    state = iface.GetState()
    print("enrollment_state:", str(state[0]))
    print("phone_connected:", bool(state[5]))
    print("window_seconds_remaining:", int(state[6]))
    print("adapter_class:", hex(int(state[7])))
    print("adapter_class_is_computer:", bool(state[8]))
    print("contacts_auth:", str(state[9]))
    print("messages_auth:", str(state[10]))
    print("notifications_auth:", str(state[11]))
    print("contact_count:", int(state[12]))
    print("message_count:", int(state[13]))
    print("notification_count:", int(state[14]))
except Exception as e:
    print("daemon:", type(e).__name__)
PY

echo
echo "--- systemd user ---"
systemctl --user is-active gesher.service 2>/dev/null || echo "gesher.service: n/a"
systemctl --user is-enabled gesher.service 2>/dev/null || true

echo
echo "=== end ==="
