# Troubleshooting

Run the safe diagnostic first (no personal content):

```bash
/usr/lib/gesher/scripts/gesher-diagnose.sh
# or from a clone:
./scripts/gesher-diagnose.sh
```

Paste the output into a bug report. Do not paste message bodies, contact names, or phone numbers.

## Common cases

| Symptom | Likely cause | What to try |
| --- | --- | --- |
| Status Disconnected, services Unavailable | Phone out of range or Bluetooth off | Bring phone close; unlock Bluetooth |
| Needs authorization while Connected | iPhone toggle off for that resource | Enable Sync Contacts / Show Message / Share System Notifications |
| No live notifications | LE link down (`LE.Connected=no`) | Re-run `configure-ancs-ble.sh`, forget/re-pair, keep Share System Notifications on |
| Contacts empty while Authorized | PBAP refused / Sync Contacts | Toggle Sync Contacts off/on; reconnect |
| No call audio | HFP / PipeWire | Keep phone connected; check `wpctl status` for bluez gateway during a call |
| iPhone shows no permission toggles | Adapter class not Computer/Laptop | `sudo …/configure-adapter-class.sh`, then reconnect |
| Enrollment fails passkey | No BlueZ agent | Open GNOME Settings → Bluetooth during pairing |

## What Gesher will not do

- Send SMS/iMessage from the notebook (v1).
- Keep history after the daemon restarts.
- Use MAP full inbox while iOS returns OBEX `0x43`.
