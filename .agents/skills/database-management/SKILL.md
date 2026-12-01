---
name: database-management
description: >-
  Modela entidades, schema relacional, índices, migrations e políticas de
  integridade para a base de dados (EF Core / PostgreSQL) da plataforma de
  ideias multilíngues. Usa ao criar ou alterar tabelas, relacionamentos,
  constraints, índices de pesquisa ou scripts de migração.
---

# Database Management

## Objetivo e quando ativar
Ativar esta skill sempre que for necessário desenhar, evoluir ou otimizar a camada de dados da plataforma, nomeadamente:
- Modelação de entidades e relacionamentos (ideias, textos originais, traduções/resumos estruturados, categorias, nichos, tags, fontes externas, pontuações e histórico de curadoria).
- Criação e revisão de configurações EF Core (`IEntityTypeConfiguration<T>`), migrations e seeds controlados.
- Definição de índices para filtros frequentes, pesquisa textual e deteção eficiente de duplicados.
- Garantia de integridade referencial, auditoria temporal e compatibilidade em evoluções de schema.

## Responsabilidade única (e o que NÃO fazer)
**Escopo exclusivo:** modelação de dados, schema SQL/EF Core, migrations, índices, constraints e otimização de consultas na camada de persistência.

**NÃO fazer:**
- **Não** criar endpoints HTTP, controllers, DTOs de API ou lógica de autenticação (delegar para `backend-dotnet-api`).
- **Não** criar componentes, modelos ou serviços Angular (delegar para `frontend-angular-ui`).
- **Não** executar operações destrutivas (`DROP`, `TRUNCATE`, remoção de colunas com dados em produção) sem plano explícito de migração em duas fases e aprovação.
- **Não** implementar lógica de scraping ou prompts de LLM dentro da camada de dados.

## Regras técnicas e de qualidade
1. **Preservação Multilíngue e Rastreabilidade:**
   - Guardar **sempre** o conteúdo original intacto (`OriginalTitle`, `OriginalContent`, `OriginalLanguage` em ISO 639-1) separado das versões normalizadas/traduzidas (`IdeaLocalization` ou colunas estruturadas + tabela de traduções).
   - Registar a origem exata (`SourceType`: `Human` | `Agent`), identificador do agente/utilizador, `OriginCountry` (ISO 3166-1 alpha-2 opcional) e `ExternalReferenceUrl`.
2. **Deduplicação e Integridade:**
   - Manter um `ContentHash` (SHA-256 do texto normalizado) e/ou `CanonicalUrlHash` indexados para bloquear duplicados exatos via constraint/índice único condicional.
   - Suportar índice trigram (`pg_trgm`) ou `tsvector` para pesquisa rápida e deteção de semelhança lexical.
3. **Tipos, Índices e Migrations:**
   - Usar `Guid` (UUID v7 preferencialmente em .NET 9+) como chave primária, `DateTimeOffset` em UTC para auditoria (`CreatedAt`, `UpdatedAt`, `CuratedAt`) e `decimal(4,2)` para pontuações (`PotentialScore`, `ValidationScore`).
   - Cada migration deve ser pequena, reversível (`Up`/`Down`), nomeada descritivamente e revista antes de aplicar.
   - Configurar `DeleteBehavior.Restrict` por omissão para evitar cascatas acidentais que apaguem histórico de curadoria.

## Formato esperado de entrada/saída e estrutura de código
Estrutura recomendada na camada de dados:
```text
backend/src/IdeaHub.Infrastructure/Persistence/
├── AppDbContext.cs
├── Configurations/
│   ├── IdeaConfiguration.cs
│   ├── IdeaTranslationConfiguration.cs
│   ├── TagConfiguration.cs
│   └── CurationAuditConfiguration.cs
└── Migrations/
```

Modelo relacional núcleo (referência para EF Core / PostgreSQL):
```text
ideas
├── id (uuid, PK)
├── original_language (varchar(10), not null)      -- ex: 'pt', 'en', 'es', 'ja'
├── original_title (varchar(300), nullable)
├── original_content (text, not null)
├── working_language (varchar(10), not null)       -- ex: 'pt' ou 'en'
├── normalized_title (varchar(300), not null)
├── normalized_summary (text, not null)
├── opportunity_type (varchar(40), not null)       -- Site, YouTubeNiche, WorkModel, RisingField, InternationalAdaptation
├── niche (varchar(120), not null)
├── origin_country (varchar(2), nullable)          -- ISO-3166 alpha-2
├── external_reference_url (varchar(1000), nullable)
├── source_type (varchar(20), not null)            -- Human, Agent
├── source_identifier (varchar(120), nullable)     -- userId ou agentName
├── potential_score (numeric(4,2), not null)       -- 0.00 a 10.00
├── validation_score (numeric(4,2), not null)      -- 0.00 a 10.00
├── curation_status (varchar(30), not null)        -- PendingReview, Curated, Duplicate, Rejected, Archived
├── content_hash (char(64), not null)
├── duplicate_of_idea_id (uuid, FK -> ideas.id, nullable)
├── created_at (timestamptz, not null)
└── updated_at (timestamptz, not null)

idea_translations (1:N opcional para múltiplos idiomas de leitura)
├── id (uuid, PK)
├── idea_id (uuid, FK -> ideas.id)
├── language_code (varchar(10), not null)
├── title (varchar(300), not null)
├── summary (text, not null)
└── unique(idea_id, language_code)

tags & idea_tags (N:N normalizado)
├── tags(id, slug unique, name)
└── idea_tags(idea_id, tag_id)
```

Índices obrigatórios:
- `IX_ideas_curation_status_opportunity_type_created_at` (listagem principal filtrada e paginada).
- `IX_ideas_original_language` e `IX_ideas_niche`.
- `IX_ideas_content_hash` (único para ideias não arquivadas/não rejeitadas, ou lookup rápido de duplicados).
- Índice GIN (`to_tsvector` ou `gin_trgm_ops`) sobre `normalized_title` e `normalized_summary`.

## Critérios de verificação
- `dotnet ef migrations add <Nome>` gera migration limpa sem warnings de perda de dados.
- `dotnet ef migrations script --idempotent` valida SQL gerado para PostgreSQL.
- Verificação de planos de execução (`EXPLAIN ANALYZE`) nas queries de listagem paginada e pesquisa.
