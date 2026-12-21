using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Gemeinsames für „Film & Serien“ und „Filmstudio“ (seit 1.18): Talentsuche mit Filtern und Seiten, Aktionen laufender Projekte.</summary>
    public abstract class FilmBase : ModWindow
    {
        protected static MediaState M => State.S?.X?.Media;
        protected static FilmState F => Film.F;
        protected static double CpiIdx => Econ.Cpi() / Econ.Cpi(2020);

        // ------------------------------------------------------------ Zweimal klicken bei großen Entscheidungen
        string _confirm = "";
        protected Button Confirm(Transform row, string key, string text, Action act, float width, float height = 26, string tip = null)
        {
            bool ask = _confirm == key;
            return UiKit.Button(row, ask ? Loc.T("Wirklich? Nochmal klicken", "Sure? Click again") : text, () => { if (_confirm == key) { _confirm = ""; act(); } else { _confirm = key; Rebuild(); } }, width, height, tip);
        }

        // ------------------------------------------------------------ Talentliste
        string _search = "";
        int _page, _sex, _maxFee;
        bool _onlyFree = true, _onlyFit;
        const int PageSize = 30;
        static readonly double[] FeeSteps = { 0, 0.1e6, 0.5e6, 2e6, 5e6, 15e6 };

        protected void ResetPicker(bool onlyFit = false) { _search = ""; _page = 0; _sex = 0; _maxFee = 0; _onlyFree = true; _onlyFit = onlyFit; }

        /// <summary>Suchbare, sortierbare Liste eines Fachs. <paramref name="buttons"/> zeichnet die Knöpfe jeder Zeile.</summary>
        protected void TalentList(RectTransform body, int role, int genre, bool animated, Func<Talent, double> price, string priceHead, Action<Transform, Talent> buttons, Func<Talent, bool> only = null)
        {
            var bar = UiKit.HBox(body, 32, 10);
            UiKit.Input(bar, _search, v => { _search = v ?? ""; _page = 0; Rebuild(); }, 220, 30, Loc.T("Name suchen …", "Search name …"));
            if (role == 2) UiKit.Dropdown(bar, new[] { Loc.T("Frauen & Männer", "Women & men"), Loc.T("Frauen", "Women"), Loc.T("Männer", "Men") }, _sex, v => { _sex = v; _page = 0; Rebuild(); }, 160);
            UiKit.Dropdown(bar, FeeSteps.Select((x, i) => i == 0 ? Loc.T("jede Gage", "any fee") : Loc.T("bis ", "up to ") + G.MoneyShort(x)).ToList(), _maxFee, v => { _maxFee = v; _page = 0; Rebuild(); }, 160);
            UiKit.Toggle(bar, Loc.T("nur Freie", "available only"), _onlyFree, v => { _onlyFree = v; _page = 0; Rebuild(); }, 130);
            if (genre >= 0) UiKit.Toggle(bar, Loc.T("nur passende", "fitting only"), _onlyFit, v => { _onlyFit = v; _page = 0; Rebuild(); }, 150);

            string tab = "tal" + role;
            int key = SortKey(tab, 3, out bool desc);
            IEnumerable<Talent> src = Film.Pool(role);
            if (only != null) src = src.Where(only);
            if (_search.Trim() != "") src = src.Where(t => t.Name.IndexOf(_search.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);
            if (role == 2 && _sex > 0) src = src.Where(t => t.Female == (_sex == 1));
            if (_maxFee > 0) src = src.Where(t => price(t) <= FeeSteps[_maxFee]);
            if (_onlyFree) src = src.Where(Film.Free);
            if (genre >= 0 && _onlyFit) src = src.Where(t => Cinema.Fit(t.Id, genre, animated) > 0);
            var list = (key == 1 ? Order(src, t => t.Name, !desc) : Order(src, t => key == 2 ? t.Skill : key == 4 ? Cinema.Fit(t.Id, genre, animated) * 1000 + t.Skill + t.Fame : key == 5 ? price(t) : key == 6 ? Film.AgeOf(t) : key == 7 ? t.FanLove : t.Fame, desc)).ToList();
            int pages = Math.Max(1, (list.Count + PageSize - 1) / PageSize);
            _page = G.Clamp(_page, 0, pages - 1);
            UiKit.Space(bar, -1, -1, 1);
            UiKit.Label(bar, Tbl.Gray(Loc.T($"{list.Count} Treffer", $"{list.Count} hits")), 12, 80, TextAnchor.MiddleRight);
            UiKit.SetInteractable(UiKit.Button(bar, "◀", () => { _page--; Rebuild(); }, 40, 28), _page > 0);
            UiKit.Label(bar, $"{_page + 1}/{pages}", 13, 50, TextAnchor.MiddleCenter);
            UiKit.SetInteractable(UiKit.Button(bar, "▶", () => { _page++; Rebuild(); }, 40, 28), _page < pages - 1);

            var head = UiKit.HBox(body, 24, 8, TextAnchor.MiddleLeft, 8);
            SortHead(head, Loc.T("Name", "Name"), 210, tab, 1);
            UiKit.Label(head, "<b>" + Loc.T("Stärken", "Strengths") + "</b>", 13, 170);
            SortHead(head, Loc.T("Alter", "Age"), 56, tab, 6);
            SortHead(head, Loc.T("Können", "Skill"), 70, tab, 2);
            SortHead(head, Loc.T("Bekannt", "Fame"), 78, tab, 3);
            if (genre >= 0) SortHead(head, Loc.T("Passt", "Fit"), 90, tab, 4);
            else SortHead(head, Loc.T("Vorlagentreue", "Source respect"), 110, tab, 7);
            SortHead(head, priceHead, 90, tab, 5);
            UiKit.Label(head, "<b>" + Loc.T("Status", "Status") + "</b>", 13, 170);
            UiKit.Scroll(body, out var c, 2);
            if (list.Count == 0) UiKit.NoEntry(c, Loc.T("Niemand passt zu diesen Filtern.", "Nobody matches these filters."));
            foreach (var t in list.Skip(_page * PageSize).Take(PageSize))
            {
                var r = UiKit.Row(c, 28, null, false, Loc.T($"Hits {t.Hits} · Flops {t.Flops} · Preise {t.Wins} · Vorlagentreue {t.FanLove:0}", $"Hits {t.Hits} · flops {t.Flops} · awards {t.Wins} · respect for source {t.FanLove:0}"));
                UiKit.Label(r, "<b>" + t.Name + "</b>", 13, 210);
                Tbl.Cell(r, Tbl.Gray(Cinema.TagText(Film.TagsOf(t))), 170);
                int age = Film.AgeOf(t); Tbl.Cell(r, age < 0 ? "–" : age.ToString(), 56);
                Tbl.Cell(r, $"{t.Skill:0}", 70);
                Tbl.Cell(r, $"{t.Fame:0}", 78);
                if (genre >= 0) { double f = Cinema.Fit(t.Id, genre, animated); Tbl.Cell(r, f > 0 ? Tbl.Green(Loc.T("passt", "fits")) : f < 0 ? Tbl.Red(Loc.T("fremdes Fach", "off genre")) : "–", 90); }
                else Tbl.Cell(r, $"{t.FanLove:0}", 110);
                Tbl.Cell(r, G.MoneyShort(price(t)), 90);
                Tbl.Cell(r, StatusOf(t), 170);
                buttons?.Invoke(r, t);
            }
        }

        protected static string StatusOf(Talent t)
        {
            if (Cinema.C != null)
            {
                if (Cinema.C.Boss.TalentId == t.Id) return Tbl.Green(Loc.T("dein Studiochef", "your studio head"));
                if (Cinema.C.AnimHead == t.Id) return Tbl.Green(Loc.T("leitet deine Animation", "runs your animation"));
            }
            var d = Cinema.DealOf(t.Id);
            string deal = d != null ? Tbl.Green(Loc.T($"Vertrag ({d.Films - d.Used} Filme)", $"contract ({d.Films - d.Used} films)")) + " " : "";
            return deal + (Film.Free(t) ? Tbl.Green(Loc.T("frei", "available")) : Tbl.Gray(Loc.T($"bis {G.MonthYear(t.BusyUntil)}", $"until {G.MonthYear(t.BusyUntil)}")));
        }

        // ------------------------------------------------------------ Aktionen eines laufenden Projekts
        protected static string Tip(Adaptation a) => string.Join("\n", a.Log.AsEnumerable().Reverse().Take(10));

        protected void ProjectActions(Transform act, Adaptation a)
        {
            if (Adaptations.CanReschedule(a))
            {
                var opts = new List<string> { Loc.T("Starttermin ändern …", "Move release …") };
                int[] modes = { 1, 2, 3 };
                foreach (int m in modes)
                {
                    int w = Adaptations.ShiftTarget(a, m);
                    double cost = Adaptations.ShiftCost(a, w);
                    string n = m == 1 ? Loc.T("Sommer", "Summer") : m == 2 ? Loc.T("Weihnachten", "Holidays") : Loc.T("+3 Monate", "+3 months");
                    double comp = Adaptations.IsFilm(a) ? Film.CompetitionAt(w, a.Id) : 0;
                    opts.Add($"{n}: {G.MonthYear(w)}" + (cost > 0 ? $" ({G.MoneyShort(cost)})" : "") + (comp > 0 ? Loc.T($" · Konkurrenz {G.MoneyShort(comp)}", $" · competition {G.MoneyShort(comp)}") : ""));
                }
                UiKit.Dropdown(act, opts, 0, v => { if (v > 0) Result(Adaptations.Reschedule(a, modes[v - 1]), Loc.T("Starttermin verschoben.", "Release moved.")); }, 330);
            }
            if (!a.Campaign)
                UiKit.Button(act, Loc.T($"Begleitkampagne ({G.MoneyShort(Adaptations.CampaignCost(a))})", $"Tie-in campaign ({G.MoneyShort(Adaptations.CampaignCost(a))})"), () => Result(Adaptations.StartCampaign(a), Loc.T("Kampagne gebucht.", "Campaign booked.")), 250, 30,
                    Loc.T("Aktionen mit deinen Spielen, Trailer im Spiel, Handel: mehr Zuschauer und ein stärkerer Schub für alle Spiele der Marke.", "Promotions with your games, in-game trailers, retail: more viewers and a stronger boost for all games of the brand."));
            else UiKit.Label(act, Tbl.Green(Loc.T("Kampagne gebucht", "campaign booked")), 13, 140);
            if (a.TieInGameId < 0 && !a.Foreign)
            {
                var games = Adaptations.TieInCandidates().ToList();
                if (games.Count > 0)
                {
                    var opts = new List<string> { Loc.T("Spiel zum Film …", "Tie-in game …") };
                    var map = new List<KeyValuePair<gameScript, bool>>();
                    foreach (var g in games)
                    {
                        opts.Add(g.GetNameSimple()); map.Add(new KeyValuePair<gameScript, bool>(g, false));
                        if (a.Star >= 0) { opts.Add(g.GetNameSimple() + Loc.T($" + Star im Spiel ({G.MoneyShort(Adaptations.StarCost(a))})", $" + star in the game ({G.MoneyShort(Adaptations.StarCost(a))})")); map.Add(new KeyValuePair<gameScript, bool>(g, true)); }
                    }
                    UiKit.Dropdown(act, opts, 0, v => { if (v > 0) Result(Adaptations.AttachTieIn(a, map[v - 1].Key, map[v - 1].Value), Loc.T("Spiel verknüpft.", "Game linked.")); }, 320);
                }
                else UiKit.Label(act, Tbl.Gray(Loc.T("Spiel zum Film: kein eigenes Spiel in Entwicklung", "tie-in: no own game in development")), 12, 310);
            }
            else if (a.TieInGameId >= 0)
            {
                var g = G.Game(a.TieInGameId);
                UiKit.Label(act, Tbl.Green(Loc.T("Spiel zum Film: ", "Tie-in: ") + (g ? g.GetNameSimple() : "?") + (a.TieInStar ? Loc.T(" (mit Star)", " (with star)") : "")), 13, 320);
            }
        }
    }
}
