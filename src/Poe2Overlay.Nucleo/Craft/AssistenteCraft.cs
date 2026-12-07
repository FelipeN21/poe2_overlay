using System.Text.Json;
using Poe2Overlay.Nucleo.Itens;

namespace Poe2Overlay.Nucleo.Craft;

public enum VereditoCraft { Excelente, Bom, BaixoIlvl, NaoCraftavel }
public enum ModoCraft { Economico, Endgame }

public sealed record ModAlvo(
    string Nome,
    string Lado,          // "Prefixo" ou "Sufixo"
    string Tag,           // ex: "Defence", "Spirit", "Resistance", "Physical", "Caster"
    int IlvlMinimo,
    bool Desbloqueado,
    string? Nota = null
);

public sealed record PassoCraft(
    int Numero,
    string Etapa,
    string Moedas,
    string OQueBuscar,
    string Dica,
    bool EhPassoAtual
);

public sealed record AnaliseCraft(
    string TituloBase,
    string PerfilBase,
    int? NivelItem,
    int IlvlIdeal,
    VereditoCraft Veredito,
    string ResumoVeredito,
    int PrefixosAtuais,
    int SufixosAtuais,
    bool ContagemExata,
    string ResumoAfixos,
    string? OrcamentoEstimado,
    IReadOnlyList<ModAlvo> PrefixosAlvo,
    IReadOnlyList<ModAlvo> SufixosAlvo,
    IReadOnlyList<string> RestricoesBase,
    IReadOnlyList<PassoCraft> PassoAPasso
);

public sealed record AlvoCraft(
    string Categoria,       // "Armas", "Armaduras", "Joias"
    string Slot,
    string MelhoresBases,
    int IlvlMinimo,
    string PrefixosIdeais,
    string SufixosIdeais,
    string EssenciasECusto
);

public sealed record RegraOmen(string Titulo, string Descricao, string QuandoUsar);

// Arquivo externo (%APPDATA%\Poe2Overlay\craft-rules.json) para atualizar receitas/omens rapidamente (ex.: PoE 2 1.0 em 11/dez).
public sealed record DadosRegrasCraft(
    string Versao,
    IReadOnlyList<AlvoCraft> MelhoresAlvos,
    IReadOnlyList<RegraOmen> GuiaOmensERegras
);

// Motor 100% local (0 ms, sem rede) de análise de craft para Path of Exile 2 (atualizado pós-0.4/0.5):
// Todas as moedas, Essences, Omens, Bones e Catalysts conferidos com a API oficial do PoE 2.
// Sem Omens removidos (Omen of Homogenising foi desativado na 0.4).
public static class AssistenteCraft
{
    public const string VersaoPadrao = "poe2-0.5-pre-1.0";

    static readonly JsonSerializerOptions JsonOpcoes = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    static IReadOnlyList<RegraOmen>? _guiaOmens;
    static IReadOnlyList<AlvoCraft>? _melhoresAlvos;

    public static IReadOnlyList<RegraOmen> GuiaOmensERegras => _guiaOmens ?? GuiaOmensPadrao;
    public static IReadOnlyList<AlvoCraft> MelhoresAlvos => _melhoresAlvos ?? MelhoresAlvosPadrao;

    // Carrega %APPDATA%\Poe2Overlay\craft-rules.json (cria com os padrões se não existir).
    public static void CarregarRegras(string pastaConfig)
    {
        try
        {
            Directory.CreateDirectory(pastaConfig);
            var arquivo = Path.Combine(pastaConfig, "craft-rules.json");
            if (!File.Exists(arquivo))
            {
                var padrao = new DadosRegrasCraft(VersaoPadrao, MelhoresAlvosPadrao, GuiaOmensPadrao);
                File.WriteAllText(arquivo, JsonSerializer.Serialize(padrao, JsonOpcoes));
                return;
            }
            var lido = JsonSerializer.Deserialize<DadosRegrasCraft>(File.ReadAllText(arquivo), JsonOpcoes);
            if (lido?.MelhoresAlvos is { Count: > 0 }) _melhoresAlvos = lido.MelhoresAlvos;
            if (lido?.GuiaOmensERegras is { Count: > 0 }) _guiaOmens = lido.GuiaOmensERegras;
        }
        catch
        {
            // Se o JSON estiver quebrado, mantém os padrões embutidos sem travar o overlay.
        }
    }

    static readonly IReadOnlyList<RegraOmen> GuiaOmensPadrao =
    [
        new("Sinistral = PREFIXO (Esquerda)  ·  Dextral = SUFIXO (Direita)",
            "Todo item Raro tem até 3 Prefixos (poder bruto: Dano, ES, Life, Spirit, Move Speed) e 3 Sufixos (utilidade: Resistências, Speed, Crit, +Skills, Atributos). Segure Alt no jogo para ver Prefixo/Sufixo e Tier.",
            "Regra #1 para ler qualquer Omen no PoE 2."),
        new("Como ativar Omens no inventário",
            "Clique com o botão direito no Omen no inventário até brilhar a borda vermelha. Ele é consumido automaticamente na próxima orb compatível.",
            "Atenção: Omen of Homogenising (Coronation/Exaltation) foi REMOVIDO do jogo na 0.4 — ignore guias antigos que pedem ele."),
        new("Greater / Perfect Transmute, Augment, Regal, Exalted & Chaos",
            "Versões Greater e Perfect sobem o piso mínimo de tier do mod rolado. É assim que você caça T1/T2 em base branca ilvl 81–82+.",
            "Passo 1: Perfect/Greater Transmutation + Augmentation antes de gastar Regal/Fracture."),
        new("Omen of Sinistral / Dextral Exaltation & Coronation",
            "Sinistral força Exalted (Exaltation) ou Regal (Coronation) a cair só em PREFIXO; Dextral força só em SUFIXO. Omen of Greater Exaltation faz o Exalted adicionar 2 mods de uma vez.",
            "Use quando um lado já está fechado ou quando quer garantir 3º Prefixo (Dano/ES) ou Sufixo (Res/Crit)."),
        new("Desecration: Rib (Armadura) · Jawbone (Arma) · Collarbone (Joia)",
            "Use Preserved/Ancient Rib (armaduras), Jawbone (armas/quivers) ou Collarbone (anéis/amuletos/cintos) e revele 3 opções no Well of Souls. Omen of Sinistral/Dextral Necromancy escolhe o lado; Omen of Abyssal Echoes deixa rerolar as opções 1×; Omen of Light remove só o mod Desecrated no Annulment.",
            "Melhor método determinístico atual pós-0.4 para fechar o 3º Prefixo ou Sufixo sem puro RNG."),
        new("Omen of Whittling / Erasure / Annulment (Limpar mod lixo)",
            "Omen of Whittling + Chaos Orb remove SEMPRE o mod de menor ilvl/tier. Sinistral/Dextral Erasure (Chaos) e Sinistral/Dextral Annulment (Annul) removem só Prefixo ou só Sufixo.",
            "Use em itens endgame com 2–3 T1 fortes para salvar 1 mod fraco sem arriscar os T1."),
        new("Essences reais & Omen of Sinistral/Dextral Crystallisation",
            "Lesser/Normal/Greater Essence sobe Mágico → Raro com mod fixo (NÃO dá T1). Perfect Essence substitui 1 mod aleatório em item Raro — combine com Omen of Sinistral/Dextral Crystallisation para controlar qual lado ela remove!",
            "Essences reais: Enhancement (Defesa), Body (Life), Abrasion (Phys), Flames/Ice/Electricity (Ele), Haste (Speed), Battle (Attack), Sorcery (Spell), Insulation/Thawing/Grounding/Ruin (Res)."),
        new("Omen of Catalysing Exaltation (Joias)",
            "Em anéis e amuletos com Catalysts (Flesh, Neural, Carapace, Adaptive, Reaver, Sibilant, Tul/Xoph/Esh/Chayula), consome a qualidade para puxar o próximo Exalted Orb para mods daquela tag.",
            "Ótimo substituto de direcionamento de tag em Breach Rings (50% Quality) e Amuletos."),
    ];

