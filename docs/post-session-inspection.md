# Post-session inspection (no content on disk)

Goal: after a normal Gesher session, confirm message/notification **content** was not persisted. Registration metadata alone is expected.

## Commands (adapt paths)

```bash
# Registration store only (expect small JSON / no bodies)
find "${XDG_DATA_HOME:-$HOME/.local/share}/gesher" -type f 2>/dev/null
find "$HOME/.config/gesher" -type f 2>/dev/null

# Grep for unlikely SMS fragments you sent as test (use synthetic strings only)
rg -n "SYNTHETIC_GESHER_PROBE" "${XDG_DATA_HOME:-$HOME/.local/share}/gesher" "$HOME/.config/gesher" 2>/dev/null || true

# Daemon log (dev) / journal
tail -n 50 /tmp/gesher-daemon.log 2>/dev/null
journalctl --user -u gesher --since "1 hour ago" --no-pager 2>/dev/null | head
```

## Pass criteria

- [x] No files hold notification titles/bodies or SMS text from the session. *(24/10/2026: only `~/.config/gesher/phone-registration.json`)*
- [x] Phone registration file has device id hash + display name keys only (`DeviceIdHash`, `DisplayName`).
- [x] Log lines are operational (HFP ready, host started), not message content.

## Last run

Date: 2026-10-24 · Result: **Pass** · Runner: agent terminal
