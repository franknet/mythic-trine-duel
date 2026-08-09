using MythicTrineDuel.Localization;
using TMPro;
using UnityEngine;

namespace MythicTrineDuel.Utils
{
    /// <summary>
    /// Escrita em labels de mensagem. Todas as telas mostram avisos do mesmo jeito
    /// (chave de localização + cor de estado), então a regra mora num lugar só.
    /// </summary>
    public static class UIText
    {
        /// <summary>Escreve o texto de uma chave de localização, com a cor do estado.</summary>
        public static void SetLocalized(this TMP_Text label, string key, Color color)
        {
            if (label == null) return;
            label.text = Loc.T(key);
            label.color = color;
        }

        /// <summary>Escreve um texto já formatado (ex: mensagem com o nome da carta interpolado).</summary>
        public static void SetMessage(this TMP_Text label, string text, Color color)
        {
            if (label == null) return;
            label.text = text;
            label.color = color;
        }
    }
}
