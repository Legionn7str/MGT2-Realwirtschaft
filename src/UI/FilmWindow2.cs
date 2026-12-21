using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>„Filmbranche & Lizenzen“, zweiter Teil (seit 1.18.1): Spiele zu fremden Filmen und Kinorekorde.</summary>
    public partial class FilmWindow
    {
        // ================================================================== Spiele zum Film
        void LicTab(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 3);
            UiKit.Para(c, Loc.T("Andere Studios suchen Entwickler für das Spiel zu ihrem nächsten großen Film. Biete auf die Lizenz, ordne ein Spiel in Entwicklung zu und bring es rund um den Kinostart heraus: Dann trägt der Film dein Spiel. Zu spät oder schlecht wird es ein zweites „E.T.“.",
                "Other studios look for developers for the game of their next big film. Bid on the licence, assign a game in development and release it around the film's opening: then the film carries your game. Late or bad, it becomes another \"E.T.\"."), 13);
            var open = C.Lics.Where(x => x.Status == 0).OrderBy(x => x.FilmWeek).ToList();
            UiKit.Header(c, Loc.T($"Ausschreibungen ({open.Count})", $"Tenders ({open.Count})"), "iconMarketAnalyse");
            if (open.Count == 0) UiKit.NoEntry(c, Loc.T("Gerade keine Ausschreibung. Neue kommen, sobald Studios große Filme ankündigen.", "No tender right now. New ones arrive as studios announce big films."));
            foreach (var x in open)
            {
                var r = UiKit.Row(c, 40);
                UiKit.Label(r, "<b>" + x.Title + "</b>\n" + Tbl.Gray(x.Studio + " · " + Cinema.GenreName(x.Genre) + Loc.T(" · Filmbudget ", " · film budget ") + G.MoneyShort(x.Budget)), 13, 400);
                UiKit.Label(r, Loc.T($"Film: {G.MonthYear(x.FilmWeek)}\nin {x.FilmWeek - G.Now} Wochen", $"Film: {G.MonthYear(x.FilmWeek)}\nin {x.FilmWeek - G.Now} weeks"), 13, 140);
                UiKit.Label(r, Loc.T($"{x.Royalty * 100:0} % vom Spielumsatz\nZuschlag {G.DateOf(x.CloseWeek)}", $"{x.Royalty * 100:0}% of game revenue\naward {G.DateOf(x.CloseWeek)}"), 13, 170);
                for (int i = 0; i < 3; i++)
                {
                    int ii = i; double bid = Cinema.BidAmount(x, i); bool on = Math.Abs(x.Bid - bid) < 1;
                    UiKit.Button(r, (on ? "✓ " : "") + G.MoneyShort(bid) + $" · {Cinema.BidChance(x, bid) * 100:0} %", () => Result(Cinema.BidLic(x, ii), Loc.T("Gebot abgegeben. Bezahlt wird nur bei Zuschlag.", "Bid placed. You only pay if you win.")), 155, 28, Loc.T("Garantiesumme und Chance auf den Zuschlag. Die Garantie wird mit der Umsatzbeteiligung verrechnet.", "Guarantee and chance to win. The guarantee is offset against the revenue share."));
                }
            }
            var my = C.Lics.Where(x => x.Status == 1).OrderBy(x => x.FilmWeek).ToList();
            UiKit.Header(c, Loc.T($"Deine Lizenzen ({my.Count})", $"Your licences ({my.Count})"), "iconLizenzBuch");
            if (my.Count == 0) UiKit.Para(c, Tbl.Gray(Loc.T("Noch keine.", "None yet.")), 12);
            var dev = Cinema.LicCandidates().ToList();
            foreach (var x in my)
            {
                var g = x.GameId >= 0 ? G.Game(x.GameId) : null;
                var r = UiKit.Row(c, 40, null, true);
                UiKit.Label(r, "<b>" + x.Title + "</b>\n" + Tbl.Gray(x.Studio + Loc.T(" · bezahlt ", " · paid ") + G.MoneyShort(x.Paid)), 13, 360);
                UiKit.Label(r, x.FilmDone ? Loc.T("Film läuft oder lief", "film is out") : Loc.T($"Film: {G.DateOf(x.FilmWeek)}\nin {x.FilmWeek - G.Now} Wochen", $"Film: {G.DateOf(x.FilmWeek)}\nin {x.FilmWeek - G.Now} weeks"), 13, 170);
                if (g) UiKit.Label(r, "<b>" + g.GetNameSimple() + "</b>\n" + Tbl.Gray(g.inDevelopment ? Loc.T("in Entwicklung", "in development") : x.Result != "" ? x.Result + (x.BoostUntil >= G.Now ? $" · ×{x.Boost:0.00}" : "") : Loc.T("erschienen, wartet auf den Film", "released, waiting for the film")), 13, -1);
                else if (x.GameId < 0 && dev.Count > 0)
                {
                    var opts = new List<string> { Loc.T("Spiel zuordnen …", "Assign a game …") }; opts.AddRange(dev.Select(q => q.GetNameSimple()));
                    UiKit.Dropdown(r, opts, 0, v => { if (v > 0) Result(Cinema.AttachLic(x, dev[v - 1]), Loc.T("Spiel zugeordnet.", "Game assigned.")); }, 360);
                }
                else UiKit.Label(r, Tbl.Red(Loc.T("Beginne ein Spiel und ordne es dann hier zu.", "Start a game, then assign it here.")), 13, -1);
            }
            var old = C.Lics.Where(x => x.Status == 3).OrderByDescending(x => x.FilmWeek).Take(15).ToList();
            if (old.Count > 0) UiKit.Header(c, Loc.T("Abgeschlossen", "Finished"), "iconArchiv");
            foreach (var x in old)
            {
                var r = Tbl.Row(c); var g = x.GameId >= 0 ? G.Game(x.GameId) : null;
                Tbl.Cell(r, x.Title, 340); Tbl.Cell(r, g ? g.GetNameSimple() : "–", 300); Tbl.Cell(r, x.Result, 240); Tbl.Cell(r, Loc.T("bezahlt ", "paid ") + G.MoneyShort(x.Paid), 160);
            }
        }

        // ================================================================== Rekorde
        void Records(RectTransform body)
        {
            double Adj(FilmRecord r) => r.Gross * (_chart == 2 ? Econ.Cpi() / Econ.Cpi(r.Year) : 1);
            var l = C.Records.Where(r => (_chart != 3 || r.Year == G.Year) && (_chart != 4 || r.Mine)).OrderByDescending(Adj).Take(50).ToList();
            Tbl.Head(body, "#", 40, Loc.T("Film", "Film"), 480, "Studio", 260, Loc.T("Jahr", "Year"), 70, Loc.T("Einspielergebnis", "Gross"), 160);
            UiKit.Scroll(body, out var c, 2);
            if (l.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Einträge.", "No entries yet."));
            int i = 1;
            foreach (var x in l)
            {
                var r = Tbl.Row(c, x.Mine);
                Tbl.Cell(r, (i++).ToString(), 40); Tbl.Cell(r, x.Mine ? "<b>" + x.Title + "</b>" : x.Title, 480); Tbl.Cell(r, x.Studio, 260); Tbl.Cell(r, x.Year.ToString(), 70); Tbl.Cell(r, G.MoneyShort(Adj(x)), 160);
            }
        }
    }
}
