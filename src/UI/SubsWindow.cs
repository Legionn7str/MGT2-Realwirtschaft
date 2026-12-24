using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Tochterfirmen: Übersicht, laufende Aufträge, Studioleitung, Historie.</summary>
    public class SubsWindow : ModWindow
    {
        int _sel = -1;
        bool _showCands;
        protected override string Title => Loc.T("Tochterfirmen – Aufträge", "Subsidiaries – orders");
        protected override string IconName => "iconTochterfirma";
        protected override Vector2 Size => new Vector2(1180, 800);

        public void Select(int pubId) { _sel = pubId; }

        protected override void Build(RectTransform body)
        {
            var subs = Subsidiaries.MySubs.OrderBy(p => p.GetName()).ToList();
            if (subs.Count == 0)
            {
                UiKit.NoEntry(body, Loc.T("Du besitzt noch keine Tochterfirmen. Kaufe Studios über „Publisher & Entwickler“ oder übernimm sie an der Börse.", "You don't own any subsidiaries yet. Buy studios via \"Publishers & Developers\" or take them over on the stock market."));
                return;
            }
            if (_sel < 0 || !subs.Any(p => p.myID == _sel)) _sel = subs[0].myID;
            var cols = UiKit.HBox(body, -1, 12);
            UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 4, 0, 360, 0);
            UiKit.Label(left, "<b>" + Loc.T($"{subs.Count} Tochterfirmen", $"{subs.Count} subsidiaries") + "</b>", 14);
            UiKit.Scroll(left, out var lc, 3);
            foreach (var p in subs)
            {
                var o = Subsidiaries.ActiveOrder(p.myID);
                string st = !Subsidiaries.IsControlled(p.myID) ? Loc.T("eigenständig", "autonomous")
                          : o != null ? Loc.T($"entwickelt ({o.Progress * 100:0} %)", $"developing ({o.Progress * 100:0}%)")
                          : Loc.T("<color=#A46000>wartet auf Auftrag</color>", "<color=#A46000>awaiting order</color>");
                int pid = p.myID;
                var row = UiKit.Row(lc, 44, () => { _sel = pid; _showCands = false; Rebuild(); }, pid == _sel);
                UiKit.Icon(row, p.GetLogo(), 36);
                var v = UiKit.VBox(row, 0);
                UiKit.Label(v, "<b>" + p.GetName() + "</b>  <color=#C08A00>" + new string('★', Mathf.Clamp(Mathf.RoundToInt(p.stars / 20f), 0, 5)) + "</color>", 14);
                UiKit.Label(v, st, 12);
            }
            var right = UiKit.VBox(cols, 4);
            UiKit.Scroll(right, out var rc, 5);
            var sel = G.Pub(_sel);
            if (sel) BuildDetail(rc, sel);
        }

        void BuildDetail(RectTransform rc, publisherScript p)
        {
            var sub = Subsidiaries.EnsureSub(p.myID);
            var c = Market.Get(p.myID);
            var ceo = Ceos.Of(c);
            var head = UiKit.HBox(rc, 54, 10);
            UiKit.Icon(head, p.GetLogo(), 50);
            var hv = UiKit.VBox(head, 0);
            UiKit.Label(hv, "<b>" + p.GetName() + "</b>  <color=#C08A00>" + new string('★', Mathf.Clamp(Mathf.RoundToInt(p.stars / 20f), 0, 5)) + "</color>  <size=12>(" + Loc.T("Studiostärke ", "studio strength ") + p.stars.ToString("0") + ")</size>", 17);
            long costs = 0; try { costs = p.GetVerwaltungskosten(); } catch { }
            UiKit.Label(hv, Loc.T($"Verwaltungskosten: {G.MoneyShort(costs)} / Monat · geliefert: {sub.Delivered} Spiele" + (sub.Delivered > 0 ? $" · Ø Wertung {sub.ReviewSum / Math.Max(1, sub.Delivered):0} %" : ""),
                                  $"Admin costs: {G.MoneyShort(costs)} / month · delivered: {sub.Delivered} games" + (sub.Delivered > 0 ? $" · avg rating {sub.ReviewSum / Math.Max(1, sub.Delivered):0}%" : "")), 13);
            var ctl = UiKit.HBox(rc, 28, 8);
            UiKit.Toggle(ctl, Loc.T("Volle Kontrolle: entwickelt nur auf Auftrag", "Full control: develops on order only"), sub.Controlled, v => { sub.Controlled = v; Rebuild(); }, 420);
            if (c != null && c.Listed) UiKit.Label(ctl, Loc.T($"börsennotiert · dein Anteil {G.Pct(c.Stake(G.PlayerId))}", $"listed · your stake {G.Pct(c.Stake(G.PlayerId))}"), 13);

            // Studioleitung
            var lr = UiKit.HBox(rc, 26, 8);
            UiKit.Label(lr, "<b>" + Loc.T("Studioleitung", "Studio head") + ":</b> " + (ceo != null ? ceo.Name + " (" + Ceos.Profile(ceo) + Loc.T($", V{ceo.Vision} M{ceo.Mgmt} F{ceo.Finance} C{ceo.Charisma})", $", V{ceo.Vision} M{ceo.Mgmt} F{ceo.Finance} C{ceo.Charisma})") : "–"), 14, -1);
            UiKit.Button(lr, _showCands ? Loc.T("Ausblenden", "Hide") : Loc.T("Leitung wechseln", "Replace head"), () => { _showCands = !_showCands; Rebuild(); }, 170, 26);
            if (_showCands && c != null)
            {
                foreach (var x in Ceos.Candidates(c))
                {
                    var r = UiKit.Row(rc, 34, null, false, Loc.T("Vision = Spielqualität · Management = weniger Bugs, präzisere Prognosen · Finanzen = mehr Qualität pro Dollar · Charisma = mehr Hype pro Marketing-Dollar", "Vision = game quality · Management = fewer bugs, sharper forecasts · Finance = more quality per dollar · Charisma = more hype per marketing dollar"));
                    UiKit.Label(r, "<b>" + x.Name + "</b> (" + x.Age + ")", 13, 220);
                    UiKit.Label(r, Ceos.Profile(x), 12, 140);
                    UiKit.Label(r, $"V{x.Vision} M{x.Mgmt} F{x.Finance} C{x.Charisma}", 12, 150);
                    UiKit.Label(r, Loc.T("Gehalt ", "Salary ") + G.MoneyShort(x.SalaryYear) + Loc.T("/Jahr", "/yr"), 12, 170);
                    var cx = x;
                    UiKit.Button(r, Loc.T("Einstellen", "Hire"), () =>
                    {
                        double sign = cx.SalaryYear * 0.25;
                        if (!G.CanSpend(sign)) { Notify(Loc.T("Nicht genug Geld für die Antrittsprämie.", "Not enough money for the signing bonus.")); return; }
                        G.PayGame(sign, 29, "sub.lead");
                        var old = Ceos.Of(c); if (old != null) Ceos.Dismiss(c, old, false);
                        Ceos.Appoint(c, cx, true);
                        _showCands = false;
                        Result(null, Loc.T($"{cx.Name} leitet jetzt {p.GetName()} (Antrittsprämie {G.MoneyShort(sign)}).", $"{cx.Name} now runs {p.GetName()} (signing bonus {G.MoneyShort(sign)})."));
                    }, 120, 28);
                }
            }
            var mr = UiKit.HBox(rc, 22, 8);
            UiKit.Label(mr, Loc.T("Teammoral", "Team morale"), 13, 120);
            UiKit.Bar(mr, (float)(sub.Morale / 100), UiKit.ValueColor(sub.Morale / 100), sub.Morale.ToString("0"), 180, 16);
            var xp = sub.GenreXp.OrderByDescending(kv => kv.Value).Take(4).Select(kv => G.GenreName(kv.Key) + " ×" + kv.Value);
            UiKit.Label(mr, Loc.T("Erfahrung: ", "Experience: ") + string.Join(", ", xp), 12, -1);
            UiKit.Separator(rc);

            // Aktiver Auftrag
            var o = Subsidiaries.ActiveOrder(p.myID);
            var actions = UiKit.HBox(rc, 38, 8);
            UiKit.BigButton(actions, Loc.T("Neuer Auftrag", "New order"), "iconNewAufgaben", () => Windows.Order.OpenFor(p.myID), 260, 36);
            if (!sub.Controlled) UiKit.Label(actions, Loc.T("Ohne volle Kontrolle entwickelt das Studio zusätzlich eigenständig.", "Without full control the studio also develops on its own."), 12);
            if (o != null) BuildActive(rc, o);
            else if (sub.Controlled)
            {
                var dev = p.FindGameInDevelopment();
                UiKit.Label(rc, dev ? Loc.T($"Das Studio stellt noch „{dev.GetNameSimple()}“ fertig (noch {p.newGameInWeeks} Wochen).", $"The studio is still finishing \"{dev.GetNameSimple()}\" ({p.newGameInWeeks} weeks left).") : Loc.T("<color=#A46000>Das Studio hat keinen Auftrag und arbeitet an nichts. Die Kosten laufen trotzdem weiter.</color>", "<color=#A46000>The studio has no order and is idle. Costs keep running.</color>"), 14);
            }
            var q = Subsidiaries.Queued(p.myID).ToList();
            if (q.Count > 0)
            {
                UiKit.Header(rc, Loc.T("Warteschlange", "Queue"), "iconAbgabetermin");
                foreach (var x in q)
                {
                    var r = UiKit.Row(rc, 30);
                    UiKit.Label(r, Subsidiaries.OrderTitle(x), 13, 300);
                    UiKit.Label(r, G.SizeName(x.Size) + " · " + G.GenreName(x.Genre) + " · " + G.Weeks(x.TotalWeeks) + " · " + G.MoneyShort(x.TotalBudget), 12, -1);
                    var cx = x;
                    UiKit.Button(r, Loc.T("Entfernen", "Remove"), () => { cx.Status = 3; Rebuild(); }, 110, 26);
                }
            }
            var hist = Subsidiaries.History(p.myID).Take(12).ToList();
            if (hist.Count > 0)
            {
                UiKit.Header(rc, Loc.T("Abgeschlossene Aufträge", "Completed orders"), "iconArchiv");
                var hh = UiKit.HBox(rc, 20, 8, TextAnchor.MiddleLeft, 8);
                UiKit.Label(hh, "<b>" + Loc.T("Titel", "Title") + "</b>", 12, 230); UiKit.Label(hh, "<b>" + Loc.T("Größe", "Size") + "</b>", 12, 55);
                UiKit.Label(hh, "<b>" + Loc.T("Kosten", "Cost") + "</b>", 12, 110, TextAnchor.MiddleRight); UiKit.Label(hh, "<b>" + Loc.T("Prognose", "Forecast") + "</b>", 12, 90, TextAnchor.MiddleRight);
                UiKit.Label(hh, "<b>" + Loc.T("Wertung", "Rating") + "</b>", 12, 70, TextAnchor.MiddleRight); UiKit.Label(hh, "<b>" + Loc.T("Umsatz", "Revenue") + "</b>", 12, 110, TextAnchor.MiddleRight); UiKit.Label(hh, "<b>ROI</b>", 12, -1, TextAnchor.MiddleRight);
                foreach (var x in hist)
                {
                    var r = UiKit.Row(rc, 26, null, x.ReviewResult >= 80);
                    UiKit.Label(r, Subsidiaries.OrderTitle(x) + (x.Status == 3 ? Loc.T(" (abgebrochen)", " (cancelled)") : ""), 12, 230);
                    UiKit.Label(r, G.SizeName(x.Size), 12, 55);
                    double cost = x.Spent + x.MarketingSpent;
                    UiKit.Label(r, G.MoneyShort(cost), 12, 110, TextAnchor.MiddleRight);
                    UiKit.Label(r, x.ForecastLo >= 0 ? $"{x.ForecastLo:0}–{x.ForecastHi:0} %" : "–", 12, 90, TextAnchor.MiddleRight);
                    UiKit.Label(r, x.ReviewResult >= 0 ? G.Colored(x.ReviewResult + " %", x.ReviewResult - 65) : "–", 12, 70, TextAnchor.MiddleRight);
                    UiKit.Label(r, x.RevenueResult > 0 ? G.MoneyShort(x.RevenueResult) : "–", 12, 110, TextAnchor.MiddleRight);
                    UiKit.Label(r, cost > 0 && x.RevenueResult > 0 ? G.Colored(G.Pct(x.RevenueResult / cost - 1, 0, true), x.RevenueResult - cost) : "–", 12, -1, TextAnchor.MiddleRight);
                }
            }
        }

        void BuildActive(RectTransform rc, Order o)
        {
            var g = G.Game(o.GameId);
            UiKit.Header(rc, Loc.T("Laufender Auftrag: ", "Current order: ") + Subsidiaries.OrderTitle(o), "iconDevelopment");
            UiKit.Label(rc, Subsidiaries.L(Subsidiaries.KindNames[o.Kind]) + " · " + G.SizeName(o.Size) + " · " + G.GenreName(o.Genre) + (o.SubGenre >= 0 ? "/" + G.GenreName(o.SubGenre) : "") + " · " + G.ThemeName(o.Theme) + " · " + G.ZielgruppeName(o.Target) + " · " + Subsidiaries.L(Subsidiaries.VisionNames[o.Vision]), 13);
            var r1 = UiKit.HBox(rc, 22, 8);
            UiKit.Label(r1, Loc.T("Fortschritt", "Progress"), 13, 120);
            UiKit.Bar(r1, o.Progress, new Color(0.25f, 0.55f, 0.95f), $"{o.WeeksDone} / {o.TotalWeeks}", 260, 16);
            UiKit.Label(r1, Loc.T("Meilenstein: ", "Milestone: ") + new[] { Loc.T("Konzept", "Concept"), "Vertical Slice", "Alpha", "Beta" }[Mathf.Clamp(o.Milestone, 0, 3)], 12, -1);
            var r2 = UiKit.HBox(rc, 22, 8);
            UiKit.Label(r2, Loc.T("Budget", "Budget"), 13, 120);
            UiKit.Bar(r2, (float)(o.Spent / Math.Max(1, o.TotalBudget)), new Color(0.9f, 0.6f, 0.15f), G.MoneyShort(o.Spent) + " / " + G.MoneyShort(o.TotalBudget), 260, 16);
            UiKit.Label(r2, Loc.T("Marketing: ", "Marketing: ") + G.MoneyShort(o.MarketingSpent) + " / " + G.MoneyShort(o.Marketing) + (g ? Loc.T(" · Hype ", " · hype ") + g.hype.ToString("0") : ""), 12, -1);
            var r3 = UiKit.HBox(rc, 26, 8);
            UiKit.Label(r3, Loc.T("Prognose", "Forecast"), 13, 120);
            if (o.ForecastLo >= 0)
            {
                UiKit.Bar(r3, (float)(o.ForecastMid / 100), UiKit.ValueColor(o.ForecastMid / 100), $"{o.ForecastLo:0} – {o.ForecastHi:0} %", 260, 18);
                UiKit.Label(r3, Loc.T($"wahrscheinlich {o.ForecastMid:0} % · Unsicherheit ±{Subsidiaries.Uncertainty(o):0}", $"likely {o.ForecastMid:0}% · uncertainty ±{Subsidiaries.Uncertainty(o):0}"), 12, -1);
            }
            else UiKit.Label(r3, Loc.T("Erste Prognose beim Meilenstein „Vertical Slice“.", "First forecast at the vertical slice milestone."), 12, -1);
            var r4 = UiKit.HBox(rc, 22, 8);
            UiKit.Label(r4, "Crunch", 13, 120);
            UiKit.Bar(r4, (float)o.Crunch, UiKit.ValueColor(1 - o.Crunch), G.Pct(o.Crunch, 0), 120, 14);
            UiKit.Label(r4, "Bugs", 13, 60);
            UiKit.Bar(r4, (float)o.Bugs, UiKit.ValueColor(1 - o.Bugs), G.Pct(o.Bugs, 0), 120, 14);
            var br = Subsidiaries.Model(o);
            foreach (var n in br.Notes.Take(4)) UiKit.Label(rc, "• " + n, 12);
            foreach (var l in o.Log.Skip(Math.Max(0, o.Log.Count - 4))) UiKit.Label(rc, "<color=#555555>– " + l + "</color>", 12);
            var acts = UiKit.HBox(rc, 34, 8);
            UiKit.Button(acts, Loc.T("+4 Wochen Politur", "+4 weeks polish"), () => { o.ExtraWeeks += 4; o.ExtraBudget += o.TotalBudget * 4.0 / Math.Max(1, o.TotalWeeks) * 0.8; o.EventBonus += 1; Subsidiaries.UpdateForecast(o); Rebuild(); }, 200, 32,
                Loc.T("Mehr Zeit zum Feinschliff: etwas bessere Qualität, kostet anteilig Budget.", "More time to polish: slightly better quality, costs proportional budget."));
            UiKit.Button(acts, Loc.T("+10 % Budget", "+10% budget"), () => { o.ExtraBudget += o.TotalBudget * 0.1; Subsidiaries.UpdateForecast(o); Rebuild(); }, 160, 32);
            UiKit.Button(acts, Loc.T("Marketing +20 %", "Marketing +20%"), () => { o.Marketing *= 1.2; Rebuild(); }, 170, 32);
            UiKit.Button(acts, Loc.T("Abbrechen", "Cancel"), () => { Subsidiaries.Cancel(o, Loc.T("vom Spieler abgebrochen", "cancelled by player")); Rebuild(); }, 140, 32);
        }
    }

    /// <summary>Auftragsformular mit Live-Prognose.</summary>
    public class OrderWindow : ModWindow
    {
        Order _o;
        Text _forecast, _notes, _costs;
        List<int> _genres, _themes, _bases;
        protected override string Title => Loc.T("Neuer Auftrag", "New order") + (_o != null && G.Pub(_o.PubId) ? " – " + G.Pub(_o.PubId).GetName() : "");
        protected override string IconName => "iconNewAufgaben";
        protected override Vector2 Size => new Vector2(1080, 800);
        public override bool AutoRefresh => false;

        public void OpenFor(int pubId)
        {
            var p = G.Pub(pubId); if (!p) return;
            _o = Subsidiaries.NewOrderTemplate(p);
            Open();
        }

        static string L(string s) => Subsidiaries.L(s);

        protected override void Build(RectTransform body)
        {
            if (_o == null) return;
            var o = _o;
            _genres = Enumerable.Range(0, G.Genres.genres_UNLOCK.Length).Where(i => G.Genres.genres_UNLOCK[i]).ToList();
            _themes = Enumerable.Range(0, G.Themes.themes_LEVEL.Length).Where(i => { try { return G.Themes.IsErforscht(i); } catch { return true; } }).ToList();
            if (_themes.Count == 0) _themes = Enumerable.Range(0, G.Themes.themes_LEVEL.Length).ToList();
            var myIds = new HashSet<int>(Subsidiaries.MySubs.Select(p => p.myID)) { G.PlayerId };
            _bases = G.AllGames.Where(g => !g.inDevelopment && g.sellsTotal > 0 && myIds.Contains(g.ownerID) && g.gameTyp == 0 && !g.typ_addon && !g.typ_bundle && !g.typ_budget && !g.typ_goty && !g.typ_bundleAddon && !g.typ_addonStandalone)
                .OrderByDescending(g => g.date_year * 12 + g.date_month).Select(g => g.myID).Take(200).ToList();

            var cols = UiKit.HBox(body, -1, 16);
            UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 5, 0, 640, 0);
            var right = UiKit.VBox(cols, 5);

            DropRow(left, Loc.T("Art", "Type"), Subsidiaries.KindNames.Select(L).ToList(), o.Kind, v =>
            {
                o.Kind = v; if (v >= 4) o.Support.Clear();
                var bl = BasesFor(v);
                if (v > 0 && (o.BaseGameId < 0 || !bl.Contains(o.BaseGameId)) && bl.Count > 0) ApplyBase(bl[0]);
                ResetToReference();
                Rebuild();
            });
            if (o.Kind >= 4) _bases = BasesFor(o.Kind);
            if (o.Kind > 0)
            {
                if (_bases.Count == 0) UiKit.Label(left, "<color=#A40000>" + Loc.T("Keine eigenen IPs vorhanden.", "No own IPs available.") + "</color>", 13);
                else
                {
                    int bi = Math.Max(0, _bases.IndexOf(o.BaseGameId));
                    DropRow(left, Loc.T("Basisspiel / IP", "Base game / IP"), _bases.Select(id => { var g = G.Game(id); return g ? g.GetNameSimple() + " (" + g.date_year + ", " + g.reviewTotal + " %)" : "?"; }).ToList(), bi, v => { ApplyBase(_bases[v]); if (o.Kind >= 4) ResetToReference(); Rebuild(); });
                }
            }
            if (o.Kind == 5)
                DropRow(left, Loc.T("Port auf", "Port to"), new List<string> { Loc.T("PC/Konsolen (neue Plattformen)", "PC/consoles (new platforms)"), Loc.T("Handy", "Mobile") }, o.PortPlatform, v => { o.PortPlatform = v; ResetToReference(); Rebuild(); });
            if (o.Kind >= 4)
            {
                string info = o.Kind == 4 ? Loc.T("Erweiterung mit neuen Inhalten. Genre, Thema, Plattformen und Engine kommen vom Hauptspiel; verkauft sich an dessen Spieler (etwa 40 % der Nachfrage).", "Expansion with new content. Genre, topic, platforms and engine come from the main game; sells to its players (about 40% of demand).")
                    : o.Kind == 5 ? Loc.T("Umsetzung auf weitere Plattformen. Die Qualität hängt am Original und an Budget/Zeit des Ports.", "Conversion to further platforms. Quality depends on the original and on the port's budget/time.")
                    : o.Kind == 6 ? Loc.T("Komplettpaket mit allen Inhalten zum günstigeren Preis. Übernimmt die Wertung des Originals, kostet wenig und erscheint frühestens nach etwa 7 Monaten.", "Complete package with all content at a lower price. Keeps the original's rating, costs little, at the earliest after about 7 months.")
                    : Loc.T($"Neue Season für ein laufendes Spiel ({Seasons.ModelName}). Einnahmen hängen an den aktiven Spielern – vor allem Online-Spiele profitieren.", $"New season for a live game ({Seasons.ModelName}). Revenue depends on active players – mainly online games benefit.");
                UiKit.Para(left, "<color=#555555>" + info + "</color>", 12);
            }
            var nr = UiKit.HBox(left, 30, 8);
            UiKit.Label(nr, Loc.T("Titel (optional)", "Title (optional)"), 14, 230);
            UiKit.Input(nr, o.Name, s => { o.Name = s ?? ""; }, 280, 30, Loc.T("wird automatisch vergeben", "assigned automatically"));
            if (o.Kind < 4) {
            DropRow(left, "Genre", _genres.Select(G.GenreName).ToList(), Math.Max(0, _genres.IndexOf(o.Genre)), v => { o.Genre = _genres[v]; UpdateForecast(); });
            var subOpts = new List<string> { Loc.T("– kein Subgenre –", "– no subgenre –") }; subOpts.AddRange(_genres.Select(G.GenreName));
            DropRow(left, Loc.T("Subgenre", "Subgenre"), subOpts, o.SubGenre < 0 ? 0 : _genres.IndexOf(o.SubGenre) + 1, v => { o.SubGenre = v == 0 ? -1 : _genres[v - 1]; UpdateForecast(); });
            DropRow(left, Loc.T("Thema", "Topic"), _themes.Select(G.ThemeName).ToList(), Math.Max(0, _themes.IndexOf(o.Theme)), v => { o.Theme = _themes[v]; UpdateForecast(); });
            var stOpts = new List<string> { Loc.T("– kein Nebenthema –", "– no subtopic –") }; stOpts.AddRange(_themes.Select(G.ThemeName));
            DropRow(left, Loc.T("Nebenthema", "Subtopic"), stOpts, o.SubTheme < 0 ? 0 : _themes.IndexOf(o.SubTheme) + 1, v => { o.SubTheme = v == 0 ? -1 : _themes[v - 1]; UpdateForecast(); });
            DropRow(left, Loc.T("Zielgruppe", "Target group"), Enumerable.Range(0, 5).Select(G.ZielgruppeName).ToList(), o.Target, v => { o.Target = v; UpdateForecast(); });
            int maxSize = Econ.MaxSize(G.Year);
            DropRow(left, Loc.T("Spielgröße", "Game size"), Enumerable.Range(0, maxSize + 1).Select(s => G.SizeName(s) + "  (" + Loc.T("Richtwert ", "guide ") + G.MoneyShort(Econ.RefBudget(s)) + ", " + G.Weeks(Econ.RefWeeks(s)) + ")").ToList(), Math.Min(o.Size, maxSize), v =>
            {
                double rb = Econ.RefBudget(o.Size), rw = Econ.RefWeeks(o.Size), rm = Econ.RefMarketing(o.Size);
                double fb = o.Budget / Math.Max(1, rb), fw = o.Weeks / Math.Max(1, rw), fm = o.Marketing / Math.Max(1, rm);
                o.Size = v;
                o.Budget = Econ.RefBudget(v) * fb; o.Weeks = Math.Max(4, (int)Math.Round(Econ.RefWeeks(v) * fw)); o.Marketing = Econ.RefMarketing(v) * fm;
                Rebuild();
            });
            DropRow(left, Loc.T("Plattformen", "Platforms"), Subsidiaries.PlatformNames.Select(L).ToList(), o.Platform, v => { o.Platform = v; UpdateForecast(); });
            DropRow(left, Loc.T("Kreative Ausrichtung", "Creative direction"), Subsidiaries.VisionNames.Select(L).ToList(), o.Vision, v => { o.Vision = v; UpdateForecast(); });
            CoDevRow(left, o);
            }
            UiKit.Separator(left);
            Subsidiaries.Reference(o, out double refB, out int refWi, out double refM);
            double refW = refWi;
            SliderRow(left, Loc.T("Entwicklungszeit", "Development time"), 0.3f, 2.5f, (float)(o.Weeks / refW), false,
                v => G.Weeks(Math.Max(4, (int)Math.Round(refW * v))) + $"  ({v * 100:0} %)", v => { o.Weeks = Math.Max(4, (int)Math.Round(refW * v)); UpdateForecast(); }, 230, 230);
            SliderRow(left, Loc.T("Entwicklungsbudget", "Development budget"), Mathf.Log(0.1f), Mathf.Log(4f), Mathf.Log((float)Math.Max(0.1, Math.Min(4, o.Budget / refB))), false,
                v => G.MoneyShort(refB * Math.Exp(v)) + $"  ({Math.Exp(v) * 100:0} %)", v => { o.Budget = refB * Math.Exp(v); UpdateForecast(); }, 230, 230);
            SliderRow(left, Loc.T("Marketingbudget", "Marketing budget"), 0f, 3f, (float)(o.Marketing / Math.Max(1, refM)), false,
                v => G.MoneyShort(refM * v) + $"  ({v * 100:0} %)", v => { o.Marketing = refM * v; UpdateForecast(); }, 230, 230);
            var tg = UiKit.HBox(left, 28, 8);
            UiKit.Toggle(tg, Loc.T("Automatisch veröffentlichen", "Release automatically"), o.AutoRelease, v => o.AutoRelease = v, 300);
            if (PassDeals.PassActive) UiKit.Toggle(tg, Loc.T("Day-One im Gamepass", "Day one in game pass"), o.DayOnePass, v => o.DayOnePass = v, 260);

            // Rechte Seite: Prognose
            UiKit.Header(right, Loc.T("Prognose", "Forecast"), "iconMarktforschung");
            _forecast = UiKit.Para(right, "", 15);
            _costs = UiKit.Para(right, "", 13);
            UiKit.Header(right, Loc.T("Einschätzung des Produzenten", "Producer's assessment"), "iconLeitenderDesigner");
            _notes = UiKit.Para(right, "", 13);
            UiKit.Para(right, Loc.T("<color=#555555>Mehr Geld und mehr Zeit helfen nur bis zu einem Punkt: Über dem Richtwert flacht der Nutzen ab, zu lange Entwicklung schadet, und ein Studio kann nicht über seine Stärke hinaus. Meilensteine, Ereignisse und die Studioleitung entscheiden mit.</color>",
                                    "<color=#555555>More money and time only help up to a point: above the guide value returns flatten, overly long development hurts, and a studio can't exceed its strength. Milestones, events and the studio head also matter.</color>"), 12);
            var btns = UiKit.HBox(right, 40, 8);
            UiKit.BigButton(btns, Loc.T("Auftrag erteilen", "Place order"), "iconAuftragCheckTrue", () =>
            {
                string err = Subsidiaries.Validate(o);
                if (err != null) { Notify(err); return; }
                Subsidiaries.Submit(o);
                int pid = o.PubId;
                _o = null;
                Close();
                Windows.Subs.Select(pid);
                Windows.Subs.Open();
            }, 260, 38);
            UiKit.Button(btns, Loc.T("Abbrechen", "Cancel"), () => Close(), 140, 34);
            UpdateForecast();
        }

        List<int> BasesFor(int kind)
        {
            var myIds = new HashSet<int>(Subsidiaries.MySubs.Select(p => p.myID)) { G.PlayerId };
            var all = G.AllGames.Where(g => !g.inDevelopment && (g.sellsTotal > 0 || g.isOnMarket) && Subsidiaries.OwnsIp(g) && !g.typ_addon && !g.typ_bundle && !g.typ_budget && !g.typ_goty && !g.typ_bundleAddon && !g.typ_addonStandalone);
            if (kind <= 3) all = all.Where(g => g.gameTyp == 0 && myIds.Contains(g.ownerID));
            if (kind == 5) all = all.Where(g => g.portID < 0);
            if (kind == 6) all = all.Where(g => g.reviewTotal >= 70 && !g.goty_created);
            if (kind == 7) all = all.Where(g => Seasons.CanHaveSeason(g, out _));
            return all.OrderByDescending(g => g.date_year * 12 + g.date_month).Select(g => g.myID).Take(200).ToList();
        }

        void ResetToReference()
        {
            if (_o == null) return;
            var bg = G.Game(_o.BaseGameId);
            if (_o.Kind >= 4 && bg) _o.Size = bg.gameSize;
            Subsidiaries.Reference(_o, out double b, out int w, out double m);
            _o.Budget = b; _o.Weeks = w; _o.Marketing = m;
        }

        void CoDevRow(RectTransform left, Order o)
        {
            var cands = Subsidiaries.MySubs.Where(p => p.myID != o.PubId && Subsidiaries.ActiveOrder(p.myID) == null && !p.FindGameInDevelopment() && !Outsource.IsHelping(p.myID)).ToList();
            if (cands.Count == 0 && o.Support.Count == 0) return;
            UiKit.Label(left, "<b>" + Loc.T("Co-Development (Support-Studios)", "Co-development (support studios)") + "</b>", 13);
            var row = UiKit.HBox(left, 26, 6);
            int n = 0;
            foreach (var p in cands.Take(6))
            {
                int id = p.myID;
                if (n > 0 && n % 3 == 0) row = UiKit.HBox(left, 26, 6);
                UiKit.Toggle(row, p.GetName() + $" ({p.stars:0})", o.Support.Contains(id), v => { if (v && !o.Support.Contains(id)) o.Support.Add(id); else if (!v) o.Support.Remove(id); UpdateForecast(); }, 200);
                n++;
            }
        }

        void ApplyBase(int id)
        {
            var g = G.Game(id); if (!g) return;
            _o.BaseGameId = id;
            _o.Genre = g.maingenre; _o.SubGenre = g.subgenre; _o.Theme = g.gameMainTheme; _o.SubTheme = g.gameSubTheme; _o.Target = g.gameZielgruppe >= 0 ? g.gameZielgruppe : 4;
        }

        void UpdateForecast()
        {
            if (_o == null || !_forecast) return;
            var o = _o;
            Subsidiaries.Preview(o, out double lo, out double mid, out double hi, out var br);
            double hype = Subsidiaries.ExpectedHype(o, o.Marketing);
            _forecast.text = Loc.T($"Erwartete Wertung: <b>{lo:0} – {hi:0} %</b> (am ehesten {mid:0} %)\nErwarteter Hype zum Release: {hype:0} / 100",
                                   $"Expected rating: <b>{lo:0} – {hi:0}%</b> (most likely {mid:0}%)\nExpected hype at launch: {hype:0} / 100");
            double total = o.Budget + o.Marketing;
            _costs.text = Loc.T($"Gesamtkosten: <b>{G.MoneyShort(total)}</b> (Entwicklung {G.MoneyShort(o.Budget)} + Marketing {G.MoneyShort(o.Marketing)})\nLaufende Zahlung: ca. {G.MoneyShort(o.Budget / Math.Max(1, o.Weeks))} pro Woche, zusätzlich zu den Verwaltungskosten.\nBudget {br.BudgetRatio * 100:0} % · Zeit {br.TimeRatio * 100:0} % des Branchen-Richtwerts {G.Year}.",
                                $"Total cost: <b>{G.MoneyShort(total)}</b> (development {G.MoneyShort(o.Budget)} + marketing {G.MoneyShort(o.Marketing)})\nOngoing payment: about {G.MoneyShort(o.Budget / Math.Max(1, o.Weeks))} per week, on top of admin costs.\nBudget {br.BudgetRatio * 100:0}% · time {br.TimeRatio * 100:0}% of the {G.Year} industry guide.");
            var notes = new List<string>(br.Notes);
            if (o.Vision == 4) notes.Add(Loc.T("Innovativ: große Streuung – Hit oder Flop.", "Innovative: wide spread – hit or flop."));
            if (o.Vision == 0) notes.Add(Loc.T("Genre-Standard: geringes Risiko.", "Genre standard: low risk."));
            if (notes.Count == 0) notes.Add(Loc.T("Solider Plan.", "Solid plan."));
            _notes.text = "• " + string.Join("\n• ", notes);
        }
    }
}