    static readonly IReadOnlyList<AlvoCraft> MelhoresAlvosPadrao =
    [
        new("Armaduras", "Peitoral ES (Vile Robe)", "Superior Vile Robe (ilvl 82+, 20% Q, 2 sockets)", 82,
            "Flat ES (T1: +91–96) + % ES (T1) + Hybrid % ES ou T1 Spirit (50+)",
            "2–3× T1 Resistências (Ele/Chaos) ou ES Recharge Rate / INT",
            "Perfect/Greater Transmute+Aug → Greater/Perfect Regal (+Fracture 1/3) → Preserved/Ancient Rib (Well of Souls) + Exalts"),
        new("Armaduras", "Botas (ES / EV-ES)", "Expert / High-tier ES ou EV/ES Boots", 82,
            "35% Movement Speed (ilvl 82) + Flat ES/EV + % ES/EV (ou Life)",
            "2–3× T1 Resistências Elementais / Chaos Res + Atributos",
            "Perfect/Greater Transmute+Aug (35% MS) → Regal → Preserved Rib + Omen Dextral Exaltation (Res)"),
        new("Armaduras", "Luvas (Ataque / ES)", "Base STR, DEX ou INT conforme sua build", 81,
            "Flat Phys/Ele Damage to Attacks + %/Flat Defesa (ou Life)",
            "+2 Melee Skills (ilvl 81) + T1 Attack Speed + Crit Bonus / Res",
            "Perfect/Greater Transmute+Aug → Regal → Preserved Rib + Omen Sinistral/Dextral Exaltation"),
        new("Armaduras", "Elmo (ES / Minion)", "Expert ES Circlet / Hybrid EV-ES", 81,
            "+2 Minion Skills (ilvl 81) + Flat ES + % ES (ou Life/Rarity)",
            "T1 Crit Chance + Item Rarity + Resistências Elementais/Chaos",
            "Greater/Perfect Transmute+Aug → Regal → Preserved Rib (Well of Souls) + Exalts"),
        new("Armas", "Varinhas & Cajados (Wand/Staff)", "Siphoning / Attuned / Chiming Wand", 81,
            "T1 % Spell Damage + Gain % as Extra Element + Mana / Hybrid Spell",
            "+5 Spell Skills (Wand, ilvl 81) / +7 (Staff) + Cast Speed + Spell Crit",
            "Caçar +5/+7 Skills com Perfect Transmute/Aug → Regal + Fracture (1/3) → Preserved/Ancient Jawbone + Exalts"),
        new("Armas", "Arcos (Bow)", "Dualstring / Gemini / Expert Bow", 82,
            "T1 % Physical + T1 Flat Phys/Ele + Hybrid % Phys/Accuracy",
            "+2 Additional Arrows (ilvl 82) + Attack Speed + Crit Chance/Bonus",
            "Perfect Transmute/Aug (T1 % Phys ou +2 Arrows) → Fracture → Preserved/Ancient Jawbone + Omen Sinistral Exaltation"),
        new("Armas", "Quarterstaff / Crossbow", "Gothic / Crescent Quarterstaff · Bombard Crossbow", 82,
            "T1 % Physical + T1 Flat Phys/Lightning + Hybrid % Phys",
            "T1 Attack Speed + Crit Chance/Bonus + +Levels to Melee/Proj Skills",
            "Perfect/Greater Transmute+Aug → Regal → Preserved Jawbone + Omen Sinistral (fechar 3 Prefixos de DPS)"),
        new("Joias", "Amuletos", "Solar (+Spirit) / Stellar (+All Attr) / Gold (Rarity)", 81,
            "T1 Spirit (50) + T1 % Maximum ES/Life + Flat ES/Life",
            "+3 All/Melee/Spell/Proj Skills (ilvl 81) + All Res + Crit/Attributes",
            "Caçar +3 Skills ou T1 Spirit → Fracture (1/3) → Preserved Collarbone + Catalysing Exaltation + Anoint"),
        new("Joias", "Anéis (Rings)", "Breach Ring (50% Quality!) / Amethyst / Prismatic", 80,
            "T1 Flat Phys/Ele Damage + T1 Life/Mana + Item Rarity",
            "T1 All Res / Ele Res + Chaos Res + Attributes / Cast Speed",
            "Greater/Perfect Transmute+Aug → Regal → Preserved Collarbone + Omen of Catalysing Exaltation + 50× Catalysts!"),
        new("Joias", "Aljavas (Quivers)", "Primed (+AS) / Visceral (+Crit) / Broadhead", 81,
            "T1 % Bow Damage + T1 Flat Phys/Ele Damage + Life",
            "+2 Projectile Skills (ilvl 81) + Attack Speed + Crit Chance/Bonus",
            "Perfect/Greater Transmute+Aug → Regal → Preserved Jawbone + Omen Dextral Exaltation (+2 Proj/AS/Crit)"),
        new("Joias", "Cintos & Joias (Belts/Jewels)", "Utility Belt · Sapphire/Emerald/Ruby Jewel", 75,
            "Belt: +2 Charm Slots + T1 Life · Jewel: % ES/Armour + Damage",
            "Belt: Tri-Res + Chaos Res · Jewel: Crit Chance/Bonus + Attack/Cast Speed",
            "Belt: Preserved Collarbone + Exalts · Jewel: 1× Transmute + 1× Aug + 1× Regal + 1× Exalted"),
    ];

