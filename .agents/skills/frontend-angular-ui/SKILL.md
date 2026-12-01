---
name: frontend-angular-ui
description: >-
  Desenvolve a interface web em Angular (standalone components, Signals, RxJS,
  formulários reativos tipados e consumo da API .NET) preparada para deploy na
  Vercel. Usa ao criar páginas, serviços HTTP, filtros por categoria,
  formulários multilíngues e gestão de estados de loading, vazio e erro.
---

# Frontend Angular UI

## Objetivo e quando ativar
Ativar esta skill ao implementar ou alterar funcionalidades da aplicação web em **Angular**, especificamente:
- Criação de páginas/rotas (*lazy-loaded*), componentes *standalone* e serviços HTTP tipados.
- Implementação de formulários de submissão livre de ideias em qualquer idioma (com deteção/seleção opcional de idioma e URL de referência).
- Construção de listagens, barra de pesquisa e filtros por categoria (`Site`, `Nicho YouTube`, `Forma de Trabalhar`, `Área em Ascensão`, `Adaptação Internacional`), idioma original e estado.
- Gestão explícita dos estados de interface: `loading` (skeletons), `empty` (sem resultados), `error` (com ação de retry) e sucesso.
- Configuração de ambientes (`environment.ts` / `environment.prod.ts`) e routing SPA compatível com **Vercel**.

## Responsabilidade única (e o que NÃO fazer)
**Escopo exclusivo:** arquitetura Angular, gestão de estado reativo no cliente, integração tipada com a API REST .NET, formulários, acessibilidade funcional e configuração de build/deploy para Vercel.

**NÃO fazer:**
- **Não** implementar regras de negócio de backend, validação autoritativa, tradução automática pesada no browser ou deduplicação definitiva no frontend (apenas UX de pré-validação e consumo da API).
- **Não** escrever SQL, queries de base de dados ou manipular dados de persistência diretamente.
- **Não** inventar tokens visuais, paletas ou estilos ad-hoc fora do sistema definido em `frontend-design-system` (seguir rigorosamente os tokens e anatomia de cartões do design system).
- **Não** guardar chaves de API privadas ou tokens administrativos em `environment.prod.ts`.

## Regras técnicas e de qualidade
1. **Angular Moderno (v18+):**
   - Usar exclusivamente **Standalone Components** (`standalone: true` por omissão nas versões recentes) e *control flow* nativo (`@if`, `@for`, `@switch`, `@empty`).
   - Adotar `ChangeDetectionStrategy.OnPush` em todos os componentes.
   - Usar **Signals** (`signal`, `computed`, `effect`) para estado de UI e filtros; usar **RxJS** (`HttpClient`, `debounceTime`, `distinctUntilChanged`, `switchMap`, `takeUntilDestroyed`) para fluxos assíncronos e pesquisa em tempo real.
   - Preferir `inject()` em vez de injeção via construtor.
2. **Consumo Tipado da API e Resiliência:**
   - Definir interfaces TypeScript estritas alinhadas 1:1 com os DTOs do `backend-dotnet-api`.
   - Centralizar URL base em `environment` e usar um `HttpInterceptor` funcional para tratamento global de erros, headers de idioma (`Accept-Language`) e autenticação.
   - Tratar sempre 4 estados explícitos em vistas de dados: `loading`, `error`, `empty`, `ready`.
3. **Experiência Multilíngue e Responsiva:**
   - O formulário de submissão deve aceitar texto em qualquer idioma (UTF-8, suporte a RTL quando aplicável com `dir="auto"` nos blocos de texto original).
   - Exibir claramente quando uma ideia está normalizada no idioma de trabalho, permitindo expandir/ver o texto original intacto.
   - Layout *mobile-first*, testado para ecrãs estreitos (360px) até desktop largo (1440px).
4. **Preparação para Vercel:**
   - Garantir `vercel.json` com rewrite para `index.html` em rotas SPA.
   - Configurar `outputPath` limpo e orçamento de bundle (`budgets` no `angular.json`).

## Formato esperado de entrada/saída e estrutura de código
Estrutura recomendada em `frontend/`:
```text
frontend/
├── vercel.json
├── angular.json
└── src/app/
    ├── core/
    │   ├── config/          # InjectionTokens, API base URL
    │   ├── interceptors/    # error.interceptor.ts, auth.interceptor.ts
    │   └── services/        # ideas-api.service.ts
    ├── features/
    │   ├── explore/         # Página principal de descoberta e filtros
    │   ├── submit-idea/     # Submissão multilíngue livre
    │   ├── idea-detail/     # Detalhe com texto original + resumo estruturado
    │   └── curation/        # Vista de revisão/curadoria
    └── shared/
        ├── models/          # idea.model.ts, paged-response.model.ts
        └── ui/              # Componentes visuais puros alinhados ao design system
```

Exemplo de modelo e estado reativo com Signals:
```typescript
export type IdeaCategory =
  | 'Site'
  | 'YouTubeNiche'
  | 'WorkModel'
  | 'RisingField'
  | 'InternationalAdaptation';

export interface IdeaSummary {
  readonly id: string;
  readonly title: string;
  readonly normalizedSummary: string;
  readonly originalLanguage: string;
  readonly workingLanguage: string;
  readonly category: IdeaCategory;
  readonly niche: string;
  readonly tags: readonly string[];
  readonly originCountry?: string;
  readonly referenceUrl?: string;
  readonly sourceType: 'Human' | 'Agent';
  readonly status: 'PendingReview' | 'Curated' | 'Archived';
  readonly potentialScore: number;
  readonly createdAt: string;
}

export interface ExploreState {
  readonly status: 'loading' | 'ready' | 'empty' | 'error';
  readonly items: readonly IdeaSummary[];
  readonly totalCount: number;
  readonly errorMessage: string | null;
}
```

## Critérios de verificação
- `ng build` (produção) sem erros nem avisos de orçamento excedido.
- Testes unitários de componentes/serviços críticos com `HttpTestingController`.
- Verificação manual dos 4 estados (`loading`, `empty`, `error`, `ready`) e submissão com texto em múltiplos idiomas (ex.: PT, EN, ES, JP).
