# Accessibility manual checklist (Gesher.App)

Run with Orca (or Accerciser) on Ubuntu GNOME. English UI: `LANG=en_US.UTF-8`. Portuguese: `LANG=pt_BR.UTF-8`.

## Keyboard

- [ ] Tab moves focus through header actions, view switcher, and page content.
- [ ] `Ctrl+1`–`Ctrl+4` switches Status / Contacts / Notifications / Messages while the shell is visible.
- [ ] Messages list: arrow keys move selection; Enter opens the conversation; Back navigates out.
- [ ] Enrollment: Confirm / Cancel / Accept are reachable by Tab and activatable with Enter/Space.
- [ ] Incoming call: `Ctrl+Enter` answers; `Escape` declines or hangs up when those actions are shown.

## Screen reader

- [ ] Window is announced as Gesher.
- [ ] Connect phone / Disconnect / Forget have spoken names.
- [ ] Notifications filter and lists have spoken names.
- [ ] Call screen announces status and caller when a call becomes visible (Ringing/Active).
- [ ] Enrollment adapter name and session code are selectable and named for the reader.

## Notes

Shortcuts are window-scoped (`ShortcutScope.Managed`). Accessible names currently use tooltip text plus `AccessibleRole` (GirCore 0.8.1 has no public `UpdateProperty` for labels).
