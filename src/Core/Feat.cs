using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;

namespace Realwirtschaft
{
    /// <summary>Schalter eines Mod-Systems. Wert je Spielstand, Vorgabe aus der Config.</summary>
    public sealed class BOpt
    {
        public readonly ConfigEntry<bool> Entry;
        public readonly string Section, Key, Desc;
        public BOpt(ConfigEntry<bool> e, string sec, string key, string desc) { Entry = e; Section = sec; Key = key; Desc = desc; }
        public bool Value => Feat.Get(this);
        public bool Default => Entry.Value;
    }

    /// <summary>Zahlenwert (Stärke, Skalierung). Wert je Spielstand, Vorgabe aus der Config.</summary>
    public sealed class FOpt
    {
        public readonly ConfigEntry<float> Entry;
        public readonly string Section, Key, Desc;
        public readonly float Min, Max;
        public FOpt(ConfigEntry<float> e, string sec, string key, string desc, float min, float max) { Entry = e; Section = sec; Key = key; Desc = desc; Min = min; Max = max; }
        public float Value => Feat.Get(this);
        public float Default => Entry.Value;
    }

    /// <summary>
    /// Features je Spielstand (seit 1.6): Vor dem Spielstart lassen sich alle Systeme im Menü „Neues Spiel“ an- und ausschalten.
    /// Mit dem Spielstand werden die Werte festgeschrieben und sind danach nicht mehr änderbar. Ältere Spielstände übernehmen
    /// beim ersten Laden die Werte der Config; Systeme, die in einer neueren Version dazukommen, ebenfalls.
    /// </summary>
    public static class Feat
    {
        public static readonly List<BOpt> Bools = new List<BOpt>();
        public static readonly List<FOpt> Floats = new List<FOpt>();

        /// <summary>Auswahl im Menü „Neues Spiel“ (gilt für den nächsten neuen Spielstand).</summary>
        public static readonly Dictionary<string, bool> PendingB = new Dictionary<string, bool>();
        public static readonly Dictionary<string, float> PendingF = new Dictionary<string, float>();
        public static bool PendingActive;
        /// <summary>Im Menü „Neues Spiel“ gewählte Lieblingsmarken (seit 1.7).</summary>
        public static readonly HashSet<string> PendingIps = new HashSet<string>();

        public static bool Get(BOpt o)
        {
            var s = State.S;
            if (PendingActive && PendingB.TryGetValue(o.Key, out var p)) return p;
            if (s != null && s.FeatB != null && s.FeatB.TryGetValue(o.Key, out var v)) return v;
            return o.Entry.Value;
        }

        public static float Get(FOpt o)
        {
            var s = State.S;
            if (PendingActive && PendingF.TryGetValue(o.Key, out var p)) return p;
            if (s != null && s.FeatF != null && s.FeatF.TryGetValue(o.Key, out var v)) return v;
            return o.Entry.Value;
        }

        /// <summary>Menü „Neues Spiel“ geöffnet: Auswahl mit den Vorgaben der Config beginnen.</summary>
        public static void BeginPending()
        {
            if (PendingActive) return;
            PendingB.Clear(); PendingF.Clear(); PendingIps.Clear();
            foreach (var o in Bools) PendingB[o.Key] = o.Entry.Value;
            foreach (var o in Floats) PendingF[o.Key] = o.Entry.Value;
            PendingActive = true;
        }

        public static void CancelPending() { PendingActive = false; }

        /// <summary>Werte in den Spielstand schreiben. <paramref name="fresh"/>: neues Spiel aus dem Menü (Auswahl übernehmen).</summary>
        public static void Snapshot(ModState s, bool fresh)
        {
            if (s == null) return;
            bool usePending = fresh && PendingActive;
            if (s.FeatB == null) s.FeatB = new Dictionary<string, bool>();
            if (s.FeatF == null) s.FeatF = new Dictionary<string, float>();
            int added = 0;
            foreach (var o in Bools)
            {
                if (s.FeatB.ContainsKey(o.Key) && !usePending) continue;
                s.FeatB[o.Key] = usePending && PendingB.TryGetValue(o.Key, out var p) ? p : o.Entry.Value;
                added++;
            }
            foreach (var o in Floats)
            {
                if (s.FeatF.ContainsKey(o.Key) && !usePending) continue;
                s.FeatF[o.Key] = usePending && PendingF.TryGetValue(o.Key, out var p) ? p : o.Entry.Value;
                added++;
            }
            if (usePending) { s.ReservedIps = PendingIps.ToList(); s.ReservedNotified = new List<string>(); if (PendingIps.Count > 0) Plugin.Log.LogInfo($"Markenreservierung: {PendingIps.Count} Marken für dich reserviert."); }
            if (fresh) PendingActive = false;
            if (added > 0)
                Plugin.Log.LogInfo($"Features für diesen Spielstand festgeschrieben ({added} Werte{(usePending ? ", Auswahl aus dem Menü Neues Spiel" : ", Vorgabe aus der Config")}): "
                    + string.Join(", ", Bools.Where(o => !s.FeatB[o.Key]).Select(o => o.Key).DefaultIfEmpty("alle Systeme an")));
        }

