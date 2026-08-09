using System.Collections.Generic;
using System.IO;
using MythicTrineDuel.Data;
using UnityEditor;
using UnityEngine;

namespace MythicTrineDuel.EditorTools
{
    /// <summary>
    /// Gera os CardData do MVP. O conteúdo vive aqui, e não em assets escritos à mão, para que
    /// todo o balanceamento fique legível numa tabela só e o projeto possa ser regenerado do zero.
    ///
    /// Escala de valores 1–10 (10 exibido como "A"), igual ao Triple Triad:
    ///   Normal ~14–20 de soma · Rara ~19–24 · Épica ~26 · Única ~30
    /// Épicas e Únicas ganham por distribuição assimétrica (dois lados muito fortes), não por
    /// números brutos acima do teto — é a nota de balanceamento do GDD §5.
    /// </summary>
    public static class CardGenerator
    {
        public const string CardFolder = "Assets/ScriptableObjects/Cards";

        private readonly struct CardSpec
        {
            public readonly string Id;
            public readonly string Name;
            public readonly Mythology Mythology;
            public readonly Rarity Rarity;
            public readonly int N, E, S, W;

            public CardSpec(string id, string name, Mythology mythology, Rarity rarity, int n, int e, int s, int w)
            {
                Id = id;
                Name = name;
                Mythology = mythology;
                Rarity = rarity;
                N = n;
                E = e;
                S = s;
                W = w;
            }
        }