    public static AnaliseCraft Analisar(Item item, ModoCraft modo = ModoCraft.Economico)
    {
        var baseNome = item.Base ?? item.Nome;
        var ilvl = item.NivelItem;
        var classe = item.Classe.Trim();
        var perfilDefesa = DetectarPerfilDefesa(item);
        var perfilTexto = perfilDefesa is null ? classe : $"{classe} · {perfilDefesa}";
        var (pAtuais, sAtuais, exato, resumoAfixos) = ContarLados(item);

        if (item.Raridade == Raridade.Unico)
        {
            return new AnaliseCraft(
                baseNome, perfilTexto, ilvl, 0, VereditoCraft.NaoCraftavel,
                "Item Único — mods fixos (não aceita craft de Prefixos/Sufixos).",
                0, 0, false, "Mods fixos de Único.",
                "Opcional: 20% Quality + Artificer's Orb · Divine Orb só se valer >10 Div",
                [], [],
                ["Únicos só mudam os valores numéricos com Divine Orb, ganham Quality/Sockets ou Vaal Orb (risco de corromper)."],
                [
                    new(1, "Quality & Sockets", "20× Quality Orb + 1–2× Artificer's Orb", "20% Quality + sockets de Rune antes de qualquer Vaal.", "Sem risco.", true),
                    new(2, "Ajustar rolagens (opcional)", "1–3× Divine Orb", "Apenas se o único tiver faixa larga e valor alto no trade.", "Se for único barato, compre outro melhor no trade.", false),
                    new(3, "Corromper (alto risco)", "1× Vaal Orb (+ Omen of Corruption opcional)", "Pode adicionar +1 Socket ou Enchant de corrupção.", "Trava o item permanentemente.", false),
                ]
            );
        }

        if (item.Corrompido || item.Espelhado || item.NaoModificavel)
        {
            var motivo = item.Espelhado ? "Espelhado (Mirrored)" : item.NaoModificavel ? "Não modificável" : "Corrompido (Corrupted)";
            return new AnaliseCraft(
                baseNome, perfilTexto, ilvl, 0, VereditoCraft.NaoCraftavel,
                $"Item {motivo} — afixos travados permanentemente.",
                pAtuais, sAtuais, exato, resumoAfixos, null, [], [],
                ["Itens corrompidos/espelhados não aceitam orbs, Essences nem Omens."],
                [new(1, "Trocar de base", "Use uma base limpa (não corrompida)", "Procure base branca/mágica com ilvl 81–82+.", "Este item só serve para uso ou venda como está.", true)]
            );
        }

        if (item.Raridade is Raridade.Moeda or Raridade.Gema)
        {
            return new AnaliseCraft(
                baseNome, perfilTexto, ilvl, 0, VereditoCraft.NaoCraftavel,
                item.Raridade == Raridade.Gema ? "Gema — use Jeweller's Orbs (sockets) e Gemcutter's Prism (quality)." : "Moeda / consumível — não é uma base craftável.",
                0, 0, false, "", null, [], [], [],
                item.Raridade == Raridade.Gema
                    ? [
                        new(1, "Abrir links", "1× Lesser → Greater → Perfect Jeweller's Orb", "Até 5 sockets de suporte na skill principal.", "Só use Perfect Jeweller's em gemas endgame.", true),
                        new(2, "Quality & Vaal", "20× Gemcutter's Prism + 1× Vaal Orb (opcional)", "+20% Quality e chance de +1 Level ou +1 Socket.", "Vaal pode tirar 1 nível da gema.", false),
                    ]
                    : [new(1, "Guia de Craft", "Veja as abas 'Melhores Bases' e 'Omens & Regras'", "Confira os melhores alvos e moedas atuais do PoE 2.", "", true)]
            );
        }

        var (ilvlIdeal, prefixos, sufixos, restricoes, receita) = RegrasPara(classe, item);
        var nivelEfetivo = ilvl ?? 0;

        var prefs = prefixos.Select(m => m with { Desbloqueado = ilvl is null || nivelEfetivo >= m.IlvlMinimo }).ToList();
        var sufs = sufixos.Select(m => m with { Desbloqueado = ilvl is null || nivelEfetivo >= m.IlvlMinimo }).ToList();
        var bloqueados = prefs.Count(m => !m.Desbloqueado) + sufs.Count(m => !m.Desbloqueado);

        var (veredito, resumoVeredito) = ClassificarVeredito(ilvl, ilvlIdeal, bloqueados);
        var passos = MontarPassos(item, receita, ilvl, ilvlIdeal, pAtuais, sAtuais, modo);
        var orcamento = modo == ModoCraft.Economico
            ? "League Start / Econômico: ~3–8 Exalted (sem Fracture/Divines)"
            : receita.Orcamento;

        return new AnaliseCraft(
            baseNome, perfilTexto, ilvl, ilvlIdeal, veredito, resumoVeredito,
            pAtuais, sAtuais, exato, resumoAfixos, orcamento, prefs, sufs, restricoes, passos
        );
    }

    sealed record ReceitaSlot(
        string BoneDesecration,          // Preserved/Ancient Rib | Jawbone | Collarbone
        string AlvoMagico,
        string GreaterEssenceEconomica,  // Nome REAL da API (ex: Greater Essence of Enhancement)
        string AlvoRegal,
        string AlvoExaltPrefixo,
        string AlvoExaltSufixo,
        string DicaDesecration,
        string Finalizacao,
        string Orcamento
    );

    static List<PassoCraft> MontarPassos(Item item, ReceitaSlot r, int? ilvl, int ilvlIdeal, int pAtuais, int sAtuais, ModoCraft modo)
    {
        var baixoIlvl = ilvl is not null && ilvl < ilvlIdeal - 5;
        var economico = modo == ModoCraft.Economico || baixoIlvl;
        var total = pAtuais + sAtuais;

        int passoAtual = item.Raridade switch
        {
            Raridade.Normal => 1,
            Raridade.Magico => 2,
            Raridade.Raro when total < 6 => 3,
            Raridade.Raro => 4,
            _ => 1,
        };

        if (economico)
        {
            var passosEco = new List<PassoCraft>
            {
                new(1, "Base Branca → Mágico (ou compre Mágica pronta)",
                    "1× Orb of Transmutation + 1× Orb of Augmentation (ou compre base Mágica já com 1 mod bom!)",
                    r.AlvoMagico,
                    "Dica League Start: comprar base azul já com 1 mod bom (T2/T3) economiza muito mais do que rolar do zero.",
                    passoAtual == 1),

                new(2, "Mágico → Raro (Garantir 3º mod barato)",
                    $"1× {r.GreaterEssenceEconomica} (garante mod fixo útil) · ou 1× Regal Orb",
                    r.AlvoRegal,
                    "No modo Econômico, Greater Essence dá um resultado sólido garantido (não é T1, mas já resolve o slot gastando pouco).",
                    passoAtual == 2),

                new(3, "Fechar 4º–6º mod (Sem queimar Divines)",
                    r.BoneDesecration.StartsWith("Não", StringComparison.Ordinal)
                        ? "1× Exalted Orb (joias raras têm no máximo 4 mods)"
                        : $"1× {r.BoneDesecration} (Well of Souls) + 2–3× Exalted Orb",
                    $"Prefixos: {r.AlvoExaltPrefixo}\nSufixos: {r.AlvoExaltSufixo}",
                    "Use 1 Exalted por vez. Se o item já ficou usável (vida/ES + 1–2 res), pare e guarde moeda para o próximo upgrade!",
                    passoAtual == 3 || passoAtual == 4),

                new(4, "Finalizar Item",
                    AjustarFinalizacao(item, r.Finalizacao),
                    "Coloque Runes de Resistência ou Defesa conforme o que faltou na sua build.",
                    "Não gaste Chaos/Omens/Divines em gear de League Start.",
                    false),
            };
            return passosEco;
        }

        var passos = new List<PassoCraft>
        {
            new(1, "Base Branca → Mágico (Caçar 1º T1/T2)",
                "1× Perfect (ou Greater) Orb of Transmutation + 1× Perfect/Greater Orb of Augmentation",
                r.AlvoMagico,
                "Greater/Perfect Transmute & Augment sobem o piso mínimo de tier (Essences normais/Greater NÃO dão T1 e só sobem Mágico→Raro). Se não vier T1/T2, pare e troque a base.",
                passoAtual == 1),

            new(2, "Mágico → Raro (3º mod + opção de Fracture)",
                $"1× Perfect/Greater Regal Orb (+ Omen of Sinistral/Dextral Coronation para escolher Prefixo/Sufixo)",
                r.AlvoRegal,
                "Se acertar um T1 muito raro no Raro de 3 mods, use 1× Fracturing Orb (chance 1/3 de travar o T1 para sempre). Se errar o fracture, recomece em outra base.",
                passoAtual == 2),

            new(3, "Fechar Prefixos (Sinistral) e Sufixos (Dextral)",
                $"1× {r.BoneDesecration} (Well of Souls) + 2–3× Perfect/Greater Exalted Orb · Omen of Sinistral Exaltation (Prefixo) / Dextral Exaltation (Sufixo)",
                $"Prefixos (Esquerda): {r.AlvoExaltPrefixo}\nSufixos (Direita): {r.AlvoExaltSufixo}",
                $"Desecration: {r.DicaDesecration}",
                passoAtual == 3),

            new(4, "Limpar Mod Ruim / Refino BiS",
                "1–3× Greater/Perfect Chaos Orb + Omen of Whittling (remove menor tier) · Sinistral/Dextral Erasure · Omen of Light (remove só Desecrated) · Divine Orb só se for GG",
                "Trocar 1 mod fraco sem destruir os T1 principais (ou usar Perfect Essence + Omen of Sinistral/Dextral Crystallisation para forçar 1 mod específico).",
                "Ative o Omen no inventário (borda vermelha) antes de usar a orb. Só gaste Omens/Fracture/Divines se o item pronto valer vários Divines.",
                passoAtual == 4),

            new(5, "Finalizar Item",
                AjustarFinalizacao(item, r.Finalizacao),
                "Maximizar Quality, Sockets/Runes (ou Catalysts/Anoint) antes de usar ou vender.",
                "Evite Vaal Orb a menos que aceite o risco de travar ou perder rolagens.",
                false),
        };

        return passos;
    }

