using System.Collections.Generic;
using System.IO;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using MythicTrineDuel.Tutorial;
using UnityEditor;
using UnityEngine;

namespace MythicTrineDuel.EditorTools
{
    /// <summary>
    /// Gera as lições do tutorial guiado (GDD §9). Os cenários são escolhidos à mão porque
    /// o ponto de cada lição é forçar um conceito específico — em especial a lição 3, montada
    /// para que a jogada de Regra Same encadeie um combo de 3 e produza o "aha moment".
    /// </summary>
    public static class TutorialGenerator
    {
        public const string TutorialFolder = "Assets/ScriptableObjects/Tutorial";

        public static List<TutorialStepData> GenerateAll(List<CardData> allCards)
        {
            Directory.CreateDirectory(TutorialFolder);

            var byId = new Dictionary<string, CardData>();
            for (int i = 0; i < allCards.Count; i++) byId[allCards[i].cardId] = allCards[i];

            var steps = new List<TutorialStepData>
            {
                BuildStep1(byId),
                BuildStep2(byId),
                BuildStep3(byId),
                BuildStep4(byId),
                BuildStep5(),
                BuildStep6(byId)
            };

            AssetDatabase.SaveAssets();
            return steps;
        }

        // Lição 1 — jogar uma carta numa casa vazia.
        private static TutorialStepData BuildStep1(Dictionary<string, CardData> cards)
        {
            var step = Load("tutorial_01_placing");
            step.titleKey = "tutorial.step1.title";
            step.bodyKey = "tutorial.step1.body";
            step.playerHand = Hand(cards, "greek_hoplita");
            step.opponentHand = new List<CardData>();
            step.preplaced = new List<PreplacedCard>();
            step.waitForPlayerMove = true;
            step.requireSpecificCell = true;
            step.requiredRow = 1;
            step.requiredCol = 1;
            step.showResultDemo = false;
            Save(step);
            return step;
        }

        // Lição 2 — Regra Básica: Sereia (Leste 7) captura o Sátiro (Oeste 4) ao lado.
        private static TutorialStepData BuildStep2(Dictionary<string, CardData> cards)
        {
            var step = Load("tutorial_02_basic");
            step.titleKey = "tutorial.step2.title";
            step.bodyKey = "tutorial.step2.body";
            step.playerHand = Hand(cards, "greek_sereia");
            step.opponentHand = new List<CardData>();
            step.preplaced = new List<PreplacedCard>
            {
                Place(cards, "greek_satiro", 1, 1, Owner.Opponent)
            };
            step.waitForPlayerMove = true;
            step.requireSpecificCell = true;
            step.requiredRow = 1;
            step.requiredCol = 0;
            step.showResultDemo = false;
            Save(step);
            return step;
        }

        // Lição 3 — Regra Same no centro: Centauro (Norte 5 / Oeste 4) casa com Sátiro (Sul 5)
        // e Oráculo (Leste 4). As duas viram juntas, e o Sátiro virado ainda encadeia a Hárpia.
        private static TutorialStepData BuildStep3(Dictionary<string, CardData> cards)
        {
            var step = Load("tutorial_03_same");
            step.titleKey = "tutorial.step3.title";
            step.bodyKey = "tutorial.step3.body";
            step.playerHand = Hand(cards, "greek_centauro");
            step.opponentHand = new List<CardData>();
            step.preplaced = new List<PreplacedCard>
            {
                Place(cards, "greek_harpia", 0, 0, Owner.Opponent),
                Place(cards, "greek_satiro", 0, 1, Owner.Opponent),
                Place(cards, "greek_oraculo", 1, 0, Owner.Opponent)
            };
            step.waitForPlayerMove = true;
            step.requireSpecificCell = true;
            step.requiredRow = 1;
            step.requiredCol = 1;
            step.showResultDemo = false;
            Save(step);
            return step;
        }

