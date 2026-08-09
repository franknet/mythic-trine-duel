# Mythic Trine Duel — Roadmap de Produção (MVP)

> Documento complementar ao GDD. Define a ordem de construção recomendada, priorizando validar a mecânica core antes de investir em conteúdo e arte final.

**Contexto de produção**: desenvolvedor solo, dedicação de meio período, abordagem "placeholder primeiro" (arte/dados de teste antes de arte final).

---

## Fase 0 — Setup

**Objetivo**: preparar a base técnica do projeto.

- Criar projeto Unity, estrutura de pastas (Scripts, Prefabs, ScriptableObjects, Scenes)
- Criar o `CardData` como ScriptableObject (nome, mitologia, raridade, 4 valores de borda, campo de arte)
- Criar 10-15 cartas de teste com valores variados (sem arte final — cores/números de placeholder), material suficiente para montar decks de teste

---

## Fase 1 — Core do jogo ⭐ (prioridade máxima)

**Objetivo**: um duelo jogável, mesmo visualmente simples, jogador vs bot.

- Tabuleiro 3x3 (grid lógico + visual básico)
- Colocar carta no tabuleiro (input touch)
- Regra Básica de captura (comparação de bordas)
- Regra Same (combo)
- Condição de fim de jogo + contagem de vencedor
- Bot simples (IA "burra": posição aleatória válida ou jogada que captura mais cartas — sem estratégia sofisticada)

**Marco importante**: neste ponto o coração do jogo já está validado. Jogar bastante contra o bot antes de seguir é o momento certo para descobrir se a mecânica é divertida, antes de investir tempo no restante.

---

## Fase 2 — Progressão básica

**Objetivo**: sistema de recompensa e persistência de dados do jogador.

- Tela pós-duelo (cartas capturadas, maior combo, XP/moedas ganhos, com breakdown)
- `PlayerData` (XP, moedas, coleção, decks salvos) — salvo localmente (PlayerPrefs ou JSON, sem servidor por enquanto)
- Fórmula de recompensa (base + bônus por tamanho de combo)

---

## Fase 3 — Menus e navegação

**Objetivo**: estrutura de telas do jogo, conectando tudo que já existe.

- Menu principal (Arcade / Treinamento / Shop / Deck)
- Deck: coleção completa + montagem de deck (3 slots salvos, 5 cartas cada, sem repetição)
- Treinamento: modo livre (reaproveita o duelo da Fase 1, contra bot fácil, sem consequência)
- Shop: lista de cartas (Normal/Raro) com preço, compra direta, atualização de saldo, cartas não adquiridas em silhueta bloqueada

---

## Fase 4 — Arcade (conteúdo)

**Objetivo**: implementar a progressão principal do jogo.

- Estrutura de dados de estágio (`StageData`): deck do oponente, tipo de estágio (normal/semi-deus/deus)
- Progressão sequencial (desbloqueio de estágio ao vencer o anterior)
- Implementar **apenas 1 sessão completa (10 estágios)** de 1 mitologia primeiro, incluindo semi-deus (estágio 9) e deus (estágio 10) com drop de carta
- Validar toda a estrutura de progressão/drop antes de replicar para as demais sessões e mitologias

---

## Fase 5 — Tutorial guiado

**Objetivo**: onboarding de novos jogadores.

Implementar as 5 lições planejadas no GDD, com cenários de tabuleiro pré-montados forçando cada conceito:
1. Como jogar uma carta no tabuleiro
2. Regra de captura Básica
3. Regra Same (combo)
4. Condição de vitória
5. Sistema de pontuação (explicação da tela pós-duelo)

---

## Fase 6 — Polimento e conteúdo

**Objetivo**: transformar o protótipo validado em produto apresentável.

- Substituir placeholders por arte final das cartas
- Expandir para as demais mitologias (arte + estágios)
- Completar os 50 estágios por mitologia (5 sessões × 10 estágios)
- Balancear: percentual de drop dos bosses, preços da Shop, valores das cartas

---

## Por que essa ordem

A Fase 1 é deliberadamente a maior prioridade — é o teste de "isso é divertido?" do jogo. Um erro comum em desenvolvimento solo é polir menus, arte e conteúdo antes de validar se a mecânica central funciona. Validar isso cedo evita retrabalho caro mais tarde — por exemplo, descobrir um problema de balanceamento nos valores das cartas somente depois de já ter 150 estágios de conteúdo prontos.

---

## Itens que dependem de fases futuras (fora do MVP)

- Sistema de Rank (usa o XP acumulado, mas função/desbloqueios ainda não definidos)
- Regra Plus (avaliar inclusão pós-MVP)
- Publicação nas lojas (Google Play / App Store)
- Possível expansão para desktop/Steam (mencionado como possibilidade futura, não MVP)

---

*Documento gerado a partir de sessão de brainstorm — referência de roadmap de produção.*
