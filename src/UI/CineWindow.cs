using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>„Filmstudio“ (seit 1.18): alles Eigene – Studio & Chef, neuer Film, Produktionen, Filmrechte, Drehbücher, Marken & Universen, Talente, Bibliothek, Sender & Streaming.</summary>
    public partial class CineWindow : FilmBase
    {
        protected override string Title => Film.HasStudio ? Loc.T("Filmstudio – ", "Film studio – ") + Film.StudioName : Loc.T("Filmstudio", "Film studio");
        protected override string IconName => "iconMoCap1";
        protected override Vector2 Size => new Vector2(1360, 840);

        FilmPackage _p = new FilmPackage();
        string _pick = "";          // offene Talentauswahl
        FilmPackage _before;        // Planung vor der Fortsetzung: Deren Besetzung soll nicht in andere Stoffe rutschen
        object _forState;           // Planung gilt nur für den geladenen Spielstand
        protected override void OnClosed() { _pick = ""; }
        static string _kindName(int k) => k == 0 ? Loc.T("Hauptrolle", "lead") : k == 1 ? Loc.T("Nebenrolle", "supporting") : Loc.T("Gastauftritt", "cameo");

        protected override void Build(RectTransform body)
        {
            if (!Cfg.CineStudio.Value || !Cfg.Adaptations.Value) { UiKit.Label(body, Tbl.Red(Loc.T($"In diesem Spielstand ausgeschaltet (Feature „{Feat.Name("FilmstudioAusbau")}“).", $"Switched off in this save (feature \"{Feat.Name("FilmstudioAusbau")}\").")), 14); return; }
            if (Tab < 0 || Tab > 7) Tab = 0;
            TabBar(body, new[]
            {
                Loc.T("Studio & Chef", "Studio & head"), Loc.T("Neuer Film", "New film"), Loc.T("Produktionen", "Productions"), Loc.T("Filmrechte", "Film rights"), Loc.T("Stoffe & Marken", "Scripts & brands"),
                Loc.T("Talente", "Talent"), Loc.T("Bibliothek", "Library"), Loc.T("TV & Streaming", "TV & streaming"),
            }, _ => { _pick = ""; _proj = -1; });
            if (M == null || F == null || C == null) { UiKit.NoEntry(body, Loc.T("Kein Spielstand geladen.", "No save loaded.")); return; }
            if (!ReferenceEquals(_forState, F)) { _forState = F; _p = new FilmPackage(); _before = null; _pick = ""; _proj = -1; }
            if (!Cinema.On) { UiKit.NoEntry(body, Loc.T("Filme gibt es ab den 1980ern.", "Films start in the 1980s.")); return; }
            if (!Film.HasStudio && Tab != 0 && Tab != 5)
            {
                UiKit.NoEntry(body, Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this."));
                UiKit.Button(body, Loc.T("Filmstudio gründen oder kaufen", "Found or buy a film studio"), () => { Tab = 0; SetPref("tab", 0); Rebuild(); }, 320, 34);
                return;
            }
            Film.EnsurePool();
            if (_pick != "") { PickView(body); return; }
            switch (Tab)
            {
                case 0: StudioTab(body); break;
                case 1: NewTab(body); break;
                case 2: ProdTab(body); break;
                case 3: RightsTab(body); break;
                case 4: ScriptTab(body); break;
                case 5: TalentTab(body); break;
                case 6: LibTab(body); break;
                default: OutletTab(body); break;
            }
        }

        // ================================================================== Auswahl einer Person
        void OpenPick(string what, bool onlyFit = false) { ResetPicker(onlyFit); _pick = what; Rebuild(); }
        int _comGenre; string _comTitle = "";

        void PickView(RectTransform body)
        {
            bool anim = Cinema.Animated(_p);
            var top = UiKit.HBox(body, 34, 10);
            UiKit.Button(top, "◀ " + (_pick == "cast" ? Loc.T("Fertig", "Done") : Loc.T("Zurück", "Back")), () => { _pick = ""; Rebuild(); }, 130, 32);
            void Choose(int id, Action<int> set) { set(id); _pick = ""; Rebuild(); }
            switch (_pick)
            {
                case "director": case "writer": case "composer": case "producer":
                {
                    int role = _pick == "director" ? 0 : _pick == "writer" ? 1 : _pick == "composer" ? 3 : 4;
                    UiKit.Label(top, "<b>" + Loc.T($"{Film.RoleName(role, _p.Format >= 2)} für „{_p.Title}“", $"{Film.RoleName(role, _p.Format >= 2)} for \"{_p.Title}\"") + "</b>" + Tbl.Gray("  " + Cinema.GenreName(_p.Genre)), 15);
                    TalentList(body, role, _p.Genre, anim, t => Cinema.FeeOf(t.Id, -1) * Cinema.FeeScale(_p), Loc.T("Gage", "Fee"), (r, t) =>
                        UiKit.SetInteractable(UiKit.Button(r, Loc.T("Wählen", "Choose"), () => Choose(t.Id, id => { if (role == 0) _p.Director = id; else if (role == 1) _p.Writer = id; else if (role == 3) _p.Composer = id; else _p.Producer = id; }), 110, 24), role >= 3 || Film.Free(t)));
                    break;
                }
                case "cast": CastView(body, top, anim); break;
                case "boss":
                    UiKit.Label(top, "<b>" + Loc.T("Wer soll dein Studio leiten?", "Who should run your studio?") + "</b>" + Tbl.Gray(Loc.T("  Können hebt die Qualität aller Filme, Bekanntheit senkt Gagen.", "  Skill lifts all your films, fame lowers fees.")), 15);
                    BossRoleBar(body);
                    TalentList(body, _bossRole, -1, false, Cinema.BossSalary, Loc.T("Gehalt/Jahr", "Salary/yr"), (r, t) =>
                        UiKit.SetInteractable(UiKit.Button(r, Loc.T("Einstellen", "Hire"), () => { string e = Cinema.HireBoss(t); if (e == null) _pick = ""; Result(e, Loc.T($"{t.Name} leitet jetzt dein Studio.", $"{t.Name} now runs your studio.")); }, 110, 24, Loc.T("Vertrag über vier Jahre, sofort fällig ist ein halbes Jahresgehalt.", "Four-year contract, half a yearly salary due now.")), Film.Free(t)));
                    break;
                case "animhead":
                    UiKit.Label(top, "<b>" + Loc.T("Leitung der Animationsabteilung", "Head of the animation department") + "</b>", 15);
                    TalentList(body, 0, -1, true, t => Film.Fee(t) * 0.3, Loc.T("Gehalt/Jahr", "Salary/yr"), (r, t) =>
                        UiKit.Button(r, Loc.T("Einsetzen", "Appoint"), () => { string e = Cinema.SetAnimHead(t); if (e == null) _pick = ""; Result(e, Loc.T("Leitung eingesetzt.", "Head appointed.")); }, 110, 24), t => Film.TagsOf(t).Contains("V"));
                    break;
                case "commission":
                    UiKit.Label(top, "<b>" + Loc.T($"Wer schreibt das Drehbuch ({Cinema.GenreName(_comGenre)})?", $"Who writes the script ({Cinema.GenreName(_comGenre)})?") + "</b>", 15);
                    TalentList(body, 1, _comGenre, false, t => Cinema.CommissionCost(t.Id), Loc.T("Honorar", "Price"), (r, t) =>
                        UiKit.SetInteractable(UiKit.Button(r, Loc.T("Beauftragen", "Commission"), () => { string e = Cinema.Commission(_comGenre, t.Id, _comTitle); if (e == null) { _pick = ""; _comTitle = ""; } Result(e, Loc.T("Auftrag vergeben – das Drehbuch ist in drei bis fünf Monaten fertig.", "Commissioned – the script is finished in three to five months.")); }, 120, 24), Film.Free(t)));
                    break;
                case "why": UiKit.Label(top, "<b>" + Loc.T($"Prognose für „{_p.Title}“: So kommt sie zustande", $"Outlook for \"{_p.Title}\": how it adds up") + "</b>", 15); WhyView(body); break;
                case "pmusic": case "pcameo": ProjPick(body, top); break;
                default: _pick = ""; Rebuild(); break;
            }
        }

        int _bossRole;
        void BossRoleBar(RectTransform body)
        {
            var row = UiKit.HBox(body, 30, 8);
            UiKit.Dropdown(row, new[] { Film.RoleName(0), Film.RoleName(4) }, _bossRole == 0 ? 0 : 1, v => { _bossRole = v == 0 ? 0 : 4; Rebuild(); }, 220);
        }

        void CastView(RectTransform body, RectTransform top, bool anim)
        {
            UiKit.Label(top, "<b>" + Loc.T($"Besetzung für „{_p.Title}“", $"Cast of \"{_p.Title}\"") + "</b>  " + Loc.T($"Hauptrollen {Cinema.Count(_p, 0)}/{Cinema.MaxLead} · Nebenrollen {Cinema.Count(_p, 1)}/{Cinema.MaxSupport} · Gastauftritte {Cinema.Count(_p, 2)}/{Cinema.MaxCameo} · Gagen <b>{G.MoneyShort(Cinema.CastTotal(_p))}</b> · Chemie: {Cinema.ChemistryText(_p)}",
                $"Leads {Cinema.Count(_p, 0)}/{Cinema.MaxLead} · supporting {Cinema.Count(_p, 1)}/{Cinema.MaxSupport} · cameos {Cinema.Count(_p, 2)}/{Cinema.MaxCameo} · fees <b>{G.MoneyShort(Cinema.CastTotal(_p))}</b> · chemistry: {Cinema.ChemistryText(_p)}"), 14);
            CastChips(body, anim);
            TalentList(body, 2, _p.Genre, anim, t => Cinema.FeeOf(t.Id, 0, anim) * Cinema.FeeScale(_p), Loc.T("Gage (Haupt)", "Fee (lead)"), (r, t) =>
            {
                var cur = _p.Cast.FirstOrDefault(x => x.Id == t.Id);
                if (cur != null) { UiKit.Button(r, _kindName(cur.Kind) + " ✕", () => { _p.Cast.Remove(cur); _p.Out.Add(cur.Id); Rebuild(); }, 180, 24, Loc.T("Aus der Besetzung nehmen", "Remove from the cast")); return; }
                for (int k = 0; k < 3; k++)
                {
                    int kind = k;
                    var b = UiKit.Button(r, k == 0 ? Loc.T("Haupt", "Lead") : k == 1 ? Loc.T("Neben", "Supp.") : Loc.T("Gast", "Cameo"), () => { _p.Cast.Add(new CastSlot { Id = t.Id, Kind = kind }); Rebuild(); }, 58, 24, _kindName(k) + ": " + G.MoneyShort(Cinema.FeeOf(t.Id, k, anim) * Cinema.FeeScale(_p)));
                    UiKit.SetInteractable(b, Cinema.Count(_p, k) < (k == 0 ? Cinema.MaxLead : k == 1 ? Cinema.MaxSupport : Cinema.MaxCameo) && (k > 0 || Film.Free(t)));
                }
            });
        }

        void CastChips(Transform parent, bool anim, int perRow = 7, float width = 180)
        {
            var l = _p.Cast.OrderBy(x => x.Kind).ToList();
            for (int i = 0; i < l.Count; i += perRow)
            {
                var row = UiKit.HBox(parent, 26, 4);
                foreach (var s in l.Skip(i).Take(perRow))
                {
                    var ss = s; var t = Film.Tal(s.Id); bool busy = s.Kind == 0 && !Film.Free(t); string name = (s.Kind == 0 ? "★ " : s.Kind == 2 ? "(" : "") + Film.TalName(s.Id) + (s.Kind == 2 ? ")" : "");
                    UiKit.Button(row, (busy ? Tbl.Red(name) : name) + " ✕", () => { _p.Cast.Remove(ss); _p.Out.Add(ss.Id); Rebuild(); }, width, 24, _kindName(s.Kind) + ", " + G.MoneyShort(Cinema.FeeOf(s.Id, s.Kind, anim) * Cinema.FeeScale(_p)) + (busy ? Loc.T($", gebunden bis {G.MonthYear(t.BusyUntil)}", $", booked until {G.MonthYear(t.BusyUntil)}") : "") + Loc.T(" – Klick entfernt", " – click to remove"));
                }
            }
        }

        // ================================================================== Studio & Chef
        void StudioTab(RectTransform body)
        {
            if (!Film.HasStudio)
            {
                UiKit.Scroll(body, out var f, 4);
                UiKit.Header(f, Loc.T("Eigenes Filmstudio", "Own film studio"), "iconMoCap1");
                FoundStudio(f);
                return;
            }
            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var l = UiKit.ScrollCol(cols, 650, 0); var r = UiKit.ScrollCol(cols);
            var s = F.Studio;
            UiKit.Header(l, s.Name + (s.BoughtFrom != "" ? Loc.T(" (übernommen)", " (acquired)") : ""), "iconMoCap1");
            UiKit.KV(l, Loc.T("Ausbaustufe", "Level"), Loc.T($"{s.Level} von {Film.MaxLevel} – {Film.OwnRunning} von {Film.Capacity} Produktionen laufen", $"{s.Level} of {Film.MaxLevel} – {Film.OwnRunning} of {Film.Capacity} productions running"), 200);
            UiKit.KV(l, Loc.T("Ruf", "Reputation"), $"{s.Reputation:0} / 100", 200, 14, Loc.T("Hits und Preise heben ihn, Flops senken ihn. Bestimmt Qualität, Reichweite, Koproduktionen und wer Verträge unterschreibt.", "Hits and awards raise it, flops lower it. Drives quality, reach, co-productions and who signs contracts."));
            UiKit.KV(l, Loc.T($"Einnahmen / Kosten {G.Year}", $"Income / costs {G.Year}"), G.MoneyShort(F.YearIncome) + " / " + G.MoneyShort(F.YearCost) + "   " + G.Colored(G.MoneyShort(F.YearIncome - F.YearCost), F.YearIncome - F.YearCost), 200);
            UiKit.KV(l, Loc.T("Investiert / Kinoeinnahmen gesamt", "Invested / box office total"), G.MoneyShort(s.Invested) + " / " + G.MoneyShort(F.BoxOfficeTotal), 200);
            UiKit.KV(l, Loc.T("Fixkosten im Monat", "Fixed costs a month"), G.MoneyShort(Film.Overhead() + Enumerable.Range(0, 3).Sum(Cinema.DeptMonthly) + Cinema.AnimHeadMonthly() + C.Boss.Salary / 12), 200);
            if (s.Level < Film.MaxLevel) UiKit.Button(l, Loc.T($"Ausbauen auf Stufe {s.Level + 1} ({G.MoneyShort(Film.UpgradeCost())})", $"Expand to level {s.Level + 1} ({G.MoneyShort(Film.UpgradeCost())})"), () => Result(Film.Upgrade(), Loc.T("Studio ausgebaut.", "Studio expanded.")), 340, 30,
                Loc.T("Zwei Produktionen mehr gleichzeitig, mehr Reichweite, höhere Gemeinkosten.", "Two more productions at a time, more reach, higher overhead."));
            if (C.StrikeUntil >= G.Now) UiKit.Para(l, Tbl.Red(Loc.T($"{C.StrikeName} bis {G.DateOf(C.StrikeUntil)}", $"{C.StrikeName} until {G.DateOf(C.StrikeUntil)}")), 13);

            UiKit.Header(l, Loc.T("Abteilungen", "Departments"), "iconPersonal");
            string[] info =
            {
                Loc.T("Zeichentrick, Stop-Motion, Anime und später Computeranimation im eigenen Haus: je Stufe zwei eigene Projektplätze, 6 % günstiger, 6 % schneller, bessere Filme.", "Hand-drawn, stop motion, anime and later computer animation in-house: two project slots per level, 6% cheaper, 6% faster, better films."),
                Loc.T("Effekte für Action, Sci-Fi, Fantasy und Superhelden: je Stufe 5 % günstiger und bessere Kritiken. Ab 2019 mit moderner eigener Engine: virtuelle Kulissen.", "Effects for action, sci-fi, fantasy and superheroes: 5% cheaper and better reviews per level. From 2019 with a modern own engine: virtual sets."),
                Loc.T("Eigener Verleih: je Stufe 5 % mehr Zuschauer, 1,5 Punkte mehr Anteil an der Kinokasse und mehr Geld aus der Bibliothek.", "Own distribution: 5% more viewers, 1.5 points more of the box office and more library income per level."),
            };
            for (int d = 0; d < 3; d++)
            {
                int dd = d, lv = Cinema.DeptLevel(d);
                var row = UiKit.Row(l, 34, null, false, info[d]);
                UiKit.Label(row, "<b>" + Cinema.DeptName(d) + "</b>", 13, 190);
                UiKit.Label(row, lv == 0 ? Tbl.Gray(Loc.T("gibt es noch nicht", "not founded yet")) : Loc.T($"Stufe {lv}/3 · {G.MoneyShort(Cinema.DeptMonthly(d))}/Monat", $"level {lv}/3 · {G.MoneyShort(Cinema.DeptMonthly(d))}/month"), 13, 190);
                if (lv < 3) UiKit.Button(row, (lv == 0 ? Loc.T("Gründen ", "Found ") : Loc.T("Ausbauen ", "Expand ")) + $"({G.MoneyShort(Cinema.DeptUpgradeCost(d))})", () => Result(Cinema.UpgradeDept(dd), Loc.T("Abteilung ausgebaut.", "Department expanded.")), 165, 26);
                if (lv > 0) Confirm(row, "dept" + d, "✕", () => Result(Cinema.CloseDept(dd), Loc.T("Abteilung geschlossen.", "Department closed.")), 40, 26, Loc.T("Abteilung schließen", "Close the department"));
            }
            if (C.Anim > 0)
            {
                UiKit.KV(l, Loc.T("Animation: Projekte / Erfahrung", "Animation: projects / experience"), $"{Cinema.AnimRunning}/{Cinema.AnimSlots} · {C.AnimXp:0} / 100", 240);
                var row = UiKit.HBox(l, 30, 8);
                UiKit.Label(row, Loc.T("Leitung", "Head"), 14, 240);
                UiKit.Label(row, C.AnimHead >= 0 ? "<b>" + Film.TalName(C.AnimHead) + "</b> " + Tbl.Gray(G.MoneyShort(Cinema.AnimHeadMonthly()) + Loc.T("/Monat", "/month")) : Tbl.Gray(Loc.T("niemand", "nobody")), 13, 220);
                UiKit.Button(row, Loc.T("Wählen", "Choose"), () => OpenPick("animhead"), 100, 26);
                if (C.AnimHead >= 0) UiKit.Button(row, "✕", () => Result(Cinema.SetAnimHead(null), Loc.T("Posten frei.", "Post vacated.")), 36, 26);
                UiKit.Toggle(l, Loc.T($"Freie Animatoren für andere Studios arbeiten lassen (etwa {G.MoneyShort(Cinema.JobIncome(0))}/Monat)", $"Hire out idle animators to other studios (about {G.MoneyShort(Cinema.JobIncome(0))}/month)"), C.AnimJobs, v => C.AnimJobs = v, 560);
            }
            if (C.Vfx > 0)
            {
                UiKit.KV(l, Loc.T("Effekte: Erfahrung", "Effects: experience"), $"{C.VfxXp:0} / 100", 240);
                UiKit.Toggle(l, Loc.T($"Effekte auch für andere Studios machen (etwa {G.MoneyShort(Cinema.JobIncome(1))}/Monat)", $"Also make effects for other studios (about {G.MoneyShort(Cinema.JobIncome(1))}/month)"), C.VfxJobs, v => C.VfxJobs = v, 560);
            }
            if (C.JobsTotal > 0) UiKit.KV(l, Loc.T("Aufträge: dieses Jahr / gesamt", "Jobs: this year / total"), G.MoneyShort(C.JobsYear) + " / " + G.MoneyShort(C.JobsTotal), 240);

            // --- Chef
            var b = C.Boss; var t = Cinema.BossT();
            UiKit.Header(r, Loc.T("Studiochef", "Studio head"), "iconPersonal");
            if (t == null)
            {
                UiKit.Para(r, Loc.T("Setze jemanden aus Regie oder Produktion an die Spitze. Der Chef hebt die Qualität aller Filme, macht Ergebnisse berechenbarer, drückt Gagen und kann auf Wunsch selbst Filme vorschlagen oder drehen.", "Put someone from directing or producing at the top. The head lifts all your films, makes results more predictable, lowers fees and can propose or shoot films on their own."), 13);
                UiKit.Button(r, Loc.T("Studiochef aussuchen", "Choose a studio head"), () => OpenPick("boss"), 260, 34);
            }
            else
            {
                int age = Film.AgeOf(t);
                UiKit.KV(r, Loc.T("Name", "Name"), "<b>" + t.Name + "</b>" + (age > 0 ? Tbl.Gray($" ({age})") : ""), 200);
                UiKit.KV(r, Loc.T("Können / Bekanntheit", "Skill / fame"), $"{t.Skill:0} / {t.Fame:0}   " + Tbl.Gray(Cinema.TagText(Film.TagsOf(t))), 200);
                UiKit.KV(r, Loc.T("Vertrag", "Contract"), Loc.T($"bis {G.MonthYear(b.UntilWeek)}, {G.MoneyShort(b.Salary)} im Jahr", $"until {G.MonthYear(b.UntilWeek)}, {G.MoneyShort(b.Salary)} a year"), 200);
                UiKit.KV(r, Loc.T("Filme unter dieser Leitung", "Films under this head"), b.Films.ToString(), 200);
                DropRow(r, Loc.T("Aufgabe", "Task"), new[] { Loc.T("Leitet nur (du planst alle Filme)", "Only leads (you plan all films)"), Loc.T("Schlägt Filme vor", "Proposes films"), Loc.T("Dreht selbstständig im Jahresbudget", "Shoots on their own within the yearly budget") }, b.Mode, v => { b.Mode = v; Rebuild(); }, 200, 360);
                DropRow(r, Loc.T("Ausrichtung", "Direction"), Enumerable.Range(0, 6).Select(Cinema.StrategyName).ToList(), b.Strategy, v => { b.Strategy = v; Rebuild(); }, 200, 360);
                UiKit.Toggle(r, Loc.T("Darf am Set allein entscheiden (Drehtagebuch)", "May decide alone on set (production diary)"), b.SetAuto, v => b.SetAuto = v, 420);
                if (b.Mode > 0)
                {
                    float max = (float)(1200 * CpiIdx);
                    SliderRow(r, Loc.T("Budget pro Jahr", "Budget per year"), 1, Math.Max(10, max), (float)(b.BudgetYear / 1e6), true, v => G.MoneyShort(v * 1e6), v => b.BudgetYear = v * 1e6, 200, 260);
                    UiKit.KV(r, Loc.T("Davon verplant", "Already planned"), G.MoneyShort(b.SpentYear), 200);
                }
                var row = UiKit.HBox(r, 32, 8);
                UiKit.Button(row, Loc.T("Lass dir einen Film vorschlagen", "Ask for a film idea"), () =>
                {
                    var p = Cinema.AutoPackage(b.Strategy, Math.Max(b.BudgetYear, 5e6 * CpiIdx));
                    if (p == null) { Notify(Loc.T("Gerade passt nichts zu Budget und Ausrichtung.", "Nothing fits the budget and direction right now.")); return; }
                    _p = p; _before = null; Tab = 1; Rebuild(); Notify(Loc.T($"{t.Name} schlägt vor: „{p.Title}“. Du kannst alles noch ändern.", $"{t.Name} suggests: \"{p.Title}\". You can still change everything."), true);
                }, 280, 30, Loc.T("Der Vorschlag landet im Reiter „Neuer Film“, dort kannst du ihn anpassen und starten.", "The idea opens in the \"New film\" tab where you can adjust and start it."));
                UiKit.Button(row, Loc.T("Ablösen …", "Replace …"), () => OpenPick("boss"), 110, 30);
                Confirm(row, "fireboss", Loc.T($"Entlassen ({G.MoneyShort(Cinema.FireCost())})", $"Dismiss ({G.MoneyShort(Cinema.FireCost())})"), () => Result(Cinema.FireBoss(), Loc.T("Der Chefposten ist frei.", "The top job is vacant.")), 200, 30);
            }

            UiKit.Header(r, Loc.T("Verträge über mehrere Filme", "Multi-film contracts"), "iconLizenzBuch");
            var deals = C.Deals.Where(d => Cinema.DealOf(d.TalentId) == d).OrderBy(d => d.UntilWeek).ToList();
            if (deals.Count == 0) UiKit.Para(r, Tbl.Gray(Loc.T("Noch keine. Im Reiter „Talente“ bindest du Leute für drei oder fünf Filme: 22 % günstiger, und die Gage bleibt eingefroren, auch wenn sie berühmt werden.", "None yet. In the \"Talent\" tab you sign people for three or five films: 22% cheaper, and the fee stays frozen even if they become famous.")), 12);
            foreach (var d in deals)
            {
                var row = Tbl.Row(r);
                Tbl.Cell(row, "<b>" + Film.TalName(d.TalentId) + "</b>", 220);
                Tbl.Cell(row, Loc.T($"noch {d.Films - d.Used} von {d.Films} Filmen", $"{d.Films - d.Used} of {d.Films} films left"), 150);
                Tbl.Cell(row, G.MoneyShort(d.Fee) + Loc.T(" pro Film", " per film"), 130);
                Tbl.Cell(row, Tbl.Gray(Loc.T("bis ", "until ") + G.MonthYear(d.UntilWeek)), 110);
            }
        }

        // ================================================================== Neuer Film
        static readonly int[] Srcs = { 1, 2, 3, 0 };
        static string SrcName(int s) => s == 0 ? Loc.T("Spielmarke verfilmen", "Adapt a game brand") : s == 1 ? Loc.T("Drehbuch (neue Idee)", "Script (new idea)") : s == 2 ? Loc.T("Gekaufte Filmrechte & Klassiker", "Bought film rights & classics") : Loc.T("Eigene Filmmarke (Fortsetzung, Neustart, Teamfilm)", "Own film brand (sequel, reboot, team film)");

        /// <param name="prev">Fortsetzung genau dieses Films; sonst zählt der letzte Teil der Marke.</param>
        /// <param name="reboot">Neustart: Die alte Besetzung bleibt draußen.</param>
        void SetSource(int src, int id = -1, string key = "", Adaptation prev = null, bool reboot = false)
        {
            var o = _p.PrevId >= 0 && _before != null ? _before : _p;
            _p = new FilmPackage { Src = src, Level = o.Level, Mkt = o.Mkt, Format = src == 0 && G.Year < Adaptations.FormatFrom[o.Format] ? 0 : o.Format, Style = o.Style, Loc = o.Loc, China = o.China, Dub = o.Dub, Director = o.Director, Writer = o.Writer, Composer = o.Composer, Producer = o.Producer, Cast = o.Cast, Parts = o.Parts, Dates = o.Dates };
            if (o.PropKey == key && key != "") _p.Subs = o.Subs;
            if (src == 0) _p.IpId = id; else if (src == 1) _p.ScriptId = id; else if (src == 2) _p.PropKey = key; else _p.BrandId = id;
            var sp = Cinema.Script(_p.ScriptId); if (sp != null && sp.WriterId >= 0) _p.Writer = sp.WriterId;
            _p.Genre = Cinema.DefaultGenre(_p); _p.Tone = Cinema.Gen(_p.Genre).Tone; _p.Title = Cinema.DefaultTitle(_p);
            _p.Fidelity = src == 2 ? 2 : 1;
            if (_p.Parts > 1) Cinema.SuggestSubs(_p);
            if (reboot && Cinema.CanReboot(_p))
            {
                if (o.PrevId >= 0) { _p.Cast = new List<CastSlot>(); _p.Director = _p.Writer = _p.Composer = _p.Producer = -1; }   // vom Vorgänger geerbt
                Cinema.StartOver(_p); return;
            }
            prev = prev ?? Cinema.LastOf(_p);
            if (prev == null) return;
            _before = o; Cinema.TakeOver(_p, prev); _p.Title = Cinema.DefaultTitle(_p);
        }

        /// <summary>Direkt mit einem Stoff in die Planung springen.</summary>
        void Plan(int src, int id = -1, string key = "", Adaptation prev = null, bool reboot = false) { SetSource(src, id, key, prev, reboot); _proj = -1; Tab = 1; SetPref("tab", 1); _pick = ""; Rebuild(); }

        bool SourceRows(Transform c)
        {
            DropRow(c, Loc.T("Stoff", "Material"), Srcs.Select(SrcName).ToList(), Array.IndexOf(Srcs, _p.Src), v => { SetSource(Srcs[v]); Rebuild(); }, 170, 440);
            switch (_p.Src)
            {
                case 0:
                {
                    var ips = Adaptations.MyIps().OrderByDescending(Adaptations.IpScore).Concat(Film.RightsIps()).ToList();
                    if (ips.Count == 0) { UiKit.Para(c, Tbl.Gray(Loc.T("Keine Marke verfügbar – eigene Spiele veröffentlichen oder Filmrechte kaufen.", "No brand available – release own games or buy film rights.")), 13); return false; }
                    if (!ips.Any(x => x.myID == _p.IpId)) SetSource(0, ips[0].myID);
                    DropRow(c, Loc.T("Marke", "Brand"), ips.Select(x => $"{x.GetIpName()} ({Adaptations.IpScore(x):0})" + (x.ownerID != G.PlayerId ? Loc.T(" · Filmrechte", " · film rights") : "")).ToList(), ips.FindIndex(x => x.myID == _p.IpId), v => { SetSource(0, ips[v].myID); Rebuild(); }, 170, 440);
                    LineRows(c);
                    break;
                }
                case 1:
                {
                    var l = Cinema.MyScripts(true).Concat(Cinema.MarketScripts()).ToList();
                    if (l.Count == 0) { UiKit.Para(c, Tbl.Gray(Loc.T("Gerade gibt es keine Drehbücher.", "No scripts right now.")), 13); return false; }
                    if (!l.Any(x => x.Id == _p.ScriptId)) SetSource(1, l[0].Id);
                    DropRow(c, Loc.T("Drehbuch", "Script"), l.Select(s => s.Title + Tbl.Gray($"  {Cinema.GenreName(s.Genre)} · {s.Quality:0}/{s.Commercial:0} · " + (s.Owned ? Loc.T("gehört dir", "yours") : G.MoneyShort(s.Price)))).ToList(), l.FindIndex(x => x.Id == _p.ScriptId), v => { SetSource(1, l[v].Id); Rebuild(); }, 170, 440);
                    var sp = Cinema.Script(_p.ScriptId);
                    if (sp != null) UiKit.Para(c, "<i>" + Cinema.Logline(sp) + "</i>  " + Tbl.Gray(Loc.T($"Qualität {sp.Quality:0} · Publikumsnähe {sp.Commercial:0}", $"quality {sp.Quality:0} · audience appeal {sp.Commercial:0}")), 13);
                    break;
                }
                case 2:
                {
                    var l = Cinema.FreshProps().ToList();
                    if (l.Count == 0) { UiKit.Para(c, Tbl.Gray(Loc.T("Keine unverfilmte Vorlage übrig. Neue gibt es im Reiter „Filmrechte“, Fortsetzungen unter „Eigene Filmmarke“.", "No unfilmed property left. Buy new ones in the \"Film rights\" tab; sequels are under \"Own film brand\".")), 13); return false; }
                    if (!l.Any(x => x.Key == _p.PropKey)) SetSource(2, -1, l[0].Key);
                    DropRow(c, Loc.T("Vorlage", "Property"), l.Select(p => p.Name + Tbl.Gray($"  {Loc.T("Stärke", "strength")} {p.Strength:0} · " + RightText(p))).ToList(), l.FindIndex(x => x.Key == _p.PropKey), v => { SetSource(2, -1, l[v].Key); Rebuild(); }, 170, 440);
                    break;
                }
                default:
                {
                    var l = Cinema.UsableBrands().Where(b => b.Entries > 0 && (b.PropKey == "" || Cinema.CanFilm(b.PropKey, 1))).ToList();
                    if (l.Count == 0) { UiKit.Para(c, Tbl.Gray(Loc.T("Noch keine eigene Filmmarke. Jeder Film nach Drehbuch oder Filmrechten begründet eine.", "No own film brand yet. Every film based on a script or film rights creates one.")), 13); return false; }
                    if (!l.Any(x => x.Id == _p.BrandId)) SetSource(3, l[0].Id);
                    DropRow(c, Loc.T("Filmmarke", "Film brand"), l.Select(b => b.Name + Tbl.Gray(Loc.T($"  Zugkraft {Cinema.BrandPull(b):0} · {b.Entries} Film(e)", $"  pull {Cinema.BrandPull(b):0} · {b.Entries} film(s)"))).ToList(), l.FindIndex(x => x.Id == _p.BrandId), v => { SetSource(3, l[v].Id); Rebuild(); }, 170, 440);
                    LineRows(c); if (_p.Reboot) break;
                    var br = Cinema.Brand(_p.BrandId);
                    if (br != null && br.Fatigue > 15) UiKit.Para(c, Tbl.Red(Loc.T($"Ermüdung {br.Fatigue:0}: Eine längere Pause täte der Reihe gut.", $"Fatigue {br.Fatigue:0}: a longer break would help the series.")), 12);
                    if (br != null && Cinema.Wear(br) >= 5) UiKit.Para(c, Tbl.Red(Loc.T($"Die Reihe nutzt sich ab (−{Cinema.Wear(br):0} Zugkraft). Eine lange Pause hilft, ein Neustart fängt wieder bei null an.", $"The series is wearing out (−{Cinema.Wear(br):0} pull). A long break helps, a reboot starts from zero again.")), 12);
                    if (br != null && br.Stars.Count > 0) UiKit.Para(c, Tbl.Gray(Loc.T("Stammbesetzung: ", "Regular cast: ") + string.Join(", ", br.Stars.Select(Film.TalName)) + Loc.T(" – Umbesetzungen ärgern Fans.", " – recasting annoys fans.")), 12);
                    break;
                }
            }
            return true;
        }

        void TeamRows(Transform c)
        {
            var cand = Cinema.TeamCandidates(_p).ToList();
            _p.TeamUp.RemoveAll(id => !cand.Any(b => b.Id == id));
            if (cand.Count == 0) return;
            UiKit.Label(c, "<b>" + Loc.T("Teamfilm: Wer ist noch dabei?", "Team film: who else joins?") + "</b>" + Tbl.Gray(Loc.T("  Figuren mit eigenem Film ziehen viel mehr Zuschauer (das Avengers-Prinzip).", "  characters with their own film draw far more viewers (the Avengers principle).")), 13);
            for (int i = 0; i < cand.Count; i += 3)
            {
                var row = UiKit.HBox(c, 24, 6);
                foreach (var b in cand.Skip(i).Take(3))
                {
                    int id = b.Id;
                    UiKit.Toggle(row, b.Name + (b.Entries > 0 ? " ★" : ""), _p.TeamUp.Contains(id), v => { if (v && !_p.TeamUp.Contains(id)) _p.TeamUp.Add(id); else if (!v) _p.TeamUp.Remove(id); if (_p.Src == 3) _p.Title = Cinema.DefaultTitle(_p); Rebuild(); }, 205);
                }
            }
        }

        void PersonRow(Transform c, string label, string what, int id, bool optional, Action clear)
        {
            var t = Film.Tal(id);
            bool busy = t != null && (what == "director" || what == "writer") && Cinema.Blockers(_p).Contains(t);
            var row = UiKit.HBox(c, busy ? 38 : 28, 8);
            UiKit.Label(row, label, 14, 170);
            string txt = t == null ? (optional ? Tbl.Gray(Loc.T("niemand", "nobody")) : Tbl.Red(Loc.T("fehlt noch", "missing"))) : "<b>" + t.Name + "</b> " + Tbl.Gray(Loc.T($"Können {t.Skill:0} · {G.MoneyShort((what == "writer" ? Cinema.WriterFee(_p) : Cinema.FeeOf(id, -1)) * Cinema.FeeScale(_p))}", $"skill {t.Skill:0} · {G.MoneyShort((what == "writer" ? Cinema.WriterFee(_p) : Cinema.FeeOf(id, -1)) * Cinema.FeeScale(_p))}")) + (Cinema.Fit(id, _p.Genre, Cinema.Animated(_p)) > 0 ? Tbl.Green(" ✓") : "");
            if (busy) txt += "\n" + Tbl.Red(Loc.T($"gebunden bis {G.MonthYear(t.BusyUntil)}", $"booked until {G.MonthYear(t.BusyUntil)}"));
            UiKit.Label(row, txt, 13, 300);
            UiKit.Button(row, Loc.T("Wählen", "Choose"), () => OpenPick(what), 90, 26);
            if (t != null) UiKit.Button(row, "✕", () => { clear(); Rebuild(); }, 34, 26);
        }

        void NewTab(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var c = UiKit.ScrollCol(cols, 740, 0); var r = UiKit.ScrollCol(cols);
            UiKit.Header(c, Loc.T("Der Film", "The film"), "iconMoCap1");
            if (!SourceRows(c)) return;
            // Formular aufräumen: nur, was es gerade gibt
            if (G.Year < Cinema.ChinaFrom) _p.China = 0;
            var formats = Enumerable.Range(0, 4).Where(f => _p.Src != 0 || G.Year >= Adaptations.FormatFrom[f]).ToList();
            if (formats.Count == 0) formats.Add(0);
            if (!formats.Contains(_p.Format)) _p.Format = formats[0];
            if (_p.Format > 1) _p.Parts = 1;
            _p.Cast.RemoveAll(x => Film.Tal(x.Id) == null);
            var trow = UiKit.HBox(c, 30, 8);
            UiKit.Label(trow, _p.Parts > 1 ? Loc.T("Titel der Reihe", "Series title") : Loc.T("Titel", "Title"), 14, 170);
            UiKit.Input(trow, _p.Title, v => { _p.Title = v ?? ""; }, 440, 30, Cinema.DefaultTitle(_p));
            DropRow(c, Loc.T("Format", "Format"), formats.Select(Adaptations.FormatName).ToList(), formats.IndexOf(_p.Format), v => { _p.Format = formats[v]; Rebuild(); }, 170, 440);
            if (_p.Format <= 1) PartRows(c);
            if (_p.Src != 1) DropRow(c, Loc.T("Genre", "Genre"), Enumerable.Range(0, Cinema.Genres.Length).Select(g => Cinema.GenreName(g) + PopText(g)).ToList(), _p.Genre, v => { _p.Genre = v; _p.Tone = Cinema.Gen(v).Tone; Rebuild(); }, 170, 440);
            else UiKit.KV(c, Loc.T("Genre", "Genre"), Cinema.GenreName(_p.Genre) + PopText(_p.Genre), 170);
            var lv = new FilmPackage { Src = _p.Src, IpId = _p.IpId, Ip2 = _p.Ip2, ScriptId = _p.ScriptId, BrandId = _p.BrandId, PropKey = _p.PropKey, TeamUp = _p.TeamUp, Genre = _p.Genre, Format = _p.Format, Loc = _p.Loc, Style = _p.Style, Premium = _p.Premium, Dub = _p.Dub, Parts = _p.Parts, Dates = _p.Dates, PrevId = _p.PrevId, Reboot = _p.Reboot };
            DropRow(c, Loc.T("Größe", "Size"), Enumerable.Range(0, 5).Select(i => { lv.Level = i; return Adaptations.LevelName(i) + Tbl.Gray("  " + G.MoneyShort(Cinema.Budget(lv)) + (_p.Parts > 1 ? Loc.T(" je Film", " per film") : "")); }).ToList(), _p.Level, v => { _p.Level = v; Rebuild(); }, 170, 440);
            StartRows(c);
            if (Cinema.Animated(_p))
            {
                var st = Enumerable.Range(0, Cinema.Styles.Length).Where(Cinema.StyleOk).ToList(); if (!st.Contains(_p.Style)) _p.Style = st[0];
                DropRow(c, Loc.T("Stil", "Style"), st.Select(Cinema.StyleName).ToList(), st.IndexOf(_p.Style), v => { _p.Style = st[v]; Rebuild(); }, 170, 440);
                UiKit.Para(c, Tbl.Gray(Cinema.InAnimDept(_p) ? Loc.T("Entsteht in der eigenen Animationsabteilung (belegt keinen Studioplatz).", "Made in your own animation department (uses no studio slot).") : C.Anim > 0 ? _p.Parts > 1 ? Loc.T($"In der Animationsabteilung sind keine {_p.Parts} Plätze frei – die Filme belegen Studioplätze.", $"The animation department doesn't have {_p.Parts} free slots – the films use studio slots.") : Loc.T("Die Animationsabteilung ist voll – der Film belegt einen Studioplatz.", "The animation department is full – the film uses a studio slot.") : Loc.T("Ohne eigene Animationsabteilung teurer und langsamer.", "Pricier and slower without an own animation department.")), 12);
            }
            else
            {
                var lo = Enumerable.Range(0, Cinema.Locs.Length).Where(i => Cinema.LocOk(i, out _)).ToList(); if (!lo.Contains(_p.Loc)) _p.Loc = lo[0];
                DropRow(c, Loc.T("Drehort", "Location"), lo.Select(i => Cinema.LocName(i) + Tbl.Gray($"  {(Cinema.Locs[i].Cost - 1) * 100:+0;-0;±0} % " + Loc.T("Kosten", "cost") + (Cinema.Locs[i].Good.Contains(_p.Genre) ? Loc.T(" · passt zum Genre", " · fits the genre") : ""))).ToList(), lo.IndexOf(_p.Loc), v => { _p.Loc = lo[v]; Rebuild(); }, 170, 440);
            }
            DropRow(c, Loc.T("Ton", "Tone"), new[] { 0, 1, 2 }.Select(Adaptations.ToneName).ToList(), _p.Tone, v => { _p.Tone = v; Rebuild(); }, 170, 440);
            if (_p.Src == 0 || _p.Src == 2) DropRow(c, Loc.T("Werktreue", "Faithfulness"), new[] { 0, 1, 2 }.Select(Adaptations.FidelityName).ToList(), _p.Fidelity, v => { _p.Fidelity = v; Rebuild(); }, 170, 440);
            if (_p.Src == 0) UniverseRows(c); else TeamRows(c);

            UiKit.Header(c, Loc.T("Kreativteam", "Creative team"), "iconPersonal");
            PersonRow(c, Film.RoleName(0, _p.Format >= 2), "director", _p.Director, false, () => _p.Director = -1);
            PersonRow(c, Film.RoleName(1), "writer", _p.Writer, false, () => _p.Writer = -1);
            PersonRow(c, Film.RoleName(3), "composer", _p.Composer, true, () => _p.Composer = -1);
            PersonRow(c, Film.RoleName(4), "producer", _p.Producer, true, () => _p.Producer = -1);

            UiKit.Header(c, Loc.T("Besetzung", "Cast") + $" ({_p.Cast.Count})", "iconFans");
            var cr = UiKit.HBox(c, 32, 8);
            UiKit.Button(cr, Loc.T("Darsteller auswählen", "Choose actors"), () => OpenPick("cast"), 200, 30, Loc.T("Bis zu sechs Hauptrollen, zwölf Nebenrollen und acht Gastauftritte.", "Up to six leads, twelve supporting roles and eight cameos."));
            UiKit.Button(cr, Loc.T("Lücken automatisch füllen", "Fill gaps automatically"), () => { Cinema.AutoCast(_p, true); Rebuild(); }, 220, 30, Loc.T("Besetzt freie Plätze passend zu Genre, Größe und Budget. Deine Auswahl bleibt.", "Fills open slots to match genre, size and budget. Your picks stay."));
            if (_p.Cast.Count > 0) UiKit.Button(cr, Loc.T("Leeren", "Clear"), () => { _p.Cast.Clear(); Rebuild(); }, 90, 30);
            CastChips(c, Cinema.Animated(_p), 4, 172);
            SequelNote(c);

            UiKit.Header(c, Loc.T("Start & Partner", "Release & partners"), "iconMarketing");
            if (_p.Format <= 1)
            {
                double b = Cinema.Budget(_p);
                DropRow(c, Loc.T("Kinowerbung", "Film marketing"), Enumerable.Range(0, 5).Select(i => Cinema.MktName(i) + Tbl.Gray("  " + G.MoneyShort(b * Cinema.MktPct(i)) + (_p.Parts > 1 ? Loc.T(" je Film", " per film") : ""))).ToList(), _p.Mkt, v => { _p.Mkt = v; Rebuild(); }, 170, 440);
                if (G.Year >= Cinema.ChinaFrom)
                {
                    DropRow(c, "China", new[] { Loc.T("kein Start", "no release"), Loc.T("Importfilm (25 % der Kasse)", "import (25% of the box office)"), Loc.T("Koproduktion mit chinesischem Partner (40 %)", "co-production with a Chinese partner (40%)") }, _p.China, v => { _p.China = v; Rebuild(); }, 170, 440);
                    if (_p.China > 0 && (_p.Tone == 2 || _p.Genre == 8)) UiKit.Para(c, Tbl.Red(Loc.T("Harte Filme und Horror bekommen in China keine Freigabe.", "Mature films and horror don't get cleared in China.")), 12);
                }
                var o = UiKit.HBox(c, 26, 8);
                UiKit.Toggle(o, Cinema.PremiumName() + Tbl.Gray(" (+5 %)"), _p.Premium, v => { _p.Premium = v; Rebuild(); }, 210);
                UiKit.Toggle(o, Loc.T("Synchronisation", "Dubbing") + Tbl.Gray(" (+2 %)"), _p.Dub, v => { _p.Dub = v; Rebuild(); }, 210);
            }
            var offers = Cinema.CoOffers(_p);
            if (_p.CoShare > 0 && !offers.Any(x => x.Name == _p.CoName)) { _p.CoShare = 0; _p.CoName = ""; }
            var off = offers.FirstOrDefault(x => x.Name == _p.CoName);
            var names = new List<string> { Loc.T("– allein finanzieren –", "– finance alone –") };
            names.AddRange(offers.Select(x => x.Name + Tbl.Gray(Loc.T($"  bis {G.Pct(x.Max, 0)}", $"  up to {G.Pct(x.Max, 0)}") + (x.Reach > Film.StudioReach() ? Loc.T(" · bessere Reichweite", " · better reach") : ""))));
            DropRow(c, Loc.T("Koproduktion", "Co-production"), names, _p.CoShare > 0 ? offers.IndexOf(off) + 1 : 0, v => { if (v == 0) { _p.CoShare = 0; _p.CoName = ""; } else { _p.CoName = offers[v - 1].Name; _p.CoShare = Math.Min(0.25, offers[v - 1].Max); } Rebuild(); }, 170, 440);
            if (_p.CoShare > 0 && off != null)
            {
                _p.CoShare = Math.Min(_p.CoShare, off.Max);
                var steps = new[] { 0.1, 0.15, 0.2, 0.25, 0.3, 0.35, 0.4, 0.45, 0.5 }.Where(x => x <= off.Max + 0.001).ToList(); if (steps.Count == 0) steps.Add(off.Max);
                int si = steps.FindIndex(x => Math.Abs(x - _p.CoShare) < 0.026); if (si < 0) si = steps.Count - 1; _p.CoShare = steps[si];
                DropRow(c, Loc.T("Anteil des Partners", "Partner's share"), steps.Select(x => G.Pct(x, 0)).ToList(), si, v => { _p.CoShare = steps[v]; Rebuild(); }, 170, 200);
            }

            Summary(r);
        }

        static string PopText(int g) { double p = Cinema.GenrePop(g); return Tbl.Gray("  " + (p >= 1.12 ? Loc.T("sehr gefragt", "in high demand") : p >= 0.98 ? Loc.T("gefragt", "in demand") : p >= 0.83 ? Loc.T("normal", "average") : Loc.T("wenig gefragt", "low demand"))); }

        void UniverseRows(Transform c)
        {
            var u = F.Universes.FirstOrDefault(x => x.Ips.Contains(_p.IpId));
            if (u == null) { _p.UniverseId = -1; _p.Ip2 = -1; return; }
            DropRow(c, Loc.T("Universum", "Universe"), new List<string> { Loc.T("– eigenständig –", "– standalone –"), u.Name + Tbl.Gray(Loc.T($"  Vorfreude {u.Hype:0} · Ermüdung {u.Fatigue:0}", $"  hype {u.Hype:0} · fatigue {u.Fatigue:0}")) }, _p.UniverseId == u.Id ? 1 : 0, v => { _p.UniverseId = v == 1 ? u.Id : -1; _p.Ip2 = -1; Rebuild(); }, 170, 440);
            if (_p.UniverseId != u.Id) return;
            var partners = u.Ips.Where(i => i != _p.IpId && Adaptations.All.Any(a => a.Status == 2 && a.UniverseId == u.Id && a.IpGameId == i)).Select(G.Game).Where(g => g).ToList();
            if (partners.Count == 0) return;
            var opts = new List<string> { Loc.T("– kein Crossover –", "– no crossover –") };
            opts.AddRange(partners.Select(g => Loc.T("Crossover mit ", "Crossover with ") + g.GetIpName()));
            DropRow(c, "Crossover", opts, partners.FindIndex(g => g.myID == _p.Ip2) + 1, v => { _p.Ip2 = v == 0 ? -1 : partners[v - 1].myID; Rebuild(); }, 170, 440);
        }

        void Summary(Transform r)
        {
            UiKit.Header(r, Loc.T("Kosten", "Costs"), "iconInfo");
            double b = Cinema.Budget(_p), fees = Cinema.Fees(_p); int n = Cinema.PartsOf(_p);
            void K(string k, string v, string tip = null) => UiKit.KV(r, k, v, 210, 14, tip);
            K(Loc.T("Budget", "Budget"), (n > 1 ? n + " × " : "") + G.MoneyShort(b), n > 1 ? Loc.T("Je Film: 30 % jetzt, 40 % wenn sein Schnitt beginnt, 30 % zum Start. So kann der erste Teil die nächsten mitbezahlen.", "Per film: 30% now, 40% when its edit starts, 30% at release. That way the first part can help pay for the next ones.") : Loc.T("30 % jetzt, 40 % zur Halbzeit, 30 % zum Start", "30% now, 40% at midpoint, 30% at release"));
            K(Loc.T("Gagen", "Fees"), G.MoneyShort(fees), Loc.T("Sofort fällig. Davon Darsteller: ", "Due now. Cast: ") + G.MoneyShort(Cinema.CastTotal(_p)));
            if (_p.Format <= 1) K(Loc.T("Kinowerbung", "Film marketing"), G.MoneyShort(b * n * Cinema.MktPct(_p.Mkt)), Loc.T("Zum Start fällig", "Due at release"));
            double sc = Cinema.ScriptCost(_p); if (sc > 0) K(Loc.T("Drehbuch", "Script"), G.MoneyShort(sc));
            if (_p.CoShare > 0) K(Loc.T("Davon trägt der Partner", "Partner carries"), G.Pct(_p.CoShare, 0));
            double up = Cinema.Upfront(_p);
            K("<b>" + Loc.T("Deine Gesamtkosten", "Your total cost") + "</b>", "<b>" + G.MoneyShort(Cinema.Total(_p)) + "</b>");
            K(Loc.T("Jetzt fällig", "Due now"), "<b>" + G.MoneyShort(up) + "</b>");

            string err = Cinema.Check(_p);
            UiKit.Header(r, Loc.T("Erwartung", "Outlook"), "iconCharts");
            K(Loc.T("Zugkraft des Stoffs", "Pull of the material"), $"{Cinema.StrengthOf(_p):0} / 100");
            K(Loc.T("Zugkraft der Besetzung", "Pull of the cast"), $"{Film.EnsemblePower(_p.Cast) / 1.8 * 100:0} / 100", Loc.T("Der größte Name zählt voll, jeder weitere etwas weniger.", "The biggest name counts fully, each further one a little less."));
            K(Loc.T("Chemie der Hauptrollen", "Chemistry of the leads"), Cinema.ChemistryText(_p), Loc.T("Manche passen einfach zusammen. Wer schon einen Hit zusammen hatte, harmoniert besser. Die Leute aus „Der Herr der Ringe“ und „Der Hobbit“ verstehen sich untereinander immer gut.", "Some just click. People who had a hit together get along better. The people from The Lord of the Rings and The Hobbit always get along well with each other."));
            if (_p.Director >= 0 && _p.Writer >= 0)
            {
                var f = Cinema.Predict(_p);
                if (n > 1) UiKit.Para(r, Tbl.Gray(Loc.T($"Geld und Einspiel gelten für alle {n} Filme zusammen. Wie Teil 2 ankommt, hängt später auch davon ab, wie gut Teil 1 war.", $"Money and gross cover all {n} films together. How part two does will later also depend on how good part one was.")), 12);
                Outlook(r, f, _p.Format <= 1);
                Shorts(r, f.Q);
                UiKit.Button(r, Loc.T("Warum? Alle Gründe, Rechnung und Tipps", "Why? All reasons, sums and tips"), () => { _pick = "why"; Rebuild(); }, 380, 30, Loc.T("Zeigt Posten für Posten, wie Kritik, Publikum und Ergebnis entstehen und was am meisten bringen würde.", "Shows item by item how critics, audience and result come about and what would help most."));
                if (_p.Format <= 1)
                {
                    var shell = new Adaptation { Genre = _p.Genre, Format = _p.Format, Style = _p.Style, Tone = _p.Tone, China = _p.China, Dub = _p.Dub };
                    var reg = Cinema.RegionShares(shell); double sum = Math.Max(0.01, reg.Sum());
                    K(Loc.T("Kinomärkte", "Markets"), string.Join(" · ", Enumerable.Range(0, 5).Where(i => reg[i] > 0).Select(i => $"{Cinema.RegName(i)} {reg[i] / sum * 100:0} %")));
                }
            }
            else UiKit.Para(r, Tbl.Gray(Loc.T("Wähle Regie und Drehbuch, dann siehst du die Prognose.", "Pick a director and writer to see the outlook.")), 13);
            if (_p.Src == 2 || _p.Src == 3)
            {
                string key = _p.Src == 2 ? _p.PropKey : Cinema.Brand(_p.BrandId)?.PropKey ?? "";
                var pr = RealFilms.FindProp(key); var ri = Cinema.RightOf(key);
                if (pr != null && ri != null && !ri.Forever) UiKit.Para(r, Tbl.Gray(Loc.T($"Rechtevertrag: {pr.Royalty * 100:0.#} % der Kasse gehen an den Rechteinhaber, noch {ri.Films} Film(e). Mit Rechten „für immer“ entfällt die Beteiligung.", $"Rights deal: {pr.Royalty * 100:0.#}% of the box office goes to the owner, {ri.Films} film(s) left. Owning the rights outright removes the share.")), 12);
            }
            UiKit.Space(r, -1, 6);
            if (err != null) UiKit.Para(r, Tbl.Red(err), 13);
            var go = UiKit.BigButton(r, Loc.T("Produktion starten", "Start production"), "iconMoCap1", () =>
            {
                string e = Cinema.Start(_p);
                if (e == null) { _p = new FilmPackage(); Tab = 2; SetPref("tab", 2); }
                Result(e, Loc.T("Kamera läuft!", "Rolling!"));
            }, 320, 42);
            UiKit.SetInteractable(go, err == null);
        }
    }
}
