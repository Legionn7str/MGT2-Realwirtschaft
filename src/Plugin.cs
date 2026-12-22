using System;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        public const string GUID = "de.mgt2.realwirtschaft";
        public const string NAME = "Realwirtschaft";
        public const string VERSION = "1.18.3";

        public static Plugin I;
        public static BepInEx.Logging.ManualLogSource Log;
        static int _errorCount;

        /// <summary>Für die Diagnose-Seite (seit 1.10): Patch-Bilanz und die letzten Warnungen/Fehler der Mod.</summary>
        public static int PatchesOk, PatchesFailed;
        public static readonly System.Collections.Generic.List<string> Problems = new System.Collections.Generic.List<string>();
        public static int ProblemCount;

        sealed class ProblemListener : BepInEx.Logging.ILogListener
        {
            public void LogEvent(object sender, BepInEx.Logging.LogEventArgs e)
            {
                try
                {
                    if (e.Source == null || e.Source.SourceName != NAME) return;
                    if ((e.Level & (BepInEx.Logging.LogLevel.Warning | BepInEx.Logging.LogLevel.Error | BepInEx.Logging.LogLevel.Fatal)) == 0) return;
                    ProblemCount++;
                    string lvl = (e.Level & BepInEx.Logging.LogLevel.Warning) != 0 ? "Warnung" : "Fehler";
                    string txt = e.Data?.ToString() ?? "";
                    if (txt.Length > 600) txt = txt.Substring(0, 600) + " …";
                    string when = "";
                    try { when = G.M ? $"{G.Year}/{G.Month}/{G.Week} " : ""; } catch { }
                    Problems.Add($"[{DateTime.Now:HH:mm:ss}] {when}{lvl}: {txt}");
                    if (Problems.Count > 40) Problems.RemoveAt(0);
                }
                catch { }
            }
            public void Dispose() { }
        }

        void Awake()
        {
            I = this;
            Log = Logger;
            try { BepInEx.Logging.Logger.Listeners.Add(new ProblemListener()); } catch { }
            Cfg.Bind(Config);
            var h = new Harmony(GUID);
            int ok = 0, fail = 0;
            foreach (var t in typeof(Plugin).Assembly.GetTypes())
            {
                if (!t.GetCustomAttributes(typeof(HarmonyPatch), false).Any()) continue;
                try { h.CreateClassProcessor(t).Patch(); ok++; }
                catch (Exception e) { fail++; Log.LogError("Patch fehlgeschlagen: " + t.Name + " -> " + e.Message); }
            }
            PatchesOk = ok; PatchesFailed = fail;
            Log.LogInfo($"{NAME} {VERSION} geladen ({ok} Patches aktiv, {fail} fehlgeschlagen).");
        }

        void Update()
        {
            try { Runtime.Update(); }
            catch (Exception e) { Err("Update", e); }
        }

        public static void Err(string where, Exception e)
        {
            _errorCount++;
            if (_errorCount < 60) Log.LogError("[" + where + "] " + e);
        }

        public static void Dbg(string msg)
        {
            if (Cfg.Debug.Value) Log.LogInfo(msg);
        }
    }

    /// <summary>Alle Einstellungen (BepInEx/config/de.mgt2.realwirtschaft.cfg).</summary>
    public static class Cfg
    {
        public static ConfigEntry<string> Language;
        public static ConfigEntry<bool> Debug;

        // Systeme und Realismus-Werte gelten je Spielstand (Feat): Die Config liefert nur die Vorgabe für neue Spiele.
        public static BOpt StockMarket;
        public static BOpt Chips;
        public static BOpt Outsourcing;
        public static BOpt Stores, ConsoleStoreFees, MergeSteamValve, Fairs, Awards, Streamers, Auctions, ReviewBonus;
        public static BOpt Esports, CorpDepartments, CostCap, RealCreators, StreamersAlways, RealTalents;
        public static BOpt Adaptations, ReviewsEA, AiTools, Conventions;
        public static BOpt SandboxKnowledge, SandboxSkill100;
        public static BOpt FlexPlatforms;
        public static BOpt WeeklyBundle, SteamSalesOpt, ModSupportOpt, ShortSelling, SubIpo;
        public static BOpt DevTeams, CopyProtectAuto, MultiDoor, EngineWarn, CtrlDev, FreePlace, CrossGen, CineStudio;
        public static BOpt PubExchange, ExtPress, RemasterFree;
        public static BOpt MagazinesOpt;
        public static BOpt SportOpt, LocalizationOpt, MmoOpt, F2pOpt;
        public static BOpt SubsidiaryControl;
        public static BOpt Funding;
        public static BOpt GamePassDeals;
        public static BOpt Catalog;
        public static BOpt CatalogNpc;
        public static BOpt Taxes;
        public static BOpt PayrollTaxes;
        public static BOpt Personnel;
        public static BOpt Macro;
        public static FOpt MacroStrength;
        public static BOpt CapitalMarket, BankPlus;
        public static BOpt Board;
        public static BOpt Rivals;
        public static BOpt Studios;
        public static BOpt Calendar;
        public static BOpt ProjectFinance;
        public static BOpt PlatformDeals;
        public static BOpt Seasons;
        public static BOpt AgeRating;
        public static BOpt Workforce;
        public static BOpt Legal;
        public static BOpt Ranking;

        public static BOpt WageIndex, MarketWages;
        public static FOpt WageIndexStrength;
        public static FOpt BudgetScale;
        public static FOpt DevTimeScale;
        public static FOpt MarketVolatility;
        public static FOpt CatalogSalesScale;

        static BOpt B(ConfigFile c, string sec, string key, bool def, string desc)
        {
            var o = new BOpt(c.Bind(sec, key, def, desc), sec, key, desc);
            Feat.Bools.Add(o);
            return o;
        }

        static FOpt F(ConfigFile c, string sec, string key, float def, string desc, float min, float max)
        {
            var o = new FOpt(c.Bind(sec, key, def, new ConfigDescription(desc, new AcceptableValueRange<float>(min, max))), sec, key, desc, min, max);
            Feat.Floats.Add(o);
            return o;
        }

        public static void Bind(ConfigFile c)
        {
            Language = c.Bind("Allgemein", "Sprache", "Deutsch", new ConfigDescription("Auto = Spielsprache (Deutsch wenn das Spiel auf Deutsch läuft, sonst Englisch), Deutsch, English", new AcceptableValueList<string>("Auto", "Deutsch", "English")));
            Debug = c.Bind("Allgemein", "DebugLog", false, "Ausführliche Logausgaben in BepInEx/LogOutput.log");

            StockMarket = B(c, "Systeme", "Aktienmarkt", true, "Börse, Aktien, Beteiligungen, Übernahmen, CEOs");
            SubsidiaryControl = B(c, "Systeme", "TochterfirmenSteuerung", true, "Tochterfirmen entwickeln nur noch auf Auftrag");
            Funding = B(c, "Systeme", "Finanzierungsrunden", true, "Finanzierungsrunden für dich und andere Studios");
            GamePassDeals = B(c, "Systeme", "GamepassLizenzen", true, "Fremde Spiele für den eigenen Gamepass lizenzieren");
            Catalog = B(c, "Systeme", "Katalog", true, "Spiele wandern nach dem Kerngeschäft in den Katalog und verkaufen weiter");
            CatalogNpc = B(c, "Systeme", "KatalogAuchFuerNPC", true, "Auch NPC-Spiele verkaufen im Katalog weiter (beeinflusst NPC-Finanzen und Aktienkurse)");
            Taxes = B(c, "Systeme", "Steuern", true, "Unternehmenssteuern, Vorauszahlungen, Verlustvortrag, Betriebsprüfungen");
            PayrollTaxes = B(c, "Systeme", "Lohnnebenkosten", true, "Arbeitgeberanteile zur Sozialversicherung je nach Firmensitz");
            Personnel = B(c, "Systeme", "PersonalUndTarif", true, "Tarifverträge, Gehaltsverzicht, Boni, Streiks");
            Macro = B(c, "Systeme", "Konjunktur", true, "Konjunktur wirkt auf Spieleverkäufe (Crash 1983, Finanzkrise, Pandemie-Boom …)");
            CapitalMarket = B(c, "Systeme", "PrognoseRatingAnleihen", true, "Jahresprognose, Kreditrating und Unternehmensanleihen");
            BankPlus = B(c, "Systeme", "BankErweitert", true, "Erweiterte Bank: Kontokorrent-Zins nach Leitzins und Rating, Rahmen nach Umsatz, Betriebsmittel-, Investitions-, Förder- und Überbrückungskredite");
            Board = B(c, "Systeme", "Vorstand", true, "Eigener Vorstand (CFO, CTO, CMO, COO) und Abwerben von Managern");
            Rivals = B(c, "Systeme", "AktivereRivalen", true, "NPC-Übernahmen, Konsolidierungswellen, Bietergefechte, Kaufangebote für deine Töchter");
            Studios = B(c, "Systeme", "StudioStandorte", true, "Studios an echten Standorten gründen (Lohnniveau, Förderungen)");
            Calendar = B(c, "Systeme", "Releasekalender", true, "Kannibalisierung zwischen eigenen Releases und großen Konkurrenztiteln");
            ProjectFinance = B(c, "Systeme", "CrowdfundingUndPublishing", true, "Crowdfunding (ab 2009) und Publishing-Vorschüsse gegen Lizenzgebühren");
            PlatformDeals = B(c, "Systeme", "PlattformUndAbodienste", true, "Plattform-Deals (Co-Marketing, Exklusivität) und konkurrierende Abodienste");
            Seasons = B(c, "Systeme", "Seasons", true, "Seasons und Live-Service für Spiele im Handel und im Katalog");
            AgeRating = B(c, "Systeme", "Jugendschutz", true, "Jugendschutz je Land (Indizierung, AO-Rating, Lootbox-Verbot …)");
            Workforce = B(c, "Systeme", "Belegschaft", true, "Entlassungen mit Abfindung je Land, Remote-Arbeit ab 2020, Mitarbeiteraktien");
            Legal = B(c, "Systeme", "Rechtsstreitigkeiten", true, "Klone, Markenstreit, Sammelklagen, Patente");
            Ranking = B(c, "Systeme", "RankingUndJahresbericht", true, "Branchenranking und Jahresbericht zum Jahreswechsel");
            Chips = B(c, "Systeme", "Halbleiter", true, "Eigene Halbleitersparte: Chips entwerfen, fertigen, verkaufen, Fabriken bauen");
            Outsourcing = B(c, "Systeme", "Auslagerung", true, "Dienstleister (Grafik, Sound, Mocap, QA, Support, Marketing, Merchandising), Server-Miete, Live-Betrieb, Tochter-Hilfe, IP-Aufträge an Fremdentwickler");
            Stores = B(c, "Systeme", "PCStores", true, "Echte PC-Stores (Steam, GOG, Epic, Battle.net, Microsoft …) mit Gebühren, Exklusivdeals und eigenem Store");
            ConsoleStoreFees = B(c, "Systeme", "KonsolenUndMobileStores", true, "Konsolen- und Mobile-Stores behalten ihren Anteil an Digitalverkäufen (30 %, Mobile ab 2021 teils 15 %)");
            MergeSteamValve = B(c, "Systeme", "SteamGehoertZuValve", true, "Steam aus dem Realism Mod wird nicht als eigene Firma geführt, sondern gehört zu Valve");
            Fairs = B(c, "Systeme", "Messen", true, "Summer CES / E3 / Games Convention / Gamescom statt Mad Games Convention, Showcases, Ankündigungen");
            Awards = B(c, "Systeme", "GameAwards", true, "Arkie / Golden Joystick / Spike VGA / The Game Awards mit allen Kategorien statt Mad Games Awards");
            Streamers = B(c, "Systeme", "Streamer", true, "Streamer und Let's Plays ab 2011");
            RealCreators = B(c, "Systeme", "EchteStreamer", true, "Echte Streamer und Let's Player aus Deutschland und aller Welt (Reichweiten als Richtwerte) plus fiktiver Nachwuchs; aus = nur fiktive Namen");
            StreamersAlways = B(c, "Systeme", "StreamerImmer", true, "Streamer-Szene ab 2010, alle echten Creator kommen bis 2025 nach und nach ab ihrem Startjahr dazu, und niemand hört auf");
            Auctions = B(c, "Systeme", "Insolvenzauktionen", true, "Firmen gehen nicht einfach unter: Sanierung, Übernahme oder Versteigerung von Firma und IPs");
            ReviewBonus = B(c, "Systeme", "Wertungsboni", true, "Wertungsboni in Publishing-Verträgen und IP-Aufträgen");
            Esports = B(c, "Systeme", "ESport", true, "E-Sport: Turniere und Ligen für eigene Spiele, eigenes Team, Sponsoring, Übertragungsrechte");
            RealTalents = B(c, "Systeme", "EchteFilmtalente", true, "Echte Regisseure, Showrunner, Autoren und Schauspieler ab ihrem Karrierestart statt erfundener Namen; sie verschwinden nie");
            CineStudio = B(c, "Systeme", "FilmstudioAusbau", true, "Großes Filmstudio: Originalfilme, Filmrechte für mehrere Filme oder für immer (Marvel, Der Herr der Ringe …), Ensemble-Besetzung, Studiochef, Animations- und Effektabteilung, Drehtagebuch, Regionen, Koproduktionen, Bibliothek, eigener Sender und Streamingdienst, Festivals, Spiele zu fremden Filmen, echte Kinohits als Konkurrenz");
            Adaptations = B(c, "Systeme", "Verfilmungen", true, "Verfilmungen und Serien deiner Spielmarken: eigene Vorschläge an Filmstudios und Streamingdienste oder Angebote");
            ReviewsEA = B(c, "Systeme", "ReviewsUndEarlyAccess", true, "Review-Embargos, Nutzerwertungen mit Review-Bombing und Rückerstattungen, Early Access ab 2009");
            AiTools = B(c, "Systeme", "KIWerkzeuge", true, "KI-Werkzeuge in der Entwicklung ab 2021: schneller und günstiger, aber mit Gegenwind von Spielern und Personal");
            Conventions = B(c, "Systeme", "FanConvention", true, "Eigene Fan-Convention ab 1996 mit Panels, Konzert, Cosplay, E-Sport-Finale und Ankündigungen");
            SandboxKnowledge = B(c, "Sandbox", "SandboxWissen", false, "Alle Kombinationen und Idealwerte sichtbar: passende Themen, Zielgruppen und Subgenres, ideale Designschwerpunkte und Ausrichtung sowie ideale Arbeitsprioritäten (Gameplay/Grafik/Sound/Technik), dazu der Genre-Kompass. Ohne die übrigen Sandbox-Vorteile des Spiels");
            SandboxSkill100 = B(c, "Sandbox", "MitarbeiterSkill100", false, "Neu eingestellte Mitarbeiter haben in allen Fähigkeiten Stufe 100, die Lerngrenze für fachfremde Fähigkeiten (50/60) entfällt. Das Gehalt richtet sich wie im Spiel nach den Fähigkeiten");
            FlexPlatforms = B(c, "Systeme", "PlattformenFlexibel", true, "Plattformen während der Entwicklung jederzeit tauschen und bis zu 16 Plattformen je Spiel (Plätze 5–16 über eine eigene Liste)");
            WeeklyBundle = B(c, "Systeme", "TickerImWochenbericht", true, "Tickermeldungen der Mod werden gesammelt und kommen gebündelt im Wochenbericht (Übersicht → Wochenberichte)");
            SteamSalesOpt = B(c, "Systeme", "SteamSales", true, "Steam-Sales: Winter-Sale ab 2007, Sommer-Sale ab 2010, Herbst-Sale ab 2013, Frühlings-Sale ab 2021 – eigene Spiele mit Rabatt anmelden");
            ModSupportOpt = B(c, "Systeme", "ModSupport", true, "Mod-Support: Mod-Tools ab 1993, Mod-Portale und Steam Workshop ab 2011 – Fan-Mods halten Spiele länger im Verkauf, mit Chance auf einen Mod-Hit");
            ShortSelling = B(c, "Systeme", "Leerverkaeufe", true, "Leerverkäufe an der Börse: Leihgebühr, Dividendenausgleich, Nachschuss und Short Squeeze");
            DevTeams = B(c, "Studio", "Entwicklerteams", true, "Interne Entwicklerteams: Räume (Entwicklung, Grafik, Sound, Motion Capture, QA) einem Team zuordnen – startet das Team ein Spiel, kaufen die Räume selbst alle Pakete und wechseln danach ins Polishing (QA zuerst Bugfixing)");
            CopyProtectAuto = B(c, "Studio", "KopierschutzAutomatik", true, "Neuer Kopierschutz bzw. neues Anti-Cheat: Kauffenster öffnet sich sofort, nach dem Kauf wird es in alle Spiele in Entwicklung eingebaut");
            EngineWarn = B(c, "Studio", "EngineWarnung", true, "Hinweis, wenn ein Spiel in Entwicklung veraltete Engine-Features nutzt, mit Umstellung auf die neuesten Features der Engine (Spiel-Details)");
            PubExchange = B(c, "Systeme", "PublishingBoerse", true, "Publishing-Börse: alle Spiele, die du als Publisher übernehmen kannst (fertige Angebote, Pitches in Entwicklung, Neuauflagen), mit Details, Prognose, Gutachten, Bieterkampf und vielen Vertragsoptionen; Ruf als Publisher, Indie-Label, Studiokauf und Bilanz je Deal");
            ExtPress = B(c, "Studio", "ExterneFertigung", true, "Externe Fertigung: Ein Presswerk hält den Box-Bestand deiner Spiele passend zur Nachfrage – ohne Produktionsraum und Lager, gegen einen Aufschlag auf die Herstellkosten");
            RemasterFree = B(c, "Studio", "RemasterFrei", true, "Remaster frei gestalten: Genre, Subgenre, Thema, Zielgruppe, Größe, Spieltyp und alle Design-Regler lassen sich beim Remaster ändern");
            MagazinesOpt = B(c, "Systeme", "Spielemagazine", true, "Echte Spielemagazine und Testseiten (Famitsu, Edge, GameStar, IGN …) testen jedes Spiel; ihr Durchschnitt wird die Wertung. Dazu exklusive Vorschauen und Titelstorys");
            SportOpt = B(c, "Systeme", "Sportlizenzen", true, "Echte Ligen und Verbände (FIFA, NFL, NBA, Formel 1 …) vergeben ihre Rechte per Ausschreibung, exklusiv oder an mehrere Hersteller; Spielergewerkschaften, Image, Vorkaufsrecht, Turnierjahre, Kader-Updates");
            LocalizationOpt = B(c, "Systeme", "Lokalisierung", true, "Sprachen zählen nach echten Marktanteilen je Jahr und Plattform; Nachlokalisieren, Billig-Übersetzungen und Synchronisation");
            F2pOpt = B(c, "Systeme", "FreeToPlay", true, "Free-to-Play neu: Spielerkurve mit treuem Kern, sechs Geschäftsmodelle statt In-App-Häkchen, Wale, Spielerkauf, Banner, Gesetze, Regionen, Ruf, MMO-Umstellung, Abschalten, Creator-Codes");
            MmoOpt = B(c, "Systeme", "MMOPflege", true, "Eigene MMOs mit Inhalt und Zustand: Patches halten sie Jahrzehnte am Leben, Add-on an Add-on ohne Patches führt zu Add-on-Müdigkeit");
            CtrlDev = B(c, "Studio", "Controller", true, "Eigene Controller in der Hardwareabteilung entwickeln (Gamepad, Arcade-Stick, Lenkrad, Motion- und Pro-Controller) und an die Nutzer einer Plattform verkaufen");
            CrossGen = B(c, "Studio", "CrossGen", true, "Cross-Gen-Fassungen: Ein Spiel darf zusätzlich auf Plattformen eine Technikstufe unter seinen Engine-Features erscheinen (z. B. PS4 neben PS5) – mit Portierungskosten und etwas schwächeren Verkäufen; eine Plattform muss die volle Stufe erreichen");
            FreePlace = B(c, "Studio", "FreiPlatzieren", true, "Gegenstände dürfen sich beim Platzieren überlappen (z. B. Tische dicht an dicht); Wände, Raumgrenzen und Raumart gelten weiter");
            MultiDoor = B(c, "Studio", "MehrereTueren", true, "Bis zu vier Türen pro Raum (im Tür-Modus des Raumbaus: Klick setzt weitere Tür, Klick auf eine Tür entfernt sie)");
            SubIpo = B(c, "Systeme", "TochterBoersengang", true, "Tochterfirmen an die Börse bringen: Anteile verkaufen, Mehrheit behalten, Minderheitsaktionäre bekommen ihren Gewinnanteil");
            CorpDepartments = B(c, "Systeme", "KonzernAbteilungen", true, "Eigene Konzern-Marketingabteilung und Rechtsabteilung");
            CostCap = B(c, "Realismus", "Kostendeckel", true, "Entwicklungskosten wachsen nicht endlos: AAAA-Richtbudget höchstens 2 Mrd. $, Löhne ab 2050 ohne weitere Steigerung");
            MacroStrength = F(c, "Realismus", "KonjunkturStaerke", 1f, "Wie stark Konjunkturphasen die Verkäufe bewegen (0 = aus, 1 = historisch)", 0f, 2f);

            WageIndex = B(c, "Realismus", "Lohnindex", true, "Gehälter entwickeln sich mit der Inflation (früher günstiger, später teurer)");
            MarketWages = B(c, "Realismus", "Marktgehaelter", true, "Gehälter nach Beruf und Jahr (Durchschnitt der Spielebranche) statt nach der Summe der Fähigkeiten; Lohnindex gilt dann nur für die alte Formel");
            WageIndexStrength = F(c, "Realismus", "LohnindexStaerke", 0.45f, "0 = kein Effekt, 1 = volle Inflation", 0f, 1.5f);
            BudgetScale = F(c, "Realismus", "BudgetSkalierung", 1f, "Skaliert alle Referenzbudgets (1 = realistisch)", 0.1f, 10f);
            DevTimeScale = F(c, "Realismus", "EntwicklungszeitSkalierung", 1f, "Skaliert die Referenz-Entwicklungszeiten", 0.3f, 3f);
            MarketVolatility = F(c, "Realismus", "Boersenvolatilitaet", 1f, "Schwankungsstärke der Aktienkurse", 0.2f, 3f);
            CatalogSalesScale = F(c, "Realismus", "KatalogVerkaufsSkalierung", 1f, "Skaliert die Verkäufe im Katalog", 0.1f, 5f);
        }
    }
}
