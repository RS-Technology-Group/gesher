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
| `/usr/share/applications/dev.gesher.App.desktop` | App launcher (`Name=Gesher`, `Icon=gesher`) | No |
| `/usr/share/icons/hicolor/*/apps/gesher.png` | App icon PNGs 16–512 | No |
| `/usr/share/icons/hicolor/scalable/apps/gesher.svg` | App icon SVG (monoline 7c) | No |
| `/usr/share/icons/hicolor/symbolic/apps/gesher-symbolic.svg` | Symbolic icon | No |
| `/etc/apparmor.d/gesher.daemon` | AppArmor (complain) | Loaded if AppArmor present |
| `/etc/apparmor.d/gesher.app` | AppArmor (complain) | Loaded if AppArmor present |

`postinst` does not download anything, does not change BlueZ, and does not start pairing.
On `purge`, message bodies are never on disk; registration files in the home directory are left for the user to delete.
