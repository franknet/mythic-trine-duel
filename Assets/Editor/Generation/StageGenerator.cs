using System.Collections.Generic;
using System.IO;
using MythicTrineDuel.Data;
using UnityEditor;
using UnityEngine;

namespace MythicTrineDuel.EditorTools
{
    /// <summary>
    /// Gera os estágios do Arcade. O MVP entrega a Sessão 1 da mitologia Grega completa
    /// (fatia vertical do roadmap, Fase 4): 8 duelos de dificuldade crescente, semi-deus no
    /// estágio 9 e deus no 10, ambos com drop exclusivo.
    ///
    /// A dificuldade sobe por dois eixos independentes: a força do deck do oponente e a
    /// esperteza do bot. Para replicar nas sessões 2–5 basta chamar
    /// <see cref="GenerateSession"/> com outro número de sessão e outro par de cartas de drop.
    /// </summary>
    public static class StageGenerator
    {
        public const string StageFolder = "Assets/ScriptableObjects/Stages";

        private static readonly string[] GreekSession1Names =
        {
            "Arena de Atenas",
            "Campos de Esparta",
            "Bosque da Arcádia",
            "Porto de Corinto",
            "Colinas de Delfos",
            "Ruínas de Micenas",
            "Labirinto de Cnossos",
            "Passo das Termópilas",
            "Héracles, o Semideus",
            "Zeus, Senhor do Olimpo"
        };

        public static List<StageData> GenerateAll(List<CardData> allCards)
        {
            Directory.CreateDirectory(StageFolder);

            var stages = GenerateSession(
                allCards,
                Mythology.Greek,
                sessionNumber: 1,
                stageNames: GreekSession1Names,
                semiGodDropId: "greek_heracles",
                godDropId: "greek_zeus");

            AssetDatabase.SaveAssets();
            return stages;
        }

        public static List<StageData> GenerateSession(List<CardData> allCards, Mythology mythology,
            int sessionNumber, string[] stageNames, string semiGodDropId, string godDropId)
        {
            var stages = new List<StageData>();

            // Pool da mitologia ordenado por força: a janela deslizante abaixo usa esta ordem.
            var pool = new List<CardData>();
            for (int i = 0; i < allCards.Count; i++)
            {
                var card = allCards[i];
                if (card.mythology != mythology) continue;
                if (card.rarity != Rarity.Normal && card.rarity != Rarity.Rare) continue;
                pool.Add(card);
            }
            pool.Sort((a, b) => a.TotalPower.CompareTo(b.TotalPower));

            if (pool.Count < DeckSlot.DeckSize)
            {
                Debug.LogError($"Pool de {mythology} pequeno demais para montar decks de oponente.");
                return stages;
            }

            for (int stageNumber = 1; stageNumber <= 10; stageNumber++)
            {
                var type = stageNumber == 10 ? StageType.God
                    : stageNumber == 9 ? StageType.SemiGod
                    : StageType.Normal;

                string stageId = $"{mythology}_s{sessionNumber}_{stageNumber:D2}".ToLowerInvariant();
                var stage = ContentAssetGenerator.LoadOrCreate<StageData>($"{StageFolder}/{stageId}.asset");

                stage.stageId = stageId;
                stage.stageName = stageNames != null && stageNumber <= stageNames.Length
                    ? stageNames[stageNumber - 1]
                    : $"Estágio {stageNumber}";
                stage.mythology = mythology;
                stage.sessionNumber = sessionNumber;
                stage.stageNumberInSession = stageNumber;
                stage.stageType = type;
                stage.opponentDeckCardIds = BuildOpponentDeck(pool, stageNumber, type, allCards, mythology);
                stage.botDifficulty = stageNumber <= 3 ? 0 : (stageNumber <= 7 ? 1 : 2);

                if (type == StageType.SemiGod)
                {
                    stage.dropCard = FindCard(allCards, semiGodDropId);
                    // Chance fixa por tentativa, sem pity: o boss é farmável de propósito (GDD §6).
                    stage.dropChancePercent = 25f;
                }
                else if (type == StageType.God)
                {
                    stage.dropCard = FindCard(allCards, godDropId);
                    stage.dropChancePercent = 12f;
                }
                else
                {
                    stage.dropCard = null;
                    stage.dropChancePercent = 0f;
                }

                EditorUtility.SetDirty(stage);
                stages.Add(stage);
            }

            return stages;
        }

        /// <summary>
        /// Deck do oponente por janela deslizante sobre o pool ordenado: o estágio 1 pega as
        /// cartas mais fracas e o 8 as mais fortes compráveis. Bosses recebem reforço à parte.
        /// </summary>
        private static List<string> BuildOpponentDeck(List<CardData> pool, int stageNumber,
            StageType type, List<CardData> allCards, Mythology mythology)
        {
            var ids = new List<string>();

            if (type == StageType.Normal)
            {
                int steps = Mathf.Max(1, pool.Count - DeckSlot.DeckSize);
                int start = Mathf.RoundToInt(Mathf.Lerp(0, steps, (stageNumber - 1) / 7f));

                for (int i = 0; i < DeckSlot.DeckSize; i++)
                {
                    ids.Add(pool[Mathf.Min(start + i, pool.Count - 1)].cardId);
                }
                return ids;
            }

            // Bosses: as melhores cartas compráveis da mitologia, mais a própria carta exclusiva.
            for (int i = pool.Count - 1; i >= 0 && ids.Count < DeckSlot.DeckSize - 1; i--)
            {
                ids.Add(pool[i].cardId);
            }

            var signature = FindSignatureCard(allCards, mythology, type);
            if (signature != null) ids.Add(signature.cardId);
            while (ids.Count < DeckSlot.DeckSize) ids.Add(pool[pool.Count - 1].cardId);

            return ids;
        }

        /// <summary>A carta que o próprio boss joga: a Épica no semi-deus, a Única no deus.</summary>
        private static CardData FindSignatureCard(List<CardData> allCards, Mythology mythology, StageType type)
        {
            var wanted = type == StageType.God ? Rarity.Unique : Rarity.Epic;
            for (int i = 0; i < allCards.Count; i++)
            {
                if (allCards[i].mythology == mythology && allCards[i].rarity == wanted) return allCards[i];
            }
            return null;
        }

        private static CardData FindCard(List<CardData> allCards, string cardId)
        {
            for (int i = 0; i < allCards.Count; i++)
            {
                if (allCards[i].cardId == cardId) return allCards[i];
            }
            Debug.LogWarning($"Carta de drop '{cardId}' não encontrada.");
            return null;
        }
    }
}
