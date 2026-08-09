namespace MythicTrineDuel.Core
{
    /// <summary>Resumo de um duelo encerrado. Alimenta a tela pós-duelo e o cálculo de recompensa.</summary>
    public class DuelResult
    {
        public bool playerWon;
        public bool isDraw;

        /// <summary>Total de capturas feitas pelo jogador ao longo do duelo.</summary>
        public int cardsWon;

        /// <summary>Maior número de cartas viradas numa única jogada do jogador (GDD §7).</summary>
        public int maxComboSize;

        /// <summary>Verdadeiro quando o oponente terminou sem nenhuma carta no tabuleiro.</summary>
        public bool wasPerfectWin;

        /// <summary>
        /// O jogador abandonou em vez de terminar o duelo. Derrota jogada ainda paga recompensa
        /// reduzida (GDD §7), mas desistir não paga nada — senão vale a pena desistir em série.
        /// </summary>
        public bool wasSurrender;

        public int playerScore;
        public int opponentScore;
    }
}