        // ------------------------------------------------------------ Anzeige
        static readonly Dictionary<string, string[]> Names = new Dictionary<string, string[]>
        {
            { "Aktienmarkt", new[] { "Börse, Aktien & CEOs", "Stock market & CEOs" } },
            { "TochterfirmenSteuerung", new[] { "Tochterfirmen nur auf Auftrag", "Subsidiaries on order only" } },
            { "Finanzierungsrunden", new[] { "Finanzierungsrunden", "Funding rounds" } },
            { "GamepassLizenzen", new[] { "Gamepass-Lizenzen", "Game pass licensing" } },
            { "Katalog", new[] { "Katalog & Comeback-Updates", "Back catalogue & updates" } },
            { "KatalogAuchFuerNPC", new[] { "Katalog auch für NPC-Spiele", "Catalogue for NPC games" } },
            { "Steuern", new[] { "Unternehmenssteuern", "Corporate taxes" } },
            { "Lohnnebenkosten", new[] { "Lohnnebenkosten", "Payroll taxes" } },
            { "PersonalUndTarif", new[] { "Personal & Tarif", "Staff & wages" } },
            { "Konjunktur", new[] { "Konjunktur", "Economic cycles" } },
            { "PrognoseRatingAnleihen", new[] { "Prognose, Rating & Anleihen", "Guidance, rating & bonds" } },
            { "BankErweitert", new[] { "Erweiterte Bank & Kredite", "Extended bank & loans" } },
            { "Vorstand", new[] { "Vorstand & Manager", "Board & executives" } },
            { "AktivereRivalen", new[] { "Aktivere Rivalen", "More active rivals" } },
            { "StudioStandorte", new[] { "Studios an echten Standorten", "Studios at real locations" } },
            { "Releasekalender", new[] { "Releasekalender", "Release calendar" } },
            { "CrowdfundingUndPublishing", new[] { "Crowdfunding & Publishing-Vorschuss", "Crowdfunding & publishing advances" } },
            { "PlattformUndAbodienste", new[] { "Plattform-Deals & Abodienste", "Platform deals & subscriptions" } },
            { "Seasons", new[] { "Seasons & Live-Service", "Seasons & live service" } },
            { "Jugendschutz", new[] { "Jugendschutz je Land", "Age ratings per country" } },
            { "Belegschaft", new[] { "Belegschaft: Entlassungen, Remote, Aktien", "Workforce: layoffs, remote, equity" } },
            { "Rechtsstreitigkeiten", new[] { "Rechtsstreitigkeiten", "Lawsuits" } },
            { "RankingUndJahresbericht", new[] { "Branchenranking & Jahresbericht", "Industry ranking & annual report" } },
            { "Halbleiter", new[] { "Halbleitersparte", "Semiconductor division" } },
            { "Auslagerung", new[] { "Auslagerung", "Outsourcing" } },
            { "PCStores", new[] { "PC-Stores & eigener Store", "PC stores & own store" } },
            { "KonsolenUndMobileStores", new[] { "Konsolen- & Mobile-Store-Gebühren", "Console & mobile store fees" } },
            { "SteamGehoertZuValve", new[] { "Steam gehört zu Valve", "Steam belongs to Valve" } },
            { "Messen", new[] { "Messen & Ankündigungen", "Fairs & announcements" } },
            { "GameAwards", new[] { "Game Awards", "Game awards" } },
            { "Streamer", new[] { "Streamer & Let's Plays", "Streamers & let's plays" } },
            { "EchteStreamer", new[] { "Echte Streamer (Namen & Reichweiten)", "Real streamers (names & reach)" } },
            { "StreamerImmer", new[] { "Streamer ab 2010, keiner hört auf", "Streamers from 2010, nobody quits" } },
            { "EchteFilmtalente", new[] { "Echte Filmleute (Regie, Drehbuch, Schauspiel)", "Real film people (directors, writers, actors)" } },
            { "Insolvenzauktionen", new[] { "Insolvenzauktionen", "Insolvency auctions" } },
            { "Wertungsboni", new[] { "Wertungsboni", "Rating bonuses" } },
            { "ESport", new[] { "E-Sport", "Esports" } },
            { "FilmstudioAusbau", new[] { "Großes Filmstudio (Originalfilme, Filmrechte, Ensemble, Streaming)", "Extended film studio (original films, film rights, ensemble, streaming)" } },
            { "Verfilmungen", new[] { "Verfilmungen & Serien", "Film & TV adaptations" } },
            { "ReviewsUndEarlyAccess", new[] { "Reviews, Embargos & Early Access", "Reviews, embargoes & early access" } },
            { "KIWerkzeuge", new[] { "KI-Werkzeuge (ab 2021)", "AI tools (from 2021)" } },
            { "FanConvention", new[] { "Eigene Fan-Convention", "Own fan convention" } },
            { "MitarbeiterSkill100", new[] { "Neue Mitarbeiter mit Skill 100 in allem", "New staff with skill 100 in everything" } },
            { "TickerImWochenbericht", new[] { "Tickermeldungen im Wochenbericht bündeln", "Bundle ticker messages in the weekly report" } },
            { "SteamSales", new[] { "Steam-Sales (ab 2007)", "Steam sales (from 2007)" } },
            { "ModSupport", new[] { "Mod-Support & Workshop", "Mod support & workshop" } },
            { "Leerverkaeufe", new[] { "Leerverkäufe", "Short selling" } },
            { "TochterBoersengang", new[] { "Tochterfirmen an die Börse bringen", "Take subsidiaries public" } },
            { "Entwicklerteams", new[] { "Entwicklerteams mit Raum-Automatik", "Development teams with room automation" } },
            { "KopierschutzAutomatik", new[] { "Neuer Kopierschutz/Anti-Cheat: sofort kaufen & einbauen", "New copy protection/anti-cheat: buy & add right away" } },
            { "MehrereTueren", new[] { "Mehrere Türen pro Raum (bis 4)", "Several doors per room (up to 4)" } },
            { "CrossGen", new[] { "Cross-Gen-Fassungen (eine Konsolengeneration zurück)", "Cross-gen versions (one console generation back)" } },
            { "FreiPlatzieren", new[] { "Gegenstände frei platzieren (Überlappen erlaubt)", "Place objects freely (overlap allowed)" } },
            { "EngineWarnung", new[] { "Warnung bei veralteten Engine-Features", "Warning for outdated engine features" } },
            { "Controller", new[] { "Eigene Controller (Hardwareabteilung)", "Own controllers (hardware department)" } },
            { "PublishingBoerse", new[] { "Publishing-Börse, Verträge, Ruf & Label", "Publishing exchange, contracts, reputation & label" } },
            { "ExterneFertigung", new[] { "Externe Fertigung (ohne Produktionsraum)", "External manufacturing (no production room)" } },
            { "Sportlizenzen", new[] { "Sportlizenzen (Ligen, Verbände, Ausschreibungen)", "Sports licenses (leagues, tenders)" } },
            { "Lokalisierung", new[] { "Lokalisierung nach echten Märkten", "Localization by real markets" } },
            { "MMOPflege", new[] { "MMO-Pflege: Patches, Add-on-Müdigkeit, lange Laufzeit", "MMO care: patches, add-on fatigue, long life" } },
            { "FreeToPlay", new[] { "Free-to-Play: Monetarisierung, Wale, Spielerkauf, Banner, Ruf", "Free-to-play: monetization, whales, user acquisition, banners, reputation" } },
            { "Spielemagazine", new[] { "Echte Spielemagazine & Pressespiegel", "Real game magazines & press reviews" } },
            { "RemasterFrei", new[] { "Remaster frei gestalten (Genre, Thema, Regler)", "Free remasters (genre, topic, sliders)" } },
            { "PlattformenFlexibel", new[] { "Plattformen tauschen & bis zu 16 Plattformen", "Swap platforms & up to 16 platforms" } },
            { "SandboxWissen", new[] { "Sandbox-Wissen: alle Kombinationen & Idealwerte", "Sandbox knowledge: all combinations & ideal values" } },
            { "KonzernAbteilungen", new[] { "Konzern-Marketing & Rechtsabteilung", "Corporate marketing & legal" } },
            { "Kostendeckel", new[] { "Kostendeckel (AAAA max. 2 Mrd. $)", "Cost cap (AAAA max $2bn)" } },
            { "Lohnindex", new[] { "Lohnindex (Inflation)", "Wage index (inflation)" } },
            { "Marktgehaelter", new[] { "Marktgehälter (nach Beruf statt Können)", "Market salaries (by profession, not skill)" } },
            { "KonjunkturStaerke", new[] { "Stärke der Konjunktur", "Economic cycle strength" } },
            { "LohnindexStaerke", new[] { "Stärke des Lohnindex", "Wage index strength" } },
            { "BudgetSkalierung", new[] { "Skalierung der Richtbudgets", "Reference budget scale" } },
            { "EntwicklungszeitSkalierung", new[] { "Skalierung der Entwicklungszeit", "Development time scale" } },
            { "Boersenvolatilitaet", new[] { "Börsenvolatilität", "Stock volatility" } },
            { "KatalogVerkaufsSkalierung", new[] { "Katalogverkäufe", "Catalogue sales" } },
        };

