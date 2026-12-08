using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Jugendschutz je Land für eigene Spiele und Spiele der Töchter. Das Spiel vergibt eine Altersstufe 0–5
    /// (5 = drastische Gewaltdarstellung). Daraus folgen echte Länderregeln:
    /// Deutschland: Indizierung durch BPjS (bis 2003), BPjM (2003–2021), BzKJ (ab 2021), seit dem Jugendschutzgesetz 2003
    /// sind USK-Kennzeichen verbindlich. USA: ESRB ab 1994, „Adults Only“ wird von großen Händlern und Konsolen nicht geführt.
    /// Australien: bis 2013 keine Freigabe ab 18 (Verweigerung). PEGI ab 2003. China: strenge Inhaltsprüfung,
    /// Konsolenverbot 2000–2015. Belgien/Niederlande: Lootbox-Verbot 2018.
    /// </summary>
    public static class AgeRating
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;

        public static void RegisterHandlers() { Decisions.Register("age_cut", OnCutDecision); }

        public static string UskName(int u)
        {
            switch (u)
            {
                case 0: return Loc.T("ab 0", "all ages");
                case 1: return Loc.T("ab 6", "6+");
                case 2: return Loc.T("ab 12", "12+");
                case 3: return Loc.T("ab 16", "16+");
                case 4: return Loc.T("ab 18", "18+");
                default: return Loc.T("drastisch (keine Jugendfreigabe)", "extreme (adults only)");
            }
        }

        public static string GermanAuthority(int y) => y < 2003 ? "BPjS" : y < 2021 ? "BPjM" : "BzKJ";

        /// <summary>Anteile am Weltmarkt für Spiele (grob, nach Branchenberichten).</summary>
        public static void Shares(double y, out double us, out double de, out double au, out double cn, out double benl)
        {
            us = y < 1995 ? G.Lerp(0.6, 0.42, (y - 1980) / 15) : y < 2010 ? G.Lerp(0.42, 0.33, (y - 1995) / 15) : G.Lerp(0.33, 0.27, (y - 2010) / 10);
            us = G.Clamp(us, 0.26, 0.6);
            de = y < 1995 ? 0.06 : y < 2010 ? 0.065 : 0.05;
            au = 0.015;
            cn = y < 1995 ? 0 : y < 2005 ? G.Lerp(0, 0.02, (y - 1995) / 10) : y < 2010 ? G.Lerp(0.02, 0.08, (y - 2005) / 5) : y < 2018 ? G.Lerp(0.08, 0.2, (y - 2010) / 8) : 0.22;
            benl = 0.015;
        }

        public static AgeInfo Info(gameScript g)
        {
            if (!X.Age.TryGetValue(g.myID, out var a)) { a = new AgeInfo(); X.Age[g.myID] = a; }
            return a;
        }

        static bool OwnGame(gameScript g) => Calendar.IsOwn(g);

        static bool ConsoleOnly(gameScript g)
        {
            if (g.gamePlatformScript == null) return false;
            bool any = false;
            foreach (var p in g.gamePlatformScript) { if (!p) continue; any = true; if (p.typ == 0 || g.handy) return false; }
            return any;
        }

        /// <summary>Risiken ohne entschärfte Fassung (für die Vorschau im Fenster und die Entscheidung).</summary>
        public static List<string> Risks(gameScript g, bool cut)
        {
            var r = new List<string>();
            int y = G.Year, u = g.usk;
            if (!cut)
            {
                if (u >= 5) r.Add(Loc.T($"Deutschland: Indizierung durch die {GermanAuthority(y)} wahrscheinlich", $"Germany: indexing by the {GermanAuthority(y)} likely"));
                else if (u == 4 && y < 2003) r.Add(Loc.T($"Deutschland: Indizierung durch die BPjS möglich", "Germany: indexing by the BPjS possible"));
                if (u >= 5 && y >= 1994) r.Add(Loc.T("USA: Gefahr eines „Adults Only“-Ratings – große Händler und Konsolen listen das Spiel dann nicht", "USA: risk of an \"Adults Only\" rating – major retailers and consoles won't carry it"));
                if (u >= 4 && y < 2013) r.Add(Loc.T("Australien: keine Freigabe ab 18 – Verkaufsverbot droht", "Australia: no 18+ rating – sales ban possible"));
            }
            if (u >= 4 && y >= 2004) r.Add(Loc.T("China: Inhalte werden nicht genehmigt", "China: content won't be approved"));
            if (y >= 2000 && y < 2015 && ConsoleOnly(g)) r.Add(Loc.T("China: Konsolen sind verboten (2000–2015)", "China: consoles are banned (2000–2015)"));
            if (g.gameTyp == 2 && y >= 2018 && F2p.UsesLootbox(g)) r.Add(Loc.T("Belgien/Niederlande: Lootboxen verboten", "Belgium/Netherlands: loot boxes banned"));
            return r;
        }

        public static double CutCost(gameScript g) => Math.Max(20000 * Econ.Cpi(), Econ.RefBudget(g.gameSize) * 0.03);

        /// <summary>Bei Release: Prüfstellen entscheiden.</summary>
        static void Classify(gameScript g, AgeInfo a)
        {
            a.Checked = true;
            int y = G.Year, u = g.usk;
            bool cut = a.Cut;
            if (!cut)
            {
                double pDe = u >= 5 ? (y < 2003 ? 0.6 : 0.45) : u == 4 && y < 2003 ? 0.25 : u == 4 ? 0.02 : 0;
                if (G.Chance(pDe)) { a.IndexedDE = true; a.IndexedWeek = G.Now; }
                if (u >= 5 && y >= 1994 && G.Chance(0.5)) a.AdultsOnlyUS = true;
                if (u >= 4 && y < 2013 && G.Chance(u >= 5 ? 0.6 : 0.15)) a.BannedAU = true;
            }
            if ((u >= 4 && y >= 2004 && G.Chance(u >= 5 ? 1 : 0.5)) || (y >= 2000 && y < 2015 && ConsoleOnly(g))) a.BannedCN = true;
            if (g.gameTyp == 2 && y >= 2018 && F2p.UsesLootbox(g)) a.LootboxEU = true;
            Recalc(g, a);
            string n = g.GetNameSimple();
            if (a.IndexedDE) News.Add(Loc.T($"„{n}“ wurde von der {GermanAuthority(y)} indiziert: keine Werbung, kein Verkauf an Jugendliche, nur noch „unter der Ladentheke“.", $"\"{n}\" was indexed in Germany by the {GermanAuthority(y)}: no advertising, sold only on request to adults."), News.Catalog, G.PlayerId, true);
            if (a.AdultsOnlyUS) News.Add(Loc.T($"„{n}“ erhält in den USA ein „Adults Only“-Rating – große Händler nehmen das Spiel nicht ins Sortiment.", $"\"{n}\" receives an \"Adults Only\" rating in the US – major retailers won't stock it."), News.Catalog, G.PlayerId, true);
            if (a.BannedAU) News.Add(Loc.T($"Australien verweigert „{n}“ die Freigabe.", $"Australia refuses classification for \"{n}\"."), News.Catalog, G.PlayerId);
            // Prüfgebühren (USK/ESRB/PEGI) – nur eigene Spiele
            if (g.developerID == G.PlayerId || g.publisherID == G.PlayerId) G.Pay((y >= 1994 ? 3500 : 800) * Econ.Cpi(), Book.Fees, "age.fee");
        }

        static void Recalc(gameScript g, AgeInfo a)
        {
            Shares(G.YearF, out double us, out double de, out double au, out double cn, out double benl);
            double loss = 0;
            if (a.IndexedDE) loss += de * 0.85;
            if (a.AdultsOnlyUS) loss += us * 0.75;
            if (a.BannedAU) loss += au;
            if (a.BannedCN) loss += cn * (g.handy || g.gameTyp == 2 ? 0.9 : 0.6);
            if (a.LootboxEU) loss += benl * 0.4;
            a.DemandMod = G.Clamp(1 - loss, 0.3, 1);
        }

        public static void ContributeDemand()
        {
            if (!Cfg.AgeRating.Value) return;
            foreach (var kv in X.Age)
                if (kv.Value.Checked && kv.Value.DemandMod < 0.999) Macro.Mul(kv.Key, kv.Value.DemandMod, Loc.T("Jugendschutz", "Age rating"));
        }

        public static void Weekly()
        {
            if (S == null || !Cfg.AgeRating.Value) return;
            LawNews();
            foreach (var g in G.AllGames)
            {
                if (!OwnGame(g)) continue;
                if (g.inDevelopment)
                {
                    if (g.developerID != G.PlayerId || g.usk < 4) continue;
                    var a = Info(g);
                    if (a.Decided) continue;
                    double prog = 0; try { prog = g.GetProzentGesamt(); } catch { }
                    if (prog < 50) continue;
                    var risks = Risks(g, false);
                    var riskCut = Risks(g, true);
                    if (risks.Count == riskCut.Count) { a.Decided = true; continue; }
                    a.Decided = true;
                    var d = Decisions.Push("age_cut", Loc.T($"Jugendschutz: „{g.GetNameSimple()}“", $"Age rating: \"{g.GetNameSimple()}\""),
                        Loc.T($"Das Spiel ist als „{UskName(g.usk)}“ eingestuft. Risiken:\n• " + string.Join("\n• ", risks) + $"\n\nEine entschärfte Fassung (weniger Blut, geänderte Symbole) kostet etwa {G.MoneyShort(CutCost(g))} und vermeidet die meisten Verbote.",
                              $"The game is rated \"{UskName(g.usk)}\". Risks:\n• " + string.Join("\n• ", risks) + $"\n\nA toned-down version (less gore, changed symbols) costs about {G.MoneyShort(CutCost(g))} and avoids most bans."),
                        Loc.T("Entschärfte Fassung für betroffene Länder", "Toned-down version for affected countries"),
                        Loc.T("Unverändert veröffentlichen", "Release unchanged"));
                    if (d != null) { d.A = g.myID; d.ExpireWeek = G.Now + 4; }
                    continue;
                }
                if (!g.isOnMarket) continue;
                var info = Info(g);
                if (!info.Checked)
                {
                    if (g.weeksOnMarket > 3) { info.Checked = true; continue; }   // vor der Mod erschienen: keine Nachprüfung
                    // Töchter entscheiden selbst: bei drastischen Inhalten wird ab 1994 vorsorglich geschnitten
                    if (g.developerID != G.PlayerId && g.usk >= 5 && G.Year >= 1994) info.Cut = true;
                    Classify(g, info);
                    continue;
                }
                // Indizierung endet nach 25 Jahren (Regelung seit 2003), auf Antrag früher
                if (info.IndexedDE && info.IndexedWeek >= 0 && G.Now - info.IndexedWeek > 25 * 48) { info.IndexedDE = false; Recalc(g, info); News.Add(Loc.T($"Die Indizierung von „{g.GetNameSimple()}“ ist ausgelaufen.", $"The German indexing of \"{g.GetNameSimple()}\" has expired."), News.Catalog, G.PlayerId); }
                if (G.Month == 1 && G.Week == 1) Recalc(g, info);
            }
        }

        static void OnCutDecision(Decision d, int opt)
        {
            var g = G.Game(d.A); if (!g) return;
            var a = Info(g);
            if (opt == 0) { double c = CutCost(g); G.Pay(c, Book.MiscExpense, "age.cut"); a.Cut = true; }
        }

        static void LawNews()
        {
            void Once(string key, int year, string de, string en)
            {
                if (G.Year < year || X.AgeNewsShown.Contains(key)) return;
                X.AgeNewsShown.Add(key);
                if (G.Year - year <= 1) News.Add(Loc.T(de, en), News.Market, -1, true);
            }
            Once("esrb", 1994, "USA: Nach den Anhörungen im Kongress zu Gewaltspielen gibt es jetzt das ESRB-Rating.", "USA: after the congressional hearings on violent games, the ESRB rating starts.");
            Once("usk", 1994, "Deutschland: Die USK beginnt mit Alterseinstufungen für Spiele.", "Germany: the USK starts age-rating games.");
            Once("pegi", 2003, "Europa: PEGI ersetzt die nationalen Altersfreigaben in vielen Ländern.", "Europe: PEGI replaces national age ratings in many countries.");
            Once("juschg", 2003, "Deutschland: Das neue Jugendschutzgesetz macht USK-Kennzeichen verbindlich.", "Germany: the new youth protection act makes USK ratings binding.");
            Once("au_r18", 2013, "Australien führt die Freigabe ab 18 für Spiele ein.", "Australia introduces an R18+ rating for games.");
            Once("cn_console", 2015, "China hebt das Konsolenverbot auf.", "China lifts its console ban.");
            Once("lootbox", 2018, "Belgien und die Niederlande verbieten bezahlte Lootboxen.", "Belgium and the Netherlands ban paid loot boxes.");
        }
    }
}
