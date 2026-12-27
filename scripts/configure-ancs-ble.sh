#!/usr/bin/env bash
set -euo pipefail

MAIN_CONF="${MAIN_CONF:-/etc/bluetooth/main.conf}"
BACKUP="${MAIN_CONF}.bak.gesher-ancs"
CLASS_VALUE="0x7c0408"

if [[ "${EUID}" -ne 0 ]]; then
  echo "Run as root: sudo $0" >&2
  exit 1
fi

systemctl daemon-reload

for file in "${MAIN_CONF}" "${BACKUP}"; do
  if [[ -L "${file}" ]]; then
    echo "error: refusing to use a symbolic link: ${file}" >&2
    exit 1
  fi
done
if [[ ! -f "${MAIN_CONF}" ]]; then
  echo "error: ${MAIN_CONF} not found" >&2
  exit 1
fi

if [[ ! -f "${BACKUP}" ]]; then
  cp -p "${MAIN_CONF}" "${BACKUP}"
  echo "Backup created: ${BACKUP}"
fi

ensure_kv() {
  local key="$1"
  local value="$2"
  local section="$3"
  if grep -qE "^[[:space:]]*${key}[[:space:]]*=" "${MAIN_CONF}"; then
    sed -i -E "s|^[[:space:]]*${key}[[:space:]]*=.*|${key} = ${value}|" "${MAIN_CONF}"
  else
    if grep -qE "^[[:space:]]*\[${section}\]" "${MAIN_CONF}"; then
      sed -i -E "/^[[:space:]]*\[${section}\]/a ${key} = ${value}" "${MAIN_CONF}"
    else
      printf '\n[%s]\n%s = %s\n' "${section}" "${key}" "${value}" >> "${MAIN_CONF}"
    fi
  fi
}

ensure_kv "ControllerMode" "dual" "General"
ensure_kv "Experimental" "true" "General"
ensure_kv "Class" "${CLASS_VALUE}" "General"

systemctl restart bluetooth
sleep 1
if command -v btmgmt >/dev/null 2>&1; then
  timeout 10 btmgmt class 4 8 || echo "warning: could not set the adapter class now" >&2
fi

echo "ANCS BLE prep applied (ControllerMode=dual, Experimental=true, Class=${CLASS_VALUE} = A/V Hands-Free)."
echo
echo "Next (manual, once) — Connect-first (iPhone inicia o pareamento):"
echo "1. iPhone: Forget this computer (todas as entradas com o nome do notebook)."
echo "2. Notebook: bluetoothctl remove <PHONE_ADDRESS>"
echo "3. Deixe Configurações → Bluetooth abertas (agente GNOME)."
echo "4. No notebook: bluetoothctl scan on  →  aguarde o iPhone  →  bluetoothctl connect <PHONE_ADDRESS>"
echo "   (não use 'pair'; o Connect faz o iPhone pedir confirmação)."
echo "5. Confirme o código no iPhone e no GNOME."
echo "6. Com o telefone conectado, rode em outro terminal:"
echo "   /usr/lib/gesher/scripts/advertise-ancs-solicit.sh"
echo "7. No iPhone, reabra o (i) algumas vezes; toggles podem demorar 1–3 min."
echo
echo "Revert: sudo cp ${BACKUP} ${MAIN_CONF} && sudo systemctl daemon-reload && sudo systemctl restart bluetooth"
