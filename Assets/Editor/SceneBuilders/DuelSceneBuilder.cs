using System.Collections.Generic;
using MythicTrineDuel.Core;
using MythicTrineDuel.Tutorial;
using MythicTrineDuel.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.EditorTools
{
    /// <summary>
    /// Monta a cena de duelo — a mesma cena serve Treinamento, Arcade e Tutorial (TDD §5).
    /// Layout em retrato 1080×1920: HUD no topo, mão do oponente reduzida, tabuleiro no centro
    /// e a mão do jogador na base, ao alcance do polegar.
    /// </summary>
    public static class DuelSceneBuilder
    {
        public static void Build(string scenePath, List<TutorialStepData> tutorialSteps)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var canvas = UIFactory.CreateCanvas();
            var root = UIFactory.CreateScreenRoot(canvas, "DuelScreen");

            var cardPrefab = AssetDatabase.LoadAssetAtPath<CardView>(PrefabBuilder.CardPrefabPath);
            var cellPrefab = AssetDatabase.LoadAssetAtPath<BoardCellView>(PrefabBuilder.CellPrefabPath);

            BuildHud(root, out var turnLabel, out var modeLabel, out var playerScore,
                out var opponentScore, out var surrenderButton, out var surrenderLabel);

            var opponentHand = BuildHandRow(root, "OpponentHand", top: 250f, height: 200f, maxScale: 0.62f);
            var cells = BuildBoard(root, cellPrefab);
            var playerHand = BuildHandRow(root, "PlayerHand", top: -1f, height: 300f, maxScale: 1f);

            BuildComboBanner(root, out var comboGroup, out var comboLabel);
            var resultPanel = BuildResultPanel(root, cardPrefab);

            var screenGo = new GameObject("DuelController");
            screenGo.transform.SetParent(root, false);
            var duelScreen = screenGo.AddComponent<DuelScreen>();
            duelScreen.EditorWire(cells, playerHand, opponentHand, cardPrefab, turnLabel, playerScore,
                opponentScore, modeLabel, surrenderButton, surrenderLabel, comboGroup, comboLabel, resultPanel);

            BuildTutorialOverlay(root, duelScreen, tutorialSteps);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        // ------------------------------------------------------------------ HUD

        private static void BuildHud(RectTransform root, out TMP_Text turnLabel, out TMP_Text modeLabel,
            out TMP_Text playerScore, out TMP_Text opponentScore, out Button surrenderButton,
            out MythicTrineDuel.Localization.LocalizedLabel surrenderLabel)
        {
            var hud = UIFactory.CreatePanel(root, "Hud", CardVisualPalette.Panel);
            UIFactory.AnchorTop(hud.rectTransform, 0f, 210f, 12f);

            modeLabel = UIFactory.CreateLabel(hud.rectTransform, "Mode", string.Empty, 30,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.AnchorTop((RectTransform)modeLabel.transform, 14f, 40f, 24f);

            turnLabel = UIFactory.CreateLocalizedLabel(hud.rectTransform, "Turn", "duel.yourturn", 44);
            UIFactory.AnchorTop((RectTransform)turnLabel.transform, 58f, 56f, 24f);

            // Placar: jogador à esquerda, oponente à direita, com as cores dos dois lados.
            playerScore = BuildScoreBadge(hud.rectTransform, "PlayerScore", "duel.you",
                CardVisualPalette.PlayerTint, new Vector2(0f, 0f), new Vector2(150f, 0f));
            opponentScore = BuildScoreBadge(hud.rectTransform, "OpponentScore", "duel.opponent",
                CardVisualPalette.OpponentTint, new Vector2(1f, 0f), new Vector2(-150f, 0f));

            surrenderButton = UIFactory.CreateButton(hud.rectTransform, "SurrenderButton", "duel.surrender",
                CardVisualPalette.PanelLight, 24, out var surrenderText);
            // O rótulo troca em runtime: "Desistir" no duelo, "Sair" no tutorial.
            surrenderLabel = surrenderText.GetComponent<MythicTrineDuel.Localization.LocalizedLabel>();
            var surrenderRect = (RectTransform)surrenderButton.transform;
            surrenderRect.anchorMin = new Vector2(0.5f, 0f);
            surrenderRect.anchorMax = new Vector2(0.5f, 0f);
            surrenderRect.pivot = new Vector2(0.5f, 0f);
            surrenderRect.anchoredPosition = new Vector2(0f, 12f);
            UIFactory.SetSize(surrenderRect, 220f, 56f);
        }

        private static TMP_Text BuildScoreBadge(RectTransform parent, string name, string labelKey,
            Color color, Vector2 anchor, Vector2 offset)
        {
            var badge = UIFactory.CreateImage(parent, name, color, UIFactory.PanelSprite);
            badge.rectTransform.anchorMin = new Vector2(anchor.x, 0f);
            badge.rectTransform.anchorMax = new Vector2(anchor.x, 0f);
            badge.rectTransform.pivot = new Vector2(0.5f, 0f);
            badge.rectTransform.anchoredPosition = new Vector2(offset.x, 12f);
            UIFactory.SetSize(badge.rectTransform, 180f, 76f);

            var caption = UIFactory.CreateLocalizedLabel(badge.rectTransform, "Caption", labelKey, 20,
                TextAlignmentOptions.Center);
            UIFactory.AnchorTop((RectTransform)caption.transform, 4f, 24f);

            var value = UIFactory.CreateLabel(badge.rectTransform, "Value", "0", 40);
            UIFactory.AnchorBottom((RectTransform)value.transform, 2f, 46f);
            value.fontStyle = FontStyles.Bold;
            return value;
        }

        // ------------------------------------------------------------------ tabuleiro e mãos

        private static BoardCellView[] BuildBoard(RectTransform root, BoardCellView cellPrefab)
        {
            var boardArea = UIFactory.CreateRect(root, "BoardArea");
            UIFactory.AnchorFill(boardArea, top: 480f, bottom: 340f);

            var board = UIFactory.CreateRect(boardArea, "Board");
            board.anchorMin = new Vector2(0.5f, 0.5f);
            board.anchorMax = new Vector2(0.5f, 0.5f);
            board.pivot = new Vector2(0.5f, 0.5f);
            UIFactory.SetSize(board, 3 * 200f + 2 * 16f, 3 * 260f + 2 * 16f);

            var grid = board.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(200f, 260f);
            grid.spacing = new Vector2(16f, 16f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = BoardState.Size;
            grid.childAlignment = TextAnchor.MiddleCenter;

            var cells = new BoardCellView[BoardState.CellCount];
            for (int index = 0; index < BoardState.CellCount; index++)
            {
                int row = index / BoardState.Size;
                int col = index % BoardState.Size;

                var cell = (BoardCellView)PrefabUtility.InstantiatePrefab(cellPrefab);
                cell.name = $"Cell_{row}_{col}";
                cell.transform.SetParent(board, false);
                cell.Initialize(row, col);
                cells[index] = cell;
            }

            return cells;
        }

        /// <summary>Fileira de cartas na mão. <paramref name="top"/> negativo ancora pela base da tela.</summary>
        private static RectTransform BuildHandRow(RectTransform root, string name, float top, float height,
            float maxScale)
        {
            var container = UIFactory.CreateRect(root, name);

            if (top >= 0f) UIFactory.AnchorTop(container, top, height, 12f);
            else UIFactory.AnchorBottom(container, 20f, height, 12f);

            UIFactory.AddHorizontalLayout(container, 10f);

            // As 5 cartas somam 1040 unidades e não cabem nos ~966 de um aparelho 20:9 —
            // o fitter mede a largura real e encolhe a fileira o quanto for preciso.
            container.gameObject.AddComponent<MythicTrineDuel.Utils.CardRowFitter>().MaxScale = maxScale;
            return container;
        }

        // ------------------------------------------------------------------ feedback

        private static void BuildComboBanner(RectTransform root, out CanvasGroup group, out TMP_Text label)
        {
            var banner = UIFactory.CreatePanel(root, "ComboBanner", CardVisualPalette.Accent);
            banner.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, 420f);
            UIFactory.SetSize(banner.rectTransform, 620f, 120f);

            group = banner.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            label = UIFactory.CreateLabel(banner.rectTransform, "Label", string.Empty, 52,
                TextAlignmentOptions.Center, new Color(0.12f, 0.10f, 0.06f));
            UIFactory.Stretch((RectTransform)label.transform, 12f);
            label.fontStyle = FontStyles.Bold;
        }

        // ------------------------------------------------------------------ pós-duelo

        private static DuelResultPanel BuildResultPanel(RectTransform root, CardView cardPrefab)
        {
            var overlay = UIFactory.CreateImage(root, "ResultPanel", new Color(0.03f, 0.03f, 0.05f, 0.92f), null);
            UIFactory.Stretch(overlay.rectTransform);
            overlay.raycastTarget = true;

            var group = overlay.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var panel = UIFactory.CreatePanel(overlay.rectTransform, "Panel", CardVisualPalette.Panel);
            panel.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            panel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            UIFactory.SetSize(panel.rectTransform, 940f, 1480f);

            var title = UIFactory.CreateLabel(panel.rectTransform, "Title", string.Empty, 78);
            UIFactory.AnchorTop((RectTransform)title.transform, 30f, 96f, 24f);
            title.fontStyle = FontStyles.Bold;

            var score = UIFactory.CreateLabel(panel.rectTransform, "Score", "0 × 0", 54,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.AnchorTop((RectTransform)score.transform, 132f, 66f, 24f);

            var perfect = UIFactory.CreateLabel(panel.rectTransform, "Perfect", string.Empty, 40,
                TextAlignmentOptions.Center, CardVisualPalette.Accent);
            UIFactory.AnchorTop((RectTransform)perfect.transform, 204f, 50f, 24f);
            perfect.fontStyle = FontStyles.Bold;

            var cardsWon = BuildStatRow(panel.rectTransform, "CardsWon", "result.cardswon", 272f);
            var maxCombo = BuildStatRow(panel.rectTransform, "MaxCombo", "result.maxcombo", 366f);

            var xpTotal = BuildRewardRow(panel.rectTransform, "XP", "result.xpgained", 470f, out var xpBreakdown);
            var coinsTotal = BuildRewardRow(panel.rectTransform, "Coins", "result.coinsgained", 630f, out var coinsBreakdown);

            var notice = UIFactory.CreateLabel(panel.rectTransform, "Notice", string.Empty, 30,
                TextAlignmentOptions.Center, CardVisualPalette.Positive);
            UIFactory.AnchorTop((RectTransform)notice.transform, 790f, 46f, 24f);

            // Seção de drop: só aparece quando o estágio é de semi-deus ou deus.
            var dropSection = UIFactory.CreateRect(panel.rectTransform, "DropSection");
            UIFactory.AnchorTop(dropSection, 850f, 420f, 24f);

            var dropTitle = UIFactory.CreateLocalizedLabel(dropSection, "DropTitle", "result.drop.title", 36);
            UIFactory.AnchorTop((RectTransform)dropTitle.transform, 0f, 50f);

            var dropCard = (CardView)PrefabUtility.InstantiatePrefab(cardPrefab);
            var dropRect = (RectTransform)dropCard.transform;
            dropRect.SetParent(dropSection, false);
            dropRect.anchorMin = new Vector2(0.5f, 0f);
            dropRect.anchorMax = new Vector2(0.5f, 0f);
            dropRect.pivot = new Vector2(0.5f, 0f);
            dropRect.anchoredPosition = new Vector2(0f, 10f);
            UIFactory.SetSize(dropRect, 240f, 320f);

            var rematch = UIFactory.CreateButton(panel.rectTransform, "RematchButton", "result.rematch",
                CardVisualPalette.PanelLight, 36);
            UIFactory.AnchorBottom((RectTransform)rematch.transform, 130f, 100f, 60f);

            var continueButton = UIFactory.CreateButton(panel.rectTransform, "ContinueButton", "common.continue",
                CardVisualPalette.Accent, 40, out var continueLabel);
            UIFactory.AnchorBottom((RectTransform)continueButton.transform, 20f, 100f, 60f);
            continueLabel.color = new Color(0.1f, 0.09f, 0.07f);

            var resultPanel = overlay.gameObject.AddComponent<DuelResultPanel>();
            resultPanel.EditorWire(group, title, score, cardsWon, maxCombo, xpTotal, xpBreakdown,
                coinsTotal, coinsBreakdown, perfect, notice, dropSection.gameObject, dropCard,
                dropTitle, continueButton, rematch);

            return resultPanel;
        }

        private static TMP_Text BuildStatRow(RectTransform parent, string name, string labelKey, float top)
        {
            var row = UIFactory.CreateRect(parent, name);
            UIFactory.AnchorTop(row, top, 70f, 40f);

            var caption = UIFactory.CreateLocalizedLabel(row, "Caption", labelKey, 34, TextAlignmentOptions.Left);
            UIFactory.Stretch((RectTransform)caption.transform);

            var value = UIFactory.CreateLabel(row, "Value", "0", 42, TextAlignmentOptions.Right);
            UIFactory.Stretch((RectTransform)value.transform);
            value.fontStyle = FontStyles.Bold;
            return value;
        }

        /// <summary>Linha de recompensa com o total em destaque e o breakdown embaixo (GDD §9).</summary>
        private static TMP_Text BuildRewardRow(RectTransform parent, string name, string labelKey,
            float top, out TMP_Text breakdown)
        {
            var row = UIFactory.CreatePanel(parent, name, CardVisualPalette.PanelLight);
            UIFactory.AnchorTop(row.rectTransform, top, 140f, 40f);

            var caption = UIFactory.CreateLocalizedLabel(row.rectTransform, "Caption", labelKey, 34,
                TextAlignmentOptions.Left);
            UIFactory.AnchorTop((RectTransform)caption.transform, 12f, 44f, 20f);

            var total = UIFactory.CreateLabel(row.rectTransform, "Total", "+0", 52, TextAlignmentOptions.Right,
                CardVisualPalette.Accent);
            UIFactory.AnchorTop((RectTransform)total.transform, 8f, 60f, 20f);
            total.fontStyle = FontStyles.Bold;

            breakdown = UIFactory.CreateLabel(row.rectTransform, "Breakdown", string.Empty, 26,
                TextAlignmentOptions.Left, CardVisualPalette.TextMuted);
            UIFactory.AnchorBottom((RectTransform)breakdown.transform, 12f, 40f, 20f);

            return total;
        }

        // ------------------------------------------------------------------ tutorial

        private static void BuildTutorialOverlay(RectTransform root, DuelScreen duelScreen,
            List<TutorialStepData> steps)
        {
            var overlayRoot = UIFactory.CreateRect(root, "TutorialOverlay");
            UIFactory.Stretch(overlayRoot);

            // Painel na base: não pode cobrir o tabuleiro, senão o jogador não vê a lição acontecer.
            var panel = UIFactory.CreatePanel(overlayRoot, "Panel", new Color(0.10f, 0.09f, 0.14f, 0.97f));
            UIFactory.AnchorTop(panel.rectTransform, 220f, 300f, 30f);

            var group = panel.gameObject.AddComponent<CanvasGroup>();

            var title = UIFactory.CreateLabel(panel.rectTransform, "Title", string.Empty, 40,
                TextAlignmentOptions.Left, CardVisualPalette.Accent);
            UIFactory.AnchorTop((RectTransform)title.transform, 16f, 50f, 24f);
            title.fontStyle = FontStyles.Bold;

            var progress = UIFactory.CreateLabel(panel.rectTransform, "Progress", "1/5", 28,
                TextAlignmentOptions.Right, CardVisualPalette.TextMuted);
            UIFactory.AnchorTop((RectTransform)progress.transform, 18f, 40f, 24f);

            var body = UIFactory.CreateLabel(panel.rectTransform, "Body", string.Empty, 30,
                TextAlignmentOptions.TopLeft);
            UIFactory.AnchorFill((RectTransform)body.transform, top: 72f, bottom: 92f, sideMargin: 24f);

            var next = UIFactory.CreateButton(panel.rectTransform, "NextButton", "common.next",
                CardVisualPalette.Accent, 32, out var nextLabel);
            UIFactory.AnchorBottom((RectTransform)next.transform, 14f, 70f, 24f);
            nextLabel.color = new Color(0.1f, 0.09f, 0.07f);

            var directorGo = new GameObject("TutorialDirector");
            directorGo.transform.SetParent(root, false);
            directorGo.AddComponent<TutorialDirector>()
                .EditorWire(duelScreen, steps, overlayRoot.gameObject, group, title, body, progress, next, nextLabel);

            overlayRoot.gameObject.SetActive(false);
        }
    }
}
