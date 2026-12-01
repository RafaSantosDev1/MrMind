---
name: idea-organizer-multilang
description: >-
  Normaliza, limpa, traduz/resume para o idioma base, deduplica e classifica
  ideias recebidas em qualquer idioma (de submissões humanas ou de agentes de
  pesquisa). Usa no pipeline de ingestão e curadoria estruturada antes da
  persistência final.
---

# Idea Organizer Multilang

## Objetivo e quando ativar
Ativar esta skill sempre que uma ideia bruta entrar na plataforma — quer venha de **submissão livre de um utilizador humano** (em qualquer idioma) quer venha como **candidato recolhido por um agente de pesquisa** (`idea-hunter-discovery`).

O seu papel é transformar texto livre ou semiestruturado numa **ficha normalizada, classificada, livre de ruído e verificada contra duplicados**, pronta para revisão/curadoria e armazenamento.

## Responsabilidade única (e o que NÃO fazer)
**Escopo exclusivo:** deteção de idioma, preservação do texto original, limpeza textual, tradução/resumo no idioma de trabalho, classificação taxonómica, extração de nicho/tags e deteção de duplicados ou semelhanças.

**NÃO fazer:**
- **Não** alterar código de frontend Angular, estilos CSS ou componentes de UI.
- **Não** criar endpoints HTTP, middleware ou configurações de servidor/CORS (delegar para `backend-dotnet-api`).
- **Não** escrever migrations SQL nem alterar tabelas diretamente (entregar JSON/DTO ao serviço que usa `database-management`).
- **Não** inventar factos, métricas de receita ou URLs inexistentes que não constem do texto original ou da fonte fornecida.
- **Não** descartar nem sobrescrever o texto original do utilizador: o texto original é preservado na íntegra.

## Regras técnicas e de qualidade
1. **Tratamento Multilíngue Rigoroso:**
   - Detetar automaticamente o idioma original (código ISO 639-1, ex.: `pt`, `en`, `es`, `fr`, `de`, `ja`, `ko`). Se o texto misturar idiomas, registar o idioma dominante.
   - Gerar `normalizedTitle` (máx. 120 caracteres, claro e acionável) e `normalizedSummary` (2 a 4 frases objetivas: o que é, para quem é, como gera valor) no idioma base configurado (por omissão `pt` ou `en`, definido no pedido).
   - Preservar termos técnicos consagrados quando a tradução literal reduzir clareza (ex.: *Micro-SaaS*, *Faceless Channel*, *Productized Service*).
2. **Limpeza e Remoção de Ruído:**
   - Remover saudações, emojis excessivos, links de tracking (`utm_*`, `fbclid`), formatação partida e repetições sem apagar a essência da ideia.
   - Sinalizar como `NeedsClarification` ou `Rejected` (com motivo explícito) se o texto for spam, incoerente ou demasiado vago para formar uma hipótese de oportunidade.
3. **Classificação Taxonómica Fechada:**
   Atribuir exatamente **uma** categoria principal (`opportunityType`):
   - `Site` — plataforma web, diretório, ferramenta SaaS, marketplace ou micro-site.
   - `YouTubeNiche` — canal temático, formato de vídeo, canal *faceless* ou série recorrente.
   - `WorkModel` — nova forma de trabalhar, serviço produtizado, micro-agência, modelo remoto/assíncrono ou monetização de competências.
   - `RisingField` — área profissional/tecnológica em ascensão ou profissão emergente.
   - `InternationalAdaptation` — modelo validado noutro país/mercado com oportunidade clara de adaptação local.
4. **Deduplicação e Semelhança:**
   - Comparar o conceito central (não apenas palavras exatas) contra candidatos/ideias existentes fornecidos no contexto.
   - Devolver estado de deduplicação (`Unique`, `SimilarToExisting`, `ExactDuplicate`) com `matchedIdeaId` e justificação curta quando houver sobreposição.
5. **Extração Estruturada:**
   - Extrair `niche` (1 principal), `subNiche` (opcional), `tags` (3 a 6 slugs em minúsculas sem acentos), `originCountry` (ISO 3166-1 alpha-2, se mencionado) e `initialPotentialScore` (0–10 baseado em clareza do problema, público e viabilidade — marcando sempre que é uma estimativa preliminar).

## Formato esperado de entrada/saída
**Entrada (JSON):**
```json
{
  "rawContent": "Idea en español o inglés sobre directorio de herramientas AI para dentistas...",
  "declaredLanguage": null,
  "workingLanguage": "pt",
  "sourceType": "Human",
  "referenceUrl": "https://example.com/ref?utm_source=x",
  "existingNeighbors": [
    { "id": "uuid-1", "title": "Diretório de IA para clínicas médicas", "summary": "..." }
  ]
}
```

**Saída obrigatória (JSON estrito):**
```json
{
  "originalLanguage": "es",
  "originalTitle": null,
  "originalContent": "Idea en español o inglés sobre directorio de herramientas AI para dentistas...",
  "workingLanguage": "pt",
  "normalizedTitle": "Diretório especializado de ferramentas de IA para clínicas dentárias",
  "normalizedSummary": "Plataforma curada que reúne software de IA focado em odontologia (triagem, agendamento e análise de imagem). Monetização possível via listagens patrocinadas e afiliação B2B.",
  "opportunityType": "Site",
  "niche": "HealthTech & Odontologia",
  "subNiche": "Diretórios B2B verticais",
  "tags": ["diretorio", "ia", "odontologia", "b2b", "saas"],
  "originCountry": null,
  "cleanReferenceUrl": "https://example.com/ref",
  "deduplication": {
    "status": "SimilarToExisting",
    "matchedIdeaId": "uuid-1",
    "similarityReason": "Partilha modelo de diretório de IA na saúde, mas foca nicho específico de odontologia."
  },
  "preliminaryScores": {
    "clarity": 8.0,
    "potential": 7.5
  },
  "recommendedStatus": "PendingReview",
  "qualityFlags": []
}
```
