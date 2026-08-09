using UnityEngine;
using UnityEngine.SceneManagement;

namespace MythicTrineDuel.Managers
{
    /// <summary>Nomes das cenas num lugar só, para não espalhar strings soltas pelos scripts de UI.</summary>
    public static class SceneNames
    {
        public const string Boot = "Boot";
        public const string MainMenu = "MainMenu";
        public const string Arcade = "Arcade";
        public const string Deck = "Deck";
        public const string Shop = "Shop";
        public const string Duel = "Duel";
        public const string Training = "Training";
    }

    /// <summary>Navegação entre telas. Centralizado para facilitar acrescentar transição/fade depois.</summary>
    public static class SceneRouter
    {
        public static void Go(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            SceneManager.LoadScene(sceneName);
        }

        public static void GoMainMenu() => Go(SceneNames.MainMenu);
        public static void GoArcade() => Go(SceneNames.Arcade);
        public static void GoDeck() => Go(SceneNames.Deck);
        public static void GoShop() => Go(SceneNames.Shop);
        public static void GoTraining() => Go(SceneNames.Training);
        public static void GoDuel() => Go(SceneNames.Duel);
    }
}
