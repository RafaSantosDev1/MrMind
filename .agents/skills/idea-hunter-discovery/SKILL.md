---
name: idea-hunter-discovery
description: >-
  Define o protocolo de pesquisa ativa para descobrir tendências, sites,
  nichos do YouTube, novas formas de trabalhar, áreas em ascensão e modelos
  internacionais adaptáveis. Devolve candidatos estruturados com fonte e
  contexto para o pipeline do idea-organizer-multilang.
---

# Idea Hunter Discovery

## Objetivo e quando ativar
Ativar esta skill quando agentes dedicados de descoberta executarem ciclos de pesquisa (agendados ou sob pedido) para encontrar novas oportunidades e tendências de mercado em cinco frentes:
1. **Sites & Produtos Digitais:** micro-SaaS, diretórios de nicho, ferramentas utilitárias e marketplaces emergentes.
2. **Nichos do YouTube:** formatos em crescimento, canais *faceless*, lacunas de conteúdo noutros idiomas ainda pouco exploradas em português/local.
3. **Formas de Trabalhar:** serviços produtizados (*productized services*), micro-agências, operações *async* e novos modelos de prestação de serviço.
4. **Áreas em Ascensão:** profissões, competências técnicas ou setores com procura crescente antes da saturação.
5. **Adaptações Internacionais:** conceitos comprovados nos EUA, Europa, Ásia ou América Latina que podem ser localizados para outros mercados.

## Responsabilidade única (e o que NÃO fazer)
**Escopo exclusivo:** prospeção de fontes públicas, recolha de sinais de tração/contexto, síntese de candidatos e envio estruturado para o pipeline de organização (`idea-organizer-multilang`).

**NÃO fazer:**
- **Não** publicar ideias diretamente no catálogo público como `Curated` (todo o output entra como candidato para `idea-organizer-multilang` e revisão humana/curatorial).
- **Não** alterar código de frontend Angular, backend .NET ou schema de base de dados.
- **Não** inventar estatísticas, receitas mensais, número de pesquisas ou URLs; se um dado não for observável na fonte, omitir ou marcar como desconhecido.
- **Não** contornar paywalls, CAPTCHAs, bloqueios anti-bot ou recolher dados pessoais privados.

## Regras técnicas e de qualidade
1. **Rastreabilidade Obrigatória:**
   - Cada candidato descoberto tem de incluir `sourceUrl` real e verificável, `discoveredAt` (UTC ISO-8601) e `originMarket` (país/idioma onde o conceito foi observado).
2. **Sinais de Valor (Anti-Ruído):**
   - Justificar **por que agora** (*why now*): que sinal concreto mostra interesse ou tração (ex.: crescimento de discussões, lançamento com tração, mudança regulatória/tecnológica, lacuna linguística evidente).
   - Evitar ideias genéricas saturadas ("criar um blog", "canal de curiosidades aleatórias") sem um ângulo diferenciador claro.
3. **Ângulo de Adaptação Internacional:**
   - Quando a ideia vier de outro país/idioma, explicar explicitamente o que precisa de adaptação local (idioma, pagamento, cultura, legislação ou público-alvo).
4. **Handoff Estrito para o Organizador:**
   - Enviar apenas candidatos validados no formato JSON abaixo para o endpoint/fila de ingestão de agentes, preservando o texto/resumo no idioma em que a fonte foi analisada ou em inglês/português para normalização pelo `idea-organizer-multilang`.

## Formato esperado de entrada/saída
**Entrada (Parâmetros da Missão de Pesquisa):**
```json
{
  "focusCategories": ["YouTubeNiche", "InternationalAdaptation"],
  "targetMarkets": ["US", "JP", "DE"],
  "adaptationTargetLanguage": "pt",
  "maxCandidates": 5,
  "excludedTopics": ["cripto-casino", "dropshipping-generico"]
}
```

**Saída obrigatória (Lista de Candidatos para `idea-organizer-multilang`):**
```json
{
  "agentId": "idea-hunter-discovery-v1",
  "runTimestamp": "2026-12-01T19:30:00Z",
  "candidates": [
    {
      "rawTitle": "Silent repair & restoration micro-documentaries for vintage electronics",
      "rawDescription": "Channels in Japan and US combining ASMR-style non-verbal restoration of retro audio gear with clean chapter breakdowns and parts lists in description.",
      "detectedLanguage": "en",
      "suggestedCategory": "YouTubeNiche",
      "originCountry": "JP",
      "sourceUrl": "https://example.com/observed-source",
      "sourceName": "YouTube / Trend Report",
      "tractionSignals": [
        "Alta retenção por ausência de barreira linguística",
        "Monetização dupla: AdSense + afiliação de ferramentas de bancada"
      ],
      "adaptationNotes": "Facilmente adaptável para mercado lusófono mantendo formato visual universal com legendas multilíngues."
    }
  ]
}
```

## Critérios de verificação
- 100% dos candidatos possuem `sourceUrl` válido, `suggestedCategory` dentro da taxonomia e `tractionSignals` não vazios.
- Nenhum candidato é marcado como publicado sem passar pelo `idea-organizer-multilang`.
