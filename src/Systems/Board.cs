using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Eigener Vorstand (CFO, CTO, CMO, COO) und Abwerben von Managern.
    /// Vergütung wächst mit dem Umsatz (kleine Firma ab ca. 180.000 $ heute, Branchenriesen mehrere Millionen),
    /// Abfindungen sind vertraglich begrenzt (Deutschland: höchstens zwei Jahresgehälter nach Kodex).
    /// Echte Personen lassen sich nicht abwerben – sie bleiben bei ihren historischen Firmen.
    /// </summary>
    public static class Board
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;
        public const int CFO = 0, CTO = 1, CMO = 2, COO = 3;

        public static string RoleName(int r)
        {
            switch (r)
            {
                case CFO: return Loc.T("Finanzvorstand (CFO)", "Chief Financial Officer");
                case CTO: return Loc.T("Technikvorstand (CTO)", "Chief Technology Officer");
                case CMO: return Loc.T("Marketingvorstand (CMO)", "Chief Marketing Officer");
                default: return Loc.T("Vorstand Operatives (COO)", "Chief Operating Officer");
            }
        }
        public static string RoleShort(int r) => r == CFO ? "CFO" : r == CTO ? "CTO" : r == CMO ? "CMO" : "COO";
        public static string RoleEffect(int r)
        {
            switch (r)
            {
                case CFO: return Loc.T("Besseres Rating und Anleihezinsen, niedrigere Steuerquote, mildere Kursreaktion bei Prognosefehlern", "Better rating and bond rates, lower tax rate, milder reaction to guidance misses");
                case CTO: return Loc.T("Weniger Bugs in eigenen Spielen, etwas schnellere Entwicklung", "Fewer bugs in own games, slightly faster development");
                case CMO: return Loc.T("Mehr Verkäufe eigener Spiele (bis +5 %)", "More sales for own games (up to +5%)");
                default: return Loc.T("Niedrigere Betriebskosten, bessere Planung bei Tochterfirmen", "Lower operating costs, better planning at subsidiaries");
            }
        }

        public static void RegisterHandlers()
        {
            Decisions.Register("exec_poached", OnPoachedDecision);
            Decisions.Register("exec_renew", OnRenewDecision);
        }

        public static Exec Of(int role) => S == null ? null : X.Board.FirstOrDefault(e => e.Role == role);
        public static double Skill(int role) { if (S == null || !Cfg.Board.Value) return 0; var e = Of(role); return e != null ? e.Skill : 0; }

        // ------------------------------------------------------------------ Wirkungen
        public static double IrDamping() { double s = Skill(CFO); return s <= 0 ? 0 : G.Clamp((s - 50) / 200.0, 0, 0.2); }
        public static double TaxBonus() { double s = Skill(CFO); return s <= 0 ? 0 : G.Clamp((s - 50) / 45.0 * 0.01, 0, 0.01); }
        public static float WorkFactor() { double s = Skill(CTO); return s <= 0 ? 1f : (float)(1 + G.Clamp((s - 50) / 50.0 * 0.03, -0.01, 0.03)); }
        public static double OfficeFactor() { double s = Skill(COO); return s <= 0 ? 1 : 1 - G.Clamp((s - 40) / 55.0 * 0.06, 0, 0.06); }
        public static double SubCapability() { double s = Skill(COO); return s <= 0 ? 0 : G.Clamp((s - 50) * 0.05, -1, 2.5); }

        public static void ContributeDemand()
        {
            double s = Skill(CMO);
            if (s <= 0) return;
            double f = 1 + G.Clamp((s - 50) / 50.0 * 0.05, -0.02, 0.05);
            foreach (var g in G.AllGames)
                if (g.isOnMarket && g.publisherID == G.PlayerId) Macro.Mul(g.myID, f, "CMO");
        }

        // ------------------------------------------------------------------ Vergütung
        public static double MarketSalary(int skill)
        {
            double rev = Math.Max(Market.PlayerRevenueTTM(), 1e6 * Econ.Cpi());
            double b = G.Clamp(rev * 0.0015, 180000 * Econ.Cpi(), 12e6 * Econ.Cpi());
            return b * (0.6 + skill / 100.0 * 0.8);
        }

        public static double SeveranceCap(int months) => G.CountryId == 5 ? Math.Min(months, 24) : months;

        public static double SeveranceCost(Exec e)
        {
            int remaining = Math.Max(0, (e.ContractEnd - G.Now) / 4);
            return Math.Min(remaining, SeveranceCap(e.SeveranceMonths)) * e.Salary / 12.0;
        }

        static int SkillFor(Ceo c, int role) => role == CFO ? c.Finance : role == CTO ? c.Vision : role == CMO ? c.Charisma : c.Mgmt;
        public static int BestRole(Ceo c)
        {
            int best = 0, v = -1;
            for (int r = 0; r < 4; r++) { int s = SkillFor(c, r); if (s > v) { v = s; best = r; } }
            return best;
        }

        // ------------------------------------------------------------------ Kandidaten vom Arbeitsmarkt
        public static List<Exec> Pool()
        {
            if (S == null) return new List<Exec>();
            if (G.Now - X.PoolWeek >= 12 || X.ExecPool.Count == 0)
            {
                X.PoolWeek = G.Now;
                X.ExecPool.Clear();
                double studio = 40; try { studio = 35 + G.M.GetStudioLevel(G.M.studioPoints) * 4; } catch { }
                for (int r = 0; r < 4; r++)
                    for (int i = 0; i < 2; i++)
                    {
                        var c = Ceos.Generate(G.CountryId, studio + G.Rand(-10, 25));
                        int skill = Mathf.Clamp(SkillFor(c, r) + UnityEngine.Random.Range(0, 12), 25, 95);
                        X.ExecPool.Add(new Exec
                        {
                            Id = X.NextExecId++, Name = c.Name, Role = r, Skill = skill, Age = c.Age, Country = G.CountryId,
                            Salary = MarketSalary(skill) * G.Rand(0.9, 1.2), Loyalty = 60
                        });
                    }
            }
            return X.ExecPool;
        }

        public static double AcceptChance(Exec cand, double salary, int severanceMonths)
        {
            double p = 0.55 + G.Clamp((salary / Math.Max(1, cand.Salary) - 1) * 1.5, -0.5, 0.35) + (severanceMonths - 12) / 48.0 * 0.15;
            if (Market.PlayerRevenueTTM() < 5e6 * Econ.Cpi() && cand.Skill > 75) p -= 0.15;
            return G.Clamp(p, 0.05, 0.97);
        }

        public static string Hire(Exec cand, double salary, int severanceMonths, int years, out bool accepted)
        {
            accepted = false;
            if (!Cfg.Board.Value) return Loc.T("Vorstand ist in der Konfiguration deaktiviert.", "Board is disabled in config.");
            if (Of(cand.Role) != null) return Loc.T("Diese Position ist besetzt – erst den bisherigen Vorstand abberufen.", "This seat is taken – remove the current officer first.");
            if (!G.Chance(AcceptChance(cand, salary, severanceMonths)))
            {
                X.ExecPool.Remove(cand);
                return Loc.T($"{cand.Name} hat abgesagt.", $"{cand.Name} declined.");
            }
            X.ExecPool.Remove(cand);
            cand.Salary = salary; cand.SeveranceMonths = severanceMonths; cand.ContractEnd = G.Now + years * 48; cand.HiredWeek = G.Now;
            cand.Loyalty = 55 + (salary / Math.Max(1, MarketSalary(cand.Skill)) - 1) * 60;
            X.Board.Add(cand);
            accepted = true;
            News.Add(Loc.T($"{cand.Name} wird {RoleName(cand.Role)} bei {G.CompanyName}.", $"{cand.Name} becomes {RoleName(cand.Role)} at {G.CompanyName}."), News.Own, -1, true);
            return null;
        }

        public static string Dismiss(Exec e)
        {
            if (e == null || !X.Board.Contains(e)) return Loc.T("Nicht gefunden.", "Not found.");
            double sev = SeveranceCost(e);
            if (sev > 0) G.Pay(sev, Book.Severance, "board.severance");
            X.Board.Remove(e);
            News.Add(Loc.T($"{e.Name} verlässt den Vorstand ({RoleShort(e.Role)}). Abfindung: {G.MoneyShort(sev)}.", $"{e.Name} leaves the board ({RoleShort(e.Role)}). Severance: {G.MoneyShort(sev)}."), News.Own);
            return null;
        }

        // ------------------------------------------------------------------ Abwerben bei NPC-Firmen
        public static IEnumerable<Ceo> PoachTargets()
        {
            if (S == null) return Enumerable.Empty<Ceo>();
            return S.Ceos.Values.Where(c => c.CompanyId >= 0 && !c.Retired && c.CompanyId != G.PlayerId)
                .Where(c => { var co = Market.Get(c.CompanyId); return co != null && !co.Closed && !co.IsPlayer && !G.IsMySub(G.Pub(co.Id)); })
                .OrderByDescending(c => Math.Max(Math.Max(c.Vision, c.Mgmt), Math.Max(c.Finance, c.Charisma)));
        }

        public static double PoachSalary(Ceo c, int role) => Math.Max(c.SalaryYear, MarketSalary(SkillFor(c, role))) * 1.35;
        public static double SigningBonus(Ceo c, int role) => PoachSalary(c, role) * 0.75;

        public static double PoachChance(Ceo c, double premium)
        {
            if (c.Real) return 0;
            var co = Market.Get(c.CompanyId);
            double p = 0.3 + G.Clamp(premium, 0, 1) * 0.4 + (co != null ? co.Pressure / 100.0 * 0.35 : 0);
            if (co != null && co.RevTTM > Market.PlayerRevenueTTM() * 3) p -= 0.15;
            return G.Clamp(p, 0.03, 0.9);
        }

        /// <summary>CEO einer NPC-Firma als Vorstand (role 0–3) oder als CEO einer Tochter (subPubId) abwerben.</summary>
        public static string Poach(Ceo c, int role, int subPubId, double premium, out bool ok)
        {
            ok = false;
            if (!Cfg.Board.Value) return Loc.T("Vorstand ist in der Konfiguration deaktiviert.", "Board is disabled in config.");
            if (c == null) return Loc.T("Nicht gefunden.", "Not found.");
            var from = Market.Get(c.CompanyId);
            if (c.Real) return Loc.T($"{c.Name} lehnt ab – {c.Name.Split(' ')[0]} ist fest mit {(from != null ? Market.NameOf(from) : "der Firma")} verbunden.", $"{c.Name} declines – firmly tied to {(from != null ? Market.NameOf(from) : "the company")}.");
            bool asBoard = subPubId < 0;
            if (asBoard && Of(role) != null) return Loc.T("Diese Vorstandsposition ist besetzt.", "This board seat is taken.");
            double salary = PoachSalary(c, role) * (1 + premium);
            double bonus = SigningBonus(c, role) * (1 + premium);
            if (!G.CanSpend(bonus)) return Loc.T("Nicht genug Geld für den Antrittsbonus.", "Not enough money for the signing bonus.");
            if (!G.Chance(PoachChance(c, premium)))
            {
                if (from != null) from.Pressure = Math.Max(0, from.Pressure - 5);
                return Loc.T($"{c.Name} bleibt bei {(from != null ? Market.NameOf(from) : "der bisherigen Firma")}.", $"{c.Name} stays at {(from != null ? Market.NameOf(from) : "the current company")}.");
            }
            G.Pay(bonus, Book.Severance, "board.signing");
            if (from != null)
            {
                Ceos.Dismiss(from, c, false);
                try { Ceos.Appoint(from, Ceos.BoardPick(from), true); } catch { }
                from.PendingShock -= 0.03;
            }
            if (asBoard)
            {
                X.Board.Add(new Exec
                {
                    Id = X.NextExecId++, Name = c.Name, Role = role, Skill = Mathf.Clamp(SkillFor(c, role), 20, 98), Age = c.Age, Country = G.CountryId,
                    Salary = salary, SeveranceMonths = 12, ContractEnd = G.Now + 3 * 48, HiredWeek = G.Now, Loyalty = 65, FromCompany = from != null ? from.Id : -1, FromCeoId = c.Id
                });
                c.CompanyId = -2; // beim Spieler im Vorstand
                News.Add(Loc.T($"Coup: {c.Name} wechselt von {(from != null ? Market.NameOf(from) : "?")} als {RoleShort(role)} zu {G.CompanyName}.", $"Coup: {c.Name} moves from {(from != null ? Market.NameOf(from) : "?")} to {G.CompanyName} as {RoleShort(role)}."), News.Own, -1, true);
            }
            else
            {
                var sub = Market.Get(subPubId);
                if (sub == null) return Loc.T("Tochterfirma nicht gefunden.", "Subsidiary not found.");
                Ceos.Appoint(sub, c, true);
                News.Add(Loc.T($"{c.Name} wechselt von {(from != null ? Market.NameOf(from) : "?")} an die Spitze deiner Tochter {Market.NameOf(sub)}.", $"{c.Name} moves from {(from != null ? Market.NameOf(from) : "?")} to lead your subsidiary {Market.NameOf(sub)}."), News.Subs, sub.Id, true);
            }
            ok = true;
            return null;
        }

        // ------------------------------------------------------------------ Takt
        public static void Weekly()
        {
            if (S == null || !Cfg.Board.Value) return;
            double s = Skill(CTO);
            if (s > 40)
            {
                float f = (float)(1 - 0.004 * (s - 40) / 55.0);
                foreach (var g in G.AllGames)
                    if (g.inDevelopment && g.developerID == G.PlayerId && g.points_bugs > 0) g.points_bugs *= f;
            }
        }

        public static void Monthly()
        {
            if (S == null) return;
            if (!Cfg.Board.Value) return;
            double pay = X.Board.Sum(e => e.Salary) / 12.0;
            if (pay > 0) G.Pay(pay, Book.MiscExpense, "board.salary");
            foreach (var e in X.Board.ToList())
            {
                double market = MarketSalary(e.Skill);
                double drift = 60 + (e.Salary / Math.Max(1, market) - 1) * 60;
                e.Loyalty += (G.Clamp(drift, 10, 95) - e.Loyalty) * 0.05;
                if (G.Now >= e.ContractEnd - 8 && G.Now < e.ContractEnd - 4)
                {
                    var d = Decisions.Push("exec_renew", Loc.T("Vorstandsvertrag läuft aus", "Board contract expiring"),
                        Loc.T($"Der Vertrag von {e.Name} ({RoleShort(e.Role)}, Fähigkeit {e.Skill}) endet in einem Monat. Marktübliches Gehalt: {G.MoneyShort(market)} pro Jahr, aktuell {G.MoneyShort(e.Salary)}.",
                              $"The contract of {e.Name} ({RoleShort(e.Role)}, skill {e.Skill}) ends in a month. Market pay: {G.MoneyShort(market)} per year, currently {G.MoneyShort(e.Salary)}."),
                        Loc.T("Um drei Jahre verlängern (+5 % Gehalt)", "Extend by three years (+5% pay)"),
                        Loc.T("Auslaufen lassen", "Let it expire"));
                    if (d != null) { d.A = e.Id; d.ExpireWeek = e.ContractEnd; }
                }
                if (G.Now >= e.ContractEnd)
                {
                    X.Board.Remove(e);
                    News.Add(Loc.T($"Der Vertrag von {e.Name} ({RoleShort(e.Role)}) ist ausgelaufen.", $"{e.Name}'s contract ({RoleShort(e.Role)}) has expired."), News.Own);
                    continue;
                }
                // Abwerbeversuche der Konkurrenz
                double p = (0.03 + (e.Skill - 60) / 400.0 + (e.Loyalty < 40 ? 0.06 : 0) + (e.Salary < market * 0.9 ? 0.05 : 0)) / 12.0;
                if (G.Chance(Math.Max(0, p)))
                {
                    var rival = Market.Active.Where(c => !c.IsPlayer && !G.IsMySub(G.Pub(c.Id)) && c.RevTTM > 0).OrderByDescending(c => c.RevTTM).Take(15).OrderBy(_ => G.Rand(0, 1)).FirstOrDefault();
                    if (rival == null) continue;
                    double offer = Math.Max(market, e.Salary) * G.Rand(1.25, 1.6);
                    var d = Decisions.Push("exec_poached", Loc.T("Abwerbeversuch", "Poaching attempt"),
                        Loc.T($"{Market.NameOf(rival)} bietet {e.Name} ({RoleShort(e.Role)}) {G.MoneyShort(offer)} pro Jahr – bisher {G.MoneyShort(e.Salary)}.",
                              $"{Market.NameOf(rival)} offers {e.Name} ({RoleShort(e.Role)}) {G.MoneyShort(offer)} per year – currently {G.MoneyShort(e.Salary)}."),
                        Loc.T($"Gegenangebot: Gehalt auf {G.MoneyShort(offer * 0.95)}", $"Counter-offer: pay {G.MoneyShort(offer * 0.95)}"),
                        Loc.T($"Halteprämie zahlen ({G.MoneyShort(e.Salary * 0.5)})", $"Pay retention bonus ({G.MoneyShort(e.Salary * 0.5)})"),
                        Loc.T("Ziehen lassen", "Let them go"));
                    if (d != null) { d.A = e.Id; d.B = rival.Id; d.X = offer; d.ExpireWeek = G.Now + 3; }
                }
            }
        }

        static void OnPoachedDecision(Decision d, int opt)
        {
            var e = X.Board.FirstOrDefault(x => x.Id == d.A); if (e == null) return;
            var rival = Market.Get(d.B);
            if (opt == 0) { e.Salary = d.X * 0.95; e.Loyalty = Math.Min(95, e.Loyalty + 20); return; }
            if (opt == 1)
            {
                G.Pay(e.Salary * 0.5, Book.Severance, "board.retain");
                if (G.Chance(0.6)) { e.Loyalty = Math.Min(95, e.Loyalty + 12); News.Add(Loc.T($"{e.Name} bleibt dank Halteprämie.", $"{e.Name} stays thanks to a retention bonus."), News.Own); return; }
                News.Add(Loc.T($"{e.Name} nimmt die Prämie mit und wechselt trotzdem.", $"{e.Name} takes the bonus and leaves anyway."), News.Own);
            }
            X.Board.Remove(e);
            News.Add(Loc.T($"{e.Name} wechselt zu {(rival != null ? Market.NameOf(rival) : "einem Konkurrenten")}.", $"{e.Name} joins {(rival != null ? Market.NameOf(rival) : "a rival")}."), News.Own, -1, true);
            if (OwnCorp.IsPublic) OwnCorp.Me.PendingShock -= 0.01;
        }

        static void OnRenewDecision(Decision d, int opt)
        {
            var e = X.Board.FirstOrDefault(x => x.Id == d.A); if (e == null || opt != 0) return;
            e.Salary *= 1.05; e.ContractEnd = Math.Max(e.ContractEnd, G.Now) + 3 * 48; e.Loyalty = Math.Min(95, e.Loyalty + 8);
        }
    }
}
