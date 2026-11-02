# systemd security notes (`gesher.service`)

Run as the installing user:

```bash
systemd-analyze security --user gesher.service
```

## Current hardening

| Setting | Value | Why |
| --- | --- | --- |
| `NoNewPrivileges` | true | Blocks privilege escalation |
| `PrivateTmp` | true | Isolates `/tmp` |
| `ProtectSystem` | strict | Read-only OS trees |
| `ProtectHome` | read-only | Home read-only except listed paths |
| `ReadWritePaths` | `~/.config/gesher`, `~/.local/share/gesher` | Registration + catalog only |
| `RestrictAddressFamilies` | `AF_UNIX` | D-Bus / BlueZ sockets only (no IP) |
| `LimitCORE` | 0 | No core dumps with session content |

## Accepted exceptions (pre-1.0)

- No `ProtectKernelTunables` / `SystemCallFilter` yet — .NET runtime needs a broader surface; tighten after NativeAOT or a dedicated runtime filter list.
- Bluetooth still goes through system BlueZ over D-Bus; AppArmor profile in `packaging/apparmor/` is the next layer.
- Meta for v1: no CRITICAL findings from `systemd-analyze security`; document remaining EXPOSED items here when the unit is installed system-wide.
