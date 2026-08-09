using System;
using System.Collections;
using UnityEngine;

namespace MythicTrineDuel.Utils
{
    /// <summary>
    /// Animações curtas em corrotina. O MVP não usa nenhuma biblioteca de tween: são poucas
    /// animações, todas de UI, e assim o projeto não ganha dependência externa.
    /// </summary>
    public static class UIAnim
    {
        /// <summary>Virada de carta: encolhe na horizontal, troca o visual no meio e volta.</summary>
        public static IEnumerator Flip(Transform target, float duration, Action onMidpoint)
        {
            if (target == null) yield break;

            Vector3 baseScale = target.localScale;
            float half = Mathf.Max(0.01f, duration * 0.5f);

            yield return ScaleX(target, baseScale, 1f, 0f, half);
            onMidpoint?.Invoke();
            yield return ScaleX(target, baseScale, 0f, 1f, half);

            target.localScale = baseScale;
        }

        private static IEnumerator ScaleX(Transform target, Vector3 baseScale, float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                var scale = baseScale;
                scale.x = baseScale.x * Mathf.Lerp(from, to, t);
                target.localScale = scale;
                yield return null;
            }
        }

        /// <summary>Aparece com um leve "pop" — usado no banner de combo e nas cartas jogadas.</summary>
        public static IEnumerator Pop(Transform target, float duration, float overshoot = 1.15f)
        {
            if (target == null) yield break;

            Vector3 baseScale = target.localScale;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = t < 0.5f
                    ? Mathf.Lerp(0.6f, overshoot, t * 2f)
                    : Mathf.Lerp(overshoot, 1f, (t - 0.5f) * 2f);
                target.localScale = baseScale * scale;
                yield return null;
            }
            target.localScale = baseScale;
        }

        public static IEnumerator FadeCanvas(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null) yield break;

            group.alpha = from;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (group == null) yield break;
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            group.alpha = to;
        }

        /// <summary>Contador que sobe até o valor final — dá peso à tela de recompensa.</summary>
        public static IEnumerator CountUp(int from, int to, float duration, Action<int> onValue)
        {
            if (onValue == null) yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                onValue(Mathf.RoundToInt(Mathf.Lerp(from, to, t)));
                yield return null;
            }
            onValue(to);
        }
    }
}
