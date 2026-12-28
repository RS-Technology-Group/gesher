# AppArmor profile for Gesher.App. Complain mode logs what is not listed here without blocking it.
# Graphics drivers, themes and input methods differ between computers. See SECURITY-NOTES.md.

abi <abi/4.0>,
#include <tunables/global>

profile gesher.app /usr/lib/gesher/Gesher.App flags=(attach_disconnected,complain) {
  #include <abstractions/base>
  #include <abstractions/nameservice-strict>
  #include <abstractions/dbus-session-strict>
  #include <abstractions/dbus-accessibility-strict>
  #include <abstractions/dconf>
  #include <abstractions/gnome>
  #include <abstractions/ibus>
  include if exists <abstractions/fcitx>
  include if exists <abstractions/dri-common>
  include if exists <abstractions/dri-enumerate>
  include if exists <abstractions/glycin>

  dbus (send, receive, bind) bus=session,
  dbus (send, receive) bus=accessibility,
  unix (create, connect, send, receive, getattr, getopt, setopt, shutdown) type=stream,
  signal (send, receive) peer=gesher.app**,
  signal (receive) peer=unconfined,
  ptrace (read, readby) peer=gesher.app**,

  /usr/lib/gesher/ r,
  /usr/lib/gesher/** mrk,
  /usr/share/dotnet/** mr,
  /usr/lib/dotnet/** mr,
  /etc/dotnet/** r,
  /usr/share/zoneinfo/** rk,
  /etc/machine-id rk,
  /etc/ssl/openssl.cnf r,
  /usr/{,local/}share/{icons,pixmaps,themes}/{,**} r,
  /var/lib/flatpak/{exports,app}/** r,
  /usr/share/glib-2.0/schemas/** r,
  /usr/share/xkeyboard-config-2/** r,

  owner @{HOME}/.config/gesher/ rw,
  owner @{HOME}/.config/gesher/** rwk,
  owner @{HOME}/.{local/share/,}icons/{,**} r,
  owner @{HOME}/.cache/{gtk-4.0,mesa_shader_cache,mesa_shader_cache_db}/{,**} rwk,
  # The picture chosen as an app icon.
  owner @{HOME}/**.{png,jpg,jpeg,svg,webp,PNG,JPG,JPEG,SVG,WEBP} r,

  owner @{run}/user/@{uid}/{bus,wayland-*} rw,
  owner @{run}/user/@{uid}/at-spi/bus* rw,

  # .NET runtime.
  @{PROC}/ r,
  @{PROC}/cmdline r,
  @{PROC}/sys/kernel/** r,
  @{PROC}/sys/vm/** r,
  owner @{PROC}/@{pid}/** r,
  owner @{PROC}/@{pid}/mountinfo rk,
  owner @{PROC}/@{pid}/task/@{tid}/comm rw,
  owner @{PROC}/@{pid}/coredump_filter rw,
  owner /tmp/{clr-debug-pipe,dotnet-diagnostic}-* rw,
  @{sys}/devices/** r,
  @{sys}/fs/cgroup/** r,
  @{sys}/kernel/mm/** r,
  /dev/dri/ r,
  /dev/dri/** rw,

  # Tracing is unused.
  deny /dev/shm/lttng-ust-wait-* rw,

  deny network inet,
  deny network inet6,
}
