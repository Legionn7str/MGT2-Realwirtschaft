using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Entwicklerteams (seit 1.9): Übersicht, Raumzuordnung, Spiele je Team.</summary>
    public class TeamWindow : ModWindow
    {
        protected override string Title => Loc.T("Entwicklerteams", "Development teams");
        protected override string IconName => "iconPersonal";
        protected override Vector2 Size => new Vector2(1180, 800);

        int _confirmDelete = -1;
        static readonly long[] Reserves = { 0, 50_000, 100_000, 250_000, 500_000, 1_000_000, 5_000_000, 25_000_000 };

        protected override void Build(RectTransform body)
        {
            if (!Teams.On) { UiKit.Para(body, Tbl.Red(Loc.T("Entwicklerteams sind in diesem Spielstand aus.", "Development teams are off in this save.")), 14); return; }
            TabBar(body, new[] { Loc.T("Teams", "Teams"), Loc.T("Räume zuordnen", "Assign rooms"), Loc.T("Spiele der Teams", "Team games") });
            if (Tab == 1) BuildRooms(body);
            else if (Tab == 2) BuildGames(body);
            else BuildTeams(body);
        }

        // ------------------------------------------------------------------ Teams
        void BuildTeams(RectTransform body)
        {
            var top = UiKit.HBox(body, 36, 10);
            UiKit.Button(top, Loc.T("+ Neues Team", "+ New team"), () => { Teams.Create(); Rebuild(); }, 200, 34);
            UiKit.Button(top, Loc.T("Räume zuordnen", "Assign rooms"), () => SetTab(1), 200, 34);
            int teams = Teams.All.Count;
            UiKit.Label(top, Tbl.Gray(Loc.T($"{teams} Team(s) · {Teams.All.Sum(Teams.MemberCount)} Mitarbeiter · {G.MoneyShort(Teams.All.Sum(Teams.MonthlyCost))} pro Monat",
                $"{teams} team(s) · {Teams.All.Sum(Teams.MemberCount)} staff · {G.MoneyShort(Teams.All.Sum(Teams.MonthlyCost))} per month")), 13, -1);

            UiKit.Scroll(body, out var c, 8);
            if (teams == 0)
            {
                UiKit.NoEntry(c, Loc.T("Noch keine Teams. Lege ein Team an und ordne ihm unter „Räume zuordnen“ einen Entwicklungsraum und die passenden Grafik-, Sound-, Motion-Capture- und QA-Räume zu.",
                    "No teams yet. Create a team and assign a development room plus matching graphics, sound, motion capture and QA rooms under \"Assign rooms\"."));
                Explain(c);
                return;
            }
            foreach (var t in Teams.All.ToList()) TeamCard(c, t);
            Explain(c);
        }

        void TeamCard(Transform parent, DevTeam t)
        {
            var col = Teams.Colors[G.Clamp(t.Color, 0, Teams.Colors.Length - 1)];
            var p = UiKit.Panel(parent, Color.Lerp(Color.white, col, 0.13f), 10);
            var rooms = Teams.RoomsOf(t);
            var tt = t;

            // Kopf: Farbe, Name, Automatik, Auflösen
            var head = UiKit.HBox(p, 34, 8);
            var sw = UiKit.Rect("Color", head); var swi = sw.gameObject.AddComponent<Image>(); swi.color = col; UiKit.LE(sw, 14, 30, 0, 0);
            UiKit.Input(head, t.Name, s => { if (!string.IsNullOrWhiteSpace(s)) tt.Name = s.Trim(); Rebuild(); }, 240, 32, Loc.T("Teamname", "Team name"));
            UiKit.Button(head, Loc.T("Farbe", "Colour"), () => { tt.Color = (tt.Color + 1) % Teams.Colors.Length; Rebuild(); }, 90, 32);
            UiKit.Toggle(head, Loc.T("Automatik", "Automation"), t.Auto, v => { tt.Auto = v; Rebuild(); }, 150, 30);
            UiKit.Label(head, "", 12, -1);
            UiKit.Button(head, _confirmDelete == t.Id ? Loc.T("Wirklich auflösen?", "Really disband?") : Loc.T("Auflösen", "Disband"), () =>
            {
                if (_confirmDelete == tt.Id) { Teams.Delete(tt); _confirmDelete = -1; Notify(Loc.T("Team aufgelöst – die Räume arbeiten normal weiter.", "Team disbanded – the rooms keep working as usual.")); }
                else _confirmDelete = tt.Id;
                Rebuild();
            }, 170, 32);

            // Kennzahlen
            var g = Teams.CurrentGame(t);
            string cur = g ? Loc.T($"entwickelt „{g.GetNameSimple()}“ ({g.GetProzentGesamt():0} %, {g.points_bugs:0} Bugs)", $"developing \"{g.GetNameSimple()}\" ({g.GetProzentGesamt():0}%, {g.points_bugs:0} bugs)") : Tbl.Gray(Loc.T("kein Spiel in Entwicklung", "no game in development"));
            UiKit.Label(p, $"<b>{Loc.T("Aktuell", "Now")}:</b> {cur}", 14);
            UiKit.Label(p, Loc.T($"{Teams.MemberCount(t)} Mitarbeiter · {rooms.Count} Räume · <b>{G.MoneyShort(Teams.MonthlyCost(t))}</b> pro Monat (Gehälter und Raumkosten) · Pakete bisher {G.MoneyShort(t.PackageSpend)}",
                $"{Teams.MemberCount(t)} staff · {rooms.Count} rooms · <b>{G.MoneyShort(Teams.MonthlyCost(t))}</b> per month (salaries and room costs) · packages so far {G.MoneyShort(t.PackageSpend)}"), 13);
            // Bilanz und Erfahrung (seit 1.10)
            int fin = t.Games.Count(x => x.Review > 0);
            if (fin > 0)
            {
                double ar = Teams.AvgResult(t);
                var xp = Teams.GenreXp(t).OrderByDescending(x => x.Value).Take(4).Select(x => G.GenreName(x.Key) + " " + x.Value);
                UiKit.Label(p, Loc.T($"{fin} fertige(s) Spiel(e) · Ø Wertung <b>{Teams.AvgReview(t):0} %</b> · Ø Ergebnis je Spiel ", $"{fin} finished game(s) · avg rating <b>{Teams.AvgReview(t):0}%</b> · avg result per game ") + G.Colored(G.MoneyShort(ar), ar)
                    + Tbl.Gray(Loc.T(" · Erfahrung: ", " · experience: ") + string.Join(", ", xp)), 13);
            }
            if (g)
            {
                double xb = Teams.XpBonus(t, g.maingenre, g.myID);
                if (xb > 0) UiKit.Label(p, Tbl.Gray(Loc.T($"Genre-Erfahrung: +{xb * 100:0} % Punkte für „{g.GetNameSimple()}“ beim Release.", $"Genre experience: +{xb * 100:0}% points for \"{g.GetNameSimple()}\" at release.")), 12);
            }
            if (!rooms.Any(r => r.typ == Teams.Dev))
                UiKit.Label(p, Tbl.Red(Loc.T("Dem Team fehlt ein Entwicklungsraum – ohne ihn startet nichts.", "The team has no development room – nothing starts without one.")), 13);
            if (!string.IsNullOrEmpty(t.LastNote) && G.Now - t.LastNoteWeek <= 2)
                UiKit.Label(p, "<color=#C06000>" + t.LastNote + "</color>", 13);

            // Räume
            foreach (var r in rooms)
            {
                var rr = r;
                var row = UiKit.HBox(p, 28, 8);
                UiKit.Icon(row, UiKit.Sprite(Teams.TypeIcon(r.typ)), 24);
                UiKit.Label(row, "<b>" + Teams.RoomName(r) + "</b>", 13, 230);
                UiKit.Label(row, Teams.TypeShort(r.typ), 12, 70);
                int m = Teams.Members(r);
                UiKit.Label(row, m > 0 ? Loc.T($"{m} Mitarb.", $"{m} staff") : Tbl.Red(Loc.T("niemand", "nobody")), 12, 90);
                UiKit.Label(row, Teams.Activity(r), 12, -1);
                UiKit.Button(row, "×", () => { Teams.Assign(rr, null); Rebuild(); }, 34, 26, Loc.T("Raum aus dem Team nehmen", "Remove room from team"));
            }
            if (rooms.Count == 0) UiKit.Label(p, Tbl.Gray(Loc.T("Noch keine Räume – unter „Räume zuordnen“ hinzufügen.", "No rooms yet – add them under \"Assign rooms\".")), 13);

            // Optionen
            var opt = UiKit.HBox(p, 32, 12);
            UiKit.Toggle(opt, Loc.T("Alle Pakete kaufen", "Buy all packages"), t.BuyPackages, v => { tt.BuyPackages = v; Rebuild(); }, 200, 28);
            UiKit.Toggle(opt, Loc.T("QA poliert nach Bugfix", "QA polishes after bugfixing"), t.QaPolish, v => { tt.QaPolish = v; Rebuild(); }, 240, 28);
            UiKit.Toggle(opt, Loc.T("Weitere Räume helfen mit", "Extra rooms support"), t.SupportRooms, v => { tt.SupportRooms = v; Rebuild(); }, 230, 28);
            var opt3 = UiKit.HBox(p, 32, 12);
            UiKit.Toggle(opt3, Loc.T("Nächstes Spiel anbieten (nach dem Release öffnet sich „Neues Spiel“ für den Entwicklungsraum)", "Offer next game (after release, \"New game\" opens for the development room)"), t.NextGamePrompt, v => { tt.NextGamePrompt = v; if (v) tt.PromptedAfter = -1; Rebuild(); }, 720, 28);
            var opt2 = UiKit.HBox(p, 32, 12);
            UiKit.Toggle(opt2, Loc.T($"Pleite-Bremse (ab {Teams.BrakeMonths} Monaten vor der Pleite keine Pakete)", $"Bankruptcy brake (no packages from {Teams.BrakeMonths} months before bankruptcy)"), t.BankruptcyBrake, v => { tt.BankruptcyBrake = v; Rebuild(); }, 520, 28);
            opt = opt2;
            UiKit.Label(opt, Loc.T("Rücklage:", "Reserve:"), 13, 80);
            int ri = Array.IndexOf(Reserves, t.MinCash); if (ri < 0) ri = 0;
            UiKit.Dropdown(opt, Reserves.Select(x => x == 0 ? Loc.T("auch im Minus", "even if negative") : G.MoneyShort(x)).ToList(), ri, i => { tt.MinCash = Reserves[i]; Rebuild(); }, 130, 30);

            // Spiele
            var done = t.Games.OrderByDescending(x => x.StartWeek).Take(6).ToList();
            if (done.Count > 0)
                UiKit.Label(p, Tbl.Gray(Loc.T("Spiele: ", "Games: ")) + string.Join(" · ", done.Select(x => x.Name + (x.Review > 0 ? $" ({x.Review} %)" : (x.GameId == t.CurrentGame ? Loc.T(" (läuft)", " (running)") : "")))), 12);
        }

        void Explain(Transform c)
        {
            UiKit.Header(c, Loc.T("So arbeiten Teams", "How teams work"), "iconInfo");
            UiKit.Para(c, Tbl.Gray(Loc.T(
                "Startet ein Entwicklungsraum des Teams ein Spiel, legen die anderen Räume selbst los: Grafik, Sound, Motion Capture und QA kaufen alle noch offenen Pakete (wie „Alles aktivieren“) und wechseln danach ins Polishing – die QA zuerst ins Bugfixing und erst bei null Bugs ins Polishing. Hat ein Team mehrere Räume eines Typs, unterstützen die weiteren den ersten. " +
                "Die Mod übernimmt nur Räume, die frei sind, warten, polieren, Bugs fixen oder unterstützen. Was du von Hand gestartet hast (Pakete, Forschung, Aufträge …), bleibt unangetastet. Mit der Rücklage „auch im Minus“ kauft das Team alle Pakete, auch wenn das Konto dadurch ins Minus rutscht. Ist eine Rücklage eingestellt, kauft es nur, was darüber bezahlbar ist; der Rest folgt, sobald Geld da ist.",
                "When a team's development room starts a game, the other rooms get going on their own: graphics, sound, motion capture and QA buy all open packages (like \"activate all\") and then switch to polishing – QA first to bugfixing and only at zero bugs to polishing. If a team has several rooms of one type, the extra ones support the first. " +
                "The mod only takes over rooms that are idle, waiting, polishing, bugfixing or supporting. Anything you started by hand (packages, research, contracts …) stays untouched. With the reserve set to \"even if negative\", the team buys all packages even if that pushes the account below zero. With a reserve set, it only buys what is affordable above it; the rest follows once money comes in.")), 12);
        }

        // ------------------------------------------------------------------ Räume zuordnen
        void BuildRooms(RectTransform body)
        {
            var rooms = Teams.AllRooms().ToList();
            if (rooms.Count == 0) { UiKit.NoEntry(body, Loc.T("Keine passenden Räume (Entwicklung, Grafik, Sound, Motion Capture, QA).", "No suitable rooms (development, graphics, sound, motion capture, QA).")); return; }
            var top = UiKit.HBox(body, 34, 10);
            UiKit.Button(top, Loc.T("+ Neues Team", "+ New team"), () => { Teams.Create(); Rebuild(); }, 200, 32);
            UiKit.Label(top, Tbl.Gray(Loc.T("Team rechts in der Zeile wählen. Der zuerst zugeordnete Raum eines Typs führt, weitere helfen ihm.", "Pick the team on the right of each row. The first room of a type assigned leads, further ones help it.")), 12, -1);
            var hrow = UiKit.HBox(body, 26, 8, TextAnchor.MiddleLeft, 8);
            UiKit.Label(hrow, "", 12, 26);
            SortHead(hrow, Loc.T("Raum", "Room"), 230, "rooms", 1);
            SortHead(hrow, Loc.T("Typ", "Type"), 150, "rooms", 2);
            SortHead(hrow, Loc.T("Mitarb.", "Staff"), 70, "rooms", 3, TextAnchor.MiddleRight);
            UiKit.Label(hrow, "<b>" + Loc.T("Tätigkeit", "Activity") + "</b>", 13, -1);
            SortHead(hrow, "Team", 200, "rooms", 4);
            UiKit.Scroll(body, out var c, 3);
            int key = SortKey("rooms", 2, out bool desc);
            IEnumerable<roomScript> ord =
                key == 1 ? Order(rooms, r => Teams.RoomName(r), !desc) :
                key == 3 ? Order(rooms, r => Teams.Members(r), desc) :
                key == 4 ? Order(rooms, r => Teams.TeamOf(r)?.Name ?? "~", !desc) :
                Order(rooms, r => Array.IndexOf(Teams.Types, r.typ) * 1_000_000_000L + r.myID, !desc);
            var names = new List<string> { Loc.T("– kein Team –", "– no team –") };
            names.AddRange(Teams.All.Select(t => t.Name));
            names.Add(Loc.T("+ neues Team", "+ new team"));
            foreach (var r in ord)
            {
                var rr = r;
                var team = Teams.TeamOf(r);
                Color? tint = team != null ? Color.Lerp(Color.white, Teams.Colors[G.Clamp(team.Color, 0, Teams.Colors.Length - 1)], 0.18f) : (Color?)null;
                var row = UiKit.Row(c, 32, null, false, null, tint);
                UiKit.Icon(row, UiKit.Sprite(Teams.TypeIcon(r.typ)), 24);
                UiKit.Label(row, Teams.RoomName(r), 13, 230);
                UiKit.Label(row, Teams.TypeName(r.typ), 12, 150);
                int m = Teams.Members(r);
                UiKit.Label(row, m > 0 ? m.ToString() : Tbl.Red("0"), 13, 70, TextAnchor.MiddleRight);
                UiKit.Label(row, Teams.Activity(r), 12, -1);
                int cur = team == null ? 0 : Teams.All.IndexOf(team) + 1;
                UiKit.Dropdown(row, names, cur, i =>
                {
                    if (i == 0) Teams.Assign(rr, null);
                    else if (i == names.Count - 1) Teams.Assign(rr, Teams.Create());
                    else Teams.Assign(rr, Teams.All[i - 1]);
                    Rebuild();
                }, 200, 28);
            }
        }

        // ------------------------------------------------------------------ Spiele der Teams
        void BuildGames(RectTransform body)
        {
            var all = Teams.All.SelectMany(t => t.Games.Select(x => new { T = t, G = x })).ToList();
            if (all.Count == 0) { UiKit.NoEntry(body, Loc.T("Die Teams haben noch keine Spiele entwickelt.", "The teams haven't developed any games yet.")); return; }
            var hrow = UiKit.HBox(body, 26, 8, TextAnchor.MiddleLeft, 8);
            SortHead(hrow, "Team", 170, "tgames", 1);
            SortHead(hrow, Loc.T("Spiel", "Game"), 260, "tgames", 2);
            SortHead(hrow, Loc.T("Start", "Start"), 120, "tgames", 3);
            SortHead(hrow, Loc.T("Fertig", "Done"), 120, "tgames", 4);
            SortHead(hrow, Loc.T("Wertung", "Rating"), 80, "tgames", 5, TextAnchor.MiddleRight);
            SortHead(hrow, Loc.T("Umsatz", "Revenue"), 120, "tgames", 6, TextAnchor.MiddleRight);
            SortHead(hrow, Loc.T("Pakete", "Packages"), 110, "tgames", 7, TextAnchor.MiddleRight);
            SortHead(hrow, Loc.T("Ergebnis", "Result"), 120, "tgames", 8, TextAnchor.MiddleRight);
            UiKit.Scroll(body, out var c, 3);
            int key = SortKey("tgames", 3, out bool desc);
            var ord =
                key == 1 ? Order(all, x => x.T.Name, !desc) :
                key == 2 ? Order(all, x => x.G.Name, !desc) :
                key == 4 ? Order(all, x => x.G.EndWeek, desc) :
                key == 5 ? Order(all, x => x.G.Review, desc) :
                key == 6 ? Order(all, x => Teams.Revenue(x.G), desc) :
                key == 7 ? Order(all, x => x.G.Packages, desc) :
                key == 8 ? Order(all, x => (double)Teams.Result(x.G), desc) :
                Order(all, x => x.G.StartWeek, desc);
            foreach (var x in ord)
            {
                var gid = x.G.GameId;
                var row = UiKit.Row(c, 30, () => Windows.GameInfo.Show(gid), false, null, Color.Lerp(Color.white, Teams.Colors[G.Clamp(x.T.Color, 0, Teams.Colors.Length - 1)], 0.12f));
                UiKit.Label(row, x.T.Name, 13, 170);
                UiKit.Label(row, "<b>" + x.G.Name + "</b>", 13, 260);
                UiKit.Label(row, G.DateOf(x.G.StartWeek), 12, 120);
                UiKit.Label(row, x.G.EndWeek >= 0 ? G.DateOf(x.G.EndWeek) : Tbl.Gray(Loc.T("läuft", "running")), 12, 120);
                UiKit.Label(row, x.G.Review > 0 ? x.G.Review + " %" : "–", 13, 80, TextAnchor.MiddleRight);
                UiKit.Label(row, G.MoneyShort(Teams.Revenue(x.G)), 13, 120, TextAnchor.MiddleRight);
                UiKit.Label(row, G.MoneyShort(x.G.Packages), 13, 110, TextAnchor.MiddleRight);
                long res = Teams.Result(x.G);
                UiKit.Label(row, x.G.EndWeek >= 0 ? G.Colored(G.MoneyShort(res), res) : "–", 13, 120, TextAnchor.MiddleRight);
            }
        }
    }
}
