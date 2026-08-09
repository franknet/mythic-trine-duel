using MythicTrineDuel.Localization;
using MythicTrineDuel.UI;
using MythicTrineDuel.Utils;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MythicTrineDuel.EditorTools
{
    /// <summary>
    /// Helpers de construção de UI usados por todos os builders de cena. Concentrar a criação
    /// aqui garante que todas as telas fiquem com a mesma cara e o mesmo comportamento de escala.
    /// </summary>
    public static class UIFactory
    {
        /// <summary>Resolução de referência: retrato 1080×1920, o formato mais comum em celular.</summary>
        public static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

        private static Sprite _panelSprite;
        private static Sprite _frameSprite;
        private static Sprite _circleSprite;
        private static TMP_FontAsset _font;

        public static Sprite PanelSprite =>
            _panelSprite != null ? _panelSprite : (_panelSprite = Load(PlaceholderArtGenerator.PanelSprite));

        public static Sprite FrameSprite =>
            _frameSprite != null ? _frameSprite : (_frameSprite = Load(PlaceholderArtGenerator.FrameSprite));

        public static Sprite CircleSprite =>
            _circleSprite != null ? _circleSprite : (_circleSprite = Load(PlaceholderArtGenerator.CircleSprite));

        private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        /// <summary>Fonte padrão do TMP. Fica em cache porque cada label criado precisa dela.</summary>
        public static TMP_FontAsset Font
        {
            get
            {
                if (_font != null) return _font;

                if (TMP_Settings.instance != null) _font = TMP_Settings.defaultFontAsset;
                if (_font == null)
                {
                    _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                        "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                }
                return _font;
            }
        }

        public static void ResetCache()
        {
            _panelSprite = null;
            _frameSprite = null;
            _circleSprite = null;
            _font = null;
        }

        // ------------------------------------------------------------------ estrutura de cena

        /// <summary>Cria a raiz de uma tela: Canvas escalado para retrato, câmera 2D e EventSystem.</summary>
        public static Canvas CreateCanvas(string name = "UICanvas")
        {
            var cameraGo = new GameObject("Main Camera", typeof(Camera));
            var camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = CardVisualPalette.Background;
            camera.orthographic = true;
            cameraGo.tag = "MainCamera";

            var canvasGo = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            // 0.5 divide o ajuste entre largura e altura: telas mais largas ou mais altas
            // que a referência degradam de forma equilibrada, sem cortar o tabuleiro.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            CreateEventSystem();
            return canvas;
        }

        /// <summary>
        /// EventSystem com o módulo do novo Input System. O projeto está em
        /// "Input System Package (New)", então o StandaloneInputModule legado não funcionaria.
        /// </summary>
        public static void CreateEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        /// <summary>Fundo da tela + container respeitando a área segura (notch, barra de gestos).</summary>
        public static RectTransform CreateScreenRoot(Canvas canvas, string name = "Screen")
        {
            var background = CreateImage(canvas.transform, "Background", CardVisualPalette.Background, null);
            Stretch(background.rectTransform);

            var root = CreateRect(canvas.transform, name);
            Stretch(root);
            root.gameObject.AddComponent<SafeAreaFitter>();
            return root;
        }

        // ------------------------------------------------------------------ blocos básicos

        public static RectTransform CreateRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        public static Image CreateImage(Transform parent, string name, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);

            var image = go.GetComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.type = sprite != null && sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        public static Image CreatePanel(Transform parent, string name, Color color)
        {
            return CreateImage(parent, name, color, PanelSprite);
        }

        public static TMP_Text CreateLabel(Transform parent, string name, string text, int fontSize,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);

            var label = go.AddComponent<TextMeshProUGUI>();
            if (Font != null) label.font = Font;
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color ?? CardVisualPalette.TextPrimary;
            label.raycastTarget = false;
            label.enableWordWrapping = true;
            return label;
        }

        /// <summary>Label ligado a uma chave de localização — o texto vem da tabela em runtime.</summary>
        public static TMP_Text CreateLocalizedLabel(Transform parent, string name, string key, int fontSize,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, Color? color = null)
        {
            var label = CreateLabel(parent, name, Loc.T(key), fontSize, alignment, color);
            label.gameObject.AddComponent<LocalizedLabel>().Key = key;
            return label;
        }

        /// <summary>
        /// Botão com rótulo localizado. A altura mínima de 96px na referência 1080×1920
        /// mantém o alvo de toque acima do mínimo recomendado em mobile.
        /// </summary>
        public static Button CreateButton(Transform parent, string name, string localizationKey,
            Color color, int fontSize, out TMP_Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(420f, 110f);

            var image = go.GetComponent<Image>();
            image.sprite = PanelSprite;
            image.type = Image.Type.Sliced;
            image.color = color;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            label = string.IsNullOrEmpty(localizationKey)
                ? CreateLabel(rect, "Label", string.Empty, fontSize)
                : CreateLocalizedLabel(rect, "Label", localizationKey, fontSize);
            Stretch((RectTransform)label.transform, 16f);

            return button;
        }

        public static Button CreateButton(Transform parent, string name, string localizationKey, Color color,
            int fontSize = 42)
        {
            return CreateButton(parent, name, localizationKey, color, fontSize, out _);
        }

        // ------------------------------------------------------------------ layout

        /// <summary>Lista com rolagem vertical. Devolve o container onde os itens devem ser instanciados.</summary>
        public static RectTransform CreateScrollView(Transform parent, string name, out ScrollRect scrollRect,
            bool grid, Vector2 cellSize = default, int columns = 3, float spacing = 16f)
        {
            var root = CreateRect(parent, name);
            var image = root.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.18f);
            image.sprite = PanelSprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;

            scrollRect = root.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 30f;

            var viewport = CreateRect(root, "Viewport");
            Stretch(viewport, 8f);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var content = CreateRect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, 0f);
            content.offsetMax = new Vector2(0f, 0f);

            if (grid)
            {
                var layout = content.gameObject.AddComponent<GridLayoutGroup>();
                layout.cellSize = cellSize == default ? new Vector2(200f, 280f) : cellSize;
                layout.spacing = new Vector2(spacing, spacing);
                layout.padding = new RectOffset(16, 16, 16, 16);
                layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                layout.constraintCount = columns;
                layout.childAlignment = TextAnchor.UpperCenter;
            }
            else
            {
                var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = spacing;
                layout.padding = new RectOffset(16, 16, 16, 16);
                layout.childControlHeight = false;
                layout.childControlWidth = true;
                layout.childForceExpandHeight = false;
                layout.childForceExpandWidth = true;
            }

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = content;
            return content;
        }

        public static HorizontalLayoutGroup AddHorizontalLayout(RectTransform rect, float spacing,
            RectOffset padding = null, bool controlSize = false)
        {
            var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = controlSize;
            layout.childControlHeight = controlSize;
            layout.childForceExpandWidth = controlSize;
            layout.childForceExpandHeight = controlSize;
            return layout;
        }

        public static VerticalLayoutGroup AddVerticalLayout(RectTransform rect, float spacing,
            RectOffset padding = null, bool controlSize = false)
        {
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = controlSize;
            layout.childControlHeight = controlSize;
            layout.childForceExpandWidth = controlSize;
            layout.childForceExpandHeight = controlSize;
            return layout;
        }

        // ------------------------------------------------------------------ âncoras

        public static void Stretch(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        /// <summary>Ancora o retângulo numa faixa horizontal, medindo do topo (top) para baixo.</summary>
        public static void AnchorTop(RectTransform rect, float top, float height, float sideMargin = 0f)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(sideMargin, -top - height);
            rect.offsetMax = new Vector2(-sideMargin, -top);
        }

        /// <summary>Ancora o retângulo numa faixa horizontal, medindo da base para cima.</summary>
        public static void AnchorBottom(RectTransform rect, float bottom, float height, float sideMargin = 0f)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(sideMargin, bottom);
            rect.offsetMax = new Vector2(-sideMargin, bottom + height);
        }

        /// <summary>Preenche o espaço entre uma margem superior e uma inferior.</summary>
        public static void AnchorFill(RectTransform rect, float top, float bottom, float sideMargin = 0f)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(sideMargin, bottom);
            rect.offsetMax = new Vector2(-sideMargin, -top);
        }

        public static void SetSize(RectTransform rect, float width, float height)
        {
            rect.sizeDelta = new Vector2(width, height);
        }

        /// <summary>Garante que o item participe de layouts com tamanho fixo (listas verticais).</summary>
        public static LayoutElement SetLayoutSize(GameObject go, float minHeight, float preferredHeight = -1f)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.minHeight = minHeight;
            element.preferredHeight = preferredHeight > 0f ? preferredHeight : minHeight;
            return element;
        }
    }
}
