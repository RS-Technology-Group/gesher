# First use (iPhone + Gesher)

Do this after installing Gesher and (if needed) the optional BlueZ scripts.

## 1. Notebook

1. Start the daemon: `systemctl --user enable --now gesher.service`.
2. Open **Gesher**.
3. Read the consent screen, then **Connect phone**.
4. Keep GNOME Bluetooth settings open so the system agent can confirm the passkey.
5. On the Gesher window, note the temporary Bluetooth name and session code (large text). Do **not** scan any QR for pairing — iOS would only open a web search.

## 2. iPhone

1. Settings → Bluetooth → find the temporary name → pair.
2. Confirm the passkey on both devices.
3. In Gesher, confirm the iPhone name when asked.
4. Disconnect and reconnect once if the (i) screen still lacks permission toggles.
5. Open Settings → Bluetooth → **(i)** next to this computer and enable:

| Toggle | What Gesher needs |
| --- | --- |
| **Sync Contacts** | Contact list (PBAP) |
| **Show Message Notifications** | Message-style alerts (ANCS) |
| **Share System Notifications** | App notifications (ANCS) |

Without a toggle, that resource stays unauthorized or empty. Gesher never flips these switches for you.

## 3. Check

- Status should show **Connected** when the phone is in range.
- With the phone away or Bluetooth off: **Disconnected** and services **Unavailable** (not “needs authorization”).
- Send a test notification to the iPhone. It should appear in Gesher.
- App banners on the desktop are off by default. To see them, turn on **Settings → Desktop banners → Messages and apps**. Call banners are on by default.

## Connection notifications

Turn on **Settings → Desktop banners → Show connection notifications** to get a desktop banner when the iPhone connects or the link drops. This setting is off by default and independent of app and call banners. Click a banner to open **Status**.

Gesher waits for the connection state to remain stable for three seconds. Disconnecting manually or forgetting the phone stays silent. Gesher skips these banners while the screen is locked or the lock state is uncertain.

If something fails, run `gesher-diagnose.sh` and read [troubleshooting.md](troubleshooting.md).
