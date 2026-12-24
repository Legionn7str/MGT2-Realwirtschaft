using System;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>Taktgeber: ruft alle Systeme wöchentlich, monatlich und jährlich auf.</summary>
    public static class Sim
    {
        static ModState S => State.S;
        static bool _handlers;

        public static void RegisterHandlers()
        {
            if (_handlers) return;
            _handlers = true;
            OwnCorp.RegisterHandlers();
            Subsidiaries.RegisterHandlers();
            Funding.RegisterHandlers();
            Catalog.RegisterHandlers();
            Taxes.RegisterHandlers();
            Staff.RegisterHandlers();
            Guidance.RegisterHandlers();
            Board.RegisterHandlers();
            Calendar.RegisterHandlers();
            ProjectFinance.RegisterHandlers();
            PlatformDeals.RegisterHandlers();
            AgeRating.RegisterHandlers();
            Legal.RegisterHandlers();
            Chips.RegisterHandlers();
            Chips.OpenWindow = () => UI.Nav.Open("w:Semi:3");
            Outsource.RegisterHandlers();
            Stores.RegisterHandlers();
            Auctions.RegisterHandlers();
            Rivals.RegisterHandlers();
            Ranking.RegisterHandlers();
            Esports.RegisterHandlers();
            Adaptations.RegisterHandlers();
            AiTools.RegisterHandlers();
            Modding.RegisterHandlers();
            ShortSelling.RegisterHandlers();
            Publishing.RegisterHandlers();
            SportLicenses.RegisterHandlers();
            F2p.RegisterHandlers();
            Decisions.Register("ceo_vacant", (d, o) => { });
        }

        static void Step(string name, Action a)
        {
            try { a(); } catch (Exception e) { Plugin.Err(name, e); }
        }

        /// <summary>Baut die Mod-Welt auf, sobald das Spiel vollständig geladen ist.</summary>
        public static void EnsureInit()
        {
            if (S == null || S.Initialized) return;
            S.Initialized = true;
            S.CreatedWeek = G.Now;
            S.Ledger.Year = G.Year;
            try { InitWorld(); Plugin.Log.LogInfo($"Mod-Welt aufgebaut: {S.Companies.Count} Firmen, {S.Ceos.Count} CEOs, {S.Catalog.Count} Katalogspiele."); }
            catch (Exception e) { Plugin.Err("InitWorld", e); }
        }

        public static void InitWorld()
        {
            if (S.X == null) S.X = new ExtState();
            if (S.X.Chip == null) S.X.Chip = new ChipState();
            if (S.X.Fin == null) S.X.Fin = new FinLog();
            if (S.X.Out == null) S.X.Out = new OutState();
            if (S.X.Ind == null) S.X.Ind = new IndustryState();
            if (S.X.Dept == null) S.X.Dept = new DeptState();
            if (S.X.Es == null) S.X.Es = new EsportState();
            if (S.X.Media == null) S.X.Media = new MediaState();
            if (S.X.ExtraPlat == null) S.X.ExtraPlat = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<int>>();
            if (S.X.Arch == null) S.X.Arch = new ArchiveState();
            if (S.X.Sales == null) S.X.Sales = new SalesState();
            if (S.X.Mods == null) S.X.Mods = new ModdingState();
            if (S.X.Shorts == null) S.X.Shorts = new System.Collections.Generic.List<ShortPos>();
            if (S.X.Installments == null) S.X.Installments = new System.Collections.Generic.List<Installment>();
            if (S.X.Teams == null) S.X.Teams = new TeamState();
            if (S.X.Teams.Teams == null) S.X.Teams.Teams = new System.Collections.Generic.List<DevTeam>();
            if (S.X.Teams.RoomTeam == null) S.X.Teams.RoomTeam = new System.Collections.Generic.Dictionary<int, int>();
            if (S.X.Teams.RoomOrder == null) S.X.Teams.RoomOrder = new System.Collections.Generic.Dictionary<int, int>();
            if (S.X.Soft == null) S.X.Soft = new SoftwareState();
            if (S.X.Bank == null) S.X.Bank = new BankState();
            if (S.X.Bank.Loans == null) S.X.Bank.Loans = new System.Collections.Generic.List<BankLoan>();
            if (S.X.Ctrl == null) S.X.Ctrl = new ControllerState();
            if (S.X.Ctrl.Products == null) S.X.Ctrl.Products = new System.Collections.Generic.List<ControllerProduct>();
            Film.EnsureState(S.X);
            RegisterHandlers();
            G.InvalidateCaches();
            Step("OwnCorp.MigrateTaxRing", OwnCorp.MigrateTaxRing);
            Step("Chips.AfterLoad", Chips.AfterLoad);
            Step("Outsource.AfterLoad", Outsource.AfterLoad);
            Step("Funding.Init", Funding.Init);
            Step("Market.Init", Market.Init);
            Step("Tracks", () =>
            {
                foreach (var g in G.AllGames)
                {
                    if (S.Tracks.ContainsKey(g.myID)) continue;
                    var t = new GameTrack { LastSells = g.sellsTotal };
                    t.Released = !g.inDevelopment && (g.isOnMarket || g.sellsTotal > 0) && !g.schublade;
                    if (t.Released) { t.ReleaseWeek = G.Now - Math.Max(0, g.weeksOnMarket); t.Review = g.reviewTotal; t.Judged = true; }
                    S.Tracks[g.myID] = t;
                }
            });
            Step("Subs", () => { foreach (var p in Subsidiaries.MySubs) Subsidiaries.EnsureSub(p.myID); });
            Step("Catalog.Backfill", BackfillCatalog);
            S.Market.IndexW.Add((float)S.Market.Index);
            S.Market.PE = Econ.BasePE(G.YearF);
            Step("Staff.Init", () => Staff.Weekly());
            Step("Stores.AfterLoad", Stores.AfterLoad);
            Step("Controllers.AfterLoad", Controllers.AfterLoad);
            Step("Staff.AfterLoadWages", Staff.AfterLoadWages);
        }

        /// <summary>Bereits vom Markt genommene Spiele der letzten Jahre wandern rückwirkend in den Katalog.</summary>
        static void BackfillCatalog()
        {
            if (!Cfg.Catalog.Value) return;
            foreach (var g in G.AllGames)
            {
                if (g.isOnMarket || g.inDevelopment || g.schublade || g.sellsTotal <= 0) continue;
                if (S.Catalog.ContainsKey(g.myID)) continue;
                double years = G.YearF - (g.date_year + g.date_month / 12.0);
                if (years > 12 || years < 0) continue;
                bool mine = Catalog.IsMine(g);
                if (!mine && !Cfg.CatalogNpc.Value) continue;
                bool wasIn = Catalog.InSellGame;
                Catalog.InSellGame = true;
                try { Catalog.OnRemoveFromMarket(g); } finally { Catalog.InSellGame = wasIn; }
                if (S.Catalog.TryGetValue(g.myID, out var e)) e.SinceWeek = G.Now - (int)(Math.Max(0, years - 2) * 48);
            }
        }

        public static void AfterLoad()
        {
            if (S.X == null) S.X = new ExtState();
            if (S.X.Out == null) S.X.Out = new OutState();
            if (S.X.Ind == null) S.X.Ind = new IndustryState();
            if (S.X.Dept == null) S.X.Dept = new DeptState();
            if (S.X.Es == null) S.X.Es = new EsportState();
            if (S.X.Media == null) S.X.Media = new MediaState();
            if (S.X.ExtraPlat == null) S.X.ExtraPlat = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<int>>();
            if (S.X.Arch == null) S.X.Arch = new ArchiveState();
            if (S.X.Sales == null) S.X.Sales = new SalesState();
            if (S.X.Mods == null) S.X.Mods = new ModdingState();
            if (S.X.Shorts == null) S.X.Shorts = new System.Collections.Generic.List<ShortPos>();
            if (S.X.Installments == null) S.X.Installments = new System.Collections.Generic.List<Installment>();
            if (S.X.Teams == null) S.X.Teams = new TeamState();
            if (S.X.Teams.Teams == null) S.X.Teams.Teams = new System.Collections.Generic.List<DevTeam>();
            if (S.X.Teams.RoomTeam == null) S.X.Teams.RoomTeam = new System.Collections.Generic.Dictionary<int, int>();
            if (S.X.Teams.RoomOrder == null) S.X.Teams.RoomOrder = new System.Collections.Generic.Dictionary<int, int>();
            if (S.X.Soft == null) S.X.Soft = new SoftwareState();
            if (S.X.Bank == null) S.X.Bank = new BankState();
            if (S.X.Bank.Loans == null) S.X.Bank.Loans = new System.Collections.Generic.List<BankLoan>();
            if (S.X.Ctrl == null) S.X.Ctrl = new ControllerState();
            if (S.X.Ctrl.Products == null) S.X.Ctrl.Products = new System.Collections.Generic.List<ControllerProduct>();
            Film.EnsureState(S.X);
            RegisterHandlers();
            G.InvalidateCaches();
            Step("Chips.AfterLoad", Chips.AfterLoad);
            Step("Outsource.AfterLoad", Outsource.AfterLoad);
            Step("Stores.AfterLoad", Stores.AfterLoad);
            Step("Fairs.AfterLoad", Fairs.AfterLoad);
            Step("Esports.AfterLoad", Esports.AfterLoad);
            Step("SteamSales.AfterLoad", SteamSales.AfterLoad);
            if (S.Investors.Count == 0) Step("Funding.Init", Funding.Init);
            Step("Sync", () => Market.SyncCompanies());
            if (!S.Companies.ContainsKey(G.PlayerId)) Step("Player", () => Market.CreatePlayer());
            Step("Controllers.AfterLoad", Controllers.AfterLoad);
            Step("Staff.AfterLoadWages", Staff.AfterLoadWages);
        }

        public static void Weekly()
        {
            if (S == null) return;
            int now = G.Now;
            if (S.LastWeeklyTick == now) return;
            EnsureInit();
            S.LastWeeklyTick = now;
            RegisterHandlers();
            G.InvalidateCaches();
            Loc.Detect();

            if (Cfg.StockMarket.Value || Cfg.Funding.Value || Cfg.Catalog.Value)
            {
                Step("SyncCompanies", () => Market.SyncCompanies());
                Step("ScanGames", Market.ScanGames);
            }
            Step("Macro", Macro.Weekly);
            Step("Catalog", Catalog.Weekly);
            Step("Finance", Market.WeeklyFinance);
            Step("Prices", Market.WeeklyPrices);
            Step("OwnCorp", OwnCorp.Weekly);
            if (Cfg.StockMarket.Value) Step("Ceos", Ceos.Weekly);
            Step("Subsidiaries", Subsidiaries.Weekly);
            Step("Funding", Funding.Weekly);
            Step("PassDeals", PassDeals.Weekly);
            Step("Staff", Staff.Weekly);
            Step("Board", Board.Weekly);
            Step("Workforce", Workforce.Weekly);
            Step("Seasons", Seasons.Weekly);
            Step("Chips", Chips.Weekly);
            Step("Outsource", Outsource.Weekly);
            Step("Stores", Stores.Weekly);
            Step("Fairs", Fairs.Weekly);
            Step("Awards", Awards.Weekly);
            Step("Streamers", Streamers.Weekly);
            Step("Esports", Esports.Weekly);
            Step("Adaptations", Adaptations.Weekly);
            Step("Reviews", Reviews.Weekly);
            Step("AiTools", AiTools.Weekly);
            Step("Conventions", Conventions.Weekly);
            Step("Auctions", Auctions.Weekly);
            Step("Publishing", Publishing.Weekly);
            Step("Localization", Localization.Weekly);
            Step("F2P", F2p.Weekly);
            Step("CrossGen", CrossGen.Weekly);
            Step("Ranking.Migrate", Ranking.Migrate);
            Step("SteamSales", SteamSales.Weekly);
            Step("Modding", Modding.Weekly);
            Step("Shorts", ShortSelling.Weekly);
            Step("ReviewBonus", ReviewBonus.Weekly);
            Step("ProjectFinance", ProjectFinance.Weekly);
            Step("PlatformDeals", PlatformDeals.Weekly);
            Step("AgeRating", AgeRating.Weekly);
            Step("Legal", Legal.Weekly);
            Step("Calendar", Calendar.Weekly);
            Step("Reputation", Reputation.Weekly);
            Step("DemandMods", Macro.RebuildMods);
            Step("Teams", Teams.Weekly);
            Step("Controllers", Controllers.Weekly);
            Step("Software", SoftwareAuto.Detect);
            Step("Reports", Reports.Weekly);
            Step("UI", () => UI.Windows.RefreshOpen());
        }

        /// <summary>Vor dem Monatswechsel des Spiels (Monat = alter Monat).</summary>
        public static void MonthPre()
        {
            if (S == null) return;
            int key = G.Year * 12 + G.Month;
            if (S.LastMonthlyTick == key) return;
            EnsureInit();
            S.LastMonthlyTick = key;
            Step("Divisions.Measure", Divisions.Measure);      // vor der Gehaltsbuchung des Spiels
            if (G.Month % 3 == 0) Step("QuarterEnd", Market.QuarterEnd);
            if (G.Month % 3 == 0) Step("Credit.Quarter", Credit.Quarter);
        }

        /// <summary>Nach dem Monatswechsel (Monat/Jahr bereits neu).</summary>
        public static void MonthPost()
        {
            if (S == null) return;
            // Das Spiel bucht Gehälter erst während des Monatswechsels – daher die abgeschlossenen Vormonatswerte nutzen.
            Step("CaptureMonth", OwnCorp.CaptureMonth);
            Step("Funding.MonthPost", Funding.MonthPost);
            if (G.Month == 1)
            {
                S.Ledger.Roll(G.Year);
                Step("Taxes.YearEnd", Taxes.YearEnd);
                Step("Market.YearEnd", Market.YearEnd);
                Step("OwnCorp.YearEnd", OwnCorp.YearEnd);
                Step("Staff.YearEnd", Staff.YearEnd);
                Step("Controllers.YearEnd", Controllers.YearEnd);
            }
            Step("Monthly.History", Market.MonthlyHistory);
            Step("Monthly.Slow", () => { foreach (var c in S.Companies.Values) Market.RefreshSlowData(c); });
            Step("Staff.MonthPost", Staff.MonthPost);
            Step("Taxes.MonthPost", Taxes.MonthPost);
            Step("PassDeals.Monthly", PassDeals.Monthly);
            Step("Catalog.Monthly", Catalog.Monthly);
            Step("Subs.Monthly", Subsidiaries.Monthly);
            Step("Macro.Monthly", Macro.MonthPost);
            Step("Credit.Monthly", Credit.Monthly);
            Step("Bank.Monthly", Bank.Monthly);
            Step("Board.Monthly", Board.Monthly);
            Step("Workforce.Monthly", Workforce.Monthly);
            Step("Studios.Monthly", Studios.Monthly);
            Step("ProjectFinance.Monthly", ProjectFinance.Monthly);
            Step("Services.Monthly", Services.Monthly);
            Step("PlatformDeals.Monthly", PlatformDeals.Monthly);
            Step("Legal.Monthly", Legal.Monthly);
            Step("Rivals.Monthly", Rivals.Monthly);
            Step("Chips.Monthly", Chips.Monthly);
            Step("Outsource.Monthly", Outsource.Monthly);
            Step("Stores.Monthly", Stores.Monthly);
            Step("Departments.Monthly", Departments.Monthly);
            Step("Streamers.Monthly", Streamers.Monthly);
            Step("Esports.Monthly", Esports.Monthly);
            Step("Brands.Monthly", Brands.Monthly);
            Step("Adaptations.Monthly", Adaptations.Monthly);
            Step("AiTools.Monthly", AiTools.Monthly);
            Step("Modding.Monthly", Modding.Monthly);
            Step("Shorts.Monthly", ShortSelling.Monthly);
            Step("Publishing.Monthly", Publishing.Monthly);
            Step("Magazines.Monthly", Magazines.Monthly);
            Step("Sport.Monthly", SportLicenses.Monthly);
            Step("F2P.Monthly", F2p.Monthly);
            Step("Installments", Funding.InstallmentsMonthly);
            Step("SubIpo.Monthly", SubIpo.Monthly);
            if (Cfg.StockMarket.Value) Step("Deals", Market.CheckHistoricalDeals);
            if (G.Month == 1)
            {
                if (Cfg.StockMarket.Value)
                {
                    Step("Market.YearStart", Market.YearStart);
                    Step("Ceos.YearStart", Ceos.YearStart);
                }
                Step("OwnCorp.YearStart", OwnCorp.YearStart);
                Step("Taxes.YearStart", Taxes.YearStart);
                Step("Staff.YearStart", Staff.YearStart);
                Step("Ranking.YearStart", Ranking.YearStart);
                Step("Guidance.YearStart", Guidance.YearStart);
                Step("Studios.YearStart", Studios.YearStart);
                Step("Chips.YearStart", Chips.YearStart);
                Step("Outsource.YearStart", Outsource.YearStart);
                Step("Stores.YearStart", Stores.YearStart);
                Step("Departments.YearStart", Departments.YearStart);
                Step("Streamers.YearStart", Streamers.YearStart);
                Step("Esports.YearStart", Esports.YearStart);
                Step("Adaptations.YearStart", Adaptations.YearStart);
                Step("Reviews.YearStart", Reviews.YearStart);
                Step("AiTools.YearStart", AiTools.YearStart);
                Step("Workforce.YearStart", Workforce.YearStart);
                Step("ValuationCheck", Market.LogValuationCheck);
            }
        }
    }

    /// <summary>Läuft jedes Frame (aus Plugin.Update).</summary>
    public static class Runtime
    {
        public static void Update()
        {
            if (!G.TryFind()) { UI.UiKit.Reset(); return; }
            if (G.M.multiplayer) { UI.MainBar.SetVisible(false); UI.FilmBar.Hide(); return; }
            if (!G.InGame) return;
            // Kein State.Ensure() hier: Im Lade- oder Neues-Spiel-Menü ist das Startmenü schon ausgeblendet,
            // der Spielstand aber noch nicht da. Der Zustand entsteht über Load/InitNewGame (oder den ersten Wochentakt).
            if (State.S == null) return;
            Sim.EnsureInit();
            UI.UiKit.EnsureInit();
            UI.MainBar.EnsureInjected();
            UI.Windows.Update();
            try { UI.FilmBar.Tick(); } catch (Exception e) { Plugin.Err("FilmBar.Tick", e); }
            try { Teams.Tick(); } catch (Exception e) { Plugin.Err("Teams.Tick", e); }
            try { SoftwareAuto.Tick(); } catch (Exception e) { Plugin.Err("SoftwareAuto.Tick", e); }
            try { FreePlace.Tick(); } catch (Exception e) { Plugin.Err("FreePlace.Tick", e); }
        }
    }
}
