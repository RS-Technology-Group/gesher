# Gesher | Plano de preparação para publicação open source

**Data:** 26/12/2026  
**Organização:** RS Technology Group LLC  
**Repositório:** https://github.com/RS-Technology-Group/gesher  
**Referência da auditoria:** main @ 1f63aab (referência equivalente após a limpeza)
**Estado inicial:** NO-GO, repositório privado  
**Release existente:** v0.1.0, experimental, anexos retirados na limpeza

## 1. Instruções ao Codex

Atue como engenheiro .NET sênior, com foco em segurança, privacidade, qualidade e distribuição Linux. A finalidade é preparar o Gesher para publicação open source, sem alterar sua proposta ou arquitetura.

Antes de modificar qualquer arquivo:

1. Leia AGENTS.md, as instruções do repositório e os documentos README.md, SECURITY.md, docs/roadmap.md, docs/vm-smoke.md e docs/hardware-security-checklist.md.
2. Confirme com git status, git remote -v e git log que está no repositório correto e identifique mudanças locais. Não descarte trabalho existente.
3. Compare a referência acima com HEAD. Caso existam mudanças posteriores, valide os achados novamente.
4. Apresente o plano da primeira fase e execute somente essa fase. Pare para revisão antes de avançar às fases seguintes.
5. Use as skills Developer, Architect, Reviewer e Pentest quando disponíveis, conforme a atividade. Não execute ataques reais ou testes com dados pessoais.

### Restrições obrigatórias

- Manter o repositório privado. Não alterar visibilidade, permissões, licença AGPL-3.0, configurações administrativas ou criar releases públicas sem autorização expressa.
- Não fazer push direto para main, merge, force push, reescrita de histórico ou apagar branches, tags e releases sem autorização.
- Não executar scripts privilegiados, alterar BlueZ, parear dispositivos, enviar mensagens, efetuar chamadas ou usar o telefone real automaticamente. Testes de hardware devem ser solicitados ao Rodrigo separadamente.
- Não acessar arquivos pessoais, credenciais, tokens, dados de contatos, mensagens ou capturas reais. Usar dados sintéticos.
- Não imprimir valores sensíveis nos logs, relatórios ou PRs, nem reenviar identificadores encontrados. Registrar somente arquivo, linha, SHA e categoria.
- Preservar arquitetura atual, stack C#/.NET 10, GTK4/libadwaita, GirCore, BlueZ, D-Bus, PipeWire e padrão de testes. Não introduzir bibliotecas sem justificativa e alinhamento.
- Não desabilitar checks, testes, locked mode ou auditoria de dependências para obter um pipeline verde.
- Sem travessão no documento e nas comunicações. Documentação pública em inglês, com relatório interno em pt-BR.
- Não afirmar que um teste passou se não foi executado. Registrar comandos, resultados, limitações e evidências.

## 2. Contexto e evidências

Gesher integra um iPhone a um notebook Linux por Bluetooth, sem serviços em nuvem e sem telemetria. A sessão usa registro exclusivo 1:1, o daemon comunica-se com BlueZ e a interface GTK4 por D-Bus. ANCS é o canal principal de entrada para notificações e alertas de mensagens; MAP permite envio de SMS, PBAP sincroniza contatos e HFP/PipeWire tratam chamadas.

A auditoria de 26/12/2026 consultou 286 arquivos versionados, leu os 276 arquivos de texto e as versões textuais distintas acessíveis nos cinco commits de main. A busca heurística não detectou tokens ou chaves privadas com os padrões pesquisados, mas não equivale a Gitleaks. Os dez arquivos de imagem, a release binária, referências não expostas pelo conector e o comportamento real do hardware não foram auditados. Foram observadas 22 execuções de Actions, todas com falha.

Evidências de CI:
- CI: https://github.com/RS-Technology-Group/gesher/actions/runs/41508648368 (02/11/2026): restore --locked-mode falha em NU1004. Lock inclui linux-x64, projetos restaurados sem RID correspondente. Steps posteriores ignorados.
- Mutation: https://github.com/RS-Technology-Group/gesher/actions/runs/50815899472 (21/12/2026): mesma falha de restore.
- CodeQL: https://github.com/RS-Technology-Group/gesher/actions/runs/50851812389 (21/12/2026): build concluído, analyze falha no envio dos resultados por falta de Advanced Security no repositório privado.
- main consta como não protegida na resposta de listagem da branch; endpoints administrativos de proteção e rulesets retornaram 403. Confirmar pelo GitHub com o proprietário.
- Roadmap registra validação no host original, mas smoke de VM Ubuntu limpa, assinatura, SBOM publicado, beta fechado e revisão externa permanecem pendentes.

## 3. Backlog de achados

