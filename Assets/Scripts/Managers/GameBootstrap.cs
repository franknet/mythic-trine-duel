using MythicTrineDuel.Data;
using UnityEngine;

namespace MythicTrineDuel.Managers
{
    /// <summary>
    /// Cria os managers persistentes. Como sobrevivem à troca de cena, nenhuma tela precisa
    /// procurá-los com <c>FindObjectOfType</c> (convenção do TDD §6).
    ///
    /// Roda automaticamente antes da primeira cena, então abrir qualquer cena direto no Editor
    /// funciona sem passar pelo Boot — e uma tela nova não precisa lembrar de nada.
    ///
    /// Cuida <b>apenas</b> dos managers: quem decide a primeira tela é o <see cref="BootSequence"/>,
    /// na cena Boot. Juntar as duas coisas aqui trava o jogo no Boot, porque a instância criada
    /// automaticamente nasce antes da cena e vence a disputa do singleton.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameBootstrap : MonoBehaviour
    {
        private static GameBootstrap _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoBootstrap() => EnsureBootstrapped();

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureManagers();
            ConfigureMobileRuntime();
        }

        private void EnsureManagers()
        {
            // Toca no GameConfig antes de tudo: ele carrega catálogos e localização de Resources.
            var config = GameConfig.Instance;
            if (config == null)
            {
                Debug.LogError("[MTD] GameConfig ausente — o jogo não tem catálogo de cartas nem estágios.");
                return;
            }

            if (PlayerDataManager.Instance == null) gameObject.AddComponent<PlayerDataManager>();
            if (ShopManager.Instance == null) gameObject.AddComponent<ShopManager>();
            if (ArcadeProgressManager.Instance == null) gameObject.AddComponent<ArcadeProgressManager>();
        }

        /// <summary>Ajustes de runtime que só fazem sentido no dispositivo.</summary>
        private static void ConfigureMobileRuntime()
        {
            // Jogo de cartas por toque: 60 fps é suficiente e poupa bateria.
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            QualitySettings.vSyncCount = 0;
        }

        /// <summary>Cria os managers se ainda não existirem. Idempotente.</summary>
        public static void EnsureBootstrapped()
        {
            if (_instance != null) return;
            new GameObject("[GameBootstrap]").AddComponent<GameBootstrap>();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}
