# Gesher: estado atual do projeto

**Atualizado em:** 27/12/2026  
**Decisão de publicação:** NO-GO. O repositório deve continuar privado.  
**Versão publicada:** v0.1.0, experimental e privada, sem anexos
**Plano de referência:** [gesher-public-release-plan.md](gesher-public-release-plan.md)

Este arquivo resume o andamento do plano. Os critérios de aceite completos continuam no plano.

## Resumo por fase

| Fase | Estado | Próxima ação |
|---|---|---|
| 1. Higiene e CI | GS-001 encerrado por aceitação de risco | Reauditar a candidata no GS-018 |
| 2. Privacidade e segurança | Código pronto, risco do GS-006 aceito, validação pendente | Testar em desktop e telefone reais com dados sintéticos |
| 3. Distribuição | Integração em andamento (GS-015) | Revisar e integrar os PRs #2 a #13 após autorização |
| 4. Testes e beta | Validação parcial em VM e no desktop | Completar o fluxo com telefone e iniciar o beta |
| 5. GO/NO-GO | Não iniciada | Depende das fases anteriores |

## Achados

| ID | Prioridade | Estado | O que falta |
|---|---|---|---|
| GS-001 | P0 | [Encerrado por aceitação de risco](#gs-001-limpeza-do-histórico) | Reabrir se a auditoria encontrar dados fora do escopo aceito |
| GS-002 | P0 | Código pronto | Validar MAP e PBAP reais e a limpeza após interrupção |
| GS-003 | P0 | Código pronto, detecção da sessão corrigida | Validar com mensagens sintéticas do telefone no GNOME, com a tela bloqueada e desbloqueada |
| GS-004 | P0 | Correções concluídas | Confirmar o upload do CodeQL quando code scanning estiver disponível |
| GS-005 | P1 | Código pronto | Conferir o relatório de suporte em uso real |
| GS-006 | P1 | Risco aceito pelo proprietário em 27/12/2026 | Nada. SMS e chamadas ficam sem confirmação |
| GS-007 | P1 | Implementado no PR #4 | Testar em VM com systemd e Bluetooth reais |
| GS-008 | P1 | Implementado no PR #5 | Execução do workflow de candidata, assinatura da candidata e troca da release v0.1.0 |
| GS-009 | P1 | Parcial. AppArmor do serviço em enforce no PR #11 | Testar com telefone, inclusive SMS e chamada, segundo telefone, beta e revisão externa |
| GS-010 | P1 | Modelos e [política](governance.md) prontos no PR #12 | O proprietário precisa ativar as regras da `main` quando o plano do GitHub permitir |
| GS-011 | P1 | Implementado no PR #7 | Testar [menu da bandeja, início automático e reconexão](gesher-public-release-plan.md#gs-011-menu-da-bandeja-e-reconexão-automática) no desktop real com telefone |
| GS-012 | P1 | PR #8 e complemento no PR #13 para abrir Status pelos avisos de conexão | Testar no desktop real os avisos de conexão e a [abertura pelo clique](gesher-public-release-plan.md#gs-012-notification-click-actions--deep-linking) com a tela bloqueada e o fechamento do aviso pelo iPhone |
| GS-013 | P1 | Implementado no PR #10 | Conferir [telas e acessibilidade](a11y-manual.md) em uma tela real e ouvir o Orca |
| GS-014 | P1 | Implementado no PR #9 | Sem troca manual de ícone e sem busca na internet, por decisão do proprietário. Testar [nomes e ícones](gesher-public-release-plan.md#gs-014-smart-notification-identity--presentation) e **Limpar tudo** com telefone real |
| GS-015 | P1 | [Integração em andamento](gesher-public-release-plan.md#gs-015-release-integration--stabilization) | Integrar após autorização, revalidar as bases e confirmar a versão candidata |
| GS-016 | P1 | [Validação e beta planejados](gesher-public-release-plan.md#gs-016-hardware-validation--closed-beta) | Testar a candidata com hardware e 3 a 5 voluntários |
| GS-017 | P1 | [Apresentação planejada](gesher-public-release-plan.md#gs-017-public-repository--brand-presentation) | Preparar README, demonstração e identidade da RS Technology Group |
| GS-018 | P1 | [Publicação aguardando GO](gesher-public-release-plan.md#gs-018-public-launch--distribution) | Conferir artefatos, governança e autorizações |

## Decisões e restrições

- **GS-001:** histórico reescrito no mesmo repositório privado. A release v0.1.0 permanece sem pacote e sem checksum. Descontinuar clones antigos para evitar reintroduzir dados.
- **Visibilidade:** o aceite do GS-001 não autoriza tornar o projeto público. Reescrever branches e tag não elimina as referências internas de PRs. O [GitHub avalia a elegibilidade de pedidos de remoção](https://docs.github.com/en/authentication/keeping-your-account-and-data-secure/removing-sensitive-data-from-a-repository).
- **.NET:** o build usa o SDK 11.0.101, fixado em `global.json`. O Gesher continua no .NET 10 porque o Ubuntu 26.04 não oferece o runtime 11 em seus repositórios.
- **Proteção da `main`:** indisponível para este repositório privado no plano atual do GitHub. Ela controla alterações, não a leitura do histórico.

## Branches e PRs

| Branch | Conteúdo | Estado |
|---|---|---|
| `main` | Fase 1 | PR #1 mesclado |
| `fix/privacy-and-security-hardening` | Fase 2 | PR #2 em rascunho, checks aprovados |
| `feat/messages-and-desktop-banners` | Mudanças listadas abaixo, sobre a Fase 2 | PR #3 em rascunho, checks aprovados |
| `chore/release-packaging-hardening` | GS-007, sobre a branch anterior | PR #4 em rascunho, checks aprovados |
| `chore/release-integrity` | GS-008, sobre a branch anterior | PR #5 em rascunho, checks aprovados |
| `chore/service-hardening` | GS-009 (isolamento do serviço), sobre a branch anterior | PR #6 em rascunho, checks aprovados |
| `feat/tray-menu-and-startup` | GS-011, sobre a branch anterior | PR #7 em rascunho, checks aprovados |
| `feat/notification-click-actions` | GS-012, sobre a branch anterior | PR #8 em rascunho, checks aprovados |
| `feat/notification-identity` | GS-014, sobre a branch anterior | PR #9 em rascunho, checks aprovados |
| `feat/visual-identity-accessibility` | GS-013, sobre a branch anterior | PR #10 em rascunho, checks aprovados |
| `feat/apparmor-enforce` | GS-009 (AppArmor), sobre a branch anterior | PR #11 em rascunho, checks aprovados |
| `chore/project-governance` | GS-010, sobre a branch anterior | PR #12 em rascunho, checks aprovados |
| `feat/remove-custom-app-icons` | Remove a troca manual de ícone do GS-014, sobre a branch anterior | PR #13 em rascunho, checks aprovados |

Ordem de integração do GS-015 de #2 a #13. A consulta de 27/12/2026 confirmou que cada PR aponta para a branch anterior, exceto o #2, que aponta para `main`. Os checks dos PRs #2 a #13 passaram nas bases atuais e não havia conversas de revisão pendentes. Revalidar após cada mudança de base.

Mudanças da branch `feat/messages-and-desktop-banners`:

- O daemon deixa de tentar enviar um SMS de teste após o pareamento.
- Banners de aplicativos e de chamadas podem ser configurados separadamente. Os de aplicativos vêm desativados por padrão.
- SMS enviados aparecem na conversa e existem somente na memória da sessão. Há um novo compositor de mensagens.
- As ações do pareamento permanecem visíveis e a rolagem das telas foi ajustada.
- O build do pacote remove o caminho local dos binários e falha se ele ainda aparecer.

## Evidências

| Verificação | Resultado | Escopo |
|---|---|---|
| Restore em locked mode e build Release | Aprovados, sem avisos | Branch `chore/release-integrity` |
| Testes automatizados | 283 aprovados | Árvore local com o complemento do GS-012 |
| Teste de privacidade dos diagnósticos | Aprovado | Commit `56119a9` |
| CI, mutação e CodeQL | Aprovados, inclusive após a reescrita do histórico | PRs #2 a #13 |
| Perfil AppArmor do app em enforce | Telas principais, Aplicativos e bandeja sem recusas. O pacote mantém este perfil só registrando | GNOME em VM, telefone simulado |
| Telas, temas, escalas, teclado e Orca | Aprovados, com as exceções listadas no [roteiro](a11y-manual.md) | GNOME em VM, dados sintéticos |
| Serviço e AppArmor em enforce | Aprovados: primeira execução, janela de pareamento e bloqueio de arquivos pessoais | VM Ubuntu 26.04 Server com adaptador virtual, sem telefone e sem GNOME |
| Atualização com perfil AppArmor antigo carregado | Aprovada: o pacote recarrega o perfil e o daemon inicia | VM Ubuntu 26.04 Server; a falha original ocorreu no desktop real em 27/12/2026 |
| Arquivo de estado vazio | Aprovado: o daemon inicia com os valores padrão | Testes automatizados e VM |
| Bandeja, menu, início em segundo plano e sair | Aprovados, inclusive com a bandeja ausente e após quedas do daemon | GNOME 50 em VM, sem telefone. A reconexão só foi testada com Bluetooth simulado |
| Pacote `.deb` | Lintian sem erros ou avisos; instalação, atualização, remoção e purge aprovadas | Contêiner Ubuntu 26.04, com systemd simulado |
| Reprodutibilidade do `.deb` | Hash idêntico em dois diretórios | Mesmo commit e mesma máquina |
| Candidata completa (`.deb`, SBOM, checksums) | Arquivos idênticos em dois diretórios; SBOM confere com as bibliotecas do pacote | Mesmo commit e mesma máquina |
| Assinatura e verificação | Aprovadas, com rejeição de arquivo alterado, extra, chave errada e chave expirada | Chaves descartáveis de teste |
| Interface, telefone e desktop reais | Parcial: conexão, avisos sem repetição e clique que abre o Gesher | Desktop do proprietário, antes do GS-013 e do AppArmor em enforce |

### GS-001: limpeza do histórico

Auditoria de 27/12/2026 antes da reescrita, em cópia completa e privada. O remoto tinha 13 branches, uma tag anotada e 23 referências de 12 PRs. A branch de trabalho acrescentava três commits locais. A consulta encontrou zero forks naquele momento.

| Escopo | Evidência |
|---|---|
| Git original | 60 commits de branches e tag, mais 11 merges de teste do GitHub. Quatro commits continham identificadores de dispositivo e caminhos locais. O e-mail pessoal aparecia nos metadados dos 60 commits e da tag. |
| Scanner | Gitleaks 8.24.3 com checksum do CI conferido. `gitleaks git --redact=100 --log-opts=--all` e `gitleaks dir --redact=100` sem detecções na cópia de auditoria. A busca separada por dados pessoais encontrou os itens acima. |
| GitHub | Busca pelos padrões conhecidos nas descrições de PRs, comentários e notas da release sem correspondência. Nos 59 artefatos ativos, os caminhos detectados nos 28 relatórios de mutação eram do runner. Nos logs das 108 execuções verificadas não houve correspondência com os identificadores pesquisados. |
| Release privada | SHA256SUMS conferido. O pacote antigo incluía o identificador Bluetooth em um script e caminhos pessoais em 12 arquivos. Os dois anexos foram retirados após o backup. |
| Cópia sanitizada | Reaplicadas as correções de arquivos da Fase 1 nos commits antigos e substituído o e-mail pessoal pelo noreply confirmado do autor, inclusive na tag. Mantidos 60 commits, sete merges e árvores idênticas nas pontas das 14 branches. `git fsck --full`, Gitleaks no histórico e busca específica sem achados. |
| Testes na cópia | Restore bloqueado, build Release e 283 testes aprovados na branch atual. Na tag sanitizada, o restore padrão falhou com NU1004. Com `RuntimeIdentifiers=linux-x64` fornecido externamente só aos seis projetos de produção, passaram 210 testes sem alterar os lockfiles. |

**Aplicação em 27/12/2026**

- Backup privado fora do repositório com bundles, mapa de referências, patch local, dados da release, anexos e checksums. A restauração de ensaio confirmou as mesmas referências e 71 commits, incluindo merges de teste.
- Atualizadas atomicamente as 13 branches remotas e a tag anotada `v0.1.0`, com verificação dos SHAs de origem. As 14 branches locais preservaram o conteúdo e os três commits exclusivos permaneceram locais. E-mail noreply configurado neste clone. As duas assinaturas de merge antigas não foram preservadas.
- Clone padrão com 57 commits e cópia local com 60. Nenhum SHA de commit antigo no clone padrão. Verificação de integridade, Gitleaks e busca pelos identificadores conhecidos sem achados nas branches e na tag. Build Release local sem erros ou avisos e 283 testes aprovados em `0d733f5`.
- A auditoria separada das 23 refs de PRs encontrou sete commits antigos acessíveis por `refs/pull/1/head`. O acesso por SHA antigo também foi confirmado. Os PRs #2 a #12 continuam abertos em rascunho, sem conflitos, mas os 11 novos commits de merge de teste gerados pelo GitHub ainda indicam o e-mail pessoal na autoria.
- Em 27/12/2026 o proprietário confirmou a configuração de privacidade da conta. Os merges de teste dos PRs #2 a #13 ainda continham o e-mail pessoal.
- Como precaução adicional, o proprietário abriu um chamado no GitHub Support somente para o PR #1. Pediu a remoção das referências internas e visualizações em cache, preservando o PR e a conversa. Qualquer exclusão integral do PR exige nova autorização. Aguardando resposta. Após o retorno, verificar novamente a referência e o acesso aos commits antigos por SHA.
- **GS-001 encerrado por aceitação expressa do proprietário em 27/12/2026.** O proprietário aceitou a possível exposição do Gmail nesses merges de teste e dos identificadores Bluetooth, nomes de dispositivos e caminhos locais nos commits antigos do PR #1, inclusive por SHA. As referências residuais continuam acessíveis. A decisão não abrange segredos, dados de terceiros ou novas exposições e não constitui GO de publicação.
- Reversão somente em caso de necessidade. Restaurar o bundle em cópia isolada, conferir os SHAs e obter autorização antes de restaurar refs ou anexos. Isso reintroduz os dados originais.

### Validação local do commit `56119a9`

Em 27/12/2026, `dotnet restore Gesher.slnx --locked-mode`, `dotnet build Gesher.slnx -c Release --no-restore` e `dotnet test Gesher.slnx -c Release --no-build` passaram. Foram 281 testes sem falhas ou exclusões. O comando `dotnet test tests/Gesher.Core.Tests -c Release --no-restore -p:CoverageGate=true` registrou 99,48% de linhas e 96,22% de ramificações no Core.

Passaram também `bash tests/scripts/diagnostic-privacy.sh` e `apparmor_parser -Q -K packaging/apparmor/gesher.{app,daemon}`. O parser verifica os perfis sem carregá-los. Os resultados de VM, empacotamento e telefone acima são de execuções anteriores.

### Validação local do complemento do GS-012

O build Release sem restore passou sem avisos. A suíte completa com `dotnet test Gesher.slnx -c Release --no-build` passou com 283 testes. Em D-Bus isolado, os dois novos testes verificaram a preferência persistente, a compatibilidade com as opções anteriores, os cliques para Status, a supressão de oscilações, as ações manuais e o bloqueio simulado. Falta repetir no GNOME com o telefone real.

O caso específico de OneFootball do GS-014 também permanece sem confirmação.

## Pendências da Fase 3

- [x] Remover o caminho local dos binários do pacote.
- [x] Remover o uso de um Python em caminho fixo sob `/tmp`.
- [x] Corrigir a URL do projeto no pacote.
- [x] Tornar o Lintian obrigatório no CI.
- [x] Usar dependências em locked mode.
- [x] Recusar conflitos entre os arquivos de App e Daemon.
- [x] Criar o job de CI que gera e valida o `.deb` (aprovado no PR #4).
- [x] Testar instalação, atualização e remoção em contêiner.
- [ ] Testar o pacote em VM com systemd, GNOME e Bluetooth reais.
- [ ] Confirmar a proposta de 0.2.0 no GS-015. O projeto ainda declara 0.1.0.
- [x] Retirar o pacote antigo e o checksum da v0.1.0.
- [x] Reforçar o serviço e corrigir o perfil AppArmor, testado em enforce em VM.
- [x] Ativar o AppArmor do serviço em enforce no pacote. O registro de uso com telefone real mostrou uma única operação fora das regras, já incluída.
- [ ] Repetir SMS, contatos e chamada com telefone real e o AppArmor bloqueando.
- [x] Gerar SBOM, checksums e informações do build em cada candidata.
- [x] Criar scripts de assinatura local e verificação, e o workflow de candidata.
- [x] Criar a chave de assinatura e registrar a impressão digital no `SECURITY.md`. Validade: 26/12/2028.
- [ ] Publicar a impressão digital também fora do GitHub, por exemplo em rsouza.dev.
- [ ] Executar o workflow de candidata no GitHub, depois que ele chegar à `main`.
- [ ] Assinar a candidata e marcar a versão aprovada como pre-release, com autorização.

## Riscos abertos

1. **Prévias:** o daemon ocultava o conteúdo mesmo com a tela desbloqueada, porque não identificava a sessão ao rodar como serviço. Corrigido e conferido no GNOME com a tela desbloqueada. Falta testar com o telefone e com a tela bloqueada.
2. **D-Bus de sessão:** outros processos do mesmo usuário podem ler dados e solicitar SMS ou chamadas. Aceito pelo proprietário (GS-006).
3. **Isolamento do serviço:** no Ubuntu, `ProtectHome`, `ProtectSystem` e `PrivateTmp` não têm efeito em serviço de usuário. O perfil AppArmor do serviço cobre essa falta e bloqueia por padrão. O perfil do app só registra.
4. **Roadmap:** verificações de marca, domínio e consulta jurídica estão marcadas como feitas, embora o texto diga que estão pendentes.

## Próximos passos

1. GS-015. Finalizar a revisão dos 12 PRs, integrar após autorização e preparar a candidata.
2. GS-016. Validar a candidata em VM, telefone real e beta fechado.
3. GS-017. Preparar a apresentação pública da RS Technology Group.
4. GS-018. Conferir os critérios de GO e obter autorização para cada ação pública.
