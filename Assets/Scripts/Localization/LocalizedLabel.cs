using TMPro;
using UnityEngine;

namespace MythicTrineDuel.Localization
{
    /// <summary>
    /// Preenche um TMP_Text a partir de uma chave de localização. Os builders de cena
    /// anexam este componente em vez de gravar texto direto no prefab.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedLabel : MonoBehaviour
    {
        [SerializeField] private string key;

        private TMP_Text _label;

        public string Key
        {
            get => key;
            set
            {
                key = value;
                Refresh();
            }
        }

        private void Awake()
        {
            _label = GetComponent<TMP_Text>();
            Refresh();
        }

        private void OnEnable() => Refresh();

        public void Refresh()
        {
            if (_label == null) _label = GetComponent<TMP_Text>();
            if (_label != null && !string.IsNullOrEmpty(key)) _label.text = Loc.T(key);
        }
    }
}
