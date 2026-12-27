# Security policy

## Supported versions

Only the latest tagged release and `main` receive security fixes while Gesher is pre-1.0.

## Reporting a vulnerability

Do **not** open a public issue for security findings.

Use GitHub private vulnerability reporting on this repository, or email the maintainer listed in the organization profile.

Please include:

- Affected version or commit
- Impact (what data or control is exposed)
- Steps to reproduce with **synthetic** data only (no real messages, contacts, or captures)

## Response targets (pre-1.0)

- Acknowledge: within 7 days
- Initial assessment: within 14 days
- Fix or risk acceptance for critical/high: before the next tagged release when feasible

## Scope

In scope: Gesher daemon, D-Bus session API, Bluetooth adapters used by Gesher, packaging scripts that run with elevated privileges (`configure-ancs-ble.sh`, adapter-class script), and the GTK app.

Out of scope: BlueZ/iOS bugs unrelated to Gesher, physical access to an unlocked session, and third-party apps talking to the same user D-Bus session (documented as a known trust boundary).

## Data handling

| What | Where | Lifetime | How to erase |
| --- | --- | --- | --- |
| Phone registration (`deviceId`, display name) | `~/.config/gesher` / `~/.local/share/gesher` | Until Forget phone or file delete | App **Forget phone**, or remove those directories |
| Enrollment recovery (ephemeral) | same data dir | Cleared after enroll/cancel/expire | Automatic |
| Notification app catalog (ids → labels) | data dir | Until deleted | Delete catalog file or data dir |
| Contacts, messages, notification bodies, call state | Session memory and temporary MAP/PBAP files | Temporary files may persist on disk after errors or interruption | Disconnect or restart to clear session memory. File removal is not guaranteed. |

Nothing is uploaded. There is no telemetry, crash reporter, or phone-home network use by Gesher itself.

## Trust boundary (session D-Bus)

Any process in the same user session can call `dev.gesher.Daemon` if it can talk to the session bus. Treat the desktop session as trusted; lock the screen when away.

## Release checks

Restore audits all dependencies at low severity and above. CI rejects any reported advisory, failed query or unexpected audit output. Gitleaks scans fetched history and the checkout. It does not detect every personal identifier.

The private repository previously rejected CodeQL uploads because code scanning was unavailable. CI runs C# analysis and checks the local SARIF for findings. Before release, verify successful analysis and upload with code scanning available, review alerts and record the result. Local checks alone do not clear this gate.
