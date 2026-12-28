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

The `gesher.daemon` profile can limit file access on Ubuntu. In enforce mode it allows the daemon's own configuration, transfer directory and helper commands. It blocks other personal files, `/tmp`, IP sockets and other programs. It does not restrict which D-Bus services the daemon may contact.

The package ships both profiles in complain mode, which logs and does not block. Keep it that way until contacts, messages and calls have been tested with a phone while enforcing. To try the daemon profile:

```bash
sudo sed -i 's/,complain)/)/' /etc/apparmor.d/gesher.daemon
sudo apparmor_parser --replace /etc/apparmor.d/gesher.daemon
systemctl --user restart gesher.service
```

Check for blocked operations with `sudo journalctl -k | grep gesher.daemon`. Reverse the edit and repeat the last two commands to return to complain mode. The `gesher.app` profile is an untested draft. Do not enforce it.

## Repeating the check

`tests/packaging/service-in-vm.sh --disposable-vm` checks the unit and the enforced daemon profile with a virtual Bluetooth adapter. It has no phone, so it does not cover contacts, messages, calls or GNOME.
