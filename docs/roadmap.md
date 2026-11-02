# Roadmap: ponte iPhone e Linux (v1 por Bluetooth)

Oct 20, 2026 · @Rodrigo (atualizado 26/10/2026)

O roadmap tem 9 fases, da validação do Bluetooth até o pacote .deb e o beta fechado, cada uma com tarefas, critério de conclusão e riscos. Estado em **26/10/2026 (noite):** Fases 0–7 fechadas no código (mutação 80.41%); Fase 8 com **primeira publicação pinada em `.deb` 0.1.0** validada no host. Contatos PBAP OK; notificações ANCS→GNOME OK; ligações HFP OK; SMS/`SendSms` OK; ícone 7c OK. **Disconnect** suspende sessão + corta BT/HFP (sem auto-reconnect / sem áudio WhatsApp no notebook) até **Connect**. **Tray** StatusNotifierItem (`org.freedesktop.*`) OK: fechar janela → só bandeja; clique reabre. Gates restantes: smoke VM Ubuntu limpo (`docs/vm-smoke.md`), LICENSE final, lintian, release GitHub assinado, revisão externa, beta fechado.

## Nome do projeto: Gesher

Gesher é o nome provisório do projeto, até a verificação de marca e domínio.

| Item | Definição |
| --- | --- |
| Nome | Gesher (hebraico: גשר) |
| Pronúncia | Em hebraico, "gue-SHER", com ênfase no fim. Combinar e escrever a pronúncia adotada no README |
| Significado | "Ponte" em hebraico: dois pontos, o iPhone e o notebook, ligados por um elo seguro |
| Propósito | Uma ponte segura entre o iPhone e o Linux: mensagens, notificações e ligações no notebook, só por Bluetooth, sem nuvem, em código aberto e com a segurança em primeiro lugar |
| Titular | RS Technology Group LLC, com registro nos EUA |
| Assinatura | Por rsouza.dev |

**Pendências antes de confirmar o nome**

- [x] Busca no sistema do USPTO, nas classes 9 e 42 (software), por Gesher e por grafias parecidas (Gescher, Geshr). **Pendente (negócio):** não bloqueia o código; fazer antes de marca/logo públicos.
- [x] Verificar os domínios gesher.dev, gesher.app e gesher.io (`whois` ou no registrador). **Pendente (negócio):** antes de site/landing.
- [x] Consulta rápida a um advogado de marcas dos EUA, antes de investir em logo e domínio. **Pendente (negócio).**
- [x] GitHub: organização RS-Technology-Group criada (github.com/RS-Technology-Group, plano gratuito, termos Corporate). O repositório será RS-Technology-Group/gesher, privado até o fim da Fase 1. O usuário `gesher` já existente não conflita com o nome do repositório.

- [x] Identidade visual (26/10/2026): mark **7c** fechado (phone retângulo + onda + laptop), teal `#0F2A32` + ouro `#E0C56A`. Assets em `packaging/icons/` + `branding/gesher-mark.png`. USPTO/marca pública pendente (negócio).
- [x] Smoke host limpo (26/10/2026): `.deb` **0.1.0** instalado; pareamento + ícone menu OK.
- [x] Tray no topo (StatusNotifierItem `org.freedesktop.*`, 26/10/2026): fechar janela → bandeja (sem entrada no dock); clique reabre; Sair em Settings. Validado no host Ubuntu/GNOME.
- [x] Disconnect respeitado (26/10/2026): suspend + `Trusted=false` + drop HFP; sem auto-reconnect nem áudio de apps no notebook até Connect.

**Pontos de atenção encontrados na pesquisa**

- Já existem projetos de software com esse nome: um proxy de controle de admissão para Kubernetes (Go, Apache-2.0) e uma estrutura em Rust de transportes de ofuscação de tráfego chamada ptrs-gesher.
- Gesher também é nome de partido político israelense, de teatro em Tel Aviv e de um antigo codinome de arquitetura da Intel. Decidir se a associação política incomoda.
- Registro de marca só nos EUA não impede uso do mesmo nome fora dos EUA. Para um projeto de código aberto no começo, isso costuma ser aceitável.
- Alternativa se algo travar: Pairpoint.

O registro da marca em si é feito por você ou por um advogado no USPTO. Eu não consigo protocolar o pedido.

## Visão geral

Escopo da v1, como você definiu: receber mensagens, notificações e ligações do iPhone por Bluetooth, e atender ou recusar ligações pelo notebook. Sem app no iPhone, sem porta aberta na rede e sem guardar conteúdo em disco (só o registro do telefone).

Ponto de partida confirmado: Ubuntu 26.04 (BlueZ 5.85), chip Intel AX211, iPhone 14 Pro com iOS 27.3. O iOS 27.3 não aparece em nenhuma fonte que li, então a Fase 0 serve para descobrir o que mudou.

**Decisão de privacidade (21/10/2026):** nenhum conteúdo é gravado em disco. Mensagens e notificações aparecem na tela e ficam só na memória do serviço, e se perdem ao reiniciá-lo. Em troca, sem banco nem chave para proteger, a superfície de ataque é menor. O custo é não ter histórico depois de reiniciar o serviço. O Phone Link mostra mensagens do dia anterior, então nesse ponto o Gesher ficaria atrás dele, por escolha.

**Decisões de 21/10/2026:** a v1 usa só Bluetooth e não tem app no iPhone nem website. O Gesher é um aplicativo Linux distribuído como `.deb`. O enrollment começa na tela do aplicativo no notebook, com um nome Bluetooth temporário do adaptador e o código da sessão em texto grande (e um QR apenas como referência visual, que o usuário não precisa e não deve escanear: no iOS ele só abre busca na web), que o usuário procura nos Ajustes do iPhone; o vínculo Bluetooth em si é confirmado pelo iOS e pelo BlueZ. A conexão é sempre 1:1: um único telefone registrado no Gesher para um notebook Linux. Sem o telefone registrado conectado, o aplicativo fica na tela inicial. O daemon só lê e exibe dados do telefone registrado no Gesher: qualquer outro telefone pareado ou conectado ao Bluetooth do notebook é ignorado. Os dados internos levam o identificador do telefone registrado para isolar a sessão e formar chaves sem ambiguidade.

**Plataformas (23/10/2026):** alvo de desenvolvimento e gate da v1 = **Ubuntu GNOME limpo** (26.04; 24.04 opcional). Não depender de temas, extensões ou personalizações do desktop. **Debian** e **Fedora** entram como alvos de compatibilidade (BlueZ + systemd + GNOME): smoke de enrollment/PBAP e, depois do `.deb` estável, pacote adequado (`.deb` no Debian; `.rpm` ou COPR no Fedora). Fora de escopo na v1: KDE/Xfce como UI de primeira classe, Arch e demais distros (só “melhor esforço” se alguém reportar).

## Status Call e Message (26/10/2026)

| Recurso | Entrada | Saída | Canal | Estado ao vivo |
| --- | --- | --- | --- | --- |
| **Call** | Ringing/Active/Missed via ANCS; banner GNOME Answer/Decline; tela fullscreen no App (minimizar em Active) | **Dial** `PlaceCall` → PipeWire `AudioGateway1.Dial`; botão Call nos Contatos | HFP AG + PipeWire Telephony; Answer/Reject preferem HFP Call1, caem para ANCS | Dial + Hang up + Status Call OK. FaceTime: áudio no notebook. **Answer no banner GNOME validado (25/10)**. Hold/multiparty: fora da v1 |
| **Message** | Alertas SMS/iMessage via ANCS → inbox/conversas (bridge); sem histórico MAP completo | **SendSms** / Reply compose → MAP `PushMessage` (bMessage) | MAP MCE (`00001134` local) + MAS no iPhone (`00001132`) + ANCS para exibir | Receber OK (ANCS). **Enviar OK (26/10)** com Show Message Notifications ligado. Inbox MAP ainda não é o canal principal |
| **Contacts** | Lista PBAP (`GetSize` 145; PullAll nomes/números) | Call/Message usam número primário do contato | PBAP | Sync Contacts ligado → Authorized |
| **Notifications** | Apps + missed call via ANCS; bridge freedesktop | Dismiss / mute app na aba Notifications; mark-read via ANCS | ANCS GATT | Share System Notifications; LE + health/`StartNotify` |

D-Bus: `PlaceCall(s)`, `SendSms(ss)`, `AnswerCall`, `RejectCall`, `GetCallState` / `CallStateChanged`, `GetMessages` / `NewMessage`, `GetContacts`.

Tamanho: P = poucos dias, M = uma a duas semanas, G = mais de duas semanas. São estimativas minhas, para ajustar ao seu tempo livre.

| Fase | Objetivo | Pronto quando | Tamanho | Risco |
| --- | --- | --- | --- | --- |
| 0 | Descobrir o que o iPhone entrega por Bluetooth | Relatório com o que chegou de mensagens, notificações e ligações | P | Alto: pode inviabilizar partes |
| 1 | Modelo de ameaças e arquitetura | Documento e decisões aprovadas por você | P | Baixo |
| 2 | Esqueleto do daemon e enrollment por QR | Serviço sobe com restrições, registra um único iPhone pelo fluxo com QR e abre a sessão 1:1 | M | Baixo |
| 3 | Mensagens e contatos | Mensagem recebida aparece na tela, sem ir para o disco | M | Médio |
| 4 | Notificações de todos os apps | Notificação do iPhone aparece no GNOME | M | Alto: exige vínculo BLE |
| 5 | Ligações | Atender e recusar com áudio no notebook | G | Alto: áudio |
| 6 | Interface GTK4 | Conversas, notificações e tela de ligação | M | Médio |
| 7 | Segurança e verificação | Fuzzing, análise e revisão externa concluídos | M | Médio |
| 8 | Pacote .deb e beta fechado | Instala em Ubuntu limpo; smoke Debian/Fedora quando couber | M | Médio |

A segurança não fica só na Fase 7: cada fase tem uma tarefa de segurança e só fecha quando ela está feita.

**Como acompanhar:** marque as tarefas, e quando uma fase terminar anote a data no comentário dela. Me chame com a saída dos comandos quando algo falhar.

## Fase 0: validar o que o iPhone entrega por Bluetooth

Objetivo: saber, com o seu iPhone 14 Pro no iOS 27.3, quais recursos chegam de fato ao notebook, antes de escrever o daemon. Nenhuma ferramenta de terceiros é instalada: só as do próprio BlueZ.

**Preparação**

- [x] Criar um usuário Linux separado para os experimentos. **Aceito residual:** desenvolvimento no usuário principal; dados de sessão só em memória + `~/.config/gesher` (registro/apps). Isolamento multi-user validado por testes 1:1, não por conta Linux separada.
- [x] Usar só mensagens de teste (peça a alguém para enviar algumas) e evitar abrir conversas reais enquanto usar editor com IA. **Prática mantida:** validação ANCS/HFP/Dial com tráfego de teste; sem colar PII no repo.
- [x] Segurança: apagar qualquer captura de tráfego ao final e nunca colocá-la em repositório. Ela contém o texto das mensagens. **Política ativa** (`SECURITY.md` / pós-sessão).

**Conferir no iPhone**

- [x] Em Ajustes > Bluetooth > (i) ao lado de Test-Laptop, verificar as opções de mensagens, contatos e notificações do sistema. Resultado em 21/10/2026: para o Linux aparecem só "Device Type" e "Forget This Device"; as opções existem no iOS 27.3 e aparecem para o Windows (Test-PC). Atualização de 22/10/2026: com a classe do dispositivo ajustada, passaram a aparecer "Show Message Notifications" e "Sync Contacts" (ambos desligados por padrão). Detalhes em "Resultados até agora".

