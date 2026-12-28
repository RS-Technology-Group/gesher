# Compatibility

Only tested combinations are listed. Other distributions and adapters are untested, not supported by implication.

| Environment | Scope | Result |
| --- | --- | --- |
| Ubuntu 26.04 GNOME, BlueZ 5.85, Intel AX211, iPhone with iOS 27.3 | Contacts, notifications, SMS and calls with version 0.1.0 (October and November 2026) | Passed. Multiple calls in a row and a second phone were not tested |
| Same computer, GNOME Shell 50.1, kernel 7.0, signed 0.2.0 release (December 2026) | See [0.2.0 results](#020-results-on-a-real-iphone) | Passed, with the gaps listed there |
| Ubuntu 26.04 server VM, kernel 7.0, systemd 259, BlueZ 5.85, virtual adapter | Clean install, first start, enrollment window, hardening and enforced daemon profile (December 2026) | Passed. No phone or desktop |
| Ubuntu 26.04 container | Package install, upgrade, removal and purge (December 2026) | Passed with a simulated systemctl |
| Debian, Fedora | None | Untested |

When adding a row, include distribution, kernel, BlueZ, adapter and iOS versions, and one result per feature. Do not include device names, addresses or message content.

## 0.2.0 results on a real iPhone

Tested on 28 December 2026 with the computer listed above and the daemon AppArmor profile enforced. Rows marked "0.2.0 release" were confirmed by the maintainer on the published package from tag `v0.2.0`, commit `ff54e76`. The other rows come from earlier candidates. No external beta or independent security review took place. Fixes made between candidates are in the [changelog](../CHANGELOG.md).

| Feature | Result |
| --- | --- |
| Upgrade from 0.1.0 | Passed |
| Startup with the adapter listed as `hci1` | Passed after a fix. The service stayed running and the phone reconnected |
| Reconnecting without pairing again after installing the package | Passed on the 0.2.0 release |
| New app notifications | Passed after a fix. Confirmed on the 0.2.0 release |
| Dismissing on the iPhone removes the item in Gesher | Passed |
| Clicking a banner | Opens Notifications. Selection of the matching item not confirmed |
| Reconnect after a short link loss | Passed. New notifications arrived. Retry after a long loss or suspend not tested |
| Contacts, accented names and several numbers | Passed after a fix. The second number reached the SMS composer. Loading contacts confirmed on the 0.2.0 release |
| Incoming call: caller, answer from the banner, hang up, system audio restored | Passed. Decline not tested |
| Two consecutive calls with two-way audio | Passed on the 0.2.0 release |
| Locked screen | Notification content stayed hidden on the 0.2.0 release. GNOME also hides details itself, so masking by Gesher alone is not confirmed. Calls and banners already open not confirmed |
| Sending an SMS | Passed on the 0.2.0 release. A test message reached the recipient |
| Second phone, permission changes, interrupted transfers | Not tested |

After a reconnect, media playback from the phone may need to be started again. Gesher does not manage it.
