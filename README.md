# Gesher

Secure Bluetooth bridge between one iPhone and a Linux notebook: contacts, notifications/messages (ANCS), and calls — **no cloud, no network, no message bodies on disk**.

**Status:** pre-1.0 / experimental. Do not use for high-risk data until the Fase 7 security review is public.

## Security (read first)

- One registered phone per notebook (1:1). Other paired phones are ignored.
- Contacts, messages, and notification text live **only in RAM** for the session. Disconnect, Forget, or restarting the daemon clears them.
- On disk: phone registration metadata under `~/.config/gesher` (no SMS/notification bodies).
- No telemetry. Gesher does not open network sockets for its own features.
- iPhone permissions are required: **Sync Contacts**, **Show Message Notifications**, **Share System Notifications** (Settings → Bluetooth → this computer).
- Optional root scripts only configure BlueZ (`configure-adapter-class.sh`, `configure-ancs-ble.sh`). The daemon never elevates.

See [SECURITY.md](SECURITY.md) for reporting vulnerabilities and data handling.

## Limits (honest)

| Feature | v1 behavior |
| --- | --- |
| Message history | Current session only; nothing after daemon restart |
| Incoming messages | ANCS alerts (full MAP inbox not the primary path) |
| Outbound SMS | MAP `SendSms` when **Show Message Notifications** is on |
| Dial / answer | HFP + PipeWire; Answer on GNOME banner |
| Groups / attachments / photos | Not delivered |
| Desktop | Ubuntu GNOME first; Debian/Fedora smoke later |

## Requirements

- Ubuntu 26.04 GNOME (primary). BlueZ 5.x, PipeWire recommended for call audio.
- .NET 10 runtime (`dotnet-runtime-10.0`) for the packaged `.deb`.
- Intel AX211-class adapters are known-good for ANCS; many USB dongles fail BLE.

## Install (`.deb`)

Download `gesher_0.1.0_amd64.deb` (and `SHA256SUMS`) from the [GitHub Releases](https://github.com/RS-Technology-Group/gesher/releases) page, then:

```bash
sha256sum -c SHA256SUMS --ignore-missing
sudo apt install ./gesher_0.1.0_amd64.deb
systemctl --user daemon-reload
systemctl --user enable --now gesher.service
```

Then launch **Gesher** from the app menu (or `/usr/lib/gesher/Gesher.App`). Close the window to keep it in the tray.

Optional one-time BlueZ prep (forget/re-pair after ANCS script):

```bash
sudo /usr/lib/gesher/scripts/configure-adapter-class.sh
sudo /usr/lib/gesher/scripts/configure-ancs-ble.sh
```

First-run steps on the iPhone: [docs/first-use.md](docs/first-use.md).

## Diagnose (safe to paste)

No names, numbers, or message text:

```bash
./scripts/gesher-diagnose.sh
# packaged: /usr/lib/gesher/scripts/gesher-diagnose.sh
```

Troubleshooting: [docs/troubleshooting.md](docs/troubleshooting.md).

## Development

```bash
dotnet build Gesher.slnx -c Release
dotnet test Gesher.slnx -c Release
./scripts/build-deb.sh
```

Mutation testing: [docs/mutation.md](docs/mutation.md). Roadmap: [docs/roadmap.md](docs/roadmap.md).

## License

[GNU Affero General Public License v3.0](LICENSE) (AGPL-3.0).

## Trademark

“Gesher” is provisional pending USPTO/domain checks.
