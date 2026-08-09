using MythicTrineDuel.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.UI
{
    /// <summary>Menu principal: os quatro destinos do GDD §2.</summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] private Button arcadeButton;
        [SerializeField] private Button trainingButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button deckButton;

        private void Awake()
        {
            if (arcadeButton != null) arcadeButton.onClick.AddListener(SceneRouter.GoArcade);
            if (trainingButton != null) trainingButton.onClick.AddListener(SceneRouter.GoTraining);
            if (shopButton != null) shopButton.onClick.AddListener(SceneRouter.GoShop);
            if (deckButton != null) deckButton.onClick.AddListener(SceneRouter.GoDeck);
        }

#if UNITY_EDITOR
        public void EditorWire(Button arcade, Button training, Button shop, Button deck)
        {
            arcadeButton = arcade;
            trainingButton = training;
            shopButton = shop;
            deckButton = deck;
        }
#endif
    }
}
