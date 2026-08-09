using System.Collections.Generic;

namespace MythicTrineDuel.Localization
{
    /// <summary>
    /// Fonte da verdade dos textos de interface (PT-BR). O script de Editor gera a
    /// <see cref="LocalizationTable"/> a partir daqui, e <see cref="Loc"/> usa este
    /// dicionário como fallback caso o asset ainda não exista.
    ///
    /// Para traduzir o jogo depois: duplicar a tabela gerada e trocar os valores —
    /// nenhuma string de UI vive dentro dos scripts de tela.
    /// </summary>
    public static class LocalizationSource
    {
        public const string DefaultLanguage = "pt-BR";

        public static readonly Dictionary<string, string> Strings = new Dictionary<string, string>
        {
            // ---------- Comum ----------
            { "common.back", "Voltar" },
            { "common.confirm", "Confirmar" },
            { "common.cancel", "Cancelar" },
            { "common.close", "Fechar" },
            { "common.continue", "Continuar" },
            { "common.next", "Avançar" },
            { "common.locked", "Bloqueado" },
            { "common.coins", "Moedas" },
            { "common.xp", "XP" },
            { "common.loading", "Carregando..." },

            // ---------- Menu principal ----------
            { "menu.title", "Mythic Trine Duel" },
            { "menu.subtitle", "Duelo de cartas das mitologias" },
            { "menu.arcade", "Arcade" },
            { "menu.training", "Treinamento" },
            { "menu.shop", "Loja" },
            { "menu.deck", "Deck" },

            // ---------- Deck ----------
            { "deck.title", "Meus Decks" },
            { "deck.collection", "Coleção" },
            { "deck.slot", "Deck {0}" },
            { "deck.save", "Salvar deck" },
            { "deck.setactive", "Usar este deck" },
            { "deck.active", "Deck ativo" },
            { "deck.count", "{0}/5 cartas" },
            { "deck.saved", "Deck salvo!" },
            { "deck.hint", "Toque para adicionar ou remover. Segure a carta para vê-la em detalhe." },
            { "deck.error.size", "O deck precisa ter exatamente 5 cartas." },
            { "deck.error.duplicate", "Não é permitido repetir cartas no mesmo deck." },
            { "deck.error.notowned", "Você ainda não possui uma das cartas escolhidas." },

            // ---------- Loja ----------
            { "shop.title", "Loja" },
            { "shop.buy", "Comprar" },
            { "shop.owned", "Adquirida" },
            { "shop.locked", "???" },
            { "shop.nocoins", "Moedas insuficientes." },
            { "shop.purchased", "{0} adquirida!" },
            { "shop.notowned", "Não adquirida" },
            { "shop.hint", "Toque numa carta para vê-la em detalhe. Épicas e Únicas só caem no Arcade." },

            // ---------- Arcade ----------
            { "arcade.title", "Arcade" },
            { "arcade.session", "Sessão {0}" },
            { "arcade.stage", "Estágio {0}" },
            { "arcade.semigod", "Semi-deus" },
            { "arcade.god", "Deus" },
            { "arcade.cleared", "Concluído" },
            { "arcade.play", "Duelar" },
            { "arcade.dropchance", "Chance de drop: {0}%" },
            { "arcade.locked", "Vença o estágio anterior para desbloquear." },
            { "arcade.nodeck", "Monte um deck de 5 cartas antes de duelar." },

            // ---------- Duelo ----------
            { "duel.yourturn", "Seu turno" },
            { "duel.opponentturn", "Turno do oponente" },
            { "duel.you", "Você" },
            { "duel.opponent", "Oponente" },
            { "duel.selectcard", "Escolha uma carta" },
            { "duel.selectcell", "Escolha uma casa do tabuleiro" },
            { "duel.combo", "COMBO x{0}!" },
            { "duel.same", "SAME!" },
            { "duel.training", "Treino" },
            { "duel.surrender", "Desistir" },

            // ---------- Pós-duelo ----------
            { "result.victory", "Vitória!" },
            { "result.defeat", "Derrota" },
            { "result.draw", "Empate" },
            { "result.cardswon", "Cartas capturadas" },
            { "result.maxcombo", "Maior combo" },
            { "result.xpgained", "XP ganho" },
            { "result.coinsgained", "Moedas ganhas" },
            { "result.base", "Base" },
            { "result.combobonus", "Bônus de combo" },
            { "result.perfectbonus", "Vitória perfeita" },
            { "result.perfect", "PERFEITO!" },
            { "result.rematch", "Jogar de novo" },
            { "result.drop.title", "Carta conquistada!" },
            { "result.drop.none", "Nenhum drop desta vez. Tente novamente!" },
            { "result.nextstage", "Próximo estágio desbloqueado!" },

            // ---------- Treinamento ----------
            { "training.title", "Treinamento" },
            { "training.tutorial", "Tutorial guiado" },
            { "training.free", "Duelo livre" },
            { "training.tutorialdone", "Tutorial concluído" },
            { "training.hint", "No treino não há recompensa nem consequência." },

            // ---------- Tutorial ----------
            { "tutorial.title", "Tutorial" },
            { "tutorial.finish", "Concluir" },
            { "tutorial.exit", "Sair" },
            { "tutorial.step1.title", "Jogando uma carta" },
            { "tutorial.step1.body", "Toque numa carta da sua mão e depois numa casa vazia do tabuleiro para jogá-la." },
            { "tutorial.step2.title", "Regra Básica" },
            { "tutorial.step2.body", "Cada carta tem 4 valores. Ao encostar numa carta inimiga, o lado que toca é comparado: valor maior captura a carta." },
            { "tutorial.step3.title", "Regra Same (combo)" },
            { "tutorial.step3.body", "Se dois ou mais lados encostarem em cartas inimigas com valores IGUAIS, todas são capturadas de uma vez — e a virada continua em cadeia." },
            { "tutorial.step4.title", "Condição de vitória" },
            { "tutorial.step4.body", "Quando o tabuleiro enche, vence quem controlar mais cartas. A carta que sobra na sua mão também conta." },
            { "tutorial.step5.title", "Recompensas" },
            { "tutorial.step5.body", "Ao fim do duelo você ganha XP e moedas. Combos maiores rendem bônus — vale arriscar jogadas com Same." },
            { "tutorial.step6.title", "Cartas de chefe" },
            { "tutorial.step6.body", "No Arcade, o estágio 9 de cada sessão é um semi-deus e o 10 é um deus. Ao vencê-los você pode conquistar uma carta exclusiva, que não existe na Loja. A chance é fixa a cada vitória — se não cair, é só duelar de novo." },
            { "tutorial.completed", "Tutorial concluído! Você ganhou moedas para começar." },

            // ---------- Mitologias ----------
            { "mythology.greek", "Grega" },
            { "mythology.norse", "Nórdica" },
            { "mythology.egyptian", "Egípcia" },

            // ---------- Raridades ----------
            { "rarity.normal", "Normal" },
            { "rarity.rare", "Rara" },
            { "rarity.epic", "Épica" },
            { "rarity.unique", "Única" },
        };
    }
}