        // Lição 4 — condição de vitória: última casa livre, e a jogada fecha o placar em 6 × 3.
        private static TutorialStepData BuildStep4(Dictionary<string, CardData> cards)
        {
            var step = Load("tutorial_04_victory");
            step.titleKey = "tutorial.step4.title";
            step.bodyKey = "tutorial.step4.body";
            step.playerHand = Hand(cards, "greek_ciclope");
            step.opponentHand = new List<CardData>();
            step.preplaced = new List<PreplacedCard>
            {
                Place(cards, "greek_hoplita", 0, 0, Owner.Player),
                Place(cards, "greek_satiro", 0, 1, Owner.Opponent),
                Place(cards, "greek_harpia", 0, 2, Owner.Player),
                Place(cards, "greek_oraculo", 1, 0, Owner.Opponent),
                Place(cards, "greek_centauro", 1, 1, Owner.Player),
                Place(cards, "greek_sereia", 1, 2, Owner.Opponent),
                Place(cards, "greek_minotauro", 2, 0, Owner.Opponent),
                Place(cards, "greek_pegaso", 2, 1, Owner.Player)
            };
            step.waitForPlayerMove = true;
            step.requireSpecificCell = true;
            step.requiredRow = 2;
            step.requiredCol = 2;
            step.showResultDemo = false;
            Save(step);
            return step;
        }

        // Lição 5 — leitura da tela pós-duelo, com um resultado de exemplo.
        private static TutorialStepData BuildStep5()
        {
            var step = Load("tutorial_05_rewards");
            step.titleKey = "tutorial.step5.title";
            step.bodyKey = "tutorial.step5.body";
            step.playerHand = new List<CardData>();
            step.opponentHand = new List<CardData>();
            step.preplaced = new List<PreplacedCard>();
            step.waitForPlayerMove = false;
            step.requireSpecificCell = false;
            step.showResultDemo = true;
            step.demoDropCard = null;
            Save(step);
            return step;
        }

        // Lição 6 — carta de chefe: mostra a mesma tela de recompensa, agora com a seção de
        // drop. Sem isto o jogador só descobriria a mecânica ao chegar no estágio 9.
        private static TutorialStepData BuildStep6(Dictionary<string, CardData> cards)
        {
            var step = Load("tutorial_06_bossdrop");
            step.titleKey = "tutorial.step6.title";
            step.bodyKey = "tutorial.step6.body";
            step.playerHand = new List<CardData>();
            step.opponentHand = new List<CardData>();
            step.preplaced = new List<PreplacedCard>();
            step.waitForPlayerMove = false;
            step.requireSpecificCell = false;
            step.showResultDemo = true;

            // Héracles é o drop real do semi-deus (estágio 9), então o exemplo é o que o
            // jogador vai encontrar de verdade.
            cards.TryGetValue("greek_heracles", out var drop);
            step.demoDropCard = drop;

            Save(step);
            return step;
        }

        // ------------------------------------------------------------------ utilidades

        private static TutorialStepData Load(string assetName)
        {
            return ContentAssetGenerator.LoadOrCreate<TutorialStepData>($"{TutorialFolder}/{assetName}.asset");
        }

        private static void Save(TutorialStepData step) => EditorUtility.SetDirty(step);

        private static List<CardData> Hand(Dictionary<string, CardData> cards, params string[] ids)
        {
            var hand = new List<CardData>();
            for (int i = 0; i < ids.Length; i++)
            {
                if (cards.TryGetValue(ids[i], out var card)) hand.Add(card);
                else Debug.LogWarning($"Tutorial: carta '{ids[i]}' não encontrada.");
            }
            return hand;
        }

        private static PreplacedCard Place(Dictionary<string, CardData> cards, string id, int row, int col, Owner owner)
        {
            cards.TryGetValue(id, out var card);
            return new PreplacedCard { card = card, row = row, col = col, owner = owner };
        }
    }
}
