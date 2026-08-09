# Mythic Trine Duel — Game Design Document (MVP)

> Documento de referência gerado a partir de sessão de brainstorm. Serve como base para o desenvolvimento do MVP, não como especificação final e imutável — ajuste conforme testes e feedback.

---

## 1. Visão Geral

- **Nome do jogo**: Mythic Trine Duel
- **Gênero**: Card battler tático (posicional), inspirado em *Triple Triad* (Final Fantasy) com sistemas de progressão inspirados em *Yu-Gi-Oh! Duel Links*
- **Tema visual**: principais mitologias do mundo (Grega, Nórdica, Egípcia, etc.), com deuses e semi-deuses como cartas de maior raridade
- **Plataforma**: Mobile (iOS/Android), engine Unity 3D (recomendado usar Canvas/UI 2D para as cartas e tabuleiro, mesmo em projeto Unity 3D, visando performance e velocidade de produção)
- **Modelo de progressão**: coleção de cartas via Shop (moeda in-game) e drops no modo Arcade

---

## 2. Estrutura de Menu

| Menu | Função |
|---|---|
| **Arcade** | Progressão principal: jogador avança por estágios de cada mitologia |
| **Treinamento** | Tutorial guiado + modo livre para testar decks |
| **Shop** | Compra direta de cartas Normais e Raras com moeda ganha em duelos |
| **Deck** | Visualização da coleção e montagem de decks salvos |

---

## 3. Mecânica Core (Tabuleiro)

- Tabuleiro **3x3** (9 espaços), baseado no Triple Triad
- Cada carta possui **4 valores** (Norte, Sul, Leste, Oeste)
- **Regra Básica**: ao jogar uma carta adjacente a uma carta do oponente, compara o valor da borda tocante — valor maior captura a carta adversária
- **Regra Same (combo)**: se 2+ lados tocantes têm valores iguais aos das cartas vizinhas correspondentes, todas capturam em cadeia. Esse é o sistema de "combo" do jogo, usado no cálculo de recompensas
- **Regra Plus**: fora do MVP. Pode ser adicionada futuramente como regra especial ativável (similar a eventos com regras variáveis do Duel Links)
- **Condição de vitória**: ao final do tabuleiro preenchido, vence quem tiver mais cartas sob seu controle

---

## 4. Decks

- Deck = **5 cartas** (mão inteira, sem sorteio adicional — estilo Triple Triad puro)
- **Sem repetição**: não é permitido ter duas cópias da mesma carta no mesmo deck
- Jogador pode salvar até **3 decks diferentes** (slots nomeáveis), com um marcado como deck ativo
- **Deck padrão inicial** (novos jogadores): 5 cartas de raridade Normal, sorteadas entre todas as mitologias disponíveis, com regra de balanceamento mínima (evitar deck com soma de valores muito baixa)

---

## 5. Sistema de Raridades

| Raridade | Fonte | Cópias no deck | Cor/moldura sugerida |
|---|---|---|---|
| **Normal** | Shop (compra direta) ou drop em estágios normais do Arcade | 1 (sem repetição) | Cinza/Bronze |
| **Raro** | Shop (compra direta) ou drop em estágios normais do Arcade | 1 (sem repetição) | Prata/Azul |
| **Épica** | Drop exclusivo — estágio de semi-deus (posição 9 de cada sessão) | 1 (sem repetição) | Roxo |
| **Única** | Drop exclusivo — estágio de deus/boss (posição 10 de cada sessão). Não disponível na Shop | 1 (sem repetição) | Dourado |

> Nota de balanceamento: cartas Épicas e Únicas devem ser mais fortes de forma contextual (combinações de valores mais eficientes), não necessariamente com números brutos muito acima do teto das cartas compráveis — evita quebra de balanceamento.

---

## 6. Modo Arcade

- Cada mitologia possui **50 estágios**, divididos em **5 sessões de 10 estágios**
- Estrutura de cada sessão:
  - Estágios 1–8: duelos normais, dificuldade crescente
  - Estágio 9: **Semi-deus** (mini-boss) — drop exclusivo de carta Épica
  - Estágio 10: **Deus** (boss principal da sessão) — drop exclusivo de carta Única
