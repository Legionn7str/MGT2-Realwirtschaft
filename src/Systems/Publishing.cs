using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>Vertragsbedingungen, die der Spieler im Fenster zusammenstellt.</summary>
    public class PubTerms
    {
        public int Model = 1;                // 0 Garantie, 1 Vorschuss mit Verrechnung
        public double Advance, Royalty;
        public int EscPick;                  // 0 aus, 1 = 50 %, 2 = 100 %, 3 = 150 %, 4 = 200 % der erwarteten Stückzahl
        public int StepPick = 1;             // +5 / +10 / +15 Punkte
        public int TermYears = 5;            // 0 = unbefristet
        public bool Option, Brand, AllRights, Showcase;
        public double Marketing, ExtraBudget;
        public int ExtraWeeks;
        public List<int> Ports = new List<int>();

        public static readonly double[] EscFactors = { 0, 0.5, 1.0, 1.5, 2.0 };
        public static readonly double[] Steps = { 0.05, 0.10, 0.15 };
        public static readonly int[] Terms = { 3, 5, 7, 10, 0 };
        public double Royalty2 => Royalty + Steps[Mathf.Clamp(StepPick, 0, 2)];
    }

    /// <summary>
    /// Publishing-Börse (seit 1.13): alle Spiele, die du gerade als Publisher übernehmen kannst – fertige Angebote, Pitches
    /// (Spiele reiner Entwicklerstudios in Entwicklung) und Neuauflagen alter Spiele pleitegegangener Rechteinhaber.
    /// Verträge mit Vorschuss (verrechenbar oder als Garantie), gestaffelter Beteiligung, Laufzeit, Option, Marketing-Zusage,
    /// Markenkauf, Vertriebsrechten und Ports; Gutachten, Bieterkampf, Ruf als Publisher, Indie-Label und Studiokauf.
    /// </summary>
    public static class Publishing
    {
        static ModState S => State.S;
        public static PubState P => State.S?.X?.Pub;
        public static bool On { get { try { return Cfg.PubExchange.Value && State.Active && P != null; } catch { return false; } } }

        public static void RegisterHandlers()
        {
            Decisions.Register("pub_ready", OnReady);
            Decisions.Register("pub_alpha", OnAlpha);
            Decisions.Register("pub_renew", OnRenew);
            Decisions.Register("pub_studio", OnStudioOffer);
            Decisions.Register("pub_option", (d, o) => { if (o == 0) UI.Windows.Publishing.ShowCand(d.A); });
        }

        public static void ResetCaches()
        {
            _est.Clear(); _estWeek = -1; _ratioWeek = -999; _npuWeek = -999;
        }

        public static bool Researched { get { try { return G.Main.GetComponent<forschungSonstiges>().IsErforscht(33); } catch { return true; } } }
        public static string ResearchName { get { try { return G.Main.GetComponent<forschungSonstiges>().GetName(33); } catch { return "Publishing"; } } }

        public static string KindName(int k)
        {
            switch (k)
            {
                case 0: return Loc.T("Fertiges Spiel", "Finished game");
                case 1: return Loc.T("Pitch (in Entwicklung)", "Pitch (in development)");
                case 2: return Loc.T("Neuauflage", "Re-release");
                default: return Loc.T("Spielmenü (klassisch)", "Game menu (classic)");
            }
        }

        public static string StatusName(PubContract d)
        {
            switch (d.Status)
            {
                case 0: return d.Kind == 1 ? Loc.T("in Entwicklung", "in development") : Loc.T("Portierung", "porting");
                case 1: return Loc.T("bereit zur Veröffentlichung", "ready to publish");
                case 2: var g = G.Game(d.GameId); return g && g.isOnMarket ? Loc.T("im Handel", "on sale") : d.ReleaseWeek < 0 ? Loc.T("Veröffentlichung läuft", "release pending") : Loc.T("im Katalog", "in catalogue");
                case 3: return Loc.T("Rechte zurückgegeben", "rights returned");
                default: return Loc.T("abgebrochen", "cancelled");
            }
        }

        static double Nice(double v)
        {
            if (v <= 0) return 0;
            double mag = Math.Pow(10, Math.Floor(Math.Log10(v)) - 2);
            return Math.Round(v / mag) * mag;
        }

        // ===================================================================== Schätzungen
        static readonly Dictionary<int, int> _est = new Dictionary<int, int>();
        static int _estWeek = -1;

        /// <summary>Wertung, wie sie das Spiel heute erhielte (Entwicklungsbericht des Spiels, ohne Zufall).</summary>
        public static int EstReview(gameScript g)
        {
            if (!g) return 0;
            if (g.reviewTotal > 0) return g.reviewTotal;
            if (_estWeek != G.Now) { _est.Clear(); _estWeek = G.Now; }
            if (_est.TryGetValue(g.myID, out int r)) return r;
            int y = g.date_year, m = g.date_month;
            try { g.CalcReview(true); r = g.reviewTotal; }
            catch { r = 50; }
            finally { try { g.ClearReview(); } catch { } g.date_year = y; g.date_month = m; }
            _est[g.myID] = r;
            return r;
        }

        /// <summary>Angezeigte Wertung: mit Gutachten genau, sonst mit Schätzfehler.</summary>
        public static int ShownReview(PubCand c, gameScript g)
        {
            int est = EstReview(g);
            if (c == null || c.Appraised) return est;
            return G.Clamp((int)Math.Round(est + c.Noise), 5, 99);
        }

        public static int Uncertainty(PubCand c) => c == null || c.Appraised ? 2 : c.Kind == 1 ? 12 : 8;

        public static double Progress(gameScript g)
        {
            var p = G.Pub(g ? g.developerID : -1);
            if (!p) return 1;
            return G.Clamp(1.0 - p.newGameInWeeks / (double)Math.Max(1, p.newGameInWeeksORG), 0, 1);
        }

        public static int WeeksLeft(gameScript g)
        {
            var p = G.Pub(g ? g.developerID : -1);
            return p ? Math.Max(2, p.newGameInWeeks) : 4;
        }

        // ---------------------------------------------------------- Vergleichsspiele
        static readonly double[] SizeMult = { 1, 1.8, 3.2, 5.5, 9, 14 };
        static double Norm(int size, double review) => SizeMult[G.Clamp(size, 0, SizeMult.Length - 1)] * Math.Exp((review - 60) / 15.0);
        static double _rLo, _rMid, _rHi; static int _rN, _ratioWeek = -999;

        public static int Comparables { get { BuildRatios(); return _rN; } }

        static double FallbackUnits(double y)
        {
            double[] x = { 1976, 1985, 1995, 2005, 2015, 2025 };
            double[] v = { 0.2, 0.6, 1.2, 2.5, 4, 5 };
            double s = y >= 2025 ? 5 : y <= 1976 ? 0.2 : 0;
            for (int i = 0; i + 1 < x.Length && s == 0; i++) if (y >= x[i] && y <= x[i + 1]) s = v[i] + (v[i + 1] - v[i]) * (y - x[i]) / (x[i + 1] - x[i]);
            return 20000 * s;
        }

        static void BuildRatios()
        {
            if (_ratioWeek >= 0 && G.Now >= _ratioWeek && G.Now - _ratioWeek < 4) return;
            _ratioWeek = G.Now;
            var l = new List<KeyValuePair<double, double>>();
            foreach (var g in G.AllGames)
            {
                try
                {
                    if (g.inDevelopment || g.sellsTotal <= 0 || g.reviewTotal <= 0 || g.gameTyp != 0 || g.pubAngebot) continue;
                    if (g.typ_addon || g.typ_bundle || g.typ_budget || g.typ_goty || g.typ_bundleAddon || g.typ_addonStandalone || g.typ_mmoaddon || g.typ_contractGame) continue;
                    if (g.handy || g.arcade) continue;
                    if (g.isOnMarket && g.weeksOnMarket < 40) continue;
                    int age = G.Year - g.date_year; if (g.date_year <= 0 || age > 14) continue;
                    l.Add(new KeyValuePair<double, double>(g.sellsTotal / Norm(g.gameSize, g.reviewTotal), age <= 6 ? 1.0 : 0.5));
                }
                catch { }
            }
            _rN = l.Count;
            if (l.Count < 6)
            {
                double b = FallbackUnits(G.YearF);
                _rMid = b; _rLo = b * 0.45; _rHi = b * 1.9;
                return;
            }
            l.Sort((a, b) => a.Key.CompareTo(b.Key));
            double tot = l.Sum(x => x.Value);
            _rLo = Quant(l, tot, 0.25); _rMid = Quant(l, tot, 0.5); _rHi = Quant(l, tot, 0.75);
        }

        static double Quant(List<KeyValuePair<double, double>> l, double tot, double q)
        {
            double acc = 0;
            foreach (var kv in l) { acc += kv.Value; if (acc >= q * tot) return kv.Key; }
            return l[l.Count - 1].Key;
        }

        static double _npu; static int _npuWeek = -999;
        /// <summary>Erlös je verkauftem Stück bei eigenen Veröffentlichungen (aus deinen Spielen, sonst Richtwert).</summary>
        public static double NetPerUnit()
        {
            if (_npuWeek >= 0 && G.Now >= _npuWeek && G.Now - _npuWeek < 4) return _npu;
            _npuWeek = G.Now;
            double rev = 0, units = 0;
            foreach (var g in G.AllGames)
            {
                try
                {
                    if (g.publisherID != G.PlayerId || g.sellsTotal < 2000 || g.umsatzTotal <= 0 || g.gameTyp != 0 || g.date_year < G.Year - 8) continue;
                    if (g.typ_bundle || g.typ_budget || g.typ_goty || g.typ_bundleAddon || g.handy || g.arcade) continue;
                    rev += g.umsatzTotal; units += g.sellsTotal;
                }
                catch { }
            }
            double fallback = Econ.RetailPrice(G.YearF) * 0.55;
            _npu = units >= 20000 ? G.Clamp(rev / units, fallback * 0.4, fallback * 1.8) : fallback;
            return _npu;
        }

        public struct Fc { public double Units, UnitsLo, UnitsHi, Rev, RevLo, RevHi; }

        /// <summary>Verkaufsprognose aus vergleichbaren Spielen dieses Spielstands (gleiche Größe und Wertung, normiert).</summary>
        public static Fc Forecast(gameScript g, double review, bool hit, bool flop, double mult = 1)
        {
            BuildRatios();
            double n = Norm(g ? g.gameSize : 2, review);
            double m = mult * (hit ? 2 : 1) * (flop ? 0.15 : 1);
            var f = new Fc { Units = _rMid * n * m, UnitsLo = _rLo * n * m, UnitsHi = _rHi * n * m };
            double npu = NetPerUnit();
            f.Rev = f.Units * npu; f.RevLo = f.UnitsLo * npu; f.RevHi = f.UnitsHi * npu;
            return f;
        }

        /// <summary>Umsatz einer Neuauflage in den ersten zwei Jahren (Katalogverkäufe mit Rückenwind).</summary>
        public static double RerelRevenue(gameScript g)
        {
            double weekly = Catalog.BaseRateOf(g);
            double price = Econ.RetailPrice(G.YearF) * 0.6 * 0.62;
            return weekly * 96 * 0.75 * 1.5 * price * Cfg.CatalogSalesScale.Value;
        }

        public static double StudioRev(PubCand c, gameScript g)
        {
            if (c.Kind == 2) return RerelRevenue(g);
            return Forecast(g, EstReview(g), false, false).Rev * 1.1;
        }

        // ===================================================================== Kandidaten
        static bool IsSub(publisherScript p) { try { return p.IsTochterfirma(); } catch { return false; } }

        static bool BaseOk(gameScript g)
        {
            if (!g || g.gameTyp != 0 || g.handy || g.arcade) return false;
            if (g.typ_addon || g.typ_bundle || g.typ_budget || g.typ_goty || g.typ_bundleAddon || g.typ_addonStandalone || g.typ_mmoaddon || g.typ_contractGame) return false;
            return g.typ_standard || g.typ_nachfolger || g.typ_spinoff || g.typ_remaster;
        }

        public static bool PitchStudio(publisherScript p)
        {
            if (!p || p.isPlayer || p.myID == G.PlayerId || !p.isUnlocked || !p.developer || p.onlyMobile) return false;
            if (G.IsClosed(p) || IsSub(p) || Commissions.Bankrupt(p)) return false;
            return true;
        }

        public static bool IsPitched(int gameId)
        {
            var pp = P; if (pp == null) return false;
            foreach (var d in pp.Deals)
                if (d.Kind == 1 && d.GameId == gameId && (d.Status <= 1 || (d.Status == 2 && d.ReleaseWeek < 0))) return true;
            return false;
        }

        /// <summary>Für den Hook: unterschriebene Pitches vor dem Release-Durchlauf des Studios verstecken.</summary>
        public static List<gameScript> HideFor(int devId)
        {
            var pp = P; if (pp == null) return null;
            List<gameScript> res = null;
            foreach (var d in pp.Deals)
            {
                if (d.Kind != 1 || d.DevId != devId || !(d.Status <= 1 || (d.Status == 2 && d.ReleaseWeek < 0))) continue;
                var g = G.Game(d.GameId);
                if (g && g.inDevelopment && !g.isOnMarket) { g.isOnMarket = true; (res ?? (res = new List<gameScript>())).Add(g); }
            }
            return res;
        }

        public static IEnumerable<KeyValuePair<PubCand, gameScript>> Candidates()
        {
            var pp = P; if (pp == null) yield break;
            foreach (var c in pp.Cands.Values.ToList())
            {
                var g = G.Game(c.GameId);
                if (g) yield return new KeyValuePair<PubCand, gameScript>(c, g);
            }
        }

        public static int NewCount => P == null ? 0 : P.Cands.Values.Count(c => !c.Seen && c.Kind != 2);

        static PubCand Create(gameScript g, int kind)
        {
            var c = new PubCand
            {
                GameId = g.myID, Kind = kind, DevId = kind == 2 ? g.ownerID : g.developerID, FirstWeek = G.Now,
                Noise = G.Gauss() * (kind == 1 ? 7 : 5), Flex = G.Rand(-0.05, 0.05),
            };
            int est = EstReview(g);
            if (kind != 2)
            {
                // Hit/Flop wie das Spiel bei der Übernahme, aber vorab gewürfelt (sichtbar mit Gutachten)
                try
                {
                    if (G.M.settings_randomEvents != 2)
                    {
                        if (est >= 70 && UnityEngine.Random.Range(0, 100) < G.M.difficulty + 1) c.Flop = true;
                        if (!c.Flop && UnityEngine.Random.Range(0, 100) < 2) c.Hit = true;
                    }
                }
                catch { }
            }
            try { c.Bugs = g.points_bugs; } catch { }
            ComputeAsk(c, g);
            if (kind == 0) Mirror(c, g);
            RollBids(c, est);
            if (kind == 0) c.Deadline = G.Now + UnityEngine.Random.Range(8, 17) + (P.Rep >= 60 ? 2 : 0);
            else if (kind == 1)
            {
                var p = G.Pub(g.developerID);
                int until = p ? (int)(p.newGameInWeeks - p.newGameInWeeksORG * 0.2) : 8;
                c.Deadline = G.Now + Math.Max(4, Math.Min(UnityEngine.Random.Range(10, 21), until));
            }
            P.Cands[g.myID] = c;
            return c;
        }

        public static void ComputeAsk(PubCand c, gameScript g)
        {
            int est = EstReview(g);
            double q = G.Clamp((est - 40) / 50.0, 0, 1);
            double E = c.Kind == 2 ? RerelRevenue(g) : Forecast(g, est, false, false).Rev;
            switch (c.Kind)
            {
                case 0: c.AskAdvance = E * (0.12 + 0.22 * q); c.AskRoyalty = 0.15 + 0.20 * q; break;
                case 1: c.AskAdvance = E * (0.30 + 0.15 * q) * (1 - 0.55 * Progress(g)); c.AskRoyalty = 0.12 + 0.13 * q; break;
                default: c.AskAdvance = E * 0.30; c.AskRoyalty = 0; break;
            }
            double min = 5000 * Econ.Cpi() / Econ.Cpi(2000);
            c.AskAdvance = Nice(Math.Max(min, c.AskAdvance));
            c.AskRoyalty = Math.Round(c.AskRoyalty, 2);
        }

        /// <summary>Forderung in die Felder des Spiels schreiben – das Angebotsmenü des Spiels zeigt dieselben Zahlen.</summary>
        static void Mirror(PubCand c, gameScript g)
        {
            g.pubAngebot_Garantiesumme = (int)Math.Min(int.MaxValue, Math.Round(c.AskAdvance));
            g.pubAngebot_VerhandlungProzent = 100f;
            g.pubAngebot_Gewinnbeteiligung = (float)Math.Round(c.AskRoyalty * 100);
        }

        /// <summary>Aktuelle Forderung (bei Angeboten nach Verhandlungen im Spielmenü).</summary>
        public static void CurrentAsk(PubCand c, gameScript g, out double adv, out double roy)
        {
            adv = c.AskAdvance; roy = c.AskRoyalty;
            if (c.Kind == 0 && g)
            {
                try { adv = g.PUBOFFER_GetGarantiesumme(); roy = g.PUBOFFER_GetGewinnbeteiligung() / 100.0; } catch { }
            }
        }

        public static double Mood(PubCand c, gameScript g) => c.Kind == 0 && g ? g.pubAngebot_Stimmung : c.Mood;
        static void SetMood(PubCand c, gameScript g, double v)
        {
            v = G.Clamp(v, 0, 100);
            if (c.Kind == 0 && g) g.pubAngebot_Stimmung = (float)v; else c.Mood = v;
        }

        static void RollBids(PubCand c, int est)
        {
            c.Bids.Clear();
            if (c.Kind == 2 || c.Exclusive) return;
            int n = est >= 80 ? UnityEngine.Random.Range(1, 4) : est >= 65 ? UnityEngine.Random.Range(0, 3) : est >= 50 ? UnityEngine.Random.Range(0, 2) : (G.Chance(0.25) ? 1 : 0);
            var pubs = G.Publishers.Where(p => p.publisher && !p.isPlayer && p.myID != G.PlayerId && p.isUnlocked && !G.IsClosed(p) && !IsSub(p) && p.myID != c.DevId).ToList();
            int delay = P.Rep >= 60 ? UnityEngine.Random.Range(3, 6) : 0;   // Erstzugriff dank Ruf
            for (int i = 0; i < n && pubs.Count > 0; i++)
            {
                var p = pubs[UnityEngine.Random.Range(0, pubs.Count)];
                pubs.Remove(p);
                c.Bids.Add(new PubBid { PubId = p.myID, Mult = G.Rand(0.95, 1.2) + (est - 60) / 200.0, FromWeek = G.Now + delay + UnityEngine.Random.Range(0, 6) });
            }
        }

        public static IEnumerable<PubBid> ActiveBids(PubCand c) => c.Bids.Where(b => b.FromWeek <= G.Now && G.Pub(b.PubId) && !G.IsClosed(G.Pub(b.PubId)));
        public static double BestBid(PubCand c) { double m = 0; foreach (var b in ActiveBids(c)) m = Math.Max(m, b.Mult); return m; }

        // ===================================================================== Bewertung eines Angebots
        public static double RepMult() => 1.08 - 0.0016 * G.Clamp(P.Rep, 0, 100);

        static double TermMult(int years, int kind)
        {
            if (kind == 2) return years == 0 ? 1.0 : years >= 10 ? 0.9 : years >= 7 ? 0.82 : years >= 5 ? 0.75 : 0.62;
            return years == 0 ? 1.12 : years >= 10 ? 1.06 : years >= 7 ? 1.03 : years >= 5 ? 1.0 : 0.93;
        }

        public static bool Restricted(PubCand c, gameScript g) => c.Kind == 0 && g && !(g.pubAngebot_Retail && g.pubAngebot_Digital);

        public static double BrandPrice(PubCand c, gameScript g)
        {
            double ip = 0;
            try { var m = G.Game(g.mainIP >= 0 ? g.mainIP : g.myID); if (m) ip = m.GetIpWert(); } catch { }
            double e = c.Kind == 2 ? RerelRevenue(g) : StudioRev(c, g);
            return Nice(Math.Max(ip, e * (c.Kind == 2 ? 0.5 : 0.18)));
        }

        public static bool BrandPossible(PubCand c, gameScript g)
        {
            if (!g) return false;
            if (g.ownerID == G.PlayerId) return false;
            if (c.Kind == 2) return true;
            return g.ownerID == g.developerID;
        }

        /// <summary>Was das Studio mindestens für sein Spiel sehen will (Wert aus seiner Sicht).</summary>
        public static double Required(PubCand c, gameScript g, PubTerms t)
        {
            CurrentAsk(c, g, out double adv, out double roy);
            double E = StudioRev(c, g);
            double v0 = c.Kind == 2 ? adv : adv + roy * E;
            double m = RepMult();
            if (!string.IsNullOrEmpty(P.Label) && g.gameSize <= 2) m *= 0.93;
            m *= TermMult(t.Brand ? 0 : t.TermYears, c.Kind);
            if (t.Option && c.Kind != 2) m *= 1.06;
            if (t.AllRights && Restricted(c, g)) m *= 1.05;
            if (c.Exclusive) m *= 0.95;
            double bid = BestBid(c); if (bid > 0) m *= Math.Max(1, bid * 1.02);
            return v0 * m + (t.Brand ? BrandPrice(c, g) : 0);
        }

        /// <summary>Wert deines Angebots aus Sicht des Studios (Studios rechnen mit etwas mehr Erfolg als du).</summary>
        public static double Value(PubCand c, gameScript g, PubTerms t)
        {
            double v;
            if (c.Kind == 2) v = t.Advance;
            else
            {
                double E = StudioRev(c, g), npu = NetPerUnit(), U = E / Math.Max(0.01, npu);
                double rv = t.Royalty * E;
                long esc = EscUnits(c, g, t);
                if (esc > 0) rv += (t.Royalty2 - t.Royalty) * Math.Max(0, U * 1.25 - esc) * npu;
                v = t.Model == 0 ? t.Advance + rv : t.Advance + Math.Max(0, rv - t.Advance) * 0.95;
                v += 0.3 * t.Marketing;
                if (c.Kind == 1) v += 0.2 * t.ExtraBudget;
            }
            if (t.Brand) v += BrandPrice(c, g);
            return v;
        }

        public static long EscUnits(PubCand c, gameScript g, PubTerms t)
        {
            if (t.EscPick <= 0 || c.Kind == 2) return 0;
            var f = Forecast(g, EstReview(g), false, false);
            return (long)Math.Max(1000, Nice(f.Units * PubTerms.EscFactors[Mathf.Clamp(t.EscPick, 0, 4)]));
        }

        /// <summary>Standardbedingungen: die Forderung des Studios (bei Bietern und Ruf entsprechend angepasst).</summary>
        public static PubTerms DefaultTerms(PubCand c, gameScript g)
        {
            var t = new PubTerms { Model = c.Kind == 2 ? 0 : 1, TermYears = c.Kind == 2 ? 0 : 5 };
            CurrentAsk(c, g, out double adv, out double roy);
            t.Royalty = roy; t.Advance = adv;
            MatchAsk(c, g, t);
            return t;
        }

        /// <summary>Vorschuss so setzen, dass das Studio genau zustimmt (Forderung übernehmen).</summary>
        public static void MatchAsk(PubCand c, gameScript g, PubTerms t)
        {
            if (c.Kind != 2) { CurrentAsk(c, g, out _, out double roy); t.Royalty = roy; }
            double req = Required(c, g, t) * (1 + Math.Max(0, c.Flex));
            double lo = 0, hi = Math.Max(1, req * 3);
            var tt = Clone(t);
            for (int i = 0; i < 40; i++)
            {
                double mid = (lo + hi) / 2; tt.Advance = mid;
                if (Value(c, g, tt) >= req) hi = mid; else lo = mid;
            }
            t.Advance = Math.Ceiling(hi / 100) * 100;
        }

        public static PubTerms Clone(PubTerms t) => new PubTerms
        {
            Model = t.Model, Advance = t.Advance, Royalty = t.Royalty, EscPick = t.EscPick, StepPick = t.StepPick, TermYears = t.TermYears,
            Option = t.Option, Brand = t.Brand, AllRights = t.AllRights, Showcase = t.Showcase, Marketing = t.Marketing,
            ExtraBudget = t.ExtraBudget, ExtraWeeks = t.ExtraWeeks, Ports = new List<int>(t.Ports),
        };

        /// <summary>Einschätzung für die Anzeige: 2 sehr wahrscheinlich, 1 wahrscheinlich, 0 knapp, −1 zu niedrig.</summary>
        public static int Chance(PubCand c, gameScript g, PubTerms t)
        {
            double r = Value(c, g, t) / Math.Max(1, Required(c, g, t));
            return r >= 1.06 ? 2 : r >= 1.0 ? 1 : r >= 0.95 ? 0 : -1;
        }

        // ---------------------------------------------------------- Deine Rechnung
        public class Outcome
        {
            public double Units, UnitsLo, UnitsHi, Rev, RevLo, RevHi;
            public double Upfront, Fixed, Roy, Mkt, Ports, Brand, Prod, Profit, ProfitLo, ProfitHi, BreakEven;
            public int PortWeeks;
        }

        public static double PortCost(gameScript g, platformScript p)
        {
            double cplx = p ? (p.complex == 0 ? 0.8 : p.complex == 1 ? 1.0 : 1.4) : 1;
            double e = Forecast(g, EstReview(g), false, false).Rev;
            int devkit = 0; try { devkit = p ? p.GetDevCosts() : 0; } catch { }
            return Nice(Math.Max(20000 * Econ.Cpi() / Econ.Cpi(2000), e * 0.04 * cplx) + devkit);
        }

        public static int PortWeeks(gameScript g) => Math.Max(4, (int)(Econ.RefWeeks(g ? g.gameSize : 2, G.YearF) * 0.25));

        public static double MarketingRef(PubCand c, gameScript g) => Math.Max(10000, (c.Kind == 2 ? RerelRevenue(g) : Forecast(g, EstReview(g), false, false).Rev));

        public static double HypeFromMarketing(double m, double reference) => 25 * (1 - Math.Exp(-m / Math.Max(1, reference * 0.06)));

        public static Outcome Evaluate(PubCand c, gameScript g, PubTerms t)
        {
            var o = new Outcome();
            int rv = ShownReview(c, g);
            bool hit = c.Appraised && c.Hit, flop = c.Appraised && c.Flop;
            double eref = MarketingRef(c, g);
            double mult = 1 + 0.35 * (1 - Math.Exp(-t.Marketing / Math.Max(1, eref * 0.06)));
            if (t.Ports.Count > 0) { try { mult *= ExtraPlatforms.SalesFactor(g, t.Ports); } catch { } }
            if (c.Kind == 2)
            {
                double r = RerelRevenue(g) * mult;
                o.Rev = r; o.RevLo = r * 0.55; o.RevHi = r * 1.6;
                double npu = Econ.RetailPrice(G.YearF) * 0.6 * 0.62;
                o.Units = r / npu; o.UnitsLo = o.RevLo / npu; o.UnitsHi = o.RevHi / npu;
            }
            else
            {
                var f = Forecast(g, rv, hit, flop, mult);
                o.Units = f.Units; o.UnitsLo = f.UnitsLo; o.UnitsHi = f.UnitsHi; o.Rev = f.Rev; o.RevLo = f.RevLo; o.RevHi = f.RevHi;
            }
            o.Brand = t.Brand ? BrandPrice(c, g) : 0;
            o.Mkt = t.Marketing;
            foreach (int id in t.Ports) o.Ports += PortCost(g, ExtraPlatforms.P(id));
            o.PortWeeks = t.Ports.Count > 0 ? PortWeeks(g) : 0;
            double adv = t.Advance + (c.Kind == 1 ? t.ExtraBudget : 0);
            o.Fixed = adv + o.Brand + o.Mkt + o.Ports;
            o.Upfront = (c.Kind == 1 ? adv * 0.3 : adv) + o.Brand + o.Ports;
            o.Roy = RoyaltyAt(c, g, t, o.Units);
            o.Prod = ProdAt(c, g, o.Units);
            o.Profit = o.Rev - o.Fixed - o.Roy - o.Prod;
            o.ProfitLo = o.RevLo - o.Fixed - RoyaltyAt(c, g, t, o.UnitsLo) - ProdAt(c, g, o.UnitsLo);
            o.ProfitHi = o.RevHi - o.Fixed - RoyaltyAt(c, g, t, o.UnitsHi) - ProdAt(c, g, o.UnitsHi);
            // Gewinnschwelle (Stück)
            double npu2 = o.Units > 0 ? o.Rev / o.Units : NetPerUnit();
            double lo = 0, hi = Math.Max(1000, o.UnitsHi * 20);
            if (npu2 * hi - o.Fixed - RoyaltyAt(c, g, t, hi) - ProdAt(c, g, hi) < 0) o.BreakEven = -1;
            else
            {
                for (int i = 0; i < 50; i++)
                {
                    double mid = (lo + hi) / 2;
                    if (npu2 * mid - o.Fixed - RoyaltyAt(c, g, t, mid) - ProdAt(c, g, mid) >= 0) hi = mid; else lo = mid;
                }
                o.BreakEven = hi;
            }
            return o;
        }

        static double RoyaltyAt(PubCand c, gameScript g, PubTerms t, double units)
        {
            if (c.Kind == 2) return 0;
            double npu = NetPerUnit();
            double rev = units * npu;
            double r = t.Royalty * rev;
            long esc = EscUnits(c, g, t);
            if (esc > 0) r += (t.Royalty2 - t.Royalty) * Math.Max(0, units - esc) * npu;
            return t.Model == 0 ? r : Math.Max(0, r - t.Advance);
        }

        static double ProdAt(PubCand c, gameScript g, double units)
        {
            double digital = 0.5; try { digital = G.Games.GetDigitalSells(); } catch { }
            if (c.Kind == 2) digital = Math.Max(digital, 0.85);
            double unitCost = Econ.RetailPrice(G.YearF) * 0.08 * (1 + Press.Surcharge(G.YearF));
            return units * (1 - digital) * unitCost;
        }

        // ===================================================================== Angebot senden
        public static string Offer(PubCand c, PubTerms t, out bool accepted)
        {
            accepted = false;
            var g = G.Game(c.GameId);
            string err = Validate(c, g, t);
            if (err != null) return err;
            double req = Required(c, g, t) * (1 + c.Flex);
            double val = Value(c, g, t);
            if (val >= req)
            {
                err = Sign(c, g, t);
                if (err == null) accepted = true;
                return err;
            }
            // Abgelehnt: Stimmung sinkt, Gegenvorschlag
            double gap = 1 - val / Math.Max(1, req);
            SetMood(c, g, Mood(c, g) - G.Clamp(gap * 150, 6, 60));
            c.Rejections++;
            var tt = Clone(t); MatchAsk(c, g, tt);
            c.LastAnswer = Loc.T($"Abgelehnt. Bei {G.Pct(t.Royalty, 0)} Beteiligung erwartet das Studio etwa {G.MoneyShort(tt.Advance)} {(c.Kind == 1 ? "Budget" : "Vorschuss")}.",
                                 $"Rejected. At {G.Pct(t.Royalty, 0)} royalties the studio expects about {G.MoneyShort(tt.Advance)} {(c.Kind == 1 ? "budget" : "advance")}.");
            if (Mood(c, g) <= 0)
            {
                WalkAway(c, g);
                return Loc.T("Das Studio hat die Verhandlungen abgebrochen.", "The studio broke off negotiations.");
            }
            return c.LastAnswer;
        }

        static void WalkAway(PubCand c, gameScript g)
        {
            P.Cands.Remove(c.GameId);
            P.Cooldown[c.GameId] = G.Now + 9999;
            if (c.Kind == 0 && g)
            {
                g.pubAnbgebot_Inivs = true;
                try { G.M.publishingOfferMain_.amountPublishingOffers = Math.Max(0, G.M.publishingOfferMain_.amountPublishingOffers - 1); } catch { }
            }
            Rep(-1.5, Loc.T($"Verhandlung über „{(g ? g.GetNameSimple() : "?")}“ geplatzt", $"Negotiation over \"{(g ? g.GetNameSimple() : "?")}\" failed"));
        }

        public static string Validate(PubCand c, gameScript g, PubTerms t)
        {
            if (!On) return Loc.T("Die Publishing-Börse ist ausgeschaltet.", "The publishing exchange is switched off.");
            if (!g) return Loc.T("Das Spiel gibt es nicht mehr.", "The game no longer exists.");
            if (!Researched) return Loc.T($"Erforsche zuerst „{ResearchName}“ – ohne sie kannst du keine Spiele veröffentlichen.", $"Research \"{ResearchName}\" first – without it you can't publish games.");
            if (c.Kind == 0 && (!g.pubAngebot || g.isOnMarket)) return Loc.T("Das Angebot ist nicht mehr verfügbar.", "The offer is no longer available.");
            if (c.Kind == 1 && (!g.inDevelopment || g.isOnMarket)) return Loc.T("Das Spiel ist schon erschienen.", "The game has already been released.");
            if (c.Kind == 2 && (g.isOnMarket || g.publisherID == G.PlayerId)) return Loc.T("Die Neuauflage ist nicht mehr möglich.", "The re-release is no longer possible.");
            if (t.Advance < 0 || t.Royalty < 0 || t.Royalty > 0.8) return Loc.T("Ungültige Bedingungen.", "Invalid terms.");
            if (t.Brand && !BrandPossible(c, g)) return Loc.T("Die Marke gehört nicht dem Studio.", "The studio doesn't own the brand.");
            var o = Evaluate(c, g, t);
            if (!G.CanPay(o.Upfront)) return Loc.T($"Nicht genug Geld: Bei Vertragsschluss sind {G.MoneyShort(o.Upfront)} fällig.", $"Not enough money: {G.MoneyShort(o.Upfront)} are due on signing.");
            return null;
        }

        // ===================================================================== Vertrag schließen
        static string Sign(PubCand c, gameScript g, PubTerms t)
        {
            var o = Evaluate(c, g, t);
            var d = new PubContract
            {
                Id = P.NextDealId++, GameId = g.myID, Kind = c.Kind, Model = c.Kind == 2 ? 0 : t.Model,
                Advance = c.Kind == 1 ? 0 : t.Advance, Royalty = c.Kind == 2 ? 0 : t.Royalty,
                TermYears = t.Brand ? 0 : t.TermYears, Option = t.Option && c.Kind != 2, Marketing = t.Marketing,
                Brand = t.Brand, BrandPrice = o.Brand, AllRights = t.AllRights || c.Kind == 1,
                SignWeek = G.Now, Title = g.GetNameSimple(), Hit = c.Hit, Flop = c.Flop, AppraisalCost = 0,
                ForecastRev = o.Rev,
            };
            long esc = EscUnits(c, g, t);
            if (esc > 0) { d.EscUnits = esc; d.Royalty2 = t.Royalty2; }
            var dev = G.Pub(c.Kind == 2 ? g.developerID : c.DevId);
            d.DevId = c.Kind == 2 ? g.ownerID : c.DevId;
            d.DevName = c.Kind == 2 ? G.PubName(g.ownerID) : (dev ? dev.GetName() : "?");
            if (_appraisal.TryGetValue(g.myID, out double ac)) { d.AppraisalCost = ac; _appraisal.Remove(g.myID); }
            d.ProdStart = g.costs_production; d.MktStart = g.costs_marketing;
            d.UmsatzStart = g.umsatzTotal; d.UnitsStart = g.sellsTotal; d.LastUmsatz = g.umsatzTotal;

            if (o.Brand > 0) { G.PayGame(o.Brand, 25, "pubx.brand"); TransferBrand(g); }
            switch (c.Kind)
            {
                case 0:
                    if (t.Advance > 0) G.PayGame(t.Advance, 25, "pubx.advance");
                    d.Paid = t.Advance;
                    g.pubAngebot = false; g.pubOffer = true;
                    if (d.AllRights) { g.pubAngebot_Retail = true; g.pubAngebot_Digital = true; }
                    g.pubAngebot_Garantiesumme = (int)Math.Min(int.MaxValue, Math.Round(t.Advance));
                    g.pubAngebot_VerhandlungProzent = 100f;
                    g.pubAngebot_Gewinnbeteiligung = 0f;       // Beteiligung zahlt die Mod (Staffel, Verrechnung)
                    g.costs_marketing = 0; g.costs_mitarbeiter = 0; g.costs_server = 0;
                    g.hype = UnityEngine.Random.Range(0, 15);
                    g.commercialFlop = c.Flop; g.commercialHit = c.Hit;
                    d.MktStart = 0; d.ProdStart = g.costs_production; d.UmsatzStart = 0; d.UnitsStart = 0; d.LastUmsatz = g.umsatzTotal;
                    try { G.M.publishingOfferMain_.amountPublishingOffers = Math.Max(0, G.M.publishingOfferMain_.amountPublishingOffers - 1); } catch { }
                    StartPorts(d, g, t.Ports, o.Ports);
                    d.Status = d.PortsPending.Count > 0 ? 0 : 1;
                    break;
                case 1:
                    d.DevBudget = t.Advance; d.ExtraBudget = t.ExtraBudget; d.ExtraWeeks = Math.Max(0, t.ExtraWeeks);
                    double first = (d.DevBudget + d.ExtraBudget) * 0.3;
                    G.PayGame(first, 25, "pubx.dev");
                    d.Paid = first;
                    d.StartWeeks = WeeksLeft(g);
                    d.DueWeek = G.Now + d.StartWeeks + d.ExtraWeeks;
                    g.publisherID = -1; g.pS_ = null;
                    g.commercialFlop = false; g.commercialHit = false;
                    StartPorts(d, g, t.Ports, o.Ports);
                    if (d.PortsPending.Count > 0) d.DueWeek = Math.Max(d.DueWeek, d.PortDue);
                    // Qualität aus Zusatzbudget und Zusatzzeit
                    double extraQ = d.DevBudget > 0 ? Math.Min(8, 10 * Math.Sqrt(d.ExtraBudget / d.DevBudget)) : 0;
                    d.QualityBonus = extraQ + Math.Min(6, d.ExtraWeeks * 0.3);
                    if (t.Showcase) PlanShowcase(d, g);
                    d.Status = 0;
                    break;
                case 2:
                    G.PayGame(t.Advance, 25, "pubx.rerelease");
                    d.Paid = t.Advance;
                    g.SetPublisher(G.PlayerId);
                    g.pubOffer = true;
                    g.pubAngebot_Garantiesumme = (int)Math.Min(int.MaxValue, Math.Round(t.Advance));
                    g.pubAngebot_VerhandlungProzent = 100f; g.pubAngebot_Gewinnbeteiligung = 0f;
                    double boost = 2.2 * (1 + 0.6 * (1 - Math.Exp(-t.Marketing / Math.Max(1, RerelRevenue(g) * 0.06))));
                    Catalog.Rerelease(g, 12, boost);
                    if (t.Marketing > 0) { G.PayGame(t.Marketing, 12, "pubx.marketing"); d.MarketingPaid = t.Marketing; d.MarketingDone = true; }
                    d.Status = 2; d.PublishWeek = G.Now; d.ReleaseWeek = G.Now; d.Review = g.reviewTotal;
                    if (d.TermYears > 0) d.EndWeek = G.Now + d.TermYears * 48;
                    break;
            }
            P.Cands.Remove(g.myID);
            P.Deals.Add(d);
            Rep(0.5, null);
            string label = string.IsNullOrEmpty(P.Label) ? G.CompanyName : P.Label;
            switch (c.Kind)
            {
                case 0: News.Add(Loc.T($"{label} veröffentlicht „{d.Title}“ von {d.DevName} ({ModelText(d)}).", $"{label} publishes \"{d.Title}\" by {d.DevName} ({ModelText(d)})."), News.Own, d.DevId, true); break;
                case 1: News.Add(Loc.T($"{label} unterschreibt den Pitch „{d.Title}“ von {d.DevName}: Budget {G.MoneyShort(d.DevBudget + d.ExtraBudget)}, Fertigstellung in {G.Weeks(d.DueWeek - G.Now)}.", $"{label} signs the pitch \"{d.Title}\" by {d.DevName}: budget {G.MoneyShort(d.DevBudget + d.ExtraBudget)}, done in {G.Weeks(d.DueWeek - G.Now)}."), News.Own, d.DevId, true); break;
                case 2: News.Add(Loc.T($"{label} bringt den Klassiker „{d.Title}“ neu heraus (Rechte für {G.MoneyShort(d.Paid)}).", $"{label} re-releases the classic \"{d.Title}\" (rights for {G.MoneyShort(d.Paid)})."), News.Own, G.PlayerId, true); break;
            }
            d.Log.Add(G.DateOf(G.Now) + ": " + Loc.T("Vertrag unterschrieben", "contract signed"));
            Plugin.Log.LogInfo($"[Publishing] Vertrag {d.Id}: {d.Title} ({KindName(d.Kind)}) mit {d.DevName}: Vorschuss/Budget {Math.Max(d.Advance, d.DevBudget):N0}, {d.Royalty:P0} (Modell {d.Model}), Laufzeit {d.TermYears}, Marke {d.Brand}, Prognose {o.Rev:N0}");
            if (d.Status == 1 && d.Kind == 0)
            {
                string e = Publish(d);
                if (e != null) News.Add(e, News.Own, -1, true);
            }
            G.InvalidateCaches();
            return null;
        }

        public static string ModelText(PubContract d)
        {
            if (d.Kind == 2) return Loc.T("Rechte gekauft", "rights bought");
            string esc = d.EscUnits > 0 ? Loc.T($", ab {G.Num(d.EscUnits)} Stück {G.Pct(d.Royalty2, 0)}", $", from {G.Num(d.EscUnits)} units {G.Pct(d.Royalty2, 0)}") : "";
            return d.Model == 1
                ? Loc.T($"Vorschuss {G.MoneyShort(Math.Max(d.Advance, d.DevBudget + d.ExtraBudget))} verrechnet, {G.Pct(d.Royalty, 0)} Beteiligung{esc}", $"advance {G.MoneyShort(Math.Max(d.Advance, d.DevBudget + d.ExtraBudget))} recoupable, {G.Pct(d.Royalty, 0)} royalties{esc}")
                : Loc.T($"Garantie {G.MoneyShort(Math.Max(d.Advance, d.DevBudget + d.ExtraBudget))}, {G.Pct(d.Royalty, 0)} Beteiligung ab dem ersten Dollar{esc}", $"guarantee {G.MoneyShort(Math.Max(d.Advance, d.DevBudget + d.ExtraBudget))}, {G.Pct(d.Royalty, 0)} royalties from the first dollar{esc}");
        }

        static void TransferBrand(gameScript g)
        {
            int ip = g.mainIP >= 0 ? g.mainIP : g.myID;
            try { Auctions.TransferIp(ip, G.PlayerId); } catch { g.ownerID = G.PlayerId; }
            g.ownerID = G.PlayerId;
        }

        // ---------------------------------------------------------- Gutachten
        static readonly Dictionary<int, double> _appraisal = new Dictionary<int, double>();
        public static double AppraisalCost(PubCand c, gameScript g)
        {
            double e = c.Kind == 2 ? RerelRevenue(g) : Forecast(g, EstReview(g), false, false).Rev;
            return Nice(Math.Max(8000 * Econ.Cpi() / Econ.Cpi(2000), e * 0.006));
        }

        public static string Appraise(PubCand c)
        {
            var g = G.Game(c.GameId);
            if (!g) return Loc.T("Das Spiel gibt es nicht mehr.", "The game no longer exists.");
            if (c.Appraised) return Loc.T("Das Gutachten liegt schon vor.", "The appraisal is already done.");
            double cost = AppraisalCost(c, g);
            if (!G.CanPay(cost)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.PayGame(cost, 25, "pubx.appraisal");
            _appraisal[g.myID] = (_appraisal.TryGetValue(g.myID, out double a) ? a : 0) + cost;
            c.Appraised = true; c.TrueReview = EstReview(g);
            try { c.Bugs = g.points_bugs; } catch { }
            return null;
        }

        public static string BugText(double bugs)
        {
            if (bugs <= 5) return Loc.T("praktisch fehlerfrei", "practically bug-free");
            if (bugs <= 40) return Loc.T("wenige Fehler", "few bugs");
            if (bugs <= 120) return Loc.T("einige Fehler", "some bugs");
            return Loc.T("viele Fehler", "many bugs");
        }

        // ---------------------------------------------------------- Ports
        public static IEnumerable<platformScript> PortTargets(gameScript g, PubContract d = null)
        {
            if (!g || g.exklusiv || g.herstellerExklusiv || g.retro || g.arcade) yield break;
            var have = new HashSet<int>();
            try { foreach (int id in g.gamePlatform) if (id >= 0) have.Add(id); } catch { }
            foreach (int id in ExtraPlatforms.Of(g.myID)) have.Add(id);
            if (d != null) { foreach (int id in d.PortsPending) have.Add(id); }
            foreach (var p in G.Platforms)
            {
                if (have.Contains(p.myID) || !p.isUnlocked || p.vomMarktGenommen) continue;
                bool inDev = false; try { inDev = p.IsProConsoleInDev(); } catch { }
                if (inDev) continue;
                if (g.handy ? p.typ != 3 : p.typ > 2) continue;
                yield return p;
            }
        }

        static int FreeSlots(gameScript g)
        {
            int n = 0;
            try { foreach (int id in g.gamePlatform) if (id < 0) n++; } catch { }
            return n;
        }

        public static bool PortRoom(gameScript g, int pending)
        {
            int free = FreeSlots(g);
            if (pending < free) return true;
            return ExtraPlatforms.On && ExtraPlatforms.Of(g.myID).Count + (pending - free) < ExtraPlatforms.Max;
        }

        static void StartPorts(PubContract d, gameScript g, List<int> ports, double cost)
        {
            if (ports == null || ports.Count == 0) return;
            if (cost > 0) { G.PayGame(cost, 25, "pubx.port"); d.PortPaid += cost; }
            foreach (int id in ports) if (!d.PortsPending.Contains(id)) d.PortsPending.Add(id);
            d.PortDue = Math.Max(d.PortDue, G.Now + PortWeeks(g));
        }

        /// <summary>Port für ein schon veröffentlichtes Spiel nachbestellen.</summary>
        public static string OrderPort(PubContract d, int platformId)
        {
            var g = G.Game(d.GameId); var p = ExtraPlatforms.P(platformId);
            if (!g || !p) return "?";
            if (!PortTargets(g, d).Any(x => x.myID == platformId)) return Loc.T("Für diese Plattform ist kein Port möglich.", "No port possible for this platform.");
            if (!PortRoom(g, d.PortsPending.Count + 1)) return Loc.T("Keine freien Plattformplätze mehr.", "No free platform slots left.");
            double cost = PortCost(g, p);
            if (!G.CanPay(cost)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            StartPorts(d, g, new List<int> { platformId }, cost);
            d.Log.Add(G.DateOf(G.Now) + ": " + Loc.T("Port bestellt: ", "port ordered: ") + p.GetName());
            return null;
        }

        static void FinishPorts(PubContract d, gameScript g)
        {
            foreach (int id in d.PortsPending.ToList())
            {
                var p = ExtraPlatforms.P(id); if (!p) continue;
                bool placed = false;
                try
                {
                    for (int i = 0; i < g.gamePlatform.Length; i++)
                        if (g.gamePlatform[i] < 0) { g.gamePlatform[i] = id; placed = true; break; }
                }
                catch { }
                if (!placed && ExtraPlatforms.On)
                {
                    var dict = S.X.ExtraPlat;
                    if (!dict.TryGetValue(g.myID, out var l) || l == null) dict[g.myID] = l = new List<int>();
                    if (!l.Contains(id) && l.Count < ExtraPlatforms.Max) { l.Add(id); placed = true; }
                }
                if (placed) { d.Ports.Add(id); d.Log.Add(G.DateOf(G.Now) + ": " + Loc.T("Port fertig: ", "port done: ") + p.GetName()); }
            }
            try { g.FindMyPlatforms(); } catch { }
            d.PortsPending.Clear(); d.PortDue = -1;
            if (d.Status == 2) News.Add(Loc.T($"Ports von „{d.Title}“ sind erschienen.", $"Ports of \"{d.Title}\" have been released."), News.Own, d.DevId);
        }

        // ---------------------------------------------------------- Weltpremiere / Ankündigung
        static void PlanShowcase(PubContract d, gameScript g)
        {
            if (!Fairs.On) { AnnouncePress(d); return; }
            var e = Fairs.NextShowcase(out int w);
            if (e != null && w < d.DueWeek) { d.ShowcaseWeek = w; d.ShowcaseName = e.Name; }
            else AnnouncePress(d);
        }

        public static string AnnouncePress(PubContract d)
        {
            var g = G.Game(d.GameId);
            if (!g) return "?";
            if (Fairs.IsAnnounced(g)) return Loc.T("Das Spiel ist schon angekündigt.", "The game is already announced.");
            double c = Fairs.PressCost(g);
            if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.PayGame(c, 12, "fair.press");
            g.costs_marketing += (long)Math.Round(c);
            d.MarketingPaid += c;
            if (Fairs.On) Fairs.Announce(g, 0, "");
            else { g.angekuendigt = true; g.AddHype(8f); }
            return null;
        }

        public static string BookShowcase(PubContract d)
        {
            var g = G.Game(d.GameId);
            if (!g || d.Status > 1) return "?";
            if (!Fairs.On) return Loc.T("Messen & Ankündigungen sind ausgeschaltet.", "Fairs & announcements are off.");
            if (Fairs.IsAnnounced(g)) return Loc.T("Das Spiel ist schon angekündigt.", "The game is already announced.");
            var e = Fairs.NextShowcase(out int w);
            if (e == null) return Loc.T("Kein Showcase in Sicht.", "No showcase coming up.");
            d.ShowcaseWeek = w; d.ShowcaseName = e.Name;
            return null;
        }

        // ===================================================================== Veröffentlichen
        public static string Publish(PubContract d)
        {
            if (d == null || d.Status != 1) return Loc.T("Nichts zu veröffentlichen.", "Nothing to publish.");
            var g = G.Game(d.GameId);
            if (!g) return Loc.T("Das Spiel ist nicht mehr vorhanden.", "The game no longer exists.");
            if (d.Kind == 1 && !g.inDevelopment) return Loc.T("Das Spiel ist nicht mehr in Entwicklung.", "The game is no longer in development.");
            if (g.isOnMarket) { d.Status = 2; return null; }
            try
            {
                UI.Windows.CloseAll();
                g.pubOffer = true; g.pubAngebot = false;
                if (d.AllRights) { g.pubAngebot_Retail = true; g.pubAngebot_Digital = true; }
                g.pubAngebot_Garantiesumme = (int)Math.Min(int.MaxValue, Math.Round(d.Paid));
                g.pubAngebot_VerhandlungProzent = 100f;
                g.pubAngebot_Gewinnbeteiligung = 0f;
                if (d.Kind == 1)
                {
                    g.costs_marketing = 0; g.costs_mitarbeiter = 0; g.costs_server = 0;
                    g.costs_entwicklung = (long)Math.Round(d.Paid);
                    g.commercialFlop = d.Flop; g.commercialHit = d.Hit;
                    if (g.date_start_year <= 0) { g.date_start_year = G.Year; g.date_start_month = G.Month; }
                }
                if (g.reviewTotal <= 0) { g.CalcReview(false); G.M.reviewText_.GetReviewText(g); }
                else { g.date_year = G.Year; g.date_month = G.Month; G.M.reviewText_.GetReviewText(g); }
                if (!d.MarketingDone && d.Marketing > 0)
                {
                    G.PayGame(d.Marketing, 12, "pubx.marketing");
                    g.costs_marketing += (long)Math.Round(d.Marketing);
                    d.MarketingPaid += d.Marketing;
                    float h = (float)HypeFromMarketing(d.Marketing, Math.Max(10000, d.ForecastRev));
                    g.AddHype(h); if (g.hype > 100) g.hype = 100;
                    d.MarketingDone = true;
                    Rep(0.5, null);
                }
                if (!string.IsNullOrEmpty(P.Label) && g.gameSize <= 2) { g.AddHype(5f); if (g.hype > 100) g.hype = 100; }
                var menu = G.Gui.uiObjects[218];
                G.Gui.OpenMenu(false);
                G.Gui.ActivateMenu(menu);
                menu.GetComponent<Menu_Packung>().Init(g, null, true, true);
                d.Status = 2; d.PublishWeek = G.Now; d.ReleaseWeek = -1;
                d.LastUmsatz = g.umsatzTotal;
                d.Log.Add(G.DateOf(G.Now) + ": " + Loc.T("Veröffentlichung gestartet", "release started"));
                return null;
            }
            catch (Exception e)
            {
                Plugin.Err("Publishing.Publish", e);
                return Loc.T("Der Veröffentlichungsdialog konnte nicht geöffnet werden.", "The release dialog could not be opened.");
            }
        }

        static void OnReady(Decision dc, int opt)
        {
            var d = P?.Deals.FirstOrDefault(x => x.Id == dc.A); if (d == null || d.Status != 1) return;
            if (opt == 0) { string e = Publish(d); if (e != null) News.Add(e, News.Own, -1, true); }
        }

        static void AskReady(PubContract d)
        {
            var dc = Decisions.Push("pub_ready", Loc.T($"Fertig: {d.Title}", $"Finished: {d.Title}"),
                Loc.T($"„{d.Title}“ von {d.DevName} ist fertig. Du bist Publisher: Preis, Editionen, Box oder Digital und den Termin legst du wie bei einem eigenen Spiel fest.\n\nVertrag: {ModelText(d)}" + (d.Marketing > 0 && !d.MarketingDone ? Loc.T($"\nMarketing-Zusage: {G.MoneyShort(d.Marketing)} (wird bei der Veröffentlichung fällig)", "") : ""),
                      $"\"{d.Title}\" by {d.DevName} is finished. You are the publisher: price, editions, boxed or digital and the date are up to you as for an own game.\n\nContract: {ModelText(d)}" + (d.Marketing > 0 && !d.MarketingDone ? $"\nMarketing commitment: {G.MoneyShort(d.Marketing)} (due on release)" : "")),
                Loc.T("Jetzt veröffentlichen", "Publish now"),
                Loc.T("Später (Publishing-Börse → Meine Deals)", "Later (publishing exchange → my deals)"));
            dc.A = d.Id;
        }

        // ===================================================================== Wochenablauf
        public static void Weekly()
        {
            if (!On) return;
            if (P.CapYear != G.Year) { P.CapYear = G.Year; P.CapCount = 0; }
            Scan();
            Expire();
            foreach (var d in P.Deals.ToList()) { try { DealWeek(d); } catch (Exception e) { Plugin.Err("Publishing.Deal", e); } }
            Options();
        }

        static void Scan()
        {
            var pp = P;
            foreach (var k in pp.Cooldown.Where(kv => kv.Value < G.Now).Select(kv => kv.Key).ToList()) pp.Cooldown.Remove(k);
            // Fertige Angebote des Spiels
            foreach (var g in G.AllGames.ToList())
            {
                if (!g.pubAngebot || g.isOnMarket || g.pubAnbgebot_Inivs || g.pubAngebot_Stimmung <= 0) continue;
                if (pp.Cands.ContainsKey(g.myID) || pp.Cooldown.ContainsKey(g.myID)) continue;
                Create(g, 0);
            }
            // Pitches reiner Entwicklerstudios
            foreach (var p in G.Publishers.ToList())
            {
                if (!PitchStudio(p) || p.publisher) continue;
                gameScript g = null;
                try { g = Commissions.OwnGameInDevelopment(p.myID); } catch { }
                if (!g || g.pubAngebot || g.auftragsspiel || !BaseOk(g) || pp.Cands.ContainsKey(g.myID) || pp.Cooldown.ContainsKey(g.myID)) continue;
                if (IsPitched(g.myID) || Commissions.IsCommissioned(g.myID)) continue;
                if (Progress(g) > 0.75 || p.newGameInWeeks < 5) continue;
                Create(g, 1);
            }
            // Neuauflagen (monatlich)
            if (G.Now - pp.LastRerelScan >= 4 || pp.LastRerelScan > G.Now)
            {
                pp.LastRerelScan = G.Now;
                ScanRereleases();
            }
            // Aufräumen
            foreach (var c in pp.Cands.Values.ToList())
            {
                var g = G.Game(c.GameId);
                bool gone = !g
                    || (c.Kind == 0 && (!g.pubAngebot || g.isOnMarket))
                    || (c.Kind == 1 && (!g.inDevelopment || g.isOnMarket || g.developerID != c.DevId || (!c.Exclusive && Progress(g) > 0.85)))
                    || (c.Kind == 2 && (g.isOnMarket || g.publisherID == G.PlayerId || !RerelEligible(g)));
                if (gone) { pp.Cands.Remove(c.GameId); continue; }
                if (c.Kind == 0 && c.Deadline > G.Now) g.pubAngebot_Weeks = 0;   // eigene Frist statt der Zufallsfrist des Spiels
                // Bieter erhöhen gelegentlich
                foreach (var b in c.Bids) if (b.FromWeek <= G.Now && G.Chance(0.25)) b.Mult *= 1.01;
            }
        }

        static bool RerelEligible(gameScript g)
        {
            if (!g || g.isOnMarket || g.inDevelopment || g.sellsTotal <= 0 || g.reviewTotal < 55 || !BaseOk(g)) return false;
            if (g.date_year <= 0 || G.Year - g.date_year < 4) return false;
            if (g.ownerID == G.PlayerId || g.publisherID == G.PlayerId || g.developerID == G.PlayerId) return false;
            var owner = G.Pub(g.ownerID);
            if (owner && !G.IsClosed(owner)) return false;
            if (S.Catalog.TryGetValue(g.myID, out var e) && !e.Npc) return false;
            return true;
        }

        static void ScanRereleases()
        {
            var pp = P;
            if (!Cfg.Catalog.Value) return;
            var list = G.AllGames.Where(RerelEligible).Where(g => !pp.Cands.ContainsKey(g.myID) && !pp.Cooldown.ContainsKey(g.myID))
                         .OrderByDescending(g => Catalog.BaseRateOf(g) * g.reviewTotal).Take(Math.Max(0, 30 - pp.Cands.Values.Count(c => c.Kind == 2))).ToList();
            foreach (var g in list) { var c = Create(g, 2); c.Seen = true; }
        }

        static void Expire()
        {
            foreach (var c in P.Cands.Values.ToList())
            {
                if (c.Deadline < 0 || G.Now < c.Deadline || c.Kind == 2) continue;
                var g = G.Game(c.GameId);
                P.Cands.Remove(c.GameId);
                if (!g) continue;
                var bid = ActiveBids(c).OrderByDescending(b => b.Mult).FirstOrDefault();
                var winner = bid != null ? G.Pub(bid.PubId) : null;
                if (c.Kind == 0)
                {
                    try
                    {
                        if (g.reviewTotal <= 0) { g.CalcReview(false); G.M.reviewText_.GetReviewText(g); }
                        else { g.date_year = G.Year; g.date_month = G.Month; G.M.reviewText_.GetReviewText(g); }
                        g.FindPublisherForGame();
                        if (winner) g.SetPublisher(winner.myID);
                        g.SetOnMarket();
                        try { G.M.publishingOfferMain_.amountPublishingOffers = Math.Max(0, G.M.publishingOfferMain_.amountPublishingOffers - 1); } catch { }
                        News.Add(Loc.T($"„{g.GetNameSimple()}“ ({G.PubName(g.developerID)}) erscheint bei {g.GetPublisherName()}" + (winner ? " – Bieterkampf verloren." : "."), $"\"{g.GetNameSimple()}\" ({G.PubName(g.developerID)}) is published by {g.GetPublisherName()}" + (winner ? " – bidding war lost." : ".")), News.Market, g.developerID);
                    }
                    catch (Exception e) { Plugin.Err("Publishing.Expire", e); }
                }
                else if (c.Kind == 1 && winner)
                {
                    g.SetPublisher(winner.myID);
                    News.Add(Loc.T($"{winner.GetName()} sichert sich den Pitch „{g.GetNameSimple()}“ von {G.PubName(g.developerID)}.", $"{winner.GetName()} secures the pitch \"{g.GetNameSimple()}\" by {G.PubName(g.developerID)}."), News.Market, g.developerID);
                }
            }
        }

        // ---------------------------------------------------------- Option auf das nächste Spiel
        static void Options()
        {
            foreach (var d in P.Deals.Where(x => x.Option && !x.OptionUsed && x.Status <= 2).ToList())
            {
                var p = G.Pub(d.DevId);
                if (!p || G.IsClosed(p) || IsSub(p)) { d.OptionUsed = true; continue; }
                gameScript next = null; int kind = 0;
                foreach (var g in G.AllGames)
                {
                    if (g.developerID != d.DevId || g.myID == d.GameId || !BaseOk(g)) continue;
                    if (g.pubAngebot && !g.isOnMarket && !g.pubAnbgebot_Inivs) { next = g; kind = 0; break; }
                }
                if (!next)
                {
                    var g = Commissions.OwnGameInDevelopment(d.DevId);
                    if (g && g.myID != d.GameId && BaseOk(g) && !g.pubAngebot && !g.auftragsspiel && !IsPitched(g.myID) && Progress(g) < 0.7 && G.Now - d.SignWeek >= 4) { next = g; kind = 1; }
                }
                if (!next) continue;
                if (!P.Cands.TryGetValue(next.myID, out var c)) c = Create(next, kind);
                c.Exclusive = true; c.Bids.Clear(); c.Deadline = G.Now + 8; c.Seen = false;
                d.OptionUsed = true;
                d.Log.Add(G.DateOf(G.Now) + ": " + Loc.T("Option eingelöst: ", "option used: ") + next.GetNameSimple());
                var dc = Decisions.Push("pub_option", Loc.T($"Option: {d.DevName}", $"Option: {d.DevName}"),
                    Loc.T($"Aus eurem Vertrag über „{d.Title}“ hast du das Erstzugriffsrecht: {d.DevName} bietet dir „{next.GetNameSimple()}“ ({G.GenreName(next.maingenre)}, {G.SizeName(next.gameSize)}) zuerst an – ohne Mitbieter und etwas günstiger. Das Angebot gilt 8 Wochen.",
                          $"Your contract for \"{d.Title}\" gives you the right of first refusal: {d.DevName} offers you \"{next.GetNameSimple()}\" ({G.GenreName(next.maingenre)}, {G.SizeName(next.gameSize)}) first – without rival bidders and a bit cheaper. The offer is valid for 8 weeks."),
                    Loc.T("Ansehen", "View"), Loc.T("Später", "Later"));
                dc.A = next.myID;
            }
        }

        // ---------------------------------------------------------- Verträge je Woche
        static void DealWeek(PubContract d)
        {
            var g = G.Game(d.GameId);
            if (d.Status >= 3) return;
            if (!g) { d.Status = 4; d.EndedWeek = G.Now; return; }
            switch (d.Status)
            {
                case 0:
                    if (d.Kind == 1) PitchWeek(d, g);
                    else if (d.PortDue >= 0 && G.Now >= d.PortDue) { FinishPorts(d, g); d.Status = 1; AskReady(d); }
                    break;
                case 1:
                    if (d.ShowcaseWeek >= 0 && G.Now >= d.ShowcaseWeek) RunShowcase(d, g);
                    break;
                case 2:
                    if (d.PortDue >= 0 && G.Now >= d.PortDue && g.isOnMarket) FinishPorts(d, g);
                    if (d.ReleaseWeek < 0)
                    {
                        if (g.isOnMarket)
                        {
                            if (g.releaseDate <= 0)
                            {
                                d.ReleaseWeek = G.Now; d.Review = g.reviewTotal;
                                if (d.TermYears > 0 && !d.Brand) d.EndWeek = G.Now + d.TermYears * 48;
                                d.Log.Add(G.DateOf(G.Now) + ": " + Loc.T($"erschienen ({g.reviewTotal} %)", $"released ({g.reviewTotal}%)"));
                            }
                        }
                        else if (G.Now - d.PublishWeek >= 2 && (d.Kind == 0 || d.Kind == 1)) { d.Status = 1; }
                        break;
                    }
                    if (d.Review < 0 && g.reviewTotal > 0) d.Review = g.reviewTotal;
                    if (!d.SuccessChecked && G.Now - d.ReleaseWeek >= 12) CheckSuccess(d, g);
                    if (d.EndWeek >= 0 && G.Now >= d.EndWeek && !S.Decisions.Any(x => x.Type == "pub_renew" && x.A == d.Id)) AskRenew(d, g);
                    break;
            }
        }

        static void PitchWeek(PubContract d, gameScript g)
        {
            if (!g.inDevelopment) { d.Status = 4; d.EndedWeek = G.Now; d.Log.Add(Loc.T("Spiel nicht mehr in Entwicklung", "game no longer in development")); return; }
            var p = G.Pub(d.DevId);
            if (!p || G.IsClosed(p) || Commissions.Bankrupt(p))
            {
                // Studio pleite: Du bekommst das halbfertige Spiel, die Fertigstellung dauert etwas länger
                d.DueWeek += 4;
                if (G.Now % 8 == 0) News.Add(Loc.T($"{d.DevName} ist zahlungsunfähig – „{d.Title}“ wird von Resten des Teams fertiggestellt.", $"{d.DevName} is insolvent – \"{d.Title}\" is being finished by what's left of the team."), News.Own, d.DevId, true);
            }
            if (d.ShowcaseWeek >= 0 && G.Now >= d.ShowcaseWeek) RunShowcase(d, g);
            int total = Math.Max(1, d.StartWeeks + d.ExtraWeeks);
            int done = G.Now - d.SignWeek;
            double budget = d.DevBudget + d.ExtraBudget;
            if (d.Milestone == 0 && done >= total * 0.5)
            {
                double due = budget * 0.35;
                if (!G.CanPay(due)) { d.DueWeek++; if (G.Now % 4 == 0) News.Add(Loc.T($"{d.DevName}: Rate für „{d.Title}“ ({G.MoneyShort(due)}) offen – die Arbeit ruht.", $"{d.DevName}: instalment for \"{d.Title}\" ({G.MoneyShort(due)}) outstanding – work paused."), News.Own, d.DevId, true); return; }
                G.PayGame(due, 25, "pubx.dev"); d.Paid += due; d.Milestone = 1;
                var dc = Decisions.Push("pub_alpha", Loc.T($"Alpha: {d.Title}", $"Alpha: {d.Title}"),
                    Loc.T($"{d.DevName} hat die Alpha von „{d.Title}“ erreicht (Rate {G.MoneyShort(due)} bezahlt). Die Schätzung liegt bei etwa {EstReview(g) + d.QualityBonus:0} %. Restzeit: {G.Weeks(Math.Max(0, d.DueWeek - G.Now))}.",
                          $"{d.DevName} reached alpha for \"{d.Title}\" (instalment {G.MoneyShort(due)} paid). The estimate is about {EstReview(g) + d.QualityBonus:0}%. Time left: {G.Weeks(Math.Max(0, d.DueWeek - G.Now))}."),
                    Loc.T("Weiter wie geplant", "Continue as planned"),
                    Loc.T($"Politur: +6 Wochen (+{G.MoneyShort(budget * 0.12)})", $"Polish: +6 weeks (+{G.MoneyShort(budget * 0.12)})"),
                    Loc.T($"Abbrechen (Ausfallhonorar {G.MoneyShort(KillFee(d))})", $"Cancel (kill fee {G.MoneyShort(KillFee(d))})"));
                dc.A = d.Id;
            }
            if (G.Now >= d.DueWeek)
            {
                double rest = Math.Max(0, budget - d.Paid);
                if (rest > 0)
                {
                    if (!G.CanPay(rest)) { d.DueWeek++; if (G.Now % 4 == 0) News.Add(Loc.T($"{d.DevName}: Schlussrate für „{d.Title}“ offen – Auslieferung wartet.", $"{d.DevName}: final instalment for \"{d.Title}\" outstanding – delivery waits."), News.Own, d.DevId, true); return; }
                    G.PayGame(rest, 25, "pubx.dev"); d.Paid += rest;
                }
                if (d.PortsPending.Count > 0) FinishPorts(d, g);
                ApplyQuality(d, g);
                d.Status = 1; d.DueWeek = G.Now;
                d.Log.Add(G.DateOf(G.Now) + ": " + Loc.T("Gold", "gold"));
                AskReady(d);
            }
        }

        static void ApplyQuality(PubContract d, gameScript g)
        {
            int est = EstReview(g);
            if (est <= 0) return;
            double f = G.Clamp((est + d.QualityBonus) / est, 0.8, 1.35);
            g.points_gameplay *= (float)f; g.points_grafik *= (float)f; g.points_sound *= (float)f; g.points_technik *= (float)f;
            double bugCut = G.Clamp(d.ExtraWeeks * 0.04, 0, 0.6);
            g.points_bugs *= (float)(1 - bugCut);
            _est.Remove(g.myID);
        }

        static void RunShowcase(PubContract d, gameScript g)
        {
            string name = d.ShowcaseName; d.ShowcaseWeek = -1;
            if (Fairs.IsAnnounced(g)) return;
            double c = Fairs.ShowcaseCost(g);
            if (!G.CanPay(c)) { News.Add(Loc.T($"Kein Geld für die Weltpremiere von „{d.Title}“.", $"No money for the world premiere of \"{d.Title}\"."), News.Own, -1, true); return; }
            G.PayGame(c, 12, "fair.showcase");
            g.costs_marketing += (long)Math.Round(c);
            d.MarketingPaid += c;
            Fairs.Announce(g, 2, name);
        }

        public static double KillFee(PubContract d) => Math.Max(0, d.DevBudget + d.ExtraBudget - d.Paid) * 0.1;

        static void OnAlpha(Decision dc, int opt)
        {
            var d = P?.Deals.FirstOrDefault(x => x.Id == dc.A); if (d == null || d.Status != 0) return;
            double budget = d.DevBudget + d.ExtraBudget;
            if (opt == 1)
            {
                d.ExtraWeeks += 6; d.DueWeek += 6; d.ExtraBudget += budget * 0.12; d.QualityBonus += 2.5;
                d.Log.Add(G.DateOf(G.Now) + ": " + Loc.T("Politur +6 Wochen", "polish +6 weeks"));
            }
            else if (opt == 2) Cancel(d);
        }

        public static string Cancel(PubContract d)
        {
            if (d.Kind != 1 || d.Status > 1) return Loc.T("Nur Pitches in Entwicklung lassen sich abbrechen.", "Only pitches in development can be cancelled.");
            double fee = KillFee(d);
            if (fee > 0) { G.PayGame(fee, 25, "pubx.kill"); d.KillPaid += fee; }
            var g = G.Game(d.GameId);
            d.Status = 4; d.EndedWeek = G.Now;
            // Das Studio sucht sich wieder selbst einen Publisher
            if (g) { try { g.publisherID = -1; g.FindPublisherForGame(); } catch { } }
            Rep(-4, Loc.T($"Pitch „{d.Title}“ abgebrochen", $"Pitch \"{d.Title}\" cancelled"));
            News.Add(Loc.T($"Du stoppst „{d.Title}“ ({d.DevName}). Ausfallhonorar: {G.MoneyShort(fee)}.", $"You stop \"{d.Title}\" ({d.DevName}). Kill fee: {G.MoneyShort(fee)}."), News.Own, d.DevId, true);
            return null;
        }

        // ---------------------------------------------------------- Erfolg, Studiokauf
        static void CheckSuccess(PubContract d, gameScript g)
        {
            d.SuccessChecked = true;
            d.Review = g.reviewTotal;
            bool studioHappy = d.RoyaltyPaid > Math.Max(d.Advance, d.DevBudget) * 0.3 || (d.Model == 0 && d.RoyaltyPaid > 0);
            if (g.reviewTotal >= 75 || studioHappy) Rep(3, Loc.T($"Erfolg mit „{d.Title}“", $"Success with \"{d.Title}\""));
            else if (g.reviewTotal < 50) Rep(-1, Loc.T($"„{d.Title}“ enttäuscht", $"\"{d.Title}\" disappoints"));
            if (d.Kind != 2 && g.reviewTotal >= 75 && CanBuyStudio(d.DevId, out _) && !P.StudioOffered.Contains(d.DevId))
            {
                P.StudioOffered.Add(d.DevId);
                double price = StudioPrice(G.Pub(d.DevId));
                var dc = Decisions.Push("pub_studio", Loc.T($"Übernahme: {d.DevName}?", $"Acquisition: {d.DevName}?"),
                    Loc.T($"„{d.Title}“ läuft gut ({g.reviewTotal} %). {d.DevName} wäre nach der guten Zusammenarbeit offen für eine Übernahme: {G.MoneyShort(price)} – {G.Pct(StudioDiscount(), 0)} unter dem Firmenwert. Das Studio wird deine Tochterfirma.",
                          $"\"{d.Title}\" is doing well ({g.reviewTotal}%). After the good collaboration {d.DevName} would be open to an acquisition: {G.MoneyShort(price)} – {G.Pct(StudioDiscount(), 0)} below company value. The studio becomes your subsidiary."),
                    Loc.T("Studio kaufen", "Buy the studio"), Loc.T("Nein danke", "No thanks"));
                dc.A = d.DevId; dc.ExpireWeek = G.Now + 8;
            }
        }

        public static double StudioDiscount() => G.Clamp(0.05 + 0.10 * G.Clamp((P.Rep - 50) / 50.0, 0, 1), 0, 0.2);
        public static double StudioPrice(publisherScript p)
        {
            long fw = 0; try { fw = p.GetFirmenwert(); } catch { }
            return Nice(Math.Max(100000, fw) * (1 - StudioDiscount()));
        }

        public static bool IsPartner(int devId) => P != null && P.Deals.Any(x => x.DevId == devId && x.Kind != 2 && x.Status == 2 && x.ReleaseWeek >= 0);

        public static bool CanBuyStudio(int devId, out string why)
        {
            why = null;
            var p = G.Pub(devId);
            if (!p || G.IsClosed(p)) { why = Loc.T("Das Studio gibt es nicht mehr.", "The studio no longer exists."); return false; }
            if (IsSub(p)) { why = Loc.T("Das Studio gehört schon zu einem Konzern.", "The studio already belongs to a group."); return false; }
            if (p.notForSale) { why = Loc.T("Das Studio steht nicht zum Verkauf.", "The studio is not for sale."); return false; }
            if (!IsPartner(devId)) { why = Loc.T("Erst nach einem gemeinsam veröffentlichten Spiel.", "Only after a game published together."); return false; }
            return true;
        }

        public static string BuyStudio(int devId)
        {
            if (!CanBuyStudio(devId, out string why)) return why;
            var p = G.Pub(devId);
            var c = Market.Get(devId);
            if (Cfg.StockMarket.Value && c != null && c.Listed && !c.Delisted)
            {
                UI.Windows.Company.Show(devId);
                return Loc.T("Das Studio ist börsennotiert – die Übernahme läuft über ein Angebot an die Aktionäre.", "The studio is listed – the takeover runs through an offer to the shareholders.");
            }
            double price = StudioPrice(p);
            if (!G.CanPay(price)) return Loc.T($"Nicht genug Geld ({G.MoneyShort(price)}).", $"Not enough money ({G.MoneyShort(price)}).");
            G.PayGame(price, 28, "pubx.studio");
            Market.MakeSubsidiary(p);
            Rep(1, null);
            News.Add(Loc.T($"{G.CompanyName} übernimmt das Partnerstudio {p.GetName()} für {G.MoneyShort(price)}.", $"{G.CompanyName} acquires partner studio {p.GetName()} for {G.MoneyShort(price)}."), News.Own, devId, true);
            return null;
        }

        static void OnStudioOffer(Decision dc, int opt)
        {
            if (opt != 0) return;
            string e = BuyStudio(dc.A);
            if (e != null) News.Add(e, News.Own, dc.A, true);
        }

        // ---------------------------------------------------------- Laufzeit
        public static double RenewCost(PubContract d)
        {
            var g = G.Game(d.GameId);
            double years = Math.Max(1, (G.Now - Math.Max(d.ReleaseWeek, d.SignWeek)) / 48.0);
            double perYear = Math.Max(0, (g ? g.umsatzTotal - d.UmsatzStart : 0)) / years;
            return Nice(Math.Max(5000 * Econ.Cpi() / Econ.Cpi(2000), perYear * Math.Max(1, d.TermYears) * 0.15));
        }

        static void AskRenew(PubContract d, gameScript g)
        {
            double cost = RenewCost(d);
            var dc = Decisions.Push("pub_renew", Loc.T($"Rechte laufen aus: {d.Title}", $"Rights expire: {d.Title}"),
                Loc.T($"Deine Vertriebsrechte an „{d.Title}“ ({d.DevName}) laufen nach {d.TermYears} Jahren aus. Verlängerst du um weitere {d.TermYears} Jahre, kostet das einmalig {G.MoneyShort(cost)}. Sonst gehen die Rechte an {d.DevName} zurück – Restbestände im Lager verfallen.",
                      $"Your distribution rights to \"{d.Title}\" ({d.DevName}) expire after {d.TermYears} years. Renewing for another {d.TermYears} years costs {G.MoneyShort(cost)} once. Otherwise the rights return to {d.DevName} – remaining stock is lost."),
                Loc.T($"Verlängern ({G.MoneyShort(cost)})", $"Renew ({G.MoneyShort(cost)})"), Loc.T("Rechte zurückgeben", "Return the rights"));
            dc.A = d.Id; dc.X = cost; dc.ExpireWeek = G.Now + 6;
        }

        static void OnRenew(Decision dc, int opt)
        {
            var d = P?.Deals.FirstOrDefault(x => x.Id == dc.A); if (d == null || d.Status != 2) return;
            if (opt == 0)
            {
                double cost = dc.X;
                if (!G.CanPay(cost)) { News.Add(Loc.T("Nicht genug Geld für die Verlängerung.", "Not enough money for the renewal."), News.Own, -1, true); ReturnRights(d); return; }
                G.PayGame(cost, 25, "pubx.renew"); d.RenewPaid += cost;
                d.EndWeek = G.Now + Math.Max(1, d.TermYears) * 48;
                Rep(1, null);
                d.Log.Add(G.DateOf(G.Now) + ": " + Loc.T("verlängert", "renewed"));
            }
            else ReturnRights(d);
        }

        public static string RenewNow(PubContract d)
        {
            if (d.Status != 2 || d.EndWeek < 0) return Loc.T("Dieser Vertrag läuft unbefristet.", "This contract has no end date.");
            double cost = RenewCost(d);
            if (!G.CanPay(cost)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.PayGame(cost, 25, "pubx.renew"); d.RenewPaid += cost;
            d.EndWeek += Math.Max(1, d.TermYears) * 48;
            Rep(1, null);
            d.Log.Add(G.DateOf(G.Now) + ": " + Loc.T("verlängert", "renewed"));
            return null;
        }

        static void ReturnRights(PubContract d)
        {
            var g = G.Game(d.GameId);
            d.Status = 3; d.EndedWeek = G.Now;
            if (!g) return;
            g.pubOffer = false;
            try { for (int i = 0; i < g.lagerbestand.Length; i++) g.lagerbestand[i] = 0; } catch { }
            var p = G.Pub(d.DevId);
            if (p && p.publisher && !G.IsClosed(p)) g.SetPublisher(p.myID);
            else { try { g.publisherID = -1; g.FindPublisherForGame(); } catch { } if (g.publisherID == G.PlayerId || g.publisherID < 0) g.SetPublisher(d.DevId); }
            if (S.Catalog.TryGetValue(g.myID, out var e)) { e.Npc = true; if (d.Kind == 2) e.Withdrawn = true; }
            G.InvalidateCaches();
            News.Add(Loc.T($"Die Rechte an „{d.Title}“ gehen an {d.DevName} zurück.", $"The rights to \"{d.Title}\" return to {d.DevName}."), News.Own, d.DevId, true);
        }

        // ===================================================================== Monatlich: Beteiligung
        public static void Monthly()
        {
            if (!On) return;
            bool paidAny = false;
            foreach (var d in P.Deals.Where(x => x.Status == 2))
            {
                var g = G.Game(d.GameId);
                if (!g || g.inDevelopment) continue;
                long u = g.umsatzTotal;
                if (d.Kind == 3)
                {
                    // Vertrag aus dem Spielmenü: Das Spiel zahlt die Beteiligung selbst
                    d.RevenueTotal = Math.Max(0, u - d.UmsatzStart);
                    try { d.RoyaltyPaid = g.GetUmsatzbeteiligung(); d.RoyaltyEarned = d.RoyaltyPaid; } catch { }
                    continue;
                }
                double delta = Math.Max(0, u - d.LastUmsatz);
                d.LastUmsatz = u;
                if (d.Kind == 2) { d.RevenueTotal += delta; continue; }
                delta = Math.Max(0, delta - Stores.TakeUnclaimed(g.myID));
                if (delta <= 0) continue;
                d.RevenueTotal += delta;
                double rate = d.EscUnits > 0 && g.sellsTotal - d.UnitsStart >= d.EscUnits ? d.Royalty2 : d.Royalty;
                d.RoyaltyEarned += rate * delta;
                double basis = d.Model == 1 ? Math.Max(0, d.RoyaltyEarned - Math.Max(d.Advance, d.Paid)) : d.RoyaltyEarned;
                double pay = basis - d.RoyaltyPaid;
                if (pay > 0)
                {
                    G.PayGame(pay, 26, "pubx.royalty");
                    d.RoyaltyPaid += pay;
                    paidAny = true;
                }
            }
            if (paidAny) Rep(0.1, null);
        }

        /// <summary>Recoup-Stand (0–1) im Modell „Vorschuss mit Verrechnung“.</summary>
        public static double Recoup(PubContract d)
        {
            double adv = Math.Max(d.Advance, d.Paid);
            return adv <= 0 ? 1 : G.Clamp(d.RoyaltyEarned / adv, 0, 1);
        }

        // ===================================================================== Bilanz je Deal
        public class Sheet { public double Rev, Advance, Roy, Mkt, Ports, Brand, Prod, Other, Result, Roi; public long Units; }

        public static Sheet SheetOf(PubContract d)
        {
            var s = new Sheet();
            var g = G.Game(d.GameId);
            if (g)
            {
                s.Rev = Math.Max(0, g.umsatzTotal - d.UmsatzStart);
                s.Units = Math.Max(0, g.sellsTotal - d.UnitsStart);
                s.Prod = Math.Max(0, g.costs_production - d.ProdStart);
                s.Mkt = Math.Max(d.MarketingPaid, g.costs_marketing - d.MktStart);
            }
            else { s.Rev = d.RevenueTotal; s.Mkt = d.MarketingPaid; }
            if (d.Kind == 3 && g) { try { s.Roy = g.GetUmsatzbeteiligung(); } catch { s.Roy = d.RoyaltyPaid; } }
            else s.Roy = d.RoyaltyPaid;
            s.Advance = d.Paid;
            s.Ports = d.PortPaid; s.Brand = d.BrandPrice;
            s.Other = d.AppraisalCost + d.RenewPaid + d.KillPaid;
            double cost = s.Advance + s.Roy + s.Mkt + s.Ports + s.Brand + s.Prod + s.Other;
            s.Result = s.Rev - cost;
            s.Roi = cost > 0 ? s.Result / cost : 0;
            return s;
        }

        // ===================================================================== Ruf & Label
        public static void Rep(double delta, string reason)
        {
            var pp = P; if (pp == null) return;
            double old = pp.Rep;
            pp.Rep = G.Clamp(pp.Rep + delta, 0, 100);
            if (reason != null)
            {
                pp.RepLog.Add(G.MonthYear(G.Now) + ": " + reason + $" ({(delta >= 0 ? "+" : "")}{delta:0.#})");
                if (pp.RepLog.Count > 40) pp.RepLog.RemoveAt(0);
            }
        }

        public static string RepName(double r)
        {
            if (r >= 85) return Loc.T("Wunschpartner der Branche", "the industry's partner of choice");
            if (r >= 70) return Loc.T("sehr gefragt", "much sought-after");
            if (r >= 55) return Loc.T("geschätzt", "respected");
            if (r >= 40) return Loc.T("unauffällig", "unremarkable");
            if (r >= 25) return Loc.T("schwierig", "difficult");
            return Loc.T("gemieden", "avoided");
        }

        public static int OffersCapNow()
        {
            var pp = P; if (pp == null) return 1;
            int cap = pp.OffersCap + (pp.Rep >= 70 ? 2 : 0) + (pp.Rep >= 85 ? 2 : 0) + (string.IsNullOrEmpty(pp.Label) ? 0 : 3);
            return Math.Max(1, cap);
        }

        public static double LabelCost() => Nice(150000 * Econ.Cpi() / Econ.Cpi(2000));

        public static bool CanFoundLabel(out string why)
        {
            why = null;
            if (!string.IsNullOrEmpty(P.Label)) { why = Loc.T("Du hast schon ein Label.", "You already have a label."); return false; }
            int released = P.Deals.Count(d => d.Status == 2 && d.ReleaseWeek >= 0 && d.Kind != 3);
            if (P.Rep < 60) { why = Loc.T($"Dein Ruf muss mindestens 60 sein (jetzt {P.Rep:0}).", $"Your reputation must be at least 60 (now {P.Rep:0})."); return false; }
            if (released < 2) { why = Loc.T($"Mindestens zwei veröffentlichte Deals nötig (jetzt {released}).", $"At least two published deals needed (now {released})."); return false; }
            return true;
        }

        public static string FoundLabel(string name)
        {
            if (!CanFoundLabel(out string why)) return why;
            name = (name ?? "").Trim();
            if (name.Length < 2) return Loc.T("Bitte einen Namen eingeben.", "Please enter a name.");
            double cost = LabelCost();
            if (!G.CanPay(cost)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.Pay(cost, Book.MiscExpense, "pubx.label");
            P.Label = name; P.LabelWeek = G.Now;
            News.Add(Loc.T($"{G.CompanyName} gründet das Indie-Label „{name}“.", $"{G.CompanyName} founds the indie label \"{name}\"."), News.Own, G.PlayerId, true);
            return null;
        }

        // ===================================================================== Spielmenü-Verträge mitzählen
        public static void OnVanillaDeal(gameScript g)
        {
            if (!On || !g) return;
            P.Cands.Remove(g.myID);
            if (P.Deals.Any(x => x.GameId == g.myID && x.Status <= 2)) return;
            var d = new PubContract
            {
                Id = P.NextDealId++, GameId = g.myID, Kind = 3, Model = 0, DevId = g.developerID, DevName = G.PubName(g.developerID), Title = g.GetNameSimple(),
                Advance = g.PUBOFFER_GetGarantiesumme(), Royalty = g.PUBOFFER_GetGewinnbeteiligung() / 100.0, TermYears = 0, AllRights = false,
                SignWeek = G.Now, PublishWeek = G.Now, Status = 2, LastUmsatz = g.umsatzTotal, ProdStart = g.costs_production, MktStart = 0,
            };
            d.Paid = d.Advance;
            P.Deals.Add(d);
            Rep(0.5, null);
        }

        // ===================================================================== Studioprofil
        public class StudioInfo { public int Games; public double AvgReview; public long Units; public gameScript Best; public List<gameScript> Last = new List<gameScript>(); }

        public static StudioInfo Studio(int devId)
        {
            var s = new StudioInfo();
            var l = G.AllGames.Where(g => g.developerID == devId && !g.inDevelopment && g.reviewTotal > 0 && g.sellsTotal > 0 && !g.typ_bundle && !g.typ_budget && !g.typ_goty && !g.typ_bundleAddon).ToList();
            s.Games = l.Count;
            if (l.Count > 0)
            {
                s.AvgReview = l.Average(g => g.reviewTotal);
                s.Units = l.Sum(g => g.sellsTotal);
                s.Best = l.OrderByDescending(g => g.reviewTotal).First();
                s.Last = l.OrderByDescending(g => g.date_year * 12 + g.date_month).Take(4).ToList();
            }
            return s;
        }
    }
}
