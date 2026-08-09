# Mythic Trine Duel

Card battler tático 3x3 inspirado em Triple Triad, com progressão estilo Duel Links.
Unity `6000.4.7f1`, alvo mobile (Android + iOS), UI 2D em Canvas.

A especificação vive em [`.game_documentation/`](.game_documentation/) — GDD, documento técnico e roadmap de produção.
Este MVP cobre as **Fases 0 a 5** do roadmap.

---

## Como rodar

Abra o projeto no Unity e carregue a cena **`Assets/Scenes/Boot.unity`**. Ela cria os managers
persistentes e segue para o menu principal — ou direto para o tutorial, se for a primeira vez.

Qualquer outra cena também pode ser aberta direto para teste: `GameBootstrap` roda por
`RuntimeInitializeOnLoadMethod` antes da primeira cena, então os managers sempre existem.

---

## Arquitetura

Manager-based com singletons leves e eventos `System.Action`, conforme o documento técnico.
A regra de ouro é que **as regras do jogo não conhecem a UI**:

```
Scripts/Core/     regras puras, sem MonoBehaviour → testáveis sem cena
Scripts/UI/       apresentação; traduz toque em jogada e anima o que o Core devolve
Scripts/Managers/ estado persistente (save, loja, progressão do Arcade)
```

| Classe | Responsabilidade |
|---|---|
| `Core/BoardState` | Grid 3x3 puro |
| `Core/CaptureResolver` | Regra Básica, Regra Same e cadeia de combo |
| `Core/DuelEngine` | Máquina de estados do duelo (turnos, mãos, fim de jogo) |
| `Core/RewardCalculator` | Fórmula de XP e moedas (função pura) |
| `AI/SimpleBotAI` | Escolhe a jogada de maior captura; 3 níveis de dificuldade |
| `Managers/PlayerDataManager` | Único ponto de acesso ao save |
| `Managers/ShopManager` | Compra direta de cartas Normal/Rara |
| `Managers/ArcadeProgressManager` | Desbloqueio sequencial e rolagem de drop dos bosses |
| `Managers/DuelOutcomeApplier` | Credita XP, moedas e drops ao fim do duelo e devolve o relatório para a UI |
| `Managers/GameBootstrap` | Cria os managers antes da primeira cena (`RuntimeInitializeOnLoadMethod`) |
| `Managers/BootSequence` | Só na cena Boot: escolhe entre tutorial e menu principal |

> `GameBootstrap` cuida **apenas** dos managers e `BootSequence` **apenas** da navegação, de
> propósito. Juntar os dois trava o jogo no Boot: a instância criada automaticamente nasce antes
> da cena e vence a disputa do singleton, destruindo a da cena — que era a que navegava.

`GameConfig` (em `Assets/Resources/`) é o único ponto de carga de dados em runtime: agrega os
catálogos de cartas e estágios, a tabela de localização e **todos os números de balanceamento**
(preços, recompensas, bônus de combo). Balancear o jogo é editar esse asset — não o código.

### Regeneração do projeto

Arte de placeholder, cartas, estágios, tutorial, prefabs e cenas são **gerados por script**:

```
Menu do Editor → Mythic Trine Duel → Regenerar Projeto Completo
```

Os assets gerados são assets Unity de verdade, editáveis no Inspector. Regerar preserva a arte
final atribuída às cartas e os valores de balanceamento já ajustados no `GameConfig`.

---

## Decisões de regra que a documentação deixou em aberto

1. **10 cartas em 9 casas** — regra clássica do Triple Triad: quem começa joga 5 cartas, quem
   joga em segundo joga 4 e a carta que sobra na mão conta como controlada. Placar sobre 10,
   vitória com 6+, empate possível em 5–5.
2. **Ordem de resolução** — Regra Same primeiro; cada carta virada pelo Same encadeia a Regra
   Básica nos próprios vizinhos (o "Combo"); só então a Regra Básica da carta jogada. Capturas
   por Regra Básica **não** iniciam cadeia.
3. **Empate** — paga recompensa de derrota e não desbloqueia o próximo estágio.
4. **Escala de valores** — 1 a 10, com 10 exibido como "A". Épicas e Únicas ganham por
   distribuição assimétrica, não por números brutos acima do teto das compráveis.