        public static string Name(string key) => Names.TryGetValue(key, out var n) ? (Loc.De ? n[0] : n[1]) : key;

        /// <summary>Gruppen für die Anzeige.</summary>
        public static readonly string[][] Groups =
        {
            new[] { "Wirtschaft & Börse", "Economy & stock market", "Aktienmarkt", "Finanzierungsrunden", "PrognoseRatingAnleihen", "BankErweitert", "Konjunktur", "Steuern", "Lohnnebenkosten", "AktivereRivalen", "RankingUndJahresbericht", "Insolvenzauktionen", "Leerverkaeufe", "TickerImWochenbericht" },
            new[] { "Konzern & Personal", "Group & staff", "TochterfirmenSteuerung", "StudioStandorte", "Vorstand", "KonzernAbteilungen", "PersonalUndTarif", "Belegschaft", "Rechtsstreitigkeiten", "Jugendschutz", "Halbleiter", "Auslagerung", "TochterBoersengang" },
            new[] { "Spiele & Vertrieb", "Games & distribution", "Katalog", "KatalogAuchFuerNPC", "GamepassLizenzen", "PlattformUndAbodienste", "Seasons", "Releasekalender", "CrowdfundingUndPublishing", "Wertungsboni", "PCStores", "KonsolenUndMobileStores", "SteamGehoertZuValve", "PlattformenFlexibel", "SteamSales", "ModSupport", "PublishingBoerse", "Sportlizenzen", "Lokalisierung", "MMOPflege", "FreeToPlay" },
            new[] { "Branche & Medien", "Industry & media", "Messen", "GameAwards", "Streamer", "EchteStreamer", "StreamerImmer", "ESport", "Verfilmungen", "FilmstudioAusbau", "EchteFilmtalente", "ReviewsUndEarlyAccess", "Spielemagazine", "KIWerkzeuge", "FanConvention" },
            new[] { "Studio", "Studio", "Entwicklerteams", "KopierschutzAutomatik", "MehrereTueren", "FreiPlatzieren", "CrossGen", "EngineWarnung", "Controller", "ExterneFertigung", "RemasterFrei" },
            new[] { "Sandbox", "Sandbox", "SandboxWissen", "MitarbeiterSkill100" },
            new[] { "Realismus", "Realism", "Marktgehaelter", "Lohnindex", "Kostendeckel", "KonjunkturStaerke", "LohnindexStaerke", "BudgetSkalierung", "EntwicklungszeitSkalierung", "Boersenvolatilitaet", "KatalogVerkaufsSkalierung" },
        };

        public static BOpt BoolByKey(string k) => Bools.FirstOrDefault(o => o.Key == k);
        public static FOpt FloatByKey(string k) => Floats.FirstOrDefault(o => o.Key == k);
    }
}
