using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Sportlizenzen (seit 1.15). Echte Ligen, Verbände und Turniere vergeben ihre Rechte in Lizenzperioden per Ausschreibung:
    /// nicht exklusiv an mehrere Hersteller – oder exklusiv an einen, der dann mehr bieten muss als alle anderen zusammen.
    /// Die Liga achtet auf dein Image (Wertungen deiner bisherigen Spiele der Sportart). Bisherige Lizenznehmer haben ein
    /// Vorkaufsrecht. Spielernamen kommen über die Spielergewerkschaft (FIFPro, NFLPA …) – ohne sie gibt es Fantasienamen.
    /// Der Nutzen hängt davon ab, wo die Liga beliebt ist und ob dein Spiel dort in der Landessprache erscheint.
    /// Turnierjahre (WM, EM, Olympia) schieben an, Kader-Updates halten Spiele eine Saison länger frisch, abgelaufene
    /// Lizenzen führen ab 2005 zur Auslistung aus den digitalen Stores.
    /// </summary>
    public static class SportLicenses
    {
        static SportState S => State.S?.X?.Sport;
        public static bool On { get { try { return Cfg.SportOpt.Value && State.Active && S != null; } catch { return false; } } }

        // ===================================================================== Sportart eines Spiels
        static readonly Dictionary<int, string> _themeSport = new Dictionary<int, string>();
        public static void ResetCaches() { _themeSport.Clear(); _pubSports = null; }

        static string ThemeSport(int id)
        {
            if (id < 0) return null;
            if (_themeSport.TryGetValue(id, out var s)) return s;
            string en = null;
            try { var arr = G.Txt.themes_EN; if (arr != null && id < arr.Length) en = arr[id]; } catch { }
            if (en != null) { int i = en.IndexOf('<'); if (i >= 0) en = en.Substring(0, i); }
            s = RealLeagues.SportOfTheme(en);
            _themeSport[id] = s;
            return s;
        }

        /// <summary>Sportart eines Spiels: Sportspiel, Rennspiel (nur Motorsport) oder Manager-Simulation mit passendem Thema.</summary>
        public static string SportOf(gameScript g)
        {
            if (!g || g.typ_bundle || g.typ_bundleAddon) return null;
            int ge = g.maingenre;
            if (ge != 8 && ge != 17 && ge != 7 && ge != 9) return null;
            string s = ThemeSport(g.gameMainTheme) ?? ThemeSport(g.gameSubTheme);
            if (s == null) return null;
            if (ge == 17 && s != "motor" && s != "moto") return null;
            return s;
        }

        public static bool IsMine(gameScript g) => g && (Catalog.IsMine(g) || g.publisherID == G.PlayerId || g.developerID == G.PlayerId);
        static int OwnerOf(gameScript g) => IsMine(g) ? G.PlayerId : (g.publisherID >= 0 ? g.publisherID : g.developerID);

        // ===================================================================== Preise, Reichweite, Image
        public static double Growth(double y) => G.Clamp(Math.Exp((y - 2000) * 0.035), 0.35, 3.5);
        public static double FeeYear(RealLeague l) => Math.Round(l.Fee * Econ.Cpi() / Econ.Cpi(2000) * Growth(G.YearF) / 1000) * 1000;

        static double PopFor(RealLeague l, int lang)
        {
            if (lang == Localization.EN) return 0.75 * l.US + 0.25 * l.EU;
            if (lang == Localization.JA) return l.JP;
            if (lang == Localization.ZH || lang == Localization.KO) return l.World;
            return l.EU;
        }

        /// <summary>Wie viel vom Markt die Liga für dieses Spiel erreicht (Beliebtheit × Marktanteil × Sprache).</summary>
        public static double Reach(RealLeague l, gameScript g)
        {
            double y = G.YearF;
            var sh = Localization.SharesFor(g, y);
            bool loc = Localization.Applies(g);
            double r = 0;
            for (int i = 0; i < Localization.N; i++)
            {
                double cover = !loc || Localization.Has(g, i) ? 1 : Localization.UptakeOf(i, g, y);
                r += sh[i] * cover * PopFor(l, i);
            }
            return r;
        }

        /// <summary>Weltweite Reichweite ohne konkretes Spiel (Marktanteile über alle Plattformarten).</summary>
        public static double ReachWorld(RealLeague l)
        {
            var sh = Localization.Shares(G.YearF, Magazines.CON);
            var sh2 = Localization.Shares(G.YearF, Magazines.PC);
            double r = 0;
            for (int i = 0; i < Localization.N; i++) r += (sh[i] + sh2[i]) / 2 * PopFor(l, i);
            return r;
        }

        public static IEnumerable<gameScript> MyGamesOf(string sport) => G.AllGames.Where(g => IsMine(g) && !g.inDevelopment && g.reviewTotal > 0 && SportOf(g) == sport);

        /// <summary>Image bei der Liga: Wertungen deiner Spiele dieser Sportart in den letzten zehn Jahren.</summary>
        public static double Image(string sport, out double avg)
        {
            var l = MyGamesOf(sport).Where(g => g.date_year >= G.Year - 10).ToList();
            avg = l.Count > 0 ? l.Average(g => g.reviewTotal) : -1;
            if (l.Count == 0) return 1.0;
            return 0.85 + 0.3 * G.Clamp((avg - 50) / 40.0, 0, 1);
        }

        public static double ExpectedRevenue(RealLeague l)
        {
            var games = MyGamesOf(l.Sport).Where(g => g.date_year >= G.Year - 2).ToList();
            double rev = games.Sum(g => (double)g.umsatzTotal) / 2.0;
            return Math.Max(rev, FeeYear(l) * 5);
        }

        // ===================================================================== Zustand
        public static LeagueState StateOf(RealLeague l) => S != null && S.Leagues.TryGetValue(l.Key, out var ls) ? ls : null;
        public static IEnumerable<LicHolder> Current(RealLeague l)
        {
            var ls = StateOf(l);
            if (ls == null) return Enumerable.Empty<LicHolder>();
            return ls.Holders.Where(h => h.StartYear <= G.Year && h.EndYear >= G.Year);
        }
        public static LicHolder MineIn(RealLeague l) => Current(l).FirstOrDefault(h => h.Mine);
        public static bool Holds(RealLeague l, int company) => Current(l).Any(h => company == G.PlayerId ? h.Mine : h.CompanyId == company && !h.Mine);
        public static bool ExclusiveOther(RealLeague l, int company) => Current(l).Any(h => h.Excl && (company == G.PlayerId ? !h.Mine : h.Mine || h.CompanyId != company));

        static Dictionary<int, Dictionary<string, int>> _pubSports;
        static int _pubSportsWeek = -1;

        static Dictionary<int, Dictionary<string, int>> PubSports()
        {
            if (_pubSports != null && G.Now - _pubSportsWeek < 24) return _pubSports;
            _pubSports = new Dictionary<int, Dictionary<string, int>>();
            _pubSportsWeek = G.Now;
            foreach (var g in G.AllGames)
            {
                if (g.inDevelopment || g.date_year < G.Year - 15) continue;
                string s = SportOf(g); if (s == null) continue;
                int p = g.publisherID >= 0 ? g.publisherID : g.developerID;
                if (p < 0 || p == G.PlayerId) continue;
                if (!_pubSports.TryGetValue(p, out var d)) _pubSports[p] = d = new Dictionary<string, int>();
                d[s] = (d.TryGetValue(s, out int n) ? n : 0) + 1;
            }
            return _pubSports;
        }

        static List<publisherScript> NpcCandidates()
        {
            var l = new List<publisherScript>();
            foreach (var p in G.Publishers)
            {
                try
                {
                    if (p.isPlayer || !p.publisher || G.IsClosed(p) || p.IsTochterfirma() || p.myID == G.PlayerId) continue;
                    if (p.date_year > G.Year) continue;
                    l.Add(p);
                }
                catch { }
            }
            return l;
        }

        static publisherScript PickNpc(string sport, HashSet<int> exclude)
        {
            var ps = PubSports();
            var pool = NpcCandidates().Where(p => !exclude.Contains(p.myID)).ToList();
            if (pool.Count == 0) return null;
            var w = pool.Select(p =>
            {
                double v = 1 + p.stars / 10.0;
                if (ps.TryGetValue(p.myID, out var d)) { v += 25 * (d.TryGetValue(sport, out int n) ? n : 0) + 3 * d.Values.Sum(); }
                return v;
            }).ToList();
            double tot = w.Sum(), r = G.Rand(0, tot);
            for (int i = 0; i < pool.Count; i++) { r -= w[i]; if (r <= 0) return pool[i]; }
            return pool[pool.Count - 1];
        }

        static double NpcImage(int id) { var p = G.Pub(id); return p ? 0.9 + Math.Min(0.25, p.stars / 400.0) : 1.0; }

        /// <summary>Neue Ligen anlegen: laufende Periode mit NPC-Lizenznehmern wie in der Geschichte.</summary>
        static void EnsureLeagues()
        {
            foreach (var l in RealLeagues.All)
            {
                if (!l.ActiveIn(G.Year) || S.Leagues.ContainsKey(l.Key)) continue;
                var ls = new LeagueState { Key = l.Key };
                bool fresh = S.Init && l.From == G.Year;
                ls.PeriodStart = fresh ? G.Year : G.Year - UnityEngine.Random.Range(0, 3);
                ls.PeriodEnd = fresh ? G.Year : G.Year + UnityEngine.Random.Range(0, 4);
                if (!fresh) AssignNpc(l, ls, ls.PeriodStart, ls.PeriodEnd, ls.Holders);
                S.Leagues[l.Key] = ls;
            }
            S.Init = true;
        }

        static void AssignNpc(RealLeague l, LeagueState ls, int from, int to, List<LicHolder> into)
        {
            var used = new HashSet<int>();
            bool excl = G.Year >= l.ExclFrom && l.Prestige >= 6 && G.Chance(0.5);
            int n = excl ? 1 : l.IsUnion ? UnityEngine.Random.Range(1, 4) : UnityEngine.Random.Range(1, 3);
            for (int i = 0; i < n; i++)
            {
                var p = PickNpc(l.Sport, used); if (!p) break;
                used.Add(p.myID);
                double fee = FeeYear(l) * G.Rand(0.9, 1.2) * (excl ? 2.5 : 1);
                into.Add(new LicHolder { CompanyId = p.myID, Name = G.PubName(p.myID), Excl = excl, Fee = fee, StartYear = from, EndYear = to });
            }
        }

        // ===================================================================== Ausschreibung
        static void OpenTender(RealLeague l, LeagueState ls)
        {
            var t = new SportTender { OpenWeek = G.Now, CloseWeek = G.Now + 10, Years = l.Prestige >= 8 ? UnityEngine.Random.Range(3, 6) : UnityEngine.Random.Range(2, 5) };
            var used = new HashSet<int>();
            int n = 1 + UnityEngine.Random.Range(0, 3) + (l.Prestige >= 8 ? 1 : 0);
            double fy = FeeYear(l);
            for (int i = 0; i < n; i++)
            {
                var p = PickNpc(l.Sport, used); if (!p) break;
                used.Add(p.myID);
                bool excl = G.Year >= l.ExclFrom && l.Prestige >= 6 && G.Chance(0.3);
                double fee = fy * G.Rand(0.85, 1.3) * (excl ? G.Rand(2.2, 2.9) : 1);
                t.Bids.Add(new SportBid { CompanyId = p.myID, Name = G.PubName(p.myID), Excl = excl, Fee = fee, Value = fee * NpcImage(p.myID) });
            }
            ls.Tender = t;
            if (MineIn(l) != null || MyGamesOf(l.Sport).Any(g => g.date_year >= G.Year - 5))
                News.Add(Loc.T($"Ausschreibung: {l.NameIn(G.Year)} vergibt die Rechte für {ls.PeriodEnd + 1}–{ls.PeriodEnd + t.Years} ({t.Bids.Count} Interessenten). Gebote bis {G.MonthYear(t.CloseWeek)}.",
                                $"Tender: {l.NameIn(G.Year)} awards the rights for {ls.PeriodEnd + 1}–{ls.PeriodEnd + t.Years} ({t.Bids.Count} bidders). Bids until {G.MonthYear(t.CloseWeek)}."), News.Own, G.PlayerId);
        }

        public static double Reserve(RealLeague l) => FeeYear(l) * 0.8;

        public static double ValueOf(RealLeague l, SportBid b)
        {
            double v = b.Model == 0 ? b.Fee : b.MG + b.Royalty * ExpectedRevenue(l) * 0.75;
            return v * Image(l.Sport, out _);
        }

        /// <summary>Gebot des Spielers für die nächste Periode.</summary>
        public static string PlaceBid(RealLeague l, bool excl, int model, double fee, double royalty, double mg)
        {
            var ls = StateOf(l);
            if (!On || ls?.Tender == null || ls.Tender.Resolved) return Loc.T("Gerade läuft keine Ausschreibung.", "No tender is running.");
            if (excl && G.Year < l.ExclFrom) return Loc.T("Exklusivverträge vergibt die Liga noch nicht.", "The league doesn't award exclusive deals yet.");
            var b = new SportBid { CompanyId = G.PlayerId, Name = Loc.T("Du", "You"), Excl = excl, Model = model, Fee = model == 0 ? fee : 0, Royalty = model == 1 ? royalty : 0, MG = model == 1 ? mg : 0 };
            b.Value = ValueOf(l, b);
            if (b.Value < Reserve(l) * (excl ? 2 : 1) * 0.6) return Loc.T("Das Gebot ist so niedrig, dass die Liga es gar nicht annimmt.", "The bid is too low for the league to even consider.");
            ls.Tender.Mine = b;
            return null;
        }

        /// <summary>Wie stünde das Gebot jetzt (ohne Zufall)?</summary>
        public static string Outlook(RealLeague l, SportBid b)
        {
            var ls = StateOf(l); if (ls?.Tender == null) return "";
            var others = ls.Tender.Bids;
            double reserve = Reserve(l);
            var nonEx = others.Where(x => !x.Excl && x.Value >= reserve).Select(x => x.Value).OrderByDescending(v => v).ToList();
            double bestEx = others.Where(x => x.Excl).Select(x => x.Value).DefaultIfEmpty(0).Max();
            if (b.Excl)
            {
                double need = Math.Max(bestEx, nonEx.Take(3).Sum() * 1.05);
                return b.Value >= need ? Loc.T("liegt vorn – die Liga würde exklusiv an dich vergeben", "ahead – the league would go exclusive with you")
                    : Loc.T($"reicht nicht: Exklusiv braucht mehr als alle anderen zusammen (≈ {G.MoneyShort(need)}/Jahr)", $"not enough: exclusive must beat all others combined (≈ {G.MoneyShort(need)}/yr)");
            }
            if (b.Value < reserve) return Loc.T($"unter dem Mindestgebot (≈ {G.MoneyShort(reserve)}/Jahr)", $"below the reserve (≈ {G.MoneyShort(reserve)}/yr)");
            var mine = new List<double>(nonEx) { b.Value }.OrderByDescending(v => v).ToList();
            bool inTop = mine.IndexOf(b.Value) < 3;
            double sum = mine.Take(3).Sum();
            if (bestEx >= sum * 1.05) return Loc.T("gefährdet: ein Exklusivgebot liegt über allen anderen zusammen", "at risk: an exclusive bid beats all others combined");
            return inTop ? Loc.T("aussichtsreich – du wärst einer von bis zu drei Lizenznehmern", "promising – you'd be one of up to three licensees")
                         : Loc.T("zu niedrig für die besten drei", "too low for the top three");
        }

        static void Resolve(RealLeague l, LeagueState ls)
        {
            var t = ls.Tender; t.Resolved = true;
            int from = ls.PeriodEnd + 1, to = ls.PeriodEnd + t.Years;
            var all = new List<SportBid>(t.Bids);
            if (t.Mine != null) { t.Mine.Value = ValueOf(l, t.Mine); all.Add(t.Mine); }
            double reserve = Reserve(l);
            var nonEx = all.Where(b => !b.Excl && b.Value >= reserve).OrderByDescending(b => b.Value).Take(3).ToList();
            var bestEx = all.Where(b => b.Excl).OrderByDescending(b => b.Value).FirstOrDefault();
            var winners = new List<SportBid>();
            bool exclWin = bestEx != null && bestEx.Value >= nonEx.Sum(b => b.Value) * 1.05 && bestEx.Value >= reserve * 2;
            if (exclWin) winners.Add(bestEx);
            else
            {
                // Verlierer eines Exklusivgebots nehmen die nicht exklusive Lizenz zum entsprechenden Preis
                foreach (var b in all.Where(b => b.Excl))
                {
                    var c = new SportBid { CompanyId = b.CompanyId, Name = b.Name, Excl = false, Model = b.Model, Fee = b.Fee / 2.4, Royalty = b.Royalty / 2, MG = b.MG / 2.4, Value = b.Value / 2.4 };
                    if (c.Value >= reserve) nonEx.Add(c);
                }
                winners.AddRange(nonEx.OrderByDescending(b => b.Value).Take(3));
            }
            t.Next = winners.Select(b => new LicHolder
            {
                CompanyId = b.CompanyId, Name = b.Name, Mine = b == t.Mine || (t.Mine != null && b.CompanyId == G.PlayerId), Excl = b.Excl,
                Fee = b.Fee, Royalty = b.Royalty, MG = b.MG, StartYear = from, EndYear = to,
            }).ToList();

            bool wasMine = MineIn(l) != null;
            bool won = t.Next.Any(h => h.Mine);
            string nm = l.NameIn(G.Year);
            if (won)
            {
                var h = t.Next.First(x => x.Mine);
                News.Add(Loc.T($"Zuschlag: Du hast die {(h.Excl ? "Exklusivrechte" : "Rechte")} an {nm} für {from}–{to}.", $"Awarded: you hold the {(h.Excl ? "exclusive rights" : "rights")} to {nm} for {from}–{to}."), News.Own, G.PlayerId, true);
                Log(Loc.T($"{nm}: Zuschlag {from}–{to}{(h.Excl ? " (exklusiv)" : "")}", $"{nm}: awarded {from}–{to}{(h.Excl ? " (exclusive)" : "")}"));
            }
            else if (t.Mine != null || wasMine)
            {
                var best = t.Next.OrderByDescending(x => x.Fee + x.MG).FirstOrDefault();
                if (wasMine && best != null)
                {
                    int idx = Array.IndexOf(RealLeagues.All, l);
                    double fee = best.Excl ? Math.Max(best.Fee, best.MG) * 1.02 : t.Next.Min(x => Math.Max(x.Fee, x.MG));
                    var dc = Decisions.Push("sport_match", Loc.T($"Vorkaufsrecht: {nm}", $"Right of first refusal: {nm}"),
                        Loc.T($"{nm} hat die Rechte für {from}–{to} {(best.Excl ? "exklusiv an " + best.Name : "an " + string.Join(", ", t.Next.Select(x => x.Name)))} vergeben. Als bisheriger Lizenznehmer kannst du gleichziehen: {G.MoneyShort(fee)} pro Jahr{(best.Excl ? " – dann gehören die Exklusivrechte dir" : "")}.",
                              $"{nm} awarded the rights for {from}–{to} {(best.Excl ? "exclusively to " + best.Name : "to " + string.Join(", ", t.Next.Select(x => x.Name)))}. As the current licensee you may match: {G.MoneyShort(fee)} per year{(best.Excl ? " – then the exclusive rights are yours" : "")}."),
                        Loc.T("Gleichziehen", "Match"), Loc.T("Verzichten", "Decline"));
                    if (dc != null) { dc.A = idx; dc.X = fee; dc.B = best.Excl ? 1 : 0; dc.ExpireWeek = G.Now + 4; }
                }
                else News.Add(Loc.T($"Kein Zuschlag: {nm} geht {(t.Next.Count == 0 ? "an niemanden" : "an " + string.Join(", ", t.Next.Select(x => x.Name)))}.", $"No award: {nm} goes {(t.Next.Count == 0 ? "to no one" : "to " + string.Join(", ", t.Next.Select(x => x.Name)))}."), News.Own, G.PlayerId);
            }
        }

        static void OnMatch(Decision dc, int opt)
        {
            if (opt != 0 || S == null || dc.A < 0 || dc.A >= RealLeagues.All.Length) return;
            var l = RealLeagues.All[dc.A]; var ls = StateOf(l); var t = ls?.Tender; if (t == null) return;
            int from = ls.PeriodEnd + 1, to = ls.PeriodEnd + t.Years;
            if (dc.B == 1) t.Next.Clear();
            t.Next.Add(new LicHolder { CompanyId = G.PlayerId, Name = Loc.T("Du", "You"), Mine = true, Excl = dc.B == 1, Fee = dc.X, StartYear = from, EndYear = to });
            Log(Loc.T($"{l.NameIn(G.Year)}: Vorkaufsrecht genutzt ({from}–{to})", $"{l.NameIn(G.Year)}: right of first refusal used ({from}–{to})"));
        }

        public static void RegisterHandlers() { Decisions.Register("sport_match", OnMatch); }

        /// <summary>Sofort einsteigen: freie Liga oder zusätzlicher nicht exklusiver Lizenznehmer bis Periodenende.</summary>
        public static bool CanJoin(RealLeague l, out string why)
        {
            why = null;
            var ls = StateOf(l);
            if (!On || ls == null || !l.ActiveIn(G.Year)) { why = Loc.T("Nicht verfügbar.", "Not available."); return false; }
            if (MineIn(l) != null) { why = Loc.T("Du hast die Lizenz schon.", "You already hold this license."); return false; }
            if (Current(l).Any(h => h.Excl)) { why = Loc.T("Ein Konkurrent hat die Exklusivrechte – warte auf die nächste Ausschreibung.", "A rival holds the exclusive rights – wait for the next tender."); return false; }
            if (Current(l).Count() >= 4) { why = Loc.T("Die Liga hat schon vier Lizenznehmer.", "The league already has four licensees."); return false; }
            if (ls.PeriodEnd < G.Year) { why = Loc.T("Die Periode ist vorbei.", "The period is over."); return false; }
            return true;
        }

        public static double JoinFee(RealLeague l) => Math.Round(FeeYear(l) * 1.15 / 1000) * 1000;

        public static string Join(RealLeague l, int model, double royalty)
        {
            if (!CanJoin(l, out string why)) return why;
            var ls = StateOf(l);
            double fee = JoinFee(l), mg = Math.Round(fee * 0.55 / 1000) * 1000;
            double now = model == 0 ? fee * (13 - G.Month) / 12.0 : 0;
            if (now > 0 && !G.CanPay(now)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            if (now > 0) G.PayGame(now, 7, "sport.fee");
            var h = new LicHolder
            {
                CompanyId = G.PlayerId, Name = Loc.T("Du", "You"), Mine = true, Fee = model == 0 ? fee : 0, Royalty = model == 1 ? royalty : 0, MG = model == 1 ? mg : 0,
                StartYear = G.Year, EndYear = ls.PeriodEnd, PaidYear = G.Year, PaidTotal = now,
                RoyYear = model == 1 ? mg * (G.Month - 1) / 12.0 : 0,   // Garantie im Einstiegsjahr nur anteilig
            };
            ls.Holders.Add(h);
            Log(Loc.T($"{l.NameIn(G.Year)}: eingestiegen bis {ls.PeriodEnd}", $"{l.NameIn(G.Year)}: joined until {ls.PeriodEnd}"));
            return null;
        }

        // ===================================================================== Monatlich
        public static void Monthly()
        {
            if (!On) return;
            EnsureLeagues();
            foreach (var l in RealLeagues.All)
            {
                if (!S.Leagues.TryGetValue(l.Key, out var ls)) continue;
                // Periodenwechsel
                if (G.Year > ls.PeriodEnd)
                {
                    var t = ls.Tender;
                    int years = t?.Years ?? UnityEngine.Random.Range(2, 5);
                    ls.Holders.RemoveAll(h => h.EndYear < G.Year && !h.Mine || h.EndYear < G.Year - 1);
                    ls.PeriodStart = ls.PeriodEnd + 1; ls.PeriodEnd = ls.PeriodStart + years - 1;
                    if (ls.PeriodEnd < G.Year) { ls.PeriodStart = G.Year; ls.PeriodEnd = G.Year + years - 1; }
                    if (t != null && t.Resolved) ls.Holders.AddRange(t.Next.Select(h => { h.StartYear = ls.PeriodStart; h.EndYear = ls.PeriodEnd; return h; }));
                    else if (l.ActiveIn(G.Year)) AssignNpc(l, ls, ls.PeriodStart, ls.PeriodEnd, ls.Holders);
                    ls.Tender = null;
                }
                if (!l.ActiveIn(G.Year)) continue;
                // Ausschreibung im September des letzten Periodenjahres
                if (ls.Tender == null && ls.PeriodEnd == G.Year && G.Month >= 9) OpenTender(l, ls);
                if (ls.Tender != null && !ls.Tender.Resolved && G.Now >= ls.Tender.CloseWeek) Resolve(l, ls);
                // Freie Liga: NPC steigt mit der Zeit ein
                if (!Current(l).Any() && ls.PeriodEnd >= G.Year && G.Chance(0.04))
                    AssignNpc(l, ls, G.Year, ls.PeriodEnd, ls.Holders);
            }
            Payments();
        }

        static void Payments()
        {
            foreach (var l in RealLeagues.All)
            {
                var ls = StateOf(l); if (ls == null) continue;
                foreach (var h in ls.Holders.Where(x => x.Mine))
                {
                    bool active = h.StartYear <= G.Year && h.EndYear >= G.Year;
                    // Mindestgarantie des Vorjahres abrechnen
                    if (G.Month == 1 && h.MG > 0 && h.StartYear < G.Year && h.EndYear >= G.Year - 1)
                    {
                        double rest = h.MG - h.RoyYear;
                        if (rest > 0) { G.PayGame(rest, 7, "sport.mg"); h.PaidTotal += rest; }
                        h.RoyYear = 0;
                    }
                    if (!active) continue;
                    if (h.Fee > 0 && h.PaidYear < G.Year) { G.PayGame(h.Fee, 7, "sport.fee"); h.PaidTotal += h.Fee; h.PaidYear = G.Year; }
                    if (h.Royalty > 0)
                    {
                        double sum = 0;
                        foreach (var g in Covered(l))
                        {
                            long u = g.umsatzTotal;
                            if (h.LastUmsatz.TryGetValue(g.myID, out long last)) sum += Math.Max(0, u - last);
                            h.LastUmsatz[g.myID] = u;
                        }
                        double pay = sum * h.Royalty;
                        if (pay > 0) { G.PayGame(pay, 7, "sport.royalty"); h.RoyYear += pay; h.PaidTotal += pay; }
                    }
                }
            }
        }

        /// <summary>Eigene Spiele, die eine Lizenz gerade abdeckt.</summary>
        public static IEnumerable<gameScript> Covered(RealLeague l)
        {
            if (l.IsUnion) return G.AllGames.Where(g => g.isOnMarket && IsMine(g) && SportOf(g) == l.Sport && MineIn(l) != null);
            return G.AllGames.Where(g => g.isOnMarket && IsMine(g) && SportOf(g) == l.Sport && MineIn(l) != null);
        }

        // ===================================================================== Wirkung
        public static void ContributeDemand()
        {
            if (!On) return;
            int y = G.Year;
            var bySport = RealLeagues.All.Where(l => l.ActiveIn(y)).GroupBy(l => l.Sport).ToDictionary(x => x.Key, x => x.ToList());
            foreach (var g in G.AllGames)
            {
                if (!g.isOnMarket || g.inDevelopment) continue;
                string s = SportOf(g); if (s == null || !bySport.TryGetValue(s, out var leagues)) continue;
                int owner = OwnerOf(g);
                bool mine = owner == G.PlayerId;
                double boost = 0; bool any = false, excl = false;
                foreach (var l in leagues.Where(x => !x.IsUnion))
                {
                    if (!Holds(l, owner)) continue;
                    any = true;
                    var h = Current(l).FirstOrDefault(x => mine ? x.Mine : x.CompanyId == owner);
                    if (h != null && h.Excl) excl = true;
                    double reach = mine ? Reach(l, g) : ReachWorld(l);
                    double b = 0.6 * reach * l.Prestige / 10.0;
                    if (l.TournamentYear(y)) b *= 1.25;
                    if (l.Union != "") { var u = RealLeagues.Get(l.Union); if (u != null && u.ActiveIn(y) && !Holds(u, owner)) b *= 0.65; }
                    boost += b;
                }
                if (any)
                {
                    if (excl) boost *= 1.15;
                    Macro.Mul(g.myID, 1 + Math.Min(0.8, boost), Loc.T("Sportlizenzen", "Sports licenses"));
                    if (mine && !S.Licensed.Contains(g.myID)) S.Licensed.Add(g.myID);
                }
                else if (leagues.Any(l => !l.IsUnion && ExclusiveOther(l, owner))) Macro.Mul(g.myID, 0.85, Loc.T("Konkurrent hat Exklusivlizenz", "rival holds exclusive license"));
                else if (y >= 1995 && leagues.Any(l => !l.IsUnion && Current(l).Any())) Macro.Mul(g.myID, 0.93, Loc.T("ohne echte Lizenzen", "no real licenses"));
                if (mine && !any && y >= 2005 && S.Licensed.Contains(g.myID)) Macro.Mul(g.myID, 0.8, Loc.T("Lizenz abgelaufen (ausgelistet)", "license expired (delisted)"));
                if (mine && S.RosterUntil.TryGetValue(g.myID, out int until) && until >= G.Now) Macro.Mul(g.myID, 1.25, Loc.T("Kader-Update", "roster update"));
            }
        }

        /// <summary>Wertung: echte Namen zählen ab 1990 (über die Magazine oder direkt).</summary>
        public static double ReviewDelta(gameScript g, List<string> why)
        {
            if (!On || !g || G.Year < 1990) return 0;
            string s = SportOf(g); if (s == null) return 0;
            int owner = OwnerOf(g);
            var leagues = RealLeagues.All.Where(l => l.ActiveIn(G.Year) && l.Sport == s).ToList();
            var held = leagues.Where(l => !l.IsUnion && Holds(l, owner)).ToList();
            if (held.Count > 0)
            {
                double d = 1; why?.Add(Loc.T("echte Liga-Lizenz", "real league license"));
                bool union = held.Any(l => l.Union == "" || (RealLeagues.Get(l.Union) is RealLeague u && (!u.ActiveIn(G.Year) || Holds(u, owner))));
                if (union) { d += 1; why?.Add(Loc.T("echte Spielernamen", "real player names")); }
                else { d -= 0.5; why?.Add(Loc.T("Fantasienamen", "made-up player names")); }
                return d;
            }
            if (leagues.Any(l => !l.IsUnion && Current(l).Any())) { why?.Add(Loc.T("keine echten Namen", "no real names")); return -2; }
            return 0;
        }

        public static double MagPref(gameScript g, List<string> why) => ReviewDelta(g, why);

        // ===================================================================== Kader-Update
        public static bool CanRoster(gameScript g, out string why)
        {
            why = null;
            if (!On || !g || !IsMine(g) || !g.isOnMarket) { why = Loc.T("Nur für eigene Spiele im Handel.", "Only for own games on sale."); return false; }
            string s = SportOf(g);
            if (s == null || !RealLeagues.All.Any(l => l.Sport == s && !l.IsUnion && MineIn(l) != null)) { why = Loc.T("Dafür brauchst du eine Liga-Lizenz der Sportart.", "You need a league license for this sport."); return false; }
            if (S.RosterYear.TryGetValue(g.myID, out int yr) && yr == G.Year) { why = Loc.T("Dieses Jahr gab es schon ein Kader-Update.", "There was already a roster update this year."); return false; }
            return true;
        }

        public static double RosterCost(gameScript g) => Math.Round(Math.Max(20000 * Econ.Cpi() / Econ.Cpi(2000), 0.015 * (g.costs_entwicklung + g.costs_mitarbeiter)) / 100) * 100;

        public static string Roster(gameScript g)
        {
            if (!CanRoster(g, out string why)) return why;
            double c = RosterCost(g);
            if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.Pay(c, Book.UpdateProjects, "sport.roster");
            try { g.costs_updates += (long)c; g.AddHype(8); } catch { }
            S.RosterUntil[g.myID] = G.Now + 16; S.RosterYear[g.myID] = G.Year;
            Log(Loc.T($"Kader-Update für „{g.GetNameSimple()}“", $"Roster update for \"{g.GetNameSimple()}\""));
            return null;
        }

        static void Log(string s)
        {
            S.Log.Add(G.DateOf(G.Now) + ": " + s);
            if (S.Log.Count > 60) S.Log.RemoveAt(0);
        }
    }
}
