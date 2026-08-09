using System.Collections.Generic;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using MythicTrineDuel.Localization;
using MythicTrineDuel.Managers;
using MythicTrineDuel.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.UI
{
    /// <summary>
    /// Lista de estágios do Arcade. O MVP entrega a Sessão 1 da mitologia Grega completa
    /// (8 duelos + semi-deus + deus), que é a fatia vertical pedida pelo roadmap.
    /// </summary>
    public class ArcadeScreen : MonoBehaviour
    {
        [SerializeField] private Mythology mythology = Mythology.Greek;
        [SerializeField] private int sessionNumber = 1;

        [SerializeField] private RectTransform stageContainer;
        [SerializeField] private StageEntryView entryPrefab;
        [SerializeField] private TMP_Text sessionLabel;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private Button backButton;

        [Header("Detalhe do estágio")]
        [SerializeField] private GameObject detailPanel;
        [SerializeField] private TMP_Text detailTitle;
        [SerializeField] private TMP_Text detailInfo;
        [SerializeField] private CardView detailDropPreview;
        [SerializeField] private Button playButton;
        [SerializeField] private Button closeDetailButton;

        private readonly List<StageEntryView> _entries = new List<StageEntryView>();
        private StageData _selected;

        private void Awake()
        {
            if (backButton != null) backButton.onClick.AddListener(SceneRouter.GoMainMenu);
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (closeDetailButton != null) closeDetailButton.onClick.AddListener(CloseDetail);
        }

        private void Start()
        {
            if (sessionLabel != null)
                sessionLabel.text = $"{Loc.Mythology(mythology)} · {Loc.T("arcade.session", sessionNumber)}";

            BuildStageList();
            CloseDetail();
        }

        private void BuildStageList()
        {
            var arcade = ArcadeProgressManager.Instance;
            if (arcade == null || stageContainer == null || entryPrefab == null) return;

            ViewList.Rebuild(_entries, entryPrefab, stageContainer,
                arcade.GetSession(mythology, sessionNumber),
                (entry, stage) => entry.Bind(stage, OnStageSelected));
        }

        private void OnStageSelected(StageData stage)
        {
            if (stage == null) return;
            _selected = stage;

            if (detailPanel != null) detailPanel.SetActive(true);
            if (detailTitle != null) detailTitle.text = stage.stageName;

            if (detailInfo != null)
            {
                string info = Loc.T("arcade.stage", stage.stageNumberInSession);
                if (stage.HasDrop)
                    info += $"\n{Loc.T("arcade.dropchance", Mathf.RoundToInt(stage.dropChancePercent))}";
                detailInfo.text = info;
            }

            if (detailDropPreview != null)
            {
                bool showDrop = stage.HasDrop && stage.dropCard != null;
                detailDropPreview.gameObject.SetActive(showDrop);

                if (showDrop)
                {
                    var player = PlayerDataManager.Instance;
                    bool owned = player != null && player.Data.OwnsCard(stage.dropCard.cardId);

                    // A recompensa do boss fica em silhueta até cair de verdade — mantém o incentivo.
                    if (owned) detailDropPreview.Bind(stage.dropCard);
                    else detailDropPreview.BindSilhouette(stage.dropCard);
                }
            }
        }

        private void CloseDetail()
        {
            _selected = null;
            if (detailPanel != null) detailPanel.SetActive(false);
        }

        private void OnPlayClicked()
        {
            var arcade = ArcadeProgressManager.Instance;
            if (arcade == null || _selected == null) return;

            if (!arcade.TryBuildDuelSetup(_selected, out var setup))
            {
                messageLabel.SetLocalized("arcade.nodeck", CardVisualPalette.Danger);
                return;
            }

            DuelSetupHolder.Set(setup);
            SceneRouter.GoDuel();
        }

#if UNITY_EDITOR
        public void EditorWire(RectTransform container, StageEntryView prefab, TMP_Text session,
            TMP_Text message, Button back, GameObject detail, TMP_Text title, TMP_Text info,
            CardView dropPreview, Button play, Button closeDetail)
        {
            stageContainer = container;
            entryPrefab = prefab;
            sessionLabel = session;
            messageLabel = message;
            backButton = back;
            detailPanel = detail;
            detailTitle = title;
            detailInfo = info;
            detailDropPreview = dropPreview;
            playButton = play;
            closeDetailButton = closeDetail;
        }
#endif
    }
}
