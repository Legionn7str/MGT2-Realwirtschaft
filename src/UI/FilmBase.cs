using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Gemeinsames für „Filmbranche & Lizenzen“ und „Filmstudio“ (seit 1.18): Talentsuche, Gründung, Universen, Rechte an Spielmarken, Aktionen laufender Projekte.</summary>
    public abstract class FilmBase : ModWindow
    {
        protected static MediaState M => State.S?.X?.Media;
        protected static FilmState F => Film.F;
        protected static double CpiIdx => Econ.Cpi() / Econ.Cpi(2020);
        protected static CineState C => Cinema.C;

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

        // ------------------------------------------------------------ Studio gründen oder kaufen
        string _studioName = "";
        protected void FoundStudio(Transform c)
        {
            if (G.Year < Film.StudioFrom) { UiKit.Para(c, Tbl.Gray(Loc.T($"Ein eigenes Filmstudio geht ab {Film.StudioFrom}.", $"An own film studio is possible from {Film.StudioFrom}.")), 13); }
            else
            {
                UiKit.Para(c, Loc.T("Mit eigenem Studio produzierst du selbst: Du trägst Budget und Risiko, bekommst dafür die Kinoeinnahmen, die ganze Verwertung und kannst Filmuniversen aufbauen und fremde Marken verfilmen.", "With your own studio you produce yourself: you carry budget and risk, and in return get the box office, all later windows, and can build film universes and adapt other brands."), 13);
                var row = UiKit.HBox(c, 32, 8);
                UiKit.Label(row, Loc.T("Gründen", "Found"), 14, 120);
                UiKit.Input(row, _studioName, v => _studioName = v, 300, 30, G.CompanyName + " Pictures");
                UiKit.Button(row, Loc.T($"Gründen ({G.MoneyShort(Film.FoundCost())})", $"Found ({G.MoneyShort(Film.FoundCost())})"), () => Result(Film.Found(_studioName), Loc.T("Filmstudio gegründet.", "Film studio founded.")), 240, 30,
                    Loc.T("Startet klein (zwei Produktionen gleichzeitig) mit wenig Ruf.", "Starts small (two productions at a time) with little reputation."));
                var offers = Film.Offers().ToList();
                if (offers.Count > 0)
                {
                    UiKit.Label(c, "<b>" + Loc.T("Oder ein bestehendes Studio kaufen", "Or buy an existing studio") + "</b>", 14);
                    foreach (var o in offers)
                    {
                        var r = UiKit.Row(c, 32);
                        UiKit.Label(r, "<b>" + o.Name + "</b>", 14, 260);
                        UiKit.Label(r, Loc.T($"Stufe {o.Level} · Ruf {o.Rep:0}", $"level {o.Level} · reputation {o.Rep:0}"), 13, 220);
                        var oo = o;
                        UiKit.Button(r, Loc.T($"Kaufen ({G.MoneyShort(Film.OfferPrice(o))})", $"Buy ({G.MoneyShort(Film.OfferPrice(o))})"), () => Result(Film.Buy(oo), Loc.T("Studio übernommen.", "Studio acquired.")), 240, 28);
                    }
                }
            }
        }

        // ------------------------------------------------------------ Filmuniversen: Spiel- und Filmmarken in einer Liste
        string _uniName = ""; int _uniPick;
        class UniItem { public string Name; public Func<FilmUniverse, string> Add; public Func<string, string> Create; }

        protected void Universes(Transform c)
        {
            UiKit.Header(c, Loc.T("Filmuniversen", "Film universes"), "iconMMOWorld");
            UiKit.Para(c, Tbl.Gray(Loc.T("Ein Universum verbindet mehrere deiner Marken. Erfolge bauen Vorfreude auf (mehr Zuschauer für den nächsten Teil), zu viele Teile in kurzer Zeit führen zu Ermüdung. Marken mit eigenem Film können in einem gemeinsamen Film auftreten – das zieht mehr Zuschauer und hilft allen Beteiligten.",
                "A universe links several of your brands. Successes build anticipation (more viewers for the next entry), too many entries in a short time cause fatigue. Brands with their own film can appear in a joint film – that draws more viewers and helps everyone involved.")), 12);
            if (!Film.HasStudio) { UiKit.Para(c, Tbl.Gray(Loc.T("Universen brauchen ein eigenes Filmstudio.", "Universes need your own film studio.")), 12); return; }
            var free = Adaptations.MyIps().OrderByDescending(Adaptations.IpScore).Where(g => Film.UniverseOf(g.myID) == null)
                .Select(g => new UniItem { Name = g.GetIpName() + (Cinema.On ? Loc.T(" (Spielmarke)", " (game brand)") : ""), Add = u => Film.AddToUniverse(u, g), Create = n => Film.CreateUniverse(n, g) }).ToList();
            if (Cinema.On) free.InsertRange(0, MyBrands().Where(x => Cinema.UniverseOfBrand(x.Id) == null).Select(x => new UniItem { Name = x.Name, Add = u => Cinema.AddBrandToUniverse(u, x), Create = n => Cinema.CreateUniverse(n, x) }));
            foreach (var u in F.Universes)
            {
                var r = UiKit.Row(c, 40);
                var names = u.Ips.Select(i => { var g = G.Game(i); return g ? g.GetIpName() : "?"; }).Concat((u.Brands ?? new List<int>()).Select(i => Cinema.Brand(i)?.Name ?? "?")).ToList();
                UiKit.Label(r, "<b>" + u.Name + "</b>\n" + Tbl.Gray(string.Join(", ", names.Take(10)) + (names.Count > 10 ? $" … (+{names.Count - 10})" : "")), 13, 640);
                UiKit.Label(r, Loc.T($"Vorfreude {u.Hype:0} · Ermüdung {u.Fatigue:0}\n{u.Entries} Teil(e)", $"hype {u.Hype:0} · fatigue {u.Fatigue:0}\n{u.Entries} entr(ies)"), 13, 200);
                if (free.Count == 0) continue;
                var uu = u; var opts = new List<string> { Loc.T("Marke hinzufügen …", "Add brand …") }; opts.AddRange(free.Select(x => x.Name));
                UiKit.Dropdown(r, opts, 0, v => { if (v > 0) Result(free[v - 1].Add(uu), Loc.T("Marke hinzugefügt.", "Brand added.")); }, 300);
            }
            if (free.Count == 0) return;
            _uniPick = G.Clamp(_uniPick, 0, free.Count - 1);
            var row = UiKit.HBox(c, 32, 8);
            UiKit.Label(row, Loc.T("Neues Universum", "New universe"), 14, 150);
            UiKit.Input(row, _uniName, v => _uniName = v ?? "", 260, 30, Loc.T("Name", "Name"));
            UiKit.Dropdown(row, free.Select(x => x.Name).ToList(), _uniPick, v => _uniPick = v, 300);
            UiKit.Button(row, Loc.T("Anlegen", "Create"), () => { string e = free[_uniPick].Create(_uniName); if (e == null) { _uniName = ""; _uniPick = 0; } Result(e, Loc.T("Universum angelegt.", "Universe created.")); }, 140, 30);
        }

        /// <summary>Filmmarken mit eigenem Film oder gültigen Rechten.</summary>
        protected static List<FilmBrand> MyBrands() => Cinema.C.Brands.Where(x => x.Entries > 0 || x.PropKey != "" && Cinema.HasProp(x.PropKey)).OrderByDescending(x => x.Strength).ToList();

        // ------------------------------------------------------------ Filmrechte an Spielmarken anderer Firmen
        protected void GameRights(Transform c, Action<Transform, FilmRight> act = null)
        {
            UiKit.Header(c, Loc.T("Spielmarken anderer Firmen", "Other companies' game brands"), "iconGames");
            UiKit.Para(c, Tbl.Gray(Loc.T("Mit den Rechten darfst du die Marke acht Jahre lang im eigenen Studio verfilmen. 3 % der Kinoeinnahmen gehen an den Besitzer, Merch und der Verkaufsschub der Spiele gehören ihm.", "The rights let you adapt the brand in your own studio for eight years. 3% of the box office goes to the owner; merch and the game sales boost are theirs.")), 12);
            foreach (var x in F.Rights.Where(r => r.UntilWeek >= G.Now))
            {
                var r = Tbl.Row(c, true);
                Tbl.Cell(r, "<b>" + x.IpName + "</b>", 300);
                Tbl.Cell(r, G.PubName(x.OwnerId), 240);
                Tbl.Cell(r, Loc.T($"Rechte bis {G.MonthYear(x.UntilWeek)}", $"rights until {G.MonthYear(x.UntilWeek)}"), 180);
                Tbl.Cell(r, Loc.T("bezahlt ", "paid ") + G.MoneyShort(x.Paid), 150, true);
                act?.Invoke(r, x);
            }
            if (!Film.HasStudio) { UiKit.Para(c, Tbl.Gray(Loc.T("Fremde Marken verfilmt nur ein eigenes Filmstudio.", "Only your own film studio can adapt other brands.")), 12); return; }
            var market = Film.RightsMarket().ToList();
            if (market.Count == 0) { UiKit.NoEntry(c, Loc.T("Gerade sind keine interessanten Filmrechte frei.", "No interesting film rights are available right now.")); return; }
            Tbl.Head(c, Loc.T("Marke", "Brand"), 300, Loc.T("Besitzer", "Owner"), 240, Loc.T("Stärke", "Strength"), 80, Loc.T("Preis (8 Jahre)", "Price (8 years)"), 140);
            foreach (var ip in market)
            {
                var r = Tbl.Row(c, false);
                Tbl.Cell(r, ip.GetIpName(), 300);
                Tbl.Cell(r, G.PubName(ip.ownerID), 240);
                Tbl.Cell(r, $"{Adaptations.IpScore(ip):0}", 80, true);
                Tbl.Cell(r, G.MoneyShort(Film.RightsPrice(ip)), 140, true);
                var g = ip;
                UiKit.Button(r, Loc.T("Rechte kaufen", "Buy rights"), () => Result(Film.BuyRights(g), Loc.T("Filmrechte gesichert.", "Film rights secured.")), 160, 24);
            }
        }

        // ------------------------------------------------------------ Aktionen eines laufenden Projekts
        protected static string Tip(Adaptation a) => string.Join("\n", a.Log.AsEnumerable().Reverse().Take(10));

        protected void ProjectActions(Transform act, Adaptation a) { DateAction(act, a); CampaignAction(act, a); TieInAction(act, a); }

        protected static string Cut(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1).TrimEnd() + "…";

        /// <summary>Was für oder gegen einen Starttermin spricht: Jahreszeit, eigene Filme zur selben Zeit, angekündigte Konkurrenz.</summary>
        protected static string StartNote(int week, bool film, int except)
        {
            if (!film) return "";
            double s = (Adaptations.ReleaseSeason(week) - 1) * 100; string t = s > 1 ? " · " + Tbl.Green(Loc.T($"+{s:0} % Zuschauer", $"+{s:0}% viewers")) : s < -1 ? " · " + Tbl.Red(Loc.T($"−{-s:0} % Zuschauer", $"−{-s:0}% viewers")) : "";
            var own = Cinema.OwnStarts(week - 1, week + 1, except).FirstOrDefault(); if (own != null) return t + " · " + Tbl.Red(Loc.T("neben ", "next to ") + Cut(Cinema.ShortTitle(own), 20));
            double comp = Film.CompetitionAt(week, except); return t + (comp > 0 ? Loc.T(" · Konkurrenz ", " · competition ") + G.MoneyShort(comp) : "");
        }

        protected void DateAction(Transform act, Adaptation a)
        {
            if (Adaptations.CanReschedule(a) && a.Own && Cinema.Ext)
            {
                int first = Cinema.EarliestStart(a) / 4, cur = a.ReleaseWeek / 4;
                var months = Enumerable.Range(Math.Min(first, cur), Math.Max(1, Math.Max(first, cur) + 24 - Math.Min(first, cur))).ToList();
                UiKit.Dropdown(act, months.Select(m =>
                {
                    int w = Cinema.StartIn(a, m); double cost = Adaptations.ShiftCost(a, w);
                    return (m == cur ? Loc.T("Start ", "Release ") : "") + G.MonthYear(w) + (cost > 0 ? $" ({G.MoneyShort(cost)})" : "") + StartNote(w, Adaptations.IsFilm(a), a.Id);
                }).ToList(), months.IndexOf(cur), v => { if (months[v] != cur) Result(Adaptations.MoveTo(a, months[v]), Loc.T("Starttermin geändert.", "Release changed.")); }, 430);
            }
            else if (Adaptations.CanReschedule(a))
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
        }

        protected void CampaignAction(Transform act, Adaptation a)
        {
            if (!a.Campaign && Adaptations.CampaignFits(a))
                UiKit.Button(act, Loc.T($"Begleitkampagne ({G.MoneyShort(Adaptations.CampaignCost(a))})", $"Tie-in campaign ({G.MoneyShort(Adaptations.CampaignCost(a))})"), () => Result(Adaptations.StartCampaign(a), Loc.T("Kampagne gebucht.", "Campaign booked.")), 250, 30,
                    Loc.T("Aktionen mit deinen Spielen, Trailer im Spiel, Handel: mehr Zuschauer und ein stärkerer Schub für alle Spiele der Marke.", "Promotions with your games, in-game trailers, retail: more viewers and a stronger boost for all games of the brand."));
            else if (a.Campaign) UiKit.Label(act, Tbl.Green(Loc.T("Kampagne gebucht", "campaign booked")), 13, 140);
        }

        protected void TieInAction(Transform act, Adaptation a)
        {
            if (a.TieInGameId < 0 && !a.Foreign)
            {
                var games = Adaptations.TieInCandidates(a).ToList();
                if (games.Count > 0)
                {
                    var opts = new List<string> { Loc.T("Spiel zum Film …", "Tie-in game …") }; opts.AddRange(games.Select(g => g.GetNameSimple()));
                    UiKit.Dropdown(act, opts, 0, v => { if (v > 0) Result(Adaptations.AttachTieIn(a, games[v - 1], false), Loc.T("Spiel verknüpft.", "Game linked.")); }, 260);
                }
                else UiKit.Label(act, Tbl.Gray(Loc.T("Spiel zum Film: kein passendes Spiel in Entwicklung", "tie-in: no suitable game in development")), 12, 310);
            }
            else if (a.TieInGameId >= 0)
            {
                var g = G.Game(a.TieInGameId);
                UiKit.Label(act, Tbl.Green(Loc.T("Spiel zum Film: ", "Tie-in: ") + (g ? g.GetNameSimple() : "?") + (a.TieInStar ? Loc.T(" (mit Star)", " (with star)") : "")), 13, 320);
                if (g && g.inDevelopment && !a.TieInStar && a.Star >= 0) UiKit.Button(act, Loc.T($"Star ins Spiel holen ({G.MoneyShort(Adaptations.StarCost(a))})", $"Put the star in the game ({G.MoneyShort(Adaptations.StarCost(a))})"), () => Result(Adaptations.AttachTieIn(a, g, true), Loc.T("Der Star ist dabei.", "The star is on board.")), 250, 30, Film.TalName(a.Star) + Loc.T(" spielt mit: Motion Capture und Stimme, etwas mehr Qualität und Hype.", " joins: motion capture and voice, a little more quality and hype."));
            }
        }
    }
}