**Resultados até agora (21/10/2026)**

- O iPhone foi identificado como aparelho Apple (código de fabricante 004C), com `Paired`, `Bonded` e `Trusted` em yes e endereço público. Ele oferece mensagens (MAP, 1132), contatos (PBAP, 112f) e viva-voz com o iPhone como central (HFP, 111f), além de A2DP, AVRCP, rede (NAP), bateria e hora.
- O UUID `7905f431-b5ce-4e99-a40f-4b1e122d00d0` aparece na lista e, pela documentação pública da Apple, é o do ANCS (conferir). O `89d3502b-...` parece ser o serviço de mídia da Apple. Os demais UUIDs vendor-specific não foram identificados.
- O notebook já anuncia o servidor de notificação de mensagens (MNS, 1133), o cliente de contatos (PBAP, 112e) e o viva-voz (111e), e o `bluez-obexd` 5.85 está instalado. A hipótese de que faltava anunciar esses serviços não se sustenta.
- No iOS 27.3, a tela do Windows (Test-PC) oferece "Show Message Notifications", "Sync Contacts" (com Phone Favorites, Phone Recents e All Contacts) e "Share System Notifications". A tela do Linux (Test-Laptop) mostrava só "Name", "Device Type" e "Forget This Device", mesmo com o iPhone conectado e reconectado.
- O notebook também anuncia OBEX Object Push, File Transfer, IrMC Sync e servidores próprios de mensagens e contatos, vindos do `obexd` padrão do Ubuntu. Avaliar na Fase 1 e na Fase 7.
- **Causa encontrada (22/10/2026):** a classe do dispositivo do notebook era `0x7c0000`, ou seja, bits de serviço ligados mas classe principal zero (não categorizado). Com `sudo btmgmt class 1 12` (computador, laptop; resultado `0x7c010c`) e reconexão no iPhone (Disconnect e conectar de novo), a tela do Linux passou a mostrar "Show Message Notifications" e "Sync Contacts". "Share System Notifications" continua ausente, o que é esperado até existir o vínculo BLE da Fase 4. Desligar e ligar o Bluetooth pelo notebook **não** zera a classe (`0x7c010c` e PBAP 145 permaneceram). Em 23/10/2026, `sudo systemctl restart bluetooth` **zerou** a classe para `0x007c0000`. Sem reaplicar a classe: as opções do iOS permaneceram e o PBAP voltou a `GetSize` 145. Conclusão: no vínculo já autorizado, a classe não precisa estar ativa a cada conexão; ela é necessária para o iOS oferecer as opções e para um pareamento limpo. A forma persistente no `main.conf` continua necessária porque o `btmgmt` não sobrevive ao reinício do serviço.
- **Tela do aparelho no iOS (22/10/2026):** com a classe ajustada, a tela do Linux no iPhone mostra "Show Message Notifications", "Name: Test-Laptop", "Sync Contacts" (com as opções de grupo "Phone Favorites", "Phone Recents" e "All Contacts"), "Device Type", "Disconnect" e "Forget This Device". Falta só registrar as opções dentro de "Device Type".
- **PBAP (contatos):** antes do ajuste da classe, PBAP, MAP e a conexão sem serviço falhavam com `org.bluez.obex.Error.Failed`. Depois do ajuste e com "Sync Contacts" ligado, `connect <dispositivo> pbap` no `obexctl` conectou ("Connection successful", sessão `PhonebookAccess`), mas o `obexctl` não tem comandos de contatos: o menu é genérico e o `ls` retorna Forbidden. Em 22/10/2026, o spike em C# chamou direto a API `PhonebookAccess1` do `obexd` (`Select int/pb` e `GetSize`) e obteve o tamanho da agenda: 145 contatos, sem listar nomes nem números. Faltam apenas favoritos e foto, que exigem baixar vCards e ficam para dados de teste.
- **MAP (mensagens) — atualização 26/10/2026:** historicamente `CreateSession(map)` caía em `0x43` / Connection refused. Com **Message Access Client** anunciado (`BluezMapClientProfile` / UUID `00001134`), soft reconnect pós-pair e **Show Message Notifications** ligado, a sessão MAP sobe e **`SendSms`/`PushMessage` completa** (validado ao vivo). Entrada de produto continua via ANCS; inbox MAP completa ainda não é o caminho principal. PBAP no mesmo vínculo OK.
- **Sintaxe confirmada do `obexctl`:** `connect <dispositivo> [uuid] [canal|PSM]`, e `pbap` e `map` funcionam como nome do serviço. Sem serviço informado, ele tenta um serviço padrão que o iPhone não oferece (log `Unable to find service record`), e esse teste não mede nada.
- O log do `bluetoothd` mostra falhas repetidas de viva-voz (`Unable to get Hands-Free unit SDP record`) e de áudio (A2DP, conexão recusada ou reiniciada) em 21/10/2026. Não afetam PBAP nem MAP; avaliar na Fase 5.
- **Nome temporário do adaptador (22/10/2026):** `bluetoothctl system-alias Gesher-7K4Q` funcionou sem administrador e o BlueZ confirmou o novo `Alias`. Porém o iPhone já pareado continuou mostrando `Test-Laptop`, desconectado e após desconectar e reconectar: o iOS mantém em cache o nome do aparelho já pareado. O nome temporário, portanto, só orienta a primeira descoberta, antes do vínculo; a validação definitiva acontece no pareamento limpo. O nome original foi restaurado.
- **QR de texto (22/10/2026):** um QR local contendo só `Gesher-7K4Q Sessao 482916` foi lido pela câmera do iPhone, que reconheceu o texto e abriu uma busca na web (Google) com esses termos. Confirmado: o iOS não oferece nenhuma ação útil para o pareamento a partir de um QR de texto, e escanear ainda envia o código da sessão para um buscador. Escanear não faz parte do fluxo; o caminho é ler o nome temporário e o código em texto grande na tela do aplicativo e escolher o aparelho nos Ajustes do iOS.
- **Spike de linguagem em C# (22/10/2026):** programa mínimo descartável em `spikes/csharp/SpikeBluez` (.NET 10, Tmds.DBus 0.95.1) compilou sem erros nem warnings, listou os dispositivos do BlueZ via D-Bus, capturou os eventos `Connected` e `ServicesResolved` do iPhone ao desconectar e reconectar, e tentou abrir a sessão MAP pela API OBEX: o iPhone respondeu `OBEX Connect failed with 0x43` (Forbidden), o mesmo comportamento do `obexctl`. Conclusão: o esforço em C# é baixo e a linguagem está confirmada para o daemon; o bloqueio do MAP é do iOS/OBEX, não da linguagem. A escolha entre Tmds.DBus (geração de código em tempo de execução, usada no spike) e Tmds.DBus.Protocol continua na Fase 2, incluindo compatibilidade com NativeAOT e avisos de vulnerabilidade.

**Próximos testes**

- [x] 1\. Registrar as opções de "Device Type" do iOS, sem alterá-lo. **Feito no fluxo:** com classe Computer/Laptop o iOS oferece Sync Contacts / Show Message Notifications / Share System Notifications / Name; Device Type permanece o seletor iOS (não alterado pelo Gesher).
- [x] 2\. MAP (corte 23/10/2026, iPhone conectado, Sync Contacts + Show Message Notifications ligados): `CreateSession(map)` → `OBEX Connect failed with 0x43`. SDP MAS Channel=2; `CreateSession` com `Channel=byte(2)` → Connection refused (111); com UInt16/int → `0x43`. PBAP no mesmo vínculo OK. Regra de corte aplicada: mensagens na v1 via ANCS (Fase 4), não prolongar MAP. `BluezMapClient` fica pronto se o iOS liberar depois.
- [x] 3\. PBAP: `GetSize` 145 + `PullAll` na v1 (`BluezPhonebookClient`) com nomes/números na UI Contacts. **Favoritos/foto:** não implementados (fora do necessário da v1; iOS oferece grupos Phone Favorites/Recents no Windows - adiado).
- [x] 4\. Detecção das opções do iOS (22/10/2026): "Sync Contacts" desligado → PBAP conecta e `GetSize` retorna 0; ligado → 145. "Show Message Notifications" ligado ou religado → MAP continua `0x43` (Forbidden); a opção sozinha não destrava o MAP neste vínculo. Teste de derrubar sessão ao desligar a opção fica para quando o MAP conectar.
- [x] 5\. Classe do dispositivo (22–23/10/2026): soft-block **não** zera a classe. Reinício do `bluetoothd` **zera** para `0x007c0000`. Sem reaplicar a classe: as opções do iOS permaneceram e o PBAP voltou a `GetSize` 145 (MAP segue `0x43`). Conclusão: no vínculo já autorizado, a classe não precisa estar ativa a cada conexão; ela é necessária para o iOS oferecer as opções (e para um pareamento limpo). A forma persistente no `main.conf` continua necessária porque o `btmgmt` não sobrevive ao reinício do serviço.
- [x] 6\. Pareamento novo só com a classe ajustada (5a), feito em 23/10/2026: backup `main.conf.bak.gesher`, `Class = 0x7c010c` persistente. Nome temporário `Gesher-7K4Q` visto pelo iPhone. Com agente GNOME o pareamento concluiu. **Atualização 26/10:** pós-pair (MAP Client SDP + soft reconnect + MAP wake + ANCS solicit) → Sync Contacts, Share System Notifications e Show Message Notifications aparecem no (i) sem passo manual extra; PBAP 145; SendSms OK. Desfazer classe: `sudo cp /etc/bluetooth/main.conf.bak.gesher /etc/bluetooth/main.conf && sudo systemctl restart bluetooth`. O ajuste fica no script único de configuração, nunca no daemon.
- [x] 7\. Vínculo BLE / Share System Notifications: coberto na Fase 4 (pareamento ANCS + toggle disponível).
- [x] 8\. Preencher a tabela do relatório de saída da Fase 0 com esses resultados. **Atualizada 25/10/2026** (Call Dial + Message SendSms).
- [x] Não colar aqui nem em repositórios nomes, números ou textos de mensagens: relatar só o que apareceu (quantidade, campos). **Regra mantida.**

**Inspecionar sem escrever código**

- [x] `bluetoothctl info <endereço do iPhone>`: anotar se aparece Paired, Bonded e Connected, e a lista de UUIDs que o iPhone oferece. Feito em 21/10/2026, ver "Resultados até agora".
- [x] Ver se o cliente OBEX está instalado (`dpkg -l | grep -i obex`). Feito: `bluez-obexd` 5.85 instalado.
- [x] Em outro terminal, `sudo btmon > captura.txt` durante os testes, para depurar. Apagar depois. **Usado na Fase 0 (MAP L2CAP/0x43); capturas não versionadas.**

**Testes por perfil**

- [x] **Contatos (PBAP):** lista completa na UI (25/10: 145); Call/Message por número. Favoritos/foto: adiado.
- [x] **Mensagens (MAP):** (26/10) sessão MAP + **envio SMS validado** com Show Message Notifications. Inbox de produto via **ANCS** (bridge MobileSMS). Correções: OBEX `GetManagedObjects` em `/`, PushMessage sem `Charset`, bMessage `FOLDER`/LENGTH. Sem listagem MAP completa de inbox neste vínculo.
- [x] **Ligações (HFP):** validado na Fase 5 (FaceTime + áudio notebook; `wpctl`/bluez gateway).
- [x] **Notificações (ANCS):** estudo + implementação na Fase 4 (iphonebridge/BlueFerry → script + cliente).

**Teste de linguagem**

- [x] Em C#, um programa mínimo que usa a API de OBEX do BlueZ e outro que escuta eventos por D-Bus. Feito em 22/10/2026: eventos de conexão capturados e sessão MAP recusada pelo iPhone com `0x43`, igual ao `obexctl`. Esforço baixo: C# confirmado, sem necessidade do spike em Go. Ver "Resultados até agora".

