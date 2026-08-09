using UnityEngine;

namespace MythicTrineDuel.Managers
{
    /// <summary>
    /// Vive só na cena <c>Boot</c> e tem uma responsabilidade: escolher a primeira tela e ir
    /// para ela. Os managers já foram criados pelo <see cref="GameBootstrap"/> antes da cena
    /// carregar, então aqui basta ler o save.
    /// </summary>
    public class BootSequence : MonoBehaviour
    {
        private void Start()
        {
            // Rede de segurança: se alguém abrir esta cena com o bootstrap desligado, ainda funciona.
            GameBootstrap.EnsureBootstrapped();

            var player = PlayerDataManager.Instance;
            if (player == null || player.Data == null)
            {
                // Sem save não há como decidir; o menu principal ao menos dá saída ao jogador.
                Debug.LogError("[MTD] PlayerDataManager ausente no Boot — indo para o menu principal.");
                SceneRouter.GoMainMenu();
                return;
            }

            // Jogador novo cai direto no tutorial guiado (GDD §9), sem passar pelo menu.
            if (!player.Data.tutorialCompleted) SceneRouter.GoTraining();
            else SceneRouter.GoMainMenu();
        }
    }
}
