# Draft AppArmor profile for Gesher.App (Fase 7). Mode complain until Fase 8 packaging lands.

#include <tunables/global>

profile gesher.app /usr/lib/gesher/Gesher.App flags=(attach_disconnected,complain) {
  #include <abstractions/base>
  #include <abstractions/nameservice>
  #include <abstractions/fonts>

  /usr/lib/gesher/** mr,
  /usr/share/dotnet/** mr,
  /usr/lib/dotnet/** mr,
  /etc/dotnet/** r,
  /usr/lib/*/gdk-pixbuf-2.0/** mr,
  /usr/lib/*/gio/modules/** mr,
  /usr/lib/*/gtk-4.0/** mr,
  /usr/lib/*/libadwaita* mr,
  /usr/share/glib-2.0/schemas/** r,
  /usr/share/icons/** r,
  /usr/share/themes/** r,

  owner @{HOME}/.config/gesher/** r,
  owner @{HOME}/.local/share/gesher/** r,
  owner @{HOME}/.cache/gesher/** rwk,
  owner @{HOME}/.config/dconf/** r,
  owner @{HOME}/.config/gtk-4.0/** r,

  owner /run/user/[0-9]*/bus rw,
  owner /run/user/[0-9]*/dconf/user rw,
  owner /run/user/[0-9]*/wayland-* rw,

  deny network inet,
  deny network inet6,
}