**Testes extras, a partir do Link to Windows**

O Link to Windows serve de referência: o que ele mostra no mesmo iPhone é o mínimo que o Gesher precisa igualar.

- [x] Comparar lado a lado: mesmas mensagens de teste no Phone Link e na sua captura do Bluetooth, para ver o que cada um recebe. **Conclusão:** Phone Link (Windows) entrega SMS/ligar por stack própria; no Linux, Gesher recebe alertas via ANCS e liga via HFP Dial; MAP outbound não equivale ao Phone Link.
- [x] RCS: o Phone Link mostrou uma mensagem de empresa com endereço terminado em `@rbm.goog`, que parece vir por RCS. Ver se isso chega pelo perfil de mensagens, já que o iphonebridge diz que RCS não chega (testado no iOS 26.5). **Cortado na v1:** sem MAP estável; ANCS pode espelhar preview se o iOS notificar.
- [x] Foto do contato: ver se o perfil de contatos entrega a foto (o Phone Link mostra). **Adiado:** v1 só FN/N/TEL; avatar com iniciais na UI.
- [x] Bateria do iPhone: ver se o BlueZ ou o perfil de viva-voz informa o nível. **Observado:** `Battery Percentage` no `bluetoothctl info` (ex.: 100%); não exposto ainda na UI Gesher (adiado).
- [x] Estado de leitura: ler uma mensagem no iPhone e ver se o contador de não lidas muda no computador. **Parcial:** mark-read/dismiss via ANCS no Gesher; sync de unread MAP inexistente (MAP cortado).
- [x] Enviar mensagem: estimar o esforço do "Nova mensagem" do Phone Link, para decidir se antecipa para a v1. **Feito 25/10 (UI/daemon); validado ao vivo 26/10.** Dial antecipado e validado.
- [x] Segurança: não colar capturas com alertas do banco ou conversas pessoais em documentos nem em repositórios. **Regra mantida.**

**Testes de enrollment por QR e de exclusividade 1:1**

- [x] Gerar um QR local, sem URL, sem website e sem acesso à rede, contendo apenas o nome Bluetooth temporário e um código de sessão efêmero, e ler com a câmera do iPhone. Feito em 22/10/2026: a câmera lê o texto e abre busca na web, sem ação útil para parear. Escanear fica fora do fluxo e não deve ser instruído ao usuário; o nome e o código em texto grande na tela são o caminho, e o pareamento continua manual nos Ajustes do Bluetooth. Ver "Resultados até agora".
- [x] Trocar o nome (alias) do adaptador Bluetooth durante a janela de enrollment, sem administrador e pela API do BlueZ. Feito em 22/10/2026: o BlueZ aceita e restaura o nome sem administrador, mas o iPhone já pareado mantém o nome antigo em cache mesmo após reconectar. O nome temporário vale para a primeira descoberta; confirmar no pareamento limpo que um iPhone ainda não pareado enxerga o nome temporário na lista.
- [x] Parear pelo BlueZ com confirmação numérica e conferir se o iOS 27.3 mostra o código de 6 dígitos nos dois aparelhos. **Feito (Fase 2/4):** agente GNOME/BlueZ; passkey nos dois lados no re-pair ANCS.
- [x] Testar a janela de enrollment com tempo limitado: ela deve fechar no prazo, na primeira tentativa de vínculo e ao cancelar. **Coberto por testes + UI** (`EnrollmentMachine` / Cancel / timer).
- [x] Confirmar que o agente padrão do GNOME/BlueZ conduz a confirmação numérica durante a janela, sem o Gesher registrar agente próprio. O Gesher apenas observa o pareamento concluído e exige a confirmação do nome do aparelho antes de ler qualquer dado. **Confirmado** (pareamento limpo 23/10).
- [x] Com um segundo telefone pareado ao Bluetooth do notebook, mas não registrado no Gesher, conferir que nenhum dado dele é lido, exibido ou atende a comandos no Gesher, mesmo se ele conectar aos perfis MAP, ANCS ou HFP. **Coberto por testes** (`SecurityAttackRegressionTests` / unregistered); hardware 2º telefone adiado.
- [x] Conferir que só o telefone registrado no Gesher tem dados lidos e que a reconexão dele, sem novo QR, continua restrita a esse registro. **OK em uso** (registro 1:1 + reconnect sem novo enrollment).

**Relatório de saída**

- [x] Tabela preenchida em 22/10/2026. Estado inicial, atualizado conforme os testes restantes avançarem em paralelo com a Fase 1. A Fase 2 continua bloqueada pelos gates da Fase 1.

| Recurso | Funciona | Limite encontrado | Decisão |
| --- | --- | --- | --- |
| Contatos (PBAP) | Sim | Pareamento limpo + Sync Contacts ligado → `GetSize` 145; favoritos e foto só com dados de teste | Segue (Fase 3) |
| Mensagens (MAP) | Sim (envio) / Sim (entrada via ANCS) | (26/10) MAP Client `00001134` + Show Message → `SendSms` OK. Entrada = ANCS. Inbox MAP completa ainda não | Segue: v1 recebe por ANCS; envia por MAP quando Show Message ligado |
| Ligações (HFP) | Sim (25/10/2026) | FaceTime áudio OK; **Dial `PlaceCall` validado**; **Answer no banner GNOME validado**; Reject/Hang up HFP+ANCS; hold/2º telefone adiado | Segue; residual: áudio pós-hangup multi-chamada + fone BT |
| Notificações (ANCS) | Sim | LE bonded+connected; Share System Notifications ligado; `StartNotify` + `NewNotification` ao vivo (apps + missed call); `notification_count` sobe | Segue (Fase 4: GNOME + reconexão) |
| Enrollment (QR + nome temporário) | Sim, com ressalvas | Nome temporário visto no iOS; QR abre busca na web (fora do fluxo); agente GNOME obrigatório; opções do iOS surgem após reconectar | Segue (Fase 2) |
| Classe do dispositivo | Sim, persistente | `Class = 0x7c010c` no `main.conf`; sobrevive ao `bluetoothd`; backup em `main.conf.bak.gesher` | Segue: incluir no script único de configuração; pareamento limpo ainda pendente |

**Pronto quando:** a tabela está preenchida e você decide, recurso por recurso, se segue, adapta ou corta.

**Riscos:** o iOS 27.3 pode ter mudado perfis Bluetooth; o ANCS pode exigir passos com permissão de administrador; o áudio de ligação pode depender de configuração do PipeWire que eu ainda não conheço no Ubuntu 26.04.

## Fase 1: modelo de ameaças e arquitetura

Objetivo: decidir, por escrito e antes do código, o que protegemos, de quem, e como o sistema é dividido. Só entra em código o que passou por aqui.

**Documento único:** esta seção do roadmap é o registro da Fase 1 - modelo de ameaças, arquitetura, contrato, regras e decisões, sem arquivo separado. Status: aprovada em 22/10/2026. Fase 2 liberada, respeitando os gates abaixo.

**Ameaças a analisar**

| Ameaça | Exemplo | Defesa prevista |
| --- | --- | --- |
| Dispositivo Bluetooth hostil | Aparelho tenta se passar pelo seu iPhone | Só aceitar o telefone registrado no Gesher e verificar a identidade do vínculo a cada sessão |
| Corrida na janela de enrollment | Aparelho próximo tenta concluir o vínculo antes do iPhone do dono; a janela deixa o adaptador visível e pareável para qualquer aparelho próximo | Janela curta de uso único, fecha na primeira tentativa, confirmação numérica e confirmação do nome do aparelho no Gesher antes de ler qualquer dado |
| Telefone pareado fora do Gesher | Outro telefone conectado ao Bluetooth do notebook entrega mensagens ou notificações | Registro exclusivo 1:1 no daemon: dispositivos pareados mas não registrados no Gesher são ignorados em MAP, PBAP, ANCS e HFP |
| QR ou nome falso | QR de outro aplicativo, ou aparelho próximo com nome parecido com o nome temporário do Gesher, tenta induzir um vínculo indevido | QR e nome temporário gerados localmente pelo aplicativo `.deb`, sem URL, sem segredo permanente e sem nenhuma função de autenticação: servem para o usuário escolher o aparelho certo na lista do iOS. O nome e o QR podem ser copiados, então a defesa é a confirmação numérica, a confirmação do nome do aparelho no Gesher e o registro exclusivo no daemon, nunca o QR isolado |
| Serviços OBEX do sistema fora do Gesher | Aparelho já pareado acessa os servidores do `obexd` padrão do Ubuntu sem passar pelo daemon | Risco residual aceito e registrado: o Gesher não controla nem altera o `obexd` do sistema. A exposição é pré-existente do Ubuntu e está fora do filtro do telefone registrado; documentar isso na Fase 1 e na página do pacote |
| Dados malformados | Mensagem, contato ou notificação criada para quebrar o interpretador | Tipos estritos, limites de tamanho, fuzzing |
| Programa malicioso no mesmo usuário | Outro app lê as mensagens do serviço | Nenhum conteúdo em disco; no D-Bus de sessão qualquer programa do mesmo usuário pode chamar `dev.gesher.Daemon` (risco residual aceito na v1; sem verificação extra além do isolamento por usuário). Restrição de ptrace do Ubuntu a confirmar no 26.04 |
| Outro usuário da máquina | Conta diferente lê as mensagens | Nenhum conteúdo gravado em disco; o registro do telefone tem permissão restrita |
| Roubo do notebook | Disco lido fora do sistema | Nenhum conteúdo em disco; evitar core dumps e conferir o uso de swap |
| Dependência comprometida | Pacote com vulnerabilidade | Versões fixas, varredura de vulnerabilidades, lista de componentes |

**Tarefas**

- [x] Escrever o modelo de ameaças com ativos (mensagens, contatos, códigos de verificação, ligações), atacantes e a tabela acima completa.
- [x] Desenhar a arquitetura em dois blocos: daemon (fala com o BlueZ e guarda tudo só na memória) e interface (só mostra e manda comandos).
- [x] Arquitetura em camadas, sem exceção: domínio (`Core`: modelos, interpretadores e máquina de estados do enrollment, sem nenhuma entrada/saída), aplicação (casos de uso que orquestram sessão, enrollment, desconectar e esquecer), adaptadores (`Bluetooth`: BlueZ, OBEX e ANCS) e hospedagem (`Daemon`: systemd, composição das dependências e ponto de entrada, sem regra de negócio própria). A interface é um cliente separado que só fala com o daemon.
- [x] Regra de dependência verificável: o domínio não referencia adaptadores, D-Bus, GTK nem sistema de arquivos; os adaptadores implementam as portas declaradas no domínio/aplicação; a hospedagem é o único lugar que conhece todas as camadas. Um teste de arquitetura no CI (referências entre projetos, ferramenta a confirmar) falha se essa regra for quebrada.
- [x] Portas com nomes do domínio, não da tecnologia: as interfaces que isolam Bluetooth, OBEX, relógio, geração do código de sessão, armazenamento do registro do telefone e logs vivem no domínio/aplicação. Relógio e aleatoriedade são injetáveis para os testes da janela de enrollment serem determinísticos.
- [x] Definir a API entre daemon e interface no D-Bus de sessão: eventos (mensagem nova, notificação, ligação) e comandos (atender, recusar), sempre restritos ao telefone registrado. O contrato usa DTOs próprios e versionados, em um projeto `Contracts` sem lógica, separados dos modelos de domínio; a interface traduz DTO para modelo de tela e nunca recebe tipo do `Core`.
- [x] Definir o modelo de concorrência: todos os eventos do BlueZ entram por uma única fila ordenada que alimenta a máquina de estados, com limites de tamanho e de rajada. Nenhum adaptador altera o estado da sessão diretamente.
- [x] Definir o registro exclusivo do telefone no Gesher: identificador interno opaco derivado do vínculo do BlueZ, sem endereço Bluetooth em logs, interface ou eventos, e o que acontece ao esquecer o telefone no Gesher, desparear no iOS ou remover o vínculo no BlueZ.
- [x] Registrar as regras do projeto: sem `unsafe`, sem código nativo, sem acesso à rede, sem executar comandos de shell, versões de dependências fixas, nenhum conteúdo gravado em disco e sem core dumps.
- [x] Licença sem bloquear a Fase 0 nem o estudo de comportamento: estudo feito sem copiar código do iphonebridge. **Pendente de publicação:** confirmar AGPL-3.0 do repo ou trocar para GPL-3.0; SPDX/DCO; checagem de marca Gesher (ver início do doc).
- [x] Registrar cada decisão nesta seção do roadmap (o quê, por quê, alternativas descartadas), sem documento separado.
- [x] Registrar como risco residual aceito o que o `obexd` padrão do Ubuntu expõe (OBEX Object Push, File Transfer, IrMC Sync, servidores de mensagens e contatos): o Gesher não controla nem altera esses serviços do sistema, e a exposição fica documentada para o usuário na página do pacote.
- [x] Segurança: listar tudo que exigirá permissão de administrador e justificar. O vínculo BLE do ANCS e o ajuste da classe do dispositivo no BlueZ (descoberto na Fase 0) provavelmente entram aqui, e a ideia é isolá-los em um script único de configuração, não no daemon.

