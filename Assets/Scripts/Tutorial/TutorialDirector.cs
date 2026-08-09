using System.Collections;
using System.Collections.Generic;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using MythicTrineDuel.Localization;
using MythicTrineDuel.Managers;
using MythicTrineDuel.UI;
using MythicTrineDuel.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.Tutorial
{
    /// <summary>
    /// Conduz as lições do tutorial guiado dentro da própria cena de duelo, colocando o
    /// <see cref="DuelScreen"/> em modo dirigido: nada de bot automático, nada de recompensa real.
    ///
    /// Roda antes do DuelScreen (execution order negativo) para conseguir assumir o controle
    /// antes que ele consuma o DuelSetup e comece um duelo normal.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class TutorialDirector : MonoBehaviour
    {
        [SerializeField] private DuelScreen duelScreen;
        [SerializeField] private List<TutorialStepData> steps = new List<TutorialStepData>();

        [Header("Overlay")]
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private CanvasGroup overlayGroup;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private TMP_Text progressLabel;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextButtonLabel;

        private int _currentIndex = -1;
        private bool _waitingForMove;
        private bool _active;

        private void Awake()
        {
            // Só assume o controle se o duelo pendente for de tutorial.
            var pending = DuelSetupHolder.Pending;
            _active = pending != null && pending.mode == DuelMode.Tutorial;

            if (!_active)
            {
                if (overlayRoot != null) overlayRoot.SetActive(false);
                enabled = false;
                return;
            }

            DuelSetupHolder.Clear();
            if (duelScreen != null) duelScreen.ExternallyDriven = true;

            if (nextButton != null) nextButton.onClick.AddListener(OnNextClicked);
            if (overlayRoot != null) overlayRoot.SetActive(true);
        }

        private void OnEnable()
        {
            if (_active && duelScreen != null) duelScreen.OnPlayerMoveAnimated += HandlePlayerMove;
        }

        private void OnDisable()
        {
            if (duelScreen != null) duelScreen.OnPlayerMoveAnimated -= HandlePlayerMove;
        }

        private void Start()
        {
            if (_active) AdvanceStep();
        }

        private void AdvanceStep()
        {
            _currentIndex++;

            if (_currentIndex >= steps.Count)
            {
                CompleteTutorial();
                return;
            }

            var step = steps[_currentIndex];
            if (step == null)
            {
                AdvanceStep();
                return;
            }

            if (duelScreen != null)
            {
                duelScreen.StartScenario(step.playerHand, step.opponentHand, step.preplaced);
                duelScreen.RequiredCell = step.requireSpecificCell
                    ? new CellPos(step.requiredRow, step.requiredCol)
                    : (CellPos?)null;
            }

            _waitingForMove = step.waitForPlayerMove;
            ShowOverlay(step);
        }

        private void ShowOverlay(TutorialStepData step)
        {
            if (titleLabel != null) titleLabel.text = Loc.T(step.titleKey);
            if (bodyLabel != null) bodyLabel.text = Loc.T(step.bodyKey);
            if (progressLabel != null) progressLabel.text = $"{_currentIndex + 1}/{steps.Count}";

            if (nextButtonLabel != null)
            {
                bool isLast = _currentIndex == steps.Count - 1;
                nextButtonLabel.text = Loc.T(isLast ? "tutorial.finish" : "common.next");
            }

            // Nos passos com jogada, o botão só libera depois que o jogador executar a lição.
            if (nextButton != null) nextButton.gameObject.SetActive(!_waitingForMove);

            if (overlayGroup != null)
            {
                StopAllCoroutines();
                StartCoroutine(UIAnim.FadeCanvas(overlayGroup, 0f, 1f, 0.2f));
            }

            // Lição puramente explicativa que demonstra a tela de recompensa: abre na hora.
            if (!_waitingForMove && step.showResultDemo) ShowResultDemo(step);
        }

        private void HandlePlayerMove()
        {
            if (!_waitingForMove) return;

            _waitingForMove = false;
            StartCoroutine(RevealNextAfterMove());
        }

        private IEnumerator RevealNextAfterMove()
        {
            // Pequena pausa para o jogador ver o efeito da própria jogada antes do texto voltar.
            yield return new WaitForSeconds(0.45f);

            var step = steps[_currentIndex];
            if (step != null && step.showResultDemo && duelScreen != null && duelScreen.ResultPanel != null)
            {
                ShowResultDemo(step);
                yield break;
            }

            if (nextButton != null) nextButton.gameObject.SetActive(true);
        }

        /// <summary>
        /// Mostra a tela pós-duelo com um resultado de exemplo. Se o passo trouxer uma carta de
        /// drop, a seção de recompensa de chefe entra junto — é assim que o tutorial ensina o
        /// que acontece ao derrotar um semi-deus ou um deus, sem exigir 9 estágios de Arcade.
        /// </summary>
        private void ShowResultDemo(TutorialStepData step)
        {
            var demoResult = new DuelResult
            {
                playerWon = true,
                cardsWon = 4,
                maxComboSize = 3,
                wasPerfectWin = false,
                playerScore = 7,
                opponentScore = 3
            };

            // Modo tutorial não credita nada: o applier devolve o relatório sem tocar no save.
            var demoOutcome = DuelOutcomeApplier.Apply(new DuelSetup { mode = DuelMode.Tutorial }, demoResult);

            if (step.demoDropCard != null)
            {
                // Resultado sintético só para exibição — nenhum estágio foi vencido de verdade.
                demoOutcome.stage = new StageClearOutcome
                {
                    rolledForDrop = true,
                    droppedCard = step.demoDropCard
                };
            }

            duelScreen.ResultPanel.Show(demoOutcome);

            if (nextButton != null) nextButton.gameObject.SetActive(true);
        }

        private void OnNextClicked()
        {
            if (_waitingForMove) return;
            AdvanceStep();
        }

        private void CompleteTutorial()
        {
            var player = PlayerDataManager.Instance;
            if (player != null)
            {
                player.MarkTutorialCompleted();

                // Pequeno empurrão inicial: o jogador sai do tutorial já podendo comprar algo na loja.
                player.AddCoins(100);
                player.Save();

            }

            SceneRouter.GoTraining();
        }

#if UNITY_EDITOR
        public void EditorWire(DuelScreen screen, List<TutorialStepData> tutorialSteps, GameObject root,
            CanvasGroup group, TMP_Text title, TMP_Text body, TMP_Text progress, Button next, TMP_Text nextLabel)
        {
            duelScreen = screen;
            steps = tutorialSteps;
            overlayRoot = root;
            overlayGroup = group;
            titleLabel = title;
            bodyLabel = body;
            progressLabel = progress;
            nextButton = next;
            nextButtonLabel = nextLabel;
        }
#endif
    }
}
