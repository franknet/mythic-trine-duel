using System.Collections.Generic;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using UnityEngine;

namespace MythicTrineDuel.Tutorial
{
    /// <summary>
    /// Uma lição do tutorial guiado (GDD §9). Cada passo monta um tabuleiro específico que
    /// força o conceito ensinado — a lição da Regra Same, em especial, depende de um cenário
    /// onde a jogada de combo é óbvia assim que o jogador percebe os valores iguais.
    /// </summary>
    [CreateAssetMenu(fileName = "TutorialStep", menuName = "MythicTrineDuel/Tutorial Step")]
    public class TutorialStepData : ScriptableObject
    {
        [Header("Texto")]
        public string titleKey;
        public string bodyKey;

        [Header("Cenário")]
        public List<CardData> playerHand = new List<CardData>();
        public List<CardData> opponentHand = new List<CardData>();
        public List<PreplacedCard> preplaced = new List<PreplacedCard>();

        [Header("Interação")]
        [Tooltip("Se falso, o passo é só explicação e avança pelo botão.")]
        public bool waitForPlayerMove = true;

        [Tooltip("Restringe a jogada a uma casa específica. Deixe desligado para aceitar qualquer casa vazia.")]
        public bool requireSpecificCell;
        [Range(0, 2)] public int requiredRow;
        [Range(0, 2)] public int requiredCol;

        [Tooltip("Ao terminar este passo, abre a tela de recompensa como demonstração.")]
        public bool showResultDemo;

        [Tooltip("Se preenchido, a demonstração inclui a seção de drop mostrando esta carta. " +
                 "É só ilustração: o tutorial nunca credita nada.")]
        public CardData demoDropCard;
    }
}