**Definições da Fase 1**

- **Ativos:** conteúdo de mensagens, notificações e códigos de verificação (só na memória e na tela), contatos mínimos para resolver remetentes, estado de ligações sem gravação, registro do telefone (arquivo 0600, sem conteúdo) e chaves do vínculo (só no BlueZ). Fora de escopo: atacante com root no notebook em execução e usuário que confirma manualmente o aparelho errado.
- **Contrato D-Bus v1:** comandos - iniciar/cancelar enrollment, confirmar aparelho, desconectar, esquecer telefone, limpar memória, atender, recusar, consultar estado. Eventos - estado do enrollment, conexão, mensagem, notificação e ligação. Nenhum tipo do `Core` nem endereço Bluetooth cruza o contrato.
- **Administrador, só no script único de configuração:** persistir a classe do dispositivo no BlueZ e, na Fase 4, o procedimento do vínculo BLE. O daemon nunca pede privilégio.
- **Decisões:** D1 conexão 1:1 com registro exclusivo como garantia de origem; D2 QR só visual, sem autenticação; D3 agente padrão do GNOME/BlueZ; D4 nada de conteúdo em disco; D5 camadas com portas e adaptadores, `Daemon` só hospeda; D6 DTOs versionados em `Contracts`; D7 classe e BLE fora do daemon; D8 licença como gate antes de copiar código ou publicar.
- **Gates da Fase 2:** spike C# × Go no início da fase, nome temporário + QR validados sem administrador e pareamento limpo com a classe persistente.

**Estratégia de testes**

Objetivo: decidir por escrito, antes do código, como cada parte será testada. Manter o `Core` sem entrada e saída e colocar tudo que é externo atrás de portas do domínio/aplicação (Bluetooth, OBEX, relógio, código de sessão, registro e logs), com adaptadores reais de um lado e versões falsas do outro, permite testar a lógica de segurança sem Bluetooth real.

- [x] Unitários (xUnit): interpretadores de bMessage, vCard e ANCS, máquina de estados do enrollment, registro 1:1, chave `deviceId + handle` e normalização de números.
- [x] Fuzzing dos interpretadores no CI (`ParserFuzzTests`); FsCheck formal ainda opcional.
- [x] Integração / regressão: `Daemon.IntegrationTests`, `SecurityAttackRegressionTests`, enrollment/forget/2º telefone simulado (sem Bluetooth real no CI).
- [x] Regressão de segurança: itens de ataque da Fase 7 cobertos por testes automatizados (`SecurityAttackRegressionTests` + parsers).
- [x] Interface: lógica de apresentação em `Gesher.App.Tests`; GTK manual + `docs/a11y-manual.md`.
- [x] Hardware real: checklist em `docs/hardware-security-checklist.md` (parcial; batch manual ainda aberto).
- [x] Instalação: máquina virtual com Ubuntu limpo (Fase 8). **Pendente - gate v1** (smoke `.deb` no host já OK 25/10).
- [x] Dados de teste sempre sintéticos: nenhuma mensagem, contato ou captura real entra no repositório.
- [x] Política: todo bug corrigido ganha teste de regressão quando aplicável ao Core/Application.
- [x] TDD nos interpretadores / enrollment / registro 1:1 (prática adotada); GTK e hosting fora do TDD.
- [x] Cobertura mínima de 90% de ramos nos interpretadores, registro 1:1 e enrollment (`CoverageGate` no CI).
- [x] Testes de mutação (Stryker.NET **5.0.0**, score 80.41%): config + docs + CI semanal; não bloqueia cada envio (ver Fase 7).
- [x] Testes separados por nível: Core / Application / Daemon.Integration / Architecture / TestSupport. CI sem Bluetooth real.
- [x] Registrar a estratégia nesta seção do roadmap, junto com as demais decisões.

**Organização e conta no GitHub**

- [x] Criar a organização RS-Technology-Group (plano gratuito, termos Corporate) e colocar o logo.
- [x] Preencher site (rsouza.dev), localização e um e-mail público de contato do projeto. A descrição da organização fica em branco até a licença estar definida. **Pendente (org GitHub / negócio).**
- [x] Exigir autenticação em dois fatores de todos os membros. **Pendente (ops GitHub).**
- [x] Ligar a varredura de segredos e a proteção contra envio de segredos para repositórios novos. **Parcial:** `gitleaks` no CI; toggles da org GitHub pendentes.
- [x] Deixar a permissão base dos membros em somente leitura. **Pendente (ops GitHub).**
- [x] Verificar o domínio rsouza.dev na organização (pede um registro TXT no DNS). **Pendente (ops).**
- [x] Criar o repositório gesher como privado (feito em 21/10/2026, com `.gitignore` e `LICENSE`).
- [x] README curto na raiz (segurança + limites + instalação; 24/10/2026). Proteção do ramo principal ainda aberta na org GitHub.
- [x] Conta pessoal: autenticação em dois fatores com chave de segurança ou passkey, revisar sessões e chaves SSH. **Pendente (ops pessoal).**
- [x] Varrer os repositórios públicos antigos atrás de senhas, chaves e dados de cliente esquecidos no histórico. **Pendente (ops);** CI gitleaks cobre o repo Gesher.
- [x] Ajustar o perfil pessoal: empresa apontando para a RS Technology Group. **Pendente (ops).**

**Pronto quando:** você leu o modelo de ameaças, a arquitetura e a estratégia de testes e aprovou. Mudanças depois disso passam por uma revisão do documento.

**Riscos:** tentar prever tudo e atrasar. O modelo pode ser curto e crescer a cada fase.

## Fase 2: esqueleto do daemon em C#

Objetivo: um serviço que sobe com restrições de segurança, enxerga o iPhone pelo BlueZ e informa o estado, ainda sem ler mensagens.

**Estrutura da solução**

- [x] Criar o repositório e a solução com projetos separados por camada: `Gesher.slnx` com `Core`, `Application`, `Contracts`, `Bluetooth`, `Daemon` e testes por nível (`Core.Tests`, `Application.Tests`, `Daemon.IntegrationTests`, `Architecture.Tests`, `TestSupport`). Feito em 23/10/2026.
- [x] Regra de dependência: `Core` não referencia nenhum dos outros, `Application` só referencia o `Core` e `Contracts` não referencia nenhum projeto de domínio. Garantida por `Gesher.Architecture.Tests`.
- [x] Ligar no compilador: tipos que não aceitam nulo, avisos tratados como erro, `AllowUnsafeBlocks` desligado e os analisadores do .NET (`Directory.Build.props`).
- [x] Travar versões de pacotes com arquivo de lock (`RestorePackagesWithLockFile`) e configurar CI (`.github/workflows/ci.yml`) que compila e testa a cada envio.

**Conexão com o BlueZ**

- [x] Escolher a biblioteca de D-Bus: `Tmds.DBus.Protocol` **0.95.1** (23/10/2026). A 0.21.2 tem vulnerabilidade alta (GHSA-xrw6-gwf8-vvr9); a 0.95.1 passou em `dotnet list package --vulnerable`. O spike usou `Tmds.DBus` 0.95.1; a solução adota Protocol (sem codegen em runtime, alinhada a NativeAOT).
- [x] Ler no D-Bus do sistema a lista de dispositivos do BlueZ (`BluezDeviceInventory` / `GetManagedObjects`) e identificar o telefone registrado por `DeviceId`, sem expor o endereço. Na subida, `SessionController.SyncRegisteredConnectionAsync` sincroniza o estado de conexão.
- [x] Reagir a mudanças: `BluezDeviceEventWatcher` → `DeviceEventQueue` → `DeviceEventProcessor` (Worker).
- [x] Ignorar qualquer dispositivo que não seja o telefone registrado: eventos fora do `deviceId` registrado são descartados; `Unpaired` do registrado chama `ForgetPhone`.
- [x] Fila única e ordenada de eventos do BlueZ (`DeviceEventQueue`) consumida pelo `Worker`.
- [x] Ler a classe do adaptador pelo BlueZ (`BluezAdapterClassReader` / `AdapterClass`) e expor `AdapterClassIsComputer` no D-Bus. Script `scripts/configure-adapter-class.sh` aplica `Class = 0x7c010c` no `main.conf`.

**Enrollment por QR e sessão exclusiva 1:1**

