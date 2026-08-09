using System.IO;
using MythicTrineDuel.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.EditorTools
{
    /// <summary>
    /// Constrói os prefabs reutilizáveis do jogo. São prefabs Unity de verdade — depois de
    /// gerados dá para abrir e ajustar no Inspector normalmente; regerar sobrescreve.
    /// </summary>
    public static class PrefabBuilder
    {
        public const string PrefabRoot = "Assets/Prefabs";
        public const string CardPrefabPath = PrefabRoot + "/Cards/CardView.prefab";
        public const string CellPrefabPath = PrefabRoot + "/Board/BoardCell.prefab";
        public const string ShopEntryPrefabPath = PrefabRoot + "/UI/ShopCardEntry.prefab";
        public const string StageEntryPrefabPath = PrefabRoot + "/UI/StageEntry.prefab";

        public static void GenerateAll()
        {
            Directory.CreateDirectory(PrefabRoot + "/Cards");
            Directory.CreateDirectory(PrefabRoot + "/Board");
            Directory.CreateDirectory(PrefabRoot + "/UI");

            var card = BuildCardPrefab();
            BuildBoardCellPrefab();
            BuildShopEntryPrefab(card);
            BuildStageEntryPrefab();

            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ carta

        private static CardView BuildCardPrefab()
        {
            var root = new GameObject("CardView", typeof(RectTransform), typeof(CanvasGroup));
            var rect = root.GetComponent<RectTransform>();
            UIFactory.SetSize(rect, 200f, 260f);

            // Fundo captura o toque; os elementos internos ficam com raycast desligado.
            var background = UIFactory.CreateImage(rect, "Background", CardVisualPalette.Panel, UIFactory.PanelSprite);
            UIFactory.Stretch(background.rectTransform);
            background.raycastTarget = true;

            var artwork = UIFactory.CreateImage(rect, "Artwork", Color.white, null);
            UIFactory.Stretch(artwork.rectTransform, 12f);
            artwork.preserveAspect = false;

            var ownerTint = UIFactory.CreateImage(rect, "OwnerTint", new Color(1f, 1f, 1f, 0.35f), UIFactory.PanelSprite);
            UIFactory.Stretch(ownerTint.rectTransform, 8f);

            var frame = UIFactory.CreateImage(rect, "Frame", Color.white, UIFactory.FrameSprite);
            UIFactory.Stretch(frame.rectTransform);

            var selection = UIFactory.CreateImage(rect, "Selection", CardVisualPalette.HighlightCell, UIFactory.FrameSprite);
            UIFactory.Stretch(selection.rectTransform, -6f);
            selection.enabled = false;

            // Tamanho fixo em vez de auto-size: a carta tem 200×260 fixos e o auto-size faria
            // um solve iterativo de fonte a cada Bind — caro numa grade de 40 cartas.
            var nameLabel = UIFactory.CreateLabel(rect, "Name", "Carta", 20, TextAlignmentOptions.Center);
            UIFactory.AnchorTop((RectTransform)nameLabel.transform, 8f, 40f, 14f);

            var footer = UIFactory.CreateLabel(rect, "Footer", string.Empty, 15,
                TextAlignmentOptions.Center, CardVisualPalette.TextMuted);
            UIFactory.AnchorBottom((RectTransform)footer.transform, 8f, 26f, 10f);

            // Os quatro valores ficam nas bordas correspondentes — é a leitura mais rápida em jogo.
            var north = CreateSideLabel(rect, "North", new Vector2(0.5f, 1f), new Vector2(0f, -46f));
            var south = CreateSideLabel(rect, "South", new Vector2(0.5f, 0f), new Vector2(0f, 46f));
            var east = CreateSideLabel(rect, "East", new Vector2(1f, 0.5f), new Vector2(-34f, 0f));
            var west = CreateSideLabel(rect, "West", new Vector2(0f, 0.5f), new Vector2(34f, 0f));

            // Véu escuro por cima de tudo — inclusive dos números — para a carta não adquirida
            // ficar visivelmente mais apagada sem esconder nenhuma informação. Criado por
            // último de propósito: a ordem na hierarquia é a ordem de desenho.
            var dim = UIFactory.CreateImage(rect, "DimOverlay", new Color(0f, 0f, 0f, 0.58f), UIFactory.PanelSprite);
            UIFactory.Stretch(dim.rectTransform);
            dim.enabled = false;

            var view = root.AddComponent<CardView>();
            view.EditorWire(frame, artwork, ownerTint, selection, nameLabel,
                north, south, east, west, footer, dim, root.GetComponent<CanvasGroup>());

            var prefab = SavePrefab(root, CardPrefabPath);
            return prefab.GetComponent<CardView>();
        }

        private static TMP_Text CreateSideLabel(RectTransform parent, string name, Vector2 anchor, Vector2 offset)
        {
            var badge = UIFactory.CreateImage(parent, name, new Color(0f, 0f, 0f, 0.55f), UIFactory.CircleSprite);
            var badgeRect = badge.rectTransform;
            badgeRect.anchorMin = anchor;
            badgeRect.anchorMax = anchor;
            badgeRect.pivot = new Vector2(0.5f, 0.5f);
            badgeRect.anchoredPosition = offset;
            UIFactory.SetSize(badgeRect, 52f, 52f);

            var label = UIFactory.CreateLabel(badgeRect, "Value", "1", 32, TextAlignmentOptions.Center);
            UIFactory.Stretch((RectTransform)label.transform);
            label.fontStyle = FontStyles.Bold;
            return label;
        }

        // ------------------------------------------------------------------ casa do tabuleiro

        private static void BuildBoardCellPrefab()
        {
            var root = new GameObject("BoardCell", typeof(RectTransform));
            var rect = root.GetComponent<RectTransform>();
            UIFactory.SetSize(rect, 200f, 260f);

            var background = UIFactory.CreateImage(rect, "Background", CardVisualPalette.EmptyCell, UIFactory.PanelSprite);
            UIFactory.Stretch(background.rectTransform);
            background.raycastTarget = true;

            var highlight = UIFactory.CreateImage(rect, "Highlight", CardVisualPalette.HighlightCell, UIFactory.FrameSprite);
            UIFactory.Stretch(highlight.rectTransform);
            highlight.enabled = false;

            var anchor = UIFactory.CreateRect(rect, "CardAnchor");
            UIFactory.Stretch(anchor);

            root.AddComponent<BoardCellView>().EditorWire(background, highlight, anchor);
            SavePrefab(root, CellPrefabPath);
        }

        // ------------------------------------------------------------------ item de loja

        private static void BuildShopEntryPrefab(CardView cardPrefab)
        {
            var root = new GameObject("ShopCardEntry", typeof(RectTransform));
            var rect = root.GetComponent<RectTransform>();
            UIFactory.SetSize(rect, 300f, 420f);

            var background = UIFactory.CreateImage(rect, "Background", CardVisualPalette.Panel, UIFactory.PanelSprite);
            UIFactory.Stretch(background.rectTransform);

            var cardInstance = (CardView)PrefabUtility.InstantiatePrefab(cardPrefab);
            var cardRect = (RectTransform)cardInstance.transform;
            cardRect.SetParent(rect, false);
            cardRect.anchorMin = new Vector2(0.5f, 1f);
            cardRect.anchorMax = new Vector2(0.5f, 1f);
            cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.anchoredPosition = new Vector2(0f, -12f);
            UIFactory.SetSize(cardRect, 260f, 300f);

            var priceRow = UIFactory.CreateRect(rect, "PriceRow");
            UIFactory.AnchorBottom(priceRow, 74f, 34f, 16f);

            var coin = UIFactory.CreateImage(priceRow, "CoinIcon", CardVisualPalette.Accent, UIFactory.CircleSprite);
            coin.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            coin.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            coin.rectTransform.anchoredPosition = new Vector2(24f, 0f);
            UIFactory.SetSize(coin.rectTransform, 28f, 28f);

            var price = UIFactory.CreateLabel(priceRow, "Price", "0", 28, TextAlignmentOptions.Left);
            UIFactory.Stretch((RectTransform)price.transform);
            ((RectTransform)price.transform).offsetMin = new Vector2(46f, 0f);

            var buy = UIFactory.CreateButton(rect, "BuyButton", "shop.buy", CardVisualPalette.Accent, 26, out var buyLabel);
            UIFactory.AnchorBottom((RectTransform)buy.transform, 14f, 54f, 16f);
            buyLabel.color = new Color(0.1f, 0.09f, 0.07f);

            root.AddComponent<ShopCardEntry>().EditorWire(cardInstance, price, buy, buyLabel);
            SavePrefab(root, ShopEntryPrefabPath);
        }

        // ------------------------------------------------------------------ item de estágio

        private static void BuildStageEntryPrefab()
        {
            var root = new GameObject("StageEntry", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = root.GetComponent<RectTransform>();
            UIFactory.SetSize(rect, 900f, 120f);
            UIFactory.SetLayoutSize(root, 120f);

            var background = root.GetComponent<Image>();
            background.sprite = UIFactory.PanelSprite;
            background.type = Image.Type.Sliced;
            background.color = CardVisualPalette.Panel;

            var button = root.GetComponent<Button>();
            button.targetGraphic = background;

            var numberBadge = UIFactory.CreateImage(rect, "NumberBadge", CardVisualPalette.PanelLight, UIFactory.CircleSprite);
            numberBadge.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            numberBadge.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            numberBadge.rectTransform.anchoredPosition = new Vector2(64f, 0f);
            UIFactory.SetSize(numberBadge.rectTransform, 76f, 76f);

            var number = UIFactory.CreateLabel(numberBadge.rectTransform, "Number", "1", 38);
            UIFactory.Stretch((RectTransform)number.transform);
            number.fontStyle = FontStyles.Bold;

            var name = UIFactory.CreateLabel(rect, "Name", "Estágio", 34, TextAlignmentOptions.Left);
            var nameRect = (RectTransform)name.transform;
            nameRect.anchorMin = new Vector2(0f, 0.5f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.offsetMin = new Vector2(124f, 0f);
            nameRect.offsetMax = new Vector2(-24f, -14f);

            var status = UIFactory.CreateLabel(rect, "Status", string.Empty, 24,
                TextAlignmentOptions.Left, CardVisualPalette.Accent);
            var statusRect = (RectTransform)status.transform;
            statusRect.anchorMin = new Vector2(0f, 0f);
            statusRect.anchorMax = new Vector2(1f, 0.5f);
            statusRect.offsetMin = new Vector2(124f, 14f);
            statusRect.offsetMax = new Vector2(-24f, 0f);

            root.AddComponent<StageEntryView>().EditorWire(button, background, number, name, status);
            SavePrefab(root, StageEntryPrefabPath);
        }

        // ------------------------------------------------------------------ persistência

        private static GameObject SavePrefab(GameObject instance, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return prefab;
        }
    }
}
