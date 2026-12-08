using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>Lokalisierung & Märkte (seit 1.15): Marktanteile je Sprache, Sprachen deiner Spiele, Nachlokalisieren.</summary>
    public class LocWindow : ModWindow
    {
        protected override string Title => Loc.T("Lokalisierung & Märkte", "Localization & markets");
        protected override string IconName => "iconOnlineVertrieb";
        protected override Vector2 Size => new Vector2(1240, 820);

        int _sel = -1;

        protected override void Build(RectTransform body)
        {
            TabBar(body, new[] { Loc.T("Märkte", "Markets"), Loc.T("Meine Spiele", "My games") });
            if (!State.Active || !Localization.On) { UiKit.NoEntry(body, Loc.T("Die Lokalisierung ist für diesen Spielstand ausgeschaltet (Features).", "Localization is switched off for this save (features).")); return; }
            if (Tab == 0) Markets(body); else Games(body);
        }

        static string P(double v) => v >= 0.0995 ? $"{v * 100:0} %" : $"{v * 100:0.0} %";

        void Markets(RectTransform body)
        {
            double y = G.YearF;
            UiKit.Para(body, Loc.T($"Anteil jeder Sprache am Spielemarkt {G.Year}, getrennt nach Plattformart. Fehlt eine Sprache, kauft dort nur ein Teil der Spieler trotzdem – bei textlastigen Genres (Rollenspiel, Strategie, Adventure) weniger, bei Sport, Action und Rennspielen mehr.",
                $"Share of each language in the {G.Year} games market, by platform type. If a language is missing, only some players there buy anyway – fewer for text-heavy genres (RPG, strategy, adventure), more for sports, action and racing."), 13);
            var pc = Localization.Shares(y, Magazines.PC); var con = Localization.Shares(y, Magazines.CON); var hh = Localization.Shares(y, Magazines.HH); var mob = Localization.Shares(y, Magazines.MOB);
            var later = Localization.Shares(Math.Min(2030, y + 10), Magazines.CON); var laterPc = Localization.Shares(Math.Min(2030, y + 10), Magazines.PC);
            var h = UiKit.HBox(body, 24, 6, TextAnchor.MiddleLeft, 8);
            string[] heads = { Loc.T("Sprache", "Language"), "PC", Loc.T("Konsole", "Console"), "Handheld", Loc.T("Handy", "Mobile"), Loc.T("in 10 Jahren (PC / Konsole)", "in 10 years (PC / console)"), Loc.T("kaufen ohne Übersetzung", "buy untranslated"), Loc.T("Synchro üblich", "dubbing common") };
            float[] w = { 170, 90, 90, 90, 90, 200, 180, 130 };
            for (int i = 0; i < heads.Length; i++) UiKit.Label(h, Tbl.Gray(heads[i]), 12, w[i]);
            UiKit.Scroll(body, out var c, 2);
            bool[] dub = { false, true, true, true, true, true, false, true, false, false, true };
            for (int l = 0; l < Localization.N; l++)
            {
                var row = UiKit.Row(c, 30);
                UiKit.Label(row, "<b>" + Localization.Name(l) + "</b>" + Tbl.Gray("  " + Localization.Code[l]), 13, 170);
                UiKit.Label(row, P(pc[l]), 13, 90);
                UiKit.Label(row, P(con[l]), 13, 90);
                UiKit.Label(row, P(hh[l]), 13, 90);
                UiKit.Label(row, P(mob[l]), 13, 90);
                UiKit.Label(row, Tbl.Gray(P(laterPc[l]) + " / " + P(later[l])), 12, 200);
                UiKit.Label(row, P(Localization.UptakeOf(l, null, y)), 13, 180);
                UiKit.Label(row, dub[l] ? Tbl.Green("✔") : Tbl.Gray("–"), 13, 130);
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Spanisch schließt Lateinamerika ein, Schwedisch steht für Skandinavien. Japan ist auf Konsolen und Handhelds riesig, am PC klein; China wächst ab den 2010ern vor allem am PC und auf Handys (Konsolen waren 2000–2015 verboten); Korea spielt am PC. Japanische Magazine testen nur Spiele mit japanischer Fassung, deutsche und französische werten unübersetzte Spiele ab 1990 ab.",
                "Spanish includes Latin America, Swedish stands for Scandinavia. Japan is huge on consoles and handhelds, small on PC; China grows from the 2010s mainly on PC and mobile (consoles were banned 2000–2015); Korea plays on PC. Japanese magazines only review games with a Japanese version, German and French ones mark down untranslated games from 1990.")), 12);
        }

        void Games(RectTransform body)
        {
            var list = G.AllGames.Where(g => Localization.Applies(g) && (g.inDevelopment || g.isOnMarket) && !g.schublade)
                                 .OrderByDescending(g => g.inDevelopment).ThenByDescending(g => g.date_year * 12 + g.date_month).ToList();
            if (list.Count == 0) { UiKit.NoEntry(body, Loc.T("Kein eigenes Spiel in Entwicklung oder im Handel.", "No own game in development or on sale.")); return; }
            var g = list.FirstOrDefault(x => x.myID == _sel) ?? list[0];
            _sel = g.myID;
            var top = UiKit.HBox(body, 34, 8);
            UiKit.Label(top, Loc.T("Spiel", "Game"), 14, 50);
            UiKit.Dropdown(top, list.Select(x => x.GetNameSimple() + (x.inDevelopment ? Loc.T("  ·  in Entwicklung", "  ·  in development") : "")).ToList(), list.IndexOf(g), i => { _sel = list[i].myID; Rebuild(); }, 460);

            var contrib = new double[Localization.N];
            double f = Localization.Factor(g, G.YearF, contrib);
            var sh = Localization.SharesFor(g, G.YearF);
            var k = UiKit.HBox(body, 40, 16);
            UiKit.Label(k, $"<size=22><b>{f * 100:0} %</b></size>", 14, 110);
            UiKit.Label(k, Loc.T("des möglichen Weltmarkts erreicht", "of the possible world market reached") + "\n" + Tbl.Gray(Loc.T("wirkt direkt auf die Verkäufe", "applies directly to sales")), 13, 300);
            double miss = 0; for (int l = 0; l < Localization.N; l++) if (!Localization.Has(g, l)) miss += sh[l] - contrib[l];
            if (miss > 0.005) UiKit.Label(k, Tbl.Red(Loc.T($"Fehlende Sprachen kosten etwa {miss * 100:0} % der Verkäufe", $"Missing languages cost about {miss * 100:0}% of sales")), 13, -1);

            var h = UiKit.HBox(body, 24, 6, TextAnchor.MiddleLeft, 8);
            string[] heads = { Loc.T("Sprache", "Language"), Loc.T("Markt für dieses Spiel", "Market for this game"), Loc.T("Stand", "Status"), Loc.T("Beitrag", "Contribution"), Loc.T("Aufträge", "Orders") };
            float[] w = { 170, 170, 300, 110, 420 };
            for (int i = 0; i < heads.Length; i++) UiKit.Label(h, Tbl.Gray(heads[i]), 12, w[i]);
            UiKit.Scroll(body, out var c, 2);
            for (int l = 0; l < Localization.N; l++)
            {
                int ll = l;
                bool has = Localization.Has(g, l);
                var row = UiKit.Row(c, 34);
                UiKit.Label(row, "<b>" + Localization.Name(l) + "</b>", 13, 170);
                UiKit.Bar(row, (float)Math.Min(1, sh[l] * 2), new Color(0.3f, 0.55f, 0.9f), P(sh[l]), 150, 16);
                UiKit.Space(row, 20);
                string st = has ? Tbl.Green(Loc.T("übersetzt", "translated")) : Tbl.Red(Loc.T($"fehlt – {Localization.UptakeOf(l, g, G.YearF) * 100:0} % kaufen trotzdem", $"missing – {Localization.UptakeOf(l, g, G.YearF) * 100:0}% buy anyway"));
                if (has && Localization.IsCheap(g, l)) st += " <color=#A46000>" + Loc.T("(billig)", "(cheap)") + "</color>";
                if (has && Localization.IsDub(g, l)) st += Tbl.Green(Loc.T(" + Sprachausgabe", " + voice-over"));
                UiKit.Label(row, st, 12, 300);
                UiKit.Label(row, P(contrib[l]), 12, 110);
                var job = Localization.Running(g, l);
                if (job != null) { UiKit.Label(row, Tbl.Gray(Loc.T($"läuft bis {G.MonthYear(job.DueWeek)}", $"running until {G.MonthYear(job.DueWeek)}")), 12, -1); continue; }
                if (!has || Localization.IsCheap(g, l))
                {
                    UiKit.Button(row, Loc.T($"Übersetzen {G.MoneyShort(Localization.Cost(g, 0))}", $"Translate {G.MoneyShort(Localization.Cost(g, 0))}"), () => Result(Localization.Order(g, ll, 0), Loc.T("Übersetzung beauftragt.", "Translation ordered.")), 190, 28,
                        Loc.T($"Professionelles Lokalisierungsstudio, {Localization.Weeks(g, 0)} Wochen", $"Professional localization studio, {Localization.Weeks(g, 0)} weeks"));
                    if (!has) UiKit.Button(row, Loc.T($"Billig {G.MoneyShort(Localization.Cost(g, 1))}", $"Cheap {G.MoneyShort(Localization.Cost(g, 1))}"), () => Result(Localization.Order(g, ll, 1), Loc.T("Billig-Übersetzung beauftragt.", "Cheap translation ordered.")), 150, 28,
                        Loc.T("Schnell und günstig, aber holprig: etwas weniger Verkäufe, Magazine des Landes werten ab, Spottgefahr.", "Fast and cheap but clumsy: slightly fewer sales, that country's magazines mark it down, risk of ridicule."));
                }
                else if (Localization.DubPossible && !Localization.IsDub(g, l) && l != Localization.EN)
                    UiKit.Button(row, Loc.T($"Synchronisation {G.MoneyShort(Localization.Cost(g, 2))}", $"Dubbing {G.MoneyShort(Localization.Cost(g, 2))}"), () => Result(Localization.Order(g, ll, 2), Loc.T("Synchronisation beauftragt.", "Dubbing ordered.")), 210, 28,
                        Loc.T("Sprachausgabe in der Landessprache: mehr Verkäufe in Synchronländern (vor allem bei Story-Spielen), Magazine loben sie.", "Voice-over in the local language: more sales in dubbing countries (especially story games), magazines praise it."));
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Sprachen für Spiele in Entwicklung wählst du wie gewohnt im Entwicklungsmenü; hier legst du nach oder lokalisierst fertige Spiele – auch normale Updates können Sprachen ergänzen. Die Kosten gehen an ein externes Studio und hängen von Größe und Textmenge ab.",
                "You choose languages for games in development as usual in the development menu; here you add more or localize finished games – regular updates can add languages too. Costs go to an external studio and depend on size and amount of text.")), 12);
        }
    }
}