- **Drop de boss**: chance fixa (%) a cada tentativa vitoriosa, sem sistema de pity/garantia (farmable). Percentual exato definido na fase de balanceamento
- Estratégia de produção recomendada: implementar e validar completamente **1 mitologia** primeiro (fatia vertical), mantendo apenas um pequeno conjunto de cartas Normais das demais mitologias disponível desde o início (necessário para o deck padrão inicial multi-mitologia)

---

## 7. Progressão: XP e Moedas

Dois recursos paralelos, calculados a partir do mesmo evento (resultado da partida):

### XP (acumulativo)
- Nunca é gasto — alimenta um sistema de **Rank** (não implementado no MVP, mas o campo de dados já deve existir desde o início)
- Ganho por vitória (valor base) + bônus por maior combo (Same) da partida

### Moedas (gasto/reposição)
- Usadas na Shop
- Mesmo cálculo de ganho de XP (base + bônus por combo)

### Fórmula de recompensa (proposta)
```
CalculateMatchReward(cardsWon, maxComboSize, isWin) 
  → retorna { xpGained, coinsGained }
```

| Cartas capturadas em 1 jogada (combo) | Bônus |
|---|---|
| 1 (captura normal) | +0% |
| 2 (combo Same) | +20% |
| 3 | +40% |
| 4+ | +75% |

- Vitória "perfeita" (captura das 5 cartas do oponente): bônus fixo extra
- Derrota ainda concede XP/moedas reduzidos (ex: 30% do valor base), para não desmotivar o aprendizado

---

## 8. Shop

- Modelo: **compra direta** (jogador escolhe exatamente qual carta comprar, sem aleatoriedade)
- Disponível apenas: cartas **Normal** e **Raro**
- Cartas ainda não adquiridas aparecem como **silhueta bloqueada** (arte e atributos ocultos), mas com raridade e mitologia visíveis — mecânica de incentivo à coleção completa (efeito "Pokédex")
- Cartas Épicas e Únicas **não estão disponíveis** na Shop, apenas via drop no Arcade

---

## 9. Treinamento

### Tutorial guiado (obrigatório na primeira vez)
1. Como jogar uma carta no tabuleiro
2. Regra de captura Básica
3. Regra Same (combo) — cenário pré-montado que força o "aha moment"
4. Condição de vitória
5. Sistema de pontuação — explicação da tela pós-duelo (XP, moedas, bônus de combo)

### Modo livre (sempre disponível)
- Duelo contra bot fácil, sem custo/risco
- Serve como sandbox para testar decks montados antes de ir ao Arcade

### Tela pós-duelo (usada em Treinamento e Arcade)
Deve exibir:
- Cartas capturadas
- Maior combo da partida
- XP ganho (com breakdown: base + bônus)
- Moedas ganhas (com breakdown: base + bônus)

---

## 10. Estrutura de Dados (Unity) — recomendação inicial

- **CardData** (ScriptableObject): nome, mitologia, raridade, 4 valores de borda, arte. Campos reservados (não usados no MVP) para custo de invocação e efeitos, visando expansão futura de mecânicas
- **PlayerData**: XP total, moedas, coleção de cartas possuídas, decks salvos (até 3, com 5 IDs de carta cada), deck ativo
- **StageData**: ID do estágio, mitologia, tipo (normal/semi-deus/deus), deck do oponente, % de drop (se aplicável)

---

## 11. Itens em aberto / decisões futuras

- Percentual exato de drop de cartas de boss (definir na fase de balanceamento)
- Preços exatos das cartas na Shop (definir na fase de balanceamento)
- Regra Plus (avaliar se entra pós-MVP)
- Sistema de Rank (o que ele desbloqueia, quando é implementado)
- Deck máximo de cartas Épicas/Únicas por mitologia disponíveis no MVP inicial

---

*Documento gerado a partir de sessão de brainstorm — última atualização: definição do menu Deck com múltiplos slots.*