    static string AjustarFinalizacao(Item item, string padrao)
    {
        var qOk = item.Qualidade is >= 20;
        var sOk = item.Sockets is >= 2;
        if (qOk && sOk)
            return $"✓ Já está com +{item.Qualidade}% Quality e {item.Sockets} sockets! Só encaixar Runes/Soul Cores finais.";
        if (qOk)
            return $"✓ Já está com +{item.Qualidade}% Quality · Falta apenas sockets/runes ({padrao}).";
        return padrao;
    }

    static (int P, int S, bool Exato, string Resumo) ContarLados(Item item)
    {
        if (item.NaoIdentificado) return (0, 0, false, "Não identificado — identifique com Scroll of Wisdom antes de craftar.");
        if (item.Raridade == Raridade.Normal) return (0, 0, true, "Normal · 0/3 Prefixos (Sinistral) · 0/3 Sufixos (Dextral)");
        if (item.Prefixos is { } p && item.Sufixos is { } s)
        {
            var max = item.Raridade == Raridade.Magico ? 1 : 3;
            return (p, s, true, $"{(item.Raridade == Raridade.Magico ? "Mágico" : "Raro")} · Prefixos: {p}/{max} ({Math.Max(0, max - p)} livre) · Sufixos: {s}/{max} ({Math.Max(0, max - s)} livre)");
        }
        var expl = item.Mods.Count(m => m.Tipo is "explicit" or "fractured" or "desecrated");
        var maxTotal = item.Raridade == Raridade.Magico ? 2 : 6;
        var pEst = Math.Min(expl / 2, maxTotal / 2);
        var sEst = Math.Min(expl - pEst, maxTotal / 2);
        return (pEst, sEst, false, $"{(item.Raridade == Raridade.Magico ? "Mágico" : "Raro")} · ~{Math.Min(expl, maxTotal)}/{maxTotal} afixos (ligue Cópia Avançada p/ ver Prefixos/Sufixos exatos)");
    }

    static (VereditoCraft, string) ClassificarVeredito(int? ilvl, int ilvlIdeal, int bloqueados)
    {
        if (ilvl is null)
            return (VereditoCraft.Bom, $"Item Level não detectado — ideal para esta base é ilvl {ilvlIdeal}+.");
        if (ilvl >= ilvlIdeal && bloqueados == 0)
            return (VereditoCraft.Excelente, $"★ Excelente base (ilvl {ilvl}): todos os Prefixos e Sufixos T1 estão liberados!");
        if (ilvl >= ilvlIdeal - 5)
            return (VereditoCraft.Bom, $"Boa base (ilvl {ilvl}), mas {bloqueados} mod(s) T1 pedem ilvl {ilvlIdeal}+.");
        return (VereditoCraft.BaixoIlvl, $"⚠ ilvl {ilvl} é baixo para endgame (ideal: {ilvlIdeal}+). Use só craft barato.");
    }

    static string? DetectarPerfilDefesa(Item item)
    {
        var d = item.Defesas;
        if (d is { TemAlguma: true })
        {
            var partes = new List<string>();
            if (d.Armadura is > 0) partes.Add("Armour (STR)");
            if (d.Evasao is > 0) partes.Add("Evasion (DEX)");
            if (d.EscudoEnergia is > 0) partes.Add("Energy Shield (INT)");
            return string.Join(" / ", partes);
        }
        var r = item.Requisitos;
        if (r is not null)
        {
            var partes = new List<string>();
            if (r.Forca is > 0) partes.Add("STR");
            if (r.Destreza is > 0) partes.Add("DEX");
            if (r.Inteligencia is > 0) partes.Add("INT");
            if (partes.Count > 0) return string.Join(" / ", partes);
        }
        return null;
    }

