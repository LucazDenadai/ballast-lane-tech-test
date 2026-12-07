# Ballast Lane — teste técnico — <uma linha sobre o que o sistema faz>

<Fluxo principal em uma frase: quem faz o quê e o que recebe de volta.> <Contexto: desafio de entrevista para a Ballast Lane, individual, prazo <data>.> Stack fixa: <linguagem + plataforma>; o resto da stack sai dos ADRs.

- Requisitos: [`docs/enunciado.md`](docs/enunciado.md) (texto original, sem edição) e [`docs/matriz-requisitos.md`](docs/matriz-requisitos.md) (interpretação: RF = funcional, RT = técnico, A = ambiguidade).
- Decisões: `docs/adr/`. Vocabulário do domínio: `GLOSSARY.md` (criado sob demanda).
<!-- Se o desafio traz código base: -->
- `<pasta>/` é o código base entregue: referência do "antes", somente leitura. Nunca importar nem evoluir esse código.

## Regras

1. **Arquitetura antes de código.** Código de aplicação só depois que os ADRs que ele toca estiverem `accepted` pelo usuário. Requisito ambíguo vira pergunta, não suposição. Separe sempre obrigatório (o enunciado diz "deve") de opcional.
2. **Docs coerentes.** Antes de criar ou editar um ADR, procure conflito com os existentes. ADR substituído recebe `superseded by ADR-NNNN`; nunca dois ADRs aceitos se contradizendo.
3. **ADR é entregável avaliado.** Além do formato da skill `domain-modeling`, todo ADR tem `Status`, `Opções consideradas` e `Consequências`, e cita os IDs da matriz (RF/RT/A) que resolve. Em português.
4. **Tickets** (GitHub Issues) têm critérios de aceite em Gherkin (`Dado/Quando/Então`) e declaram bloqueios.
5. **Índice.** Todo doc novo em `docs/` entra no índice do [`README.md`](README.md).
6. **Escopo de entrevista.** Prefira o simples que atende ao enunciado; extras só depois que todo o obrigatório estiver pronto, e registrados como opcionais na matriz.

## Qual skill para cada parte

| Momento | Skill |
|---|---|
| Não sei qual usar | `/ask-matt` |
| Mapear decisões grandes (projeto do zero, várias sessões) | `/wayfinder` |
| Afinar uma ideia / resolver ambiguidade → ADR + glossário | `/grill-with-docs` |
| Pesquisa em documentação oficial | `/research` |
| Pergunta só respondível rodando código | `/prototype` (via `/handoff`) |
| Pergunta para alguém de fora (ex.: recrutador) | `/to-questionnaire` |
| Desenho de módulos e interfaces | `/codebase-design` |
| Spec e quebra em tickets | `/to-spec` → `/to-tickets` |
| Implementar um ticket / a spec inteira com subagentes | `/implement` / `/implement-spec` (ambos dirigem `/tdd`) |
| Bug difícil | `/diagnosing-bugs` |
| Revisão | `/code-review`; e `/security-review` em toda mudança de <áreas sensíveis: auth, upload, entrada externa, execução de processos> |
| Texto de PR | `/pr` |
| Fim de sessão | `/retro`, `/handoff` |

## <Linguagem>

<!-- Exemplo para Go; troque pelas convenções da stack do projeto. -->
- Layout `cmd/<serviço>/` + `internal/<conceito do domínio>/`; pacotes nomeados pelo que fazem.
- Interface declarada no pacote que a consome; construtores recebem dependências.
- Toda I/O recebe `context.Context`; chamadas externas sempre com timeout.
- Erros embrulhados com `%w`; ao cliente só mensagem pública, detalhe vai para o log (`log/slog`, JSON).
- Pronto = `gofmt`, `go vet ./...` e `go test -race ./...` verdes.

## Agent skills

<!-- Esta seção e os arquivos em docs/agents/ são gerados por /setup-matt-pocock-skills. -->

### Issue tracker

GitHub Issues em LucazDenadai/ballast-lane-tech-test, via `gh`, com sub-issues e bloqueios nativos. Ver `docs/agents/issue-tracker.md`.

### Triage labels

As cinco labels padrão: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. Ver `docs/agents/triage-labels.md`.

### Domain docs

Contexto único: `GLOSSARY.md` na raiz e `docs/adr/`. Ver `docs/agents/domain.md`.