P0 = bloqueador de publicação. P1 = tratar antes da decisão de lançamento ou formalizar risco residual. Não são classificações CVSS nem alegação de exploração confirmada.

**Revisão de 27/12/2026** na branch `feat/remove-custom-app-icons`, commit `380f6d9`. Implementado indica código presente na branch. A validação em hardware, a integração na `main` e a autorização de publicação são etapas separadas. Consulte as [evidências e PRs](project-status.md#branches-e-prs).

Atualize a coluna Estado e a lista de cada GS ao concluir uma etapa. Marque somente o que tiver evidência e mantenha os critérios de publicação na seção 5 separados.

| ID | Prioridade | Achado | Fase | Estado |
|---|---|---|---|---|
| GS-001 | P0 | Identificadores pessoais em código e histórico | 1 + gate final | Encerrado por aceitação de risco |
| GS-002 | P0 | Transferências OBEX usam arquivos temporários de conteúdo sensível | 2 | Implementado |
| GS-003 | P0 | Verificação de tela bloqueada falha aberta | 2 | Implementado |
| GS-004 | P0 | CI, mutação e CodeQL falham; auditoria de dependências pode falhar aberta | 1 | CI corrigido |
| GS-005 | P1 | Diagnóstico e logs podem expor identificadores Bluetooth | 2 | Implementado |
| GS-006 | P1 | Limite de confiança do D-Bus de sessão | 2 | Risco aceito |
| GS-007 | P1 | Build e empacotamento têm fragilidades | 3 | Implementado |
| GS-008 | P1 | Release experimental sem assinatura e SBOM anexados | 3 | Implementado |
| GS-009 | P1 | Hardening e instalação em ambiente limpo pendentes | 3 + 4 | Parcial |
| GS-010 | P1 | Proteção de main não habilitada segundo listagem | 5 | Parcial |
| GS-011 | P1 | Menu da bandeja e controle da reconexão automática | 3 + 4 | Implementado |
| GS-012 | P1 | Abrir o Gesher na tela correspondente ao clicar em uma notificação | 3 + 4 | Implementado localmente |
| GS-013 | P1 | Identidade visual, consistência das telas e acessibilidade | 3 + 4 | Implementado |
| GS-014 | P1 | Nome e ícone do aplicativo de origem nas notificações | 3 + 4 | Implementado |
| GS-015 | P1 | Integração e estabilização da versão | 3 | Em andamento |
| GS-016 | P1 | Validação em hardware e beta fechado | 4 | Planejado |
| GS-017 | P1 | Apresentação pública do Gesher e da RS Technology Group | 5 | Planejado |
| GS-018 | P1 | Lançamento e distribuição | 5 | Aguardando GO |

### GS-001: higiene de código e histórico

- [x] Sanitizar a árvore atual.
- [x] Auditar referências e artefatos e [ensaiar a limpeza](project-status.md#gs-001-limpeza-do-histórico) em cópia isolada.
- [x] Obter aprovação para a reescrita, verificar backup durável e atualizar branches e tag no mesmo repositório.
- [x] Retirar o pacote antigo e o checksum correspondente da release privada com autorização.
- [x] Validar o clone padrão, a tag e as branches. Auditar as refs de PRs separadamente.
- [x] Registrar a [aceitação explícita do risco residual](project-status.md#gs-001-limpeza-do-histórico) pelo proprietário em 27/12/2026. O aceite cobre os identificadores Bluetooth, nomes de aparelhos e caminhos locais do histórico do PR #1 e o e-mail pessoal nos merges de teste dos PRs #2 a #13. Não cobre novos achados, segredos ou dados de terceiros.


Evidências: scripts/configure-ancs-ble.sh:49,51; scripts/capture-call-audio.sh:4; scripts/watch-call.sh:5; docs/roadmap.md:94,101,104,109; tests/Gesher.Core.Tests/coverage/gate-.json; alguns fixtures de testes.

- Remover valores reais e default de endereço Bluetooth nos scripts, exigir argumento explícito validado quando necessário e mostrar exemplos genéricos. Usar identificadores sintéticos nos fixtures.
- Remover relatório de cobertura gerado do versionamento se não for fixture intencional; atualizar .gitignore sem afetar arquivos necessários.
- Sanitizar caminhos, nomes de dispositivos, screenshots e materiais de branding; preservar créditos autorais e contato profissional intencional.
- Executar scanner de segredos no checkout e histórico completo local, incluindo refs acessíveis, tags e branches; verificar se clone é shallow. Usar saída redigida e testar arquivos de exemplo. Avaliar os resultados sem publicar dados sensíveis.
- Revisar metadados e conteúdo visível de imagens, anexos, artifacts de Actions e release anterior com atenção à privacidade.
- Separar limpeza do estado atual da limpeza histórica. Se houver necessidade de reescrever histórico, apresentar inventário, impacto sobre clones, tags e releases, plano de backup privado, revogação de segredos se aplicável e estratégia de rollback. Somente executar após aprovação expressa.

Aceite parcial: árvore atual sem identificadores reais conhecidos, testes preservados e relatório de scanner redigido. Aceite final: histórico e assets aprovados individualmente ou riscos residuais formalmente aceitos. Não declarar histórico limpo apenas por um commit novo.

### GS-004: pipelines confiáveis

- [x] Executar CI, mutação e CodeQL nos PRs.
- [ ] Confirmar o upload do CodeQL quando disponível e validar a revisão final integrada.

Evidências: .github/workflows/ci.yml, mutation.yml, codeql.yml, Directory.Build.props, packages.lock.json e scripts/build-deb.sh.

- Investigar alinhamento do RID linux-x64 entre restore, build, test, mutation e publish. Escolher abordagem que preserve as variantes suportadas e reproduzibilidade. Regenerar locks apenas quando necessário, revisar diff e não relaxar locked mode.
- Garantir que comandos de verificação de vulnerabilidades falhem quando a auditoria não executar ou identificar vulnerabilidades segundo política explícita. Remover padrão que mascara falhas por meio de || true; preferir formato de saída estruturado se suportado pelo SDK instalado.
- Verificar que o Gitleaks efetivamente cobre o histórico necessário; configurar checkout apropriado e evitar vazamento de segredos na saída.
- CodeQL: separar análise de código da disponibilidade do upload no plano atual. Não ocultar falhas nem habilitar recurso pago sem autorização. Documentar a limitação e propor validação equivalente enquanto privado; validar o CodeQL novamente antes/na transição autorizada.
- Validar geração de SBOM e disponibilizar artifact de CI com retenção definida, sem publicar dados pessoais.
- Executar e registrar resultados de restore locked, build Release, dotnet test, coverage gate e mutação; executar CI da branch/PR.

Aceite: CI e mutação verdes em execução real; auditoria de dependências, secret scan e SBOM executados; CodeQL funcional ou limitação comprovada, documentada e com gate obrigatório antes do lançamento. Não confundir build verde com ausência de vulnerabilidades.

### GS-002: conteúdo temporário de OBEX

- [x] Limitar temporários OBEX e testar limpeza em ambiente isolado.
- [ ] Validar MAP e PBAP com telefone e interrupção do serviço.

Evidências: src/Gesher.Bluetooth/Probes/BluezMapClient.cs:86-129 e :294-322; BluezPhonebookClient.cs:61-93. README e SECURITY.md declaram conteúdo exclusivamente em RAM.

- Entender exigências de caminho de arquivo do BlueZ OBEX e namespaces de filesystem (inclusive PrivateTmp da unit systemd). Validar com obexd antes de mudar arquitetura.
- Projetar diretório temporário de sessão em filesystem comprovadamente em memória, acessível apenas aos processos necessários, com criação segura, permissões 0700/0600 onde aplicável, nomes únicos e validação de caminho retornado pelo serviço.
- Não assumir que /tmp ou XDG_RUNTIME_DIR são sempre RAM; validar o tipo de filesystem, considerar swap/hibernação e recusar ou documentar comportamento quando o requisito não puder ser garantido.
- Garantir tamanho máximo antes de ler arquivo inteiro, limpeza em sucesso, erro, cancelamento e recuperação após encerramento abrupto; não apagar caminhos arbitrários retornados pela integração.
- Preservar envio SMS, recepção MAP quando utilizada e PBAP. Documentar a diferença entre arquivo temporário em memória, persistência e dados mantidos pelo próprio SO.
- Corrigir imediatamente declarações incorretas da documentação; não prometer garantia absoluta sem evidência.

Aceite: testes sintéticos demonstram permissões, limpeza e rejeição segura de caminhos inesperados; smoke real comprova integração; inspeção pós-sessão não encontra conteúdo persistente nas áreas testadas. Caso arquitetura OBEX impeça garantia, bloquear release ou renegociar a promessa de privacidade explicitamente com Rodrigo.

### GS-003: tela bloqueada

- [x] Detectar a sessão gráfica e ocultar prévias em caso de incerteza.
- [ ] Validar bloqueio e desbloqueio no GNOME com dados sintéticos do telefone.

Evidência: src/Gesher.Daemon/Session/Login1ScreenLockProbe.cs:32-34 retorna false em exceção; FreedesktopNotificationPublisher.cs:163,210,237,270 usa o resultado para decidir o conteúdo apresentado.

- Adotar comportamento fail-closed em estado desconhecido, incluindo ausência de sessão login1, erros D-Bus e timeout.
- Considerar resolução da sessão gráfica correta, especialmente quando daemon roda como systemd user.
- Testar bloqueada, desbloqueada, estado desconhecido e mudança de sessão; notificações não devem exibir conteúdo sensível quando a condição é desconhecida ou bloqueada.
- Verificar se notificações existentes após bloqueio permanecem visíveis e se podem ser limpas/mascaradas, conforme comportamento real do desktop.

Aceite: testes reproduzem falha anterior e confirmam conteúdo ocultado; teste manual GNOME usa somente mensagens fictícias.

### GS-005: diagnósticos e logs

- [x] Validar os diagnósticos com entradas sintéticas.
- [ ] Revisar o relatório em uso real com dados de teste.

Evidências: scripts/gesher-diagnose.sh:22-24 imprime Controller, Name e Alias; src/Gesher.Daemon/Audio/HandsfreeCallAudioRouter.cs:47 registra bond key derivada do endereço Bluetooth (BluezCallAudioClient.cs:283-295). Scripts de captura de desenvolvimento escrevem relatórios potencialmente identificáveis em /tmp.

- Redigir identificadores por padrão, não registrar conteúdo de contatos/mensagens/ligação, revisar exceções e logs do journal.
- Separar diagnósticos seguros dos scripts de desenvolvimento; dados detalhados somente por opção explícita e aviso, com armazenamento restrito, se mantidos.
- Testar stdout e arquivos com entradas sintéticas e verificar ausência de identificadores reais/sintéticos que não deveriam aparecer.

Aceite: relatório de suporte pode ser compartilhado sem nomes, endereços Bluetooth e conteúdo pessoal; claims do README correspondem ao comportamento.

### GS-006: fronteira de confiança D-Bus

- [x] Documentar o acesso na sessão e registrar o aceite do proprietário em 27/12/2026.

Evidência: SECURITY.md explicita que processos na mesma sessão podem chamar dev.gesher.Daemon; src/Gesher.Daemon/DBus/GesherSessionDBusHost.cs:333,385,410,418 fornece operações de leitura e controle; sinais são emitidos sem destino específico.

- Mapear quem pode ler mensagens/contatos e solicitar envio de SMS ou chamadas, incluindo processos na mesma sessão e identidade da sessão gráfica.
- Avaliar alternativas viáveis de autorização/limitação de operações sensíveis e sinalização com direcionalidade quando aplicável. Não alegar isolamento impossível entre processos do mesmo usuário sem threat model.
- Adotar confirmação/interação para operações sensíveis se compatível com a experiência e modelo aprovados; testar somente com fakes.
- Atualizar SECURITY.md para deixar claro o risco de processos locais não confiáveis.

Aceite: threat model e riscos residuais aprovados; testes de acesso e controle com sessão D-Bus isolada; nenhuma promessa de proteção contra outros processos do mesmo usuário sem demonstração.

### GS-007: build e empacotamento

- [x] Validar o pacote e seu ciclo de instalação em contêiner.
- [ ] Repetir o ciclo em Ubuntu GNOME limpo com systemd e Bluetooth reais.

Evidências: scripts/build-deb.sh:22-23,43-44,70,87-91; packaging/debian/control, postinst, prerm, postrm.

- Eliminar execução de binário de ambiente virtual encontrado em caminho fixo sob /tmp. Usar entrada confiável, dependência declarada ou assets versionados.
- Garantir build/publish reproduzíveis com dependências lockadas; validar que outputs App e Daemon não sobrescrevem artefatos incompatíveis.
- Corrigir URL do projeto no metadata do pacote para RS-Technology-Group/gesher.
- Tornar Lintian obrigatório no pipeline de release; classificar exceções justificadas.
- Verificar scripts Debian com ambiente isolado; validar instalação, atualização, remoção e gerenciamento de serviços de usuário. Não executar no host sem consentimento.
- Revisar scripts opcionais root, backups, alterações globais de BlueZ, rollback e segurança de caminhos. Documentar impacto em outros dispositivos Bluetooth.

Aceite: .deb produzido a partir da revisão indicada, metadata correto, checks aprovados, scripts e conteúdo conferidos antes de instalar.

### GS-008: integridade da release

- [x] Gerar candidata local e testar assinatura com chaves descartáveis.
- [ ] Executar o workflow na main, verificar e assinar a candidata oficial antes da publicação autorizada.

- Gerar SHA256SUMS para artefatos e SBOM CycloneDX do App e Daemon.
- Definir assinatura de tags e artefatos, workflow de release e instrução para verificar a assinatura com chave pública confiável.
- Não criar ou solicitar chaves privadas do Rodrigo; instruir o proprietário a configurar assinatura com ambiente autorizado.
- Conferir que a versão marcada como experimental/pre-release coincide com o status documentado. Planejar substituição da release anterior sem removê-la ou alterá-la automaticamente.

Aceite: release candidata verificável, SBOM anexável, documentação de verificação e proveniência; publicação depende de aceite do Rodrigo.

### GS-009: operação Linux e hardening

- [x] Testar o serviço em VM e distribuir o perfil do daemon em enforce.
- [ ] Repetir o fluxo com telefone real, segundo aparelho, beta e revisão externa.

Evidências: packaging/systemd/gesher.service, gesher-app.service; packaging/apparmor/gesher.app e gesher.daemon em complain; docs/vm-smoke.md e hardware-security-checklist.md.

- Validar hardening efetivamente aplicado no user service, incluindo ausência de sockets IP para o daemon quando suportado. Não assumir que todas as opções de systemd funcionem para serviços de usuário.
- Avaliar AppArmor em VM isolada antes de aplicar enforce; garantir que não interrompa Bluetooth/OBEX.
- Testar Ubuntu GNOME limpo, instalação, pareamento, permissões, contatos, notificações, SMS, chamadas, Disconnect, Forget, reinício, lock screen, update e uninstall.
- Testar 1:1 com segundo telefone e revogação de permissões, usando dados de teste.
- Registrar matriz compatibilidade: distribuição/versão, kernel, BlueZ, adaptador, iOS, resultado por feature. Debian/Fedora apenas se realmente testados; não prometer suporte.
- Conduzir beta fechado com 3 a 5 voluntários e revisão externa conforme roadmap. Nenhuma coleta automática de telemetria.

Aceite: smoke em Ubuntu limpo e checklist de segurança executados; limites conhecidos documentados; riscos residuais avaliados; revisão externa pendente impede versão 1.0 e deve ser considerada na liberação experimental.

### GS-010: governança

- [x] Criar formulários e política de governança.
- [ ] Confirmar o canal privado e aplicar as regras autorizadas da main quando disponíveis.

- Confirmar configurações de proteção de main com proprietário, considerando limitações do plano privado.
- Propor PR obrigatório, checks necessários, bloqueio de force push e exclusão e revisão apropriada à equipe.
- Preparar templates de bug e feature sem coleta de informação pessoal, canal privado de vulnerabilidades e instruções de contribuição.
- Usar regras compatíveis com o plano da organização; não alterar configurações administrativas automaticamente.

Aceite: política registrada, configurações verificadas e autorizadas pelo proprietário.

### GS-011: menu da bandeja e reconexão automática

- [x] Verificar menu e inicialização em VM e reconexão simulada.
- [ ] Validar reconexão e saída no desktop com telefone real.

O ícone atual encaminha inclusive `ContextMenu` para `OpenRequested`. Implementar um menu nativo via DBusMenu no Ubuntu GNOME e manter o inglês como idioma base em `src/Gesher.App/Localization/Catalogs.cs`. Reutilizar os textos existentes e manter o português sincronizado.

| Local | English | Português |
|---|---|---|
| Estado | Connected / Disconnected | Conectado / Desconectado |
| Menu | Open Gesher | Abrir Gesher |
| Menu | Connect / Disconnect | Conectar / Desconectar |
| Menu | Settings | Configurações |
| Menu | Quit Gesher | Sair do Gesher |
| Settings | Show tray icon | Mostrar ícone na bandeja |
| Settings | Minimize to tray on close | Minimizar para a bandeja ao fechar |
| Settings | Start Gesher when I log in | Iniciar o Gesher ao entrar no computador |
| Settings | Start in background | Iniciar em segundo plano |
| Settings | Automatically reconnect to phone | Reconectar automaticamente ao telefone |

- Mostrar o estado sem identificar o telefone. Alternar a ação de conexão conforme o estado. Abrir a janela existente ou ir diretamente às configurações.
- Persistir as cinco preferências por usuário. Só ocultar a janela ao fechar se a opção estiver ativa e a bandeja disponível. O lançador deve sempre permitir reabrir a janela.
- Permitir ligar e desligar o início automático em Settings, sem terminal nem sudo. A opção habilita ou desabilita `gesher.service` e `gesher-app.service` somente para o usuário atual. Deve vir desligada, pois o pacote não habilita serviços na instalação.
- Ler o estado real dos serviços no systemd ao abrir Settings, para refletir mudanças feitas pelo terminal. Se a alteração falhar, mostrar o erro e manter o estado anterior. Desligar a opção não encerra a sessão em uso.
- Tratar `Start in background` como opção separada: ela define apenas se a janela aparece quando o Gesher inicia junto com a sessão.
- Manter um único ícone por instância e atualizar seu estado sem recriá-lo a cada tentativa. Investigar o relato de ícones piscando durante a reconexão.
- Respeitar a preferência de reconexão no daemon, com intervalos progressivos. Cancelar tentativas pendentes ao desativar a opção, desconectar manualmente, esquecer o telefone ou sair. Uma desconexão manual deve durar até uma nova conexão explícita.
- Fazer `Quit Gesher` funcionar da mesma forma no menu e nas configurações. Interromper as tentativas no daemon, remover o ícone e encerrar a interface.

Validar em Ubuntu GNOME com AppIndicator e sem bandeja disponível. Cobrir com testes a persistência das opções, o início automático e o cancelamento da reconexão. Conferir que a opção de início automático vale após sair e entrar na sessão, ligada e desligada, e após atualizar o pacote. Confirmar que quedas repetidas não duplicam o ícone, que o menu funciona nos dois idiomas e que sair impede novas tentativas em segundo plano.

### GS-012: Notification Click Actions & Deep Linking

- [x] Implementar ativação por clique em avisos de aplicativos e chamadas.
- [x] Ligar os avisos opcionais de conexão e perda de conexão à abertura de Status e cobrir o fluxo com teste em D-Bus isolado.
- [ ] Validar no GNOME real a abertura de Status com a janela aberta, minimizada e fechada, o bloqueio da tela e a retirada de avisos pelo iPhone.

Ao clicar no corpo de uma notificação do Linux, abrir o Gesher na tela correspondente. Restaurar a janela existente quando estiver minimizada e iniciar uma única instância se o aplicativo estiver fechado.

| Notificação | Destino do clique |
|---|---|
| SMS | Conversa correspondente em Messages |
| WhatsApp e outros aplicativos | Item correspondente em Notifications |
| Chamada recebida ou em andamento | Tela da chamada atual, se ainda for a mesma |
| Chamada perdida | Registro no histórico de chamadas quando disponível. Até lá, abrir Status |
| Conexão ou desconexão | Status |

- Registrar a ação padrão `default` no serviço de notificações do desktop. Preservar os botões de atender, rejeitar e encerrar. Clicar no corpo nunca deve executar uma ação de chamada.
- Respeitar as preferências de banners. Verificar o bloqueio tanto na publicação quanto no clique. Com a tela bloqueada ou o estado incerto, não abrir conteúdo privado nem adiar a abertura para o desbloqueio.
- Associar o clique à sessão e ao item original por identificador opaco, sem incluir mensagens ou números de telefone nos argumentos de ativação. Se o item expirar ou a sessão mudar, abrir Status sem recuperar dados antigos.
- Manter os textos em inglês e português sincronizados em `Catalogs.cs`.

Validar o roteamento com testes automatizados e no Ubuntu GNOME. Cobrir janela aberta, minimizada e fechada, cliques repetidos, bloqueio após a publicação, notificações antigas após esquecer o telefone e ações de chamada. Confirmar que o clique abre o destino esperado sem duplicar janelas ou ícones.

### GS-013: Visual Identity, UI Consistency & Accessibility

- [x] Registrar diretrizes e executar parte do roteiro de acessibilidade na VM.
- [ ] Concluir os cenários de tela, escalas, idiomas e Orca listados em [a11y-manual.md](a11y-manual.md).

Preservar a [marca 7c](../branding/README.md) e os componentes nativos do GTK4 e da Libadwaita. A validação final da bandeja e das notificações depende do GS-011 e do GS-012.

- Registrar em `docs/design-system.md` as diretrizes de uso da marca, cores, ícones, tipografia, espaçamento e hierarquia visual.
- Substituir o PNG incorporado no SVG principal por formas vetoriais. Conferir a legibilidade em 16 e 24 px, usar o ícone simbólico na bandeja e padronizar a identificação do Gesher nas notificações do aplicativo e do daemon.
- Revisar Status, Contacts, Notifications, Messages, Settings, About, pareamento e chamadas. Verificar alinhamento, ações principais e estados de carregamento, lista vazia, desconexão e erro quando aplicáveis.
- Centralizar os textos em `Catalogs.cs`, com inglês como base e português sincronizado. Incluir as mensagens de indisponibilidade do daemon.
- Executar o [roteiro de acessibilidade](a11y-manual.md) com teclado e Orca. Conferir foco visível, ordem de navegação, nomes acessíveis e contraste.

Para o aceite, registrar os resultados no GNOME em temas claro e escuro, com janela compacta e escalas de 100%, 125%, 150% e 200%. Confirmar nos dois idiomas que os textos permanecem legíveis, os controles ficam acessíveis sem sobreposição e as ações principais funcionam pelo teclado. Usar apenas dados fictícios nas capturas.

### GS-014: Smart Notification Identity & Presentation

- [x] Resolver nomes via ANCS, usar ícones locais e persistir preferências.
- [ ] Confirmar OneFootball, nomes duplicados, ícones e limpeza dos avisos no GNOME com telefone.

Mostrar o mesmo nome e ícone do aplicativo de origem nos banners do GNOME e na aba Notifications do Gesher. Distinguir o nome do aplicativo, o título da notificação e a prévia da mensagem, respeitando o layout do desktop.

- Priorizar o nome escolhido pelo usuário. Na ausência de personalização, consultar o nome de exibição pelo comando ANCS `Get App Attributes` e recorrer ao catálogo local se a consulta falhar. Confirmar o identificador do OneFootball antes de associar o nome exibido como `iLiga` a esse aplicativo.
- Não oferecer troca manual de ícone, nem buscar ícones na internet (decisões do proprietário em 27/12/2026). Procurar no tema do Linux e no catálogo local de ícones com licença compatível. Se nenhum estiver disponível, usar um ícone de categoria ou o do Gesher.
- Em **Settings → Notifications → Applications**, oferecer **Edit display name**, **Show desktop notifications**, **Show notification preview** e **Mute notifications**. Persistir as preferências por identificador do aplicativo e manter as traduções em português.
- Funcionar offline, sem APIs externas, downloads automáticos ou telemetria. Respeitar as restrições de tela bloqueada do GS-003 e as preferências globais de banners.
- Manter o agrupamento e o destino do clique (GS-012) vinculados ao identificador original, mesmo após personalização. Seguir as diretrizes visuais do GS-013.

Validar com dados fictícios o caso OneFootball, um aplicativo desconhecido, a ausência de nome ou ícone e dois aplicativos com o mesmo nome personalizado. Conferir a persistência após reinício, o silenciamento, a ocultação de prévias e a consistência entre o GNOME e o Gesher.

### GS-015: Release Integration & Stabilization

- [x] Conferir as bases e a ancestralidade dos PRs #2 a #13. Em 27/12/2026 os 12 estavam em rascunho, sem conflitos, com o PR #13 em `380f6d9`.
- [x] Conferir os checks dos PRs #2 a #13 nas bases originais. Todos os checks exibidos passaram e nenhuma conversa de revisão ficou pendente em 27/12/2026.
- [ ] Após autorização, integrar em ordem crescente. Apontar o próximo PR para `main` após integrar sua base, revisar o diff e aguardar os checks da nova base. Preservar a ancestralidade e conferir a árvore final.
- [x] Confirmar 0.2.0 experimental como versão candidata e sincronizar `Directory.Build.props`, `packaging/debian/changelog` e `CHANGELOG.md` em PR próprio.
- [ ] Na revisão integrada, repetir restore bloqueado, build Release, testes, cobertura, mutação, CodeQL, varredura de segredos e validação do pacote. Seguir [releasing.md](releasing.md) e registrar SHA e checksum da candidata a testar.

### GS-016: Hardware Validation & Closed Beta

- [ ] Executar [smoke em Ubuntu GNOME limpo](vm-smoke.md) e [checklist de hardware](hardware-security-checklist.md) sobre a candidata identificada no GS-015. Usar dados sintéticos e obter autorização antes de operar dispositivos.
- [ ] Validar MAP/PBAP, limpeza após interrupção, tela bloqueada, diagnósticos, AppArmor, chamadas, revogação de permissões e segundo telefone. Repetir os fluxos dos GS-011 a GS-014.
- [ ] Registrar resultados por ambiente em [compatibility.md](compatibility.md) e concluir o [roteiro de acessibilidade](a11y-manual.md).
- [ ] Conduzir beta fechado com 3 a 5 participantes. Registrar regressões, correções e retestes. Documentar a revisão externa ou a pendência avaliada para a versão experimental. A revisão é obrigatória antes da 1.0.

### GS-017: Public Repository & Brand Presentation

- [ ] Revisar README em inglês, instalação, limites de privacidade, compatibilidade e instruções de verificação. Conferir links, badges e versões contra a candidata.
- [ ] Preparar banner, capturas e demonstração com dados fictícios. Identificar a RS Technology Group e incluir o site institucional.
- [ ] Conferir licença, autoria, avisos de terceiros, uso de marcas e disponibilidade do nome. Preparar descrição, tópicos e materiais de divulgação sem publicá-los.

### GS-018: Public Launch & Distribution

- [ ] Conferir os critérios da seção 5, a [governança](governance.md) e o canal privado de vulnerabilidades. Auditar novamente as referências e os artefatos da candidata. Tratar qualquer exposição fora do aceite do GS-001.
- [ ] Validar a tag e o pacote testado no GS-016, os dois SBOMs, os dados do build, os checksums e a assinatura do proprietário. Disponibilizar a impressão digital também fora do GitHub.
- [ ] Registrar o GO explícito. Com autorizações separadas, alterar a visibilidade, conferir as proteções da `main` e publicar a versão experimental como pre-release.
- [ ] Verificar o download público e a assinatura em ambiente limpo antes da divulgação autorizada nos canais da RS Technology Group.

## 4. Ordem de execução e estratégia de branches

### Fase 1: higiene e CI

Branch sugerida: chore/public-release-readiness

- GS-001: sanitizar árvore atual e mapear pendências de histórico.
- GS-004: corrigir restore, testes e auditoria no CI.
- Atualizar .gitignore, adicionar CHANGELOG.md e ajustar README somente para promessas demonstráveis.
- Preparar um PR privado, com evidências dos checks e lista de pendências, sem merge automático.

**Esta é a única fase autorizada para iniciar imediatamente.** Ao terminar, apresentar resultados e pedir aprovação para avançar.

### Fase 2: privacidade e segurança

Branch sugerida: fix/privacy-and-security-hardening

- GS-002, GS-003, GS-005 e GS-006.
- Mudanças menores e testadas, preferencialmente separadas por achado.
- Relatório de ameaça, riscos residuais, testes unitários/integração e roteiro de hardware.

### Fase 3: distribuição

Branch sugerida: chore/release-packaging-hardening

- GS-007, GS-008 e GS-009 (hardening). Consolidar a candidata no GS-015.
- Implementar GS-011 em branch separada do hardening.
- Implementar a abertura do Gesher pelo clique nas notificações (GS-012).
- Documentar as diretrizes visuais e alinhar ícones, telas e textos (GS-013).
- Implementar a identificação e a personalização das notificações por aplicativo (GS-014).
- Build e validação de pacote candidato, sem publicar release, com checklist de segurança e verificação.

### Fase 4: testes independentes e beta

- Validar o menu e o comportamento de reconexão do GS-011 em desktop real.
- Validar os destinos e a privacidade dos cliques nas notificações do GS-012 no GNOME.
- Validar temas, escalas, idiomas e acessibilidade no GNOME (GS-013).
- Conferir nomes, ícones e preferências por aplicativo no GNOME e no Gesher (GS-014).
- Consolidar as evidências de VM, hardware e beta fechado no GS-016.
- Registrar evidências e revisão externa conforme critérios acordados.
- Não iniciar ações no telefone ou dispositivos do usuário sem consentimento.

### Fase 5: decisão GO/NO-GO e publicação

- Conferir o escopo do aceite do GS-001 e a governança do GS-010. Preparar a apresentação no GS-017 e executar o lançamento no GS-018.
- Validar licença, autoria e notices das dependências e assets; nenhum uso indevido de marcas. Nome Gesher ainda provisório, verificações de marca e domínio pendentes.
- Preparar README público em inglês, captura de tela com dados fictícios, quickstart, matriz de compatibilidade, release notes, tópico/descrição e materiais para o Muse.
- Somente após GO explicitamente autorizado: alterar visibilidade, publicar release e divulgar, em passos separados e verificáveis.

## 5. Gates para decisão GO

- [ ] Todos os GS-001 a GS-004 resolvidos e validados.
- [ ] Reauditar refs e artefatos finais. Confirmar ausência de segredos e de identificadores pessoais fora do escopo aceito no GS-001.
- [ ] CI e mutação verdes; CodeQL validado ou plano equivalente explicitamente aceito para transição privada/pública.
- [ ] Nenhum achado crítico/alto aberto sem resolução aprovada; revisão externa e escopo de release experimental claramente informados.
- [ ] Comportamento de privacidade consistente com documentação, inclusive temporários e bloqueio de tela.
- [ ] Debian package validado, checksums, SBOM e assinatura definidos e testados.
- [ ] Smoke Ubuntu GNOME limpo e teste de hardware usando dados sintéticos.
- [ ] Documentação, licença, compatibilidade e limitações claras.
- [ ] Governança e canal de vulnerabilidades conferidos.
- [ ] Rodrigo aprova expressamente publicação e visibilidade.

## 6. Formato de entrega por fase

Retornar um resumo em pt-BR:

1. HEAD de origem, branch criada e status do Git.
2. Achados tratados, com referência a arquivos/linhas e descrição do diff.
3. Comandos executados e resultados reais, incluindo falhas e limitações.
4. Dependências/decisões arquiteturais novas e justificativas, se houver.
5. Achados pendentes, riscos residuais e ações que exigem intervenção/consentimento.
6. Link do PR privado, se criado em branch autorizada. Não fazer merge.
7. Decisão de prontidão parcial (GO/NO-GO) e proposta da próxima fase.

## 7. Estimativa preliminar

Higiene e CI: 3-5 horas; privacidade e segurança: 6-12 horas; empacotamento/documentação: 3-5 horas; teste limpo: 3-6 horas; preparação de publicação: 2-3 horas. Não inclui espera por voluntários, revisão externa, aprovações ou eventuais problemas de compatibilidade.

A auditoria inicial foi estática. O plano não certifica o aplicativo; os achados precisam de confirmação e validação local conforme a execução.