    static (int IlvlIdeal, List<ModAlvo> Prefixos, List<ModAlvo> Sufixos, List<string> Restricoes, ReceitaSlot Receita) RegrasPara(string classe, Item item)
    {
        var c = classe.ToLowerInvariant();
        var temArm = item.Defesas?.Armadura is > 0;
        var temEva = item.Defesas?.Evasao is > 0;
        var temEs = item.Defesas?.EscudoEnergia is > 0;
        var restricoes = new List<string>();

        string nomeDefesa = (temArm, temEva, temEs) switch
        {
            (false, false, true) => "Energy Shield",
            (false, true, false) => "Evasion",
            (true, false, false) => "Armour",
            (false, true, true) => "EV/ES",
            (true, false, true) => "AR/ES",
            (true, true, false) => "AR/EV",
            _ => "Defesa",
        };

        void RestricoesDefesa()
        {
            if (temArm || temEva || temEs)
            {
                var tem = new List<string>();
                var nao = new List<string>();
                if (temArm) tem.Add("Armour"); else nao.Add("Armour");
                if (temEva) tem.Add("Evasion"); else nao.Add("Evasion");
                if (temEs) tem.Add("Energy Shield"); else nao.Add("Energy Shield");
                restricoes.Add($"Pool de defesa exclusivo: rola apenas {string.Join(" + ", tem)} (nunca rola {string.Join(" / ", nao)}).");
            }
        }

        void AddDefesaPrefixos(List<ModAlvo> p, int ilvlT1)
        {
            if (temEs)
            {
                p.Add(new("T1 Flat Maximum Energy Shield", "Prefixo", "Defence", ilvlT1, false, "Core ES"));
                p.Add(new("T1 % Increased Energy Shield", "Prefixo", "Defence", ilvlT1, false, "Multiplica o Flat"));
                p.Add(new("T1 Hybrid % ES + Stun/Life", "Prefixo", "Defence", ilvlT1, false, "3º Prefixo ideal"));
            }
            if (temEva) p.Add(new("T1 Flat & % Evasion Rating", "Prefixo", "Defence", ilvlT1, false));
            if (temArm) p.Add(new("T1 Flat & % Armour", "Prefixo", "Defence", ilvlT1, false));
        }

        if (c.Contains("body armour") || c.Contains("body armor"))
        {
            RestricoesDefesa();
            if (temEs)
                restricoes.Add("Base com Energy Shield pode rolar Spirit (até 50–60) nos Prefixos — altíssimo valor para builds de aura/minion.");
            else
                restricoes.Add("Atenção: Spirit em peitoral só rola em bases com Energy Shield (INT ou Híbrida ES).");

            var p = new List<ModAlvo>();
            AddDefesaPrefixos(p, 82);
            if (temEs) p.Add(new("T1 Spirit (50+)", "Prefixo", "Spirit", 80, false, "Exclusivo base ES"));
            else p.Add(new("T1 Maximum Life", "Prefixo", "Life", 81, false));

            var s = new List<ModAlvo>
            {
                new("T1 Fire / Cold / Lightning Resistance (41–45%)", "Sufixo", "Resistance", 79, false, "Prioridade"),
                new("T1 Chaos Resistance (23–27%)", "Sufixo", "Chaos/Res", 81, false, "Muito valorizada"),
                new(temEs ? "T1 ES Recharge Rate / Faster Start" : "T1 Physical Damage Reduction", "Sufixo", "Defence", 78, false),
                new("T1 Attributes (INT / STR / DEX)", "Sufixo", "Attribute", 82, false),
            };
            var receita = new ReceitaSlot(
                "Preserved Rib (ou Ancient Rib)",
                temEs ? "Prefixo T1/T2 Flat ES (+91–96), % ES ou T1 Spirit (50+)." : $"Prefixo T1/T2 Flat/% {nomeDefesa} ou T1 Life.",
                temEs ? "Greater Essence of Enhancement (~68–79% ES fixo, sem T1)" : "Greater Essence of the Body (Life) / Enhancement",
                temEs ? "Fechar 2 Prefixos fortes (Flat ES + % ES ou Spirit) ou 1 Prefixo T1 + 1 Sufixo Res T1." : $"Fechar 2 Prefixos ({nomeDefesa} + Life).",
                temEs ? "Flat ES + % ES + Hybrid % ES (ou T1 Spirit) — use Omen of Sinistral Exaltation / Necromancy!" : $"Flat + % {nomeDefesa} + Maximum Life.",
                "2–3× T1 Resistências (Ele/Chaos), ES Recharge Rate ou Atributos.",
                "Use Preserved/Ancient Rib (+ Omen of Sinistral Necromancy para garantir Prefixo) e revele no Well of Souls (+ Omen of Abyssal Echoes para rerolar 1×) buscando Hybrid % ES!",
                "20× Armourer's Scrap + 2× Artificer's Orb (2 sockets de Rune).",
                "Econômico: ~2 Greater Transmute/Aug + 1 Regal/Essence + Preserved Rib + 2–3 Exalted · Endgame: Perfect Orbs + Fracture/Omens (~2–10+ Div)"
            );
            return (82, p, s, restricoes, receita);
        }

        if (c.Contains("boot"))
        {
            RestricoesDefesa();
            restricoes.Add("35% Movement Speed exige ilvl 82+ (ilvl 65–81 chega no máximo a 30%).");
            var p = new List<ModAlvo>
            {
                new("35% Movement Speed (T1)", "Prefixo", "Speed", 82, false, "Obrigatório em botas endgame"),
                new("30% Movement Speed (T2)", "Prefixo", "Speed", 65, false),
                new("T1 Maximum Life / Mana", "Prefixo", "Life", 78, false),
            };
            AddDefesaPrefixos(p, 82);
            var s = new List<ModAlvo>
            {
                new("T1 Fire / Cold / Lightning Resistance (41–45%)", "Sufixo", "Resistance", 79, false),
                new("T1 Chaos Resistance", "Sufixo", "Chaos/Res", 81, false),
                new("T1 Attributes (INT / DEX / STR)", "Sufixo", "Attribute", 82, false),
            };
            var receita = new ReceitaSlot(
                "Preserved Rib (ou Ancient Rib)",
                "Prefixo 30–35% Movement Speed + 1 mod útil (" + nomeDefesa + ", Life ou Resistência).",
                temEs ? "Greater Essence of Enhancement (ES fixo)" : "Greater Essence of the Body (Life)",
                "Fechar 35% Move Speed + T1/T2 " + nomeDefesa + " ou Life nos Prefixos.",
                "35% Movement Speed + Flat + % " + nomeDefesa + " (ou Life).",
                "2–3× T1 Resistências (Ele/Chaos) ou Atributos.",
                "Use Preserved Rib no Well of Souls (+ Omen of Sinistral/Dextral Necromancy) para escolher o 3º Prefixo ou a Resistência que faltar.",
                "20× Armourer's Scrap + 1× Artificer's Orb.",
                "Econômico: ~2 Greater Transmute/Aug + 1 Regal + Preserved Rib + 2–3 Exalted · Endgame: +1–4 Divines"
            );
            return (82, p, s, restricoes, receita);
        }

        if (c.Contains("glove"))
        {
            RestricoesDefesa();
            restricoes.Add("Luvas de ataque buscam Prefixos de Flat Damage + Sufixos de +2 Melee Skills / Attack Speed; bases ES focam ES + Res/Rarity.");
            var p = new List<ModAlvo>
            {
                new("T1 Flat Physical / Elemental Damage to Attacks", "Prefixo", "Attack", 80, false, "Core Dano"),
                new("T1 Maximum Life / Mana", "Prefixo", "Life", 78, false),
            };
            AddDefesaPrefixos(p, 82);
            var s = new List<ModAlvo>
            {
                new("+2 Level of all Melee Skills", "Sufixo", "Gem", 81, false, "Chase em luvas"),
                new("T1 Attack Speed", "Sufixo", "Speed", 77, false),
                new("T1 Critical Damage Bonus", "Sufixo", "Critical", 79, false),
                new("T1 Resistências Elementais / Chaos Res", "Sufixo", "Resistance", 79, false),
            };
            var receita = new ReceitaSlot(
                "Preserved Rib (ou Ancient Rib)",
                temEs ? "T1/T2 Flat/% ES + Resistência ou Rarity." : "T1 Flat Damage (Prefixo) ou +2 Melee Skills / Attack Speed (Sufixo).",
                temEs ? "Greater Essence of Enhancement (ES)" : "Greater Essence of Haste (AS) / Abrasion (Phys)",
                "Juntar 1–2 mods de Dano/ES nos Prefixos com Attack Speed ou +2 Melee nos Sufixos.",
                temEs ? "Flat ES + % ES + Hybrid ES." : "2× Flat Damage to Attacks + Life (ou Defesa).",
                "+2 Melee Skills + Attack Speed + Crit Bonus ou Resistências.",
                "Use Omen of Dextral Necromancy + Preserved Rib se precisar de Sufixo (+Skills/AS/Res) ou Sinistral para Prefixo de Dano/ES.",
                "20× Armourer's Scrap + 1× Artificer's Orb.",
                "Econômico: ~2 Greater Transmute/Aug + 1 Regal + Preserved Rib + 2–3 Exalted · Endgame: +1–4 Divines"
            );
            return (82, p, s, restricoes, receita);
        }

        if (c.Contains("helmet"))
        {
            RestricoesDefesa();
            restricoes.Add("+2 Minion Skills (Prefixo) e Rarity/Crit (Sufixos) são os grandes destaques; bases ES escalam muito no endgame.");
            var p = new List<ModAlvo>
            {
                new("+2 Level of all Minion Skills", "Prefixo", "Minion", 81, false, "Chase Minion"),
                new("T1 Maximum Life / Item Rarity", "Prefixo", "Life", 78, false),
            };
            AddDefesaPrefixos(p, 82);
            var s = new List<ModAlvo>
            {
                new("T1 Critical Hit Chance", "Sufixo", "Critical", 78, false),
                new("T1 Item Rarity", "Sufixo", "Rarity", 78, false),
                new("T1 Resistências Elementais / Chaos Res", "Sufixo", "Resistance", 79, false),
            };
            var receita = new ReceitaSlot(
                "Preserved Rib (ou Ancient Rib)",
                "T1/T2 " + nomeDefesa + " ou +2 Minion Skills + 1 Sufixo bom (Crit/Rarity/Res).",
                "Greater Essence of Enhancement (" + nomeDefesa + ") / Opulence (Rarity)",
                "Fechar 2 Prefixos fortes (" + nomeDefesa + " ou +2 Minion) + 1 Sufixo útil.",
                "Flat + % " + nomeDefesa + " + Hybrid (ou +2 Minion / Life).",
                "Crit Chance, Item Rarity, Resistências Elementais / Chaos Res.",
                "Use Preserved Rib no Well of Souls (+ Omen of Abyssal Echoes) para fechar o 3º Prefixo defensivo ou Sufixo de Resistência.",
                "20× Armourer's Scrap + 1× Artificer's Orb.",
                "Econômico: ~2 Greater Transmute/Aug + 1 Regal + Preserved Rib + 2–3 Exalted · Endgame: +1–3 Divines"
            );
            return (82, p, s, restricoes, receita);
        }

        if (c.Contains("shield") || c.Contains("buckler") || c.Contains("focus"))
        {
            var ehFocus = c.Contains("focus");
            if (ehFocus) restricoes.Add("Focus rola mods de Caster (+2 Spell Skills, Spell Damage, Cast Speed, ES) — não rola Block nem Armour.");
            else RestricoesDefesa();

            var p = ehFocus
                ? new List<ModAlvo>
                {
                    new("T1 % Spell / Elemental Damage", "Prefixo", "Caster", 81, false),
                    new("T1 Flat & % Energy Shield", "Prefixo", "Defence", 82, false),
                    new("T1 Maximum Mana", "Prefixo", "Mana", 78, false),
                }
                : new List<ModAlvo>
                {
                    new("T1 Increased Block Chance", "Prefixo", "Block", 75, false),
                    new("T1 Maximum Life", "Prefixo", "Life", 80, false),
                };
            if (!ehFocus) AddDefesaPrefixos(p, 82);

            var s = ehFocus
                ? new List<ModAlvo>
                {
                    new("+2 Level of all Spell Skills", "Sufixo", "Caster", 81, false, "Principal mod de Focus"),
                    new("T1 Cast Speed", "Sufixo", "Speed", 78, false),
                    new("T1 Spell Critical Hit Chance / Resistências", "Sufixo", "Critical", 79, false),
                }
                : new List<ModAlvo>
                {
                    new("T1 All Elemental Resistances", "Sufixo", "Resistance", 79, false),
                    new("T1 Physical Damage Reduction", "Sufixo", "Defence", 81, false),
                    new("T1 Chaos Resistance", "Sufixo", "Chaos/Res", 81, false),
                };
            var receita = new ReceitaSlot(
                "Preserved Rib (ou Ancient Rib)",
                ehFocus ? "+2 Spell Skills (Sufixo) ou T1 % Spell Damage / Flat ES (Prefixo)." : "T1 Block Chance + T1 " + nomeDefesa + " ou Life.",
                ehFocus ? "Greater Essence of Sorcery / Enhancement" : "Greater Essence of Enhancement / Body",
                ehFocus ? "Combinar +2 Spell Skills com % Spell Damage ou ES alto." : "Fechar Block + Defesa/Life nos Prefixos.",
                ehFocus ? "% Spell Damage + Flat ES + % ES." : "Block Chance + Flat/% " + nomeDefesa + " + Life.",
                ehFocus ? "+2 Spell Skills + Cast Speed + Spell Crit/Res." : "All Res + Chaos Res + Phys Damage Reduction.",
                "Use Omen of Sinistral/Dextral Necromancy + Preserved Rib para escolher o lado exato no Well of Souls.",
                "20× Armourer's Scrap + 1× Artificer's Orb.",
                "Econômico: ~2 Greater Transmute/Aug + 1 Regal + Preserved Rib + 2–3 Exalted · Endgame: +1–4 Divines"
            );
            return (82, p, s, restricoes, receita);
        }

        if (c.Contains("wand") || (c.Contains("staff") && !c.Contains("quarterstaff")) || c.Contains("sceptre"))
        {
            var ehStaff = c.Contains("staff");
            var ehSceptre = c.Contains("sceptre");
            if (ehSceptre) restricoes.Add("Sceptre foca Spirit + Aura/Ally Damage + +Minion Skills (não é arma de ataque).");
            else restricoes.Add(ehStaff ? "Staves (2H) rolam até +7 Spell Skills; Wands (1H) rolam até +5." : "Wands rolam até +5 Spell Skills (específico por elemento/físico/caos).");

            var p = ehSceptre
                ? new List<ModAlvo>
                {
                    new("T1 % Increased Spirit", "Prefixo", "Spirit", 81, false, "Core Sceptre"),
                    new("T1 Flat Spirit", "Prefixo", "Spirit", 80, false),
                    new("Allies deal % Increased Damage", "Prefixo", "Minion", 78, false),
                }
                : new List<ModAlvo>
                {
                    new("T1 % Spell / Elemental Damage", "Prefixo", "Caster", 81, false),
                    new("T1 Gain % Damage as Extra Element", "Prefixo", "Elemental", 78, false, "Multiplicador forte"),
                    new("T1 Hybrid % Spell + Mana", "Prefixo", "Caster", 80, false),
                };
            var s = ehSceptre
                ? new List<ModAlvo>
                {
                    new("+4/+5 Level of all Minion Skills", "Sufixo", "Minion", 81, false, "Chase"),
                    new("Allies Attack & Cast Speed", "Sufixo", "Speed", 78, false),
                    new("Presence Area / Intelligence", "Sufixo", "Attribute", 75, false),
                }
                : new List<ModAlvo>
                {
                    new(ehStaff ? "+7 Level of Spell Skills (T1)" : "+5 Level of Spell Skills (T1)", "Sufixo", "Caster", 81, false, "Maior multiplicador"),
                    new("T1 Cast Speed", "Sufixo", "Speed", 78, false),
                    new("T1 Spell Crit Chance / Crit Bonus", "Sufixo", "Critical", 79, false),
                };
            var receita = new ReceitaSlot(
                "Preserved Jawbone (ou Ancient Jawbone)",
                ehSceptre ? "T1 % Spirit (45%+) ou +4/+5 Minion Skills." : (ehStaff ? "+6/+7 Spell Skills" : "+4/+5 Spell Skills") + " + % Spell Damage.",
                ehSceptre ? "Greater Essence of Command" : "Greater Essence of Sorcery / Haste",
                ehSceptre ? "Juntar Spirit alto + +Minion Skills (se acertar T1, vale Fracture 1/3)." : "Juntar +5/+7 Skills com % Spell Damage ou Cast Speed (ótimo alvo de Fracture!).",
                ehSceptre ? "% Spirit + Flat Spirit + Allies Damage." : "% Spell Damage + Gain % Extra Element + Hybrid Spell/Mana.",
                ehSceptre ? "+4/+5 Minion Skills + Allies Speed + Presence." : "+5/+7 Spell Skills + Cast Speed + Spell Crit.",
                "Use Preserved/Ancient Jawbone (+ Omen of Sinistral Necromancy) no Well of Souls para fechar o 3º Prefixo de dano/Spirit; se errar, Omen of Light limpa só o Desecrated!",
                "20× Arcanist's Etcher (aumenta Spirit/Qualidade da base).",
                "Econômico: ~2 Greater Transmute/Aug + 1 Regal + Jawbone + 2–3 Exalted · Endgame: Fracture + Omens (~3–10+ Div)"
            );
            return (81, p, s, restricoes, receita);
        }

        if (c.Contains("bow") || c.Contains("crossbow") || c.Contains("quarterstaff") || c.Contains("mace")
            || c.Contains("sword") || c.Contains("axe") || c.Contains("spear") || c.Contains("dagger") || c.Contains("flail"))
        {
            var ehBow = c.Contains("bow") && !c.Contains("crossbow");
            restricoes.Add("Armas de ataque precisam de 2–3 Prefixos de dano (Flat + % Phys/Ele + Hybrid) — Sufixos só escalam o DPS base.");
            if (ehBow) restricoes.Add("Arcos ilvl 82+ podem rolar +2 Additional Arrows nos Sufixos (super raro/valioso).");

            var p = new List<ModAlvo>
            {
                new("T1 % Increased Physical Damage", "Prefixo", "Physical", 82, false, "Core pDPS"),
                new("T1 Flat Physical / Elemental Damage", "Prefixo", "Attack", 81, false),
                new("T1 Hybrid % Phys + Accuracy", "Prefixo", "Physical", 82, false, "3º Prefixo pDPS"),
            };
            var s = new List<ModAlvo>
            {
                new("T1 Attack Speed", "Sufixo", "Speed", 78, false),
                new("T1 Critical Hit Chance / Crit Bonus", "Sufixo", "Critical", 79, false),
                new("+Levels to Projectile / Melee / Attack Skills", "Sufixo", "Gem", 81, false),
            };
            if (ehBow) s.Insert(0, new("Bow Attacks fire +2 Additional Arrows", "Sufixo", "Attack", 82, false, "Chase"));

            var receita = new ReceitaSlot(
                "Preserved Jawbone (ou Ancient Jawbone)",
                "Prefixo T1/T2 % Physical (130%+) ou Flat Ele/Phys alto" + (ehBow ? " (ou Sufixo +2 Additional Arrows)." : "."),
                "Greater Essence of Abrasion (Phys) / Electricity / Ice / Haste (Attack Speed)",
                "Fechar 2 Prefixos de dano fortes (% Phys + Flat) — se acertar T1 % Phys puro, vale 1× Fracturing Orb (1/3)!",
                "% Physical + Flat Phys/Ele + Hybrid % Phys (use Omen of Sinistral Exaltation para forçar Prefixo!).",
                "Attack Speed + Crit Chance/Bonus + +Levels" + (ehBow ? " / +2 Arrows." : "."),
                "Com 3 Sufixos cheios (ou Omen of Sinistral Necromancy), use Preserved/Ancient Jawbone → Well of Souls (+ Abyssal Echoes) para fechar o 3º Prefixo de dano!",
                "20× Blacksmith's Whetstone + 2× Artificer's Orb (coloque Iron Runes +20% Phys ou Soul Cores).",
                "Econômico: ~2 Greater Transmute/Aug + 1 Regal + Jawbone + 2–3 Exalted · Endgame: Fracture + Omens (~3–12+ Div)"
            );
            return (82, p, s, restricoes, receita);
        }

        if (c.Contains("quiver"))
        {
            restricoes.Add("Quivers não têm mods de defesa — excelente densidade de Prefixos e Sufixos de dano para Bow builds.");
            var p = new List<ModAlvo>
            {
                new("T1 % Increased Damage with Bow Skills", "Prefixo", "Attack", 80, false),
                new("T1 Flat Physical / Elemental Damage to Attacks", "Prefixo", "Attack", 80, false),
                new("T1 Maximum Life / Accuracy", "Prefixo", "Life", 78, false),
            };
            var s = new List<ModAlvo>
            {
                new("+2 Level of all Projectile Skills", "Sufixo", "Gem", 81, false, "Principal sufixo"),
                new("T1 Attack Speed / Projectile Speed", "Sufixo", "Speed", 77, false),
                new("T1 Crit Chance / Crit Damage Bonus", "Sufixo", "Critical", 79, false),
            };
            var receita = new ReceitaSlot(
                "Preserved Jawbone (ou Ancient Jawbone)",
                "T1 % Bow Damage / Flat Damage (Prefixo) ou +2 Projectile Skills (Sufixo).",
                "Greater Essence of Battle / Haste / Abrasion",
                "Juntar 2 Prefixos de dano com +2 Projectile Skills ou Attack Speed.",
                "% Bow Damage + 2× Flat Damage (ou Life).",
                "+2 Projectile Skills + Attack Speed + Crit Chance/Bonus.",
                "Use Omen of Dextral Exaltation / Necromancy + Preserved Jawbone para focar os Sufixos (+2 Proj / AS / Crit).",
                "Quivers não aceitam Quality nem sockets — pronto para uso/venda!",
                "Econômico: ~2 Greater Transmute/Aug + 1 Regal + Jawbone + 2–3 Exalted · Endgame: +1–4 Divines"
            );
            return (81, p, s, restricoes, receita);
        }

        if (c.Contains("amulet"))
        {
            restricoes.Add("Amuletos aceitam 20× Catalysts (e Omen of Catalysing Exaltation!) + Anoint (3× Distilled Emotions).");
            var p = new List<ModAlvo>
            {
                new("T1 Spirit (50)", "Prefixo", "Spirit", 80, false, "Altíssima demanda"),
                new("T1 % Maximum Energy Shield / Life", "Prefixo", "Defence", 79, false),
                new("T1 Flat ES / Life / Mana", "Prefixo", "Defence", 79, false),
            };
            var s = new List<ModAlvo>
            {
                new("+3 Level of Projectile/Melee/Spell/Minion Skills", "Sufixo", "Gem", 81, false, "Mod mais caro"),
                new("T1 All Elemental Resistances", "Sufixo", "Resistance", 79, false),
                new("T1 Crit Chance / Crit Bonus / Attributes", "Sufixo", "Critical", 79, false),
            };
            var receita = new ReceitaSlot(
                "Preserved Collarbone (ou Ancient Collarbone)",
                "Sufixo +2/+3 Skills ou Prefixo T1 Spirit (45–50) / % ES.",
                "Greater Essence of Enhancement (ES) / the Infinite (Attributes)",
                "Se acertar +3 Skills ou T1 Spirit, vale 1× Fracturing Orb (1/3) para travar o mod!",
                "T1 Spirit + % Maximum ES/Life + Flat ES/Life.",
                "+3 Skills + All Elemental Res + Crit Chance/Bonus ou Attributes.",
                "Use Preserved/Ancient Collarbone → Well of Souls, ou aplique 20× Catalysts + Omen of Catalysing Exaltation para puxar o Exalted para a tag do Catalyst!",
                "20× Catalysts (Carapace/Flesh/Adaptive/Neural) + Anoint (3× Distilled Emotions).",
                "Econômico: ~2 Greater Transmute/Aug + 1 Regal + Collarbone + 2–3 Exalted · Endgame: Fracture + Omens (~3–10+ Div)"
            );
            return (81, p, s, restricoes, receita);
        }

        if (c.Contains("ring"))
        {
            restricoes.Add("Breach Rings chegam a 50% de Catalyst Quality (outros anéis param em 20%) — sinergia enorme com Omen of Catalysing Exaltation!");
            var p = new List<ModAlvo>
            {
                new("T1 Flat Physical / Elemental Damage to Attacks", "Prefixo", "Attack", 80, false),
                new("T1 Maximum Life / Mana", "Prefixo", "Life", 79, false),
                new("T1 Item Rarity / % Elemental Damage", "Prefixo", "Elemental", 80, false),
            };
            var s = new List<ModAlvo>
            {
                new("T1 All Elemental Resistances / Ele Res", "Sufixo", "Resistance", 79, false),
                new("T1 Chaos Resistance", "Sufixo", "Chaos/Res", 81, false),
                new("T1 Attributes / Cast Speed / Item Rarity", "Sufixo", "Attribute", 80, false),
            };
            var receita = new ReceitaSlot(
                "Preserved Collarbone (ou Ancient Collarbone)",
                "T1 Flat Damage ou Life/Mana alto + Resistência ou Attributes.",
                "Greater Essence of Insulation/Thawing/Grounding (Res) ou Ruin (Chaos Res) / the Infinite (Attr)",
                "Fechar 1–2 Prefixos fortes (Flat Dmg / Life / Mana) + 1 Sufixo de Res/Atributo.",
                "Flat Phys/Ele Damage + Life/Mana + Item Rarity.",
                "All Res + Chaos Res + Attributes / Cast Speed.",
                "Use Preserved Collarbone → Well of Souls, ou encha de Catalysts (Reaver/Tul/Xoph/Esh/Flesh) + Omen of Catalysing Exaltation para direcionar o Exalted!",
                "20× Catalysts (ou 50× Catalysts se for Breach Ring!).",
                "Econômico: ~2 Greater Transmute/Aug + 1 Regal + Collarbone + 2–3 Exalted · Endgame: +1–4 Divines"
            );
            return (81, p, s, restricoes, receita);
        }

        if (c.Contains("belt"))
        {
            restricoes.Add("Cintos são a fonte principal de Charm Slots extras (Prefixo), Life e Resistências (Sufixos).");
            var p = new List<ModAlvo>
            {
                new("+2 Charm Slots", "Prefixo", "Utility", 75, false, "Muito valorizado"),
                new("T1 Maximum Life", "Prefixo", "Life", 80, false),
                new("T1 Armour / Mana", "Prefixo", "Defence", 78, false),
            };
            var s = new List<ModAlvo>
            {
                new("T1 Resistências Elementais & Chaos Res", "Sufixo", "Resistance", 81, false),
                new("T1 Strength / Flask Recovery", "Sufixo", "Attribute", 75, false),
            };
            var receita = new ReceitaSlot(
                "Preserved Collarbone",
                "T1 Maximum Life ou +2 Charm Slots + 1 Resistência.",
                "Greater Essence of the Body (Life) / Insulation / Thawing / Grounding / Ruin",
                "Life alto + Charm Slots nos Prefixos + 1 Resistência.",
                "+2 Charm Slots + T1 Life + Armour/Mana.",
                "2–3× Resistências (Ele/Chaos) + Strength / Flask.",
                "Use Preserved Collarbone → Well of Souls + Omen of Dextral Exaltation para completar os Sufixos de Resistência.",
                "20× Catalysts (Flesh p/ Life ou Carapace/Adaptive).",
                "Econômico: ~2 Greater Transmute/Aug + 1 Regal + Collarbone + 2–3 Exalted"
            );
            return (81, p, s, restricoes, receita);
        }

        if (c.Contains("jewel"))
        {
            restricoes.Add("Joias raras têm no máximo 2 Prefixos + 2 Sufixos (4 mods total). Ruby=STR/Armour · Emerald=DEX/EV · Sapphire=INT/ES.");
            var p = new List<ModAlvo>
            {
                new("% Maximum Energy Shield / Armour / Evasion", "Prefixo", "Defence", 1, false),
                new("Elemental / Spell / Attack Damage", "Prefixo", "Damage", 1, false),
            };
            var s = new List<ModAlvo>
            {
                new("Attack / Cast Speed", "Sufixo", "Speed", 1, false),
                new("Critical Hit Chance / Crit Bonus", "Sufixo", "Critical", 1, false),
            };
            var receita = new ReceitaSlot(
                "Não usa Bones",
                "2 mods sinérgicos (ex.: % ES + Crit / Cast Speed na Sapphire).",
                "Regal Orb",
                "3º mod útil para a mesma build.",
                "% ES/Armour/EV + Damage.",
                "Attack/Cast Speed + Crit Chance/Bonus.",
                "Não gaste Omens em joias normais — rolar outra base custa quase nada.",
                "Opcional: 1× Vaal Orb para arriscar Corruption Implicit.",
                "Muito barato: ~1 Transmute + 1 Aug + 1 Regal + 1 Exalted"
            );
            return (75, p, s, restricoes, receita);
        }

        var padrao = new ReceitaSlot(
            "Preserved Rib / Jawbone / Collarbone", "1–2 mods T1/T2 úteis.", "Greater Essence complementar",
            "Fechar 3 mods sinérgicos.", "Prefixos principais de poder bruto.", "Sufixos de utilidade/resistência.",
            "Use o Bone da categoria (Rib/Jawbone/Collarbone) → Well of Souls para fechar o último mod.",
            "Subir Quality até 20% + sockets de Rune.", "Econômico: ~2 Greater Transmute/Aug + 1 Regal + 2–3 Exalted"
        );
        return (82,
            [new("T1 Prefixos principais da classe", "Prefixo", "Core", 82, false)],
            [new("T1 Sufixos (Resistências / Atributos / Velocidade)", "Sufixo", "Utility", 81, false)],
            restricoes, padrao);
    }
}