5. **Input** — toque para selecionar a carta, toque para escolher a casa.
6. **Loja sem silhueta** — o GDD §8 pede que cartas não adquiridas apareçam em silhueta, com
   arte e atributos ocultos. Por decisão de produto isso foi trocado: na loja tudo fica
   visível e a carta não adquirida apenas aparece **mais escura**, para o jogador conseguir
   avaliar o que vale a pena comprar. Tocar numa carta abre a visualização em tela cheia.
   A silhueta continua em uso no **Arcade**, na prévia do drop de boss — ali a carta é de
   fato desconhecida, e esconder mantém o incentivo.

---

## Conteúdo do MVP

- **40 cartas**: 20 Gregas (10 Normais, 6 Raras, 2 Épicas, 2 Únicas), 10 Nórdicas, 10 Egípcias
- **10 estágios**: Sessão 1 da mitologia Grega, com semi-deus (drop Épico, 25%) e deus (drop Único, 12%)
- **6 lições de tutorial**, incluindo o cenário que força um combo de 3 pela Regra Same e uma
  demonstração da carta de chefe — o GDD §9 prevê 5 lições; a 6ª foi acrescentada porque a
  mecânica de drop só apareceria naturalmente no estágio 9 do Arcade
- **UI em PT-BR** com todo texto na `LocalizationTable` — traduzir é duplicar a tabela

Para escalar conteúdo (Fase 6), `StageGenerator.GenerateSession()` já aceita outra mitologia,
outro número de sessão e outro par de cartas de drop.

---

## Testes

**71 testes EditMode** — regras de captura, fórmula de recompensa, fluxo do duelo, validação
de deck, persistência do save e o bot.

**20 testes PlayMode** — o jogo rodando de verdade: saída da tela de carregamento, criação e
sobrevivência dos managers, início e revanche de duelo (incluindo o caso em que o oponente
ganha o sorteio de iniciativa), desistência sem recompensa, seção de drop da tela pós-duelo,
o catálogo da loja com visualização em tela cheia, e os dois gestos da tela de Deck
(toque curto monta o deck, toque longo abre o detalhe).

Esta suíte existe porque quatro bugs chegaram ao aparelho passando limpos pelo EditMode: todos
eram de *fluxo em execução* — ordem de inicialização, sorteio de turno, transição de tela —
e nenhum é visível para teste de lógica pura.

```bash
UNITY="/Applications/Unity/Hub/Editor/6000.4.7f1/Unity.app/Contents/MacOS/Unity"

"$UNITY" -runTests -batchmode -projectPath . -testPlatform EditMode \
  -testResults Logs/editmode-results.xml -logFile -

"$UNITY" -runTests -batchmode -projectPath . -testPlatform PlayMode \
  -testResults Logs/playmode-results.xml -logFile -
```

> Rode os dois antes de gerar um build — o EditMode sozinho não cobre inicialização.

---

## Builds

O Editor do Unity precisa estar **fechado** (batchmode exige o lock exclusivo do projeto).

```bash
# APK para instalar direto no aparelho
"$UNITY" -quit -batchmode -nographics -projectPath . \
  -executeMethod MythicTrineDuel.EditorTools.BuildRunner.BuildAndroid -logFile -

# AAB para a Google Play
"$UNITY" -quit -batchmode -nographics -projectPath . \
  -executeMethod MythicTrineDuel.EditorTools.BuildRunner.BuildAndroidBundle -logFile -

# Projeto Xcode do iOS
"$UNITY" -quit -batchmode -nographics -projectPath . \
  -executeMethod MythicTrineDuel.EditorTools.BuildRunner.BuildIOS -logFile -
```

A saída vai para `Builds/`. Os mesmos comandos existem no menu **Mythic Trine Duel → Build**.

### Configuração de plataforma

| | Android | iOS |
|---|---|---|
| Bundle ID | `com.mythictrine.duel` | `com.mythictrine.duel` |
| Backend | IL2CPP, ARM64 | IL2CPP |
| Mínimo | API 26 | iOS 13 |
| Gráficos | Vulkan → OpenGLES3 | Metal |
| Orientação | Retrato travado | Retrato travado |

**iOS:** o projeto Xcode é gerado sem assinatura. Para gerar o `.ipa` é preciso preencher o
Apple Developer Team ID em *Player Settings → iOS → Identification*.

**Android — publicação:** o build atual usa a keystore de debug. Para publicar na Play Store,
crie uma keystore de release em *Player Settings → Publishing Settings*.

---

## Fora do escopo deste MVP

Backend/sincronização de save, sistema de Rank funcional, Regra Plus, PvP, efeitos de carta,
compras com dinheiro real, arte final, e as sessões 2–5 do Arcade.
