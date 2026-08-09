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
    /// Treinamento (GDD §9): tutorial guiado e duelo livre contra bot fácil.
    /// O duelo livre é o sandbox onde o jogador testa um deck antes de arriscar no Arcade.
    /// </summary>
    public class TrainingScreen : MonoBehaviour
    {
        [SerializeField] private Button tutorialButton;
        [SerializeField] private Button freeDuelButton;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text tutorialStatusLabel;
        [SerializeField] private TMP_Text messageLabel;

        private void Awake()
        {
            if (tutorialButton != null) tutorialButton.onClick.AddListener(StartTutorial);
            if (freeDuelButton != null) freeDuelButton.onClick.AddListener(StartFreeDuel);
            if (backButton != null) backButton.onClick.AddListener(SceneRouter.GoMainMenu);
        }

        private void Start()
        {
            var player = PlayerDataManager.Instance;
            bool done = player != null && player.Data.tutorialCompleted;

            if (tutorialStatusLabel != null)
            {
                tutorialStatusLabel.text = done ? Loc.T("training.tutorialdone") : string.Empty;
                tutorialStatusLabel.color = CardVisualPalette.Positive;
            }

            messageLabel.SetLocalized("training.hint", CardVisualPalette.TextMuted);
        }

        private void StartTutorial()
        {
            DuelSetupHolder.Set(new DuelSetup { mode = DuelMode.Tutorial });
            SceneRouter.GoDuel();
        }

        private void StartFreeDuel()
        {
            var player = PlayerDataManager.Instance;
            var config = GameConfig.Instance;
            if (player == null || config == null || config.cardDatabase == null) return;

            var playerIds = player.GetActiveDeckIds();
            if (playerIds == null)
            {
                messageLabel.SetLocalized("arcade.nodeck", CardVisualPalette.Danger);
                return;
            }

            var setup = new DuelSetup
            {
                mode = DuelMode.Training,
                playerCardIds = playerIds,
                opponentCardIds = SparringDeckBuilder.Build(config.cardDatabase, playerIds),
                botDifficulty = 0
            };

            DuelSetupHolder.Set(setup);
            SceneRouter.GoDuel();
        }

#if UNITY_EDITOR
        public void EditorWire(Button tutorial, Button freeDuel, Button back, TMP_Text status, TMP_Text message)
        {
            tutorialButton = tutorial;
            freeDuelButton = freeDuel;
            backButton = back;
            tutorialStatusLabel = status;
            messageLabel = message;
        }
#endif
    }
}
