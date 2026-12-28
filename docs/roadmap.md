# Gesher roadmap

Gesher connects one iPhone to a Linux desktop over Bluetooth. The first target is Ubuntu GNOME on amd64. See [compatibility](compatibility.md) for results by environment and feature and [the changelog](../CHANGELOG.md) for implemented features.

## Current focus

Version 0.2.0 is experimental and ships without an external beta. These checks remain open or need recorded results:

- Validate installation and upgrades on a [clean desktop](testing/vm-smoke.md) with a real Bluetooth adapter.
- Check reconnect after sleep, notification clicks on the matching item and lock-screen privacy, including calls.
- Record SMS delivery results against a specific build.
- Test calls in sequence, audio recovery after hangup and isolation from a second phone.
- Check temporary transfer cleanup and [desktop accessibility](testing/a11y-manual.md).
- Gather feedback from a small group of testers with different Bluetooth adapters.

## After the first public build

Expand the hardware compatibility list and investigate reports from other Linux desktops. Prioritize regressions that affect privacy, pairing and reliable reconnection. An independent security review is a goal before 1.0.

These priorities may change with testing. To help, see [Contributing](../CONTRIBUTING.md) or [Support Gesher](../SPONSORS.md).
