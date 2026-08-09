using System.Collections;
using MythicTrineDuel.Core;
using MythicTrineDuel.Localization;
using MythicTrineDuel.Managers;
using MythicTrineDuel.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.UI
{
    /// <summary>
    /// Tela pós-duelo (GDD §9): cartas capturadas, maior combo e o breakdown de XP e moedas.
    /// O breakdown é o que ensina o jogador a caçar combos — por isso base e bônus aparecem separados.
    /// </summary>
    public class DuelResultPanel : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text scoreLabel;
        [SerializeField] private TMP_Text cardsWonLabel;
        [SerializeField] private TMP_Text maxComboLabel;
        [SerializeField] private TMP_Text xpTotalLabel;
        [SerializeField] private TMP_Text xpBreakdownLabel;
        [SerializeField] private TMP_Text coinsTotalLabel;
        [SerializeField] private TMP_Text coinsBreakdownLabel;
        [SerializeField] private TMP_Text perfectLabel;
        [SerializeField] private TMP_Text noticeLabel;

        [Header("Drop de carta")]
        [SerializeField] private GameObject dropSection;
        [SerializeField] private CardView dropCardView;
        [SerializeField] private TMP_Text dropTitleLabel;

        [Header("Botões")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Button rematchButton;

        /// <summary>O painel só pede; quem decide para onde ir e como reiniciar é o DuelScreen.</summary>
        public event System.Action OnContinueRequested;
        public event System.Action OnRematchRequested;

        private void Awake()
        {
            if (continueButton != null) continueButton.onClick.AddListener(() => OnContinueRequested?.Invoke());
            if (rematchButton != null) rematchButton.onClick.AddListener(() => OnRematchRequested?.Invoke());
            Hide();
        }

        public void Hide()
        {
            if (canvasGroup == null)
            {
                gameObject.SetActive(false);
                return;
            }

            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        public void Show(DuelOutcome outcome)
        {
            var result = outcome.result;
            var reward = outcome.reward;
            gameObject.SetActive(true);

            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }

            if (titleLabel != null)
            {
                titleLabel.text = result.isDraw
                    ? Loc.T("result.draw")
                    : Loc.T(result.playerWon ? "result.victory" : "result.defeat");

                titleLabel.color = result.isDraw
                    ? CardVisualPalette.TextPrimary
                    : (result.playerWon ? CardVisualPalette.Positive : CardVisualPalette.Danger);
            }

            if (scoreLabel != null) scoreLabel.text = $"{result.playerScore} × {result.opponentScore}";
            if (cardsWonLabel != null) cardsWonLabel.text = result.cardsWon.ToString();
            if (maxComboLabel != null) maxComboLabel.text = Mathf.Max(1, result.maxComboSize).ToString();

            if (perfectLabel != null)
            {
                perfectLabel.gameObject.SetActive(result.wasPerfectWin);
                perfectLabel.text = Loc.T("result.perfect");
            }

            if (xpBreakdownLabel != null)
                xpBreakdownLabel.text = FormatBreakdown(reward, reward.BaseXP, reward.TotalXP);
            if (coinsBreakdownLabel != null)
                coinsBreakdownLabel.text = FormatBreakdown(reward, reward.BaseCoins, reward.TotalCoins);

            if (noticeLabel != null)
            {
                if (!outcome.rewardsGranted)
                {
                    noticeLabel.gameObject.SetActive(true);
                    noticeLabel.text = Loc.T("training.hint");
                }
                else if (outcome.stage != null && outcome.stage.unlockedStage != null)
                {
                    noticeLabel.gameObject.SetActive(true);
                    noticeLabel.text = Loc.T("result.nextstage");
                }
                else
                {
                    noticeLabel.gameObject.SetActive(false);
                }
            }

            ShowDrop(outcome.stage);

            StopAllCoroutines();
            StartCoroutine(AnimateIn(reward));
        }

        private void ShowDrop(StageClearOutcome outcome)
        {
            if (dropSection == null) return;

            bool rolled = outcome != null && outcome.rolledForDrop;
            dropSection.SetActive(rolled);
            if (!rolled) return;

            bool got = outcome.droppedCard != null;

            if (dropTitleLabel != null)
                dropTitleLabel.text = Loc.T(got ? "result.drop.title" : "result.drop.none");

            if (dropCardView != null)
            {
                dropCardView.gameObject.SetActive(got);
                if (got) dropCardView.Bind(outcome.droppedCard);
            }
        }

        /// <summary>
        /// "Base 50 + Bônus de combo 20 + Vitória perfeita 25". Separar as parcelas é o que
        /// ensina o jogador a caçar combos e vitórias perfeitas (GDD §9).
        /// </summary>
        private static string FormatBreakdown(RewardBreakdown reward, int baseValue, int totalValue)
        {
            string text = $"{Loc.T("result.base")} {baseValue}";

            int comboBonus = Mathf.RoundToInt(baseValue * reward.ComboBonus);
            if (comboBonus > 0) text += $"  +  {Loc.T("result.combobonus")} {comboBonus}";

            // O que sobra do arredondamento fica no bônus de vitória perfeita, para as
            // parcelas exibidas sempre somarem exatamente o total creditado.
            int perfectBonus = totalValue - baseValue - comboBonus;
            if (perfectBonus > 0) text += $"  +  {Loc.T("result.perfectbonus")} {perfectBonus}";

            return text;
        }

        private IEnumerator AnimateIn(RewardBreakdown reward)
        {
            if (canvasGroup != null) yield return UIAnim.FadeCanvas(canvasGroup, 0f, 1f, 0.25f);

            // Os números sobem contando: dá tempo do jogador ler o breakdown.
            if (xpTotalLabel != null)
                StartCoroutine(UIAnim.CountUp(0, reward.TotalXP, 0.6f, v => xpTotalLabel.text = $"+{v}"));
            if (coinsTotalLabel != null)
                yield return UIAnim.CountUp(0, reward.TotalCoins, 0.6f, v => coinsTotalLabel.text = $"+{v}");

            if (dropCardView != null && dropCardView.gameObject.activeSelf)
                yield return UIAnim.Pop(dropCardView.transform, 0.35f, 1.25f);
        }

#if UNITY_EDITOR
        public void EditorWire(CanvasGroup group, TMP_Text title, TMP_Text score, TMP_Text cardsWon,
            TMP_Text maxCombo, TMP_Text xpTotal, TMP_Text xpBreakdown, TMP_Text coinsTotal,
            TMP_Text coinsBreakdown, TMP_Text perfect, TMP_Text notice, GameObject drop,
            CardView dropCard, TMP_Text dropTitle, Button continueBtn, Button rematchBtn)
        {
            canvasGroup = group;
            titleLabel = title;
            scoreLabel = score;
            cardsWonLabel = cardsWon;
            maxComboLabel = maxCombo;
            xpTotalLabel = xpTotal;
            xpBreakdownLabel = xpBreakdown;
            coinsTotalLabel = coinsTotal;
            coinsBreakdownLabel = coinsBreakdown;
            perfectLabel = perfect;
            noticeLabel = notice;
            dropSection = drop;
            dropCardView = dropCard;
            dropTitleLabel = dropTitle;
            continueButton = continueBtn;
            rematchButton = rematchBtn;
        }
#endif
    }
}
