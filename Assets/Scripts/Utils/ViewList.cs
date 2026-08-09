using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythicTrineDuel.Utils
{
    /// <summary>
    /// Reconstrução de listas de views a partir de uma lista de dados. Cinco telas faziam
    /// exatamente isto à mão (mão do duelo, coleção, deck, catálogo da loja, estágios);
    /// com um helper só, otimizar depois (pooling, virtualização) é mudar um lugar.
    /// </summary>
    public static class ViewList
    {
        /// <summary>
        /// Deixa <paramref name="views"/> com uma instância de <paramref name="prefab"/> por
        /// item de <paramref name="models"/>, reaproveitando as views já existentes e
        /// chamando <paramref name="bind"/> em cada uma.
        /// </summary>
        public static void Rebuild<TView, TModel>(List<TView> views, TView prefab, Transform container,
            IReadOnlyList<TModel> models, Action<TView, TModel> bind) where TView : Component
        {
            if (views == null || prefab == null || container == null || models == null) return;

            // Sobrando views da última montagem: descarta só o excedente.
            for (int i = views.Count - 1; i >= models.Count; i--)
            {
                if (views[i] != null) UnityEngine.Object.Destroy(views[i].gameObject);
                views.RemoveAt(i);
            }

            for (int i = 0; i < models.Count; i++)
            {
                if (i >= views.Count || views[i] == null)
                {
                    var created = UnityEngine.Object.Instantiate(prefab, container);
                    if (i >= views.Count) views.Add(created);
                    else views[i] = created;
                }

                bind(views[i], models[i]);
            }
        }

        /// <summary>Destrói todas as views e esvazia a lista.</summary>
        public static void Clear<TView>(List<TView> views) where TView : Component
        {
            if (views == null) return;

            for (int i = 0; i < views.Count; i++)
            {
                if (views[i] != null) UnityEngine.Object.Destroy(views[i].gameObject);
            }
            views.Clear();
        }
    }
}
