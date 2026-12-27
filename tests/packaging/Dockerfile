FROM ubuntu:26.04
# Preinstall the package dependencies so tests can run without network access.
RUN apt-get update \
 && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
      lintian systemd dbus desktop-file-utils apparmor \
      dotnet-runtime-10.0 bluez bluez-obexd libgtk-4-1 libadwaita-1-0 \
 && rm -rf /var/lib/apt/lists/*
