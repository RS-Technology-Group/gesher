# Service hardening notes

## What the user unit enforces

| Setting | Effect |
| --- | --- |
| `RestrictAddressFamilies=AF_UNIX` | No IP, Bluetooth or netlink sockets. Bluetooth goes through BlueZ over D-Bus |
| `NoNewPrivileges`, `RestrictSUIDSGID`, `RestrictNamespaces`, `LockPersonality` | No privilege gain, setuid files, new namespaces or execution domains |
| `SystemCallFilter=@system-service`, minus `@privileged` | Blocks debugging, module, clock, raw I/O and similar calls |
| `ConfigurationDirectory`, `RuntimeDirectory`, `UMask=0077` | Private configuration and transfer directories, created on first start |
| `LimitCORE=0`, `DOTNET_EnableDiagnostics=0` | No core dumps and no .NET diagnostics socket |

Helper commands started by the daemon (`bluetoothctl`, `wpctl`, `pw-cli`) inherit these limits.

## What default Ubuntu does not enforce

`PrivateTmp`, `ProtectSystem` and `ProtectHome` need user namespaces in a user service. Ubuntu 26.04 restricts those through `kernel.apparmor_restrict_unprivileged_userns=1`, and systemd starts the service without these protections and without failing. The daemon can then access every file the user can. The settings remain because they work where user namespaces are available. Do not lower the Ubuntu restriction to enable them.

`systemd-analyze --user security` reads the unit file. Its score does not show that these three settings are inactive.

`MemoryDenyWriteExecute` is not set because the .NET JIT needs executable memory. `RestrictRealtime` is not set because call audio may request real-time scheduling.

## AppArmor

| Profile | Mode | Effect |
| --- | --- | --- |
| `gesher.daemon` | Enforce | Allows the daemon's own configuration, transfer directory, app icons and helper commands. Blocks other personal files, `/tmp`, IP sockets and other programs |
| `gesher.app` | Complain | Logs what is not listed and does not block |

The daemon handles data that comes from the phone, so it is the one confined first. Its profile does not restrict which D-Bus services it may contact.

The app profile passed the same screens in enforce mode in a VM. It stays in complain mode because graphics drivers, themes and input methods differ between computers, and a missing rule would stop the window from opening. When enforced, the app can read image files in the home directory, because the user can pick one as an app icon.

If something stops working, check for blocked operations with `sudo journalctl -k | grep 'DENIED.*gesher'`. To stop blocking while you investigate:

```bash
sudo sed -i 's/flags=(attach_disconnected)/flags=(attach_disconnected,complain)/' /etc/apparmor.d/gesher.daemon
sudo apparmor_parser --replace /etc/apparmor.d/gesher.daemon
systemctl --user restart gesher.service
```

Reverse the edit and repeat the last two commands to block again.

## Repeating the check

`tests/packaging/service-in-vm.sh --disposable-vm` checks the unit and the daemon profile with a virtual Bluetooth adapter. It has no phone, so it does not cover contacts, messages, calls or GNOME.
