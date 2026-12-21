using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    // =========================================================================== Spiel-Details
    /// <summary>Alles zu einem eigenen Spiel auf einer Seite (seit 1.8).</summary>
    public class GameInfoWindow : ModWindow
    {
        protected override string Title => Loc.T("Spiel-Details", "Game details");
        protected override string IconName => "iconGames";
        protected override Vector2 Size => new Vector2(1160, 820);
        int _id = -1;

        public void Show(int id) { if (id >= 0) _id = id; Open(); }

        static List<gameScript> MyGames() => G.AllGames.Where(g => Catalog.IsMine(g) && !g.schublade)
            .OrderByDescending(g => g.inDevelopment).ThenByDescending(g => g.isOnMarket).ThenByDescending(g => g.date_year * 12 + g.date_month).ToList();

        static string Status(gameScript g)
        {
            if (g.inDevelopment) return Loc.T("in Entwicklung", "in development");
            if (g.isOnMarket) return Loc.T($"am Markt ({g.weeksOnMarket} Wo.)", $"on sale ({g.weeksOnMarket} wk)");
            if (SteamSales.InCatalog(g)) return Loc.T("im Katalog", "in the catalogue");
            return Loc.T("nicht mehr im Verkauf", "no longer on sale");
        }

        protected override void Build(RectTransform body)
        {
            var games = MyGames();
            if (games.Count == 0) { UiKit.NoEntry(body, Loc.T("Du hast noch keine eigenen Spiele.", "You don't have any games yet.")); return; }
            var g = games.FirstOrDefault(x => x.myID == _id) ?? games[0];
            _id = g.myID;

            var top = UiKit.HBox(body, 34, 8);
            UiKit.Label(top, Loc.T("Spiel", "Game"), 14, 50);
            UiKit.Dropdown(top, games.Select(x => x.GetNameSimple() + "  ·  " + Status(x)).ToList(), games.IndexOf(g), i => { _id = games[i].myID; Rebuild(); }, 460);
            UiKit.Button(top, Loc.T("Umsatzansicht des Spiels", "Game revenue view"), () => OpenGameRevenue(g), 230, 32);
            UiKit.Button(top, Loc.T("IP-Handel", "IP trading"), () => Nav.OpenGameMenu("Menu_IpHandel_Sell"), 140, 32, Loc.T("Öffnet den IP-Handel des Spiels (Marken kaufen und verkaufen).", "Opens the game's IP trading (buy and sell brands)."));

            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 540, 0);
            var right = UiKit.ScrollCol(cols, -1, 1);

            // --- Kopf
            UiKit.Label(left, "<b>" + g.GetNameWithTag() + "</b>", 20);
            string genre = G.GenreName(g.maingenre) + (g.subgenre >= 0 ? " / " + G.GenreName(g.subgenre) : "");
            string theme = G.ThemeName(g.gameMainTheme) + (g.gameSubTheme >= 0 ? " / " + G.ThemeName(g.gameSubTheme) : "");
            UiKit.Label(left, Tbl.Gray(genre + "  ·  " + theme), 14);
            UiKit.Label(left, Status(g) + (g.date_year > 0 && !g.inDevelopment ? Tbl.Gray(Loc.T($"  ·  Release {Reports.MonthName(g.date_month)} {g.date_year}", $"  ·  released {Reports.MonthName(g.date_month)} {g.date_year}")) : ""), 14);

            UiKit.Header(left, Loc.T("Zahlen", "Figures"), "iconStatistics2");
            if (g.inDevelopment)
            {
                double prog = g.devPointsStart_Gesamt > 0 ? 1 - g.devPoints_Gesamt / g.devPointsStart_Gesamt : 0;
                UiKit.KV(left, Loc.T("Fortschritt", "Progress"), G.Pct(G.Clamp(prog, 0, 1), 0), 230);
                UiKit.KV(left, Loc.T("Hype", "Hype"), g.GetHype().ToString("0"), 230);
                UiKit.KV(left, Loc.T("Entwicklungskosten bisher", "Development costs so far"), G.MoneyShort(g.costs_entwicklung + g.costs_mitarbeiter), 230);
            }
            else
            {
                long costs = g.costs_entwicklung + g.costs_mitarbeiter + g.costs_marketing + g.costs_enginegebuehren + g.costs_server + g.costs_production + g.costs_updates;
                UiKit.KV(left, Loc.T("Wertung", "Rating"), g.reviewTotal > 0 ? "<b>" + g.reviewTotal + " %</b>" : "–", 230);
                try { if (State.S.X.Media.Reviews.TryGetValue(g.myID, out var rv) && rv.User >= 0) UiKit.KV(left, Loc.T("Spielerwertung", "User score"), rv.User.ToString("0") + " %", 230); } catch { }
                UiKit.KV(left, Loc.T("Verkauft gesamt", "Units sold"), g.sellsTotal.ToString("N0"), 230);
                if (g.isOnMarket && g.sellsPerWeek != null && g.sellsPerWeek.Length > 0) UiKit.KV(left, Loc.T("Letzte Woche", "Last week"), g.sellsPerWeek[0].ToString("N0"), 230);
                UiKit.KV(left, Loc.T("Umsatz gesamt", "Revenue total"), G.MoneyShort(g.umsatzTotal), 230);
                UiKit.KV(left, Loc.T("Kosten gesamt", "Costs total"), G.MoneyShort(costs), 230);
                UiKit.KV(left, Loc.T("Ergebnis", "Result"), "<b>" + G.Colored(G.MoneyShort(g.umsatzTotal - costs), g.umsatzTotal - costs) + "</b>", 230);
                try { if (g.verkaufspreis != null && g.verkaufspreis.Length > 0 && g.verkaufspreis[0] > 0) UiKit.KV(left, Loc.T("Preis (Handel)", "Price (retail)"), G.Money0(g.verkaufspreis[0]), 230); } catch { }
                if (g.ipPunkte > 0) UiKit.KV(left, Loc.T("IP-Punkte der Marke", "Brand IP points"), g.ipPunkte.ToString("0"), 230);
                string why = Macro.GameWhy(g.myID);
                if (!string.IsNullOrEmpty(why)) UiKit.Para(left, Tbl.Gray(Loc.T("Nachfrage diese Woche: ", "Demand this week: ") + why), 12);
            }

            UiKit.Header(left, Loc.T("Plattformen", "Platforms"), "iconPlatforms");
            int n = 0;
            foreach (int pid in g.gamePlatform) { var p = ExtraPlatforms.P(pid); if (!p) continue; n++; UiKit.Label(left, $"{n}. " + p.GetName() + Tbl.Gray("  " + SafeTyp(p) + Loc.T($" · Marktanteil {p.GetMarktanteil():0.0} %", $" · share {p.GetMarktanteil():0.0}%")), 13); }
            foreach (int pid in ExtraPlatforms.Of(g.myID)) { var p = ExtraPlatforms.P(pid); if (!p) continue; n++; UiKit.Label(left, $"{n}. " + p.GetName() + Tbl.Gray("  " + SafeTyp(p) + Loc.T(" · Platz 5–16", " · slot 5–16")), 13); }

            // --- Engine-Features (seit 1.10)
            if (EngineCheck.On && EngineCheck.Applies(g))
            {
                UiKit.Header(left, Loc.T("Engine-Features", "Engine features"), "iconEngineFeatures");
                var slots = EngineCheck.Slots(g);
                foreach (var s in slots)
                {
                    if (s.Used < 0) continue;
                    string cur = G.M.eF_.GetName(s.Used);
                    string pen = s.PenaltyNow > 0 ? Tbl.Red(Loc.T($" −{s.PenaltyNow} Pkt.", $" −{s.PenaltyNow} pts")) : Tbl.Gray(Loc.T(" aktuell", " up to date"));
                    string to = s.CanImprove ? Tbl.Gray(Loc.T($"  → {G.M.eF_.GetName(s.Best)}", $"  → {G.M.eF_.GetName(s.Best)}")) : "";
                    UiKit.Label(left, EngineCheck.SlotName(s.Index) + ": " + cur + pen + to, 13);
                }
                int saved = slots.Where(s => s.CanImprove).Sum(s => s.PenaltyNow - s.PenaltyAfter);
                if (saved > 0)
                {
                    long cost = slots.Where(s => s.CanImprove).Sum(s => s.Cost);
                    UiKit.Button(left, Loc.T($"Auf neueste Features umstellen ({G.MoneyShort(cost)}, +{saved} Pkt.)", $"Switch to newest features ({G.MoneyShort(cost)}, +{saved} pts)"), () => Result(EngineCheck.Upgrade(g), Loc.T("Engine-Features umgestellt.", "Engine features switched.")), 420, 30,
                        Loc.T("Das Spiel bekommt die neuesten passenden Features deiner Engine. Kosten: Mehrkosten der Features plus 25 % Umstellungsaufwand. Schon entwickelte Features bringen die zusätzlichen Punkte sofort.", "The game gets the newest matching features of your engine. Cost: extra feature cost plus 25% switching effort. Features already developed add the extra points right away."));
                }
                else if (slots.Any(s => s.PenaltyNow > 0))
                    UiKit.Para(left, Tbl.Gray(Loc.T("Deine Engine hat nichts Neueres. Entwickle ein Engine-Update (Entwicklung → Engine) und stelle danach hier um.", "Your engine has nothing newer. Develop an engine update (Development → Engine), then switch here.")), 12);
            }

            // --- Rechte Seite: Systeme
            Card(right, Loc.T("Stores", "Stores"), () =>
            {
                try
                {
                    if (!Cfg.Stores.Value) return Tbl.Gray(Loc.T("PC-Stores sind in diesem Spielstand aus.", "PC stores are off in this save."));
                    var keys = Stores.ListedKeys(g);
                    return keys.Count > 0 ? string.Join(", ", keys.Select(Stores.Name)) : Tbl.Gray(Loc.T("in keinem PC-Store", "not in any PC store"));
                }
                catch { return "–"; }
            }, "w:Industry:1");
            if (SteamSales.On) Card(right, Loc.T("Steam-Sales", "Steam sales"), () =>
            {
                if (!SteamSales.OnSteam(g)) return Tbl.Gray(Loc.T("nicht auf Steam", "not on Steam"));
                var s = SteamSales.Data; string t = "";
                double plan = SteamSales.PlanOf(g);
                if (s.Running.TryGetValue(g.myID, out double d)) t = Loc.T($"läuft gerade mit {G.Pct(d, 0)} Rabatt", $"running now at {G.Pct(d, 0)} off");
                else if (plan > 0) t = Loc.T($"für den nächsten Sale mit {G.Pct(plan, 0)} angemeldet", $"signed up for the next sale at {G.Pct(plan, 0)} off");
                else t = Tbl.Gray(Loc.T("nicht angemeldet", "not signed up"));
                var last = s.History.LastOrDefault(h => h.GameId == g.myID);
                if (last != null) t += "\n" + Tbl.Gray(Loc.T($"Letzter Sale {last.Year}: {last.Units:N0} Einheiten, {G.MoneyShort(last.Revenue)}", $"Last sale {last.Year}: {last.Units:N0} units, {G.MoneyShort(last.Revenue)}"));
                return t;
            }, "w:Sales:0");
            if (Modding.On) Card(right, Loc.T("Mod-Support", "Mod support"), () =>
            {
                if (!SteamSales.IsPc(g)) return Tbl.Gray(Loc.T("nur für PC-Spiele", "PC games only"));
                var m = Modding.Of(g);
                if (m == null) return Tbl.Gray(Modding.LevelName(0));
                return Modding.LevelName(m.Level) + Loc.T($" · {m.Mods:0} Fan-Mods · Nachfrage +{G.Pct(Modding.DemandF(g, m) - 1, 0)}", $" · {m.Mods:0} fan mods · demand +{G.Pct(Modding.DemandF(g, m) - 1, 0)}") + (m.HitUntil >= G.Now ? "\n" + Tbl.Green(Loc.T($"Mod-Hit: {m.HitName}", $"Mod hit: {m.HitName}")) : "");
            }, "w:Sales:1");
            Card(right, Loc.T("Katalog", "Catalogue"), () =>
            {
                if (!State.S.Catalog.TryGetValue(g.myID, out var e)) return Tbl.Gray(g.isOnMarket ? Loc.T("noch im Kerngeschäft", "still in its main run") : "–");
                string tier = Loc.De ? Catalog.TierNames[Mathf.Clamp(e.PriceTier, 0, 2)].Split('|')[0] : Catalog.TierNames[Mathf.Clamp(e.PriceTier, 0, 2)].Split('|')[1];
                return (e.Withdrawn ? Loc.T("zurückgezogen", "withdrawn") : tier) + Loc.T($" · zuletzt {e.LastUnits:0} pro Woche · gesamt {e.Units:N0}", $" · last {e.LastUnits:0} per week · total {e.Units:N0}") + (e.SaleUntil >= G.Now ? Loc.T($" · Sale {G.Pct(e.SaleDiscount, 0)}", $" · sale {G.Pct(e.SaleDiscount, 0)}") : "");
            }, "w:Catalog");
            if (Cfg.Awards.Value) Card(right, Loc.T("Awards", "Awards"), () =>
            {
                int noms = 0, wins = 0; var cats = new List<string>();
                foreach (var show in State.S.X.Ind.Awards)
                    foreach (var c in show.Cats)
                        for (int k = 0; k < c.Noms.Count; k++)
                            if (c.Noms[k].GameId == g.myID) { noms++; if (c.Winner == k) { wins++; cats.Add(show.Year + " " + c.Name); } }
                if (noms == 0) return Tbl.Gray(Loc.T("keine Nominierungen", "no nominations"));
                return Loc.T($"{wins} Siege, {noms} Nominierungen", $"{wins} wins, {noms} nominations") + (cats.Count > 0 ? "\n" + Tbl.Gray(string.Join(", ", cats.Take(6))) : "");
            }, "w:Industry:4");
            if (Cfg.Adaptations.Value) Card(right, Loc.T("Verfilmungen & Serien", "Adaptations"), () =>
            {
                var list = State.S.X.Media.Adaptations.Where(a => a.IpGameId >= 0 && (a.IpGameId == g.myID || a.IpGameId == g.mainIP)).ToList();
                if (list.Count == 0) return Tbl.Gray(Loc.T("keine", "none"));
                return string.Join("\n", list.Take(4).Select(a => a.Title + Tbl.Gray(" · " + a.Partner)));
            }, Cinema.Ext && State.S.X.Media.Adaptations.Any(a => a.Own && a.IpGameId >= 0 && (a.IpGameId == g.myID || a.IpGameId == g.mainIP)) ? "w:CineWin:2" : "w:FilmWin:0");
            if (Magazines.On && !g.inDevelopment) Card(right, Loc.T("Pressespiegel", "Press reviews"), () =>
            {
                var r = Magazines.Of(g);
                if (r == null || r.Scores.Count == 0) return Tbl.Gray(Loc.T("keine Tests", "no reviews"));
                string d = r.R0 > 0 && r.R0 != r.Avg ? Tbl.Gray(Loc.T($" (ohne Presse {r.R0})", $" (without press {r.R0})")) : "";
                return $"<b>{Magazines.AvgName(g.date_year)} {r.Avg}</b>" + Loc.T($" aus {r.Scores.Count} Tests", $" from {r.Scores.Count} reviews") + d + "\n" + Tbl.Gray(Magazines.ShortLine(r, 4));
            }, "press:" + g.myID);
            if (Cfg.ReviewsEA.Value) Card(right, Loc.T("Reviews & Early Access", "Reviews & early access"), () =>
            {
                try
                {
                    var m = State.S.X.Media;
                    if (m.Reviews.TryGetValue(g.myID, out var r)) return Loc.T($"Spielerwertung {(r.User >= 0 ? r.User.ToString("0") + " %" : "–")}", $"User score {(r.User >= 0 ? r.User.ToString("0") + "%" : "–")}") + (r.Bombs > 0 ? Tbl.Red(Loc.T($" · {r.Bombs}× Review-Bombing", $" · review-bombed {r.Bombs}×")) : "") + (r.Refunds > 0 ? Tbl.Gray(Loc.T($" · {r.Refunds:N0} Rückerstattungen", $" · {r.Refunds:N0} refunds")) : "");
                }
                catch { }
                return Tbl.Gray(g.inDevelopment ? Loc.T("Embargo und Early Access im Fenster einstellen", "set embargo and early access in the window") : "–");
            }, "w:Media:1");
            if (Cfg.Esports.Value) Card(right, Loc.T("E-Sport", "Esports"), () => Tbl.Gray(Loc.T("Turniere, Ligen und Lizenzen für dieses Spiel", "Tournaments, leagues and licences for this game")), "w:Esport:0");
        }

        static string SafeTyp(platformScript p) { try { return p.GetTypString(); } catch { return ""; } }

        void Card(Transform parent, string title, Func<string> text, string link)
        {
            string t; try { t = text(); } catch { t = "–"; }
            var box = UiKit.Panel(parent, new Color(0.95f, 0.96f, 0.98f), 10);
            var head = UiKit.HBox(box, 28, 8);
            UiKit.Label(head, "<b>" + title + "</b>", 15, -1);
            if (link != null) UiKit.Button(head, Loc.T("Öffnen", "Open"), () => Nav.Open(link), 110, 28);
            UiKit.Para(box, t, 13);
        }

        public static void OpenGameRevenue(gameScript g)
        {
            try
            {
                var go = G.Gui.uiObjects[91]; if (!go) return;
                Windows.CloseAll();
                G.Gui.ActivateMenu(go);
                go.GetComponent<Menu_Game_Umsatz>().Init(g);
            }
            catch (Exception e) { Plugin.Err("GameRevenue", e); }
        }
    }

    // =========================================================================== Steam-Sales & Mod-Support
    public class SalesWindow : ModWindow
    {
        protected override string Title => Loc.T("Steam-Sales & Mod-Support", "Steam sales & mod support");
        protected override string IconName => "iconOnlineVertrieb";
        protected override Vector2 Size => new Vector2(1120, 800);

        static readonly string[] DiscNames = SteamSales.Discounts.Select(d => d <= 0 ? "–" : "−" + Math.Round(d * 100) + " %").ToArray();

        protected override void Build(RectTransform body)
        {
            TabBar(body, new[] { Loc.T("Steam-Sales", "Steam sales"), Loc.T("Mod-Support & Workshop", "Mod support & workshop") });
            if (Tab == 0) SalesTab(body); else ModTab(body);
        }

        static int DiscIndex(double d) { int best = 0; for (int i = 0; i < SteamSales.Discounts.Length; i++) if (Math.Abs(SteamSales.Discounts[i] - d) < Math.Abs(SteamSales.Discounts[best] - d)) best = i; return best; }

        void SalesTab(RectTransform body)
        {
            if (!SteamSales.On) { UiKit.Para(body, Tbl.Red(Loc.T("Steam-Sales sind in diesem Spielstand aus.", "Steam sales are off in this save.")), 14); return; }
            var s = SteamSales.Data;
            var ev = SteamSales.Next(out int wk);
            var head = UiKit.HBox(body, 34, 10);
            if (ev == null) UiKit.Label(head, Tbl.Gray(Loc.T("Den ersten Steam-Sale gibt es im Dezember 2007.", "The first Steam sale is in December 2007.")), 15, -1);
            else if (s.Active.Length > 0) UiKit.Label(head, "<b>" + ev.Name + "</b>" + Tbl.Green(Loc.T($"  läuft bis {Reports.WeekLabel(s.ActiveUntil)}", $"  running until {Reports.WeekLabel(s.ActiveUntil)}")), 16, -1);
            else UiKit.Label(head, Loc.T("Nächster Sale: ", "Next sale: ") + "<b>" + ev.Name + "</b>" + Tbl.Gray(Loc.T($"  ab {Reports.WeekLabel(wk)} ({wk - G.Now} Wochen), {ev.Weeks} Woche(n)", $"  from {Reports.WeekLabel(wk)} ({wk - G.Now} weeks), {ev.Weeks} week(s)")), 16, -1);

            var auto = UiKit.HBox(body, 32, 10);
            UiKit.Toggle(auto, Loc.T("Alle passenden Spiele automatisch anmelden mit", "Sign up all eligible games automatically at"), s.AutoAll, v => { s.AutoAll = v; Rebuild(); }, 420);
            UiKit.Dropdown(auto, DiscNames.Skip(1).ToList(), Math.Max(0, DiscIndex(s.AutoDiscount) - 1), i => { s.AutoDiscount = SteamSales.Discounts[i + 1]; Rebuild(); }, 120);

            var list = SteamSales.Eligible().ToList();
            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 3, 0, -1, 1);
            var hrow = UiKit.HBox(left, 26, 6, TextAnchor.MiddleLeft, 8);
            SortHead(hrow, Loc.T("Spiel", "Game"), -1, "sales", 1);
            SortHead(hrow, Loc.T("Status", "Status"), 110, "sales", 2);
            SortHead(hrow, Loc.T("Wertung", "Rating"), 80, "sales", 3, TextAnchor.MiddleRight);
            SortHead(hrow, Loc.T("pro Woche", "per week"), 100, "sales", 4, TextAnchor.MiddleRight);
            UiKit.Label(hrow, "<b>" + Loc.T("Rabatt", "Discount") + "</b>", 13, 130, TextAnchor.MiddleCenter);
            UiKit.Scroll(left, out var content, 3);
            if (list.Count == 0) UiKit.NoEntry(content, Loc.T("Keine passenden Spiele. Teilnehmen können eigene PC-Spiele auf Steam, die seit mindestens vier Wochen im Handel oder im Katalog sind.", "No eligible games. Your own PC games on Steam that have been on sale or in the catalogue for at least four weeks can take part."));
            int key = SortKey("sales", 4, out bool desc);
            double Weekly(gameScript g) => g.isOnMarket && g.sellsPerWeek != null && g.sellsPerWeek.Length > 0 ? g.sellsPerWeek[0] : (State.S.Catalog.TryGetValue(g.myID, out var e) ? e.LastUnits : 0);
            IEnumerable<gameScript> ord = key == 1 ? Order(list, g => g.GetNameSimple(), desc) : key == 2 ? Order(list, g => g.isOnMarket ? 0 : 1, desc) : key == 3 ? Order(list, g => g.reviewTotal, desc) : Order(list, Weekly, desc);
            bool running = s.Active.Length > 0;
            foreach (var g in ord)
            {
                var gg = g;
                double plan = SteamSales.PlanOf(g);
                bool inSale = s.Running.TryGetValue(g.myID, out double cur);
                var row = UiKit.Row(content, 38, null, inSale || plan > 0, null, inSale ? new Color(0.86f, 0.95f, 0.84f) : plan > 0 ? new Color(0.9f, 0.94f, 1f) : (Color?)null);
                var nb = UiKit.Button(row, g.GetNameSimple(), () => Windows.GameInfo.Show(gg.myID), 10, 32);
                UiKit.LE(nb.transform, -1, 32, 1, 0);
                UiKit.Label(row, g.isOnMarket ? Loc.T("im Handel", "on sale") : Loc.T("Katalog", "catalogue"), 13, 110);
                UiKit.Label(row, g.reviewTotal > 0 ? g.reviewTotal + " %" : "–", 13, 80, TextAnchor.MiddleRight);
                UiKit.Label(row, Weekly(g).ToString("N0"), 13, 100, TextAnchor.MiddleRight);
                if (inSale) UiKit.Label(row, Tbl.Green("−" + Math.Round(cur * 100) + " %"), 14, 130, TextAnchor.MiddleCenter);
                else
                {
                    var dd = UiKit.Dropdown(row, DiscNames, DiscIndex(plan), i => { SteamSales.SetPlan(gg, SteamSales.Discounts[i]); Rebuild(); }, 130, 30);
                    if (running) dd.interactable = false;
                }
            }

            var right = UiKit.ScrollCol(cols, 360, 0);
            UiKit.Header(right, Loc.T("So wirkt der Rabatt", "How discounts work"), "iconInfo");
            UiKit.Para(right, Tbl.Gray(Loc.T("Der Preis sinkt um den Rabatt, die Nachfrage steigt etwa um das 2,5-Fache des Rabatts (−50 % → rund +125 %), plus Bonus für gute Wertungen. Mit Glück landet ein Spiel auf der Startseite (+80 %). Danach kaufen zwei Wochen lang etwas weniger Leute. Katalogspiele nutzen den Katalog-Sale.", "The price drops by the discount and demand rises by about 2.5× the discount (−50% → about +125%), plus a bonus for good ratings. With luck a game gets featured (+80%). Afterwards slightly fewer people buy for two weeks. Catalogue games use the catalogue sale.")), 12);
            UiKit.Separator(right);
            UiKit.Header(right, Loc.T("Bisherige Sales", "Past sales"), "iconStatistics2");
            var hist = s.History.AsEnumerable().Reverse().Take(30).ToList();
            if (hist.Count == 0) UiKit.Label(right, Tbl.Gray("–"), 13);
            foreach (var h in hist)
                UiKit.Label(right, $"{h.Year} · {h.Name} " + Tbl.Gray($"−{Math.Round(h.Discount * 100)} %") + (h.Featured ? " ★" : "") + "\n" + Tbl.Gray(Loc.T($"{h.Units:N0} Einheiten · {G.MoneyShort(h.Revenue)}", $"{h.Units:N0} units · {G.MoneyShort(h.Revenue)}")), 12);
        }

        void ModTab(RectTransform body)
        {
            if (!Modding.On) { UiKit.Para(body, Tbl.Red(Loc.T("Mod-Support ist in diesem Spielstand aus.", "Mod support is off in this save.")), 14); return; }
            if (!Modding.ToolsAvailable) { UiKit.Para(body, Tbl.Gray(Loc.T("Mod-Tools gibt es ab 1993 (mit Doom begann das Modden im großen Stil).", "Mod tools arrive in 1993 (Doom started modding on a large scale).")), 14); return; }
            UiKit.Para(body, Tbl.Gray(Loc.T("Mod-Tools kosten einmalig nach Spielgröße und monatlich für Community und Support. Fan-Mods sammeln sich mit Verkäufen und guter Wertung an und halten das Spiel länger im Verkauf (bis +25 %, mit Workshop mehr). Ab 2011 gibt es Mod-Portale und den Steam Workshop. Selten wird ein Fan-Mod zum Hit.", "Mod tools cost a one-off amount by game size and a monthly fee for community and support. Fan mods accumulate with sales and good ratings and keep the game selling longer (up to +25%, more with a workshop). Mod portals and the Steam Workshop arrive in 2011. Rarely a fan mod becomes a hit.")), 13);
            var list = Modding.Candidates().ToList();
            var hrow = UiKit.HBox(body, 26, 6, TextAnchor.MiddleLeft, 8);
            SortHead(hrow, Loc.T("Spiel", "Game"), -1, "mods", 1);
            SortHead(hrow, Loc.T("Stufe", "Level"), 190, "mods", 2);
            SortHead(hrow, Loc.T("Fan-Mods", "Fan mods"), 90, "mods", 3, TextAnchor.MiddleRight);
            SortHead(hrow, Loc.T("Nachfrage", "Demand"), 90, "mods", 4, TextAnchor.MiddleRight);
            UiKit.Label(hrow, "", 13, 420);
            UiKit.Scroll(body, out var content, 3);
            if (list.Count == 0) UiKit.NoEntry(content, Loc.T("Keine eigenen PC-Spiele im Verkauf oder in Entwicklung.", "No own PC games on sale or in development."));
            int key = SortKey("mods", 3, out bool desc);
            double Mods(gameScript g) => Modding.Of(g)?.Mods ?? -1;
            IEnumerable<gameScript> ord = key == 1 ? Order(list, g => g.GetNameSimple(), desc) : key == 2 ? Order(list, g => Modding.Of(g)?.Level ?? 0, desc) : key == 4 ? Order(list, g => Modding.Of(g) is ModSupport m ? Modding.DemandF(g, m) : 1, desc) : Order(list, Mods, desc);
            foreach (var g in ord)
            {
                var gg = g; var m = Modding.Of(g);
                var row = UiKit.Row(content, 40, null, m != null, null, m != null && m.HitUntil >= G.Now ? new Color(0.86f, 0.95f, 0.84f) : (Color?)null);
                var nb = UiKit.Button(row, g.GetNameSimple(), () => Windows.GameInfo.Show(gg.myID), 10, 32); UiKit.LE(nb.transform, -1, 32, 1, 0);
                UiKit.Label(row, Modding.LevelName(m?.Level ?? 0) + (m != null && m.HitUntil >= G.Now ? "\n" + Tbl.Green(Loc.T("Mod-Hit", "Mod hit")) : ""), 13, 190);
                UiKit.Label(row, m != null ? m.Mods.ToString("0") : "–", 13, 90, TextAnchor.MiddleRight);
                UiKit.Label(row, m != null ? "+" + G.Pct(Modding.DemandF(g, m) - 1, 0) : "–", 13, 90, TextAnchor.MiddleRight);
                var acts = UiKit.HBox(row, 34, 6); UiKit.LE(acts, 420, 34, 0, 0);
                if (m == null)
                    UiKit.Button(acts, Loc.T("Mod-Tools ", "Mod tools ") + "(" + G.MoneyShort(Modding.ToolsCost(g)) + ")", () => Result(Modding.Enable(gg, 1), Loc.T("Mod-Tools veröffentlicht.", "Mod tools released.")), 200, 32);
                if ((m == null || m.Level < 2) && Modding.WorkshopAvailable)
                    UiKit.Button(acts, Loc.T("Mit Workshop ", "With workshop ") + "(" + G.MoneyShort((m == null ? Modding.ToolsCost(g) : 0) + Modding.WorkshopCost(g)) + ")", () => Result(Modding.Enable(gg, 2), Loc.T("Workshop eingerichtet.", "Workshop set up.")), 210, 32);
                if (m != null)
                    UiKit.Button(acts, Loc.T("Einstellen", "Stop"), () => { Modding.Disable(gg); Result(null, Loc.T("Mod-Support eingestellt.", "Mod support stopped.")); }, 120, 32, Loc.T("Spart die monatlichen Kosten, kostet aber Ansehen bei den Fans.", "Saves the monthly costs but costs goodwill with fans."));
            }
        }
    }

    // =========================================================================== Tochter an die Börse
    public class SubIpoWindow : ModWindow
    {
        protected override string Title => Loc.T("Tochterfirmen an die Börse", "Subsidiaries on the stock market");
        protected override string IconName => "iconAktien";
        protected override Vector2 Size => new Vector2(1080, 760);
        readonly Dictionary<int, double> _pct = new Dictionary<int, double>();

        protected override void Build(RectTransform body)
        {
            if (!SubIpo.On) { UiKit.Para(body, Tbl.Red(Loc.T("Der Tochter-Börsengang ist in diesem Spielstand aus (oder die Börse ist aus).", "Subsidiary IPOs are off in this save (or the stock market is off).")), 14); return; }
            var subs = SubIpo.Subs().ToList();
            if (subs.Count == 0) { UiKit.NoEntry(body, Loc.T("Du hast noch keine Tochterfirmen.", "You don't have any subsidiaries yet.")); return; }
            var hrow = UiKit.HBox(body, 26, 6, TextAnchor.MiddleLeft, 8);
            SortHead(hrow, Loc.T("Tochterfirma", "Subsidiary"), -1, "subs", 1);
            SortHead(hrow, Loc.T("Wert", "Value"), 120, "subs", 2, TextAnchor.MiddleRight);
            SortHead(hrow, Loc.T("Dein Anteil", "Your stake"), 100, "subs", 3, TextAnchor.MiddleRight);
            SortHead(hrow, Loc.T("Börse", "Listing"), 170, "subs", 4);
            UiKit.Label(hrow, "", 13, 420);
            UiKit.Scroll(body, out var content, 4);
            int key = SortKey("subs", 2, out bool desc);
            double Val(publisherScript p) { var c = Market.Get(p.myID); try { return c.Listed ? c.MarketCap : Market.Valuation(c, p); } catch { return 0; } }
            IEnumerable<publisherScript> ord = key == 1 ? Order(subs, p => p.GetName(), desc) : key == 3 ? Order(subs, p => Market.Get(p.myID).Stake(G.PlayerId), desc) : key == 4 ? Order(subs, p => Market.Get(p.myID).Listed ? 1 : 0, desc) : Order(subs, Val, desc);
            foreach (var p in ord)
            {
                var c = Market.Get(p.myID); var pp = p; var cc = c;
                double stake = c.Stake(G.PlayerId);
                var row = UiKit.Row(content, 46, null, c.Listed, null, c.Listed ? new Color(0.9f, 0.94f, 1f) : (Color?)null);
                UiKit.Icon(row, G.PubLogo(p.myID), 36);
                var nb = UiKit.Button(row, p.GetName(), () => Windows.Company.Show(cc.Id), 10, 34); UiKit.LE(nb.transform, -1, 34, 1, 0);
                UiKit.Label(row, G.MoneyShort(Val(p)), 13, 120, TextAnchor.MiddleRight);
                UiKit.Label(row, G.Pct(stake, 1), 13, 100, TextAnchor.MiddleRight);
                UiKit.Label(row, c.Listed ? c.Ticker + " · " + G.Price(c.Price) + (c.MinorityPaid > 0 ? "\n" + Tbl.Gray(Loc.T("an Minderheit ", "to minority ") + G.MoneyShort(c.MinorityPaid)) : "") : Tbl.Gray(Loc.T("privat", "private")), 12, 170);
                var acts = UiKit.HBox(row, 40, 6); UiKit.LE(acts, 420, 40, 0, 0);
                if (!c.Listed)
                {
                    double pct = _pct.TryGetValue(p.myID, out var v) ? v : 0.25;
                    UiKit.Dropdown(acts, new[] { "10 %", "15 %", "20 %", "25 %", "30 %", "35 %", "40 %", "49 %" }, Array.IndexOf(new[] { 0.10, 0.15, 0.20, 0.25, 0.30, 0.35, 0.40, 0.49 }, pct) is int ix && ix >= 0 ? ix : 3,
                        i => { _pct[pp.myID] = new[] { 0.10, 0.15, 0.20, 0.25, 0.30, 0.35, 0.40, 0.49 }[i]; Rebuild(); }, 90, 32);
                    double est = 0; try { est = SubIpo.PricePerShare(c, p) * 0.9 * c.Shares * pct * 0.94; } catch { }
                    UiKit.Button(acts, Loc.T("An die Börse (≈ ", "Go public (≈ ") + G.MoneyShort(est) + ")", () => Result(SubIpo.Ipo(pp, pct), Loc.T("Börsengang durchgeführt.", "IPO completed.")), 300, 34);
                }
                else
                {
                    UiKit.Button(acts, Loc.T("5 % verkaufen", "Sell 5%"), () => Result(SubIpo.Place(cc, 0.05), Loc.T("Anteile verkauft.", "Shares sold.")), 150, 34, stake - 0.05 < 0.5 ? Loc.T("Achtung: Danach unter 50 % – die Tochter wird eigenständig.", "Careful: afterwards below 50% – the subsidiary becomes independent.") : null);
                    UiKit.Button(acts, Loc.T("Aktie ansehen", "View share"), () => Windows.Company.Show(cc.Id), 150, 34);
                }
            }
            UiKit.Para(body, Tbl.Gray(Loc.T("Der Ausgabepreis liegt 5–15 % unter dem geschätzten Wert, die Bank nimmt 6 %. Minderheitsaktionäre erhalten jeden Monat ihren Anteil an dem Gewinn, den die Tochter an dich abführt (unter „Umsatzbeteiligungen“).", "The offer price is 5–15% below the estimated value, the bank takes 6%. Minority shareholders receive their share of the profit the subsidiary passes on to you every month (under \"revenue shares\").")), 12);
        }
    }
}
