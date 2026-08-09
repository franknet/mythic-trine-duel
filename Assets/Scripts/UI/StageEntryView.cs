using MythicTrineDuel.Data;
using MythicTrineDuel.Localization;
using MythicTrineDuel.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.UI
{
    /// <summary>Um estágio na lista do Arcade, com estado bloqueado / disponível / concluído.</summary>
    public class StageEntryView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text numberLabel;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text statusLabel;

        private StageData _stage;
        private System.Action<StageData> _onSelected;

        private void Awake()
        {
            if (button != null) button.onClick.AddListener(() => _onSelected?.Invoke(_stage));
        }

        public void Bind(StageData stage, System.Action<StageData> onSelected)
        {
            _stage = stage;
            _onSelected = onSelected;
            Refresh();
        }

        public void Refresh()
        {
            if (_stage == null) return;

            var arcade = ArcadeProgressManager.Instance;
            bool unlocked = arcade != null && arcade.IsUnlocked(_stage);
            bool cleared = arcade != null && arcade.IsCleared(_stage);

            if (numberLabel != null) numberLabel.text = _stage.stageNumberInSession.ToString();

            if (nameLabel != null)
            {
                nameLabel.text = unlocked ? _stage.stageName : Loc.T("common.locked");
                nameLabel.color = unlocked ? CardVisualPalette.TextPrimary : CardVisualPalette.TextMuted;
            }

            if (statusLabel != null)
            {
                if (cleared) statusLabel.text = Loc.T("arcade.cleared");
                else if (_stage.stageType == StageType.God) statusLabel.text = Loc.T("arcade.god");
                else if (_stage.stageType == StageType.SemiGod) statusLabel.text = Loc.T("arcade.semigod");
                else statusLabel.text = string.Empty;

                statusLabel.color = cleared ? CardVisualPalette.Positive : CardVisualPalette.Accent;
            }

            if (background != null)
            {
                background.color = !unlocked
                    ? CardVisualPalette.Panel
                    : (cleared ? CardVisualPalette.PanelLight : CardVisualPalette.ForMythology(_stage.mythology) * 0.6f);
            }

            if (button != null) button.interactable = unlocked;
        }

#if UNITY_EDITOR
        public void EditorWire(Button btn, Image bg, TMP_Text number, TMP_Text name, TMP_Text status)
        {
            button = btn;
            background = bg;
            numberLabel = number;
            nameLabel = name;
            statusLabel = status;
        }
#endif
    }
}