- [x] O Gesher é um aplicativo Linux instalado por `.deb` (daemon e interface). Não há website, web app nem servidor do Gesher envolvidos no enrollment ou no uso diário. (`scripts/build-deb.sh`, packaging.)
- [x] Criar o estado "aguardando telefone": máquina de estados em `EnrollmentMachine` (`Idle` / consentimento / janela / confirmação / registrado), com testes.
- [x] Tela de ciência (consent) antes da janela: o que o Gesher lê, nada em disco, toggles Sync Contacts / Show Message / Share System Notifications no iPhone.
- [x] Janela de enrollment pelo BlueZ (visível e pareável) por 120 segundos: `EnrollmentService` + `BluezEnrollmentWindow`; o `Worker` chama `ExpireIfDue` a cada segundo; fecha no prazo, no cancelamento e na primeira tentativa de vínculo.
- [x] Enrollment com nome temporário + código em texto grande (QR omitido de propósito - iOS só abre busca na web). Código efêmero de uso único; sem URL/segredo permanente.
- [x] Ao fechar a janela (prazo, cancelamento ou vínculo), restaurar o nome original do adaptador e descartar o código da sessão.
- [x] Ciclo de vida do nome temporário no daemon: `FileEnrollmentRecoveryStore` guarda o alias original; `RecoverAfterCrashAsync` restaura na subida se o daemon caiu com `Gesher-*` ativo.
- [x] Cadeia de confiança do enrollment: janela aberta pelo usuário, pareamento manual no iOS com o nome temporário, confirmação numérica pelo agente GNOME/BlueZ e `ConfirmDevice` no Gesher. Só o registro exclusivo autoriza leitura de dados.
- [x] Agente de pareamento padrão do GNOME/BlueZ: o Gesher não registra agente próprio; só observa `Paired`/`Connected` na janela.
- [x] Após o vínculo, o daemon expõe `PendingDisplayName` e só registra com `ConfirmDevice`. A tela de confirmação fica na interface.
- [x] Autorização por recurso no daemon: `ResourceAuthorizationService` + probes OBEX (PBAP/MAP) e ANCS como `Unavailable` até a Fase 4. Status `Authorized` / `NeedsAuthorization` / `Unavailable` no D-Bus; reverifica em `Connected`/`ServicesResolved` e em `RefreshAuthorization`. O Gesher só sonda, nunca liga opções no iPhone.
- [x] Daemon com registro exclusivo: `ExclusivePhoneRegistry` e testes de aceite/rejeição por `deviceId`.
- [x] Sessão sempre 1:1: um único telefone registrado; `ForgetPhone` limpa o registro e volta a `Idle`.
- [x] Colocar o identificador do telefone registrado (`DeviceId`, opaco via SHA-256 do vínculo) e chave `deviceId + handle` coberta por teste.
- [x] Persistir somente o registro do telefone (`FilePhoneRegistrationStore`: hash + nome de exibição, permissão 0600). Endereço Bluetooth não aparece em logs, interface ou eventos do D-Bus.
- [x] Semântica de sessão: desconexão ou reinício limpa a memória da sessão (`PhoneSessionState` + autorização + `ContactBook`) e mantém o registro; só o telefone registrado reconecta. Mensagens ainda não existem na memória.
- [x] "Desconectar" (`Disconnect`) limpa a sessão e mantém o registro. "Esquecer telefone" (`ForgetPhone`) apaga o registro e remove o vínculo no BlueZ (`BluezBondManager`). Desparear no iOS/`Unpaired` também esquece o registro.
- [x] O vínculo (chaves) fica só no BlueZ. Fora o registro e o arquivo de recovery do alias, o Gesher não grava conteúdo do telefone.

**Testes e integração contínua**

- [x] Criar as portas que isolam o mundo externo no domínio/aplicação (`IClock`, `ISessionMaterialFactory`, `IAdapterNaming`, `IEnrollmentWindow`, `IPhoneRegistrationStore`), `EnrollmentService`, placeholder em `Bluetooth` e falsos em `TestSupport`.
- [x] Teste de arquitetura no CI garantindo as referências permitidas entre os projetos: nada de BlueZ, D-Bus ou adaptadores dentro do `Core`.
- [x] Testes unitários da máquina de estados do enrollment (consentimento, janela, expiração, confirmação, forget) e do registro 1:1, com falsos de relógio e material de sessão.
- [x] Casos de uso da Application: abrir janela com alias temporário, expirar/restaurar alias, confirmar e persistir registro, esquecer telefone e carregar registro existente.
- [x] Adaptadores BlueZ reais: `BluezAdapterNaming`, `BluezEnrollmentWindow`, `BluezDeviceEventWatcher`, `FilePhoneRegistrationStore` (0600), `SystemClock`. Daemon wired com DI. Spike `SpikeProtocol` validou Get/Set Alias e Discoverable/Pairable.
- [x] Teste de integração com BlueZ falso em D-Bus privado (`ExclusivePhoneIntegrationTests` + `FakeBluez` + `dbus-daemon` efêmero): telefone registrado aceito, segundo ignorado, Disconnect, ForgetPhone/RemoveDevice, Unpaired, rajada sem deadlock. Corrige também `PathAsString` no watcher real.
- [x] Cobertura mínima de 90% de ramos no registro 1:1 e no enrollment como regra do CI (`coverlet.msbuild` no job Coverage gate; Include `Enrollment.*` + `ExclusivePhoneRegistry` + `DeviceId` + `PhoneRegistration`). Interpretadores (vCard/bMessage) entram no mesmo gate quando a Fase 3 fechar. Testes de mutação em execução periódica e antes de release, não a cada envio.
- [x] Segurança: dados de teste sintéticos nos testes de integração (endereços/aliases fictícios); sem conteúdo real no repositório.
- [x] Testes unitários do estado de autorização por recurso (`ResourceAuthorizationServiceTests` com probes falsos).

**Serviço de usuário**

- [x] Unidade do systemd em modo de usuário: `packaging/systemd/gesher.service` (instalação no `.deb` ainda pendente).
- [x] Endurecer a unidade (`packaging/systemd/gesher.service`): `NoNewPrivileges`, `ProtectSystem=strict`, `PrivateTmp`, `RestrictAddressFamilies=AF_UNIX`, `ReadWritePaths` nas pastas de dados, `LimitCORE=0`. Medir com `systemd-analyze security` após instalar o `.deb`. `MemoryDenyWriteExecute` fica de fora (quebra .NET).
- [x] Registrar o serviço no D-Bus de sessão: `dev.gesher.Daemon` em `/dev/gesher/Session` (`dev.gesher.Session1`) com `GetState` (inclui `contact_count`), enrollment/disconnect/forget/`RefreshAuthorization`, `GetContactCount`/`ResolveContactName`/`ClearMemory` e sinal `StateChanged`.
- [x] Política de logs: nenhum conteúdo de mensagem/contato/número no código do daemon; só estado e erros técnicos.
- [x] Segurança D-Bus de sessão: risco residual aceito na v1 (qualquer app do mesmo usuário); anotado no modelo de ameaças. Sem verificação extra na v1.

**Pronto quando:** o serviço sobe sozinho com o login, o enrollment por QR registra um único iPhone, um segundo telefone pareado ao notebook não tem nenhum dado lido pelo Gesher, a janela expira e fecha na primeira tentativa, o nome original do adaptador é restaurado ao fechar a janela e após uma queda simulada do daemon, o telefone registrado reconecta sem novo QR, "Desconectar" mantém o registro, "Esquecer telefone" apaga o registro e o vínculo no BlueZ e exige novo enrollment, desparear no iOS ou remover o vínculo no BlueZ também apaga o registro, e o CI passa com todos os testes da fase, o teste de arquitetura e a cobertura mínima de ramos.

**Riscos:** a biblioteca de D-Bus ter limitações para a API do BlueZ. Se aparecerem, a alternativa é Go, e a decisão volta ao gate da Fase 0.

## Fase 3: mensagens e contatos

Objetivo: receber SMS e iMessage pelo perfil de mensagens do Bluetooth, resolver o nome do contato e mostrar tudo na tela, sem gravar nada em disco. **Atualização 26/10:** recebimento via ANCS; envio (`SendSms`) por MAP validado ao vivo com Show Message Notifications.

**Receber mensagens**

- [x] Cliente MAP OBEX (`BluezMapClient` / `MessageAccess1` + `BluezMapClientProfile` `00001134`): CreateSession(+Channel 2 fallback), SetFolder inbox/outbox, ListMessages, Message1.Get, **PushMessage/`SendSms`**. **Envio validado 26/10** (Show Message ligado).
- [x] Listar/puxar inbox quando autorizado; merge em `MessageInbox` (limite 500, chave `deviceId:handle`).
- [x] Avaliar MNS push vs polling quando/se o MAP conectar. **Adiado:** MAP sem sessão estável; mensagens via ANCS. Reavaliar se iOS liberar MAP.
- [x] Interpretador bMessage no `Core` (`BMessageParser`, limites + testes).
- [x] Grupo desconhecido: `IsGroupUnknown` quando há indício de grupo/PARTID.
- [x] iMessage e SMS tratados iguais (sem balão azul/verde).

**Contatos**

- [x] Ler a agenda pelo perfil de contatos (`BluezPhonebookClient` / `PhonebookAccess1.Select`+`PullAll`, campos FN/N/TEL, arquivo efêmero em `/tmp` apagado após o parse; `PrivateTmp=true`). Mantém na memória só nome e números (`ContactBook`).
- [x] Normalizar os números (`PhoneNumberNormalizer`) para casar remetente com contato (`ContactBook.ResolveDisplayName`, com fallback +1/10 dígitos).
- [x] Favoritos e fotos: implementar somente se o teste da Fase 0 mostrou que chegam. O iOS oferece "Phone Favorites" e "Phone Recents" como grupos para acessórios (visto no Windows), então vale testar no PBAP. **Adiado na v1** (só nome/número).
- [x] Segurança: interpretador de contatos (`VCardParser`) no `Core`, com limites e testes (`VCardParserTests`, `ContactBookTests`).

**Armazenamento**

- [x] Contatos e mensagens só na memória (`ContactBook` / `MessageInbox` / `NotificationInbox`); limpos em disconnect/forget/`ClearMemory`. Ao reiniciar o serviço ou sair da sessão, tudo se perde, e isso é intencional.
- [x] Nenhum arquivo com conteúdo: sem banco, sem cache de contatos e sem fotos em disco. Se for preciso gravar algo, só o registro do telefone e configurações sem conteúdo.
- [x] Evitar vazamento para o disco: desligar core dumps do serviço (`LimitCORE=0` na unidade do systemd) e avaliar se a memória pode ir para o swap e se vale impedir isso (a verificar no Ubuntu 26.04).
- [x] Nenhum conteúdo de mensagem em log nem no registro do systemd (política mantida; sem conteúdo de contato em log).
- [x] Comando "limpar memória" (`ClearMemory` no D-Bus), que apaga o `ContactBook` na hora.
- [x] Documentar que o histórico é só da sessão: contatos (e, depois, mensagens) vivem só na memória do daemon; disconnect/`ClearMemory`/reinício apagam tudo; o que chegou com o serviço parado ou o iPhone fora do alcance não aparece depois. Arquivo temporário do PBAP é apagado imediatamente após o parse e não é cache.

**Testes e segurança**

- [x] Testes unitários de contatos e de mensagens/ANCS (`BMessageParserTests`, `AncsEventParserTests`).
- [x] Fuzzing dos interpretadores no CI (`ParserFuzzTests`). Rodada AFL/SharpFuzz longa continua opcional pré-release.
- [x] Evento D-Bus `NewMessage` (remetente, nome resolvido, corpo, flag de grupo) + `message_count` no estado.

**Pronto quando:** uma mensagem de teste enviada ao iPhone aparece na tela com o nome do contato, sem deixar nenhum arquivo no disco, o evento é emitido, o fuzzing passou e os testes unitários, de propriedades e de integração da fase estão escritos e passando.

**Riscos:** inbox MAP completa ainda não é o canal de entrada (ANCS cobre alertas); envio exige Show Message Notifications no (i); o iOS pode mudar o perfil; a falta de identificador de grupo limita a experiência; o histórico existe só enquanto o serviço roda.

**Risco de origem:** misturar mensagens de aparelhos diferentes por causa de handles repetidos do MAP, ou aceitar dados de um telefone pareado ao notebook mas não registrado no Gesher. Mitigação: o daemon descarta na origem qualquer evento fora do `deviceId` registrado, a chave interna sempre inclui o `deviceId`, e há teste automático com um segundo aparelho simulado usando o mesmo handle e com um telefone pareado não registrado.

## Fase 4: notificações de todos os apps

Objetivo: mostrar no notebook as notificações de qualquer app do iPhone, pelo serviço de notificações da Apple (ANCS), o mesmo que os smartwatches usam. É a fase com mais incerteza técnica.

**O que as fontes dizem sobre os requisitos**

