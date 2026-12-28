# Changelog

## 0.2.0 (experimental, unreleased)

### Added

- Add a tray menu with the connection state, connect or disconnect, settings and quit.
- Add settings for the tray icon, closing to the tray, starting at login and starting in the background.
- Reconnect to the registered phone with growing intervals. A setting turns this off. Disconnecting, forgetting the phone or quitting stops it.
- Click a desktop notification to open its conversation, notification or call in Gesher, even when the app is closed. Nothing opens while the screen is locked.
- Add optional connection notifications that open Status. Brief Bluetooth fluctuations, manual disconnects and forgetting the phone stay silent.
- Show the iPhone app's own name and an icon in desktop notifications and in Gesher. The sender and the message are on separate lines.
- Add Settings > Applications to change the name of each app, hide its preview, keep it off the desktop or mute it.
- Add Clear all to Notifications. It also clears them on the iPhone and never touches a ringing call.

### Fixed

- Detect the Bluetooth adapter at startup even when Linux assigns it a different index than hci0.

- Translate protected notification and phone labels when the service runs in Portuguese.
- Expand a contact to call or message any of their phone numbers.
- Subscribe to both iPhone notification channels on each connection and queue requests during notification replay.
- Keep starting when a saved state file is empty or damaged, and write state files so that a power loss does not empty them.
- Stop showing the same iPhone notifications again every 45 seconds. Notifications already on the iPhone when Gesher connects are listed without a banner.
- Close a desktop notification after it is read or dismissed on the iPhone.
- Remove a notification from the list in Gesher after it is read or dismissed on the iPhone.
- Fix the missing or leftover tray icon on Ubuntu.
- Keep looking for the daemon instead of asking to reopen the app.
- Leave the call screen when the service stops, and recover when it starts again.
- Enable the call buttons again when answering or declining fails, and enable Hang up after answering.

### Security and privacy

- Replace device identifiers in examples and fixtures. Call diagnostics now require an explicit Bluetooth address.
- Document temporary transfer files and diagnostic privacy limits.
- Tighten the daemon service, create its private directories on first start and correct its AppArmor profile.
- Load the AppArmor profiles during install and upgrade. An older loaded profile could stop the daemon from starting.
- Enforce the AppArmor profile of the service. Rewrite the profile of the app, which still only logs.

### Changed

- Format +1 and +55 numbers in Contacts and the SMS composer.
- Redraw the app icon as vector shapes, with a simpler version for small sizes.
- Translate all remaining app texts and the service's notifications to Portuguese.
- Give screen readers correct names for lists and icon buttons, and remove stray tooltips.
- Add window buttons to the pairing and call screens.

### Packaging and development

- Remove generated coverage data from version control.
- Align locked restores with Linux publishing and enforce dependency, secret, coverage and mutation checks.
- Build the Debian package reproducibly from locked dependencies and include license notices.
- Require clean Lintian results and test package install, upgrade and removal in CI.
- Restart enabled user services on upgrade and stop them on removal.
- Generate dependency inventories, checksums and build information with each release candidate. Add offline signing and verification.
- Pin the .NET 11 SDK for builds. Gesher still targets and runs on .NET 10.
- Add issue forms, a pull request template and the proposed rules for `main`.

## 0.1.0

- Experimental Linux release for amd64.
