# Smoke: VM Ubuntu 26.04 limpo (gate Fase 8)

Objetivo: instalar o `.deb` em Ubuntu GNOME limpo e validar enrollment + PBAP + ANCS + HFP Dial + MAP SendSms, sem personalizações do desktop.

## Preparação

1. VM Ubuntu 26.04 Desktop (GNOME padrão), usuário sem sudo-less Bluetooth hacks.
2. Copiar os artefatos da candidata para uma pasta vazia na VM. Registrar SHA do commit e conferir o checksum do pacote com o valor gerado pelo CI. Para uma versão assinada, seguir [SECURITY.md](../SECURITY.md#verifying-releases).
3. iPhone de teste (preferir o mesmo modelo/iOS do host de desenvolvimento).

## Instalação

```bash
sha256sum --check --strict SHA256SUMS && sudo apt install ./gesher_0.2.0_amd64.deb
```

Classe + ANCS (script com sudo, fora do daemon):

```bash
sudo /usr/lib/gesher/scripts/configure-adapter-class.sh
sudo /usr/lib/gesher/scripts/configure-ancs-ble.sh
```

Habilitar serviços de usuário e abrir o app:

```bash
systemctl --user daemon-reload
systemctl --user enable --now gesher.service
systemctl --user status gesher.service --no-pager
/usr/lib/gesher/Gesher.App
```

## Checklist

- [ ] Daemon sobe (`busctl --user call dev.gesher.Daemon /dev/gesher/Session dev.gesher.Session1 GetState`)
- [ ] Enrollment: Connect → consent → janela → parear no iPhone → Confirm
- [ ] No (i) do iPhone: Sync Contacts, Show Message Notifications, Share System Notifications
- [ ] Contatos: lista PBAP com nomes/números
- [ ] Notificação de app no GNOME (ANCS)
- [ ] SMS/iMessage de entrada aparece no Gesher (Messages) e/ou Notifications
- [ ] SendSms / Message a partir de um contato chega no iPhone
- [ ] Dial a partir de Contatos toca no iPhone
- [ ] Answer no banner GNOME (se HFP disponível na VM/host BT)
- [ ] Disconnect: sessão suspensa, sem áudio/notificação no notebook; botão vira Connect; Connect religa
- [ ] Tray: fechar janela → ícone na bandeja; clique reabre (sem ficar só no dock)
- [ ] Forget exige novo enrollment
- [ ] Remoção: `sudo apt remove gesher` (dados em `~/.config/gesher` / `~/.local/share/gesher` permanecem)

## Fora deste smoke

- Debian/Fedora (pós-gate Ubuntu)
- Release assinado / LICENSE final / beta fechado
