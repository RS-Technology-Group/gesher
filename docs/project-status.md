# Gesher: estado atual do projeto

**Atualizado em:** 26/12/2026  
**Decisão de publicação:** NO-GO. O repositório deve continuar privado.  
**Versão publicada:** v0.1.0, experimental, somente no repositório privado  
**Plano de referência:** [gesher-public-release-plan.md](gesher-public-release-plan.md)

Este arquivo resume o andamento do plano. Os critérios de aceite completos continuam no plano.

## Resumo por fase

| Fase | Estado | Próxima ação |
|---|---|---|
| 1. Higiene e CI | Concluída, exceto o histórico do GS-001 | Nenhuma no momento |
| 2. Privacidade e segurança | Código pronto, validação pendente | Testar em desktop e telefone reais com dados sintéticos |
| 3. Distribuição | Início parcial | Corrigir empacotamento (GS-007) |
| 4. Testes e beta | Não iniciada | Smoke em VM Ubuntu limpa |
| 5. GO/NO-GO | Não iniciada | Depende das fases anteriores |

## Achados

| ID | Prioridade | Estado | O que falta |
|---|---|---|---|
| GS-001 | P0 | Adiado por decisão do proprietário | Limpar o histórico Git e o pacote da v0.1.0 |
| GS-002 | P0 | Código pronto | Validar MAP e PBAP reais e a limpeza após interrupção |
| GS-003 | P0 | Código pronto | Validar bloqueio no GNOME e exibição das prévias com a tela desbloqueada |
| GS-004 | P0 | Correções concluídas | Confirmar o upload do CodeQL quando code scanning estiver disponível |
| GS-005 | P1 | Código pronto | Conferir o relatório de suporte em uso real |
| GS-006 | P1 | Risco documentado | Aceitar o risco ou exigir confirmação para SMS e chamadas |
| GS-007 | P1 | Parcial | Ver a lista da Fase 3 |
| GS-008 | P1 | Pendente | Assinatura, SBOM na release, workflow e instruções de verificação |
| GS-009 | P1 | Pendente | AppArmor, VM limpa, compatibilidade, beta e revisão externa |
| GS-010 | P1 | Pendente | Proteção da `main` e templates de issues |

## Decisões e restrições

- **GS-001:** a árvore atual foi sanitizada, mas commits anteriores à Fase 1 e o pacote da v0.1.0 ainda contêm identificadores pessoais. A limpeza foi ensaiada em uma cópia local e não foi aplicada. O proprietário não quer criar outro repositório.
- **Visibilidade:** o GS-001 bloqueia a publicação. A limpeza no repositório atual exige force push e a remoção, pelo suporte do GitHub, dos commits mantidos pelos PRs.
- **Proteção da `main`:** indisponível para este repositório privado no plano atual do GitHub. Ela controla alterações, não a leitura do histórico.

## Branches e PRs

| Branch | Conteúdo | Estado |
|---|---|---|
| `main` | Fase 1 | PR #1 mesclado |
| `fix/privacy-and-security-hardening` | Fase 2 | PR #2 em rascunho, checks aprovados |
| `feat/messages-and-desktop-banners` | Mudanças listadas abaixo, sobre a Fase 2 | Somente local, sem PR e sem CI |

Mudanças da branch local:

- O daemon deixa de tentar enviar um SMS de teste após o pareamento.
- Banners de aplicativos e de chamadas podem ser configurados separadamente. Os de aplicativos vêm desativados por padrão.
- SMS enviados aparecem na conversa e existem somente na memória da sessão. Há um novo compositor de mensagens.
- As ações do pareamento permanecem visíveis e a rolagem das telas foi ajustada.
- O build do pacote remove o caminho local dos binários e falha se ele ainda aparecer.

## Evidências

| Verificação | Resultado | Escopo |
|---|---|---|
| Restore em locked mode e build Release | Aprovados, sem avisos | Branch local |
| Testes automatizados | 231 aprovados | Branch local |
| Teste de privacidade dos diagnósticos | Aprovado | Branch local |
| CI, mutação e CodeQL | Aprovados | PR #2, sem as mudanças da branch local |
| Pacote `.deb` | Gerado sem o caminho local | Script novo sobre a Fase 2, não instalado |
| Interface, telefone e desktop reais | Não executados | Pendente |

## Pendências da Fase 3

- [x] Remover o caminho local dos binários do pacote.
- [ ] Remover o uso de um Python em caminho fixo sob `/tmp`.
- [ ] Corrigir a URL do projeto no pacote.
- [ ] Tornar o Lintian obrigatório.
- [ ] Usar locked mode explicitamente no publish.
- [ ] Verificar conflitos entre os arquivos de App e Daemon, publicados na mesma pasta.
- [ ] Gerar e validar o `.deb` no CI.
- [ ] Testar instalação, atualização e remoção em ambiente isolado.
- [ ] Anexar SBOM e assinatura à release.

## Riscos abertos

1. **Prévias sempre ocultas:** como serviço systemd de usuário, o daemon pode não identificar a sessão gráfica. Nesse caso, oculta o conteúdo mesmo com a tela desbloqueada.
2. **D-Bus de sessão:** outros processos do mesmo usuário podem ler dados e solicitar SMS ou chamadas.
3. **Roadmap:** verificações de marca, domínio e consulta jurídica estão marcadas como feitas, embora o texto diga que estão pendentes.

## Próximos passos

1. Validar a Fase 2 e decidir sobre o merge do PR #2.
2. Testar a interface da branch local e abrir um PR separado.
3. Concluir o GS-007 e seguir com a Fase 3.
4. Executar o smoke em VM limpa e o beta fechado.
5. Retomar o GS-001 antes de qualquer mudança de visibilidade.
