using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>„Filmstudio“, sechster Teil (seit 1.21): Zeitfenster in der Planung und der Startplan über alle Filme.</summary>
    public partial class CineWindow
    {
        static string Months(int weeks) { int m = (int)Math.Round(weeks / 4.0); return m == 1 ? Loc.T("1 Monat", "1 month") : Loc.T($"{m} Monate", $"{m} months"); }
        static string TempoName(double pace) => pace < 0.85 ? Tbl.Red(Loc.T("sehr knapp", "very tight")) : pace < 0.97 ? Tbl.Red(Loc.T("knapp", "tight")) : pace <= 1.1 ? Loc.T("übliche Zeit", "usual time")
            : Tbl.Green(pace <= 1.6 ? Loc.T("entspannt", "relaxed") : Loc.T("sehr viel Zeit", "plenty of time"));

        /// <summary>Planung: Bis wann soll die Crew welchen Film fertig haben?</summary>
        void StartRows(Transform c)
        {
            int n = Cinema.PartsOf(_p), from = G.Now; bool film = _p.Format <= 1;
            while (_p.Dates.Count < Cinema.MaxParts) _p.Dates.Add(0);
            var plan = Cinema.Schedule(_p); var notes = new List<string>();
            for (int i = 0; i < n; i++)
            {
                int k = i, start = from; var s = plan[i]; bool later = i > 0;
                var months = Enumerable.Range(s.First / 4, Cinema.PlanMonths + 1).ToList();
                var opts = new List<string> { later ? Loc.T($"Ohne Vorgabe: ein Jahr nach {Cinema.PartLabel(i)} (etwa {G.MonthYear(start + s.Usual)})", $"No target: a year after {Cinema.PartLabel(i)} (about {G.MonthYear(start + s.Usual)})") : Loc.T($"Ohne Vorgabe: fertig etwa {G.MonthYear(start + s.Usual)}", $"No target: done about {G.MonthYear(start + s.Usual)}") };
                opts.AddRange(months.Select(m => { int w = Cinema.QuietWeek(m, s.First); return Loc.T("bis ", "by ") + G.MonthYear(w) + " · " + TempoName((w - start) / (double)s.Usual) + StartNote(w, film, -1); }));
                DropRow(c, n > 1 ? Loc.T("Zeitfenster ", "Time window ") + Cinema.PartLabel(i + 1) : Loc.T("Zeitfenster", "Time window"), opts, s.Fixed ? Math.Max(0, months.IndexOf(s.Week / 4)) + 1 : 0, v => { _p.Dates[k] = v == 0 ? 0 : months[v - 1]; Rebuild(); }, 170, 520);
                from = s.Week;
                if (!s.Fixed) continue;
                double q = Cinema.PaceQ(s.Pace, later), cost = (Cinema.PaceCost(s.Pace, later) - 1) * 100, risk = Cinema.SlipRisk(s.Pace, s.Slack, _p.Producer);
                string t = (n > 1 ? Cinema.PartLabel(i + 1) + ": " : "") + (later ? Loc.T($"Für Schnitt und Effekte bleiben {Months(s.Have)} (üblich {Months(s.Usual)})", $"{Months(s.Have)} for editing and effects (usually {Months(s.Usual)})") : Loc.T($"Die Crew hat {Months(s.Have)} (üblich {Months(s.Usual)})", $"The crew has {Months(s.Have)} (usually {Months(s.Usual)})"));
                t += Loc.T(". Kritik ", ". Critics ") + G.Colored(Pts(q), q) + Loc.T(", Publikum ", ", audience ") + G.Colored(Pts(q / 2), q) + Loc.T(", Kosten ", ", costs ") + $"+{cost:0} %.";
                if (s.Slack >= 4) t += " " + Tbl.Green(Loc.T($"{Months(s.Slack)} Luft für Pannen.", $"{Months(s.Slack)} of slack for mishaps."));
                if (risk >= 0.01) t += " " + (risk > 0.25 ? Tbl.Red(RiskText(risk)) : RiskText(risk));
                notes.Add(t);
            }
            foreach (string t in notes) UiKit.Para(c, t, 12);
            if (notes.Count == 0) UiKit.Para(c, Tbl.Gray(film ? Loc.T("Ohne Vorgabe arbeitet die Crew so lange wie üblich. Gib einen Monat vor, wenn der Film im Sommer, zu Weihnachten oder zusammen mit einem Spiel starten soll.", "Without a target the crew takes the usual time. Set a month if the film should open in summer, at Christmas or together with a game.") : Loc.T("Ohne Vorgabe arbeitet die Crew so lange wie üblich.", "Without a target the crew takes the usual time.")), 12);
            else UiKit.Para(c, Tbl.Gray(Loc.T("Die Crew arbeitet über das ganze Zeitfenster. Mehr Zeit hilft nur ein Stück weit: Ein Meisterwerk wird daraus erst mit gutem Drehbuch und Team.", "The crew works through the whole window. More time only helps so far: a masterpiece still takes a good script and team.")), 12);
            var mine = Cinema.OwnStarts(G.Now, int.MaxValue).OrderBy(a => a.ReleaseWeek).Take(7).ToList();
            if (film && mine.Count > 0) UiKit.Para(c, Tbl.Gray(Loc.T("Schon eingeplant: ", "Already planned: ") + string.Join(" · ", mine.Select(a => Cinema.ShortTitle(a) + " " + G.MonthYear(a.ReleaseWeek)))), 12);
        }
        static string RiskText(double risk) => Loc.T($"Risiko, dass die Crew es nicht schafft: {risk * 100:0} %.", $"Risk that the crew doesn't make it: {risk * 100:0}%.");

        /// <summary>Laufendes Projekt: Liegt die Crew im Zeitfenster?</summary>
        void WindowState(Transform r, Adaptation a)
        {
            if (a.PlanWeek < 0) return;
            string by = G.MonthYear(a.PlanWeek), hurry = Hurried(a) ? " " + Tbl.Red(Loc.T($"Die Zeit ist knapp, das kostet etwa {-Cinema.PaceQ(Cinema.PaceOf(a), a.Part > 1):0.0} Punkte bei der Kritik.", $"Time is tight, which costs about {-Cinema.PaceQ(Cinema.PaceOf(a), a.Part > 1):0.0} points with critics.")) : "";
            if (a.ReleaseWeek - a.PlanWeek >= 2) UiKit.Para(r, Tbl.Red(Loc.T($"Das Zeitfenster bis {by} reicht nicht mehr, neuer Start {G.MonthYear(a.ReleaseWeek)}.", $"The window until {by} no longer holds, new release {G.MonthYear(a.ReleaseWeek)}.")) + hurry, 12);
            else UiKit.Para(r, Tbl.Green(Loc.T($"Zeitfenster bis {by}: im Plan.", $"Window until {by}: on schedule.")) + " " + (a.Slack > 0 ? Loc.T($"Noch {a.Slack} Wochen Luft für Pannen.", $"{a.Slack} weeks of slack left for mishaps.") : Tbl.Gray(Loc.T("Keine Luft für Pannen: Jede Verzögerung verschiebt den Start.", "No slack: any delay moves the release."))) + hurry, 12);
        }
        static bool Hurried(Adaptation a) => a.PlanWeek >= 0 && Cinema.PaceOf(a) < 0.9;

        // ================================================================== Startplan
        static readonly Color Strong = new Color(0.86f, 0.96f, 0.82f), Weak = new Color(0.98f, 0.90f, 0.88f), Plain = new Color(0.95f, 0.96f, 0.97f), Past = new Color(0.84f, 0.85f, 0.86f), Own = new Color(0.68f, 0.84f, 1f), Out = new Color(0.90f, 0.90f, 0.90f);

        /// <summary>Kalender: welcher Film in welchem Monat startet, dazu die angekündigte Konkurrenz.</summary>
        void PlanGrid(Transform c, List<Adaptation> prod)
        {
            UiKit.Header(c, Loc.T("Startplan", "Release plan"), "iconCharts");
            const float W = 97, Y = 42; int now = G.Now / 4, y1 = Math.Min(G.Year + 5, Math.Max(G.Year + 1, prod.Count > 0 ? prod.Max(a => a.ReleaseWeek) / 48 : 0));
            void Fix(Component x, float min) => x.GetComponent<LayoutElement>().minWidth = min;      // auf schmalen Bildschirmen schrumpfen alle Spalten gleich
            var head = UiKit.HBox(c, 18, 3); Fix(UiKit.Label(head, "", 12, Y), Y);
            for (int m = 1; m <= 12; m++) Fix(UiKit.Label(head, "<b>" + G.MonthName(m) + "</b>", 12, W, TextAnchor.MiddleCenter), 60);
            var all = M.Adaptations.Where(a => a.Own && (a.Status == 1 || a.Status == 2) && a.ReleaseWeek / 48 >= G.Year).OrderBy(a => a.ReleaseWeek).ToList();
            for (int y = G.Year; y <= y1; y++)
            {
                var row = UiKit.HBox(c, -1, 3); Fix(UiKit.Label(row, "<b>" + y + "</b>", 14, Y), Y);
                for (int m = 0; m < 12; m++)
                {
                    int mo = y * 12 + m; double s = Adaptations.ReleaseSeason(mo * 4);
                    var cell = UiKit.VBox(row, 2, 2, W, 0); cell.GetComponent<LayoutElement>().minHeight = 36; Fix(cell, 60);
                    var bg = cell.gameObject.AddComponent<Image>(); bg.color = mo < now ? Past : s >= 1.15 ? Strong : s < 0.95 ? Weak : Plain; bg.raycastTarget = false;
                    foreach (var a in all.Where(a => a.ReleaseWeek / 4 == mo))
                    {
                        int id = a.Id; var box = UiKit.Row(cell, 32, () => { _proj = id; Rebuild(); }, false, Tip(a), a.Status == 1 ? Own : Out);
                        UiKit.Label(box, Cut(Cinema.ShortTitle(a), 28), 11, -1, TextAnchor.MiddleCenter);
                    }
                    if (mo < now) continue;
                    foreach (var u in F.Upcoming.Where(u => u.ReleaseWeek / 4 == mo).OrderByDescending(u => u.Fix > 0 ? u.Fix : u.Budget * 2.5).Take(2)) UiKit.Label(cell, Tbl.Gray(Cut(u.Title, 24)), 10, -1, TextAnchor.MiddleCenter);
                }
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Blau: deine Filme, ein Klick öffnet sie, dort kannst du den Start ändern. Grau: angekündigte Filme anderer Studios. Grüne Monate bringen mehr Zuschauer (Sommer +25 %, Weihnachten +20 %), rötliche weniger.", "Blue: your films, click to open them and change the release there. Grey: announced films by other studios. Green months bring more viewers (summer +25%, Christmas +20%), reddish ones fewer.")), 12);
        }
    }
}
