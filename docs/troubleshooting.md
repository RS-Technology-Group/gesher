# Troubleshooting

Start with the support diagnostic.

```bash
/usr/lib/gesher/scripts/gesher-diagnose.sh
# or from a clone:
./scripts/gesher-diagnose.sh
```

Review the output and remove identifiers before sharing. Do not paste message bodies, contact names, or phone numbers.

Developer call diagnostics require an explicit `--private-debug` flag followed by a Bluetooth address. They may change Bluetooth profiles and save sensitive reports under `XDG_RUNTIME_DIR`. Use synthetic test devices only. Delete reports after inspection and never attach them to issues.

## Common cases

| Symptom | Likely cause | What to try |
| --- | --- | --- |
| Status Disconnected, services Unavailable | Phone out of range or Bluetooth off | Bring the phone close and turn on Bluetooth |
| Needs authorization while Connected | iPhone toggle off for that resource | Enable Sync Contacts / Show Message / Share System Notifications |
| No live notifications | LE link down (`LE.Connected=no`) | Re-run `configure-ancs-ble.sh`, forget/re-pair, keep Share System Notifications on |
| Connected, but no new notifications | Notification subscription lost, or sharing turned off on the iPhone | Update to the latest build, which fixes a lost subscription. Check **Share System Notifications**, then disconnect and connect in Gesher |
| Notifications appear in Gesher but not on the desktop | App banners are off by default | Turn on **Settings → Desktop banners → Messages and apps** |
| Contacts empty while Authorized | PBAP refused / Sync Contacts | Toggle Sync Contacts off/on; reconnect |
| No call audio | HFP / PipeWire | Keep phone connected; check `wpctl status` for bluez gateway during a call |
| iPhone shows no permission toggles | Adapter class not Computer/Laptop | `sudo …/configure-adapter-class.sh`, then reconnect |
| Enrollment fails passkey | No BlueZ agent | Open GNOME Settings → Bluetooth during pairing |

## What Gesher will not do

- Send iMessage, group messages or attachments. The computer can only send SMS, and **Show Message Notifications** must be on.
- Keep history after the daemon restarts.
- Use MAP full inbox while iOS returns OBEX `0x43`.
