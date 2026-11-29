using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Rechtsstreitigkeiten: Klone (Spielmechaniken sind schwer zu schützen, nur die konkrete Gestaltung – Klagen
    /// gegen Klone gewinnt man selten), Markenstreit um Spielnamen, Sammelklagen (USA) nach verpatzten Releases
    /// oder Lootboxen, Patentklagen (Hochphase der „Patenttrolle“ etwa 2005–2018) und Kündigungsschutzklagen.
    /// Die Gegenparteien sind Spielfirmen der Simulation, die Fälle sind frei erfunden.
    /// </summary>
    public static class Legal
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;

        public static string KindName(int k)
        {
            switch (k)
            {
                case 0: return Loc.T("Klage gegen Klon", "Suit against clone");
                case 1: return Loc.T("Klon-Vorwurf", "Clone allegation");
                case 2: return Loc.T("Markenstreit", "Trademark dispute");
                case 3: return Loc.T("Sammelklage", "Class action");
                case 4: return Loc.T("Patentklage", "Patent suit");
                default: return Loc.T("Kündigungsschutzklage", "Unfair dismissal claim");
            }
        }
        public static string StatusName(int s) => s == 0 ? Loc.T("läuft", "pending") : s == 1 ? Loc.T("gewonnen", "won") : s == 2 ? Loc.T("verloren", "lost") : s == 3 ? Loc.T("Vergleich", "settled") : Loc.T("zurückgezogen", "withdrawn");

        public static IEnumerable<LawCase> Open => S == null ? Enumerable.Empty<LawCase>() : X.Cases.Where(c => c.Status == 0);

        public static void RegisterHandlers()
        {
            Decisions.Register("legal_sue", OnSueDecision);
            Decisions.Register("legal_defend", OnDefendDecision);
        }

        static double LawyerWeeklyRaw(LawCase c) => G.Clamp(c.Claim * 0.004, 4000 * Econ.Cpi(), 120000 * Econ.Cpi());
        /// <summary>Externe Anwälte; die eigene Rechtsabteilung übernimmt einen Teil der Arbeit.</summary>
        static double LawyerWeekly(LawCase c) => LawyerWeeklyRaw(c) * Departments.LegalFeeFactor();

        static LawCase New(int kind, gameScript g, int other, double claim, double win, bool plaintiff)
        {
            var c = new LawCase
            {
                Id = X.NextCaseId++, Kind = kind, GameId = g ? g.myID : -1, OtherId = other, Other = other >= 0 ? G.PubName(other) : "",
                Claim = claim, WinChance = win, StartWeek = G.Now, NextStepWeek = G.Now + UnityEngine.Random.Range(16, 40), PlayerIsPlaintiff = plaintiff
            };
            X.Cases.Add(c);
            return c;
        }

        // ------------------------------------------------------------------ Auslöser
        public static void Monthly()
        {
            if (S == null || !Cfg.Legal.Value) return;
            if (Open.Count() >= 4) return;
            var mine = G.AllGames.Where(g => g.isOnMarket && (g.developerID == G.PlayerId || g.publisherID == G.PlayerId)).ToList();
            var npcNew = G.AllGames.Where(g => g.isOnMarket && g.weeksOnMarket <= 4 && g.developerID != G.PlayerId && !Calendar.IsOwn(g)).ToList();

            // 1) NPC klont einen eigenen Hit → wir können klagen
            foreach (var h in mine.Where(x => x.reviewTotal >= 80 && x.sellsTotal > 200000))
            {
                var clone = npcNew.FirstOrDefault(n => n.maingenre == h.maingenre && n.gameMainTheme == h.gameMainTheme && n.reviewTotal < h.reviewTotal);
                if (!clone || X.Cases.Any(c => c.GameId == clone.myID) || !G.Chance(0.2)) continue;
                double claim = Math.Max(200000 * Econ.Cpi(), ProjectFinanceEstimate(clone) * 0.3);
                var d = Decisions.Push("legal_sue", Loc.T("Klon entdeckt", "Clone spotted"),
                    Loc.T($"„{clone.GetNameSimple()}“ von {G.PubName(clone.developerID)} ähnelt deinem Hit „{h.GetNameSimple()}“ auffällig (gleiches Genre und Thema). Eine Klage (Streitwert etwa {G.MoneyShort(claim)}) ist teuer: Spielideen und Mechaniken sind kaum geschützt, Erfolgschance etwa 35 %. Mit Glück gibt es eine einstweilige Verfügung.",
                          $"\"{clone.GetNameSimple()}\" by {G.PubName(clone.developerID)} looks a lot like your hit \"{h.GetNameSimple()}\" (same genre and theme). Suing (claim about {G.MoneyShort(claim)}) is expensive: game ideas and mechanics are barely protected, about 35% chance. With luck you get an injunction."),
                    Loc.T("Klage einreichen", "File suit"), Loc.T("Ignorieren", "Ignore"));
                if (d != null) { d.A = clone.myID; d.B = clone.developerID; d.X = claim; d.ExpireWeek = G.Now + 4; }
                return;
            }

            // 2) Eigenes neues Spiel ähnelt einem NPC-Hit → Klon-Vorwurf
            foreach (var g in mine.Where(x => x.weeksOnMarket <= 6 && !X.Cases.Any(c => c.GameId == x.myID)))
            {
                var orig = G.AllGames.FirstOrDefault(o => o.developerID != G.PlayerId && !Calendar.IsOwn(o) && o.reviewTotal >= 80 && o.maingenre == g.maingenre && o.subgenre == g.subgenre && o.gameMainTheme == g.gameMainTheme && o.sellsTotal > 500000);
                if (!orig || !G.Chance(0.025 * Departments.ClaimChanceFactor())) continue;
                double claim = Math.Max(300000 * Econ.Cpi(), ProjectFinanceEstimate(g) * 0.08);
                var c = New(1, g, orig.developerID, claim, 0.65, false);
                if (G.Chance(0.1)) c.Injunction = true;
                AskDefend(c, Loc.T($"{c.Other} wirft dir vor, „{g.GetNameSimple()}“ sei eine Kopie von „{orig.GetNameSimple()}“, und fordert {G.MoneyShort(claim)}." + (c.Injunction ? " Eine einstweilige Verfügung bremst den Verkauf." : ""),
                                   $"{c.Other} claims \"{g.GetNameSimple()}\" copies \"{orig.GetNameSimple()}\" and demands {G.MoneyShort(claim)}." + (c.Injunction ? " An injunction slows sales." : "")));
                return;
            }

            // 3) Markenstreit kurz nach Release
            foreach (var g in mine.Where(x => x.weeksOnMarket <= 4 && !X.Cases.Any(c => c.GameId == x.myID)))
            {
                if (!G.Chance(0.015 * Departments.ClaimChanceFactor())) continue;
                var other = Market.Active.Where(c => !c.IsPlayer && !G.IsMySub(G.Pub(c.Id))).OrderBy(_ => G.Rand(0, 1)).FirstOrDefault();
                if (other == null) continue;
                double claim = Math.Max(100000 * Econ.Cpi(), ProjectFinanceEstimate(g) * 0.05);
                var c = New(2, g, other.Id, claim, 0.55, false);
                AskDefend(c, Loc.T($"{c.Other} sieht seine Marke durch den Namen „{g.GetNameSimple()}“ verletzt und fordert {G.MoneyShort(claim)}.", $"{c.Other} says the name \"{g.GetNameSimple()}\" infringes its trademark and demands {G.MoneyShort(claim)}."));
                return;
            }

            // 4) Sammelklage (USA-Recht, ab 1990): nach Shitstorm oder bei Lootboxen
            if (G.Year >= 1990)
                foreach (var g in mine.Where(x => !X.Cases.Any(c => c.GameId == x.myID && c.Kind == 3)))
                {
                    bool storm = S.Tracks.TryGetValue(g.myID, out var t) && t.ShitstormWeek >= 0 && G.Now - t.ShitstormWeek < 12 && t.Response != 1;
                    bool loot = g.gameTyp == 2 && G.Year >= 2018 && g.sellsTotal > 1000000;
                    if (!(storm && G.Chance(0.12)) && !(loot && G.Chance(0.01))) continue;
                    double claim = Math.Max(500000 * Econ.Cpi(), g.umsatzTotal * 0.04);
                    var c = New(3, g, -1, claim, 0.55, false);
                    c.Other = Loc.T("Käufer (Sammelklage)", "Buyers (class action)");
                    AskDefend(c, Loc.T($"Käufer von „{g.GetNameSimple()}“ reichen in den USA eine Sammelklage ein ({(storm ? "fehlerhaftes Produkt" : "Lootboxen als Glücksspiel")}). Streitwert {G.MoneyShort(claim)}.", $"Buyers of \"{g.GetNameSimple()}\" file a US class action ({(storm ? "defective product" : "loot boxes as gambling")}). Claim {G.MoneyShort(claim)}."));
                    return;
                }

            // 5) Patentklage bei großen Firmen 2005–2018
            double realRev = Market.PlayerRevenueTTM() / Math.Max(0.05, Econ.Cpi());
            if (G.Year >= 2005 && G.Year <= 2018 && realRev > 50e6 && G.Chance(0.03 / 12 * 12 / 4))
            {
                double claim = G.Rand(1e6, 4e6) * Econ.Cpi();
                var c = New(4, null, -1, claim, 0.6, false);
                c.Other = Loc.T("Patentverwerter", "Patent assertion entity");
                AskDefend(c, Loc.T($"Ein Patentverwerter verklagt {G.CompanyName} wegen angeblicher Verletzung eines Online-Patents und fordert {G.MoneyShort(claim)}. Viele Firmen zahlen, weil ein Verfahren teuer ist.", $"A patent assertion entity sues {G.CompanyName} over an alleged online patent and demands {G.MoneyShort(claim)}. Many companies pay because litigation is expensive."));
            }
        }

        static double ProjectFinanceEstimate(gameScript g) => Math.Max(g.umsatzTotal, Econ.RefBudget(g.gameSize) * 1.5);

        static void AskDefend(LawCase c, string text)
        {
            double settleRaw = c.Claim * (c.Kind == 4 ? 0.35 : c.Kind == 3 ? 0.4 : 0.5);
            double settle = settleRaw * Departments.SettleFactor();
            var d = Decisions.Push("legal_defend", KindName(c.Kind) + (c.Other.Length > 0 ? ": " + c.Other : ""),
                text + Loc.T($"\n\nVergleich jetzt: {G.MoneyShort(settle)}. Vor Gericht: Erfolgschance etwa {G.Pct(c.WinChance, 0)}, Anwaltskosten etwa {G.MoneyShort(LawyerWeekly(c) * 28)}.", $"\n\nSettle now: {G.MoneyShort(settle)}. In court: about {G.Pct(c.WinChance, 0)} chance, legal costs about {G.MoneyShort(LawyerWeekly(c) * 28)}."),
                Loc.T("Vergleich schließen", "Settle"), Loc.T("Vor Gericht verteidigen", "Defend in court"));
            if (d != null) { d.A = c.Id; d.X = settle; d.ExpireWeek = G.Now + 4; }
        }

        /// <summary>Aus Workforce: Kündigungsschutzklage nach einer Entlassung mit Minimalabfindung.</summary>
        public static void LabourSuit(double severancePaid, double tenure)
        {
            if (!Cfg.Legal.Value || S == null) return;
            double claim = Math.Max(5000 * Econ.Cpi(), severancePaid * 1.2 + Econ.AvgWage(G.YearF) / 12 * tenure * 0.5);
            var c = New(5, null, -1, claim, 0.4, false);
            c.Other = Loc.T("Ehemalige Beschäftigte", "Former employee");
            c.NextStepWeek = G.Now + UnityEngine.Random.Range(8, 20);
            AskDefend(c, Loc.T($"Eine entlassene Person klagt gegen die Kündigung (Streitwert {G.MoneyShort(claim)}). Arbeitsgerichte entscheiden oft zugunsten der Beschäftigten.", $"A dismissed employee challenges the dismissal (claim {G.MoneyShort(claim)}). Labour courts often side with employees."));
        }

        static void OnSueDecision(Decision d, int opt)
        {
            if (opt != 0) return;
            var clone = G.Game(d.A);
            var c = New(0, clone, d.B, d.X, 0.35, true);
            c.Other = G.PubName(d.B);
            if (G.Chance(0.15)) { c.Injunction = true; News.Add(Loc.T($"Einstweilige Verfügung gegen „{(clone ? clone.GetNameSimple() : "?")}“ erwirkt.", $"Injunction granted against \"{(clone ? clone.GetNameSimple() : "?")}\"."), News.Company, d.B, true); }
            News.Add(Loc.T($"{G.CompanyName} verklagt {c.Other} wegen „{(clone ? clone.GetNameSimple() : "?")}“.", $"{G.CompanyName} sues {c.Other} over \"{(clone ? clone.GetNameSimple() : "?")}\"."), News.Company, d.B, true);
        }

        static void OnDefendDecision(Decision d, int opt)
        {
            var c = X.Cases.FirstOrDefault(x => x.Id == d.A); if (c == null || c.Status != 0) return;
            if (opt == 0)
            {
                G.Pay(d.X, Book.Legal, "legal.settle");
                Departments.Saved(d.X / Math.Max(0.5, Departments.SettleFactor()) - d.X);
                c.Status = 3; c.Result = -d.X; c.Injunction = false;
                News.Add(Loc.T($"{KindName(c.Kind)} beigelegt: Vergleich über {G.MoneyShort(d.X)}.", $"{KindName(c.Kind)} settled for {G.MoneyShort(d.X)}."), News.Company, c.OtherId);
                return;
            }
            c.Stage = 1;
        }

        public static void ContributeDemand()
        {
            if (!Cfg.Legal.Value) return;
            foreach (var c in Open.Where(x => x.Injunction && x.GameId >= 0)) Macro.Mul(c.GameId, c.PlayerIsPlaintiff ? 0.5 : 0.6, Loc.T("Einstweilige Verfügung", "Injunction"));
        }

        public static void Weekly()
        {
            if (S == null || !Cfg.Legal.Value) return;
            foreach (var c in Open.ToList())
            {
                // Offene Abwehrfälle ohne Entscheidung laufen bis zur Antwort nicht weiter
                if (!c.PlayerIsPlaintiff && c.Stage == 0) continue;
                double fee = LawyerWeekly(c);
                Departments.Saved(LawyerWeeklyRaw(c) - fee);
                G.Pay(fee, Book.Legal, "legal.fees"); c.Costs += fee;
                if (c.Injunction && G.Now - c.StartWeek > 8) c.Injunction = false;
                if (G.Now < c.NextStepWeek) continue;
                bool win = G.Chance(Math.Min(0.95, c.WinChance + Departments.WinBonus()));
                if (c.PlayerIsPlaintiff)
                {
                    if (win)
                    {
                        double award = c.Claim * G.Rand(0.4, 1.0);
                        G.Earn(award, Book.MiscIncome, "legal.award");
                        c.Status = 1; c.Result = award;
                        var oc = Market.Get(c.OtherId); if (oc != null) { oc.Cash -= award; oc.PendingShock -= 0.02; }
                        News.Add(Loc.T($"Urteil: {G.CompanyName} gewinnt gegen {c.Other} und erhält {G.MoneyShort(award)}.", $"Verdict: {G.CompanyName} wins against {c.Other} and receives {G.MoneyShort(award)}."), News.Company, c.OtherId, true);
                    }
                    else
                    {
                        double costs = c.Costs * 0.5;   // Prozesskosten der Gegenseite (teilweise)
                        G.Pay(costs, Book.Legal, "legal.costs");
                        c.Status = 2; c.Result = -costs;
                        News.Add(Loc.T($"Urteil: Klage gegen {c.Other} abgewiesen – Spielideen sind nicht geschützt.", $"Verdict: suit against {c.Other} dismissed – game ideas aren't protected."), News.Company, c.OtherId, true);
                    }
                }
                else
                {
                    if (win)
                    {
                        c.Status = 1; c.Result = 0;
                        News.Add(Loc.T($"Urteil: {G.CompanyName} gewinnt ({KindName(c.Kind)}).", $"Verdict: {G.CompanyName} wins ({KindName(c.Kind)})."), News.Company, c.OtherId, true);
                    }
                    else
                    {
                        double dmg = c.Claim * G.Rand(0.6, 1.2);
                        G.Pay(dmg, Book.Legal, "legal.damages");
                        c.Status = 2; c.Result = -dmg;
                        if (c.Kind == 3) Reputation.Change(-3, Loc.T("Sammelklage verloren", "Class action lost"));
                        if (OwnCorp.IsPublic) OwnCorp.Me.PendingShock -= Math.Min(0.06, dmg / Math.Max(1, OwnCorp.Me.MarketCap) * 2);
                        News.Add(Loc.T($"Urteil: {G.CompanyName} verliert ({KindName(c.Kind)}) und zahlt {G.MoneyShort(dmg)}.", $"Verdict: {G.CompanyName} loses ({KindName(c.Kind)}) and pays {G.MoneyShort(dmg)}."), News.Company, c.OtherId, true);
                    }
                }
                c.Injunction = false;
            }
        }
    }
}
