# What the Gesher `.deb` installs

Decision (Fase 8): **framework-dependent** binaries + Ubuntu `dotnet-runtime-10.0` (host gets runtime security updates). NativeAOT deferred.

| Path | Role | Runs at install? |
| --- | --- | --- |
| `/usr/lib/gesher/Gesher.Daemon` | Session daemon | No — user enables unit |
| `/usr/lib/gesher/Gesher.App` | GTK UI | No |
| `/usr/lib/gesher/scripts/configure-ancs-ble.sh` | Optional root BLE prep | **No** — only if user runs `sudo` |
| `/usr/lib/gesher/scripts/configure-adapter-class.sh` | Optional adapter class | No |
| `/usr/lib/gesher/scripts/gesher-diagnose.sh` | Safe diagnose (versions/flags/counts) | No |
| `/usr/lib/systemd/user/gesher.service` | User unit for daemon | Reloaded only |
| `/usr/lib/systemd/user/gesher-app.service` | Optional background app | Reloaded only |
| `/usr/share/dbus-1/services/dev.gesher.App.service` | Lets a notification click start the closed app | No |
| `/usr/share/applications/dev.gesher.App.desktop` | App launcher (`Name=Gesher`, `Icon=gesher`) | No |
| `/usr/share/icons/hicolor/*/apps/gesher.png` | App icon PNGs 16–512 | No |
| `/usr/share/icons/hicolor/scalable/apps/gesher.svg` | App icon SVG (monoline 7c) | No |
| `/usr/share/icons/hicolor/symbolic/apps/gesher-symbolic.svg` | Symbolic icon | No |
| `/etc/apparmor.d/gesher.daemon` | AppArmor (complain), conffile | Loaded on install and upgrade, then at boot |
| `/etc/apparmor.d/gesher.app` | AppArmor (complain), conffile | Loaded on install and upgrade, then at boot |
| `/usr/share/doc/gesher/` | License, third-party notices and changelog | No |

`postinst` does not download anything, does not change BlueZ, and does not start pairing.
On `purge`, message bodies are never on disk; registration files in the home directory are left for the user to delete.

## Service handling

- Install reloads the systemd user managers of logged-in users. It does not enable or start Gesher.
- Install and upgrade load the two AppArmor profiles when AppArmor is active. This happens before any restart, because an older loaded profile can block the daemon on D-Bus.
- Upgrade restarts the units that a user enabled or is running. An active call or transfer is interrupted.
- Remove stops the units. Each user can clear a leftover enablement link with `systemctl --user disable gesher.service gesher-app.service`.

## Building and checking

```bash
scripts/build-deb.sh
tests/packaging/test-deb.sh artifacts/deb/gesher_<version>_amd64.deb
```

The build uses locked dependencies and versioned icons. Any Lintian error or warning fails it. Without Lintian it only warns, unless `RELEASE_CHECKS=1` is set, which also requires a clean Git tree. The test script needs Docker. It installs, upgrades, removes and purges the package in a container without network access. There are no Lintian overrides. See [releasing.md](releasing.md) for complete release candidates.

## Optional Bluetooth scripts

Both root scripts edit `/etc/bluetooth/main.conf` and restart the Bluetooth service. This affects the whole computer: every connected Bluetooth device disconnects briefly.

| Script | Changes | Backup |
| --- | --- | --- |
| `configure-adapter-class.sh` | `Class = 0x7c010c` (computer, laptop) | `main.conf.bak.gesher` |
| `configure-ancs-ble.sh` | `Class = 0x7c0408` (hands-free), `ControllerMode = dual`, `Experimental = true` | `main.conf.bak.gesher-ancs` |

- The scripts set different values for `Class`. The last one run wins.
- Other devices may see the computer as a hands-free unit. `Experimental` enables unstable BlueZ interfaces for all applications.
- Each backup is taken once, on the first run of that script. Restoring it discards later edits to the file. To undo both scripts, restore the backup from the one that ran first.
- The scripts refuse symbolic links. Removing the package does not revert these settings.
