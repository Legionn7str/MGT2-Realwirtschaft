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
        public const string VERSION = "1.5.0";

        public static Plugin I;
        public static BepInEx.Logging.ManualLogSource Log;
        static int _errorCount;

        void Awake()
        {
            I = this;
            Log = Logger;
            Cfg.Bind(Config);
            var h = new Harmony(GUID);
            int ok = 0, fail = 0;
            foreach (var t in typeof(Plugin).Assembly.GetTypes())
            {
                if (!t.GetCustomAttributes(typeof(HarmonyPatch), false).Any()) continue;
                try { h.CreateClassProcessor(t).Patch(); ok++; }
                catch (Exception e) { fail++; Log.LogError("Patch fehlgeschlagen: " + t.Name + " -> " + e.Message); }
            }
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

        public static ConfigEntry<bool> StockMarket;
        public static ConfigEntry<bool> Chips;
        public static ConfigEntry<bool> Outsourcing;
        public static ConfigEntry<bool> Stores, ConsoleStoreFees, MergeSteamValve, Fairs, Awards, Streamers, Auctions, ReviewBonus;
        public static ConfigEntry<bool> SubsidiaryControl;
        public static ConfigEntry<bool> Funding;
        public static ConfigEntry<bool> GamePassDeals;
        public static ConfigEntry<bool> Catalog;
        public static ConfigEntry<bool> CatalogNpc;
        public static ConfigEntry<bool> Taxes;
        public static ConfigEntry<bool> PayrollTaxes;
        public static ConfigEntry<bool> Personnel;
        public static ConfigEntry<bool> Macro;
        public static ConfigEntry<float> MacroStrength;
        public static ConfigEntry<bool> CapitalMarket;
        public static ConfigEntry<bool> Board;
        public static ConfigEntry<bool> Rivals;
        public static ConfigEntry<bool> Studios;
        public static ConfigEntry<bool> Calendar;
        public static ConfigEntry<bool> ProjectFinance;
        public static ConfigEntry<bool> PlatformDeals;
        public static ConfigEntry<bool> Seasons;
        public static ConfigEntry<bool> AgeRating;
        public static ConfigEntry<bool> Workforce;
        public static ConfigEntry<bool> Legal;
        public static ConfigEntry<bool> Ranking;

        public static ConfigEntry<bool> WageIndex;
        public static ConfigEntry<float> WageIndexStrength;
        public static ConfigEntry<float> BudgetScale;
        public static ConfigEntry<float> DevTimeScale;
        public static ConfigEntry<float> MarketVolatility;
        public static ConfigEntry<float> CatalogSalesScale;

        public static void Bind(ConfigFile c)
        {
            Language = c.Bind("Allgemein", "Sprache", "Deutsch", new ConfigDescription("Auto = Spielsprache (Deutsch wenn das Spiel auf Deutsch läuft, sonst Englisch), Deutsch, English", new AcceptableValueList<string>("Auto", "Deutsch", "English")));
            Debug = c.Bind("Allgemein", "DebugLog", false, "Ausführliche Logausgaben in BepInEx/LogOutput.log");

            StockMarket = c.Bind("Systeme", "Aktienmarkt", true, "Börse, Aktien, Beteiligungen, Übernahmen, CEOs");
            SubsidiaryControl = c.Bind("Systeme", "TochterfirmenSteuerung", true, "Tochterfirmen entwickeln nur noch auf Auftrag");
            Funding = c.Bind("Systeme", "Finanzierungsrunden", true, "Finanzierungsrunden für dich und andere Studios");
            GamePassDeals = c.Bind("Systeme", "GamepassLizenzen", true, "Fremde Spiele für den eigenen Gamepass lizenzieren");
            Catalog = c.Bind("Systeme", "Katalog", true, "Spiele wandern nach dem Kerngeschäft in den Katalog und verkaufen weiter");
            CatalogNpc = c.Bind("Systeme", "KatalogAuchFuerNPC", true, "Auch NPC-Spiele verkaufen im Katalog weiter (beeinflusst NPC-Finanzen und Aktienkurse)");
            Taxes = c.Bind("Systeme", "Steuern", true, "Unternehmenssteuern, Vorauszahlungen, Verlustvortrag, Betriebsprüfungen");
            PayrollTaxes = c.Bind("Systeme", "Lohnnebenkosten", true, "Arbeitgeberanteile zur Sozialversicherung je nach Firmensitz");
            Personnel = c.Bind("Systeme", "PersonalUndTarif", true, "Tarifverträge, Gehaltsverzicht, Boni, Streiks");
            Macro = c.Bind("Systeme", "Konjunktur", true, "Konjunktur wirkt auf Spieleverkäufe (Crash 1983, Finanzkrise, Pandemie-Boom …)");
            CapitalMarket = c.Bind("Systeme", "PrognoseRatingAnleihen", true, "Jahresprognose, Kreditrating und Unternehmensanleihen");
            Board = c.Bind("Systeme", "Vorstand", true, "Eigener Vorstand (CFO, CTO, CMO, COO) und Abwerben von Managern");
            Rivals = c.Bind("Systeme", "AktivereRivalen", true, "NPC-Übernahmen, Konsolidierungswellen, Bietergefechte, Kaufangebote für deine Töchter");
            Studios = c.Bind("Systeme", "StudioStandorte", true, "Studios an echten Standorten gründen (Lohnniveau, Förderungen)");
            Calendar = c.Bind("Systeme", "Releasekalender", true, "Kannibalisierung zwischen eigenen Releases und großen Konkurrenztiteln");
            ProjectFinance = c.Bind("Systeme", "CrowdfundingUndPublishing", true, "Crowdfunding (ab 2009) und Publishing-Vorschüsse gegen Lizenzgebühren");
            PlatformDeals = c.Bind("Systeme", "PlattformUndAbodienste", true, "Plattform-Deals (Co-Marketing, Exklusivität) und konkurrierende Abodienste");
            Seasons = c.Bind("Systeme", "Seasons", true, "Seasons und Live-Service für Spiele im Handel und im Katalog");
            AgeRating = c.Bind("Systeme", "Jugendschutz", true, "Jugendschutz je Land (Indizierung, AO-Rating, Lootbox-Verbot …)");
            Workforce = c.Bind("Systeme", "Belegschaft", true, "Entlassungen mit Abfindung je Land, Remote-Arbeit ab 2020, Mitarbeiteraktien");
            Legal = c.Bind("Systeme", "Rechtsstreitigkeiten", true, "Klone, Markenstreit, Sammelklagen, Patente");
            Ranking = c.Bind("Systeme", "RankingUndJahresbericht", true, "Branchenranking und Jahresbericht zum Jahreswechsel");
            Chips = c.Bind("Systeme", "Halbleiter", true, "Eigene Halbleitersparte: Chips entwerfen, fertigen, verkaufen, Fabriken bauen");
            Outsourcing = c.Bind("Systeme", "Auslagerung", true, "Dienstleister (Grafik, Sound, Mocap, QA, Support, Marketing, Merchandising), Server-Miete, Live-Betrieb, Tochter-Hilfe, IP-Aufträge an Fremdentwickler");
            Stores = c.Bind("Systeme", "PCStores", true, "Echte PC-Stores (Steam, GOG, Epic, Battle.net, Microsoft …) mit Gebühren, Exklusivdeals und eigenem Store");
            ConsoleStoreFees = c.Bind("Systeme", "KonsolenUndMobileStores", true, "Konsolen- und Mobile-Stores behalten ihren Anteil an Digitalverkäufen (30 %, Mobile ab 2021 teils 15 %)");
            MergeSteamValve = c.Bind("Systeme", "SteamGehoertZuValve", true, "Steam aus dem Realism Mod wird nicht als eigene Firma geführt, sondern gehört zu Valve");
            Fairs = c.Bind("Systeme", "Messen", true, "Summer CES / E3 / Games Convention / Gamescom statt Mad Games Convention, Showcases, Ankündigungen");
            Awards = c.Bind("Systeme", "GameAwards", true, "Arkie / Golden Joystick / Spike VGA / The Game Awards mit allen Kategorien statt Mad Games Awards");
            Streamers = c.Bind("Systeme", "Streamer", true, "Streamer und Let's Plays ab 2011");
            Auctions = c.Bind("Systeme", "Insolvenzauktionen", true, "Firmen gehen nicht einfach unter: Sanierung, Übernahme oder Versteigerung von Firma und IPs");
            ReviewBonus = c.Bind("Systeme", "Wertungsboni", true, "Wertungsboni in Publishing-Verträgen und IP-Aufträgen");
            MacroStrength = c.Bind("Realismus", "KonjunkturStaerke", 1f, new ConfigDescription("Wie stark Konjunkturphasen die Verkäufe bewegen (0 = aus, 1 = historisch)", new AcceptableValueRange<float>(0f, 2f)));

            WageIndex = c.Bind("Realismus", "Lohnindex", true, "Gehälter entwickeln sich mit der Inflation (früher günstiger, später teurer)");
            WageIndexStrength = c.Bind("Realismus", "LohnindexStaerke", 0.45f, new ConfigDescription("0 = kein Effekt, 1 = volle Inflation", new AcceptableValueRange<float>(0f, 1.5f)));
            BudgetScale = c.Bind("Realismus", "BudgetSkalierung", 1f, new ConfigDescription("Skaliert alle Referenzbudgets (1 = realistisch)", new AcceptableValueRange<float>(0.1f, 10f)));
            DevTimeScale = c.Bind("Realismus", "EntwicklungszeitSkalierung", 1f, new ConfigDescription("Skaliert die Referenz-Entwicklungszeiten", new AcceptableValueRange<float>(0.3f, 3f)));
            MarketVolatility = c.Bind("Realismus", "Boersenvolatilitaet", 1f, new ConfigDescription("Schwankungsstärke der Aktienkurse", new AcceptableValueRange<float>(0.2f, 3f)));
            CatalogSalesScale = c.Bind("Realismus", "KatalogVerkaufsSkalierung", 1f, new ConfigDescription("Skaliert die Verkäufe im Katalog", new AcceptableValueRange<float>(0.1f, 5f)));
        }
    }
}
