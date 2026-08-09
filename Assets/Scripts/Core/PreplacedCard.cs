using MythicTrineDuel.Data;
using UnityEngine;

namespace MythicTrineDuel.Core
{
    /// <summary>
    /// Uma carta já posicionada no tabuleiro antes do duelo começar. Os cenários do tutorial
    /// montam a situação que querem ensinar com isto; vive no Core porque semear o tabuleiro
    /// é regra de jogo, não apresentação.
    /// </summary>
    [System.Serializable]
    public struct PreplacedCard
    {
        [Range(0, BoardState.Size - 1)] public int row;
        [Range(0, BoardState.Size - 1)] public int col;
        public CardData card;
        public Owner owner;
    }
}
