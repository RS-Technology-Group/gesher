# Compatibility

Only tested combinations are listed. Other distributions and adapters are untested, not supported by implication.

| Environment | Scope | Result |
| --- | --- | --- |
| Ubuntu 26.04 GNOME, BlueZ 5.85, Intel AX211, iPhone with iOS 27.3 | Contacts, notifications, SMS and calls with version 0.1.0 (October and November 2026) | Passed. Multiple calls in a row and a second phone were not tested |
| Same computer, current code | Session detection on an unlocked GNOME desktop | Passed. Phone and locked screen pending |
| Ubuntu 26.04 server VM, kernel 7.0, systemd 259, BlueZ 5.85, virtual adapter | Clean install, first start, enrollment window, hardening and enforced daemon profile (December 2026) | Passed. No phone or desktop |
| Ubuntu 26.04 container | Package install, upgrade, removal and purge (December 2026) | Passed with a simulated systemctl |
| Debian, Fedora | None | Untested |

When adding a row, include distribution, kernel, BlueZ, adapter and iOS versions, and one result per feature. Do not include device names, addresses or message content.
