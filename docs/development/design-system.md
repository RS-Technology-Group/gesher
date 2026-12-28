# Gesher design system

Gesher looks like a GNOME app. Use GTK 4 and libadwaita widgets as they are, and add custom styling only when no standard widget fits.

## Brand

The mark is **7c**: a phone, a wave and a laptop. See [branding/README.md](../../branding/README.md).

| File | Use |
| --- | --- |
| `gesher.svg` | App icon at 48 px and above. Vector shapes only, no embedded images. |
| `branding/gesher-small.svg` | Source of the 16, 24 and 32 px icons. One wave and thicker lines. |
| `gesher-symbolic.svg` | Tray. Filled shapes in one color, so the desktop can recolor it. |

- Do not stretch, rotate, recolor or add effects to the mark.
- Brand colors belong to the mark. Do not use them for buttons, text or states.
- After changing an SVG, run `scripts/render-icons.py` and check 16 and 24 px by eye.

## Color

| Token | Value | Use |
| --- | --- | --- |
| Background | `#0F2A32` | Mark background |
| Stroke | `#E0C56A` | Mark lines. Contrast with the background is 8.8:1. |

In the interface, use the theme's named styles: `suggested-action` for the main action, `destructive-action` for refusing or removing, `dim-label` for secondary text. They follow the user's accent color and the light or dark theme. Never use color as the only sign of a state: add text or an icon.

## Icons

- Use symbolic icons from the Adwaita theme.
- An iPhone app uses, in order: the icon of the same app installed on Linux, a category icon, the Gesher icon.
- Gesher does not ship third-party logos.
- A button with only an icon needs `A11y.IconButton`, which sets the spoken name and the tooltip.

## Type and spacing

- Use the system font and the libadwaita classes: `title-1` for the page subject, group titles for sections, default for content, `dim-label` for details.
- Margins and gaps are 6, 8, 12 or 24 px.
- Page content is at most 560 px wide.
- Text wraps. Only names in lists and tab labels may be cut with an ellipsis.

## Hierarchy

- One main action per screen.
- Every page has a state for loading, empty, disconnected, needs authorization and service unavailable. Each says what happened and what to do.
- Every full-window page keeps the title bar, so that the window can be moved and closed.
- A ringing call takes the whole window. An active call can be reduced to a banner.

## Desktop notifications

- The header is `App name · Gesher`, or `Gesher` for the connection and calls.
- The first line is the sender or title. The second line is the message.
- Hidden previews show only the app name and a count. A locked screen shows the app name and "New notification" (Portuguese: "Nova notificação"), without actions.

## Text

- App texts are in `src/Gesher.App/Localization/Catalogs.cs`. Service texts are in `src/Gesher.Application/Localization/BannerText.cs`.
- English is the base. Portuguese must have the same keys and placeholders. A test checks this.
- Use short sentences and common words. Say "Gesher service", not "daemon".

## Accessibility

Follow [a11y-manual.md](../testing/a11y-manual.md). Use `A11y.Name` only for widgets without visible text, because it replaces the text that a screen reader speaks. Use `A11y.Describe` to add context.
