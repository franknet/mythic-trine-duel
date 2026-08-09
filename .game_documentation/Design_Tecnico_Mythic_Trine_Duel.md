# Mythic Trine Duel — Documento de Design Técnico (TDD)

> Documento complementar ao GDD e ao Roadmap de Produção. Define a arquitetura técnica recomendada em Unity para o MVP. Estrutura pensada para um desenvolvedor solo com experiência básica/intermediária em Unity — prioriza simplicidade e manutenibilidade sobre arquiteturas complexas (sem necessidade de DI containers, ECS, ou frameworks externos no MVP).

---

## 1. Decisões Técnicas Gerais

| Decisão | Escolha | Motivo |
|---|---|---|
| Engine | Unity 3D | Já definido pelo projeto |
| Renderização das cartas/tabuleiro | UI 2D (Canvas + RectTransform) mesmo em projeto 3D | Mais rápido de produzir, mais leve no mobile, evita necessidade de modelagem 3D |
| Persistência (MVP) | JSON local (via `Application.persistentDataPath`) | Simples, sem necessidade de servidor/backend no MVP |
| Dados de carta/estágio | ScriptableObject | Editável no Inspector, sem precisar reescrever código para balancear |
| Arquitetura geral | Manager-based (Singletons leves) + eventos (C# `Action`/`UnityEvent`) | Simples de entender e debugar para dev solo, evita overengineering |
| Input | Unity Input System (novo) ou Input padrão (legado) — usar touch/mouse unificado | Facilita testar no editor antes de buildar pro celular |

---

## 2. Estrutura de Pastas do Projeto

```
Assets/
├── Art/
│   ├── Cards/               (artes finais das cartas, por mitologia)
│   ├── UI/
│   └── Placeholders/        (assets de teste, Fase 0-5)
├── Prefabs/
│   ├── Cards/
│   ├── Board/
│   └── UI/
├── ScriptableObjects/
│   ├── Cards/                (instâncias de CardData)
│   └── Stages/                (instâncias de StageData)
├── Scripts/
│   ├── Core/                  (regras de captura, tabuleiro, GameState)
│   ├── Data/                  (CardData, StageData, PlayerData, classes de dados)
│   ├── Managers/               (GameManager, PlayerDataManager, ShopManager, etc.)
│   ├── UI/                     (scripts de tela/menu)
│   ├── AI/                     (lógica do bot)
│   └── Utils/
├── Scenes/
│   ├── MainMenu
│   ├── Duel                    (usada por Treinamento e Arcade, parametrizada)
│   ├── Shop
│   └── Deck
└── Resources/                   (se necessário carregar ScriptableObjects dinamicamente)
```

---

## 3. Modelos de Dados

### 3.1 `CardData` (ScriptableObject)

```csharp
[CreateAssetMenu(fileName = "NewCard", menuName = "MythicTrineDuel/Card")]
public class CardData : ScriptableObject
{
    public string cardId;          // identificador único, ex: "greek_zeus"
    public string cardName;
    public Mythology mythology;    // enum: Greek, Norse, Egyptian, etc.
    public Rarity rarity;          // enum: Normal, Rare, Epic, Unique
    public Sprite artwork;

    [Header("Board Values (N, S, E, W)")]
    public int north;
    public int south;
    public int east;
    public int west;

    // Campos reservados para expansão futura (não usados no MVP)
    [Header("Reservado para expansão futura")]
    public int summonCost;         // não usado no MVP
    public string effectDescription; // não usado no MVP
}

public enum Rarity { Normal, Rare, Epic, Unique }
public enum Mythology { Greek, Norse, Egyptian /* expandir conforme necessário */ }
```

### 3.2 `StageData` (ScriptableObject)

```csharp
[CreateAssetMenu(fileName = "NewStage", menuName = "MythicTrineDuel/Stage")]
public class StageData : ScriptableObject
{
    public string stageId;
    public Mythology mythology;
    public int sessionNumber;      // 1-5
    public int stageNumberInSession; // 1-10
    public StageType stageType;    // Normal, SemiGod, God

    public List<string> opponentDeckCardIds; // 5 cardIds
    public CardData dropCard;      // carta exclusiva (Épica/Única), null se estágio normal
    public float dropChancePercent; // usado apenas se stageType != Normal
}

public enum StageType { Normal, SemiGod, God }
```

### 3.3 `PlayerData` (classe serializável, não ScriptableObject — é save data)

```csharp
[System.Serializable]
public class PlayerData
{
    public int totalXP;
    public int coins;

    public List<string> ownedCardIds = new List<string>();
    public List<DeckSlot> savedDecks = new List<DeckSlot>(); // até 3
    public int activeDeckIndex;

    public List<string> unlockedStageIds = new List<string>();
    public bool tutorialCompleted;
}

[System.Serializable]
public class DeckSlot
{
    public string deckName;
    public List<string> cardIds = new List<string>(); // exatamente 5, sem repetição
}
```

---

## 4. Sistemas Principais

### 4.1 `BoardManager` (Core)
Responsável pela lógica do tabuleiro 3x3.

- `BoardCell[3,3]` — estado de cada célula (vazia ou referência à carta + dono)
- `PlaceCard(CardData card, int row, int col, Player owner)` — coloca carta, dispara verificação de captura
- `CheckCapture(int row, int col)` — implementa Regra Básica (comparação direta) e Regra Same (cadeia)
- `IsBoardFull()` — condição de fim de jogo
- `GetWinner()` — conta cartas por dono ao final

### 4.2 `DuelManager` (Core)
Orquestra uma partida do início ao fim, usado tanto no Treinamento quanto no Arcade.

- Recebe: deck do jogador, deck do oponente (ou `StageData`, se for Arcade)
- Controla turnos (jogador vs bot ou jogador vs jogador, se for adicionado depois)
- No fim da partida, calcula resultado e dispara evento `OnDuelEnded(DuelResult result)`

```csharp
public class DuelResult
{
    public bool playerWon;
    public int cardsWon;
    public int maxComboSize;
    public bool wasPerfectWin;
}
```

### 4.3 `RewardCalculator` (Core)
Função pura, sem estado — facilita testes.

```csharp
public static class RewardCalculator
{
    public static (int xp, int coins) CalculateReward(DuelResult result)
    {
        int baseXP = result.playerWon ? 50 : 15;
        int baseCoins = result.playerWon ? 20 : 6;

        float comboBonus = GetComboBonusMultiplier(result.maxComboSize);
        float perfectBonus = result.wasPerfectWin ? 0.5f : 0f;

        int totalXP = Mathf.RoundToInt(baseXP * (1 + comboBonus + perfectBonus));
        int totalCoins = Mathf.RoundToInt(baseCoins * (1 + comboBonus + perfectBonus));

        return (totalXP, totalCoins);
    }

    private static float GetComboBonusMultiplier(int comboSize)
    {
        // valores de referência, ajustar na fase de balanceamento
        if (comboSize >= 4) return 0.75f;
        if (comboSize == 3) return 0.40f;
        if (comboSize == 2) return 0.20f;
        return 0f;
    }
}
```

### 4.4 `SimpleBotAI` (AI)
IA básica para o MVP — sem necessidade de árvore de decisão complexa.

- Avalia todas as jogadas válidas disponíveis (carta da mão × célula vazia)
- Escolhe a jogada que captura o maior número de cartas naquele turno
- Em empate, escolhe aleatoriamente entre as melhores opções
- Pode evoluir depois (por estágio/dificuldade) sem alterar a interface pública

### 4.5 `PlayerDataManager` (Manager, Singleton)
- Carrega/salva `PlayerData` em JSON (`Application.persistentDataPath`)
- Métodos: `AddCoins()`, `AddXP()`, `AddCardToCollection()`, `SaveDeck()`, `SetActiveDeck()`
- Único ponto de acesso aos dados do jogador — evita múltiplos scripts lendo/escrevendo o save diretamente

### 4.6 `ShopManager` (Manager)
- Lista cartas Normal/Raro disponíveis (via ScriptableObjects carregados)
- `PurchaseCard(CardData card)` — valida saldo, desconta moeda, chama `PlayerDataManager.AddCardToCollection()`
- Determina quais cartas mostrar bloqueadas (silhueta) vs desbloqueadas, comparando com `PlayerData.ownedCardIds`

### 4.7 `ArcadeProgressManager` (Manager)
- Controla quais estágios estão desbloqueados (`PlayerData.unlockedStageIds`)
- Ao vencer um estágio, desbloqueia o próximo e, se for estágio Épico/Único, roda o cálculo de drop (`dropChancePercent`)

---

## 5. Fluxo de Cena Único para Duelo

Para evitar duplicar lógica entre Treinamento e Arcade, recomenda-se **uma única cena `Duel`**, parametrizada por dados passados antes de carregar:

```csharp
public class DuelSetup
{
    public DeckSlot playerDeck;
    public List<string> opponentCardIds;
    public bool isTrainingMode;   // true = sem recompensa real / sem consequência
    public StageData stageData;   // null se for Treinamento
}
```

Um `DuelSetupHolder` estático (ou singleton simples) guarda esses dados entre a troca de cena — evita passar dados via `PlayerPrefs` ou singleton complexo.

---

## 6. Convenções de Código

- **Nomenclatura**: PascalCase para classes/métodos públicos, camelCase para variáveis privadas/campos serializados
- **Eventos**: usar `System.Action` para comunicação entre managers (ex: `OnDuelEnded`, `OnCardPurchased`), evitando referências diretas/acopladas entre scripts de UI e lógica de jogo
- **ScriptableObjects como dados, não lógica**: `CardData`/`StageData` armazenam apenas dados; regras de captura e cálculo de recompensa ficam em classes separadas (`BoardManager`, `RewardCalculator`) — facilita testes e balanceamento sem duplicar lógica
- **Evitar `FindObjectOfType` em runtime crítico**: usar referências diretas ou um Service Locator simples para os Managers principais

---

## 7. O que fica fora do escopo técnico do MVP (não implementar ainda)

- Backend/servidor (autenticação, sincronização de save entre dispositivos)
- Sistema de Rank funcional (usar XP acumulado só como número por enquanto)
- Regra Plus
- Multiplayer/PvP
- Sistema de efeitos de carta (`summonCost`/`effectDescription` já reservados no `CardData`, mas sem lógica associada)
- Compras com dinheiro real / IAP

---

*Documento gerado a partir de sessão de brainstorm — referência de arquitetura técnica para o MVP.*
