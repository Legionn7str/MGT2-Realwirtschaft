using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>CEOs: echte Personen zu ihren echten Amtszeiten, danach erfundene Nachfolger.</summary>
    public static class Ceos
    {
        static ModState S => State.S;

        public static Ceo Get(int id) => S != null && id > 0 && S.Ceos.TryGetValue(id, out var c) ? c : null;
        public static Ceo Of(Company c) => c == null || S == null ? null : Get(c.CeoId);

        static bool Covers(RealData.RealCeo r, int year) => r.From <= year && (year < r.To || r.To >= 2099);

        public static void AssignInitial(Company c, publisherScript p)
        {
            if (c.IsPlayer) return;
            string en = p ? p.name_EN : "";
            var real = RealData.Ceos.FirstOrDefault(r => r.Company == en && Covers(r, G.Year));
            Ceo ceo = real != null ? GetOrCreateReal(real) : Generate(c.Country, p ? p.stars : 50);
            Appoint(c, ceo, false);
            c.FounderLed = real != null && real.From <= c.FoundedYear + 3;
        }

        static Ceo GetOrCreateReal(RealData.RealCeo r)
        {
            var ex = S.Ceos.Values.FirstOrDefault(x => x.Real && x.Name == r.Name && x.PlanCompany == r.Company);
            if (ex != null) return ex;
            var c = new Ceo
            {
                Id = 0, Name = r.Name, Real = true, Female = r.Female, BirthYear = r.Born,
                Vision = r.V, Mgmt = r.M, Finance = r.F, Charisma = r.C,
                PlanStartYear = r.From, PlanEndYear = r.To, PlanCompany = r.Company,
                Reputation = 45 + (r.V + r.M + r.F + r.C) / 8.0,
            };
            Register(c);
            return c;
        }

        public static void Register(Ceo c)
        {
            if (c.Id > 0 && S.Ceos.ContainsKey(c.Id)) return;
            c.Id = S.NextCeoId++;
            S.Ceos[c.Id] = c;
        }

        /// <summary>Erfundene Person, Qualität orientiert sich an der Studiostärke.</summary>
        public static Ceo Generate(int country, double quality)
        {
            bool fem = G.Chance(0.3);
            string first = fem ? RealData.FirstF[UnityEngine.Random.Range(0, RealData.FirstF.Length)] : RealData.FirstM[UnityEngine.Random.Range(0, RealData.FirstM.Length)];
            string last = RealData.Last[UnityEngine.Random.Range(0, RealData.Last.Length)];
            int baseQ = (int)G.Clamp(35 + quality * 0.35, 30, 80);
            int R() => (int)G.Clamp(baseQ + G.Gauss() * 12, 15, 95);
            return new Ceo
            {
                Id = 0, Name = first + " " + last, Female = fem, BirthYear = G.Year - UnityEngine.Random.Range(38, 62),
                Vision = R(), Mgmt = R(), Finance = R(), Charisma = R(), Reputation = G.Clamp(40 + G.Gauss() * 10, 15, 80),
            };
        }

        public static double CeoSalary(Company c, Ceo ceo)
        {
            double rev = c.IsPlayer ? Market.PlayerRevenueTTM() : c.RevTTM;
            double s = G.Clamp(rev * 0.002, 150000 * Econ.Cpi(), 30e6 * Econ.Cpi());
            return s * (0.7 + ceo.Overall / 100.0 * 0.6);
        }

        public static void Appoint(Company c, Ceo ceo, bool news)
        {
            if (c == null || ceo == null) return;
            Register(ceo);
            var prev = Of(c);
            if (prev != null && prev != ceo) { prev.CompanyId = -1; prev.EndWeek = G.Now; }
            if (ceo.CompanyId >= 0 && ceo.CompanyId != c.Id) { var old = Market.Get(ceo.CompanyId); if (old != null && old.CeoId == ceo.Id) old.CeoId = -1; }
            ceo.CompanyId = c.Id; ceo.StartWeek = G.Now; ceo.EndWeek = -1; ceo.Fired = false; ceo.Retired = false;
            if (!ceo.History.Contains(c.Id)) ceo.History.Add(c.Id);
            c.CeoId = ceo.Id;
            ceo.SalaryYear = CeoSalary(c, ceo);
            if (news)
                News.Add(Loc.T($"{ceo.Name} wird neue{(ceo.Female ? "" : "r")} CEO von {Market.NameOf(c)}.", $"{ceo.Name} becomes CEO of {Market.NameOf(c)}."), News.Company, c.Id, c.Stake(G.PlayerId) > 0.05 || G.IsMySub(G.Pub(c.Id)));
        }

        public static void Dismiss(Company c, Ceo ceo, bool fired)
        {
            if (ceo == null) return;
            ceo.CompanyId = -1; ceo.EndWeek = G.Now;
            if (fired) { ceo.Fired = true; ceo.Reputation = G.Clamp(ceo.Reputation - 10, 0, 100); }
            if (c != null && c.CeoId == ceo.Id) c.CeoId = -1;
            if (c != null) c.FounderLed = false;
        }

        // ------------------------------------------------------------------ Kandidaten
        static readonly Dictionary<int, KeyValuePair<int, List<Ceo>>> _cand = new Dictionary<int, KeyValuePair<int, List<Ceo>>>();

        /// <summary>Kandidatenliste (für die laufende Woche stabil).</summary>
        public static List<Ceo> Candidates(Company c, int n = 4)
        {
            if (_cand.TryGetValue(c.Id, out var kv) && kv.Key == G.Now) return kv.Value;
            var p = G.Pub(c.Id);
            double q = p ? p.stars : 60;
            var list = new List<Ceo>();
            for (int i = 0; i < n; i++)
            {
                var x = Generate(c.Country, q + G.Rand(-15, 25));
                // Profile: Visionär, Sanierer, Finanzexperte, Kommunikator
                switch (i % 4)
                {
                    case 0: x.Vision = Mathf.Clamp(x.Vision + 15, 0, 95); x.Finance = Mathf.Clamp(x.Finance - 8, 10, 95); break;
                    case 1: x.Mgmt = Mathf.Clamp(x.Mgmt + 15, 0, 95); x.Charisma = Mathf.Clamp(x.Charisma - 8, 10, 95); break;
                    case 2: x.Finance = Mathf.Clamp(x.Finance + 15, 0, 95); x.Vision = Mathf.Clamp(x.Vision - 8, 10, 95); break;
                    case 3: x.Charisma = Mathf.Clamp(x.Charisma + 15, 0, 95); x.Mgmt = Mathf.Clamp(x.Mgmt - 5, 10, 95); break;
                }
                x.SalaryYear = CeoSalary(c, x) * G.Rand(0.9, 1.25);
                list.Add(x);
            }
            _cand[c.Id] = new KeyValuePair<int, List<Ceo>>(G.Now, list);
            return list;
        }

        public static Ceo BoardPick(Company c)
        {
            return Candidates(c, 3).OrderByDescending(x => x.Overall + G.Rand(-5, 5)).First();
        }

        public static string Profile(Ceo x)
        {
            int max = Math.Max(Math.Max(x.Vision, x.Mgmt), Math.Max(x.Finance, x.Charisma));
            if (x.Vision == max) return Loc.T("Visionär", "Visionary");
            if (x.Mgmt == max) return Loc.T("Macher / Sanierer", "Operator");
            if (x.Finance == max) return Loc.T("Finanzexperte", "Finance expert");
            return Loc.T("Kommunikator", "Communicator");
        }

        // ------------------------------------------------------------------ Zeitablauf
        public static void Weekly()
        {
            foreach (var c in S.Companies.Values)
            {
                if (c.IsPlayer || c.Closed) continue;
                var ceo = Of(c);
                if (ceo == null) { var p = G.Pub(c.Id); Appoint(c, Generate(c.Country, p ? p.stars : 50), false); continue; }
                bool controlled = c.Stake(G.PlayerId) >= 0.5;
                if (controlled) continue;
                if (c.Pressure > 85 && G.Chance(0.015) && (!ceo.Real || G.Year >= 2026))
                {
                    News.Add(Loc.T($"Aufsichtsrat von {Market.NameOf(c)} trennt sich nach anhaltendem Druck von CEO {ceo.Name}.", $"{Market.NameOf(c)}'s board parts ways with CEO {ceo.Name} after sustained pressure."), News.Company, c.Id, c.Stake(G.PlayerId) > 0);
                    Dismiss(c, ceo, true);
                    Appoint(c, BoardPick(c), true);
                    c.Pressure = 20;
                    c.PendingShock += G.Rand(-0.02, 0.06);
                }
            }
        }

        public static void YearStart()
        {
            int y = G.Year;
            foreach (var c in S.Companies.Values)
            {
                if (c.IsPlayer || c.Closed) continue;
                var p = G.Pub(c.Id); if (!p) continue;
                bool controlled = c.Stake(G.PlayerId) >= 0.5 || G.IsMySub(p);
                var cur = Of(c);
                if (!controlled)
                {
                    var next = RealData.Ceos.FirstOrDefault(r => r.Company == p.name_EN && r.From == y);
                    if (next != null && (cur == null || cur.Name != next.Name))
                    {
                        var ceo = GetOrCreateReal(next);
                        if (cur != null) { cur.Retired = !cur.Fired; Dismiss(c, cur, false); }
                        Appoint(c, ceo, true);
                        c.PendingShock += (ceo.Overall - 60) / 400.0;
                        continue;
                    }
                }
                if (cur != null)
                {
                    bool realEnds = cur.Real && cur.PlanEndYear == y && cur.PlanEndYear < 2099 && !RealData.Ceos.Any(r => r.Company == p.name_EN && r.From == y);
                    bool retire = !cur.Real && cur.Age >= 64 && G.Chance(0.25);
                    bool realOld = cur.Real && y >= 2026 && cur.Age >= 70 && G.Chance(0.3);
                    if (realEnds || retire || realOld)
                    {
                        cur.Retired = true;
                        News.Add(Loc.T($"{cur.Name} tritt als CEO von {Market.NameOf(c)} zurück.", $"{cur.Name} steps down as CEO of {Market.NameOf(c)}."), News.Company, c.Id, c.Stake(G.PlayerId) > 0.05);
                        Dismiss(c, cur, false);
                        if (controlled)
                            Decisions.Push("ceo_vacant", Loc.T("CEO-Posten frei", "CEO position vacant"),
                                Loc.T($"{cur.Name} hat {Market.NameOf(c)} verlassen. Du kannst im Tochterfirmen-Fenster eine neue Studioleitung bestimmen – vorerst übernimmt der Aufsichtsrat eine Interimslösung.",
                                      $"{cur.Name} has left {Market.NameOf(c)}. You can appoint a new studio head in the subsidiaries window – the board installs an interim solution for now."), Loc.T("OK", "OK"));
                        Appoint(c, BoardPick(c), true);
                    }
                }
                if (Of(c) is Ceo now) now.SalaryYear = CeoSalary(c, now);
            }
        }

        /// <summary>NPC-Spiele: Vision des CEOs beeinflusst die Qualität, Management die Bugs.</summary>
        public static void OnNpcGameCreated(publisherScript p, gameScript g)
        {
            if (!Cfg.StockMarket.Value) return;
            if (G.IsMySub(p) && Subsidiaries.IsControlled(p.myID)) return;
            var c = Market.Get(p.myID); var ceo = Of(c);
            if (ceo == null) return;
            float mult = (float)(0.92 + ceo.Vision * 0.0016);
            g.points_gameplay *= mult; g.points_grafik *= mult; g.points_sound *= mult; g.points_technik *= mult;
            g.points_bugs *= (float)(1.2 - ceo.Mgmt * 0.004);
        }
    }
}
