using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>„Filmstudio“, fünfter Teil (seit 1.20): zwei oder drei Filme am Stück planen und die Teile einer Reihe im Blick behalten.</summary>
    public partial class CineWindow
    {
        /// <summary>Planung: Zahl der Filme, eigene Untertitel, Termine und Vorteile.</summary>
        void PartRows(Transform c)
        {
            DropRow(c, Loc.T("Filme am Stück", "Films back to back"), new List<string>
            {
                Loc.T("Ein Film", "One film"),
                Loc.T("Zwei Filme zusammen drehen", "Shoot two films together"),
                Loc.T("Drei Filme zusammen drehen (Trilogie)", "Shoot three films together (trilogy)"),
            }, Cinema.PartsOf(_p) - 1, v => { _p.Parts = v + 1; if (v > 0) Cinema.SuggestSubs(_p); Rebuild(); }, 170, 440);
            int n = Cinema.PartsOf(_p); if (n < 2) return;
            while (_p.Subs.Count < Cinema.MaxParts) _p.Subs.Add("");
            for (int i = 0; i < n; i++)
            {
                int k = i; var row = UiKit.HBox(c, 30, 8);
                UiKit.Label(row, Tbl.Gray(Loc.T("   Untertitel ", "   Subtitle ") + Cinema.PartLabel(i + 1)), 13, 170);
                UiKit.Input(row, _p.Subs[i], v => { _p.Subs[k] = v ?? ""; }, 440, 28, Loc.T("frei lassen für „" + Cinema.PartLabel(i + 1) + "“", "leave empty for \"" + Cinema.PartLabel(i + 1) + "\""));
            }
            var d = Cinema.SetDates(_p);
            string all = n == 2 ? Loc.T("Beide", "Both") : Loc.T("Alle drei", "All three");
            string dates = string.Join(", ", Enumerable.Range(1, n).Select(i => Cinema.PartLabel(i) + " " + G.MonthYear(d[i])));
            UiKit.Para(c, Loc.T($"{all} Filme werden zusammen gedreht, etwa bis {G.MonthYear(d[0])}. Im Kino ungefähr: {dates}. Sobald ein Teil startet, geht der nächste in den Schnitt.", $"{all} films are shot together, until about {G.MonthYear(d[0])}. In cinemas roughly: {dates}. As soon as one part opens, the next goes into the edit."), 12);
            UiKit.Para(c, Tbl.Green(Loc.T($"Je Film {(1 - Cinema.CostShare(n)) * 100:0} % weniger Kosten und {(1 - Cinema.FeeShare(n)) * 100:0} % weniger Gage. Die Fans vertrauen darauf, dass es von Anfang an einen Plan gibt.", $"Per film {(1 - Cinema.CostShare(n)) * 100:0}% lower costs and {(1 - Cinema.FeeShare(n)) * 100:0}% lower fees. Fans trust that there is a plan from the start."))
                + " " + Tbl.Red(Loc.T("Enttäuscht aber ein Teil, kommen zum nächsten weniger.", "But if one part disappoints, fewer people come to the next.")), 12);
            UiKit.Para(c, Tbl.Gray(Loc.T($"Beim Dreh belegt jeder Teil einen Studioplatz ({n}), danach reicht einer für die ganze Reihe. Regie ist bis zum letzten Start gebunden, die Hauptrollen nur bis zum Ende des Drehs.", $"While shooting, each part takes a studio slot ({n}); after that one is enough for the whole series. The director is booked until the last release, the leads only until shooting ends.")), 12);
        }

        static string PartState(Adaptation x)
        {
            if (x.Status == 3) return Tbl.Red(Loc.T("eingestellt", "shelved"));
            if (x.Status == 2) return Loc.T($"seit {G.MonthYear(x.ReleaseWeek)}, Kritik {x.Quality:0} %, Publikum {x.Audience:0} %", $"since {G.MonthYear(x.ReleaseWeek)}, critics {x.Quality:0}%, audience {x.Audience:0}%");
            string s = Cinema.Shoots(x) ? Loc.T($"Dreh bis {G.MonthYear(x.ShootEnd)}", $"shooting until {G.MonthYear(x.ShootEnd)}") : Cinema.Waits(x) ? Loc.T($"Schnitt ab {G.MonthYear(Cinema.CutFrom(x))}", $"edit from {G.MonthYear(Cinema.CutFrom(x))}") : Loc.T("im Schnitt", "in the edit");
            return s + Loc.T($", Start {G.MonthYear(x.ReleaseWeek)}", $", release {G.MonthYear(x.ReleaseWeek)}");
        }

        /// <summary>Projektansicht: alle Teile der Reihe mit Stand, ein Klick wechselt hinüber.</summary>
        void SetRows(Transform l, Adaptation a)
        {
            var set = Cinema.SetOf(a); if (set.Count < 2) return;
            UiKit.Header(l, Loc.T($"Die Reihe „{a.SetName}“", $"The series \"{a.SetName}\""), "iconMoCap1");
            foreach (var x in set)
            {
                int id = x.Id; var row = UiKit.HBox(l, 38, 6);
                UiKit.Label(row, (x.Id == a.Id ? "<b>" + x.Title + "</b>" : x.Title) + "\n" + Tbl.Gray(PartState(x)), 12, -1);
                if (x.Id != a.Id && x.Status != 3) UiKit.Button(row, Loc.T("Öffnen", "Open"), () => { _proj = id; Rebuild(); }, 80, 26);
            }
        }
    }
}
