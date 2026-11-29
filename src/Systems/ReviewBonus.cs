using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Wertungsboni in Verträgen (seit 1.5) – wie der berühmte Metacritic-Bonus bei Fallout: New Vegas, der um einen Punkt
    /// verfehlt wurde. Publisher zahlen dir einen Bonus, wenn dein Spiel eine Zielwertung erreicht (bei Publishing-Vorschüssen
    /// steht die Klausel im Angebot, bei Publishern des Spiels kommt sie mit dem Vertrag). Du kannst Fremdentwicklern bei
    /// IP-Aufträgen selbst einen Bonus versprechen – das motiviert das Studio.
    /// Auftragsspiele des Spiels haben ihren Bonus schon im Grundspiel.
    /// </summary>
    public static class ReviewBonus
    {
        static ModState S => State.S;
        static IndustryState I => State.S.X.Ind;
        public static bool On => Cfg.ReviewBonus.Value && S != null && S.X != null && S.X.Ind != null;

        public static ReviewClause Add(int gameId, int partnerId, string partner, int dir, int target, double bonus, int target2, string source)
        {
            if (!On || target <= 0 || bonus <= 0) return null;
            var c = new ReviewClause { Id = I.NextClauseId++, GameId = gameId, PartnerId = partnerId, Partner = partner ?? "", Dir = dir, Target = target, Bonus = bonus, Target2 = target2, Source = source ?? "" };
            I.Clauses.Add(c);
            return c;
        }

        public static IEnumerable<ReviewClause> For(int gameId) => On ? I.Clauses.Where(c => c.GameId == gameId) : Enumerable.Empty<ReviewClause>();

        public static string Describe(ReviewClause c)
        {
            string two = c.Target2 > 0 ? Loc.T($", doppelt ab {c.Target2} %", $", double from {c.Target2}%") : "";
            return c.Dir == 0
                ? Loc.T($"{c.Partner} zahlt {G.MoneyShort(c.Bonus)} ab {c.Target} % Wertung{two}", $"{c.Partner} pays {G.MoneyShort(c.Bonus)} from a {c.Target}% rating{two}")
                : Loc.T($"Du zahlst {c.Partner} {G.MoneyShort(c.Bonus)} ab {c.Target} % Wertung{two}", $"You pay {c.Partner} {G.MoneyShort(c.Bonus)} from a {c.Target}% rating{two}");
        }

        static int Round5(double v) => (int)(Math.Round(v / 5.0) * 5);

        /// <summary>Bonusklausel für ein Publishing-Angebot: Ziel und Betrag (als Anteil am Vorschuss).</summary>
        public static void ForOffer(publisherScript p, gameScript g, out int target, out double frac)
        {
            target = G.Clamp(Round5(72 + p.stars / 8.0 + g.gameSize * 2 + G.Rand(-3, 3)), 70, 90);
            frac = G.Rand(0.15, 0.3);
        }

        /// <summary>Spiele, die ein NPC-Publisher für dich herausbringt, bekommen beim Release oft eine Bonusklausel.</summary>
        static void CheckPublisherContracts()
        {
            foreach (var g in G.AllGames)
            {
                if (g.developerID != G.PlayerId || g.publisherID == G.PlayerId || g.publisherID < 0 || g.inDevelopment || !g.isOnMarket) continue;
                if (I.ClauseChecked.Contains(g.myID)) continue;
                I.ClauseChecked.Add(g.myID);
                if (g.weeksOnMarket > 4) continue;
                if (I.Clauses.Any(c => c.GameId == g.myID)) continue;
                if (ProjectFinance.DealFor(g.myID) != null) continue;
                var p = G.Pub(g.publisherID);
                if (!p || G.IsMySub(p) || p.isPlayer) continue;
                if (!G.Chance(0.3 + p.stars / 250.0)) continue;
                int target = G.Clamp(Round5(72 + p.stars / 8.0 + g.gameSize * 2), 70, 90);
                double gar = Math.Max(0, g.pubAngebot_Garantiesumme);
                double exp = 0; try { exp = ProjectFinance.ExpectedRevenue(g); } catch { }
                double bonus = gar > 0 ? gar * G.Rand(0.15, 0.3) : exp * G.Rand(0.015, 0.03);
                if (bonus < 5000) continue;
                var c = Add(g.myID, p.myID, p.GetName(), 0, target, bonus, Math.Min(95, target + 8), "pub");
                if (c != null) News.Add(Loc.T($"Im Vertrag mit {p.GetName()} für „{g.GetNameSimple()}“: {Describe(c)}.", $"In the contract with {p.GetName()} for \"{g.GetNameSimple()}\": {Describe(c)}."), News.Own, G.PlayerId, true);
            }
            if (I.ClauseChecked.Count > 3000) I.ClauseChecked.RemoveRange(0, 1000);
        }

        public static void Weekly()
        {
            if (!On) return;
            CheckPublisherContracts();
            foreach (var c in I.Clauses.Where(x => x.Status == 0).ToList())
            {
                var g = G.Game(c.GameId);
                if (!g) { c.Status = 2; continue; }
                if (g.inDevelopment || g.reviewTotal <= 0 || !g.isOnMarket && g.sellsTotal <= 0) continue;
                int score = g.reviewTotal; c.Score = score;
                bool two = c.Target2 > 0 && score >= c.Target2;
                double pay = two ? c.Bonus * 2 : score >= c.Target ? c.Bonus : 0;
                string n = g.GetNameSimple();
                if (pay > 0)
                {
                    c.Status = 1;
                    if (c.Dir == 0)
                    {
                        G.Earn(pay, Book.DealIncome, "pub.reviewbonus");
                        if (c.PartnerId >= 0) Market.AddRev(c.PartnerId, -pay);
                        News.Add(Loc.T($"Wertungsbonus! „{n}“ erreicht {score} % – {c.Partner} zahlt {G.MoneyShort(pay)}.", $"Rating bonus! \"{n}\" reaches {score}% – {c.Partner} pays {G.MoneyShort(pay)}."), News.Own, G.PlayerId, true);
                    }
                    else
                    {
                        G.Pay(pay, Book.PartnerShare, "ip.reviewbonus");
                        Outsource.Spend("ip", pay);
                        if (c.PartnerId >= 0) Market.AddRev(c.PartnerId, pay);
                        News.Add(Loc.T($"„{n}“ erreicht {score} % – {c.Partner} bekommt den vereinbarten Bonus von {G.MoneyShort(pay)}.", $"\"{n}\" reaches {score}% – {c.Partner} receives the agreed bonus of {G.MoneyShort(pay)}."), News.Own, G.PlayerId, true);
                    }
                }
                else
                {
                    c.Status = 2;
                    int miss = c.Target - score;
                    News.Add(miss <= 2
                        ? Loc.T($"Bitter: „{n}“ verfehlt den Wertungsbonus ({c.Target} %) um {miss} Punkt(e).", $"Ouch: \"{n}\" misses the rating bonus ({c.Target}%) by {miss} point(s).")
                        : Loc.T($"„{n}“ verfehlt den Wertungsbonus ({score} % statt {c.Target} %).", $"\"{n}\" misses the rating bonus ({score}% instead of {c.Target}%)."), News.Own, G.PlayerId, c.Dir == 0);
                }
            }
            if (I.Clauses.Count > 400) I.Clauses.RemoveAll(c => c.Status != 0 && I.Clauses.Count > 300);
        }
    }
}
