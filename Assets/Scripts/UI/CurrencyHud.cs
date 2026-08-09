using MythicTrineDuel.Managers;
using TMPro;
using UnityEngine;

namespace MythicTrineDuel.UI
{
    /// <summary>Saldo de moedas e XP no topo das telas. Reage aos eventos do PlayerDataManager.</summary>
    public class CurrencyHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text coinsLabel;
        [SerializeField] private TMP_Text xpLabel;

        private void OnEnable()
        {
            var player = PlayerDataManager.Instance;
            if (player != null) player.OnCurrencyChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            var player = PlayerDataManager.Instance;
            if (player != null) player.OnCurrencyChanged -= Refresh;
        }

        public void Refresh()
        {
            var player = PlayerDataManager.Instance;
            if (player == null || player.Data == null) return;

            if (coinsLabel != null) coinsLabel.text = player.Data.coins.ToString();
            if (xpLabel != null) xpLabel.text = player.Data.totalXP.ToString();
        }

#if UNITY_EDITOR
        public void EditorWire(TMP_Text coins, TMP_Text xp)
        {
            coinsLabel = coins;
            xpLabel = xp;
        }
#endif
    }
}
