---
name: frontend-design-system
description: >-
  Define a identidade visual, sistema de design, tokens CSS, tipografia, grelhas,
  anatomia dos cartões de ideias, badges de idioma/categoria/tendência e regras
  de acessibilidade para o frontend Angular. Usa antes ou durante a criação de
  componentes visuais e estilos.
---

# Frontend Design System

## Objetivo e quando ativar
Ativar esta skill ao desenhar ou rever qualquer elemento visual da plataforma em Angular:
- Tokens de cor, tipografia, espaçamento, elevação e tema claro/escuro.
- Layout estrutural (cabeçalho de descoberta, barra de filtros multilíngues, grelha editorial de cartões, gaveta/modal de detalhe).
- Componentes base do sistema: `IdeaCard`, badges de categoria/idioma/tendência/origem, botões, inputs de pesquisa e skeletons de carregamento.
- Auditoria de contraste, hierarquia visual, legibilidade e consistência para evitar interfaces SaaS genéricas.

## Responsabilidade única (e o que NÃO fazer)
**Escopo exclusivo:** linguagem visual, CSS/SCSS moderno, tokens de design, anatomia e estados visuais de componentes UI e acessibilidade visual (WCAG AA).

**NÃO fazer:**
- **Não** escrever chamadas HTTP (`HttpClient`), lógica de estado RxJS/Signals de negócio, routing complexo ou validação de backend (delegar para `frontend-angular-ui`).
- **Não** tocar em código C# (.NET) ou modelação de base de dados.
- **Não** usar cores *hardcoded* fora dos tokens CSS (`--color-*`), nem gradientes/efeitos decorativos excessivos que prejudiquem a leitura dos cartões.

## Regras técnicas e de qualidade
1. **Direção Visual — "Arquivo Curatorial Moderno":**
   - A plataforma funciona como um **radar/caderno curatorial de oportunidades**: fundo neutro limpo (papel quente/grafite suave em dark mode), tipografia de alto contraste e acentos cromáticos reservados estritamente para categorias e sinais de tendência.
   - Evitar cartões clonados sem hierarquia: cada `IdeaCard` tem 3 zonas claras:
     1. **Topo (Meta):** Badge de categoria + indicador de origem (`Humano` vs `Radar IA`) + país de inspiração (se existir).
     2. **Centro (Conteúdo):** Título conciso (máx. 2 linhas com *clamp*) + resumo normalizado (máx. 3 linhas) + indicador discreto do idioma original (ex.: `Original: ES · Traduzido para PT`).
     3. **Rodapé (Sinais & Ação):** Tags (máx. 3 visíveis + `+N`), indicador de potencial/tendência e ação de abrir detalhe/guardar.
2. **Tipografia e Ritmo:**
   - Definir escala tipográfica fluida (`clamp()`) com fonte de interface legível (ex.: `Inter` ou `Plus Jakarta Sans`) e fonte monoespaçada para códigos de idioma/scores/metadados (`JetBrains Mono` ou sistema `ui-monospace`).
   - Largura máxima de leitura confortável (`65ch`–`72ch` nos resumos de detalhe) e espaçamento baseado em múltiplos de `4px` (`--space-1` a `--space-12`).
3. **Sistema Semântico de Badges:**
   - **Categoria (`opportunityType`):** cor de fundo suave (tint 10–12%) + texto de alto contraste (nunca depender apenas da cor; incluir ícone ou rótulo textual curto).
     - `Site`: Azul cobalto
     - `YouTubeNiche`: Coral/Vermelho editorial
     - `WorkModel`: Verde esmeralda
     - `RisingField`: Âmbar/Ocre
     - `InternationalAdaptation`: Índigo/Violeta
   - **Idioma:** pill compacta em estilo `tag/mono` (ex.: `EN → PT`, `JA → PT`, `PT`).
   - **Tendência/Potencial:** barra ou pill discreta (`tabular-nums`, ex.: `8.4/10`).
4. **Acessibilidade e Responsividade:**
   - Contraste mínimo `4.5:1` para texto normal e `3:1` para elementos gráficos/bordas focadas.
   - Estados `:focus-visible` nítidos em todos os botões, filtros e cartões clicáveis.
   - Respeitar `prefers-reduced-motion: reduce` em transições e animações de skeletons.
   - Grelha CSS Grid responsiva: `grid-template-columns: repeat(auto-fill, minmax(min(100%, 320px), 1fr))` com `gap: var(--space-5)`.

## Formato esperado de entrada/saída e estrutura de código
Estrutura recomendada em `frontend/src/styles/`:
```text
frontend/src/styles/
├── _tokens.scss        # Cores, tipografia, raios, sombras, espaçamentos (light & dark)
├── _typography.scss    # Escala e classes utilitárias tipográficas
├── _surfaces.scss      # Cartões, badges, pills de idioma e skeletons
└── styles.scss         # Ponto de entrada global
```

Exemplo base de `_tokens.scss`:
```scss
:root {
  --color-bg: #f7f6f2;
  --color-surface: #ffffff;
  --color-surface-subtle: #efede7;
  --color-text-primary: #171717;
  --color-text-secondary: #525252;
  --color-border: #e2dfd7;
  --color-accent: #1d4ed8;

  --badge-site-bg: rgba(29, 78, 216, 0.10);
  --badge-site-fg: #1e40af;
  --badge-youtube-bg: rgba(220, 38, 38, 0.10);
  --badge-youtube-fg: #b91c1c;
  --badge-work-bg: rgba(5, 150, 105, 0.10);
  --badge-work-fg: #047857;
  --badge-rising-bg: rgba(217, 119, 6, 0.12);
  --badge-rising-fg: #b45309;
  --badge-intl-bg: rgba(109, 40, 217, 0.10);
  --badge-intl-fg: #6d28d9;

  --radius-sm: 6px;
  --radius-md: 12px;
  --radius-pill: 9999px;

  --space-2: 0.5rem;
  --space-3: 0.75rem;
  --space-4: 1rem;
  --space-5: 1.25rem;
  --space-6: 1.5rem;
}
```

## Critérios de verificação
- Todos os componentes de UI utilizam exclusivamente variáveis CSS definidas em `_tokens.scss`.
- Contraste validado em modo claro e escuro, navegação completa por teclado (`Tab` / `Enter` / `Esc`) e zero overflow horizontal em `360px`.
