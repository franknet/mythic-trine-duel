using System;
using System.Collections.Generic;
using MythicTrineDuel.Data;

namespace MythicTrineDuel.Core
{
    public enum DuelPhase
    {
        NotStarted,
        InProgress,
        Finished
    }

    /// <summary>Uma jogada resolvida — a UI reproduz isto como animação.</summary>
    public readonly struct PlacementEvent
    {
        public readonly Owner Owner;
        public readonly CardData Card;
        public readonly CellPos Pos;
        public readonly CaptureResult Captures;

        public PlacementEvent(Owner owner, CardData card, CellPos pos, CaptureResult captures)
        {
            Owner = owner;
            Card = card;
            Pos = pos;
            Captures = captures;
        }
    }

    /// <summary>
    /// Máquina de estados de um duelo, sem qualquer dependência de Unity além dos assets de dados.
    /// A UI e o bot conversam com esta classe; ela nunca conhece nenhum dos dois.
    ///
    /// Contagem final (regra clássica do Triple Triad, ver decisões no plano): são 5 cartas por
    /// lado e apenas 9 casas, então quem joga primeiro esvazia a mão e quem joga em segundo
    /// termina com 1 carta na mão — essa carta conta como controlada pelo dono. Placar sobre 10.
    /// </summary>
    public class DuelEngine
    {
        private readonly List<CardData> _playerHand = new List<CardData>();
        private readonly List<CardData> _opponentHand = new List<CardData>();

        private int _playerCaptures;
        private int _playerMaxCombo;

        public BoardState Board { get; } = new BoardState();
        public DuelPhase Phase { get; private set; } = DuelPhase.NotStarted;
        public Owner CurrentTurn { get; private set; } = Owner.None;
        public Owner FirstPlayer { get; private set; } = Owner.None;
        public DuelResult Result { get; private set; }

        public IReadOnlyList<CardData> PlayerHand => _playerHand;
        public IReadOnlyList<CardData> OpponentHand => _opponentHand;

        public event Action<PlacementEvent> OnCardPlaced;
        public event Action<Owner> OnTurnChanged;
        public event Action<DuelResult> OnDuelEnded;

        public IReadOnlyList<CardData> GetHand(Owner owner)
        {
            return owner == Owner.Player ? _playerHand : _opponentHand;
        }

        /// <summary>
        /// Placar de um lado: cartas controladas no tabuleiro mais as que sobraram na mão.
        /// A regra da carta que sobra é sutil, então mora só aqui — a HUD chama este método
        /// em vez de repetir a conta.
        /// </summary>
        public int GetScore(Owner owner) => Board.CountOwned(owner) + GetHand(owner).Count;

        /// <summary>
        /// Prepara o duelo. <paramref name="firstPlayer"/> em <see cref="Owner.None"/> sorteia
        /// quem começa usando <paramref name="rng"/> (injetável para tornar os testes determinísticos).
        /// <paramref name="preplaced"/> semeia o tabuleiro antes do primeiro turno — é assim que
        /// cada lição do tutorial monta o cenário que quer ensinar.
        /// </summary>
        public void Start(IList<CardData> playerDeck, IList<CardData> opponentDeck,
            Owner firstPlayer = Owner.None, Random rng = null, IList<PreplacedCard> preplaced = null)
        {
            _playerHand.Clear();
            _opponentHand.Clear();
            if (playerDeck != null) _playerHand.AddRange(playerDeck);
            if (opponentDeck != null) _opponentHand.AddRange(opponentDeck);

            Board.Clear();
            _playerCaptures = 0;
            _playerMaxCombo = 0;
            Result = null;

            if (firstPlayer == Owner.None)
            {
                rng = rng ?? new Random();
                firstPlayer = rng.Next(2) == 0 ? Owner.Player : Owner.Opponent;
            }

            if (preplaced != null)
            {
                for (int i = 0; i < preplaced.Count; i++)
                {
                    var entry = preplaced[i];
                    if (entry.card == null || !BoardState.InBounds(entry.row, entry.col)) continue;
                    Board.Place(entry.row, entry.col, entry.card, entry.owner);
                }
            }

            FirstPlayer = firstPlayer;
            CurrentTurn = firstPlayer;
            Phase = DuelPhase.InProgress;

            OnTurnChanged?.Invoke(CurrentTurn);
        }

        public bool CanPlay(Owner owner)
        {
            return Phase == DuelPhase.InProgress && CurrentTurn == owner && GetHand(owner).Count > 0;
        }

        public bool IsLegalMove(Owner owner, int handIndex, int row, int col)
        {
            if (!CanPlay(owner)) return false;
            if (handIndex < 0 || handIndex >= GetHand(owner).Count) return false;
            return BoardState.InBounds(row, col) && Board.IsEmpty(row, col);
        }

        /// <summary>Joga uma carta da mão numa casa vazia e resolve as capturas. Retorna false se a jogada for ilegal.</summary>
        public bool TryPlaceCard(Owner owner, int handIndex, int row, int col)
        {
            if (!IsLegalMove(owner, handIndex, row, col)) return false;

            var hand = owner == Owner.Player ? _playerHand : _opponentHand;
            var card = hand[handIndex];
            hand.RemoveAt(handIndex);

            Board.Place(row, col, card, owner);
            var captures = CaptureResolver.Resolve(Board, row, col);

            if (owner == Owner.Player)
            {
                _playerCaptures += captures.ComboSize;
                if (captures.ComboSize > _playerMaxCombo) _playerMaxCombo = captures.ComboSize;
            }

            OnCardPlaced?.Invoke(new PlacementEvent(owner, card, new CellPos(row, col), captures));

            if (IsOver())
            {
                Finish();
            }
            else
            {
                CurrentTurn = CurrentTurn == Owner.Player ? Owner.Opponent : Owner.Player;
                OnTurnChanged?.Invoke(CurrentTurn);
            }

            return true;
        }

        /// <summary>O duelo acaba quando o tabuleiro enche ou quando ninguém mais tem carta jogável.</summary>
        private bool IsOver()
        {
            return Board.IsFull() || (_playerHand.Count == 0 && _opponentHand.Count == 0);
        }

        private void Finish()
        {
            Phase = DuelPhase.Finished;
            CurrentTurn = Owner.None;

            int playerScore = GetScore(Owner.Player);
            int opponentScore = GetScore(Owner.Opponent);

            Result = new DuelResult
            {
                playerScore = playerScore,
                opponentScore = opponentScore,
                playerWon = playerScore > opponentScore,
                isDraw = playerScore == opponentScore,
                cardsWon = _playerCaptures,
                maxComboSize = _playerMaxCombo,
                wasPerfectWin = playerScore > opponentScore && Board.CountOwned(Owner.Opponent) == 0
            };

            OnDuelEnded?.Invoke(Result);
        }

        /// <summary>Encerra o duelo imediatamente como derrota do jogador (botão de desistir).</summary>
        public void Surrender()
        {
            if (Phase != DuelPhase.InProgress) return;

            Phase = DuelPhase.Finished;
            CurrentTurn = Owner.None;
            Result = new DuelResult
            {
                playerScore = 0,
                opponentScore = DeckSlot.DeckSize * 2,
                playerWon = false,
                isDraw = false,
                cardsWon = _playerCaptures,
                maxComboSize = _playerMaxCombo,
                wasPerfectWin = false,
                wasSurrender = true
            };

            OnDuelEnded?.Invoke(Result);
        }
    }
}
