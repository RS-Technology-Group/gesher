<img src="packaging/icons/hicolor/128x128/apps/gesher.png" width="80" height="80" alt="Gesher icon">

# Gesher

Connect your iPhone to a Linux desktop over Bluetooth. Read notifications, find contacts, send SMS and manage calls from your computer. Gesher processes data locally and needs no cloud account.

**0.2.0 experimental · Ubuntu GNOME · amd64**
Maintained by [RS Technology Group LLC](https://rsouza.dev).

[First use](docs/first-use.md) · [Compatibility](docs/compatibility.md) · [Documentation](docs/README.md) · [Changelog](CHANGELOG.md) · [Support Gesher](SPONSORS.md)

## What's new in 0.2.0

- Connect, disconnect or quit from the tray. Choose whether to start at login or reconnect automatically.
- Click a notification to open the relevant view on an unlocked desktop.
- Call or message any number of a contact.
- Choose which apps can show desktop banners and message previews. **Clear all** also dismisses notifications on the phone.

**Status:** pre-1.0 / experimental. Do not use for high-risk data while independent review is pending.

## Security (read first)

- One registered phone per notebook (1:1). Other paired phones are ignored.
- Gesher keeps session data in memory. MAP and PBAP require private temporary files on tmpfs in the user runtime directory. Swap, hibernation and interrupted cleanup can leave copies.
- Registration and app preferences persist. Other processes on the session bus can access the daemon. Gesher hides new previews and call actions if it cannot verify an active, unlocked local desktop. Closing existing previews depends on desktop support.
- No telemetry. Gesher does not open network sockets for its own features.
- iPhone permissions are required: **Sync Contacts**, **Show Message Notifications**, **Share System Notifications** (Settings → Bluetooth → this computer).
- Optional root scripts only configure BlueZ (`configure-adapter-class.sh`, `configure-ancs-ble.sh`). The daemon never elevates.

See [SECURITY.md](SECURITY.md) for reporting vulnerabilities and data handling.

## Compatibility limits

| Feature | Experimental behavior |
| --- | --- |
| Message history | The inbox resets when the daemon restarts |
| Incoming messages | ANCS alerts (full MAP inbox not the primary path) |
| Outbound SMS | MAP `SendSms` when **Show Message Notifications** is on |
| Dial / answer | HFP and PipeWire, with Answer on the GNOME banner |
| Groups / attachments / photos | Not delivered |
| Desktop | Ubuntu GNOME is the primary target. Debian and Fedora are unverified. |

## Requirements

- Ubuntu 26.04 GNOME (primary). BlueZ 5.x, PipeWire recommended for call audio.
- .NET 10 runtime (`dotnet-runtime-10.0`) for the packaged `.deb`.
- Intel AX211-class adapters are known-good for ANCS; many USB dongles fail BLE.

## Install (`.deb`)

The unsigned 0.1.0 package has been withdrawn. Get version 0.2.0 only from [GitHub Releases](https://github.com/RS-Technology-Group/gesher/releases). If it is not listed there, no signed build has been published yet. Download all release assets and [verify the signature and checksums](SECURITY.md#verifying-releases) before installing.

```bash
sudo apt install ./gesher_0.2.0_amd64.deb
systemctl --user daemon-reload
systemctl --user enable --now gesher.service
```

Tested combinations: [docs/compatibility.md](docs/compatibility.md).

Then launch **Gesher** from the app menu (or `/usr/lib/gesher/Gesher.App`). Enable close-to-tray in Settings to keep Gesher available after closing the window.

Optional one-time BlueZ prep (forget/re-pair after ANCS script):

```bash
sudo /usr/lib/gesher/scripts/configure-adapter-class.sh
sudo /usr/lib/gesher/scripts/configure-ancs-ble.sh
```

First-run steps on the iPhone: [docs/first-use.md](docs/first-use.md).

## Diagnostics

Review output before sharing. Remove Bluetooth addresses, device names and other personal information.

```bash
./scripts/gesher-diagnose.sh
# packaged: /usr/lib/gesher/scripts/gesher-diagnose.sh
```

Troubleshooting: [docs/troubleshooting.md](docs/troubleshooting.md).

## Development

Building requires .NET SDK 11.0.101, pinned in `global.json` for repeatable packages, and the .NET 10 runtime for the tests. Gesher targets .NET 10, which Ubuntu 26.04 provides.

```bash
dotnet restore Gesher.slnx --locked-mode
dotnet build Gesher.slnx -c Release --no-restore
dotnet test Gesher.slnx -c Release --no-build
./scripts/build-deb.sh
```

[Contributing](CONTRIBUTING.md) · [Mutation testing](docs/development/mutation.md) · [Roadmap](docs/roadmap.md)

## Support Gesher

[RS Technology Group LLC](https://rsouza.dev) maintains Gesher. [See how to help and what sponsorship would fund](SPONSORS.md).

## License

[GNU Affero General Public License v3.0](LICENSE) (AGPL-3.0).

## Trademark

“Gesher” is provisional pending USPTO/domain checks.
