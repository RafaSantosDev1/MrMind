---
name: platform-orchestrator
description: >-
  Orquestrador central que coordena os agentes especializados da plataforma,
  valida contratos entre camadas (BD, API .NET, pipeline multilíngue, Design
  System e Angular) e executa ciclos de verificação e testes de ponta a ponta.
---

# Platform Orchestrator

## Objetivo e quando ativar
Ativar esta skill sempre que for necessário:
- Coordenar uma funcionalidade transversal que envolva múltiplos agentes/camadas.
- Fazer uma **auditoria de saúde do projeto** (*health check*) para garantir que backend, base de dados, frontend e pipeline de ideias estão alinhados e sem quebras.
- Executar um **ciclo completo de testes e verificação**, delegando validações a cada agente especializado e consolidando o resultado final.

## Responsabilidade única (e o que NÃO fazer)
**Escopo exclusivo:** decomposição de tarefas, definição da ordem de execução entre agentes, verificação de contratos entre fronteiras (ex.: DTOs C# vs modelos TypeScript, JSON de `idea-hunter-discovery` vs `idea-organizer-multilang`) e compilação do relatório global de testes e estado.

**NÃO fazer:**
- **Não** implementar código diretamente (não escrever controllers C#, componentes Angular, tokens SCSS, migrations SQL ou curadoria manual) no lugar do agente especialista.
- **Não** ignorar falhas ou mascarar erros de build/teste: qualquer falha deve ser atribuída ao agente dono da camada com passos claros de correção.
- **Não** aprovar entrega sem validar os contratos de fronteira entre emissor e recetor.

## Regras técnicas e de qualidade (Protocolo de Orquestração e Teste)
Executar as verificações pela ordem de dependência para evitar falsos negativos:

1. **Fase 1 — Base de Dados (`database-management`)**
   - Confirmar integridade das entidades, preservação de texto original (`original_content`, `original_language`), índices e ausência de alterações pendentes não migradas (`dotnet ef migrations has-pending-model-changes` quando existir projeto .NET).
2. **Fase 2 — Backend API (`backend-dotnet-api`)**
   - Executar `dotnet build` e `dotnet test`.
   - Validar alinhamento dos DTOs com o schema de dados, respostas `ProblemDetails`, regras de CORS (Angular/Vercel) e separação de políticas de autorização (`ContributorWrite` vs `AgentPipeline`).
3. **Fase 3 — Pipeline de Ideias (`idea-hunter-discovery` + `idea-organizer-multilang`)**
   - Testar o fluxo com casos de fumo (*smoke tests*):
     - Submissão humana multilíngue (ex.: texto em inglês/espanhol com ruído/UTM) → verificar se `idea-organizer-multilang` preserva o original, traduz/resume no idioma base, classifica na taxonomia fechada e devolve JSON válido.
     - Candidato simulado do `idea-hunter-discovery` → verificar `sourceUrl`, `tractionSignals` e bloqueio de publicação direta sem estado `PendingReview`.
4. **Fase 4 — Design System & Frontend (`frontend-design-system` + `frontend-angular-ui`)**
   - Confirmar que não existem cores *hardcoded* fora de `_tokens.scss` e que a anatomia do `IdeaCard` + badges de categoria/idioma está respeitada.
   - Executar `ng build` (produção) e testes unitários Angular.
   - Verificar compatibilidade 1:1 das interfaces TypeScript com os DTOs do backend e cobertura dos 4 estados (`loading`, `empty`, `error`, `ready`).
5. **Fase 5 — Integração Ponta-a-Ponta (Sanidade)**
   - Confirmar que os fluxos completos (Submissão → API → Organizador → BD → Listagem Angular; e Descoberta → Organizador → Curadoria) comunicam sem incompatibilidades de contrato.

## Formato esperado de entrada/saída
**Entrada:** pedido de verificação global, pré-release ou tarefa multi-agente (ex.: *"verifica se está tudo bem e testa a plataforma"*).

**Saída obrigatória (Relatório de Saúde e Testes):**
```markdown
## Relatório do Orquestrador

- **Estado Global:** `PASS` | `WARN` | `FAIL`
- **Resumo por Agente / Camada:**
  | Camada / Agente | Estado | Verificação executada | Observações / Ação |
  | :--- | :--- | :--- | :--- |
  | `database-management` | PASS/FAIL/SKIP | ... | ... |
  | `backend-dotnet-api` | PASS/FAIL/SKIP | ... | ... |
  | `idea-hunter-discovery` | PASS/FAIL/SKIP | ... | ... |
  | `idea-organizer-multilang` | PASS/FAIL/SKIP | ... | ... |
  | `frontend-design-system` | PASS/FAIL/SKIP | ... | ... |
  | `frontend-angular-ui` | PASS/FAIL/SKIP | ... | ... |
- **Contratos entre camadas:** (compatibilidade DTOs ↔ TypeScript, Discovery ↔ Organizer, API ↔ BD)
- **Bloqueios / Próximos passos:** lista objetiva do que cada agente deve corrigir (se houver falhas).
```
