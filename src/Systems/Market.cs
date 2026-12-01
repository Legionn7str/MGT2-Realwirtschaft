using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Unternehmen, Schattenbilanzen der NPC-Firmen, Bewertung und Aktienkurse.
    /// </summary>
    public static partial class Market
    {
        static ModState S => State.S;

        public static Company Get(int id) => S != null && S.Companies.TryGetValue(id, out var c) ? c : null;

        public static Company Player
        {
            get { var c = Get(G.PlayerId); return c ?? CreatePlayer(); }
        }

        public static IEnumerable<Company> Listed => S == null ? Enumerable.Empty<Company>() : S.Companies.Values.Where(c => c.Listed && !c.Delisted && !c.Closed);
        public static IEnumerable<Company> Active => S == null ? Enumerable.Empty<Company>() : S.Companies.Values.Where(c => !c.Closed);

        public static string NameOf(Company c)
        {
            if (c == null) return "?";
            if (c.IsPlayer) return G.CompanyName;
            var p = G.Pub(c.Id);
            if (p) { try { c.Name = p.GetName(); } catch { } }
            return string.IsNullOrEmpty(c.Name) ? "#" + c.Id : c.Name;
        }

        // =================================================================== Aufbau
        public static void Init()
        {
            CreatePlayer();
            SyncCompanies(true);
            foreach (var d in RealData.Deals)
                if (d.Year < G.Year || (d.Year == G.Year && d.Month < G.Month)) ApplyDeal(d, true);
            foreach (var c in S.Companies.Values) RefreshSlowData(c);
            UpdateAllValuations(true);
        }

        public static Company CreatePlayer()
        {
            if (S == null) return null;
            if (S.Companies.TryGetValue(G.PlayerId, out var ex)) return ex;
            var c = new Company { Id = G.PlayerId, IsPlayer = true, Country = G.CountryId, FoundedYear = G.Year, Name = G.CompanyName };
            c.Shares = 10_000_000;
            c.Holders[G.PlayerId] = c.Shares;
            c.Vol = 0.035; c.Beta = 1.1;
            S.Companies[c.Id] = c;
            double v = PlayerValuation();
            c.Price = Math.Max(0.01, v / c.Shares);
            c.PrivateValue = v;
            return c;
        }

        public static void SyncCompanies(bool initial = false)
        {
            foreach (var p in G.Publishers)
            {
                if (!p.isUnlocked || p.isPlayer || p.myID == G.PlayerId) continue;
                if (!S.Companies.ContainsKey(p.myID)) Create(p, initial);
            }
            foreach (var c in S.Companies.Values.ToList())
            {
                if (c.IsPlayer || c.Closed) continue;
                var p = G.Pub(c.Id);
                bool closed = !p || (p.Geschlossen() && !G.IsMySub(p));
                if (closed) CloseCompany(c);
            }
        }

        static Company Create(publisherScript p, bool initial)
        {
            var c = new Company { Id = p.myID, Country = p.country, FoundedYear = p.date_year };
            try { c.Name = p.GetName(); } catch { c.Name = p.name_EN; }
            c.Employees = Econ.NpcEmployees(p, G.YearF);
            c.Shares = 10_000_000;
            c.Holders[Holders.Insiders] = c.Shares;
            c.Payout = p.publisher ? G.Rand(0.15, 0.4) : G.Rand(0.0, 0.2);
            c.Vol = 0.028 + (1 - p.stars / 100.0) * 0.035 + (p.publisher ? 0 : 0.01);
            c.Beta = G.Rand(0.8, 1.4);
            c.Trust = 50 + p.stars * 0.25;
            S.Companies[c.Id] = c;
            SeedFinances(c, p);
            RefreshSlowData(c);
            double v = Valuation(c, p);
            c.PrivateValue = v;
            c.Price = Math.Max(0.01, v / c.Shares);
            c.YearOpenPrice = c.Price;
            Ceos.AssignInitial(c, p);

            string en = p.name_EN ?? "";
            if (RealData.IpoYear.TryGetValue(en, out int y) && y <= G.Year)
                List(c, p, quiet: initial || y < G.Year);
            else if (initial && !RealData.IpoYear.ContainsKey(en) && G.Year >= 2026 && p.stars > 70 && G.Chance(0.3))
                List(c, p, quiet: true);
            return c;
        }

        static void SeedFinances(Company c, publisherScript p)
        {
            double weekly = 0;
            foreach (var g in G.AllGames)
            {
                if (!g.isOnMarket || g.inDevelopment) continue;
                bool isPub = g.publisherID == p.myID, isDev = g.developerID == p.myID;
                if (!isPub && !isDev) continue;
                double units = 0; int n = 0;
                if (g.sellsPerWeek != null) for (int i = 0; i < Math.Min(4, g.sellsPerWeek.Length); i++) { units += Math.Max(0, g.sellsPerWeek[i]); n++; }
                if (n > 0) units /= n;
                double rev = units * Econ.NetPerUnit(g, G.YearF);
                double share = isPub && isDev ? 1 : isPub ? 0.85 : 0.15;
                weekly += rev * share;
            }
            double wage = Econ.AvgWage(G.YearF) / 48.0;
            weekly += c.Employees * wage * G.Rand(0.4, 0.9); // Katalog, Lizenzen, Auftragsarbeit
            double cost = CostModel(c, weekly);
            for (int i = 0; i < 48; i++) { c.RevW[i] = weekly * G.Rand(0.85, 1.15); c.CostW[i] = cost * G.Rand(0.95, 1.05); }
            c.Cash = cost * 48 * G.Rand(0.2, 0.7) + Math.Max(0, weekly - cost) * 48 * G.Rand(0.5, 2.0);
            c.LastYRev = weekly * 48; c.PrevYRev = c.LastYRev * G.Rand(0.85, 1.1);
            c.LastYProfit = (weekly - cost) * 48;
            c.ExpQProfit = (weekly - cost) * 12;
        }

        static double CostModel(Company c, double weekRev)
        {
            double wage = Econ.AvgWage(G.YearF) / 48.0;
            double payroll = c.Employees * wage * 1.35;
            double variable = Math.Max(0, weekRev) * 0.27;
            var ceo = Ceos.Of(c);
            double eff = ceo != null ? 1.08 - ceo.Mgmt * 0.0016 : 1.0;
            return (payroll + variable) * eff;
        }

        /// <summary>Langsam veränderliche Daten: IP-Wert, Pipeline, Mitarbeiter (monatlich).</summary>
        public static void RefreshSlowData(Company c)
        {
            if (c.IsPlayer || c.Closed) return;
            var p = G.Pub(c.Id); if (!p) return;
            double ip = 0, pipe = 0;
            foreach (var g in G.AllGames)
            {
                try
                {
                    if (g.ownerID == c.Id && g.mainIP == g.myID && g.sellsTotal > 0 && !g.inDevelopment) ip += g.GetIpWert();
                    if (g.developerID == c.Id && g.inDevelopment)
                        pipe += Econ.RefBudget(g.gameSize) * (0.8 + g.hype / 100.0 * 1.5);
                }
                catch { }
            }
            c.IpValue = ip; c.Pipeline = pipe;
            try { c.BaseValue = p.GetFirmenwert(); } catch { }
            c.Employees = Econ.NpcEmployees(p, G.YearF);
            try { c.Name = p.GetName(); } catch { }
        }

        public static double Quality(Company c, publisherScript p)
        {
            double q = 0.8 + (p ? p.stars : 50) / 100.0 * 0.4;
            var ceo = Ceos.Of(c);
            if (ceo != null) q += (ceo.Overall - 55) / 250.0 + (ceo.Charisma - 50) / 500.0;
            q += G.Clamp((c.Hits - c.Flops) * 0.02, -0.15, 0.15);
            q += (c.Trust - 60) / 400.0;
            return G.Clamp(q, 0.55, 1.6);
        }

        /// <summary>Branchenübliche operative Marge von Spielefirmen (EA, Ubisoft, Take-Two usw. liegen langfristig bei etwa 8–20 %).</summary>
        public const double NormMargin = 0.12;

        /// <summary>
        /// Operativer Unternehmenswert aus Umsatz und Gewinn, mit Leitplanken gegen unsinnige Bewertungen:
        /// normalisierter Gewinn (ein einzelner Hit zählt nicht voll), Gewinnmultiplikator 5–40,
        /// Umsatzmultiplikator 0,25–6 (Ausnahmen wie CD Projekt 2020 lagen kurz darüber).
        /// </summary>
        public static double OperatingValue(double rev, double profTTM, double profLastYear, double revLastYear, double revPrevYear, double q, out double normProfit, out double multiple)
        {
            rev = Math.Max(0, rev);
            // Ein Ausreißerjahr (Umsatz weit über dem Vorjahr) wird stärker zur Branchenmarge hin gedämpft.
            double spike = revLastYear > 1 && revPrevYear > 1 ? revLastYear / revPrevYear : 1;
            double wNorm = spike > 2 ? 0.45 : spike > 1.4 ? 0.35 : 0.25;
            normProfit = (1 - wNorm) * (0.65 * profTTM + 0.35 * profLastYear) + wNorm * rev * NormMargin;
            double growth = revPrevYear > 1 ? G.Clamp(revLastYear / revPrevYear - 1, -0.5, 1.0) : 0;
            double gAdj = G.Clamp(1 + growth * 0.35, 0.8, 1.3);
            double qAdj = G.Clamp(0.55 + 0.45 * q, 0.8, 1.25);
            multiple = G.Clamp(S.Market.PE * qAdj * gAdj, 5, 40);
            double v;
            if (normProfit > 0) v = normProfit * multiple;
            else v = rev * G.Clamp(0.45 * qAdj * gAdj, 0.25, 1.0);   // Verlustbringer: niedriges Umsatzvielfaches
            if (rev > 0) v = G.Clamp(v, rev * 0.25, rev * 6.0);
            return Math.Max(0, v);
        }

        public static double Valuation(Company c, publisherScript p)
        {
            double rev = c.RevTTM;
            double q = Quality(c, p);
            double v = OperatingValue(rev, c.ProfitTTM, c.LastYProfit, c.LastYRev, c.PrevYRev, q, out _, out _);
            // Pipeline als Kapitalwert der erwarteten Projektgewinne (nicht als volles Budget),
            // IP-Wert gedeckelt, damit alte Marken eine kleine Firma nicht künstlich aufblähen.
            v += c.Pipeline * 0.3;
            v += Math.Min(c.IpValue * 0.3, Math.Max(rev, 1e5) * 1.5);
            v += c.Cash - c.Debt;
            // Untergrenzen: Substanzwert (Kasse) und ein Teil des Kaufpreises aus dem Spiel
            v = Math.Max(v, c.Cash * 0.9 - c.Debt + c.IpValue * 0.1);
            v = Math.Max(v, Math.Min(c.BaseValue * 0.4, Math.Max(rev, 1e5) * 3));
            return Math.Max(v, 1e5 * Econ.Cpi());
        }

        /// <summary>Kontrollrechnung für das Log: Top-Firmen mit Umsatz, Gewinn, KGV und EV/Umsatz.</summary>
        public static void LogValuationCheck()
        {
            try
            {
                var top = Active.Where(c => c.PrivateValue > 0).OrderByDescending(c => c.PrivateValue).Take(12).ToList();
                var sb = new System.Text.StringBuilder();
                sb.Append($"Bewertungs-Check {G.Year} (Markt-KGV {S.Market.PE:0.0}):");
                foreach (var c in top)
                {
                    double rev = c.IsPlayer ? PlayerRevenueTTM() : c.RevTTM, prof = c.IsPlayer ? PlayerProfitTTM() : c.ProfitTTM;
                    string pe = prof > 0 ? (c.PrivateValue / prof).ToString("0.0") : "-";
                    string evs = rev > 0 ? (c.PrivateValue / rev).ToString("0.00") : "-";
                    sb.Append($"\n  {NameOf(c)}: Wert {G.MoneyShort(c.PrivateValue)}, Umsatz {G.MoneyShort(rev)}, Gewinn {G.MoneyShort(prof)}, KGV {pe}, EV/Umsatz {evs}");
                }
                Plugin.Log.LogInfo(sb.ToString());
            }
            catch (Exception e) { Plugin.Err("ValuationCheck", e); }
        }

        // =================================================================== Spielerfirma
        /// <summary>Gewinn der letzten 12 Monate nach normaler Steuer, ohne die tatsächlichen Steuerzahlungen (seit 1.10).</summary>
        public static double PlayerProfitTTM()
        {
            var o = S.Own;
            int filled = o.MonthRev.Count(x => x != 0);
            if (filled >= 6) return o.MonthProfit.Sum() * 12.0 / Math.Max(12, filled);
            double last = Taxes.NetYear(true), cur = Taxes.NetYear(false);
            double curAnn = cur * 12.0 / Math.Max(1, G.Month);
            return last != 0 ? (last + curAnn) / 2 : curAnn;
        }

        /// <summary>Gewinn der letzten 12 Monate vor Steuern (für Rating und Anleihen: EBITDA-Näherung).</summary>
        public static double PlayerPreTaxTTM()
        {
            var o = S.Own;
            int filled = o.MonthRev.Count(x => x != 0);
            if (filled >= 6 && o.MonthPreTax != null) return o.MonthPreTax.Sum() * 12.0 / Math.Max(12, filled);
            double last = Taxes.PreTaxYear(true), cur = Taxes.PreTaxYear(false);
            double curAnn = cur * 12.0 / Math.Max(1, G.Month);
            return last != 0 ? (last + curAnn) / 2 : curAnn;
        }

        public static double PlayerRevenueTTM()
        {
            var o = S.Own;
            int filled = o.MonthRev.Count(x => x != 0);
            if (filled >= 6) return o.MonthRev.Sum() * 12.0 / Math.Max(12, filled);
            double last = 0, cur = 0;
            try { for (int i = 50; i < 100; i++) { last += G.M.finanzenJahrLast[i]; cur += G.M.finanzenJahr[i]; } } catch { }
            double curAnn = cur * 12.0 / Math.Max(1, G.Month);
            return last > 0 ? (last + curAnn) / 2 : curAnn;
        }

        static double _playerIp, _playerPipe; static int _playerSlowWeek = -99;

        /// <summary>
        /// Zwischenspeicher leeren (beim Laden eines Spielstands). Ohne das blieben IP- und Projektwert
        /// eines vorher geladenen, späteren Spielstands hängen und blähten den Firmenwert auf.
        /// </summary>
        public static void ResetCaches()
        {
            _playerSlowWeek = -99; _playerIp = 0; _playerPipe = 0;
            _topCapWeek = -1; _topCapCache = 0;
        }

        public static double PlayerValuation()
        {
            int since = G.Now - _playerSlowWeek;
            if (since > 4 || since < 0)   // auch neu rechnen, wenn das Datum zurückspringt
            {
                _playerSlowWeek = G.Now; _playerIp = 0; _playerPipe = 0;
                foreach (var g in G.AllGames)
                {
                    try
                    {
                        if (g.ownerID == G.PlayerId && g.mainIP == g.myID && g.sellsTotal > 0) _playerIp += g.GetIpWert();
                        if (g.developerID == G.PlayerId && g.inDevelopment) _playerPipe += Econ.RefBudget(g.gameSize) * (0.8 + g.hype / 100.0 * 1.5);
                    }
                    catch { }
                }
            }
            double prof = PlayerProfitTTM(), rev = PlayerRevenueTTM();
            double q = 0.9;
            try { q += G.M.GetStudioLevel(G.M.studioPoints) * 0.03; } catch { }
            q += (S.Rep.Trust - 60) / 300.0;
            q = G.Clamp(q, 0.6, 1.6);
            double lastRev = 0, lastProf = 0;
            try { for (int i = 50; i < 100; i++) lastRev += G.M.finanzenJahrLast[i]; } catch { }
            lastProf = Taxes.NetYear(true);
            double prevRev = S.X.PrevYearRevenue > 0 ? S.X.PrevYearRevenue : lastRev;
            double v = OperatingValue(rev, prof, lastProf, lastRev, prevRev, q, out _, out _);
            double cash = G.UnlimitedMoney ? 0 : G.Money;
            v += cash - (G.M ? G.M.kredit : 0) - Credit.BondDebt() - Bank.Debt();
            v += Math.Min(_playerIp * 0.3, Math.Max(rev, 1e5) * 1.5) + _playerPipe * 0.3;
            v += Chips.AssetValue();   // Fabriken im Bau, Fabrik-Beteiligungen, laufende Chip-Entwürfe
            // Tochterfirmen
            foreach (var p in G.Publishers) if (G.IsMySub(p)) { var sc = Get(p.myID); if (sc != null) v += sc.PrivateValue > 0 ? sc.PrivateValue * 0.8 : 0; }
            return Math.Max(v, 5e4 * Econ.Cpi());
        }

        // =================================================================== Wochenablauf
        public static void ScanGames()
        {
            foreach (var g in G.AllGames)
            {
                GameTrack t;
                if (!S.Tracks.TryGetValue(g.myID, out t))
                {
                    t = new GameTrack { LastSells = g.sellsTotal };
                    t.Released = !g.inDevelopment && (g.isOnMarket || g.sellsTotal > 0) && !g.schublade;
                    if (t.Released) { t.ReleaseWeek = G.Now - g.weeksOnMarket; t.Review = g.reviewTotal; t.Judged = true; }
                    S.Tracks[g.myID] = t;
                    continue;
                }
                long delta = g.sellsTotal - t.LastSells;
                t.LastSells = g.sellsTotal;
                if (!t.Released && !g.inDevelopment && g.isOnMarket && !g.schublade && !g.pubAngebot && !g.auftragsspiel)
                {
                    t.Released = true; t.ReleaseWeek = G.Now; t.Review = g.reviewTotal;
                    try { OnRelease(g, t); } catch (Exception e) { Plugin.Err("OnRelease", e); }
                }
                if (delta > 0)
                {
                    Attribute(g, delta);
                    if (t.Released && G.Now - t.ReleaseWeek < 4) t.FirstMonthUnits += delta;
                    if (delta > t.PeakWeekly) t.PeakWeekly = delta;
                }
                if (t.Released && !t.Judged && G.Now - t.ReleaseWeek >= 4)
                {
                    t.Judged = true;
                    try { JudgeLaunch(g, t); } catch (Exception e) { Plugin.Err("JudgeLaunch", e); }
                }
                if (g.gameTyp == 1 && g.isOnMarket && g.abonnements > 0 && G.Week == 4 && !g.IsMyGame())
                    AddRev(g.publisherID >= 0 ? g.publisherID : g.developerID, g.abonnements * 12.0 * Econ.Cpi() / Econ.Cpi(2010));
            }
        }

        static void Attribute(gameScript g, long units)
        {
            double rev = units * Econ.NetPerUnit(g, G.YearF);
            int pub = g.publisherID, dev = g.developerID;
            if (pub < 0) pub = dev;
            bool pPub = pub == G.PlayerId, pDev = dev == G.PlayerId;
            if (pPub && pDev) return;
            if (pPub && !pDev)
            {
                double share = 0.2; try { share = g.PUBOFFER_GetGewinnbeteiligung() / 100.0; } catch { }
                AddRev(dev, rev * share);
            }
            else if (!pPub && pDev) AddRev(pub, rev * 0.8);
            else if (pub == dev) AddRev(pub, rev);
            else { AddRev(pub, rev * 0.85); AddRev(dev, rev * 0.15); }
            try { Funding.OnGameRevenue(g, rev); } catch (Exception e) { Plugin.Err("Funding.OnGameRevenue", e); }
        }

        public static void AddRev(int id, double v)
        {
            var c = Get(id);
            if (c == null || c.IsPlayer) return;
            if (c.ParentId >= 0) { var par = Get(c.ParentId); if (par != null && !par.IsPlayer) { par.WeekRev += v; return; } }
            c.WeekRev += v;
        }

        static double ExpectedReview(Company c)
        {
            if (c.RecentReviews.Count > 0) return c.RecentReviews.Average();
            var p = G.Pub(c.Id);
            return p ? 35 + p.stars * 0.45 : 62;
        }

        static void OnRelease(gameScript g, GameTrack t)
        {
            int review = g.reviewTotal;
            bool minor = g.typ_addon || g.typ_addonStandalone || g.typ_budget || g.typ_bundle || g.typ_bundleAddon || g.typ_goty || g.typ_mmoaddon;
            var dev = Get(g.developerID);
            var pub = g.publisherID != g.developerID ? Get(g.publisherID) : null;
            foreach (var pair in new[] { new KeyValuePair<Company, double>(dev, 1.0), new KeyValuePair<Company, double>(pub, 0.6) })
            {
                var c = pair.Key; if (c == null || c.Closed) continue;
                double expected = ExpectedReview(c);
                double surprise = (review - expected) / 15.0;
                double weight = G.Clamp(0.25 + 0.15 * g.gameSize, 0.25, 1.1) * (minor ? 0.3 : 1);
                double shock = G.Clamp(surprise * 0.06 * weight * pair.Value, -0.3, 0.25);
                c.PendingShock += shock;
                if (!minor)
                {
                    c.RecentReviews.Add(review);
                    if (c.RecentReviews.Count > 8) c.RecentReviews.RemoveAt(0);
                    if (review < 50) { c.Flops++; c.Pressure = G.Clamp(c.Pressure + 12 * weight, 0, 100); }
                    else if (review >= 85) { c.Hits++; c.Pressure = G.Clamp(c.Pressure - 12 * weight, 0, 100); }
                    var ceo = Ceos.Of(c);
                    if (ceo != null && pair.Value >= 1) { ceo.Games++; ceo.ReviewSum += review; ceo.Reputation = G.Clamp(ceo.Reputation + (review - 70) * 0.15, 0, 100); }
                }
                if (c.Listed && !c.IsPlayer && Math.Abs(shock) >= 0.04 && (c.Stake(G.PlayerId) > 0 || c.MarketCap > TopCap(15)))
                {
                    string dir = shock > 0 ? Loc.T("steigt", "rises") : Loc.T("fällt", "falls");
                    News.Add(Loc.T($"{NameOf(c)}-Aktie {dir} nach Release von „{g.GetNameSimple()}“ (Wertung {review} %).",
                                   $"{NameOf(c)} stock {dir} after release of \"{g.GetNameSimple()}\" (rating {review}%)."), News.Company, c.Id, c.Stake(G.PlayerId) > 0.01);
                }
            }
            try { Catalog.OnRelease(g); } catch (Exception e) { Plugin.Err("Catalog.OnRelease", e); }
            try { PassDeals.OnRelease(g); } catch (Exception e) { Plugin.Err("PassDeals.OnRelease", e); }
            try { Reviews.OnRelease(g); } catch (Exception e) { Plugin.Err("Reviews.OnRelease", e); }
        }

        static void JudgeLaunch(gameScript g, GameTrack t)
        {
            var c = Get(g.developerID);
            if (c == null || g.typ_addon || g.typ_budget || g.typ_bundle) return;
            if (c.Launches > 0 && c.AvgLaunchUnits > 0)
            {
                double ratio = t.FirstMonthUnits / c.AvgLaunchUnits;
                double shock = G.Clamp(Math.Log(Math.Max(0.05, ratio)) * 0.05, -0.12, 0.12);
                c.PendingShock += shock;
                if (c.Listed && Math.Abs(shock) > 0.05 && c.Stake(G.PlayerId) > 0)
                    News.Add(ratio > 1 ? Loc.T($"Starke Verkaufszahlen für „{g.GetNameSimple()}“ – {NameOf(c)} übertrifft Erwartungen.", $"Strong sales for \"{g.GetNameSimple()}\" – {NameOf(c)} beats expectations.")
                                       : Loc.T($"„{g.GetNameSimple()}“ verkauft sich schwach – Analysten senken Ziele für {NameOf(c)}.", $"\"{g.GetNameSimple()}\" sells poorly – analysts cut targets for {NameOf(c)}."), News.Company, c.Id);
            }
            c.AvgLaunchUnits = c.Launches == 0 ? t.FirstMonthUnits : c.AvgLaunchUnits * 0.7 + t.FirstMonthUnits * 0.3;
            c.Launches++;
        }

        static double _topCapCache; static int _topCapWeek = -1;
        static double TopCap(int rank)
        {
            if (_topCapWeek == G.Now) return _topCapCache;
            _topCapWeek = G.Now;
            var caps = Listed.Select(x => x.MarketCap).OrderByDescending(x => x).ToList();
            _topCapCache = caps.Count > rank ? caps[rank] : 0;
            return _topCapCache;
        }

        public static void WeeklyFinance()
        {
            double rate = InterestRate(G.YearF) / 48.0;
            foreach (var c in S.Companies.Values)
            {
                if (c.IsPlayer || c.Closed) continue;
                var p = G.Pub(c.Id);
                double rev = c.WeekRev; c.WeekRev = 0;
                double cost = CostModel(c, rev);
                if (p && G.IsMySub(p))
                {
                    // Tochterfirma: Kosten trägt der Spieler (Verwaltungskosten/Budgets), Gewinnanteil fließt an ihn.
                    double share = 0.2; try { share = G.Games.tf_gewinnbeteiligungTochterfirma / 100.0; } catch { }
                    cost = rev * share + CostModel(c, 0) * 0.15;
                }
                cost += c.Debt * rate;
                c.RevW[c.Ring] = rev; c.CostW[c.Ring] = cost;
                c.Ring = (c.Ring + 1) % 48;
                c.RevQ += rev; c.CostQ += cost; c.RevY += rev; c.CostY += cost;
                c.Cash += rev - cost;
                if (c.Cash < 0) { c.Debt += -c.Cash; c.Cash = 0; }
                else if (c.Debt > 0 && c.Cash > cost * 24) { double pay = Math.Min(c.Debt, c.Cash - cost * 24); c.Debt -= pay; c.Cash -= pay; }
                c.Pressure = G.Clamp(c.Pressure * 0.995, 0, 100);
                c.Sentiment *= 0.97;
                if (c.Debt > Math.Max(c.RevTTM * 1.2, 1e5) && G.Chance(0.02))
                {
                    c.PendingShock -= 0.08;
                    c.Pressure = G.Clamp(c.Pressure + 10, 0, 100);
                    if (c.Listed || c.Stake(G.PlayerId) > 0)
                        News.Add(Loc.T($"{NameOf(c)} meldet finanzielle Schwierigkeiten.", $"{NameOf(c)} reports financial difficulties."), News.Company, c.Id, c.Stake(G.PlayerId) > 0);
                    try { Funding.NpcNeedsMoney(c); } catch { }
                }
            }
        }

        public static double InterestRate(double year)
        {
            double[] x = { 1976, 1981, 1990, 2000, 2008, 2010, 2020, 2022, 2024 };
            double[] y = { 0.08, 0.15, 0.09, 0.07, 0.05, 0.035, 0.03, 0.06, 0.065 };
            if (year >= 2026) return 0.06;
            for (int i = 1; i < x.Length; i++) if (year <= x[i]) return y[i - 1] + (y[i] - y[i - 1]) * (year - x[i - 1]) / (x[i] - x[i - 1]);
            return 0.06;
        }

        // =================================================================== Kurse
        public static void UpdateAllValuations(bool setPrices)
        {
            foreach (var c in S.Companies.Values)
            {
                if (c.Closed) continue;
                var p = c.IsPlayer ? null : G.Pub(c.Id);
                double v = c.IsPlayer ? PlayerValuation() : Valuation(c, p);
                c.Fair = v / Math.Max(1, c.Shares);
                c.PrivateValue = v;
                if (setPrices && !c.Listed) c.Price = c.Fair;
            }
        }

        public static void WeeklyPrices()
        {
            var m = S.Market;
            double drift, shock; string phase;
            if (G.Year < 2026) Econ.History(G.Year, G.Month, G.Week, out drift, out shock, out phase);
            else RegimeStep(out drift, out shock, out phase);
            double vol = 0.018 * Cfg.MarketVolatility.Value;
            double rm = drift + vol * G.Gauss() + shock;
            m.IndexPrev = m.Index;
            m.Index = Math.Max(10, m.Index * Math.Exp(rm));
            m.Mood = G.Clamp(m.Mood * 0.95 + rm * 3, -1, 1);
            m.PE = Econ.BasePE(G.YearF) * Math.Exp(m.Mood * 0.25);
            if (phase != m.Phase && !string.IsNullOrEmpty(phase))
                News.Add(Loc.T("Börse: Neue Marktphase – ", "Market: new phase – ") + phase, News.Market, -1, true);
            m.Phase = phase;
            if (shock <= -0.05) { m.LastCrashWeek = G.Now; News.Add(Loc.T($"Kurssturz an den Börsen: Spieleindex {G.Pct(shock, 0)} in einer Woche.", $"Market crash: games index {G.Pct(shock, 0)} in one week."), News.Market, -1, true); }
            m.IndexW.Add((float)m.Index); if (m.IndexW.Count > 104) m.IndexW.RemoveAt(0);

            foreach (var c in S.Companies.Values)
            {
                if (c.Closed) continue;
                var p = c.IsPlayer ? null : G.Pub(c.Id);
                double v = c.IsPlayer ? PlayerValuation() : Valuation(c, p);
                double fair = v / Math.Max(1, c.Shares);
                c.Fair = fair; c.PrivateValue = v;
                if (!c.Listed || c.Delisted)
                {
                    c.PrevPrice = c.Price; c.Price = Math.Max(0.01, fair);
                    continue;
                }
                double eps = c.Vol * Cfg.MarketVolatility.Value * G.Gauss();
                double sh = c.PendingShock * 0.6; c.PendingShock -= sh;
                double r = c.Beta * rm + 0.06 * Math.Log(Math.Max(0.0001, fair) / c.Price) + eps + sh + c.Sentiment * 0.01;
                r = G.Clamp(r, -0.6, 0.6);
                c.PrevPrice = c.Price;
                c.Price = Math.Max(0.01, c.Price * Math.Exp(r));
                c.HistW.Add((float)c.Price); if (c.HistW.Count > 104) c.HistW.RemoveAt(0);
                if (c.High52 <= 0 || c.HistW.Count <= 1) { c.High52 = c.Price; c.Low52 = c.Price; }
                int from = Math.Max(0, c.HistW.Count - 48);
                c.High52 = c.HistW.Skip(from).Max(); c.Low52 = c.HistW.Skip(from).Min();
            }
        }

        static void RegimeStep(out double drift, out double shock, out string phase)
        {
            var m = S.Market;
            m.RegimeWeeks++;
            if (m.RegimeWeeks > 30 && G.Chance(m.Regime == 0 ? 0.012 : 0.03))
            {
                m.Regime = m.Regime == 0 ? (G.Chance(0.7) ? 1 : 2) : 0; m.RegimeWeeks = 0;
            }
            drift = m.Regime == 0 ? 0.0025 : m.Regime == 1 ? -0.004 : 0.0003;
            phase = m.Regime == 0 ? Loc.T("Bullenmarkt", "Bull market") : m.Regime == 1 ? Loc.T("Bärenmarkt", "Bear market") : Loc.T("Seitwärtsmarkt", "Sideways market");
            shock = 0;
            if (G.Now - m.LastCrashWeek > 200 && G.Chance(0.002)) { shock = -G.Rand(0.12, 0.28); m.Regime = 1; m.RegimeWeeks = 0; phase = Loc.T("Börsencrash", "Market crash"); }
        }

        public static void MonthlyHistory()
        {
            var m = S.Market;
            if (m.IndexMStart < 0) m.IndexMStart = G.Now;
            m.IndexM.Add((float)m.Index);
            foreach (var c in S.Companies.Values)
            {
                if (c.Closed) continue;
                if (!c.Listed && !c.IsPlayer && c.Stake(G.PlayerId) <= 0) continue;
                if (c.HistMStart < 0) c.HistMStart = G.Now;
                c.HistM.Add((float)c.Price);
                if (c.HistM.Count > 1200) c.HistM.RemoveAt(0);
            }
        }

        // =================================================================== Quartal / Jahr
        public static void QuarterEnd()
        {
            foreach (var c in S.Companies.Values)
            {
                if (c.IsPlayer || c.Closed) continue;
                double q = c.RevQ - c.CostQ;
                if (c.Listed && c.ExpQProfit != 0)
                {
                    double scale = Math.Max(Math.Abs(c.ExpQProfit), c.RevQ * 0.05 + 1);
                    double surprise = (q - c.ExpQProfit) / scale;
                    double shock = G.Clamp(surprise * 0.05, -0.12, 0.12);
                    c.PendingShock += shock;
                    if (Math.Abs(shock) >= 0.05 && (c.Stake(G.PlayerId) > 0 || c.MarketCap > TopCap(10)))
                        News.Add(shock > 0 ? Loc.T($"{NameOf(c)} übertrifft die Quartalserwartungen (Gewinn {G.MoneyShort(q)}).", $"{NameOf(c)} beats quarterly expectations (profit {G.MoneyShort(q)}).")
                                           : Loc.T($"{NameOf(c)} verfehlt die Quartalserwartungen (Gewinn {G.MoneyShort(q)}).", $"{NameOf(c)} misses quarterly expectations (profit {G.MoneyShort(q)})."), News.Company, c.Id);
                    if (shock < -0.05) c.Pressure = G.Clamp(c.Pressure + 6, 0, 100);
                    if (shock > 0.05) c.Pressure = G.Clamp(c.Pressure - 4, 0, 100);
                }
                double trend = c.LastQProfit != 0 ? G.Clamp((q - c.LastQProfit) / Math.Max(1, Math.Abs(c.LastQProfit)), -0.3, 0.3) : 0;
                c.LastQProfit = q; c.LastQRev = c.RevQ;
                c.ExpQProfit = q * (1 + trend * 0.5) * G.Rand(0.92, 1.08);
                c.RevQ = 0; c.CostQ = 0;
            }
        }

        public static void YearEnd()
        {
            foreach (var c in S.Companies.Values)
            {
                if (c.IsPlayer || c.Closed) continue;
                double profit = c.RevY - c.CostY;
                double rate = Econ.CorporateTax(c.Country, G.YearF);
                double taxable = profit;
                if (taxable > 0 && c.TaxLoss > 0) { double use = Math.Min(c.TaxLoss, taxable); taxable -= use; c.TaxLoss -= use; }
                if (profit < 0) c.TaxLoss += -profit;
                double tax = Math.Max(0, taxable) * rate;
                c.Cash -= tax;
                if (c.Cash < 0) { c.Debt += -c.Cash; c.Cash = 0; }
                bool pays = (c.Listed || c.Stake(G.PlayerId) > 0) && profit - tax > 0 && c.Cash > 0;
                c.DPS = 0;
                if (pays)
                {
                    double div = Math.Min(c.Cash * 0.5, (profit - tax) * c.Payout);
                    if (div > 0)
                    {
                        c.DPS = div / Math.Max(1, c.Shares);
                        c.Cash -= div;
                        double mine = c.Held(G.PlayerId) * c.DPS;
                        if (mine > 1)
                        {
                            G.Earn(mine, Book.DividendIncome, "dividends");
                            c.MyDividends += mine;
                            News.Add(Loc.T($"Dividende von {NameOf(c)}: {G.MoneyShort(mine)} gutgeschrieben.", $"Dividend from {NameOf(c)}: {G.MoneyShort(mine)} received."), News.Own, c.Id, true);
                        }
                    }
                }
                c.PrevYRev = c.LastYRev; c.LastYRev = c.RevY; c.LastYProfit = profit;
                c.RevY = 0; c.CostY = 0;
                c.YearOpenPrice = c.Price;
            }
        }

        public static void YearStart()
        {
            // Historische und simulierte Börsengänge
            foreach (var c in S.Companies.Values.ToList())
            {
                if (c.IsPlayer || c.Closed || c.Listed || c.Delisted || c.ParentId >= 0) continue;
                var p = G.Pub(c.Id); if (!p || G.IsMySub(p)) continue;
                string en = p.name_EN ?? "";
                bool hist = RealData.IpoYear.TryGetValue(en, out int y) && y == G.Year;
                bool sim = false;
                if (G.Year >= 2026)
                {
                    double min = Econ.RefBudget(3) * 12;
                    int age = G.Year - c.FoundedYear;
                    if (age >= 5 && c.PrivateValue > min && c.ProfitTTM > 0 && G.Chance(0.08)) sim = true;
                }
                if (hist || sim) List(c, p, quiet: false);
            }
        }

        // =================================================================== Börsengang / Rückzug
        public static string MakeTicker(string name)
        {
            string up = new string((name ?? "X").ToUpperInvariant().Where(ch => ch >= 'A' && ch <= 'Z').ToArray());
            if (up.Length == 0) up = "GAME";
            string[] words = (name ?? "").Split(new[] { ' ', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
            string t = words.Length >= 2 ? string.Concat(words.Take(4).Select(w => char.ToUpperInvariant(w[0]))) : up.Substring(0, Math.Min(4, up.Length));
            if (t.Length < 2) t = up.Substring(0, Math.Min(3, up.Length));
            string baseT = t; int n = 1;
            while (S.Companies.Values.Any(c => c.Ticker == t)) { t = baseT + n; n++; }
            return t;
        }

        public static void List(Company c, publisherScript p, bool quiet)
        {
            if (c.Listed) return;
            c.Listed = true; c.Delisted = false;
            c.ListedWeek = G.Now;
            c.Exchange = Econ.ExchangeFor(c.Country, G.YearF);
            c.Ticker = MakeTicker(NameOf(c));
            double v = Valuation(c, p);
            double pre = v / Math.Max(1, c.Shares);
            double floatPct = quiet ? G.Rand(0.45, 0.75) : G.Rand(0.2, 0.35);
            if (quiet)
            {
                // Bereits länger börsennotiert: typische Streuung
                long ins = c.Held(Holders.Insiders);
                long keep = (long)(ins * (1 - floatPct));
                long moved = ins - keep;
                c.Holders[Holders.Insiders] = keep;
                c.AddHolding(Holders.FreeFloat, (long)(moved * 0.5));
                c.AddHolding(Holders.Institutions, moved - (long)(moved * 0.5));
                c.Price = pre;
            }
            else
            {
                long newShares = (long)(c.Shares * floatPct / (1 - floatPct));
                double ipoPrice = pre * G.Rand(0.85, 0.95);
                c.Shares += newShares;
                c.AddHolding(Holders.FreeFloat, (long)(newShares * 0.6));
                c.AddHolding(Holders.Institutions, newShares - (long)(newShares * 0.6));
                c.Cash += newShares * ipoPrice * 0.94;
                c.Price = ipoPrice * (1 + G.Rand(-0.05, 0.25) + S.Market.Mood * 0.1);
                News.Add(Loc.T($"Börsengang: {NameOf(c)} startet an der {c.Exchange} ({c.Ticker}) mit {G.Price(c.Price)} je Aktie.",
                               $"IPO: {NameOf(c)} debuts on {c.Exchange} ({c.Ticker}) at {G.Price(c.Price)} per share."), News.Market, c.Id, true);
            }
            c.PrevPrice = c.Price; c.YearOpenPrice = c.Price; c.High52 = c.Price; c.Low52 = c.Price;
            c.HistW.Clear(); c.HistW.Add((float)c.Price);
            // Spieler-Beteiligung aus Finanzierungsrunden bleibt automatisch als Aktien erhalten.
        }

        static void CloseCompany(Company c)
        {
            if (c.Closed) return;
            c.Closed = true;
            bool wasListed = c.Listed;
            c.Listed = false; c.Delisted = true; c.DelistedWeek = G.Now; c.DelistReason = "closed";
            long mine = c.Held(G.PlayerId);
            if (mine > 0)
            {
                double residual = Math.Max(0, c.Cash - c.Debt) / Math.Max(1, c.Shares) * mine;
                if (residual > 0) G.CapitalFlow(residual, "Liquidation");
                Taxes.AddGain(residual - c.MyCost);
                News.Add(Loc.T($"{NameOf(c)} wurde geschlossen. Deine Anteile wurden mit {G.MoneyShort(residual)} abgefunden.", $"{NameOf(c)} closed. Your stake was settled for {G.MoneyShort(residual)}."), News.Own, c.Id, true);
                c.MyCost = 0;
            }
            else if (wasListed) News.Add(Loc.T($"{NameOf(c)} wurde geschlossen und von der Börse genommen.", $"{NameOf(c)} closed and was delisted."), News.Market, c.Id);
            var ceo = Ceos.Of(c); if (ceo != null) { ceo.CompanyId = -1; ceo.EndWeek = G.Now; }
            try { Funding.OnCompanyClosed(c); } catch { }
        }

        public static Company FindByName(string en)
        {
            foreach (var p in G.Publishers) if (p.name_EN == en) return Get(p.myID);
            return null;
        }

        public static void CheckHistoricalDeals()
        {
            foreach (var d in RealData.Deals) if (d.Year == G.Year && d.Month == G.Month) ApplyDeal(d, false);
        }

        static void ApplyDeal(RealData.Deal d, bool quiet)
        {
            var t = FindByName(d.Target);
            var acq = string.IsNullOrEmpty(d.Acquirer) ? null : FindByName(d.Acquirer);
            ApplyDealTo(t, acq, d.Kind, d.Premium, quiet);
        }

        /// <summary>Übernahme (0), Insolvenz (1) oder Fusion (2) zwischen NPC-Firmen ausführen.</summary>
        public static void ApplyDealTo(Company t, Company acq, int kind, double premium, bool quiet)
        {
            if (t == null || t.Closed || t.ParentId >= 0 || t.IsPlayer) return;
            if (t.Stake(G.PlayerId) >= 0.5) return; // Spieler kontrolliert die Firma – Geschichte verläuft anders
            if (acq != null && acq.IsPlayer) acq = null;
            long mine = t.Held(G.PlayerId);
            double px = t.Listed ? t.Price : t.Fair;
            switch (kind)
            {
                case 0: // Übernahme
                    {
                        double price = px * (1 + premium);
                        if (mine > 0)
                        {
                            G.CapitalFlow(mine * price, "Übernahme");
                            Taxes.AddGain(mine * price - t.MyCost);
                            if (!quiet) News.Add(Loc.T($"{NameOf(t)} wird übernommen – deine Aktien wurden für {G.MoneyShort(mine * price)} angedient.", $"{NameOf(t)} is acquired – your shares were tendered for {G.MoneyShort(mine * price)}."), News.Own, t.Id, true);
                            t.MyCost = 0;
                        }
                        if (!quiet) News.Add(Loc.T($"Übernahme: {(acq != null ? NameOf(acq) : "Ein Investor")} kauft {NameOf(t)} für {G.MoneyShort(t.Shares * price)}.", $"Acquisition: {(acq != null ? NameOf(acq) : "An investor")} buys {NameOf(t)} for {G.MoneyShort(t.Shares * price)}."), News.Market, t.Id, mine == 0);
                        if (acq != null) { acq.Cash -= t.Shares * price; if (acq.Cash < 0) { acq.Debt += -acq.Cash; acq.Cash = 0; } t.ParentId = acq.Id; }
                        t.Holders.Clear(); t.Holders[acq != null ? acq.Id : Holders.Institutions] = t.Shares;
                        t.Listed = false; t.Delisted = true; t.DelistedWeek = G.Now; t.DelistReason = acq != null ? "acq:" + acq.Id : "acq";
                        break;
                    }
                case 1: // Insolvenz
                    {
                        if (mine > 0)
                        {
                            Taxes.AddGain(-t.MyCost);
                            if (!quiet) News.Add(Loc.T($"{NameOf(t)} ist insolvent. Deine Aktien sind wertlos.", $"{NameOf(t)} went bankrupt. Your shares are worthless."), News.Own, t.Id, true);
                            t.MyCost = 0;
                        }
                        else if (!quiet) News.Add(Loc.T($"Insolvenz: {NameOf(t)} meldet Konkurs an.", $"Bankruptcy: {NameOf(t)} files for bankruptcy."), News.Market, t.Id, true);
                        t.Holders.Clear(); t.Holders[Holders.Insiders] = t.Shares;
                        t.Price = 0.01; t.Cash = 0; t.Debt = 0;
                        t.Listed = false; t.Delisted = true; t.DelistedWeek = G.Now; t.DelistReason = "bankrupt";
                        break;
                    }
                case 2: // Fusion
                    {
                        if (acq == null) return;
                        if (mine > 0 && acq.Price > 0)
                        {
                            long newShares = (long)(mine * px / acq.Price);
                            acq.Shares += newShares; acq.AddHolding(G.PlayerId, newShares); acq.MyCost += t.MyCost; t.MyCost = 0;
                            if (!quiet) News.Add(Loc.T($"Fusion: Deine {NameOf(t)}-Aktien wurden in {G.Num(newShares)} {NameOf(acq)}-Aktien getauscht.", $"Merger: your {NameOf(t)} shares were exchanged for {G.Num(newShares)} {NameOf(acq)} shares."), News.Own, acq.Id, true);
                        }
                        else if (!quiet) News.Add(Loc.T($"Fusion: {NameOf(t)} und {NameOf(acq)} schließen sich zusammen.", $"Merger: {NameOf(t)} and {NameOf(acq)} combine."), News.Market, acq.Id, true);
                        acq.Cash += t.Cash; acq.Debt += t.Debt; t.Cash = 0; t.Debt = 0;
                        t.ParentId = acq.Id; t.Holders.Clear(); t.Holders[acq.Id] = t.Shares;
                        t.Listed = false; t.Delisted = true; t.DelistedWeek = G.Now; t.DelistReason = "merger:" + acq.Id;
                        break;
                    }
            }
        }
    }
}
