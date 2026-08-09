using MythicTrineDuel.Managers;
using MythicTrineDuel.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.EditorTools
{
    /// <summary>Constrói as telas de menu: Boot, Menu Principal, Treinamento, Arcade, Deck e Loja.</summary>
    public static class MenuSceneBuilders
    {
        // ------------------------------------------------------------------ Boot

        /// <summary>Cena inicial: os managers já nascem com o jogo; aqui só decidimos a primeira tela.</summary>
        public static void BuildBoot(string scenePath)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var canvas = UIFactory.CreateCanvas();
            var root = UIFactory.CreateScreenRoot(canvas, "Boot");

            var label = UIFactory.CreateLocalizedLabel(root, "Loading", "common.loading", 40,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.Stretch((RectTransform)label.transform);

            var sequenceGo = new GameObject("BootSequence");
            sequenceGo.transform.SetParent(root, false);
            sequenceGo.AddComponent<BootSequence>();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        // ------------------------------------------------------------------ Menu principal

        public static void BuildMainMenu(string scenePath)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var canvas = UIFactory.CreateCanvas();
            var root = UIFactory.CreateScreenRoot(canvas, "MainMenu");

            var title = UIFactory.CreateLocalizedLabel(root, "Title", "menu.title", 82,
                TextAlignmentOptions.Center, CardVisualPalette.Accent);
            UIFactory.AnchorTop((RectTransform)title.transform, 180f, 110f, 40f);
            title.fontStyle = FontStyles.Bold;

            var subtitle = UIFactory.CreateLocalizedLabel(root, "Subtitle", "menu.subtitle", 32,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.AnchorTop((RectTransform)subtitle.transform, 296f, 48f, 40f);

            BuildCurrencyBar(root);

            var menu = UIFactory.CreateRect(root, "Menu");
            UIFactory.AnchorFill(menu, top: 520f, bottom: 260f, sideMargin: 120f);
            UIFactory.AddVerticalLayout(menu, 40f, null, controlSize: true);

            var arcade = UIFactory.CreateButton(menu, "ArcadeButton", "menu.arcade", CardVisualPalette.Accent, 52);
            var training = UIFactory.CreateButton(menu, "TrainingButton", "menu.training", CardVisualPalette.PanelLight, 52);
            var shop = UIFactory.CreateButton(menu, "ShopButton", "menu.shop", CardVisualPalette.PanelLight, 52);
            var deck = UIFactory.CreateButton(menu, "DeckButton", "menu.deck", CardVisualPalette.PanelLight, 52);

            var controller = new GameObject("MainMenuController");
            controller.transform.SetParent(root, false);
            controller.AddComponent<MainMenuScreen>().EditorWire(arcade, training, shop, deck);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        // ------------------------------------------------------------------ Treinamento

        public static void BuildTraining(string scenePath)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var canvas = UIFactory.CreateCanvas();
            var root = UIFactory.CreateScreenRoot(canvas, "Training");

            var back = BuildHeader(root, "training.title", out _);
            BuildCurrencyBar(root);

            var menu = UIFactory.CreateRect(root, "Menu");
            UIFactory.AnchorFill(menu, top: 480f, bottom: 400f, sideMargin: 120f);
            UIFactory.AddVerticalLayout(menu, 40f, null, controlSize: true);

            var tutorial = UIFactory.CreateButton(menu, "TutorialButton", "training.tutorial", CardVisualPalette.Accent, 46);
            var freeDuel = UIFactory.CreateButton(menu, "FreeDuelButton", "training.free", CardVisualPalette.PanelLight, 46);

            var status = UIFactory.CreateLabel(root, "TutorialStatus", string.Empty, 30,
                TextAlignmentOptions.Center, CardVisualPalette.Positive);
            UIFactory.AnchorBottom((RectTransform)status.transform, 320f, 46f, 40f);

            var message = UIFactory.CreateLabel(root, "Message", string.Empty, 28,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.AnchorBottom((RectTransform)message.transform, 240f, 70f, 40f);

            var controller = new GameObject("TrainingController");
            controller.transform.SetParent(root, false);
            controller.AddComponent<TrainingScreen>().EditorWire(tutorial, freeDuel, back, status, message);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        // ------------------------------------------------------------------ Arcade

        public static void BuildArcade(string scenePath)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var canvas = UIFactory.CreateCanvas();
            var root = UIFactory.CreateScreenRoot(canvas, "Arcade");

            var back = BuildHeader(root, "arcade.title", out _);
            BuildCurrencyBar(root);

            var sessionLabel = UIFactory.CreateLabel(root, "Session", string.Empty, 36,
                TextAlignmentOptions.Center, CardVisualPalette.Accent);
            UIFactory.AnchorTop((RectTransform)sessionLabel.transform, 300f, 54f, 40f);

            var list = UIFactory.CreateScrollView(root, "StageList", out _, grid: false, spacing: 14f);
            UIFactory.AnchorFill((RectTransform)list.parent.parent, top: 370f, bottom: 140f, sideMargin: 30f);

            var message = UIFactory.CreateLabel(root, "Message", string.Empty, 28,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.AnchorBottom((RectTransform)message.transform, 60f, 60f, 40f);

            BuildStageDetail(root, out var detailPanel, out var detailTitle, out var detailInfo,
                out var dropPreview, out var playButton, out var closeButton);

            var entryPrefab = AssetDatabase.LoadAssetAtPath<StageEntryView>(PrefabBuilder.StageEntryPrefabPath);

            var controller = new GameObject("ArcadeController");
            controller.transform.SetParent(root, false);
            controller.AddComponent<ArcadeScreen>().EditorWire(list, entryPrefab, sessionLabel, message, back,
                detailPanel, detailTitle, detailInfo, dropPreview, playButton, closeButton);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildStageDetail(RectTransform root, out GameObject detailPanel,
            out TMP_Text title, out TMP_Text info, out CardView dropPreview,
            out Button play, out Button close)
        {
            var overlay = UIFactory.CreateImage(root, "StageDetail", new Color(0.03f, 0.03f, 0.05f, 0.9f), null);
            UIFactory.Stretch(overlay.rectTransform);
            overlay.raycastTarget = true;
            detailPanel = overlay.gameObject;

            var panel = UIFactory.CreatePanel(overlay.rectTransform, "Panel", CardVisualPalette.Panel);
            panel.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            panel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            UIFactory.SetSize(panel.rectTransform, 880f, 1000f);

            title = UIFactory.CreateLabel(panel.rectTransform, "Title", string.Empty, 52);
            UIFactory.AnchorTop((RectTransform)title.transform, 30f, 80f, 24f);
            title.fontStyle = FontStyles.Bold;

            info = UIFactory.CreateLabel(panel.rectTransform, "Info", string.Empty, 32,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.AnchorTop((RectTransform)info.transform, 120f, 100f, 24f);

            var cardPrefab = AssetDatabase.LoadAssetAtPath<CardView>(PrefabBuilder.CardPrefabPath);
            dropPreview = (CardView)PrefabUtility.InstantiatePrefab(cardPrefab);
            var dropRect = (RectTransform)dropPreview.transform;
            dropRect.SetParent(panel.rectTransform, false);
            dropRect.anchorMin = new Vector2(0.5f, 0.5f);
            dropRect.anchorMax = new Vector2(0.5f, 0.5f);
            dropRect.anchoredPosition = new Vector2(0f, 30f);
            UIFactory.SetSize(dropRect, 260f, 340f);

            play = UIFactory.CreateButton(panel.rectTransform, "PlayButton", "arcade.play",
                CardVisualPalette.Accent, 44, out var playLabel);
            UIFactory.AnchorBottom((RectTransform)play.transform, 130f, 100f, 60f);
            playLabel.color = new Color(0.1f, 0.09f, 0.07f);

            close = UIFactory.CreateButton(panel.rectTransform, "CloseButton", "common.close",
                CardVisualPalette.PanelLight, 36);
            UIFactory.AnchorBottom((RectTransform)close.transform, 20f, 90f, 60f);
        }

        // ------------------------------------------------------------------ Deck

        public static void BuildDeck(string scenePath)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var canvas = UIFactory.CreateCanvas();
            var root = UIFactory.CreateScreenRoot(canvas, "Deck");

            var back = BuildHeader(root, "deck.title", out _);
            BuildCurrencyBar(root);

            // Abas dos 3 slots de deck.
            var slotRow = UIFactory.CreateRect(root, "SlotRow");
            UIFactory.AnchorTop(slotRow, 300f, 90f, 30f);
            UIFactory.AddHorizontalLayout(slotRow, 16f, null, controlSize: true);

            var slotButtons = new Button[3];
            var slotLabels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                slotButtons[i] = UIFactory.CreateButton(slotRow, $"Slot{i + 1}", null,
                    CardVisualPalette.PanelLight, 32, out var label);
                label.text = $"Deck {i + 1}";
                slotLabels[i] = label;
            }

            var activeLabel = UIFactory.CreateLabel(root, "ActiveDeck", string.Empty, 26,
                TextAlignmentOptions.Center, CardVisualPalette.Accent);
            UIFactory.AnchorTop((RectTransform)activeLabel.transform, 400f, 40f, 30f);

            // Deck em edição: uma fileira de 5 cartas.
            var deckRow = UIFactory.CreateRect(root, "DeckRow");
            UIFactory.AnchorTop(deckRow, 450f, 240f, 20f);
            UIFactory.AddHorizontalLayout(deckRow, 10f);
            deckRow.gameObject.AddComponent<MythicTrineDuel.Utils.CardRowFitter>().MaxScale = 0.82f;

            var count = UIFactory.CreateLabel(root, "Count", "0/5", 30,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.AnchorTop((RectTransform)count.transform, 700f, 40f, 30f);

            var collectionLabel = UIFactory.CreateLocalizedLabel(root, "CollectionTitle", "deck.collection", 32,
                TextAlignmentOptions.Left, CardVisualPalette.TextMuted);
            UIFactory.AnchorTop((RectTransform)collectionLabel.transform, 750f, 44f, 34f);

            var collection = UIFactory.CreateScrollView(root, "Collection", out _, grid: true,
                cellSize: new Vector2(200f, 260f), columns: 4, spacing: 14f);
            UIFactory.AnchorFill((RectTransform)collection.parent.parent, top: 800f, bottom: 220f, sideMargin: 26f);

            var message = UIFactory.CreateLabel(root, "Message", string.Empty, 26,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.AnchorBottom((RectTransform)message.transform, 160f, 50f, 30f);

            var actionRow = UIFactory.CreateRect(root, "Actions");
            UIFactory.AnchorBottom(actionRow, 30f, 110f, 30f);
            UIFactory.AddHorizontalLayout(actionRow, 20f, null, controlSize: true);

            var save = UIFactory.CreateButton(actionRow, "SaveButton", "deck.save", CardVisualPalette.Accent, 34, out var saveLabel);
            saveLabel.color = new Color(0.1f, 0.09f, 0.07f);
            var setActive = UIFactory.CreateButton(actionRow, "SetActiveButton", "deck.setactive",
                CardVisualPalette.PanelLight, 34);

            var cardPrefab = AssetDatabase.LoadAssetAtPath<CardView>(PrefabBuilder.CardPrefabPath);
            var detail = BuildCardDetailPanel(root);

            var controller = new GameObject("DeckController");
            controller.transform.SetParent(root, false);
            controller.AddComponent<DeckScreen>().EditorWire(collection, deckRow, cardPrefab, slotButtons,
                slotLabels, save, setActive, back, count, message, activeLabel, detail);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        // ------------------------------------------------------------------ Loja

        public static void BuildShop(string scenePath)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var canvas = UIFactory.CreateCanvas();
            var root = UIFactory.CreateScreenRoot(canvas, "Shop");

            var back = BuildHeader(root, "shop.title", out _);
            BuildCurrencyBar(root);

            var catalog = UIFactory.CreateScrollView(root, "Catalog", out _, grid: true,
                cellSize: new Vector2(300f, 420f), columns: 3, spacing: 16f);
            UIFactory.AnchorFill((RectTransform)catalog.parent.parent, top: 300f, bottom: 140f, sideMargin: 24f);

            var message = UIFactory.CreateLabel(root, "Message", string.Empty, 28,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.AnchorBottom((RectTransform)message.transform, 60f, 60f, 30f);

            var entryPrefab = AssetDatabase.LoadAssetAtPath<ShopCardEntry>(PrefabBuilder.ShopEntryPrefabPath);
            var detail = BuildCardDetailPanel(root);

            var controller = new GameObject("ShopController");
            controller.transform.SetParent(root, false);
            controller.AddComponent<ShopScreen>().EditorWire(catalog, entryPrefab, message, back, detail);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        /// <summary>
        /// Carta em tela cheia. O fundo escuro é um botão que ocupa a tela inteira, então
        /// tocar fora da carta fecha — é o gesto que a maioria tenta antes de procurar o botão.
        /// </summary>
        private static CardDetailPanel BuildCardDetailPanel(RectTransform root)
        {
            var overlay = UIFactory.CreateRect(root, "CardDetailPanel");
            UIFactory.Stretch(overlay);

            var group = overlay.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var backdrop = UIFactory.CreateButton(overlay, "Backdrop", null,
                new Color(0.03f, 0.03f, 0.05f, 0.94f), 1);
            UIFactory.Stretch((RectTransform)backdrop.transform);

            // Preenchimento liso: o sprite fatiado do botão padrão deixaria cantos arredondados
            // visíveis num retângulo que cobre a tela inteira.
            if (backdrop.targetGraphic is Image backdropImage)
            {
                backdropImage.sprite = null;
                backdropImage.type = Image.Type.Simple;
            }

            var cardPrefab = AssetDatabase.LoadAssetAtPath<CardView>(PrefabBuilder.CardPrefabPath);
            var card = (CardView)PrefabUtility.InstantiatePrefab(cardPrefab);
            var cardRect = (RectTransform)card.transform;
            cardRect.SetParent(overlay, false);
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = new Vector2(0f, 120f);
            // 620×806 mantém a proporção 200×260 do prefab, ocupando quase a largura da tela.
            UIFactory.SetSize(cardRect, 620f, 806f);

            var name = UIFactory.CreateLabel(overlay, "Name", string.Empty, 62,
                TextAlignmentOptions.Center, CardVisualPalette.TextPrimary);
            UIFactory.AnchorTop((RectTransform)name.transform, 150f, 80f, 40f);
            name.fontStyle = FontStyles.Bold;

            var subtitle = UIFactory.CreateLabel(overlay, "Subtitle", string.Empty, 34,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.AnchorTop((RectTransform)subtitle.transform, 232f, 48f, 40f);

            var status = UIFactory.CreateLabel(overlay, "Status", string.Empty, 40,
                TextAlignmentOptions.Center, CardVisualPalette.Accent);
            UIFactory.AnchorBottom((RectTransform)status.transform, 200f, 56f, 40f);

            var close = UIFactory.CreateButton(overlay, "CloseButton", "common.close",
                CardVisualPalette.PanelLight, 40);
            UIFactory.AnchorBottom((RectTransform)close.transform, 70f, 100f, 120f);

            var panel = overlay.gameObject.AddComponent<CardDetailPanel>();
            panel.EditorWire(group, card, name, subtitle, status, close, backdrop);
            return panel;
        }

        // ------------------------------------------------------------------ blocos comuns

        /// <summary>Cabeçalho padrão das telas internas: título centralizado + botão voltar.</summary>
        private static Button BuildHeader(RectTransform root, string titleKey, out TMP_Text titleLabel)
        {
            var header = UIFactory.CreateRect(root, "Header");
            UIFactory.AnchorTop(header, 40f, 110f, 30f);

            titleLabel = UIFactory.CreateLocalizedLabel(header, "Title", titleKey, 56,
                TextAlignmentOptions.Center, CardVisualPalette.Accent);
            UIFactory.Stretch((RectTransform)titleLabel.transform);
            titleLabel.fontStyle = FontStyles.Bold;

            var back = UIFactory.CreateButton(header, "BackButton", "common.back", CardVisualPalette.PanelLight, 28);
            var backRect = (RectTransform)back.transform;
            backRect.anchorMin = new Vector2(0f, 0.5f);
            backRect.anchorMax = new Vector2(0f, 0.5f);
            backRect.pivot = new Vector2(0f, 0.5f);
            backRect.anchoredPosition = new Vector2(0f, 0f);
            UIFactory.SetSize(backRect, 170f, 80f);

            return back;
        }

        /// <summary>Barra de saldo (moedas e XP) no topo direito. Reage sozinha a OnCurrencyChanged.</summary>
        private static void BuildCurrencyBar(RectTransform root)
        {
            var bar = UIFactory.CreatePanel(root, "CurrencyBar", CardVisualPalette.Panel);
            UIFactory.AnchorTop(bar.rectTransform, 160f, 80f, 30f);

            var coinIcon = UIFactory.CreateImage(bar.rectTransform, "CoinIcon", CardVisualPalette.Accent, UIFactory.CircleSprite);
            coinIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            coinIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            coinIcon.rectTransform.anchoredPosition = new Vector2(46f, 0f);
            UIFactory.SetSize(coinIcon.rectTransform, 40f, 40f);

            var coins = UIFactory.CreateLabel(bar.rectTransform, "Coins", "0", 34, TextAlignmentOptions.Left);
            var coinsRect = (RectTransform)coins.transform;
            UIFactory.Stretch(coinsRect);
            coinsRect.offsetMin = new Vector2(78f, 0f);
            coinsRect.offsetMax = new Vector2(-400f, 0f);

            var xpCaption = UIFactory.CreateLocalizedLabel(bar.rectTransform, "XpCaption", "common.xp", 28,
                TextAlignmentOptions.Right, CardVisualPalette.TextMuted);
            var xpCaptionRect = (RectTransform)xpCaption.transform;
            UIFactory.Stretch(xpCaptionRect);
            xpCaptionRect.offsetMin = new Vector2(0f, 0f);
            xpCaptionRect.offsetMax = new Vector2(-210f, 0f);

            var xp = UIFactory.CreateLabel(bar.rectTransform, "Xp", "0", 34, TextAlignmentOptions.Right);
            var xpRect = (RectTransform)xp.transform;
            UIFactory.Stretch(xpRect);
            xpRect.offsetMax = new Vector2(-30f, 0f);

            bar.gameObject.AddComponent<CurrencyHud>().EditorWire(coins, xp);
        }
    }
}
