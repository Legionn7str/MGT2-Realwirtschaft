using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>Genre-Kompass (Sandbox-Wissen, seit 1.7.1): alle Kombinationen und Idealwerte zum Nachschlagen.</summary>
    public class CompassWindow : ModWindow
    {
        protected override string Title => Loc.T("Genre-Kompass", "Genre compass");
        protected override string IconName => "iconMarktforschung";
        protected override Vector2 Size => new Vector2(1120, 780);

        int _main = -1, _sub = -1;

        static string Ok(string s) => "<color=#1E7B1E>" + s + "</color>";

        protected override void Build(RectTransform body)
        {
            if (!SandboxKnow.On) { UiKit.Para(body, Tbl.Red(Loc.T("Der Genre-Kompass gehört zum Sandbox-Wissen. Das lässt sich beim Erstellen eines neuen Spiels unter „Realwirtschaft-Features“ einschalten.", "The genre compass is part of sandbox knowledge. Switch it on under \"Realwirtschaft features\" when creating a new game.")), 14); return; }
            int n = SandboxKnow.GenreCount;
            var genres = Enumerable.Range(0, n).Where(i => { try { return G.Genres.genres_UNLOCK[i]; } catch { return false; } }).OrderBy(G.GenreName).ToList();
            if (genres.Count == 0) { UiKit.Label(body, Loc.T("Noch keine Genres.", "No genres yet."), 14); return; }
            if (!genres.Contains(_main)) _main = genres[0];
            if (_sub == _main || (_sub >= 0 && !genres.Contains(_sub))) _sub = -1;

            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 480, 0);
            var right = UiKit.ScrollCol(cols);

            UiKit.Header(left, Loc.T("Kombination", "Combination"), "iconMarktforschung");
            DropRow(left, Loc.T("Hauptgenre", "Main genre"), genres.Select(Name).ToList(), genres.IndexOf(_main), v => { _main = genres[v]; Rebuild(); }, 130, 300);
            var subs = new List<int> { -1 }; subs.AddRange(genres.Where(g => g != _main));
            DropRow(left, Loc.T("Subgenre", "Sub-genre"), subs.Select(g => g < 0 ? Loc.T("– keins –", "– none –") : (SandboxKnow.Combo(_main, g) ? "+ " : "– ") + Name(g)).ToList(), Math.Max(0, subs.IndexOf(_sub)), v => { _sub = subs[v]; Rebuild(); }, 130, 300);
            if (_sub >= 0) UiKit.Label(left, SandboxKnow.Combo(_main, _sub) ? Ok(Loc.T("Die Kombination passt.", "The combination fits.")) : Tbl.Red(Loc.T("Die Kombination passt nicht (Abzug in der Wertung).", "The combination doesn't fit (rating penalty).")), 13);

            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Ideale Arbeitsprioritäten", "Ideal work priorities"), "iconGameplay");
            var ideal = SandboxKnow.IdealAp(_main); var share = SandboxKnow.Shares(_main);
            string[] apN = { "Gameplay", Loc.T("Grafik", "Graphics"), "Sound", Loc.T("Technik", "Tech") };
            if (ideal != null)
                for (int k = 0; k < 4; k++) UiKit.KV(left, apN[k], $"{ideal[k] * 5} %" + Tbl.Gray(Loc.T($"  (Gewicht in der Wertung {share[k]:0} %)", $"  (weight in the rating {share[k]:0}%)")), 200);
            UiKit.Para(left, Tbl.Gray(Loc.T("Hängt nur vom Hauptgenre ab. Im Entwicklungsmenü steht der Idealwert in Klammern neben jedem Regler; der Knopf „Konzept automatisch“ setzt alles ideal.", "Depends on the main genre only. In the development menu the ideal value is shown in brackets next to each slider; the \"auto concept\" button sets everything ideally.")), 11);

            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Ideale Designschwerpunkte", "Ideal design focus"), "iconLeitenderDesigner");
            for (int i = 0; i < 8; i++)
            {
                int v = 0; try { v = G.Genres.GetFocus(i, _main, _sub); } catch { }
                UiKit.KV(left, SandboxKnow.FocusName(i), v.ToString(), 260);
            }
            UiKit.Header(left, Loc.T("Ideale Ausrichtung", "Ideal direction"), "iconLeitenderDesigner");
            for (int i = 0; i < 3; i++)
            {
                int v = 0; try { v = G.Genres.GetAlign(i, _main, _sub); } catch { }
                UiKit.KV(left, SandboxKnow.AlignName(i), v.ToString(), 260);
            }

            UiKit.Header(right, Loc.T("Zielgruppen", "Target groups"), "iconPlayer");
            UiKit.Label(right, Tbl.Gray(Loc.T("grün = passt, rot = passt nicht", "green = fits, red = doesn't fit")), 11);
            UiKit.Para(right, string.Join("   ", Enumerable.Range(0, 5).Select(z => SandboxKnow.TargetFits(_main, z) ? Ok(SandboxKnow.TargetName(z)) : Tbl.Red(SandboxKnow.TargetName(z)))), 13);

            UiKit.Separator(right);
            UiKit.Header(right, Loc.T("Passende Subgenres", "Fitting sub-genres"), "iconGames");
            var fitSubs = genres.Where(g => g != _main && SandboxKnow.Combo(_main, g)).Select(Name).ToList();
            UiKit.Para(right, fitSubs.Count > 0 ? string.Join(", ", fitSubs) : Tbl.Gray("–"), 13);
            var asSub = genres.Where(g => g != _main && SandboxKnow.Combo(g, _main)).Select(Name).ToList();
            UiKit.Label(right, Tbl.Gray(Loc.T($"Als Subgenre passt {Name(_main)} zu:", $"As a sub-genre {Name(_main)} fits:")), 12);
            UiKit.Para(right, asSub.Count > 0 ? string.Join(", ", asSub) : Tbl.Gray("–"), 12);

            UiKit.Separator(right);
            UiKit.Header(right, Loc.T("Passende Themen", "Fitting topics"), "iconMarketAnalyse");
            int tn = SandboxKnow.ThemeCount;
            var fit = new List<string>(); int locked = 0;
            for (int t = 0; t < tn; t++)
            {
                if (!SandboxKnow.ThemeFits(t, _main)) continue;
                bool known = true; try { known = G.Themes.IsErforscht(t); } catch { }
                if (!known) locked++;
                fit.Add(known ? SandboxKnow.ThemeName(t) : Tbl.Gray(SandboxKnow.ThemeName(t)));
            }
            UiKit.Para(right, fit.Count > 0 ? string.Join(", ", fit.OrderBy(StripTags)) : Tbl.Gray("–"), 12);
            UiKit.Para(right, Tbl.Gray(Loc.T($"{fit.Count} passende Themen" + (locked > 0 ? $", davon {locked} noch nicht erforscht (grau)" : "") + ". Das Hauptthema zählt doppelt so viel wie das Nebenthema.",
                                             $"{fit.Count} fitting topics" + (locked > 0 ? $", {locked} of them not researched yet (grey)" : "") + ". The main topic counts twice as much as the sub-topic.")), 11);
        }

        static string Name(int g) => G.GenreName(g);
        static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s ?? "", "<.*?>", "");
    }
}