        private static readonly CardSpec[] Specs =
        {
            // ---------------- Gregas — Normais (base da coleção e do Arcade inicial)
            new CardSpec("greek_hoplita",     "Hoplita",           Mythology.Greek, Rarity.Normal, 4, 5, 3, 2),
            new CardSpec("greek_sacerdotisa", "Sacerdotisa",       Mythology.Greek, Rarity.Normal, 2, 6, 4, 3),
            new CardSpec("greek_satiro",      "Sátiro",            Mythology.Greek, Rarity.Normal, 5, 2, 5, 4),
            new CardSpec("greek_harpia",      "Harpia",            Mythology.Greek, Rarity.Normal, 6, 3, 2, 5),
            new CardSpec("greek_centauro",    "Centauro",          Mythology.Greek, Rarity.Normal, 5, 5, 4, 4),
            new CardSpec("greek_ciclope",     "Ciclope",           Mythology.Greek, Rarity.Normal, 7, 4, 3, 3),
            new CardSpec("greek_sereia",      "Sereia",            Mythology.Greek, Rarity.Normal, 3, 7, 5, 2),
            new CardSpec("greek_oraculo",     "Oráculo de Delfos", Mythology.Greek, Rarity.Normal, 4, 4, 6, 5),
            new CardSpec("greek_minotauro",   "Minotauro",         Mythology.Greek, Rarity.Normal, 6, 6, 3, 4),
            new CardSpec("greek_pegaso",      "Pégaso",            Mythology.Greek, Rarity.Normal, 5, 3, 7, 4),

            // ---------------- Gregas — Raras
            new CardSpec("greek_quimera",     "Quimera",           Mythology.Greek, Rarity.Rare, 7, 6, 5, 4),
            new CardSpec("greek_medusa",      "Medusa",            Mythology.Greek, Rarity.Rare, 8, 4, 4, 7),
            new CardSpec("greek_cerbero",     "Cérbero",           Mythology.Greek, Rarity.Rare, 6, 8, 6, 3),
            new CardSpec("greek_hidra",       "Hidra de Lerna",    Mythology.Greek, Rarity.Rare, 5, 7, 8, 4),
            new CardSpec("greek_talos",       "Talos",             Mythology.Greek, Rarity.Rare, 9, 5, 3, 6),
            new CardSpec("greek_aquiles",     "Aquiles",           Mythology.Greek, Rarity.Rare, 8, 7, 2, 7),

            // ---------------- Gregas — Épicas (drop do semi-deus, estágio 9)
            new CardSpec("greek_heracles",    "Héracles",          Mythology.Greek, Rarity.Epic, 9, 8, 4, 6),
            new CardSpec("greek_perseu",      "Perseu",            Mythology.Greek, Rarity.Epic, 8, 6, 9, 4),

            // ---------------- Gregas — Únicas (drop do deus, estágio 10)
            new CardSpec("greek_zeus",        "Zeus",              Mythology.Greek, Rarity.Unique, 10, 8, 5, 8),
            new CardSpec("greek_poseidon",    "Poseidon",          Mythology.Greek, Rarity.Unique, 8, 10, 7, 5),

            // ---------------- Nórdicas — Normais (deck inicial multi-mitologia)
            new CardSpec("norse_berserker",   "Berserker",         Mythology.Norse, Rarity.Normal, 6, 4, 4, 3),
            new CardSpec("norse_valquiria",   "Valquíria",         Mythology.Norse, Rarity.Normal, 5, 6, 3, 4),
            new CardSpec("norse_draugr",      "Draugr",            Mythology.Norse, Rarity.Normal, 4, 3, 6, 5),
            new CardSpec("norse_troll",       "Troll da Montanha", Mythology.Norse, Rarity.Normal, 7, 3, 4, 4),
            new CardSpec("norse_lobo",        "Lobo de Fenrir",    Mythology.Norse, Rarity.Normal, 3, 5, 5, 6),
            new CardSpec("norse_corvo",       "Corvo de Odin",     Mythology.Norse, Rarity.Normal, 5, 4, 5, 4),
            new CardSpec("norse_anao",        "Anão Ferreiro",     Mythology.Norse, Rarity.Normal, 4, 5, 4, 6),
            new CardSpec("norse_jotun",       "Jotun do Gelo",     Mythology.Norse, Rarity.Normal, 6, 5, 3, 5),

            // ---------------- Nórdicas — Raras
            new CardSpec("norse_fenrir",      "Fenrir",            Mythology.Norse, Rarity.Rare, 8, 6, 4, 5),
            new CardSpec("norse_jormungandr", "Jörmungandr",       Mythology.Norse, Rarity.Rare, 5, 9, 6, 4),

            // ---------------- Egípcias — Normais
            new CardSpec("egypt_escriba",     "Escriba Real",      Mythology.Egyptian, Rarity.Normal, 3, 5, 5, 4),
            new CardSpec("egypt_medjay",      "Medjay",            Mythology.Egyptian, Rarity.Normal, 5, 4, 4, 5),
            new CardSpec("egypt_gato",        "Gato Sagrado",      Mythology.Egyptian, Rarity.Normal, 4, 6, 3, 5),
            new CardSpec("egypt_escaravelho", "Escaravelho",       Mythology.Egyptian, Rarity.Normal, 6, 4, 5, 3),
            new CardSpec("egypt_mumia",       "Múmia",             Mythology.Egyptian, Rarity.Normal, 5, 5, 6, 2),
            new CardSpec("egypt_serpente",    "Serpente do Nilo",  Mythology.Egyptian, Rarity.Normal, 4, 4, 7, 4),
            new CardSpec("egypt_esfinge",     "Esfinge Menor",     Mythology.Egyptian, Rarity.Normal, 6, 3, 4, 6),
            new CardSpec("egypt_falcao",      "Falcão de Hórus",   Mythology.Egyptian, Rarity.Normal, 7, 5, 3, 3),

            // ---------------- Egípcias — Raras
            new CardSpec("egypt_anubis",      "Anúbis",            Mythology.Egyptian, Rarity.Rare, 7, 5, 8, 4),
            new CardSpec("egypt_sobek",       "Sobek",             Mythology.Egyptian, Rarity.Rare, 6, 8, 5, 5),
        };

        public static List<CardData> GenerateAll()
        {
            Directory.CreateDirectory(CardFolder);

            var cards = new List<CardData>(Specs.Length);

            foreach (var spec in Specs)
            {
                // Reaproveita o asset existente: preserva referências e qualquer arte final já atribuída.
                var card = ContentAssetGenerator.LoadOrCreate<CardData>($"{CardFolder}/{spec.Id}.asset");

                card.cardId = spec.Id;
                card.cardName = spec.Name;
                card.mythology = spec.Mythology;
                card.rarity = spec.Rarity;
                card.north = spec.N;
                card.east = spec.E;
                card.south = spec.S;
                card.west = spec.W;

                // Só preenche a arte se ainda não houver — não sobrescreve arte final da Fase 6.
                if (card.artwork == null)
                {
                    card.artwork = AssetDatabase.LoadAssetAtPath<Sprite>(
                        PlaceholderArtGenerator.ArtworkPath(spec.Mythology));
                }

                EditorUtility.SetDirty(card);

                cards.Add(card);
            }

            AssetDatabase.SaveAssets();
            return cards;
        }
    }
}
