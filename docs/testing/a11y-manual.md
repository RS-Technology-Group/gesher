# Accessibility manual checklist (Gesher.App)

Run with Orca on Ubuntu GNOME. English UI: `LANG=en_US.UTF-8`. Portuguese: `LANG=pt_BR.UTF-8`. Use synthetic data only.

## Keyboard

- [ ] Tab moves focus through header actions, view switcher and page content. The focus ring is visible.
- [ ] `Ctrl+1` to `Ctrl+5` switch Status, Contacts, Notifications, Messages and Settings.
- [ ] Messages: arrow keys move the selection, Enter opens the conversation, Escape goes back.
- [ ] Contacts: a contact with several numbers expands with the keyboard, and Call and Message are reachable for each number.
- [ ] Pairing: every button is reachable by Tab and works with Enter or Space.
- [ ] Incoming call: `Ctrl+Enter` answers. `Escape` declines or hangs up.

## Screen reader

- [ ] The window is announced as Gesher.
- [ ] Buttons with only an icon have a spoken name: reply, delete, mute, dismiss, emoji.
- [ ] The notification filter and the lists have spoken names.
- [ ] An incoming call announces its status and the caller.
- [ ] The Bluetooth name and the session code are read with their purpose.

## Display

- [ ] Light and dark themes.
- [ ] Scale at 100%, 125%, 150% and 200%.
- [ ] Compact window, 360 × 500.
- [ ] Both languages, without overlapping or unreachable controls.

## Results

### 27 December 2026

Ubuntu 26.04 VM, GNOME Shell 50 without a physical screen, simulated phone, synthetic data.

| Check | Result |
| --- | --- |
| Light theme: five main pages in Portuguese, the same without Contacts in English | Passed |
| Status, Notifications, Messages and Settings in the dark theme, Portuguese | Passed. The dark theme was forced in the app because the VM has no settings portal. |
| Status and Settings at 125%, 150% and 200% | Passed, Portuguese, dark theme |
| Window of 360 × 500 | Passed. Three tab labels are cut with an ellipsis. |
| Keyboard: tabs, conversation, back, answer, pairing up to the consent page | Passed. Answer reached the service, which had no real call to answer. |
| Orca: names of pages, lists, icon buttons, call and pairing | Passed, from Orca's speech log. Nobody listened to the audio. |
| Service stopped and started again, also during a call | Passed after a fix |

Not tested: session code page and device confirmation, Contacts with entries or several numbers, active call screen, message composer and Applications dialog with Orca, a real screen.

## Notes

Shortcuts are window-scoped (`ShortcutScope.Managed`). GirCore 0.8.1 has no public method for accessible names, so `A11y` uses the generated `Gtk.Internal.Accessible.UpdateProperty`. Check it when GirCore is updated.
