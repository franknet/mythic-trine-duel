using System.Collections;
using System.Collections.Generic;
using MythicTrineDuel.AI;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using MythicTrineDuel.Localization;
using MythicTrineDuel.Managers;
using MythicTrineDuel.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.UI
{
    /// <summary>
    /// Apresentação do duelo: traduz toques em jogadas no <see cref="DuelEngine"/> e anima o
    /// que o engine devolve. Nenhuma regra de jogo vive aqui — a cena é a mesma para
    /// Treinamento, Arcade e Tutorial, mudando só o <see cref="DuelSetup"/>.
    /// </summary>
    public class DuelScreen : MonoBehaviour
    {
        [Header("Tabuleiro e mãos")]
        [SerializeField] private BoardCellView[] cells = new BoardCellView[BoardState.CellCount];
        [SerializeField] private RectTransform playerHandContainer;
        [SerializeField] private RectTransform opponentHandContainer;
        [SerializeField] private CardView cardViewPrefab;

        [Header("HUD")]
        [SerializeField] private TMP_Text turnLabel;
        [SerializeField] private TMP_Text playerScoreLabel;
        [SerializeField] private TMP_Text opponentScoreLabel;
        [SerializeField] private TMP_Text modeLabel;
        [SerializeField] private Button surrenderButton;
        [SerializeField] private Localization.LocalizedLabel surrenderLabel;

        [Header("Feedback")]
        [SerializeField] private CanvasGroup comboBanner;
        [SerializeField] private TMP_Text comboLabel;

        [Header("Pós-duelo")]
        [SerializeField] private DuelResultPanel resultPanel;

        [Header("Ritmo das animações")]
        [SerializeField] private float flipDuration = 0.28f;
        [SerializeField] private float flipStagger = 0.09f;
        [SerializeField] private float botThinkDelay = 0.65f;

        private readonly DuelEngine _engine = new DuelEngine();
        private readonly List<CardView> _playerHandViews = new List<CardView>();
        private readonly List<CardView> _opponentHandViews = new List<CardView>();
        private readonly Queue<PlacementEvent> _pendingAnimations = new Queue<PlacementEvent>();

        private DuelSetup _setup;
        private IBotAI _bot;
        private int _selectedHandIndex = -1;
        private bool _animating;
        private bool _duelFinished;

        public DuelEngine Engine => _engine;
        public DuelSetup Setup => _setup;
        public DuelResultPanel ResultPanel => resultPanel;

        /// <summary>Quando um diretor de tutorial assume, o fluxo normal de bot/recompensa é suspenso.</summary>
        public bool ExternallyDriven { get; set; }

        /// <summary>Restringe a jogada do tutorial a uma única casa. Null aceita qualquer casa vazia.</summary>
        public CellPos? RequiredCell { get; set; }

        /// <summary>Avisa o tutorial de que o jogador concluiu a jogada e a animação já terminou.</summary>
        public event System.Action OnPlayerMoveAnimated;

        private void Awake()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == null) continue;
                cells[i].Initialize(i / BoardState.Size, i % BoardState.Size);
                cells[i].OnClicked = OnCellClicked;
            }

            if (surrenderButton != null) surrenderButton.onClick.AddListener(OnSurrenderClicked);

            if (resultPanel != null)
            {
                resultPanel.OnRematchRequested += Rematch;
                resultPanel.OnContinueRequested += LeaveDuel;
            }

            _engine.OnCardPlaced += HandleCardPlaced;
            _engine.OnTurnChanged += HandleTurnChanged;
            _engine.OnDuelEnded += HandleDuelEnded;
        }

        private void OnDestroy()
        {
            _engine.OnCardPlaced -= HandleCardPlaced;
            _engine.OnTurnChanged -= HandleTurnChanged;
            _engine.OnDuelEnded -= HandleDuelEnded;
        }

        private void Start()
        {
            if (ExternallyDriven) return;

            _setup = DuelSetupHolder.Consume() ?? BuildFallbackSetup();
            StartDuel(_setup);
        }

        /// <summary>Abrir a cena Duel direto no Editor cai aqui: monta um treino com o deck ativo.</summary>
        private DuelSetup BuildFallbackSetup()
        {
            var setup = new DuelSetup { mode = DuelMode.Training };
            var player = PlayerDataManager.Instance;
            var config = GameConfig.Instance;
            if (player == null || config == null || config.cardDatabase == null) return setup;

            var deck = player.GetActiveDeckCards();
            if (deck != null)
            {
                for (int i = 0; i < deck.Count; i++) setup.playerCardIds.Add(deck[i].cardId);
            }

            var normals = config.cardDatabase.GetByRarity(Rarity.Normal);
            for (int i = 0; i < normals.Count && setup.opponentCardIds.Count < DeckSlot.DeckSize; i++)
            {
                if (!setup.playerCardIds.Contains(normals[i].cardId)) setup.opponentCardIds.Add(normals[i].cardId);
            }

            return setup;
        }

        public void StartDuel(DuelSetup setup)
        {
            _setup = setup ?? new DuelSetup();
            _duelFinished = false;
            _selectedHandIndex = -1;

            var config = GameConfig.Instance;
            var database = config != null ? config.cardDatabase : null;
            if (database == null)
            {
                Debug.LogError("Sem CardDatabase: o duelo não pode começar.");
                return;
            }

            var playerCards = database.Resolve(_setup.playerCardIds);
            var opponentCards = database.Resolve(_setup.opponentCardIds);

            if (playerCards.Count == 0 || opponentCards.Count == 0)
            {
                Debug.LogError("Deck inválido para o duelo (jogador ou oponente sem cartas).");
                return;
            }

            _bot = new SimpleBotAI(_setup.botDifficulty);

            if (modeLabel != null)
            {
                modeLabel.text = _setup.mode == DuelMode.Arcade && _setup.stageData != null
                    ? _setup.stageData.stageName
                    : Loc.T("duel.training");
            }

            if (resultPanel != null) resultPanel.Hide();
            if (surrenderLabel != null) surrenderLabel.Key = "duel.surrender";

            StopAllCoroutines();
            _animating = false;
            ClearBoardViews();

            _engine.Start(playerCards, opponentCards);
            RebuildHands();
            UpdateScore();
            KickOffOpponentTurnIfNeeded();
        }

        /// <summary>
        /// Quem começa é sorteado. Se o sorteio der a iniciativa ao oponente, ninguém jogou
        /// ainda e a fila de animação — que normalmente encadeia o turno do bot — nunca roda.
        /// Sem este empurrão o duelo trava antes da primeira jogada: o jogador não pode tocar
        /// em nada porque não é o turno dele, e o bot nunca é chamado.
        /// </summary>
        private void KickOffOpponentTurnIfNeeded()
        {
            if (ExternallyDriven || _duelFinished) return;
            if (_engine.Phase != DuelPhase.InProgress || _engine.CurrentTurn != Owner.Opponent) return;

            StartCoroutine(PlayBotTurn());
        }

        /// <summary>
        /// Inicia um cenário com o tabuleiro já montado — é assim que cada lição do tutorial
        /// coloca o jogador exatamente na situação que quer ensinar.
        /// </summary>
        public void StartScenario(IList<CardData> playerCards, IList<CardData> opponentCards,
            IList<PreplacedCard> preplaced)
        {
            _setup = new DuelSetup { mode = DuelMode.Tutorial };
            _duelFinished = false;
            _selectedHandIndex = -1;
            _bot = new SimpleBotAI(0);

            if (resultPanel != null) resultPanel.Hide();
            if (modeLabel != null) modeLabel.text = Loc.T("tutorial.title");
            if (surrenderLabel != null) surrenderLabel.Key = "tutorial.exit";

            StopAllCoroutines();
            _animating = false;
            ClearBoardViews();

            // O engine semeia o tabuleiro; aqui só desenhamos o que ele montou.
            _engine.Start(playerCards, opponentCards, Owner.Player, rng: null, preplaced: preplaced);

            for (int r = 0; r < BoardState.Size; r++)
            {
                for (int c = 0; c < BoardState.Size; c++)
                {
                    var cell = _engine.Board.Get(r, c);
                    if (!cell.IsEmpty) SpawnCardOnCell(new CellPos(r, c), cell.Card, cell.Owner);
                }
            }

            RebuildHands();
            UpdateScore();
        }

        private CardView SpawnCardOnCell(CellPos pos, CardData card, Owner owner)
        {
            var cell = GetCell(pos);
            if (cell == null || cardViewPrefab == null) return null;

            var view = Instantiate(cardViewPrefab, cell.CardAnchor);
            view.Bind(card, owner);
            view.SetInteractable(true);
            cell.AttachCard(view);
            cell.SetHighlighted(false);
            return view;
        }

        // ------------------------------------------------------------------ mãos

        private void RebuildHands()
        {
            BuildHand(_engine.PlayerHand, _playerHandViews, playerHandContainer, Owner.Player, true);
            BuildHand(_engine.OpponentHand, _opponentHandViews, opponentHandContainer, Owner.Opponent, false);
            RefreshHandSelection();
        }

        private void BuildHand(IReadOnlyList<CardData> hand, List<CardView> views,
            RectTransform container, Owner owner, bool interactable)
        {
            if (container == null || cardViewPrefab == null) return;

            // Reaproveita as views: a mão é reconstruída a cada jogada, e destruir/recriar
            // dez cartas por turno suja o canvas inteiro sem necessidade.
            ViewList.Rebuild(views, cardViewPrefab, container, hand, (view, card) =>
            {
                view.Bind(card, owner);
                view.SetInteractable(interactable);
                view.OnClicked = interactable ? (System.Action<CardView>)OnHandCardClicked : null;
            });
        }

        private void OnHandCardClicked(CardView view)
        {
            if (_animating || _duelFinished) return;
            if (!_engine.CanPlay(Owner.Player)) return;

            int index = _playerHandViews.IndexOf(view);
            if (index < 0) return;

            _selectedHandIndex = _selectedHandIndex == index ? -1 : index;
            RefreshHandSelection();
        }

        private void RefreshHandSelection()
        {
            for (int i = 0; i < _playerHandViews.Count; i++)
            {
                if (_playerHandViews[i] != null) _playerHandViews[i].SetSelected(i == _selectedHandIndex);
            }

            bool hasSelection = _selectedHandIndex >= 0;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == null) continue;
                var pos = cells[i].Pos;
                bool playable = hasSelection && _engine.Board.IsEmpty(pos.Row, pos.Col) && IsCellAllowed(pos);
                cells[i].SetHighlighted(playable);
            }

            if (turnLabel != null && _engine.Phase == DuelPhase.InProgress && _engine.CurrentTurn == Owner.Player)
            {
                turnLabel.text = hasSelection ? Loc.T("duel.selectcell") : Loc.T("duel.selectcard");
            }
        }

        // ------------------------------------------------------------------ jogadas

        private void OnCellClicked(BoardCellView cell)
        {
            if (_animating || _duelFinished || cell == null) return;
            if (!_engine.CanPlay(Owner.Player) || _selectedHandIndex < 0) return;

            // Durante o tutorial só a casa da lição aceita a jogada.
            if (!IsCellAllowed(cell.Pos)) return;

            int handIndex = _selectedHandIndex;
            _selectedHandIndex = -1;

            if (!_engine.TryPlaceCard(Owner.Player, handIndex, cell.Pos.Row, cell.Pos.Col))
            {
                _selectedHandIndex = handIndex; // jogada recusada: devolve a seleção ao jogador
                RefreshHandSelection();
            }
        }

        private bool IsCellAllowed(CellPos pos)
        {
            if (!RequiredCell.HasValue) return true;
            var required = RequiredCell.Value;
            return pos.Row == required.Row && pos.Col == required.Col;
        }

        private void HandleCardPlaced(PlacementEvent placement)
        {
            _pendingAnimations.Enqueue(placement);
            if (!_animating) StartCoroutine(ProcessAnimationQueue());
        }

        private IEnumerator ProcessAnimationQueue()
        {
            _animating = true;
            bool playerMoved = false;

            while (_pendingAnimations.Count > 0)
            {
                var placement = _pendingAnimations.Dequeue();
                if (placement.Owner == Owner.Player) playerMoved = true;
                yield return AnimatePlacement(placement);
            }

            _animating = false;
            RebuildHands();
            UpdateScore();

            if (ExternallyDriven)
            {
                if (playerMoved) OnPlayerMoveAnimated?.Invoke();
                yield break;
            }

            if (_duelFinished)
            {
                ShowResult();
            }
            else if (_engine.CurrentTurn == Owner.Opponent)
            {
                StartCoroutine(PlayBotTurn());
            }
        }

        private IEnumerator AnimatePlacement(PlacementEvent placement)
        {
            var view = SpawnCardOnCell(placement.Pos, placement.Card, placement.Owner);
            if (view != null) yield return UIAnim.Pop(view.transform, 0.18f);

            var flips = placement.Captures.Flips;
            if (flips != null && flips.Count > 0)
            {
                if (placement.Captures.ComboSize >= 2) yield return ShowComboBanner(placement.Captures);

                for (int i = 0; i < flips.Count; i++)
                {
                    var flippedCell = GetCell(flips[i]);
                    if (flippedCell == null || flippedCell.CurrentCard == null) continue;

                    var cardView = flippedCell.CurrentCard;
                    StartCoroutine(UIAnim.Flip(cardView.transform, flipDuration,
                        () => cardView.SetOwner(placement.Owner)));

                    yield return new WaitForSeconds(flipStagger);
                }

                yield return new WaitForSeconds(flipDuration);
            }
        }

        private IEnumerator ShowComboBanner(CaptureResult captures)
        {
            if (comboBanner == null) yield break;

            if (comboLabel != null)
            {
                comboLabel.text = captures.TriggeredSame
                    ? $"{Loc.T("duel.same")}  {Loc.T("duel.combo", captures.ComboSize)}"
                    : Loc.T("duel.combo", captures.ComboSize);
            }

            yield return UIAnim.FadeCanvas(comboBanner, 0f, 1f, 0.12f);
            StartCoroutine(UIAnim.Pop(comboBanner.transform, 0.25f, 1.2f));
            yield return new WaitForSeconds(0.55f);
            yield return UIAnim.FadeCanvas(comboBanner, 1f, 0f, 0.2f);
        }

        private IEnumerator PlayBotTurn()
        {
            yield return new WaitForSeconds(botThinkDelay);

            if (_duelFinished || _engine.CurrentTurn != Owner.Opponent) yield break;

            var move = _bot.ChooseMove(_engine.Board, _engine.OpponentHand, Owner.Opponent);
            if (!move.IsValid)
            {
                Debug.LogWarning("O bot não encontrou jogada válida.");
                yield break;
            }

            _engine.TryPlaceCard(Owner.Opponent, move.HandIndex, move.Row, move.Col);
        }

        // ------------------------------------------------------------------ fim de duelo

        private void HandleTurnChanged(Owner owner)
        {
            if (turnLabel == null) return;
            turnLabel.text = owner == Owner.Player ? Loc.T("duel.yourturn") : Loc.T("duel.opponentturn");
        }

        private void HandleDuelEnded(DuelResult result)
        {
            _duelFinished = true;
            _selectedHandIndex = -1;

            // Se ainda há animação rodando, a fila mostra o resultado ao terminar.
            if (!_animating) ShowResult();
        }

        private void ShowResult()
        {
            if (ExternallyDriven || resultPanel == null || _engine.Result == null) return;

            // Aplicar o resultado é economia, não apresentação: a UI só pede e exibe o relatório.
            var outcome = DuelOutcomeApplier.Apply(_setup, _engine.Result);
            resultPanel.Show(outcome);
        }

        private void OnSurrenderClicked()
        {
            if (_duelFinished) return;

            // No tutorial não há duelo a abandonar, e desistir encerraria a lição sem abrir
            // nenhuma tela — tabuleiro travado, sem saída. Ali o botão é a porta de saída.
            if (ExternallyDriven)
            {
                SceneRouter.GoTraining();
                return;
            }

            _engine.Surrender();
        }

        /// <summary>Para onde o botão "continuar" leva depende de onde o duelo começou.</summary>
        private void LeaveDuel()
        {
            if (_setup != null && _setup.mode == DuelMode.Arcade) SceneRouter.GoArcade();
            else SceneRouter.GoTraining();
        }

        // ------------------------------------------------------------------ utilidades

        private void UpdateScore()
        {
            if (playerScoreLabel != null) playerScoreLabel.text = _engine.GetScore(Owner.Player).ToString();
            if (opponentScoreLabel != null) opponentScoreLabel.text = _engine.GetScore(Owner.Opponent).ToString();
        }

        private BoardCellView GetCell(CellPos pos)
        {
            int index = pos.Row * BoardState.Size + pos.Col;
            return index >= 0 && index < cells.Length ? cells[index] : null;
        }

        private void ClearBoardViews()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != null) cells[i].Clear();
            }
            _pendingAnimations.Clear();
        }

        /// <summary>Reinicia o mesmo confronto — botão "jogar de novo" da tela pós-duelo.</summary>
        public void Rematch()
        {
            if (resultPanel != null) resultPanel.Hide();
            StartDuel(_setup);
        }

#if UNITY_EDITOR
        public void EditorWire(BoardCellView[] boardCells, RectTransform playerHand, RectTransform opponentHand,
            CardView prefab, TMP_Text turn, TMP_Text playerScore, TMP_Text opponentScore, TMP_Text mode,
            Button surrender, Localization.LocalizedLabel surrenderText, CanvasGroup banner,
            TMP_Text bannerLabel, DuelResultPanel panel)
        {
            surrenderLabel = surrenderText;
            cells = boardCells;
            playerHandContainer = playerHand;
            opponentHandContainer = opponentHand;
            cardViewPrefab = prefab;
            turnLabel = turn;
            playerScoreLabel = playerScore;
            opponentScoreLabel = opponentScore;
            modeLabel = mode;
            surrenderButton = surrender;
            comboBanner = banner;
            comboLabel = bannerLabel;
            resultPanel = panel;
        }
#endif
    }
}
