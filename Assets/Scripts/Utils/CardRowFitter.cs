using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.Utils
{
    /// <summary>
    /// Encolhe uniformemente uma fileira de cartas até ela caber na largura disponível.
    ///
    /// É preciso ajustar em runtime porque o <c>CanvasScaler</c> usa match 0.5: a largura útil
    /// do canvas, em unidades de referência, encolhe conforme a tela fica mais alta. Os 1080 da
    /// referência 16:9 viram ~1018 num aparelho 18:9, ~966 num 20:9 e ~943 num 21:9. Uma fileira
    /// dimensionada para "caber na referência" estoura a tela em praticamente todo celular
    /// moderno — foi exatamente o que aconteceu com a mão de 5 cartas (1040 unidades).
    ///
    /// A escala é uniforme, e não largura por carta, para a carta não distorcer: os valores das
    /// bordas ficam em posições fixas dentro do prefab.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CardRowFitter : MonoBehaviour
    {
        [Tooltip("Escala máxima. A fileira nunca cresce além disto — só encolhe quando precisa.")]
        [SerializeField, Range(0.1f, 2f)] private float maxScale = 1f;

        private RectTransform _rect;
        private HorizontalLayoutGroup _layout;
        private int _lastChildCount = -1;
        private float _lastWidth = -1f;

        public float MaxScale
        {
            get => maxScale;
            set
            {
                maxScale = value;
                Refit();
            }
        }

        private void Awake() => CacheComponents();

        private void OnEnable() => Refit();

        private void LateUpdate()
        {
            // Só recalcula quando a fileira muda de tamanho ou a tela muda (rotação, split view).
            if (transform.childCount == _lastChildCount &&
                Mathf.Approximately(_rect.rect.width, _lastWidth)) return;

            Refit();
        }

        private void CacheComponents()
        {
            if (_rect == null) _rect = (RectTransform)transform;
            if (_layout == null) _layout = GetComponent<HorizontalLayoutGroup>();
        }

        /// <summary>Recalcula a escala agora. A UI chama depois de reconstruir a fileira.</summary>
        public void Refit()
        {
            CacheComponents();

            _lastChildCount = transform.childCount;
            _lastWidth = _rect.rect.width;

            float needed = ContentWidth();

            // Escalar o container não altera o rect dele, então não há realimentação aqui.
            float scale = needed > 0f && _lastWidth > 0f
                ? Mathf.Min(maxScale, _lastWidth / needed)
                : maxScale;

            transform.localScale = Vector3.one * scale;
        }

        /// <summary>Largura que a fileira ocuparia sem nenhuma escala.</summary>
        private float ContentWidth()
        {
            float total = _layout != null ? _layout.padding.horizontal : 0f;
            int visible = 0;

            for (int i = 0; i < transform.childCount; i++)
            {
                if (!(transform.GetChild(i) is RectTransform child)) continue;
                if (!child.gameObject.activeSelf) continue;

                total += child.rect.width;
                visible++;
            }

            if (visible > 1 && _layout != null) total += _layout.spacing * (visible - 1);
            return total;
        }
    }
}
