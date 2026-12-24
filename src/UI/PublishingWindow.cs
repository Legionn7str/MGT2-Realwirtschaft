using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>Publishing-Börse (seit 1.13): Börse, Vertrag, Meine Deals, Bilanz je Deal, Fertigung, Ruf & Label.</summary>
    public class PublishingWindow : ModWindow
    {
        protected override string Title => Loc.T("Publishing-Börse", "Publishing exchange");
        protected override string IconName => "iconGames";
        protected override Vector2 Size => new Vector2(1340, 820);

        int _sel = -1, _termsFor = -1;
        PubTerms _t;
        int _fKind, _fSize = -1, _fGenre = -1;
        string _labelName = "";
        readonly Dictionary<int, int> _portPick = new Dictionary<int, int>();

        public void ShowCand(int gameId) { _sel = gameId; _termsFor = -1; SetTab(1); Open(); }

        static PubState P => Publishing.P;

        protected override void Build(RectTransform body)
        {
            var pp = P;
            int nCand = pp == null ? 0 : pp.Cands.Count;
            int nDeals = pp == null ? 0 : pp.Deals.Count(d => d.Status <= 2);
            int nNew = Publishing.NewCount;
            TabBar(body, new[]
            {
                Loc.T($"Börse ({nCand})", $"Exchange ({nCand})") + (nNew > 0 ? $" <color=#C00000>+{nNew}</color>" : ""),
                Loc.T("Vertrag", "Contract"),
                Loc.T($"Meine Deals ({nDeals})", $"My deals ({nDeals})"),
                Loc.T("Bilanz je Deal", "Deal results"),
                Loc.T("Fertigung", "Manufacturing"),
                Loc.T("Ruf & Label", "Reputation & label"),
            });
            if (!State.Active || pp == null) { UiKit.NoEntry(body, Loc.T("Kein Spielstand geladen oder Mehrspieler.", "No save loaded or multiplayer.")); return; }
            if (Tab == 4) { Manufacturing(body); return; }
            if (!Publishing.On) { UiKit.NoEntry(body, Loc.T("Die Publishing-Börse ist für diesen Spielstand ausgeschaltet (Features).", "The publishing exchange is switched off for this save (features).")); return; }
            switch (Tab)
            {
                case 0: Exchange(body); break;
                case 1: Contract(body); break;
                case 2: Deals(body); break;
                case 3: Results(body); break;
                default: Reputation(body); break;
            }
        }

        // ================================================================== Börse
        void Exchange(RectTransform body)
        {
            var pp = P;
            var kpi = UiKit.HBox(body, 28, 18);
            UiKit.Label(kpi, Loc.T($"Ruf: <b>{pp.Rep:0}</b> ({Publishing.RepName(pp.Rep)})", $"Reputation: <b>{pp.Rep:0}</b> ({Publishing.RepName(pp.Rep)})"), 14, 330);
            UiKit.Label(kpi, Loc.T($"Angebote {G.Year}: <b>{pp.CapCount}</b> / {Publishing.OffersCapNow()}", $"Offers {G.Year}: <b>{pp.CapCount}</b> / {Publishing.OffersCapNow()}"), 14, 200);
            UiKit.Label(kpi, Tbl.Gray(Loc.T($"Prognose aus {Publishing.Comparables} Vergleichsspielen · Erlös je Stück ≈ {G.Price(Publishing.NetPerUnit())}", $"Forecast from {Publishing.Comparables} comparable games · net per unit ≈ {G.Price(Publishing.NetPerUnit())}")), 13, -1);
            if (!Publishing.Researched)
                UiKit.Para(body, Tbl.Red(Loc.T($"Ohne die Forschung „{Publishing.ResearchName}“ kannst du noch keine Spiele veröffentlichen – ansehen und vergleichen geht schon.", $"Without the research \"{Publishing.ResearchName}\" you can't publish games yet – browsing and comparing works already.")), 13);

            var all = Publishing.Candidates().ToList();
            var genres = all.Select(kv => kv.Value.maingenre).Distinct().OrderBy(G.GenreName).ToList();
            var f = UiKit.HBox(body, 30, 8);
            UiKit.Label(f, Loc.T("Art", "Type"), 13, 40);
            UiKit.Dropdown(f, new[] { Loc.T("Alle", "All"), Loc.T("Fertige Spiele", "Finished games"), Loc.T("Pitches (in Entwicklung)", "Pitches (in development)"), Loc.T("Neuauflagen", "Re-releases") }, _fKind, v => { _fKind = v; Rebuild(); }, 230);
            UiKit.Label(f, Loc.T("Größe", "Size"), 13, 50);
            var sizes = new List<string> { Loc.T("Alle", "All") }; for (int i = 0; i <= 5; i++) sizes.Add(G.SizeName(i));
            UiKit.Dropdown(f, sizes, _fSize + 1, v => { _fSize = v - 1; Rebuild(); }, 110);
            UiKit.Label(f, "Genre", 13, 55);
            var gn = new List<string> { Loc.T("Alle", "All") }; gn.AddRange(genres.Select(G.GenreName));
            int gi = _fGenre < 0 ? 0 : genres.IndexOf(_fGenre) + 1;
            UiKit.Dropdown(f, gn, Math.Max(0, gi), v => { _fGenre = v <= 0 ? -1 : genres[v - 1]; Rebuild(); }, 200);

            var rows = all.Where(kv => (_fKind == 0 || kv.Key.Kind == _fKind - 1) && (_fSize < 0 || kv.Value.gameSize == _fSize) && (_fGenre < 0 || kv.Value.maingenre == _fGenre))
                          .Select(kv => new Line(kv.Key, kv.Value)).ToList();
            int key = SortKey("pub", 6, out bool desc);
            switch (key)
            {
                case 1: rows = Order(rows, r => r.G.GetNameSimple(), desc).ToList(); break;
                case 2: rows = Order(rows, r => r.C.Kind, desc).ToList(); break;
                case 3: rows = Order(rows, r => r.Studio, desc).ToList(); break;
                case 4: rows = Order(rows, r => r.Review, desc).ToList(); break;
                case 5: rows = Order(rows, r => r.Ask, desc).ToList(); break;
                case 7: rows = Order(rows, r => r.C.Deadline < 0 ? 99999 : r.C.Deadline, desc).ToList(); break;
                case 8: rows = Order(rows, r => r.Bids, desc).ToList(); break;
                default: rows = Order(rows, r => r.Profit, desc).ToList(); break;
            }
            var h = UiKit.HBox(body, 24, 6, TextAnchor.MiddleLeft, 8);
            SortHead(h, Loc.T("Spiel", "Game"), 290, "pub", 1);
            SortHead(h, Loc.T("Art", "Type"), 120, "pub", 2);
            SortHead(h, Loc.T("Studio", "Studio"), 180, "pub", 3);
            SortHead(h, Loc.T("Wertung", "Rating"), 80, "pub", 4);
            UiKit.Label(h, "<b>" + Loc.T("Plattformen", "Platforms") + "</b>", 13, 150);
            SortHead(h, Loc.T("Forderung", "Ask"), 150, "pub", 5);
            SortHead(h, Loc.T("Prognose", "Forecast"), 120, "pub", 6);
            SortHead(h, Loc.T("Frist", "Deadline"), 75, "pub", 7);
            SortHead(h, Loc.T("Bieter", "Bidders"), 60, "pub", 8);
            UiKit.Scroll(body, out var c, 2);
            if (rows.Count == 0) UiKit.NoEntry(c, Loc.T("Gerade nichts im Angebot (mit diesen Filtern). Neue Angebote und Pitches kommen laufend dazu, Neuauflagen einmal im Monat.", "Nothing on offer right now (with these filters). New offers and pitches arrive all the time, re-releases once a month."));
            foreach (var r in rows.Take(150))
            {
                var rr = r;
                var row = UiKit.Row(c, 40, () => { _sel = rr.G.myID; _termsFor = -1; Tab = 1; SetPref("tab", 1); Rebuild(); }, !r.C.Seen && r.C.Kind != 2);
                string tag = r.C.Exclusive ? " <color=#1E7B1E>[Option]</color>" : !r.C.Seen && r.C.Kind != 2 ? " <color=#C00000>" + Loc.T("neu", "new") + "</color>" : "";
                UiKit.Label(row, "<b>" + r.G.GetNameSimple() + "</b>" + tag + "\n" + Tbl.Gray(G.GenreName(r.G.maingenre) + " · " + G.SizeName(r.G.gameSize)), 13, 290);
                string kind = r.C.Kind == 1 ? Loc.T($"Pitch · {Publishing.Progress(r.G) * 100:0} %", $"Pitch · {Publishing.Progress(r.G) * 100:0}%") : Publishing.KindName(r.C.Kind);
                UiKit.Label(row, kind, 12, 120);
                UiKit.Label(row, r.Studio, 12, 180);
                UiKit.Label(row, r.C.Appraised ? $"<b>{r.Review}</b> % ✔" : $"≈ {r.Review} %", 13, 80);
                UiKit.Label(row, Plats(r.G, 3), 12, 150);
                UiKit.Label(row, G.MoneyShort(r.Ask) + (r.C.Kind != 2 ? Tbl.Gray($" + {G.Pct(r.Roy, 0)}") : ""), 12, 150);
                UiKit.Label(row, G.Colored(G.MoneyShort(r.Profit), r.Profit), 13, 120);
                UiKit.Label(row, r.C.Deadline < 0 ? "–" : Loc.T($"{Math.Max(0, r.C.Deadline - G.Now)} Wo.", $"{Math.Max(0, r.C.Deadline - G.Now)} wk"), 12, 75);
                UiKit.Label(row, r.Bids > 0 ? $"<color=#A46000>{r.Bids}</color>" : "–", 13, 60);
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Die Prognose ist das erwartete Ergebnis zu den Forderungen des Studios (Umsatz minus Vorschuss, Beteiligung und Herstellung) – ohne Gutachten mit Schätzfehler. Pitches sind Spiele reiner Entwicklerstudios, die noch entstehen: früh unterschrieben billiger, aber unsicherer. Neuauflagen sind alte Spiele, deren Rechteinhaber nicht mehr existiert.",
                "The forecast is the expected result at the studio's ask (revenue minus advance, royalties and manufacturing) – without an appraisal it includes estimation error. Pitches are games by pure development studios still in the works: cheaper when signed early, but less certain. Re-releases are old games whose rights holder no longer exists.")), 12);
        }

        class Line
        {
            public PubCand C; public gameScript G; public int Review; public double Ask, Roy, Profit; public int Bids; public string Studio;
            public Line(PubCand c, gameScript g)
            {
                C = c; G = g; Review = Publishing.ShownReview(c, g);
                Publishing.CurrentAsk(c, g, out Ask, out Roy);
                Bids = Publishing.ActiveBids(c).Count();
                Studio = c.Kind == 2 ? Realwirtschaft.G.PubName(g.ownerID) + Tbl.Gray(Loc.T(" (geschlossen)", " (closed)")) : Realwirtschaft.G.PubName(c.DevId);
                try { Profit = Publishing.Evaluate(c, g, Publishing.DefaultTerms(c, g)).Profit; } catch { Profit = 0; }
            }
        }

        static string Plats(gameScript g, int max)
        {
            var l = new List<string>();
            try
            {
                g.FindMyPlatforms();
                foreach (var p in g.gamePlatformScript) if (p) l.Add(p.GetName());
            }
            catch { }
            foreach (int id in ExtraPlatforms.Of(g.myID)) { var p = ExtraPlatforms.P(id); if (p) l.Add(p.GetName()); }
            if (l.Count == 0) return "–";
            return string.Join(", ", l.Take(max)) + (l.Count > max ? $" +{l.Count - max}" : "");
        }

        // ================================================================== Vertrag
        void Contract(RectTransform body)
        {
            PubCand c = null; gameScript g = null;
            if (_sel >= 0 && P.Cands.TryGetValue(_sel, out c)) g = G.Game(_sel);
            if (c == null || !g)
            {
                UiKit.NoEntry(body, Loc.T("Wähle in der Börse ein Spiel aus.", "Pick a game in the exchange."));
                return;
            }
            c.Seen = true;
            if (_t == null || _termsFor != c.GameId) { _t = Publishing.DefaultTerms(c, g); _termsFor = c.GameId; }
            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 610, 0);
            var right = UiKit.ScrollCol(cols, -1, 1);
            GameInfo(left, c, g);
            StudioInfo(left, c, g);
            Form(right, c, g);
        }

        void GameInfo(Transform p, PubCand c, gameScript g)
        {
            UiKit.Header(p, g.GetNameSimple() + (c.Exclusive ? Loc.T("  · Option (exklusiv)", "  · option (exclusive)") : ""), "iconGames");
            UiKit.KV(p, Loc.T("Art", "Type"), Publishing.KindName(c.Kind), 190);
            if (c.Kind == 1)
            {
                var row = UiKit.HBox(p, 24, 8);
                UiKit.Label(row, Loc.T("Entwicklungsstand", "Development"), 14, 190);
                UiKit.Bar(row, (float)Publishing.Progress(g), new Color(0.3f, 0.6f, 0.95f), $"{Publishing.Progress(g) * 100:0} %", 180, 18);
                UiKit.Label(row, Tbl.Gray(Loc.T($"noch ≈ {Publishing.WeeksLeft(g)} Wochen", $"≈ {Publishing.WeeksLeft(g)} weeks left")), 13, -1);
            }
            string ok = " <color=#1E7B1E>✔</color>", bad = " <color=#A40000>✘</color>";
            bool genreFit = g.subgenre < 0 || SafeB(() => G.Genres.IsGenreCombination(g.maingenre, g.subgenre));
            UiKit.KV(p, "Genre", G.GenreName(g.maingenre) + (g.subgenre >= 0 ? " / " + G.GenreName(g.subgenre) + (genreFit ? ok : bad) : "") + Trend(g.maingenre, G.M.trendGenre, G.M.trendAntiGenre), 190);
            bool t1 = SafeB(() => G.Themes.IsThemesFitWithGenre(g.gameMainTheme, g.maingenre));
            bool t2 = g.gameSubTheme < 0 || SafeB(() => G.Themes.IsThemesFitWithGenre(g.gameSubTheme, g.maingenre));
            UiKit.KV(p, Loc.T("Thema", "Topic"), G.ThemeName(g.gameMainTheme) + (t1 ? ok : bad) + (g.gameSubTheme >= 0 ? " / " + G.ThemeName(g.gameSubTheme) + (t2 ? ok : bad) : "") + Trend(g.gameMainTheme, G.M.trendTheme, G.M.trendAntiTheme), 190);
            bool tg = SafeB(() => G.Genres.IsTargetGroup(g.maingenre, g.gameZielgruppe));
            UiKit.KV(p, Loc.T("Zielgruppe", "Target group"), G.ZielgruppeName(g.gameZielgruppe) + (tg ? ok : bad), 190);
            UiKit.KV(p, Loc.T("Größe", "Size"), G.SizeName(g.gameSize) + (g.typ_nachfolger ? Loc.T(" · Fortsetzung", " · sequel") : g.typ_spinoff ? " · Spin-off" : g.typ_remaster ? " · Remaster" : ""), 190);
            string brand;
            var main = g.mainIP >= 0 && g.mainIP != g.myID ? G.Game(g.mainIP) : null;
            float fame = 0; try { fame = g.GetIpBekanntheit(); } catch { }
            if (main) brand = Loc.T($"Teil {Math.Max(2, g.teile)} von „{main.GetNameSimple()}“", $"part {Math.Max(2, g.teile)} of \"{main.GetNameSimple()}\"") + Tbl.Gray(Loc.T($" · Bekanntheit {fame:0.0}", $" · fame {fame:0.0}"));
            else brand = Loc.T("neue Marke", "new brand");
            brand += Tbl.Gray(Loc.T(" · gehört ", " · owned by ") + (g.ownerID == G.PlayerId ? Loc.T("dir", "you") : G.PubName(g.ownerID)));
            UiKit.KV(p, Loc.T("Marke", "Brand"), brand, 190);
            var pl = new List<string>();
            try { g.FindMyPlatforms(); foreach (var ps in g.gamePlatformScript) if (ps) pl.Add(ps.GetName() + Tbl.Gray($" ({G.Num(ps.GetAktiveNutzer())})")); } catch { }
            foreach (int id in ExtraPlatforms.Of(g.myID)) { var ps = ExtraPlatforms.P(id); if (ps) pl.Add(ps.GetName()); }
            UiKit.KV(p, Loc.T("Plattformen (aktive Nutzer)", "Platforms (active users)"), pl.Count == 0 ? "–" : string.Join(", ", pl), 190);
            if (c.Kind == 0) { string rd = ""; try { rd = g.PUBOFFER_GetRetailDigitalString(); } catch { } UiKit.KV(p, Loc.T("Vertrieb", "Distribution"), rd, 190); }
            int rv = Publishing.ShownReview(c, g);
            UiKit.KV(p, Loc.T("Wertung", "Rating"), c.Kind == 2 ? $"<b>{g.reviewTotal} %</b>" + Tbl.Gray(Loc.T($" ({g.date_year}, {G.Num(g.sellsTotal)} verkauft)", $" ({g.date_year}, {G.Num(g.sellsTotal)} sold)"))
                : c.Appraised ? $"<b>{rv} %</b> " + Tbl.Green(Loc.T("(Gutachten)", "(appraisal)")) : $"≈ {rv} % " + Tbl.Gray($"(± {Publishing.Uncertainty(c)})"), 190);
            if (c.Kind != 2)
            {
                if (c.Appraised)
                {
                    UiKit.KV(p, Loc.T("Fehler", "Bugs"), Publishing.BugText(c.Bugs), 190);
                    UiKit.KV(p, Loc.T("Marktrisiko", "Market risk"), c.Flop ? Tbl.Red(Loc.T("Flop-Gefahr: Das Spiel trifft den Markt nicht (Verkäufe ≈ 15 %)", "flop risk: the game misses the market (sales ≈ 15%)")) : c.Hit ? Tbl.Green(Loc.T("Hit-Potenzial: doppelte Verkäufe möglich", "hit potential: double sales possible")) : Loc.T("unauffällig", "normal"), 190);
                }
                else UiKit.KV(p, Loc.T("Fehler & Marktrisiko", "Bugs & market risk"), Tbl.Gray(Loc.T("unbekannt – Gutachten zeigt es", "unknown – an appraisal shows it")), 190);
            }
            int onMarket = 0; try { onMarket = G.Genres.genres_MARKT[g.maingenre]; } catch { }
            int announced = G.AllGames.Count(x => x.inDevelopment && x.angekuendigt && x.maingenre == g.maingenre && x.developerID != G.PlayerId && x.myID != g.myID);
            UiKit.KV(p, Loc.T("Konkurrenz im Genre", "Competition in genre"), Loc.T($"{onMarket} im Handel, {announced} angekündigt", $"{onMarket} on sale, {announced} announced"), 190);
            var bids = Publishing.ActiveBids(c).ToList();
            if (c.Kind != 2)
            {
                string bt = bids.Count == 0 ? (c.Exclusive ? Tbl.Green(Loc.T("keine (Option)", "none (option)")) : c.Bids.Count > 0 ? Tbl.Gray(Loc.T("noch keine – Interesse ist da", "none yet – there is interest")) : Loc.T("keine", "none"))
                    : string.Join(", ", bids.Select(b => G.PubName(b.PubId) + Tbl.Gray($" ({(b.Mult - 1) * 100:+0;-0} %)")));
                UiKit.KV(p, Loc.T("Mitbieter", "Rival bidders"), bt, 190, 14, Loc.T("Prozent: Gebot im Verhältnis zur Forderung des Studios. Du musst das beste Gebot leicht übertreffen.", "Percent: bid relative to the studio's ask. You need to slightly beat the best bid."));
                UiKit.KV(p, Loc.T("Frist", "Deadline"), c.Deadline < 0 ? "–" : Loc.T($"{Math.Max(0, c.Deadline - G.Now)} Wochen", $"{Math.Max(0, c.Deadline - G.Now)} weeks") + Tbl.Gray(Loc.T(" – danach greift ein anderer Publisher zu", " – then another publisher signs it")), 190);
            }
            var f = c.Kind == 2 ? default(Publishing.Fc) : Publishing.Forecast(g, rv, c.Appraised && c.Hit, c.Appraised && c.Flop);
            if (c.Kind != 2)
                UiKit.KV(p, Loc.T("Verkäufe (Prognose)", "Sales (forecast)"), $"{G.Num(f.UnitsLo)} – <b>{G.Num(f.Units)}</b> – {G.Num(f.UnitsHi)}" + Tbl.Gray(Loc.T(" Stück", " units")), 190, 14,
                    Loc.T("Aus vergleichbaren Spielen dieses Spielstands (gleiche Größe, Wertung normiert): unteres Viertel – Mitte – oberes Viertel.", "From comparable games in this save (same size, rating normalised): lower quartile – median – upper quartile."));
        }

        static bool SafeB(Func<bool> f) { try { return f(); } catch { return true; } }

        static string Trend(int v, int trend, int anti)
        {
            if (v >= 0 && v == trend) return " <color=#1E7B1E>" + Loc.T("(Trend!)", "(trending!)") + "</color>";
            if (v >= 0 && v == anti) return " <color=#A40000>" + Loc.T("(out)", "(out)") + "</color>";
            return "";
        }

        void StudioInfo(Transform p, PubCand c, gameScript g)
        {
            int id = c.Kind == 2 ? g.ownerID : c.DevId;
            var s = G.Pub(id);
            UiKit.Header(p, (c.Kind == 2 ? Loc.T("Rechteinhaber: ", "Rights holder: ") : Loc.T("Studio: ", "Studio: ")) + G.PubName(id), "iconTochterfirma");
            if (!s) { UiKit.Para(p, Tbl.Gray(Loc.T("Keine Daten.", "No data.")), 13); return; }
            var co = Market.Get(id);
            string land = ""; try { land = Econ.CountryName(s.country); } catch { }
            UiKit.KV(p, Loc.T("Land · gegründet", "Country · founded"), land + " · " + s.date_year, 190);
            UiKit.KV(p, Loc.T("Stärke", "Strength"), $"{s.stars:0} / 100" + (co != null && co.Employees > 0 ? Tbl.Gray(Loc.T($" · {co.Employees} Mitarbeiter", $" · {co.Employees} staff")) : ""), 190);
            long fw = 0; try { fw = s.GetFirmenwert(); } catch { }
            UiKit.KV(p, Loc.T("Firmenwert", "Company value"), G.MoneyShort(fw) + (G.IsClosed(s) ? Tbl.Red(Loc.T(" · geschlossen", " · closed")) : s.publisher ? Tbl.Gray(Loc.T(" · Entwickler und Publisher", " · developer and publisher")) : Tbl.Gray(Loc.T(" · reines Entwicklerstudio", " · pure developer"))), 190);
            var si = Publishing.Studio(id);
            UiKit.KV(p, Loc.T("Bisherige Spiele", "Previous games"), si.Games == 0 ? Loc.T("noch keine", "none yet") : Loc.T($"{si.Games} · Ø {si.AvgReview:0} % · {G.Num(si.Units)} verkauft", $"{si.Games} · avg {si.AvgReview:0}% · {G.Num(si.Units)} sold"), 190);
            if (si.Best) UiKit.KV(p, Loc.T("Bestes Spiel", "Best game"), $"{si.Best.GetNameSimple()} ({si.Best.date_year}, {si.Best.reviewTotal} %)", 190);
            foreach (var x in si.Last) UiKit.Label(p, Tbl.Gray($"   {x.date_year}  ·  {x.GetNameSimple()}  ·  {x.reviewTotal} %  ·  {G.Num(x.sellsTotal)}"), 12);
            var mine = P.Deals.Where(d => d.DevId == id).ToList();
            if (mine.Count > 0)
            {
                double res = mine.Sum(d => Publishing.SheetOf(d).Result);
                UiKit.KV(p, Loc.T("Mit dir", "With you"), Loc.T($"{mine.Count} Vertrag/Verträge · Ergebnis ", $"{mine.Count} contract(s) · result ") + G.Colored(G.MoneyShort(res), res), 190);
            }
            if (c.Kind != 2 && Publishing.IsPartner(id))
            {
                bool can = Publishing.CanBuyStudio(id, out string why);
                var b = UiKit.Button(p, Loc.T($"Studio kaufen ({G.MoneyShort(Publishing.StudioPrice(s))})", $"Buy the studio ({G.MoneyShort(Publishing.StudioPrice(s))})"), () => Result(Publishing.BuyStudio(id), Loc.T("Studio übernommen.", "Studio acquired.")), 320, 30,
                    can ? Loc.T($"Partnerpreis: {G.Pct(Publishing.StudioDiscount(), 0)} unter dem Firmenwert (besser mit gutem Ruf).", $"Partner price: {G.Pct(Publishing.StudioDiscount(), 0)} below company value (better with a good reputation).") : why);
                UiKit.SetInteractable(b, can);
            }
        }

        void Form(Transform p, PubCand c, gameScript g)
        {
            var t = _t;
            Publishing.CurrentAsk(c, g, out double askA, out double askR);
            UiKit.Header(p, Loc.T("Dein Angebot", "Your offer"), "iconAktien");
            UiKit.Para(p, Tbl.Gray(c.Kind == 2
                ? Loc.T($"Der Insolvenzverwalter verlangt etwa {G.MoneyShort(askA)} für die Vertriebsrechte. Kürzere Laufzeiten sind billiger.", $"The administrator asks about {G.MoneyShort(askA)} for the distribution rights. Shorter terms are cheaper.")
                : Loc.T($"Forderung des Studios: {G.MoneyShort(askA)} {(c.Kind == 1 ? "Entwicklungsbudget" : "Vorschuss")} und {G.Pct(askR, 0)} Beteiligung (als Garantie gerechnet).", $"The studio asks {G.MoneyShort(askA)} {(c.Kind == 1 ? "development budget" : "advance")} and {G.Pct(askR, 0)} royalties (as a guarantee).")), 13);

            if (c.Kind != 2)
            {
                DropRow(p, Loc.T("Modell", "Model"), new[] { Loc.T("Garantie (Beteiligung ab dem ersten Dollar)", "Guarantee (royalties from the first dollar)"), Loc.T("Vorschuss mit Verrechnung (Recoup)", "Recoupable advance") }, t.Model, v => { t.Model = v; Rebuild(); }, 230, 380);
                UiKit.Para(p, Tbl.Gray(t.Model == 1
                    ? Loc.T("Der Vorschuss wird mit der Beteiligung verrechnet: Das Studio bekommt erst etwas, wenn sein Anteil den Vorschuss übersteigt. Studios wollen dafür etwas mehr.", "The advance is recouped from the royalties: the studio only gets paid once its share exceeds the advance. Studios want a bit more for that.")
                    : Loc.T("Der Vorschuss ist verloren, die Beteiligung läuft ab dem ersten verkauften Stück – für Studios attraktiver.", "The advance is gone, royalties start with the first copy sold – more attractive for studios.")), 12);
            }
            double maxA = Math.Max(askA * 2.5, Math.Max(10000, t.Advance * 1.5));
            SliderRow(p, c.Kind == 1 ? Loc.T("Entwicklungsbudget", "Development budget") : c.Kind == 2 ? Loc.T("Preis für die Rechte", "Price for the rights") : Loc.T("Vorschuss", "Advance"),
                0, (float)maxA, (float)t.Advance, false, v => G.MoneyShort(v), v => t.Advance = Math.Round(v / 100) * 100, 230, 320);
            if (c.Kind != 2)
            {
                SliderRow(p, Loc.T("Beteiligung des Studios", "Studio royalties"), 0, 60, (float)Math.Round(t.Royalty * 100), true, v => $"{v:0} %", v => t.Royalty = v / 100.0, 230, 320);
                var er = UiKit.HBox(p, 30, 8);
                UiKit.Label(er, Loc.T("Staffel", "Escalator"), 14, 230);
                UiKit.Dropdown(er, new[] { Loc.T("keine", "none"), Loc.T("ab 50 % der Prognose", "from 50% of forecast"), Loc.T("ab 100 % der Prognose", "from 100% of forecast"), Loc.T("ab 150 % der Prognose", "from 150% of forecast"), Loc.T("ab 200 % der Prognose", "from 200% of forecast") }, t.EscPick, v => { t.EscPick = v; Rebuild(); }, 220);
                if (t.EscPick > 0)
                    UiKit.Dropdown(er, new[] { Loc.T("+5 Punkte", "+5 points"), Loc.T("+10 Punkte", "+10 points"), Loc.T("+15 Punkte", "+15 points") }, t.StepPick, v => { t.StepPick = v; Rebuild(); }, 140);
                if (t.EscPick > 0) UiKit.Para(p, Tbl.Gray(Loc.T($"Ab {G.Num(Publishing.EscUnits(c, g, t))} Stück bekommt das Studio {G.Pct(t.Royalty2, 0)}. Studios rechnen mit mehr Erfolg als du – die Staffel macht dein Angebot für sie wertvoller, als sie dich wahrscheinlich kostet.", $"From {G.Num(Publishing.EscUnits(c, g, t))} units the studio gets {G.Pct(t.Royalty2, 0)}. Studios expect more success than you – the escalator is worth more to them than it likely costs you.")), 12);
            }
            int ti = Array.IndexOf(PubTerms.Terms, t.TermYears); if (ti < 0) ti = 1;
            var termNames = PubTerms.Terms.Select(y => y == 0 ? Loc.T("unbefristet", "unlimited") : Loc.T($"{y} Jahre", $"{y} years")).ToList();
            DropRow(p, Loc.T("Laufzeit der Rechte", "Term of the rights"), termNames, ti, v => { t.TermYears = PubTerms.Terms[v]; Rebuild(); }, 230, 220);
            if (t.Brand) UiKit.Para(p, Tbl.Gray(Loc.T("Mit der Marke gehören dir die Rechte unbefristet.", "With the brand the rights are yours without time limit.")), 12);
            if (c.Kind != 2)
                UiKit.Toggle(p, Loc.T("Option auf das nächste Spiel des Studios (Erstzugriff, auch Nachfolger)", "Option on the studio's next game (first look, sequels too)"), t.Option, v => { t.Option = v; Rebuild(); }, 620, 26);
            if (Publishing.BrandPossible(c, g))
                UiKit.Toggle(p, Loc.T($"Marke mitkaufen ({G.MoneyShort(Publishing.BrandPrice(c, g))}) – Nachfolger, Remaster und Ports gehören dir", $"Buy the brand ({G.MoneyShort(Publishing.BrandPrice(c, g))}) – sequels, remasters and ports are yours"), t.Brand, v => { t.Brand = v; Rebuild(); }, 620, 26);
            if (Publishing.Restricted(c, g))
                UiKit.Toggle(p, Loc.T("Box und Digital selbst wählen (das Studio bietet nur einen Vertriebsweg an)", "Choose boxed and digital yourself (the studio only offers one channel)"), t.AllRights, v => { t.AllRights = v; Rebuild(); }, 620, 26);
            double mref = Publishing.MarketingRef(c, g);
            SliderRow(p, Loc.T("Marketing-Zusage", "Marketing commitment"), 0, 25, (float)Math.Round(t.Marketing / mref * 100), true,
                v => G.MoneyShort(mref * v / 100) + Tbl.Gray($" ({v:0} % " + Loc.T("der Umsatzprognose", "of revenue forecast") + ")"), v => t.Marketing = Math.Round(mref * v / 100 / 100) * 100, 230, 320);
            if (c.Kind == 1)
            {
                UiKit.Header(p, Loc.T("Entwicklung mitgestalten", "Shape the development"), "iconKonsolenEntwicklung");
                double bud = Math.Max(1, t.Advance);
                SliderRow(p, Loc.T("Zusatzbudget (Qualität)", "Extra budget (quality)"), 0, 60, (float)Math.Round(t.ExtraBudget / bud * 100), true,
                    v => G.MoneyShort(bud * v / 100) + Tbl.Gray($" (+{v:0} %)"), v => t.ExtraBudget = Math.Round(bud * v / 100 / 100) * 100, 230, 320);
                SliderRow(p, Loc.T("Zusatzzeit (Politur)", "Extra time (polish)"), 0, 24, t.ExtraWeeks, true, v => Loc.T($"+{v:0} Wochen", $"+{v:0} weeks"), v => t.ExtraWeeks = (int)v, 230, 320);
                if (Fairs.On)
                {
                    var e = Fairs.NextShowcase(out int w);
                    string sname = e != null ? Loc.T($"{e.Name} ({G.MonthYear(w)}, ≈ {G.MoneyShort(Fairs.ShowcaseCost(g))})", $"{e.Name} ({G.MonthYear(w)}, ≈ {G.MoneyShort(Fairs.ShowcaseCost(g))})") : Loc.T("Pressemeldung", "press release");
                    UiKit.Toggle(p, Loc.T("Weltpremiere: ", "World premiere: ") + sname, t.Showcase, v => { t.Showcase = v; Rebuild(); }, 620, 26);
                }
                UiKit.Para(p, Tbl.Gray(Loc.T("Das Budget zahlst du in drei Raten: 30 % bei Unterschrift, 35 % zur Alpha, den Rest zur Fertigstellung. Zusatzbudget und Zusatzzeit heben die Wertung und senken die Fehler.", "You pay the budget in three instalments: 30% on signing, 35% at alpha, the rest on completion. Extra budget and time raise the rating and cut bugs.")), 12);
            }
            if (c.Kind != 2)
            {
                var targets = Publishing.PortTargets(g).OrderByDescending(x => { try { return x.GetMarktanteil(); } catch { return 0f; } }).Take(10).ToList();
                if (targets.Count > 0)
                {
                    UiKit.Header(p, Loc.T($"Ports beim Studio bestellen (+{Publishing.PortWeeks(g)} Wochen)", $"Order ports from the studio (+{Publishing.PortWeeks(g)} weeks)"), "iconPlatforms");
                    for (int i = 0; i < targets.Count; i += 2)
                    {
                        var fr = UiKit.HBox(p, 26, 10);
                        for (int j = i; j < Math.Min(i + 2, targets.Count); j++)
                        {
                            var pl = targets[j]; int pid = pl.myID;
                            bool on = t.Ports.Contains(pid);
                            UiKit.Toggle(fr, pl.GetName() + Tbl.Gray($"  {G.MoneyShort(Publishing.PortCost(g, pl))} · {G.Num(pl.GetAktiveNutzer())}"), on, v =>
                            {
                                if (v && !t.Ports.Contains(pid)) { if (Publishing.PortRoom(g, t.Ports.Count + 1)) t.Ports.Add(pid); else Notify(Loc.T("Keine freien Plattformplätze mehr.", "No free platform slots left.")); }
                                else if (!v) t.Ports.Remove(pid);
                                Rebuild();
                            }, 330, 24);
                        }
                    }
                }
            }

            var br = UiKit.HBox(p, 34, 8);
            UiKit.Button(br, Loc.T("Forderung übernehmen", "Match the ask"), () => { Publishing.MatchAsk(c, g, t); Rebuild(); }, 200, 30, Loc.T("Setzt den Vorschuss so, dass das Studio zu diesen Bedingungen zustimmt.", "Sets the advance so that the studio agrees to these terms."));
            UiKit.Button(br, Loc.T("Rechnung aktualisieren", "Update calculation"), () => Rebuild(), 200, 30);
            if (!c.Appraised)
                UiKit.Button(br, Loc.T($"Gutachten ({G.MoneyShort(Publishing.AppraisalCost(c, g))})", $"Appraisal ({G.MoneyShort(Publishing.AppraisalCost(c, g))})"), () => Result(Publishing.Appraise(c), Loc.T("Gutachten liegt vor.", "Appraisal done.")), 200, 30,
                    Loc.T("Ein unabhängiger Testlauf: genaue Wertung, Fehlerstand und Marktrisiko (Hit/Flop).", "An independent test run: exact rating, bug level and market risk (hit/flop)."));

            // Einschätzung des Studios
            UiKit.Header(p, Loc.T("Einschätzung", "Assessment"), "iconInfo");
            int ch = Publishing.Chance(c, g, t);
            string cs = ch == 2 ? Tbl.Green(Loc.T("sehr wahrscheinlich angenommen", "very likely accepted")) : ch == 1 ? Tbl.Green(Loc.T("wahrscheinlich angenommen", "likely accepted"))
                      : ch == 0 ? "<color=#A46000>" + Loc.T("knapp – könnte abgelehnt werden", "close – might be rejected") + "</color>" : Tbl.Red(Loc.T("zu niedrig", "too low"));
            UiKit.KV(p, Loc.T("Studio", "Studio"), cs, 230);
            var mr = UiKit.HBox(p, 22, 8);
            UiKit.Label(mr, Loc.T("Stimmung", "Mood"), 14, 230);
            double mood = Publishing.Mood(c, g);
            UiKit.Bar(mr, (float)(mood / 100), UiKit.ValueColor(mood / 100), $"{mood:0}", 200, 16);
            if (!string.IsNullOrEmpty(c.LastAnswer)) UiKit.Para(p, "<color=#7A2E00>" + c.LastAnswer + "</color>", 13);

            var o = Publishing.Evaluate(c, g, t);
            UiKit.KV(p, Loc.T("Fällig bei Unterschrift", "Due on signing"), "<b>" + G.MoneyShort(o.Upfront) + "</b>" + (G.CanSpend(o.Upfront) ? "" : Tbl.Red(Loc.T("  (zu wenig Geld)", "  (not enough money)"))), 230);
            UiKit.KV(p, Loc.T("Umsatz (Prognose)", "Revenue (forecast)"), $"{G.MoneyShort(o.RevLo)} – <b>{G.MoneyShort(o.Rev)}</b> – {G.MoneyShort(o.RevHi)}", 230);
            if (c.Kind != 2) UiKit.KV(p, Loc.T("Beteiligung an das Studio", "Royalties to the studio"), G.MoneyShort(o.Roy) + (t.Model == 1 ? Tbl.Gray(Loc.T(" (nach Verrechnung)", " (after recoup)")) : ""), 230);
            UiKit.KV(p, Loc.T("Marketing · Ports · Marke", "Marketing · ports · brand"), $"{G.MoneyShort(o.Mkt)} · {G.MoneyShort(o.Ports)} · {G.MoneyShort(o.Brand)}", 230);
            UiKit.KV(p, Loc.T("Herstellung (Box, geschätzt)", "Manufacturing (boxed, est.)"), G.MoneyShort(o.Prod), 230);
            UiKit.KV(p, Loc.T("Dein Ergebnis", "Your result"), G.Colored(G.MoneyShort(o.ProfitLo), o.ProfitLo) + " – <b>" + G.Colored(G.MoneyShort(o.Profit), o.Profit) + "</b> – " + G.Colored(G.MoneyShort(o.ProfitHi), o.ProfitHi), 230, 15);
            UiKit.KV(p, Loc.T("Gewinnschwelle", "Break-even"), o.BreakEven < 0 ? Tbl.Red(Loc.T("nicht erreichbar", "not reachable")) : G.Num(o.BreakEven) + Loc.T(" Stück", " units") + (c.Kind != 2 && o.Units > 0 ? Tbl.Gray($" ({o.BreakEven / o.Units * 100:0} % " + Loc.T("der Prognose", "of forecast") + ")") : ""), 230);
            if (o.PortWeeks > 0) UiKit.Para(p, Tbl.Gray(Loc.T($"Die Ports verschieben die Veröffentlichung um etwa {o.PortWeeks} Wochen.", $"The ports delay the release by about {o.PortWeeks} weeks.")), 12);

            var sb = UiKit.Button(p, c.Kind == 2 ? Loc.T("Rechte kaufen", "Buy the rights") : Loc.T("Angebot senden", "Send offer"), () =>
            {
                string e = Publishing.Offer(c, t, out bool acc);
                if (acc) { _sel = -1; _termsFor = -1; Tab = 2; SetPref("tab", 2); Result(null, Loc.T("Vertrag unterschrieben!", "Contract signed!")); }
                else Result(e);
            }, 300, 36);
            UiKit.SetInteractable(sb, Publishing.Researched);
        }

        // ================================================================== Meine Deals
        void Deals(RectTransform body)
        {
            var pp = P;
            UiKit.Scroll(body, out var c, 3);
            var work = pp.Deals.Where(d => d.Status == 0).ToList();
            var ready = pp.Deals.Where(d => d.Status == 1).ToList();
            var live = pp.Deals.Where(d => d.Status == 2).OrderByDescending(d => d.ReleaseWeek).ToList();
            var ended = pp.Deals.Where(d => d.Status >= 3).OrderByDescending(d => d.EndedWeek).Take(12).ToList();
            if (pp.Deals.Count == 0) { UiKit.NoEntry(c, Loc.T("Noch keine Verträge. Such dir in der Börse ein Spiel aus.", "No contracts yet. Pick a game in the exchange.")); return; }

            if (work.Count > 0) UiKit.Header(c, Loc.T($"In Arbeit ({work.Count})", $"In progress ({work.Count})"), "iconKonsolenEntwicklung");
            foreach (var d in work)
            {
                var g = G.Game(d.GameId); if (!g) continue;
                var dd = d;
                var row = UiKit.Row(c, 44);
                UiKit.Label(row, "<b>" + d.Title + "</b>\n" + Tbl.Gray(d.DevName + " · " + Publishing.KindName(d.Kind)), 13, 300);
                if (d.Kind == 1)
                {
                    int total = Math.Max(1, d.DueWeek - d.SignWeek);
                    float pct = Mathf.Clamp01((G.Now - d.SignWeek) / (float)total);
                    UiKit.Bar(row, pct, new Color(0.3f, 0.6f, 0.95f), Loc.T($"fertig in {Math.Max(0, d.DueWeek - G.Now)} Wo.", $"done in {Math.Max(0, d.DueWeek - G.Now)} wk"), 170, 18);
                    UiKit.Label(row, Loc.T($"Bezahlt {G.MoneyShort(d.Paid)} von {G.MoneyShort(d.DevBudget + d.ExtraBudget)}", $"Paid {G.MoneyShort(d.Paid)} of {G.MoneyShort(d.DevBudget + d.ExtraBudget)}") + "\n" + Tbl.Gray(Loc.T($"≈ {Publishing.EstReview(g) + d.QualityBonus:0} % erwartet", $"≈ {Publishing.EstReview(g) + d.QualityBonus:0}% expected")), 12, 220);
                    bool ann = Fairs.IsAnnounced(g);
                    string annText = ann ? Loc.T("angekündigt", "announced") : d.ShowcaseWeek >= 0 ? Loc.T($"Premiere: {d.ShowcaseName}", $"premiere: {d.ShowcaseName}") : Loc.T("nicht angekündigt", "not announced");
                    UiKit.Label(row, Tbl.Gray(annText), 12, 150);
                    if (!ann && d.ShowcaseWeek < 0)
                    {
                        UiKit.Button(row, Loc.T("Presse", "Press"), () => Result(Publishing.AnnouncePress(dd), Loc.T("Angekündigt.", "Announced.")), 80, 28, Loc.T($"Ankündigung per Pressemeldung ({G.MoneyShort(Fairs.PressCost(g))})", $"Announce by press release ({G.MoneyShort(Fairs.PressCost(g))})"));
                        if (Fairs.On) UiKit.Button(row, Loc.T("Premiere", "Premiere"), () => Result(Publishing.BookShowcase(dd), Loc.T("Für die nächste Show angemeldet.", "Booked for the next show.")), 90, 28, Loc.T("Weltpremiere bei der nächsten großen Show", "World premiere at the next big show"));
                    }
                    UiKit.Button(row, Loc.T("Abbrechen", "Cancel"), () => Result(Publishing.Cancel(dd), Loc.T("Pitch abgebrochen.", "Pitch cancelled.")), 100, 28, Loc.T($"Ausfallhonorar {G.MoneyShort(Publishing.KillFee(d))}, Ruf −4", $"Kill fee {G.MoneyShort(Publishing.KillFee(d))}, reputation −4"));
                }
                else
                {
                    UiKit.Label(row, Loc.T("Ports: ", "Ports: ") + string.Join(", ", d.PortsPending.Select(id => ExtraPlatforms.P(id) ? ExtraPlatforms.P(id).GetName() : "?")) + "\n" + Tbl.Gray(Loc.T($"fertig in {Math.Max(0, d.PortDue - G.Now)} Wochen", $"done in {Math.Max(0, d.PortDue - G.Now)} weeks")), 12, -1);
                }
            }
            if (ready.Count > 0) UiKit.Header(c, Loc.T($"Bereit zur Veröffentlichung ({ready.Count})", $"Ready to publish ({ready.Count})"), "iconGames");
            foreach (var d in ready)
            {
                var dd = d;
                var row = UiKit.Row(c, 40);
                UiKit.Label(row, "<b>" + d.Title + "</b>\n" + Tbl.Gray(d.DevName + " · " + Publishing.ModelText(d)), 13, 600);
                UiKit.Button(row, Loc.T("Veröffentlichen", "Publish"), () => Result(Publishing.Publish(dd)), 160, 30);
            }
            if (live.Count > 0) UiKit.Header(c, Loc.T($"Veröffentlicht ({live.Count})", $"Published ({live.Count})"), "iconKonsoleSells");
            foreach (var d in live)
            {
                var g = G.Game(d.GameId); if (!g) continue;
                var dd = d;
                var row = UiKit.Row(c, 48);
                UiKit.Label(row, "<b>" + d.Title + "</b>\n" + Tbl.Gray(d.DevName + " · " + Publishing.StatusName(d)), 13, 260);
                UiKit.Label(row, (d.ReleaseWeek >= 0 ? G.MonthYear(d.ReleaseWeek) : "–") + "\n" + Tbl.Gray(d.Review > 0 ? $"{d.Review} %" : "–"), 12, 90);
                var sh = Publishing.SheetOf(d);
                UiKit.Label(row, G.Num(sh.Units) + Loc.T(" Stück", " units") + "\n" + Tbl.Gray(Loc.T("Umsatz ", "revenue ") + G.MoneyShort(sh.Rev)), 12, 140);
                string roy = d.Kind == 2 ? Loc.T("Rechte gekauft", "rights bought")
                    : d.Model == 1 ? Loc.T($"Recoup {Publishing.Recoup(d) * 100:0} %", $"recoup {Publishing.Recoup(d) * 100:0}%") + "\n" + Tbl.Gray(Loc.T("an Studio ", "to studio ") + G.MoneyShort(d.RoyaltyPaid))
                    : Loc.T("an Studio ", "to studio ") + G.MoneyShort(sh.Roy);
                UiKit.Label(row, roy, 12, 140);
                UiKit.Label(row, (d.EndWeek >= 0 ? Loc.T("Rechte bis ", "rights until ") + G.MonthYear(d.EndWeek) : Loc.T("unbefristet", "unlimited")) + (d.Brand ? "\n" + Tbl.Green(Loc.T("Marke gehört dir", "brand is yours")) : ""), 12, 150);
                if (d.PortsPending.Count > 0) UiKit.Label(row, Tbl.Gray(Loc.T($"Ports in {Math.Max(0, d.PortDue - G.Now)} Wo.", $"ports in {Math.Max(0, d.PortDue - G.Now)} wk")), 12, 100);
                else if (d.Kind != 2 && g.isOnMarket)
                {
                    var targets = Publishing.PortTargets(g, d).OrderByDescending(x => { try { return x.GetMarktanteil(); } catch { return 0f; } }).Take(12).ToList();
                    if (targets.Count > 0)
                    {
                        if (!_portPick.TryGetValue(d.Id, out int pi) || pi >= targets.Count) pi = 0;
                        UiKit.Dropdown(row, targets.Select(x => x.GetName() + " " + G.MoneyShort(Publishing.PortCost(g, x))).ToList(), pi, v => _portPick[dd.Id] = v, 170, 28);
                        var tl = targets;
                        UiKit.Button(row, Loc.T("Port", "Port"), () => { int k = _portPick.TryGetValue(dd.Id, out int x) && x < tl.Count ? x : 0; Result(Publishing.OrderPort(dd, tl[k].myID), Loc.T("Port bestellt.", "Port ordered.")); }, 60, 28);
                    }
                }
                if (d.EndWeek >= 0 && d.EndWeek - G.Now <= 48)
                    UiKit.Button(row, Loc.T("Verlängern", "Renew"), () => Result(Publishing.RenewNow(dd), Loc.T("Verlängert.", "Renewed.")), 100, 28, Loc.T($"Weitere {d.TermYears} Jahre für {G.MoneyShort(Publishing.RenewCost(d))}", $"Another {d.TermYears} years for {G.MoneyShort(Publishing.RenewCost(d))}"));
                if (d.Kind != 2 && Publishing.CanBuyStudio(d.DevId, out _))
                {
                    var s = G.Pub(d.DevId);
                    UiKit.Button(row, Loc.T("Studio kaufen", "Buy studio"), () => Result(Publishing.BuyStudio(dd.DevId), Loc.T("Studio übernommen.", "Studio acquired.")), 120, 28, s ? G.MoneyShort(Publishing.StudioPrice(s)) : null);
                }
                if (g.publisherID == G.PlayerId) UiKit.Button(row, Loc.T("Details", "Details"), () => Windows.GameInfo.Show(dd.GameId), 80, 28);
            }
            if (ended.Count > 0) UiKit.Header(c, Loc.T("Beendet", "Ended"), "iconInfo");
            foreach (var d in ended)
            {
                var row = UiKit.Row(c, 30);
                var sh = Publishing.SheetOf(d);
                UiKit.Label(row, "<b>" + d.Title + "</b>" + Tbl.Gray(" · " + d.DevName + " · " + Publishing.StatusName(d) + (d.EndedWeek >= 0 ? " " + G.MonthYear(d.EndedWeek) : "")), 13, 640);
                UiKit.Label(row, Loc.T("Ergebnis ", "Result ") + G.Colored(G.MoneyShort(sh.Result), sh.Result), 13, -1);
            }
        }

        // ================================================================== Bilanz je Deal
        void Results(RectTransform body)
        {
            var list = P.Deals.Where(d => d.Status != 4 || d.Paid > 0).Select(d => new KeyValuePair<PubContract, Publishing.Sheet>(d, Publishing.SheetOf(d))).ToList();
            if (list.Count == 0) { UiKit.NoEntry(body, Loc.T("Noch keine Verträge.", "No contracts yet.")); return; }
            double rev = list.Sum(x => x.Value.Rev), res = list.Sum(x => x.Value.Result);
            var kpi = UiKit.HBox(body, 28, 18);
            UiKit.Label(kpi, Loc.T($"{list.Count} Verträge", $"{list.Count} contracts"), 14, 140);
            UiKit.Label(kpi, Loc.T("Umsatz gesamt: ", "Total revenue: ") + "<b>" + G.MoneyShort(rev) + "</b>", 14, 260);
            UiKit.Label(kpi, Loc.T("Ergebnis gesamt: ", "Total result: ") + "<b>" + G.Colored(G.MoneyShort(res), res) + "</b>", 14, 260);
            int key = SortKey("pubres", 9, out bool desc);
            switch (key)
            {
                case 1: list = Order(list, x => x.Key.Title, desc).ToList(); break;
                case 2: list = Order(list, x => x.Key.DevName, desc).ToList(); break;
                case 3: list = Order(list, x => x.Value.Advance, desc).ToList(); break;
                case 4: list = Order(list, x => x.Value.Roy, desc).ToList(); break;
                case 5: list = Order(list, x => x.Value.Mkt + x.Value.Ports + x.Value.Brand + x.Value.Other, desc).ToList(); break;
                case 6: list = Order(list, x => x.Value.Prod, desc).ToList(); break;
                case 7: list = Order(list, x => x.Value.Rev, desc).ToList(); break;
                case 8: list = Order(list, x => x.Value.Roi, desc).ToList(); break;
                default: list = Order(list, x => x.Value.Result, desc).ToList(); break;
            }
            var h = UiKit.HBox(body, 24, 6, TextAnchor.MiddleLeft, 8);
            SortHead(h, Loc.T("Spiel", "Game"), 250, "pubres", 1);
            SortHead(h, Loc.T("Studio", "Studio"), 170, "pubres", 2);
            SortHead(h, Loc.T("Vorschuss", "Advance"), 105, "pubres", 3, TextAnchor.MiddleRight);
            SortHead(h, Loc.T("Beteiligung", "Royalties"), 105, "pubres", 4, TextAnchor.MiddleRight);
            SortHead(h, Loc.T("Mkt/Ports/Marke", "Mkt/ports/brand"), 125, "pubres", 5, TextAnchor.MiddleRight);
            SortHead(h, Loc.T("Herstellung", "Manufacturing"), 105, "pubres", 6, TextAnchor.MiddleRight);
            SortHead(h, Loc.T("Umsatz", "Revenue"), 110, "pubres", 7, TextAnchor.MiddleRight);
            SortHead(h, "ROI", 70, "pubres", 8, TextAnchor.MiddleRight);
            SortHead(h, Loc.T("Ergebnis", "Result"), 120, "pubres", 9, TextAnchor.MiddleRight);
            UiKit.Scroll(body, out var c, 2);
            foreach (var x in list)
            {
                var d = x.Key; var s = x.Value;
                var dd = d;
                var row = UiKit.Row(c, 34, d.Status <= 2 ? () => { var g = G.Game(dd.GameId); if (g && g.publisherID == G.PlayerId) Windows.GameInfo.Show(dd.GameId); } : (Action)null);
                UiKit.Label(row, "<b>" + d.Title + "</b>\n" + Tbl.Gray(Publishing.KindName(d.Kind) + " · " + Publishing.StatusName(d)), 12, 250);
                UiKit.Label(row, d.DevName, 12, 170);
                UiKit.Label(row, G.MoneyShort(s.Advance), 12, 105, TextAnchor.MiddleRight);
                UiKit.Label(row, G.MoneyShort(s.Roy), 12, 105, TextAnchor.MiddleRight);
                UiKit.Label(row, G.MoneyShort(s.Mkt + s.Ports + s.Brand + s.Other), 12, 125, TextAnchor.MiddleRight);
                UiKit.Label(row, G.MoneyShort(s.Prod), 12, 105, TextAnchor.MiddleRight);
                UiKit.Label(row, G.MoneyShort(s.Rev), 12, 110, TextAnchor.MiddleRight);
                UiKit.Label(row, G.Colored($"{s.Roi * 100:0} %", s.Roi), 12, 70, TextAnchor.MiddleRight);
                UiKit.Label(row, "<b>" + G.Colored(G.MoneyShort(s.Result), s.Result) + "</b>", 13, 120, TextAnchor.MiddleRight);
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Umsatz vor Store-Gebühren. Marketing enthält Zusagen, Ankündigungen und eigene Kampagnen für das Spiel; Herstellung die Box-Fertigung (Presswerk oder eigener Produktionsraum). Neuauflagen zählen nur den Umsatz seit dem Kauf.",
                "Revenue before store fees. Marketing includes commitments, announcements and your own campaigns for the game; manufacturing is box production (pressing plant or own production room). Re-releases only count revenue since the purchase.")), 12);
        }

        // ================================================================== Fertigung
        void Manufacturing(RectTransform body)
        {
            var pp = P;
            if (!Cfg.ExtPress.Value) { UiKit.NoEntry(body, Loc.T("Die externe Fertigung ist für diesen Spielstand ausgeschaltet (Features).", "External manufacturing is switched off for this save (features).")); return; }
            var kpi = UiKit.HBox(body, 28, 18);
            UiKit.Label(kpi, Loc.T($"{G.Year}: <b>{G.Num(pp.PressUnitsYear)}</b> Stück für <b>{G.MoneyShort(pp.PressCostYear)}</b>", $"{G.Year}: <b>{G.Num(pp.PressUnitsYear)}</b> units for <b>{G.MoneyShort(pp.PressCostYear)}</b>"), 14, 360);
            UiKit.Label(kpi, Tbl.Gray(Loc.T($"Vorjahr: {G.Num(pp.PressUnitsLastYear)} Stück, {G.MoneyShort(pp.PressCostLastYear)}", $"Last year: {G.Num(pp.PressUnitsLastYear)} units, {G.MoneyShort(pp.PressCostLastYear)}")), 13, 340);
            UiKit.Label(kpi, Tbl.Gray(Press.EraText(G.YearF)), 13, -1);
            var sr = UiKit.HBox(body, 30, 10);
            UiKit.Toggle(sr, Loc.T("Deluxe- und Collector's-Editionen mitfertigen", "Also make deluxe and collector's editions"), pp.PressEditions, v => { pp.PressEditions = v; Rebuild(); }, 400, 26);
            UiKit.Label(sr, Loc.T("Vorrat", "Stock cover"), 14, 70);
            UiKit.Dropdown(sr, Enumerable.Range(1, 6).Select(w => Loc.T($"{w} Woche(n)", $"{w} week(s)")).ToList(), Math.Max(0, Math.Min(5, pp.PressCover - 1)), v => { pp.PressCover = v + 1; Rebuild(); }, 140);
            UiKit.Para(body, Tbl.Gray(Loc.T("Das Presswerk füllt nach jedem Wochenverkauf den Bestand deiner Box-Spiele auf: Vorbestellungen plus die Nachfrage der nächsten Wochen. Du brauchst dafür weder Produktionsraum noch Lager. Ein eigener Produktionsraum darf weiterlaufen – das Presswerk liefert nur, was fehlt. Kosten: Herstellkosten des Spiels je Stück plus Aufschlag, gebucht unter Produktionskosten.",
                "After every weekly sale the pressing plant tops up the stock of your boxed games: pre-orders plus the demand of the next weeks. You need neither a production room nor a warehouse. An own production room may keep running – the plant only delivers what is missing. Cost: the game's unit manufacturing cost plus a surcharge, booked under production costs.")), 12);
            var games = Press.Games().OrderByDescending(g => g.sellsPerWeek != null && g.sellsPerWeek.Length > 0 ? g.sellsPerWeek[0] : 0).ToList();
            var h = UiKit.HBox(body, 22, 6, TextAnchor.MiddleLeft, 8);
            string[] heads = { Loc.T("Spiel", "Game"), Loc.T("Bestand Std/Deluxe/Coll.", "Stock std/deluxe/coll."), Loc.T("Vorbestellt", "Pre-orders"), Loc.T("Verkauft (Woche)", "Sold (week)"), Loc.T("Letzte Lieferung", "Last delivery"), Loc.T("Gesamt", "Total"), Loc.T("Presswerk", "Plant") };
            float[] widths = { 300, 210, 100, 130, 170, 150, 100 };
            for (int i = 0; i < heads.Length; i++) UiKit.Label(h, Tbl.Gray(heads[i]), 12, widths[i]);
            UiKit.Scroll(body, out var c, 2);
            if (games.Count == 0) UiKit.NoEntry(c, Loc.T("Kein eigenes Box-Spiel im Handel.", "No own boxed game on sale."));
            foreach (var g in games)
            {
                var gg = g;
                var info = Press.Info(g);
                var row = UiKit.Row(c, 34);
                UiKit.Label(row, "<b>" + g.GetNameSimple() + "</b>" + (g.releaseDate > 0 ? Tbl.Gray(Loc.T($" · erscheint in {g.releaseDate} Wo.", $" · out in {g.releaseDate} wk")) : ""), 13, 300);
                UiKit.Label(row, $"{G.Num(g.lagerbestand[0])} / {G.Num(g.lagerbestand[1])} / {G.Num(g.lagerbestand[2])}", 12, 210);
                UiKit.Label(row, G.Num(g.vorbestellungen), 12, 100);
                UiKit.Label(row, G.Num(info.WeekStd + info.WeekDeluxe + info.WeekColl) + Tbl.Gray(Loc.T(" Box", " boxed")), 12, 130);
                UiKit.Label(row, info.LastWeek >= 0 ? G.Num(info.LastUnits) + Tbl.Gray(" · " + G.MoneyShort(info.LastCost)) : "–", 12, 170);
                UiKit.Label(row, G.Num(info.Units) + Tbl.Gray(" · " + G.MoneyShort(info.Cost)), 12, 150);
                UiKit.Toggle(row, Loc.T("aktiv", "on"), Press.Enabled(g), v => { Press.SetEnabled(gg, v); Rebuild(); }, 100, 24);
            }
        }

        // ================================================================== Ruf & Label
        void Reputation(RectTransform body)
        {
            var pp = P;
            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 640, 0);
            var right = UiKit.ScrollCol(cols, -1, 1);

            UiKit.Header(left, Loc.T("Ruf als Publisher", "Reputation as publisher"), "iconAktien");
            var rr = UiKit.HBox(left, 26, 8);
            UiKit.Bar(rr, (float)(pp.Rep / 100), UiKit.ValueColor(pp.Rep / 100), $"{pp.Rep:0} / 100", 260, 20);
            UiKit.Label(rr, "<b>" + Publishing.RepName(pp.Rep) + "</b>", 14, -1);
            UiKit.Para(left, Loc.T(
                "Studios reden miteinander. Faire Verträge, pünktliche Beteiligungen, eingehaltene Marketing-Zusagen und erfolgreiche Spiele heben deinen Ruf; geplatzte Verhandlungen, abgebrochene Pitches und Flops senken ihn.\n\n" +
                $"<b>Wirkung jetzt:</b>\n• Studios verlangen {(Publishing.RepMult() - 1) * 100:+0;-0} % gegenüber einem durchschnittlichen Publisher\n" +
                (pp.Rep >= 60 ? "• Erstzugriff: Neue Angebote siehst du einige Wochen, bevor Mitbieter auftauchen\n" : "• Ab Ruf 60: Erstzugriff auf neue Angebote\n") +
                (pp.Rep >= 70 ? "• +2 Angebote pro Jahr" + (pp.Rep >= 85 ? ", ab 85 nochmals +2\n" : " (ab 85: +4)\n") : "• Ab Ruf 70: mehr Angebote pro Jahr\n") +
                $"• Kaufpreis für Partnerstudios: {G.Pct(Publishing.StudioDiscount(), 0)} unter Firmenwert",
                "Studios talk to each other. Fair contracts, timely royalties, kept marketing commitments and successful games raise your reputation; failed negotiations, cancelled pitches and flops lower it.\n\n" +
                $"<b>Effect now:</b>\n• Studios ask {(Publishing.RepMult() - 1) * 100:+0;-0}% compared to an average publisher\n" +
                (pp.Rep >= 60 ? "• First look: you see new offers a few weeks before rival bidders show up\n" : "• From reputation 60: first look at new offers\n") +
                (pp.Rep >= 70 ? "• +2 offers per year" + (pp.Rep >= 85 ? ", from 85 another +2\n" : " (from 85: +4)\n") : "• From reputation 70: more offers per year\n") +
                $"• Price for partner studios: {G.Pct(Publishing.StudioDiscount(), 0)} below company value"), 13);
            UiKit.Header(left, Loc.T("Verlauf", "History"), "iconInfo");
            if (pp.RepLog.Count == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Noch keine Ereignisse.", "No events yet.")), 13);
            foreach (var l in Enumerable.Reverse(pp.RepLog).Take(20)) UiKit.Label(left, Tbl.Gray(l), 12);

            UiKit.Header(right, Loc.T("Angebote pro Jahr", "Offers per year"), "iconGames");
            SliderRow(right, Loc.T("Höchstens", "At most"), 1, 30, pp.OffersCap, true, v => Loc.T($"{v:0} pro Jahr", $"{v:0} per year"), v => pp.OffersCap = (int)v, 160, 260);
            UiKit.Para(right, Tbl.Gray(Loc.T($"Fertige Angebote reiner Entwicklerstudios: dieses Jahr {pp.CapCount} von {Publishing.OffersCapNow()} (mit Ruf- und Label-Bonus). Das Spiel selbst erlaubt nur Studiostufe ÷ 2 + 1. Pitches und Neuauflagen zählen nicht mit.",
                $"Finished offers by pure development studios: {pp.CapCount} of {Publishing.OffersCapNow()} this year (incl. reputation and label bonus). The game itself only allows studio level ÷ 2 + 1. Pitches and re-releases don't count.")), 12);

            UiKit.Header(right, Loc.T("Eigenes Indie-Label", "Own indie label"), "iconTochterfirma");
            if (!string.IsNullOrEmpty(pp.Label))
            {
                UiKit.KV(right, "Label", "<b>" + pp.Label + "</b>" + Tbl.Gray(Loc.T(" seit ", " since ") + G.MonthYear(pp.LabelWeek)), 160);
                UiKit.Para(right, Tbl.Gray(Loc.T("Das Label zieht kleinere Studios an: +3 Angebote pro Jahr, Studios mit Spielen bis Größe A verlangen 7 % weniger, und deren Spiele starten mit etwas mehr Hype. Neuigkeiten erscheinen unter dem Namen des Labels.",
                    "The label attracts smaller studios: +3 offers per year, studios with games up to size A ask 7% less, and their games launch with a bit more hype. News appear under the label's name.")), 12);
            }
            else
            {
                bool can = Publishing.CanFoundLabel(out string why);
                UiKit.Para(right, Tbl.Gray(Loc.T("Ein eigenes Label (wie Devolver oder Annapurna) für kleinere Spiele: +3 Angebote pro Jahr, kleine Studios kommen dir entgegen, ihre Spiele starten mit mehr Hype. Voraussetzung: Ruf 60 und zwei veröffentlichte Deals.",
                    "An own label (like Devolver or Annapurna) for smaller games: +3 offers per year, small studios meet you halfway, their games launch with more hype. Requires reputation 60 and two published deals.")), 12);
                if (!can) UiKit.Para(right, "<color=#A46000>" + why + "</color>", 13);
                var lr = UiKit.HBox(right, 32, 8);
                UiKit.Input(lr, _labelName, v => _labelName = v, 260, 30, Loc.T("Name des Labels", "Label name"));
                var b = UiKit.Button(lr, Loc.T($"Gründen ({G.MoneyShort(Publishing.LabelCost())})", $"Found ({G.MoneyShort(Publishing.LabelCost())})"), () => Result(Publishing.FoundLabel(_labelName), Loc.T("Label gegründet!", "Label founded!")), 220, 30);
                UiKit.SetInteractable(b, can);
            }
        }
    }
}
