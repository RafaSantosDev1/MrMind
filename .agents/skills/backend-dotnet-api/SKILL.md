---
name: backend-dotnet-api
description: >-
  Desenvolve e mantém a API RESTful em C# (.NET), incluindo endpoints, DTOs,
  validação, autenticação/autorização, CORS para Angular na Vercel, paginação,
  filtros e orquestração de serviços. Usa ao implementar ou alterar rotas HTTP,
  contratos de API, middlewares ou workers de integração no backend.
---

# Backend .NET API

## Objetivo e quando ativar
Ativar esta skill sempre que a tarefa envolver a criação, alteração ou revisão da API RESTful em C# (.NET) da plataforma de descoberta e curadoria de ideias, incluindo:
- Definição de endpoints (Minimal APIs ou Controllers), versionamento (`/api/v1/...`) e códigos HTTP.
- Criação de DTOs de entrada/saída, mapeamentos e validação de pedidos.
- Configuração de autenticação/autorização (utilizadores vs agentes internos/workers).
- Configuração de CORS para o frontend Angular (desenvolvimento local e produção na Vercel).
- Implementação de paginação, ordenação, pesquisa e filtros combinados (categoria, nicho, idioma original, estado de curadoria, origem).
- Integração com serviços de domínio e camada de persistência através de interfaces.

## Responsabilidade única (e o que NÃO fazer)
**Escopo exclusivo:** camada HTTP, contratos de API, segurança de transporte/acesso, orquestração de casos de uso e workers de integração no backend .NET.

**NÃO fazer:**
- **Não** escrever código HTML, CSS, TypeScript ou componentes Angular (delegar para `frontend-angular-ui` e `frontend-design-system`).
- **Não** alterar o schema da base de dados, criar migrations, índices SQL ou modelar tabelas diretamente (delegar para `database-management`; consumir apenas interfaces/DbContext/repositórios já definidos).
- **Não** implementar heurísticas de tradução, classificação de nichos ou deduplicação semântica ad-hoc nos controllers (invocar o contrato de `idea-organizer-multilang`).
- **Não** expor entidades de base de dados diretamente nos endpoints; usar sempre DTOs explícitos.
- **Não** incluir segredos, connection strings ou chaves de API no código-fonte.

## Regras técnicas e de qualidade
1. **Arquitetura e Contratos:**
   - Usar .NET LTS atual (.NET 8+), Nullable Reference Types (`<Nullable>enable</Nullable>`) e `CancellationToken` em todos os métodos assíncronos.
   - Utilizar `record` imutáveis para DTOs de pedido (`Request`) e resposta (`Response`).
   - Padronizar respostas de erro com `ProblemDetails` (RFC 9457) via middleware global de exceções.
2. **Validação e Segurança:**
   - Validar todos os inputs com FluentValidation ou DataAnnotations antes de atingir os serviços.
   - Separar claramente políticas de autorização: ex. `PublicRead`, `ContributorWrite` (submissão humana) e `AgentPipeline` (ingestão via API Key/JWT dedicado para agentes).
   - Configurar CORS explicitamente por ambiente (`appsettings` / variáveis de ambiente), permitindo a origem da Vercel (`https://*.vercel.app` apenas se controlado, ou domínio exato de produção) e `http://localhost:4200`.
3. **Paginação, Filtros e Performance:**
   - Todas as listagens devem ser paginadas (`page`, `pageSize` com limite máximo seguro, ex.: `maxPageSize = 50`) e devolver metadados (`totalCount`, `totalPages`, `hasNext`).
   - Suportar filtros por `category`, `niche`, `originalLanguage`, `status` (ex.: `PendingReview`, `Curated`, `Archived`), `sourceType` (`Human`, `Agent`) e `q` (pesquisa).
   - Usar `AsNoTracking()` (através da camada de consulta) em endpoints de leitura.
4. **Fluxo Multilíngue e Ingestão:**
   - Endpoints de submissão humana (`POST /api/v1/ideas/submissions`) devem aceitar texto livre em qualquer idioma sem exigir tradução prévia do utilizador.
   - Endpoints de ingestão de agentes (`POST /api/v1/ideas/candidates`) devem encaminhar os candidatos para o pipeline de organização (`PendingReview` / fila assíncrona) e nunca publicar diretamente como `Curated` sem passar pela curadoria.

## Formato esperado de entrada/saída e estrutura de código
Estrutura recomendada em `backend/`:
```text
backend/
├── src/
│   ├── IdeaHub.Api/               # Endpoints, Middlewares, CORS, Auth, Program.cs
│   ├── IdeaHub.Application/       # DTOs, Validators, Interfaces de Serviços/Repositórios, Casos de Uso
│   ├── IdeaHub.Domain/            # Entidades, Enums, Value Objects (compartilhado com database-management)
│   └── IdeaHub.Infrastructure/    # Implementações externas (HTTP clients, filas, adaptadores)
└── tests/
    ├── IdeaHub.Api.Tests/         # Testes de integração (WebApplicationFactory)
    └── IdeaHub.Application.Tests/ # Testes unitários de validação e casos de uso
```

Exemplo de contrato de saída paginado e DTO de ideia:
```csharp
public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record CreateIdeaSubmissionRequest(
    string RawContent,
    string? DeclaredLanguage,
    string? ReferenceUrl,
    string? AuthorNotes);

public sealed record IdeaSummaryResponse(
    Guid Id,
    string Title,
    string NormalizedSummary,
    string OriginalLanguage,
    string WorkingLanguage,
    string Category,
    string Niche,
    IReadOnlyList<string> Tags,
    string? OriginCountry,
    string? ReferenceUrl,
    string SourceType,
    string Status,
    decimal PotentialScore,
    DateTimeOffset CreatedAt);
```

## Critérios de verificação
- Build limpo (`dotnet build --warnaserror` ou sem warnings relevantes).
- Testes de contrato e validação a passar (`dotnet test`).
- Verificação de Swagger/OpenAPI atualizado e respostas `ProblemDetails` consistentes para `400`, `401`, `403` e `404`.