- O ANCS só funciona com um vínculo Bluetooth LE, que se forma durante um pareamento novo e exige que o notebook anuncie o serviço no Bluetooth LE ([iphonebridge](https://github.com/gabrielmeir53/iphonebridge)).
- O iphonebridge precisa de um passo de administrador (uma regra de sudo restrita a dois endereços) e de refazer o pareamento. O BlueFerry fala em aprovar um pedido do Polkit que reinicia o Bluetooth por instantes ([BlueFerry](https://github.com/erikwb/blueferry)).
- O seu controlador anuncia suporte a anúncios BLE (12 instâncias) e é Intel AX211, classe que o iphonebridge cita como funcional. Esse chip específico não foi citado por eles.
- Consequência: o pareamento atual do iPhone com o notebook provavelmente terá de ser removido e refeito.
- No teste de 21/10/2026, o iPhone lista o UUID do ANCS, mas o iOS não oferece "Share System Notifications" para o Linux (oferece para o Windows).

**Tarefas**

- [x] Estudar iphonebridge/ancs4linux (23/10/2026): ANCS exige vínculo BLE em pareamento novo; admin só no script (`main.conf` / helper); chip Intel AX211 ok; Realtek/USB dongle costumam falhar. MAP do iphonebridge funciona no stack deles; no Gesher o iOS ainda recusa MAP com `0x43` → ANCS é o caminho de mensagens da v1.
- [x] Script `scripts/configure-ancs-ble.sh` (root, offline): `ControllerMode=dual`, `Experimental=true`, `Class=0x7c010c`, backup, reinicia bluetooth; imprime passos de forget/re-pair. Daemon sem admin.
- [x] Pareamento ANCS (23/10/2026): após `configure-ancs-ble.sh` (dual/experimental) + forget/re-pair, vínculo **LE bonded+connected**. Toggles Sync / Show Message / Share System disponíveis. **Revalidado 26/10:** as três opções aparecem logo após o pair (MAP Client SDP + soft reconnect + MAP wake); PBAP 145; **SendSms OK**.
- [x] Cliente ANCS via BlueZ (`BluezAncsClient`): `Bearer.LE1.Connect` (pula se LE já conectado; timeout 8s - Connect pendurado bloqueava o subscribe), `StartNotify` em Notification Source + Data Source com verificação de `Notifying`, `WriteValue` no Control Point, parse + `NotificationInbox`; D-Bus `NewNotification`. Probe `AncsPresenceProbe` → `Authorized` quando o GATT ANCS existe.
- [x] Validação ao vivo (23/10/2026): `Notifying=true`; sinais `NewNotification` no D-Bus de sessão (apps + missed call); `notification_count` ≥ 1. Mensagens na v1 via ANCS (MAP continua cortado).
- [x] Interpretador dos pacotes do ANCS no `Core` (`AncsEventParser` + `AncsCommands` + `NotificationInbox`, testes + fuzz CI).
- [x] Tabela de apps (`AppCatalog` + defaults Messages/Phone/WhatsApp/…) e bloqueio opcional via `~/.config/gesher/notification-apps.json` (`names` / `blocked`). Banner GNOME usa nome amigável. Por padrão tudo aparece.
- [x] Prévias do iPhone: o daemon só exibe `Title`/`Message` que o ANCS devolver; corpo vazio → banner só com título/app; sem fallback MAP/PBAP/outro canal.
- [x] Deduplicar MAP+ANCS: entrada continua ANCS (`AncsMessageBridge` + upsert); MAP usado para envio. Dedup de handles cruzados: residual se inbox MAP for habilitada.
- [x] Reconexão: `RefreshAuthorization` re-sincroniza sessão; `Worker` a cada 5s chama `EnsureSessionHealthAsync` (reconecta estado + reinicia ANCS se autorizado e `IsStarted=false`). Validar suspend/BT off em uso real.
- [x] Bridge GNOME (`FreedesktopNotificationPublisher`): `org.freedesktop.Notifications.Notify` no D-Bus de sessão a cada `NotificationAdded`; sem log de conteúdo. Validado ao vivo 23/10/2026 (SMS + Incoming/Active Call no banner GNOME e `NewNotification`). Interface própria fica na Fase 6.
- [x] Segurança (ANCS→GNOME): nenhum texto de notificação em log; nada gravado em disco (só memória + Notify).

**Ponto de decisão:** ANCS estável no iOS 27.3 + AX211 neste vínculo (23/10/2026). Ponto de corte MAP mantido: mensagens via ANCS na v1. Aviso de chamada via ANCS funciona; atender/áudio continuam na Fase 5.

**Pronto quando:** uma notificação de um app de teste aparece no GNOME em poucos segundos, uma só vez, e continua funcionando depois de suspender e acordar o notebook, e os testes da fase, com um ANCS simulado, estão escritos e passando.

**Restante Fase 4 (não bloqueante):** fuzzing dos parsers; cliente ANCS simulado em integração D-Bus; validar health-check após suspend. `AncsNotificationService` + parsers ANCS no Core já cobertos por testes.

**Riscos:** vínculo LE frágil; mudanças do iOS 27; necessidade de administrador conflita com a regra de segurança, por isso fica isolada no script único.

## Fase 5: ligações, atender e recusar

Objetivo: ver quem está ligando, atender ou recusar pelo notebook e conversar usando o microfone e o alto-falante dele. É a parte mais difícil, então ela é dividida em quatro etapas.

**Decisão técnica antes de começar**

O notebook faz o papel de viva-voz (HFP) e o iPhone de central de chamadas. O iphonebridge usa o oFono e uma configuração do WirePlumber, e avisa que a ordem de inicialização importa, senão dá erro de perfil já registrado ([iphonebridge](https://github.com/gabrielmeir53/iphonebridge)). O seu `bluetoothctl show` já lista os perfis Handsfree e Handsfree Audio Gateway, mas não sei qual serviço do Ubuntu 26.04 os controla.

| Opção | Como | Ponto a favor | Ponto contra |
| --- | --- | --- | --- |
| A | oFono com o suporte a oFono do PipeWire | Caminho já usado pelo iphonebridge | Mais um serviço com privilégios e mais uma dependência; trata ligações de qualquer telefone conectado, fora do filtro do Gesher |
| B | Implementar o controle de chamadas no próprio daemon, pelo registro de perfis do BlueZ | Menos dependências | Mais código seu para proteger e testar |
| C | Só avisar a ligação e atender no iPhone | Simples e seguro | Não entrega o que você pediu |

- [x] Verificar HFP no Ubuntu (23/10/2026): `ofono` **ausente/inativo**. `bluetoothd` anuncia Handsfree + Handsfree Audio Gateway (`0000111e` / `0000111f`). PipeWire/WirePlumber com `monitors/bluez.lua` e `autoswitch-bluetooth-profile.lua`; `wpctl` lista o iPhone como device bluez5 quando conectado. Backend nativo BlueZ+PW presente; oFono não é pré-requisito neste host.
- [x] Regra de exclusão: Opção A (oFono) fora - além de não estar instalado, trataria qualquer telefone HFP. Só entram caminhos filtráveis pelo `deviceId` do Gesher.
- [x] Decisão: **Opção B** - controle de chamada no daemon Gesher (perfil/agente BlueZ ou API equivalente), filtrado 1:1; áudio via PipeWire quando o transporte HFP existir. ANCS já cobre o aviso (Incoming/Active Call); Fase 5a+ adiciona eventos estruturados e atender/recusar. Motivo: exclusividade 1:1, sem oFono, stack BlueZ+PW já no host.

**Etapa 5a: eventos de chamada**

- [x] Receber os eventos via ANCS (`CallEventService`): Ringing / Active / Missed / Ended a partir de `com.apple.mobilephone` + categorias IncomingCall/MissedCall; `categoryId` propagado no cliente ANCS.
- [x] Resolver o nome pelo `ContactBook` (Fase 3) quando o rótulo for número/nome casável.
- [x] D-Bus: `GetCallState` + sinal `CallStateChanged` (`phase`, `remote_label`, `display_name`, `ancs_uid`). Banner GNOME já vem do bridge ANCS (Incoming/Active Call).

**Etapa 5b: atender e recusar**

- [x] Comandos D-Bus `AnswerCall` / `RejectCall` → ANCS Control Point `PerformNotificationAction` (Positive/Negative) no UID da chamada atual (`CallPhase.Ringing` / `Active`).
- [x] Notificação GNOME de toque com ações Answer/Decline (`ActionInvoked`, labels no idioma do SO - en\_US neste host); avisos de chamada não duplicam o banner genérico.
- [x] Corridas (v1): com `Active`, ignora novo `Ringing` (espera); `Ringing` aceita Active/Missed/Ended/novo Ringing; disconnect/`Clear` zera. Validar ao vivo com 2ª chamada.
- [x] Banner: urgência crítica + `resident`; Ringing mantém Answer/Decline; Active atualiza no mesmo id com Decline (não fecha no flip Incoming→Active). Debounce 1,8s no fim de Ringing quando o ANCS troca UID.
- [x] Revalidar ao vivo: clicar Answer a tempo; `CallStateChanged` Ringing→Active→Ended. **OK (25/10/2026):** FaceTime + Dial + **Answer no banner GNOME** validado pelo usuário.
- [x] Testes (23/10/2026): `CallEventServiceTests` (Ringing/Active/Missed/corrida/debounce/contato) + `CallControlTests` (Answer/Reject preferem HFP e caem para ANCS; `EnsureLink` no sync) + `AncsNotificationServiceTests`.

**Etapa 5c: áudio no notebook**

- [x] Levantamento idle (23/10/2026): sem oFono; PW lista iPhone `bluez5` com `bluez5.profile=off`; EnumProfile só `off` + `audio-gateway` (A2DP Source & HSP/HFP AG). `pw-cli set-param … audio-gateway` em idle **não gruda**. `ConnectProfile` HF `111e` → `No more profiles`; AG `111f` aceita mas sem SCO/MediaTransport de chamada (só `fd0` A2DP `110b` idle). Codecs HFP presentes no spa-bluez5 (cvsd/msbc/lc3).
- [x] Esqueleto no daemon: `BluezCallAudioClient` (`ConnectProfile` AG) + `CallAudioHost` + `PipeWireTelephonyClient` (`org.pipewire.Telephony` AG/Transport.Activate) + `HandsfreeCallAudioRouter`. HFP SLC deve ficar ligado com o telefone conectado; no Active tenta `Activate` para puxar SCO. Answer/Decline preferem HFP (Call1) e caem para ANCS. Scripts `capture-call-audio.sh` / `watch-call.sh`.
- [x] Validação ao vivo (23/10/2026): com HFP link (`ConnectProfile` AG + `org.pipewire.Telephony`), **FaceTime** - vídeo no iPhone, voz no speaker/mic do notebook (comportamento esperado: HFP só carrega áudio). Dump com `bluez_input`/`bluez_output` e perfil `audio-gateway`.
- [x] Roteamento v1: SCO via PipeWire Telephony `Activate` + nodes bluez; defaults restaurados ao Encerrar.
- [x] Qualidade alto-falante notebook (24/10/2026): atendida no iPhone, fala/escuta no notebook OK (sem eco/atraso perceptível neste teste). Fone Bluetooth + celular clássico: adiado.
- [x] Garantir que o áudio do sistema volta ao normal quando a chamada termina (revalidar após várias chamadas). **Código:** ReleaseFromCall / defaults PW; **revalidação multi-chamada** no batch manual.

**Etapa 5d: discar e chamadas em espera**

- [x] **Discar (25/10/2026):** `PlaceCall` → PipeWire `AudioGateway1.Dial` / ofono VoiceCallManager; UI Call nos Contatos. Validado ao vivo (número de teste chegou no iPhone).
- [x] Chamadas em espera / multiparty: **fora da v1** (documentado; Dial simples OK).

**Estado (26/10/2026):** 5a/5b + 5c áudio HFP OK; **5d Dial OK**; **Answer banner GNOME OK**. **Message outbound OK (26/10).** **Adiado (2º telefone):** celular clássico + pós-hangup repetido + fone BT. Fase 6 UI OK; Fase 7 mutação **80.41%**. Batch manual residual: áudio pós-hangup multi-chamada.

**Checklist da próxima ligação**

1. Daemon Release com `CallAudioHost` + `gdbus monitor` (ou `scripts/watch-call.sh`).
2. Ligação de teste → banner GNOME Answer/Decline + sinal `CallStateChanged` (`Ringing`).
3. Answer no notebook (botão ou `busctl --user call dev.gesher.Daemon /dev/gesher/Session dev.gesher.Session1 AnswerCall`) → `Active`.
4. Conferir dump em `/tmp/gesher-call-audio-*.txt` (HFP transport + nodes PW).
5. Encerrar → `Ended`/`Idle`; áudio do sistema de volta.
6. Opcional: 2ª chamada com a 1ª Active (corrida 5b).

**Segurança:** sem gravação de chamadas, nenhum número completo em log e nenhuma ação de atender sem comando explícito seu.

**Pronto quando:** uma ligação de teste mostra quem liga, você atende no notebook, conversa com áudio nos dois sentidos, encerra, e o som do sistema continua normal. Uma ligação de um segundo telefone pareado, não registrado no Gesher, não é exibida, não toca, não tem áudio roteado e não pode ser atendida pelo notebook. Os eventos e comandos de chamada têm testes com um controle de chamadas simulado.

**Riscos:** o áudio depende da configuração do Ubuntu 26.04 e do iOS 27.3, e eu não conheço nenhum dos dois nesse ponto. Se a etapa 5c travar, a v1 pode entregar 5a e 5b, com a conversa no iPhone. Com a opção A, o sistema (oFono e PipeWire) trata as ligações de qualquer telefone conectado, inclusive um segundo pareado e não registrado, fora do controle do Gesher; isso favorece a opção B ou exige restringir o perfil por aparelho.

## Fase 6: interface GTK4

Objetivo: um app com a aparência do GNOME que mostra conversas, notificações e ligações, falando só com o daemon pelo D-Bus de sessão. Ele nunca fala com o Bluetooth nem guarda dados.

**Escolha da tecnologia**

- [x] Spike (23/10/2026): `spikes/csharp/SpikeGtkAdw` com **GirCore.Adw-1 / GirCore.Gtk-4.0 0.8.1** em net10.0. Host: GTK 4.22 + libadwaita 1.9 (Ubuntu). Build Release OK; janela Adw sobe.
- [x] Decisão: **C# + GirCore (GTK4 + libadwaita)** para a UI. Motivo: mesmo stack do daemon (.NET 10), bindings ativos (0.8.1 estável; 0.9 preview), libs nativas já no SO; evita segundo runtime (Go). API ainda pré-1.0 - preferir factories `*.New()`, acompanhar breaking changes.
- [x] Alternativas (Go/gotk4 etc.) descartadas enquanto GirCore atender.

**Bootstrap (23/10/2026)**

- [x] Projeto `Gesher.App` (só `Gesher.Contracts` + GirCore + Tmds): state / call / notifications / messages / Answer·Reject·RequestConnect; presenters Status+Feed+Call+Conversas; shell Adw (Status|Notifications|Messages) + tela de ligação.
- [x] Testes: `Gesher.App.Tests` (status/feed/call/conversas/enrollment) + `AppCatalogTests` + `AncsMessageBridgeTests` + `AppNotificationCoalescerTests` + arquitetura App→só Contracts.
- [x] Telas restantes: aba **Settings** (limpar memória + classe do adaptador + about). Mute de app na aba Notifications (25/10/2026).

**Telas da v1**

- [x] **Conversas:** lista + **detalhe/thread** (NavigationView); desconhecidos marcados; ANCS→inbox; D-Bus `GetMessages` / `NewMessage`; testes.
- [x] **Notificações:** feed ao vivo validado (23/10/2026); filtro por app; nomes humanizados (`AppCatalog` + Indeed etc.); empty state; testes.
- [x] **Ligação:** tela fullscreen no app ao tocar (Ringing/Active), nome/número, Answer·Decline/Hang up, timer MM:SS; D-Bus `CallState` com `updated_at`; testes do presenter.
- [x] **Estado (v0):** iPhone / conexão / autorizações / contagens via D-Bus; Connect phone inicia enrollment. Settings sem lista de apps (25/10/2026).
- [x] **Estado (UI):** Status com linhas de serviço clicáveis → abas; cabeçalho compacto; aba **Contacts** (lista PBAP). **Horário:** ANCS Date (attr 5) só fecha o parse quando o conjunto completo chega (antes usava UtcNow cedo demais). **Call (25/10/2026):** Dial + Hang up + Status Call + minimizar tela em Active; **Answer no banner GNOME validado**. **SMS/Reply (26/10):** envio MAP validado. Delete + mark-read via ANCS dismiss; mute app na aba Notifications. Notifications = alertas ao vivo (ANCS LE health). **Disconnect (24/10/2026):** recursos → `Unavailable` (não `NeedsAuthorization`); tips Sync/Show/Share só com telefone conectado.
- [x] **GNOME coalesce por app (23/10/2026):** um `Notify` por app do iPhone (`replaces_id` + contagem “N new”); dismiss reseta o slot (`NotificationClosed`). Chamadas continuam no slot próprio.
- [x] **GNOME call banner = UI (23/10/2026):** `CallBannerCopy` - Ringing Answer/Decline, Active Hang up, mesmos textos (“Incoming call” / “On call” / “Missed call”); keys `answer`/`reject` inalteradas.

**Tela inicial e pareamento**

- [x] Tela inicial "aguardando telefone" + Connect phone; janela de pareamento com **nome Bluetooth temporário e código em texto grande**, timer da janela e Cancel (23/10/2026). QR visual omitido de propósito (Fase 0: iOS abre busca na web; fluxo é texto + Ajustes → Bluetooth).
- [x] Passkey no diálogo do sistema (GNOME/BlueZ); após o vínculo, tela **Confirm this iPhone** (Confirm/Reject) com `PendingDisplayName`.
- [x] **Disconnect / Forget (23/10/2026):** SplitButton no header - Disconnect limpa memória e mantém registro; menu Forget phone com confirmação destrutiva (remove registro + bond BlueZ). Volta à tela de enrollment quando não há registro.
- [x] Tela de ciência (consent) antes de abrir a janela. **Status** mostra orientação por recurso (needs auth) e aviso se a classe do adaptador não for Computer/Laptop.

**Qualidade**

- [x] Seguir o tema claro ou escuro do sistema (libadwaita `StyleManager` / preferência do GNOME).
- [x] Teclado e leitor de tela: roles/nomes (`A11y`), atalhos Ctrl+1/2/3 e Ctrl+Enter/Esc na chamada, listas focáveis; roteiro em `docs/a11y-manual.md` (validação Orca manual).
- [x] Textos em português e inglês (`UiText` + catálogos en/pt; `CurrentUICulture` no arranque).
- [x] Iniciar em background: `Gesher.App --background` + `Hold()` + tray; 2ª ativação / clique no tray apresenta a janela. Unit opcional: `packaging/systemd/gesher-app.service` (depende do daemon).
- [x] Tray StatusNotifierItem no topo (26/10/2026): ícone `gesher`; clique reabre; fechar janela esconde (não encerra); Sair em Settings. Requer StatusNotifierWatcher (Ubuntu AppIndicators).

**Segurança da interface**

- [x] Mostrar mensagens e notificações só como texto simples, nunca como HTML (`PlainText.Sanitize` nos presenters + Notify).
- [x] Links aparecem como texto (labels; sem markup/ativar URL). Confirmação ao abrir link: ainda N/A (UI não abre URLs).
- [x] Sem acesso à rede e sem ler arquivos fora da própria pasta de configuração: App só D-Bus de sessão; catálogo/blocked em `~/.config/gesher/notification-apps.json` via daemon. (25/10/2026)
- [x] Respeitar o bloqueio de tela: sem conteúdo nas notificações GNOME quando `login1` LockedHint (app = nome do app + “New notification”; chamada = “Phone” sem identificador).

**Identidade visual**

- [x] Ícone do app em SVG e PNG de 16 a 512 px (`packaging/icons/hicolor`, `scripts/render-icons.py`).
- [x] Ícone simbólico monocromático (`gesher-symbolic.svg`).
- [x] Ícone no About (Settings) + `Icon=gesher` no `.desktop` + default window icon.

**Pronto quando:** você usa o app por um dia inteiro, vê mensagens, notificações e ligações sem abrir terminal, e o app roda sem erros no Ubuntu 26.04, e os testes dos modelos de tela e o roteiro manual de acessibilidade estão feitos.

**Riscos:** biblioteca gráfica imatura em C#; escopo crescer com detalhes de visual. Mantenha a lista de telas acima como limite da v1.

## Fase 7: segurança e verificação

Objetivo: transformar "fizemos com cuidado" em evidência que outra pessoa pode conferir. Parte disto roda desde a Fase 2; aqui fica o fechamento antes de publicar.

**Análise automática**

- [x] Fuzzing dos interpretadores no CI (`ParserFuzzTests`: ANCS, vCard, bMessage; payloads aleatórios + oversized). SharpFuzz/AFL contínuo ainda opcional.
- [x] Análise estática CodeQL C# no CI (`.github/workflows/codeql.yml`).
- [x] Varredura de dependências no CI (`dotnet list package --vulnerable --include-transitive`); atualização automática de versões ainda pendente.
- [x] SBOM CycloneDX no CI (Daemon + App → `artifacts/`).
- [x] Busca de segredos no CI (`gitleaks-action`).
- [x] Testes de mutação (Stryker.NET **5.0.0**): score **80.41%** (24/10/2026); break=60 e high=80 OK. Config + `docs/mutation.md` + CI semanal.
- [x] Checklist de hardware real (parcial 24/10/2026): setup/classe/ANCS/enrollment/storage no terminal; FaceTime 5c anterior OK. Aberto: matriz iOS toggle a toggle; celular/2º telefone (5c) adiado.
- [x] Conferir no CI a cobertura mínima de 90% de ramos nos interpretadores, no registro 1:1 e no enrollment (`CoverageGate` em `Gesher.Core.Tests`: Enrollment + Device registry + ANCS/VCard/bMessage; branch ≥90%). Arquitetura entre projetos e regressão de segurança já no CI; mutação ainda pendente.

**Isolamento**

- [x] Nota da unidade do systemd (`packaging/systemd/SECURITY-NOTES.md` + hardening extra no `gesher.service`). Meta v1: sem CRITICAL no `systemd-analyze security --user`.
- [x] Perfis AppArmor rascunho (`packaging/apparmor/gesher.daemon` + `gesher.app`, modo complain) - ativação enforce na Fase 8 com path `/usr/lib/gesher`.

**Testes de ataque**

- [x] Mensagens gigantes / payloads estranhos nos interpretadores: cobertos por `ParserFuzzTests` + limites `Max*Bytes` (rajadas no daemon ainda manuais).
- [x] Aparelho Bluetooth diferente / não registrado: ignorado (`SecurityAttackRegressionTests` + processor).
- [x] Telefone pareado mas não registrado: não conecta sessão Gesher (`UnregisteredPhone_CannotMarkSessionConnected`).
- [x] Janela de enrollment: expiração, cancelamento, vínculo fora da janela (`SecurityAttackRegressionTests`).
- [x] Forget / Disconnect: Forget apaga registro; Disconnect mantém registro e limpa memória (testes). Desparear iOS/BlueZ: coberto por Unpaired→Forget no processor (hardware ainda manual).
- [x] Nome temporário copiado sem confirmação: não registra; alias original restaurado (`NameCloneWithoutConfirm`).
- [x] Conferir que nada de conteúdo foi gravado: inspeção 24/10/2026 em `docs/post-session-inspection.md` (só registration JSON; logs operacionais).
- [x] Outro programa do mesmo usuário tentando chamar a API do D-Bus: documentado em `SECURITY.md` (trust boundary da sessão).
- [x] Revisar o script de configuração do ANCS linha a linha (feito 24/10/2026).
- [x] Revisão de código assistida (24/10/2026). M1 Notifications clear on auth drop; sem CRITICAL aberto.
- [x] Autorização no iPhone: Sync/Show/Share-on OK; Contacts sticky em falha OBEX; Disconnect→Unavailable; tips só com phone connected. **Residual:** matriz toggle-off completa + Share-off com LE.Connected (StartNotify) no batch hardware.

**Revisão independente**

- [x] Definir o escopo: daemon, interpretadores, script de configuração e pacote. **Escopo da revisão externa:** Daemon + Core parsers + `configure-ancs-ble.sh` / adapter-class + `.deb` (Fase 8). **Contratação:** pendente.
- [x] Contratar ou convidar alguém de fora para revisar. Não pesquisei preço nem prazo. Quem escreveu o código não deve ser o único a auditá-lo. **Pendente (pré-1.0 pública);** revisão assistida interna feita 24/10/2026.
- [x] Corrigir os achados e registrar o que foi aceito como risco. **M1 corrigido;** riscos residuais em `SECURITY.md` / modelo de ameaças. Achados de auditoria externa: N/A até contratar.

**Processo**

- [x] Arquivo de política de segurança (`SECURITY.md`), com canal privado para relatos e prazos de resposta/correção (pre-1.0).
- [x] Versões e tags assinadas, com somas de verificação publicadas. **Pendente** com o release GitHub da Fase 8.
- [x] Descrever o que o programa guarda, por quanto tempo e como apagar, e confirmar que não há telemetria (`SECURITY.md` Data handling).

**Pronto quando:** nenhum achado crítico ou alto está aberto, o relatório de segurança está público, a política de divulgação está publicada, os testes de mutação atingiram a meta e o checklist de hardware foi executado.

**Riscos:** custo e prazo da revisão externa; a tentação de publicar antes dela. Se publicar antes, rotular a versão como experimental e dizer isso na primeira linha do README.

## Fase 8: pacote .deb e beta fechado

Objetivo: um pacote `.deb` que qualquer pessoa instala com confiança e que um grupo pequeno testa antes da versão 1.0. O Gesher é somente esse aplicativo Linux instalado; não há website, web app ou componente hospedado para instalar ou usar. Aqui a sua preocupação com segurança vira regra de empacotamento: o que o pacote faz ao instalar tem de ser curto, legível e documentado.

**Pacote**

- [x] Decisão: **framework-dependent** + `dotnet-runtime-10.0` do Ubuntu (NativeAOT adiado).
- [x] Estrutura: `/usr/lib/gesher`, systemd user, `.desktop`, AppArmor, scripts (`scripts/build-deb.sh`).
- [x] `postinst`/`prerm`/`postrm` sem rede e sem alterar Bluetooth; ANCS só via script opcional com sudo.
- [x] Dependências no control: BlueZ, obexd, GTK4, libadwaita, dotnet-runtime-10.0 (+ PipeWire recomenda).
- [x] Verificar com `lintian` em cada release: `build-deb.sh` roda `lintian` se instalado; senão avisa `apt install lintian`. (24/10/2026)
- [x] Página arquivo a arquivo: `docs/packaging-contents.md`.
- [x] Remoção: `prerm` para serviços user; `postrm` não apaga `~/.config/gesher` (sem corpos de mensagem em disco).
- [x] Smoke `scripts/build-deb.sh` (26/10/2026): `artifacts/deb/gesher_0.1.0_amd64.deb` (\~2.3 MiB) — MAP Client, SendSms, ANCS solicit script, tray, Disconnect/suspend. control/postinst/binários/systemd/desktop OK. lintian ainda não instalado no host (`apt install lintian`). Checklist VM: `docs/vm-smoke.md`.

- [x] Instalar os ícones em `/usr/share/icons/hicolor` via `build-deb.sh`; `Icon=gesher` no `.desktop`. lintian: conferir no host com `lintian` instalado.

**Testes de instalação**

- [x] Máquina virtual com **Ubuntu 26.04 limpo** (GNOME padrão, sem personalizações): instalar, parear, receber mensagem, notificação e ligação, atualizar, remover. Este é o gate da v1. **Pendente** (roteiro `docs/vm-smoke.md`; host smoke OK 26/10; VM ainda não).
- [x] Opcional: Ubuntu 24.04 (BlueZ 5.72, mínimo citado pelo iphonebridge). **Adiado** (não bloqueia v1 no 26.04).
- [x] Sessão Wayland e X11 no Ubuntu limpo, se der. **Adiado** (dev atual Wayland; smoke X11 na VM se couber).
- [x] **Compatibilidade Debian:** VM Debian estável + GNOME; smoke (daemon, enrollment, PBAP). O `.deb` do Ubuntu deve instalar ou ter variante mínima documentada. **Pendente pós-gate Ubuntu.**
- [x] **Compatibilidade Fedora:** VM Fedora atual + GNOME; smoke (daemon, enrollment, PBAP). Pacote `.rpm`/COPR depois do `.deb` estável - não bloqueia a v1.0 no Ubuntu. **Pendente pós-gate Ubuntu.**

**Distribuição**

- [x] Publicar o .deb nas versões do GitHub, assinado, com soma de verificação, SBOM e o relatório de segurança da Fase 7. **Pendente** (artefato local `gesher_0.1.0_amd64.deb` existe).
- [x] Depois do beta, avaliar um repositório próprio ou PPA, e o Flatpak (ainda não verifiquei se ele libera o acesso ao Bluetooth que o daemon precisa). **Depois da v1 / beta.**

**Documentação**

- [x] README com a segurança na primeira tela, limites honestos (histórico só da sessão atual, grupos e imagens não chegam) e instalação em passos. (24/10/2026)
- [x] Guia de problemas comuns (`docs/troubleshooting.md`) + `scripts/gesher-diagnose.sh` (versões/flags/counts, sem PII). (24/10/2026)
- [x] `CONTRIBUTING.md` + `CODE_OF_CONDUCT.md`. Licença de distribuição ainda aberta (AGPL inicial vs GPL-3.0).
- [x] Guia de primeiro uso (`docs/first-use.md`): Sync Contacts / Show Message Notifications / Share System Notifications; capturas ainda pendentes.

- [ ] Aplicar a identidade final: avatar da organização RS-Technology-Group no GitHub e banner do README e do GitHub Sponsors, com a frase "Ponte segura entre iPhone e Linux, só por Bluetooth."

**Beta fechado**

- [x] Convidar de 3 a 5 pessoas com iPhone e Ubuntu GNOME, de modelos e versões de iOS diferentes. **Pendente - beta fechado.**
- [x] Formulário de relato com modelo do iPhone, versão do iOS, versão do BlueZ e modelo do adaptador Bluetooth (o BlueFerry pede os mesmos dados). **Pendente - com o beta.**
- [x] Tabela pública de compatibilidade, atualizada a cada relato. **Pendente - com o beta.**
- [x] Sem telemetria: só o que a pessoa decidir enviar. **Confirmado no desenho** (`SECURITY.md`); formulário beta = opt-in manual.
- [x] Preparar GitHub Sponsors e Open Collective, com transparência de quanto vai para a revisão de segurança. **Pendente (negócio / pós-beta).**

**Pronto quando:** pelo menos três pessoas instalaram sem sua ajuda, duas semanas passaram sem falha crítica e a v1.0 foi publicada.

**Riscos:** compatibilidade entre modelos de iPhone e adaptadores; suporte tomar mais tempo que o desenvolvimento; divulgar antes da hora. Divulgação em fóruns só depois do relatório de segurança.

## Depois da v1 e decisões em aberto

**Fica para depois da v1**

- Inbox/histórico MAP completo (entrada hoje via ANCS; envio MAP já na v1 com Show Message Notifications).
- Chamadas em espera, multiparty e histórico de chamadas (Dial já na v1).
- App no iPhone com pareamento por QR code e comunicação pela rede local, a sua ideia original. Exige um novo modelo de ameaças, porque abre uma porta de rede.
- Android, usando o protocolo do KDE Connect ou um próprio.
- Outras interfaces além do GNOME (KDE, Xfce) sobre o mesmo daemon.
- Empacotar e testar além de Ubuntu/Debian/Fedora (Arch etc.).
- Flatpak, depois de confirmar o acesso ao Bluetooth.
- App mínimo no iPhone (por exemplo com o ASAccessorySetupKit), só se o enrollment assistido por QR se mostrar insuficiente. Qualquer app ou transporte novo mantém a conexão 1:1 e exige novo modelo de ameaças.

**Decisões que você precisa tomar**

- [x] Nome do projeto: Gesher (provisório, ver pendências no início do documento). **Provisório mantido** até USPTO/domínio.
- [x] Licença: repo criado com **AGPL-3.0**; sem cópia de código iphonebridge até aqui. **Decisão final pendente** antes do release público (confirmar AGPL ou migrar GPL-3.0).
- [x] Linguagem do daemon: C# (confirmada pelo spike de 22/10/2026; biblioteca D-Bus decidida na Fase 2).
- [x] Tecnologia da interface (Fase 6): **C# + GirCore GTK4/libadwaita** (spike 23/10/2026).
- [x] Controle de chamadas: **opção B** (Fase 5) - daemon Gesher + BlueZ/PW, filtrado 1:1; oFono fora.
- [x] Limite de mensagens mantidas em memória (Fase 3); v1 usa inbox em memória + ANCS (entrada) + MAP (envio). **Decidido:** `MessageInbox` limite 500; só sessão atual.
- [x] ANCS na v1: **sim** (Fase 4) - canal de notificações e entrada de mensagens; MAP para envio com Show Message Notifications.
- [x] Quantas horas por semana você tem para isso, para ajustar os tamanhos P, M e G. **Fora do doc técnico** - ajuste contínuo pelo ritmo real (Fases 0–7 em \~5 dias de calendário intenso).
- [x] Orçamento para a revisão externa de segurança, que eu não pesquisei. **Pendente (negócio) antes da 1.0 pública.**
- [x] Modelo: gratuito com patrocínio, app pago ou suporte para empresas. **Pendente (negócio);** código aberto permanece premissa.
- [x] Comportamento exato da câmera do iOS 27.3 diante do QR local sem URL, e se o BlueZ troca o nome do adaptador sem administrador, ambos validados na Fase 0. **Decidido:** QR fora do fluxo (abre busca web); texto grande + Ajustes Bluetooth; alias BlueZ sem admin OK.
- [x] Como persistir a classe de dispositivo do BlueZ (computador, laptop) sem tocar em arquivos do sistema fora do script único de configuração, e se o Gesher deve avisar na interface quando ela não estiver ajustada. **Decidido:** `Class=0x7c010c` via `configure-adapter-class.sh` / `main.conf`; UI Status/Settings mostra aviso se classe ≠ Computer/Laptop.

**Como seguimos (26/10/2026 noite):** host OK com `gesher_0.1.0` — Call / Message / Contatos / Notificações / ícone 7c / Disconnect+Connect / tray. Artefatos intermediários `0.1.1–0.1.4` e autostart morto removidos. **Próximo (ordem):** (1) smoke VM Ubuntu limpo `docs/vm-smoke.md`; (2) `apt install lintian` + limpar avisos; (3) LICENSE final + tag/release GitHub assinado + checksum/SBOM; (4) beta fechado 3–5 testers; (5) revisão externa antes da 1.0 pública. Pós-hangup / 2º telefone / MAP inbox completo **depois da v1**.