using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>Filmstudio (seit 1.18): Studiochef, Abteilungen, Verträge, Koproduktionen, Filmbibliothek, Rekorde.</summary>
    public static partial class Cinema
    {
        // ===================================================================== Studiochef
        public static Talent BossT() => C == null || C.Boss.TalentId < 0 ? null : Film.Tal(C.Boss.TalentId);
        public static IEnumerable<Talent> BossCandidates() => F.Talents.Where(t => (t.Role == 0 || t.Role == 4) && Film.Free(t));
        public static double BossSalary(Talent t) => Math.Round(Film.Fee(t) * 0.45 / 1e3) * 1e3 + 0.08e6 * CpiIdx;

        public static string StrategyName(int s)
        {
            switch (s)
            {
                case 1: return "Blockbuster";
                case 2: return Loc.T("Autorenkino & Preise", "Auteur films & awards");
                case 3: return Loc.T("Genre & Horror (günstig)", "Genre & horror (cheap)");
                case 4: return Loc.T("Familie & Animation", "Family & animation");
                case 5: return Loc.T("Spielmarken zuerst", "Game brands first");
                default: return Loc.T("Ausgewogen", "Balanced");
            }
        }

        public static string HireBoss(Talent t)
        {
            if (!Film.HasStudio) return Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this.");
            if (t == null || t.Role != 0 && t.Role != 4) return Loc.T("Studiochefs kommen aus Regie oder Produktion.", "Studio heads come from directing or producing.");
            if (!Film.Free(t)) return Loc.T($"{t.Name} ist gerade gebunden.", $"{t.Name} is currently booked.");
            double sal = BossSalary(t), sign = sal * 0.5;
            if (BossT() != null) sign += C.Boss.Salary * Math.Max(0, C.Boss.UntilWeek - G.Now) / 48.0 * 0.5;   // Abfindung für den Vorgänger
            if (!Film.Afford(sign)) return Need(sign);
            G.Pay(sign, Book.MiscExpense, "film.boss"); F.YearCost += sign;
            C.Boss = new FilmBoss { TalentId = t.Id, SinceWeek = G.Now, UntilWeek = G.Now + 4 * 48, Salary = sal, Strategy = C.Boss.Strategy, Mode = C.Boss.Mode == 0 ? 1 : C.Boss.Mode, SetAuto = C.Boss.SetAuto, BudgetYear = C.Boss.BudgetYear };
            News.Add(Loc.T($"{t.Name} übernimmt die Leitung von {Film.StudioName} (Vertrag bis {G.MonthYear(C.Boss.UntilWeek)}, {G.MoneyShort(sal)} im Jahr).", $"{t.Name} takes charge of {Film.StudioName} (contract until {G.MonthYear(C.Boss.UntilWeek)}, {G.MoneyShort(sal)} a year)."), News.Own, G.PlayerId, true);
            return null;
        }

        public static double FireCost() => BossT() == null ? 0 : C.Boss.Salary * Math.Max(0, C.Boss.UntilWeek - G.Now) / 48.0 * 0.5;
        public static string FireBoss()
        {
            var t = BossT(); if (t == null) return Loc.T("Der Chefposten ist frei.", "The top job is vacant.");
            double c = FireCost();
            if (!Film.Afford(c)) return Need(c);
            G.Pay(c, Book.Severance, "film.boss");
            News.Add(Loc.T($"{t.Name} verlässt {Film.StudioName}.", $"{t.Name} leaves {Film.StudioName}."), News.Own, G.PlayerId, true);
            C.Boss = new FilmBoss { Strategy = C.Boss.Strategy, BudgetYear = C.Boss.BudgetYear, SetAuto = C.Boss.SetAuto };
            return null;
        }

        static void BossMonthly()
        {
            var b = C.Boss; var t = BossT(); if (t == null) return;
            double m = b.Salary / 12.0;
            G.Pay(m, Book.MiscExpense, "film.boss"); F.YearCost += m;
            if (G.Now >= b.UntilWeek)
            {
                // Vertrag läuft aus: verlängert automatisch zum aktuellen Marktpreis, außer das Studio steht schlecht da
                if (F.Studio.Reputation < 25 && G.Chance(0.5)) { News.Add(Loc.T($"{t.Name} verlängert den Vertrag bei {Film.StudioName} nicht.", $"{t.Name} doesn't renew at {Film.StudioName}."), News.Own, G.PlayerId, true); C.Boss = new FilmBoss { Strategy = b.Strategy, BudgetYear = b.BudgetYear }; return; }
                b.Salary = Math.Max(b.Salary, BossSalary(t)); b.UntilWeek = G.Now + 4 * 48;
                News.Add(Loc.T($"{t.Name} verlängert bei {Film.StudioName} bis {G.MonthYear(b.UntilWeek)} ({G.MoneyShort(b.Salary)} im Jahr).", $"{t.Name} extends at {Film.StudioName} until {G.MonthYear(b.UntilWeek)} ({G.MoneyShort(b.Salary)} a year)."), News.Own, G.PlayerId);
            }
            if (b.Mode == 0 || G.Now - b.LastPitch < 10 || State.S.Decisions.Any(d => d.Type == "film_boss")) return;
            double left = b.BudgetYear - b.SpentYear;
            if (left <= 0.5e6 * CpiIdx || Film.OwnRunning >= Film.Capacity && AnimRunning >= AnimSlots) return;
            var p = AutoPackage(b.Strategy, left);
            if (p == null || Check(p) != null) return;
            b.LastPitch = G.Now;
            if (b.Mode == 2) { double cost = Total(p); if (Start(p) == null) { b.SpentYear += cost; b.Films++; Log(Loc.T($"{t.Name} startet „{Adaptations.All.Last().Title}“", $"{t.Name} starts \"{Adaptations.All.Last().Title}\"")); } return; }
            var f = Predict(p);
            C.Pending = p;
            var de = Decisions.Push("film_boss", Loc.T("Filmvorschlag: ", "Film proposal: ") + p.Title,
                Loc.T($"{t.Name} möchte „{p.Title}“ drehen: {GenreName(p.Genre)}, {Adaptations.FormatName(p.Format)}, {Adaptations.LevelName(p.Level)}.\n{PackageText(p)}\n\nKosten insgesamt etwa {G.MoneyShort(f.Cost)}, sofort {G.MoneyShort(Upfront(p))}. Erwartet: Kritik {f.QLow:0}–{f.QHigh:0} %, Einspiel {G.MoneyShort(f.GLow)} bis {G.MoneyShort(f.GHigh)}, Ergebnis {G.MoneyShort(f.PLow)} bis {G.MoneyShort(f.PHigh)}.",
                      $"{t.Name} wants to shoot \"{p.Title}\": {GenreName(p.Genre)}, {Adaptations.FormatName(p.Format)}, {Adaptations.LevelName(p.Level)}.\n{PackageText(p)}\n\nTotal cost about {G.MoneyShort(f.Cost)}, {G.MoneyShort(Upfront(p))} now. Expected: critics {f.QLow:0}–{f.QHigh:0}%, gross {G.MoneyShort(f.GLow)} to {G.MoneyShort(f.GHigh)}, result {G.MoneyShort(f.PLow)} to {G.MoneyShort(f.PHigh)}."),
                Loc.T("Genehmigen", "Approve"), Loc.T("Genehmigen, aber eine Nummer kleiner", "Approve, but one size smaller"), Loc.T("Ablehnen", "Decline"));
            if (de != null) de.ExpireWeek = G.Now + 8;
        }

        static void OnBoss(Decision d, int opt)
        {
            var p = C?.Pending; if (C != null) C.Pending = null;
            if (p == null || opt == 2) return;
            if (opt == 1) p.Level = Math.Max(0, p.Level - 1);
            double cost = Total(p);
            string e = Start(p);
            if (e != null) { News.Add(Loc.T($"Der Filmvorschlag „{p.Title}“ scheitert: {e}", $"The film proposal \"{p.Title}\" falls through: {e}"), News.Own, G.PlayerId, true); return; }
            C.Boss.SpentYear += cost; C.Boss.Films++;
        }

        public static string PackageText(FilmPackage p)
        {
            var l = new List<string> { Loc.T("Regie: ", "Director: ") + Film.TalName(p.Director), Loc.T("Drehbuch: ", "Writer: ") + Film.TalName(p.Writer) };
            if (Reboots(p)) l.Insert(0, Loc.T("Neustart der Marke", "Reboot of the brand"));
            var leads = p.Cast.Where(c => c.Kind == 0).Select(c => Film.TalName(c.Id)).ToList();
            if (leads.Count > 0) l.Add(Loc.T("Hauptrollen: ", "Leads: ") + string.Join(", ", leads));
            int sup = p.Cast.Count(c => c.Kind > 0); if (sup > 0) l.Add(Loc.T($"dazu {sup} weitere Rollen", $"plus {sup} more roles"));
            if (p.Composer >= 0) l.Add(Loc.T("Musik: ", "Music: ") + Film.TalName(p.Composer));
            return string.Join(" · ", l);
        }

        // ===================================================================== Automatische Zusammenstellung
        static readonly int[][] StratGenres = { null, new[] { 0, 1, 2, 3, 4 }, new[] { 6, 13, 9, 7 }, new[] { 8, 7, 5, 9 }, new[] { 11, 12, 3, 1 }, null };

        /// <summary>Studiochef stellt ein Paket zusammen: Stoff, Größe, Team und Besetzung nach Strategie und Geld.</summary>
        public static FilmPackage AutoPackage(int strategy, double maxTotal)
        {
            var want = StratGenres[G.Clamp(strategy, 0, 5)];
            var cands = new List<KeyValuePair<double, FilmPackage>>();
            double GenreBonus(int g) => want == null ? GenrePop(g) * 10 : want.Contains(g) ? 25 : -15;
            foreach (var s in MyScripts(true).Concat(MarketScripts()).Take(24)) cands.Add(Kv((s.Quality * 0.55 + s.Commercial * 0.45) + GenreBonus(s.Genre) + (s.Owned ? 12 : 0), new FilmPackage { Src = 1, ScriptId = s.Id }));
            foreach (var b in UsableBrands().Where(b => b.Entries > 0 && b.Strength >= 45 && Wear(b) < 12 && G.Now - b.LastWeek > 60 && !Adaptations.All.Any(a => a.BrandId == b.Id && a.Status == 1))) cands.Add(Kv(BrandPull(b) + 12 + GenreBonus(b.Genre), new FilmPackage { Src = 3, BrandId = b.Id }));
            foreach (var b in UsableBrands().Where(b => b.Entries > 0 && b.Strength >= 45 && !Adaptations.All.Any(a => a.BrandId == b.Id && a.Status == 1)))
            {
                // Auserzählt oder zuletzt enttäuschend, und lange genug her: von vorn anfangen
                var rb = new FilmPackage { Src = 3, BrandId = b.Id, Reboot = true }; var ripe = RipeFor(rb);
                if (ripe != null && ripe.Over >= 2 && (Wear(b) >= 5 || ripe.Last.Audience < 60)) cands.Add(Kv(BrandPull(b, NewLine) + 12 + GenreBonus(b.Genre), rb));
            }
            foreach (var pr in MyProps().Where(x => (BrandByProp(x.Key)?.Entries ?? 0) == 0 && CanFilm(x.Key, 1) && !Adaptations.All.Any(a => a.PropKey == x.Key && a.Status == 1))) cands.Add(Kv(pr.Strength + GenreBonus(pr.Genre) + (PublicDomain(pr) ? -14 : 15), new FilmPackage { Src = 2, PropKey = pr.Key }));
            if (strategy == 5 || strategy == 0 || strategy == 1)
                foreach (var ip in Adaptations.MyIps().Where(x => Adaptations.IpScore(x) >= 45 && !Adaptations.All.Any(a => a.IpGameId == x.myID && a.Status == 1)).Take(12)) cands.Add(Kv(Adaptations.IpScore(ip) + (strategy == 5 ? 45 : 0) + (G.Year < 2016 ? -15 : 8), new FilmPackage { Src = 0, IpId = ip.myID }));
            var top = cands.OrderByDescending(x => x.Key).Take(5).ToList();
            if (top.Count == 0) return null;
            var p = top[UnityEngine.Random.Range(0, Math.Min(3, top.Count))].Value;
            p.Genre = DefaultGenre(p);
            p.Tone = Gen(p.Genre).Tone;
            p.Format = strategy == 4 && (AnimSlots > AnimRunning || G.Chance(0.3)) || p.Genre == 11 && AnimSlots > AnimRunning ? 1 : 0;
            if (p.Src == 0 && G.Year < Adaptations.FormatFrom[p.Format]) p.Format = 0;
            if (Film.OwnRunning >= Film.Capacity) p.Format = 1;
            for (int s = Styles.Length - 1; s >= 0; s--) if (StyleOk(s)) { p.Style = Enumerable.Range(0, Styles.Length).Where(StyleOk).OrderByDescending(i => Lerp(Styles[i].Pop, G.YearF)).First(); break; }
            var locs = Enumerable.Range(0, Locs.Length).Where(i => LocOk(i, out _)).OrderByDescending(i => (Locs[i].Good.Contains(p.Genre) ? 3 : 0) + Locs[i].Q - Locs[i].Cost * 4 - Locs[i].Risk).ToList();
            p.Loc = locs.FirstOrDefault();
            p.Fidelity = 2; p.China = G.Year >= ChinaFrom ? 1 : 0;
            int lo = 0, hi = strategy == 2 || strategy == 3 ? 1 : 4;
            for (int lvl = hi; lvl >= lo; lvl--)
            {
                p.Level = lvl; p.Mkt = lvl == 0 ? 1 : lvl >= 3 ? 3 : 2;
                AutoCast(p);
                if (Total(p) <= maxTotal && Film.Afford(Upfront(p))) { p.Title = DefaultTitle(p); return p; }
            }
            return null;
        }
        static KeyValuePair<double, FilmPackage> Kv(double s, FilmPackage p) => new KeyValuePair<double, FilmPackage>(s + G.Rand(0, 12), p);

        /// <summary>Beste freie Leute für ein Paket, die zum Budget passen. Bestehende Auswahl bleibt, wenn <paramref name="keep"/> gesetzt ist.</summary>
        public static void AutoCast(FilmPackage p, bool keep = false)
        {
            bool anim = Animated(p);
            if (!keep) { p.Director = p.Writer = p.Composer = p.Producer = -1; p.Cast.Clear(); }
            double b = Budget(p);
            int Best(int role, double maxFee, HashSet<int> not)
            {
                Talent best = null; double bs = -1e9;
                foreach (var t in F.Talents)
                {
                    if (t.Role != role || not != null && not.Contains(t.Id) || p.Out.Contains(t.Id) || !Film.Free(t) || t.Id == C.Boss.TalentId && role != 0) continue;
                    double fee = FeeOf(t.Id, role == 2 ? 0 : -1, anim && role == 2); if (fee > maxFee) continue;
                    double s = (role == 2 ? t.Skill * 0.6 + t.Fame * 0.9 : t.Skill * 1.2 + t.Fame * 0.2) + Fit(t.Id, p.Genre, anim) * 16 - fee / Math.Max(1, maxFee) * 8 + G.Rand(0, 14);
                    if (role == 0 && anim && !Film.TagsOf(t).Contains("V")) s -= 40;
                    if (s > bs) { bs = s; best = t; }
                }
                // Winziges Budget: notfalls das günstigste freie Talent
                if (best == null && not == null) best = F.Talents.Where(t => t.Role == role && Film.Free(t) && (role != 2 || Fit(t.Id, p.Genre, anim) > 0)).OrderBy(Film.Fee).FirstOrDefault();
                return best?.Id ?? -1;
            }
            var br = p.Src == 3 ? Brand(p.BrandId) : p.Src == 2 ? BrandByProp(p.PropKey) : null;
            if (p.Director < 0) p.Director = Best(0, b * 0.10, null);
            var sp = p.Src == 1 ? Script(p.ScriptId) : null;
            if (p.Writer < 0 && sp != null && sp.WriterId >= 0) p.Writer = sp.WriterId;
            if (p.Writer < 0) p.Writer = Best(1, b * 0.045, null);
            if (p.Composer < 0) p.Composer = Best(3, b * 0.03, null);
            if (p.Producer < 0) p.Producer = Best(4, b * 0.035, null);
            var used = new HashSet<int>(p.Cast.Select(c => c.Id));
            if (Reboots(p)) foreach (var c in CastOf(LastOf(p)).Where(c => c.Kind == 0)) used.Add(c.Id);   // Neustart: neue Gesichter
            // Fortsetzung: Wer beim Vorgänger dabei war, spielt wieder mit. Beim Auffüllen von Hand bleiben Gestrichene draußen.
            var prev = keep || Reboots(p) ? null : LastOf(p);
            if (prev != null)
            {
                p.PrevId = prev.Id;
                foreach (var c in CastOf(prev))
                {
                    int kind = c.Kind; var t = Film.Tal(c.Id);
                    if (t == null || used.Contains(c.Id) || kind == 0 && !Film.Free(t) || Count(p, kind) >= (kind == 0 ? MaxLead : kind == 1 ? MaxSupport : MaxCameo)) continue;
                    if (FeeOf(c.Id, 0, anim) > b * (kind == 0 ? 0.16 : kind == 1 ? 0.05 : 0.2)) continue;      // inzwischen zu teuer für diese Größe
                    p.Cast.Add(new CastSlot { Id = c.Id, Kind = kind }); used.Add(c.Id);
                }
            }
            if (br != null && !Reboots(p)) foreach (int id in StarsOf(br, LineOf(p))) if (!used.Contains(id) && !p.Out.Contains(id) && Film.Free(Film.Tal(id)) && Count(p, 0) < MaxLead) { p.Cast.Add(new CastSlot { Id = id, Kind = 0 }); used.Add(id); }
            foreach (int bid in p.TeamUp) { var tb = Brand(bid); if (tb == null) continue; foreach (int id in tb.Stars.Take(1)) if (!used.Contains(id) && Film.Free(Film.Tal(id)) && Count(p, 0) < MaxLead) { p.Cast.Add(new CastSlot { Id = id, Kind = 0 }); used.Add(id); } }
            int leads = p.TeamUp.Count > 0 || p.Level == 4 ? MaxLead : 1 + (p.Level + 1) / 2, sup = 2 + p.Level * 2, cam = p.Level >= 3 ? 2 : 0;
            while (Count(p, 0) < leads) { int id = Best(2, b * (Count(p, 0) == 0 ? 0.16 : 0.08), used); if (id < 0) break; p.Cast.Add(new CastSlot { Id = id, Kind = 0 }); used.Add(id); }
            if (Count(p, 0) == 0 && !anim) { int id = Best(2, 0, null); if (id >= 0 && used.Add(id)) p.Cast.Add(new CastSlot { Id = id, Kind = 0 }); }
            while (Count(p, 1) < sup) { int id = Best(2, b * 0.05, used); if (id < 0) break; p.Cast.Add(new CastSlot { Id = id, Kind = 1 }); used.Add(id); }
            while (Count(p, 2) < cam) { int id = Best(2, b * 0.2, used); if (id < 0) break; p.Cast.Add(new CastSlot { Id = id, Kind = 2 }); used.Add(id); }
        }

        // ===================================================================== Abteilungen: 0 Animation, 1 Effekte, 2 Verleih
        public static readonly int[] DeptFrom = { 1985, 1985, 1985 };
        public static string DeptName(int d) => d == 0 ? Loc.T("Animationsabteilung", "Animation department") : d == 1 ? Loc.T("Effektstudio", "Effects studio") : Loc.T("Verleih & Vertrieb", "Distribution");
        public static int AnimSlots => C.Anim * Film.SlotsPerLevel;
        public static int DeptLevel(int d) => d == 0 ? C.Anim : d == 1 ? C.Vfx : C.Dist;
        static readonly double[][] DeptCostT = { new[] { 9e6, 28e6, 70e6 }, new[] { 7e6, 24e6, 65e6 }, new[] { 12e6, 40e6, 110e6 } };
        static readonly double[][] DeptRun = { new[] { 0.22e6, 0.6e6, 1.4e6 }, new[] { 0.18e6, 0.5e6, 1.25e6 }, new[] { 0.2e6, 0.55e6, 1.3e6 } };
        public static double DeptUpgradeCost(int d) => DeptLevel(d) >= 3 ? 0 : DeptCostT[d][DeptLevel(d)] * CpiIdx * Era;
        public static double DeptMonthly(int d) => DeptLevel(d) <= 0 ? 0 : DeptRun[d][DeptLevel(d) - 1] * CpiIdx * Era;

        public static string UpgradeDept(int d)
        {
            if (!Film.HasStudio) return Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this.");
            if (DeptLevel(d) >= 3) return Loc.T("Voll ausgebaut.", "Fully expanded.");
            double c = DeptUpgradeCost(d);
            if (!Film.Afford(c)) return Need(c);
            G.Pay(c, Book.MiscExpense, "film.dept.build"); F.YearCost += c; F.Studio.Invested += c;
            if (d == 0) C.Anim++; else if (d == 1) C.Vfx++; else C.Dist++;
            News.Add(Loc.T($"{Film.StudioName}: {DeptName(d)} auf Stufe {DeptLevel(d)}.", $"{Film.StudioName}: {DeptName(d)} at level {DeptLevel(d)}."), News.Own, G.PlayerId, true);
            return null;
        }

        public static string CloseDept(int d)
        {
            if (DeptLevel(d) <= 0) return Loc.T("Gibt es nicht.", "Doesn't exist.");
            if (d == 0 && AnimRunning > 0) return Loc.T("Dort läuft noch ein Projekt.", "A project is still running there.");
            if (d == 0) { C.Anim = 0; C.AnimHead = -1; C.AnimXp *= 0.5; } else if (d == 1) { C.Vfx = 0; C.VfxXp *= 0.5; } else C.Dist = 0;
            return null;
        }

        public static string SetAnimHead(Talent t)
        {
            if (C.Anim <= 0) return Loc.T("Erst eine Animationsabteilung gründen.", "Found an animation department first.");
            if (t == null) { C.AnimHead = -1; return null; }
            double c = Film.Fee(t) * 0.25;
            if (!Film.Afford(c)) return Need(c);
            G.Pay(c, Book.MiscExpense, "film.dept"); F.YearCost += c;
            C.AnimHead = t.Id;
            News.Add(Loc.T($"{t.Name} leitet jetzt die Animationsabteilung von {Film.StudioName}.", $"{t.Name} now runs the animation department of {Film.StudioName}."), News.Own, G.PlayerId, true);
            return null;
        }
        public static double AnimHeadMonthly() { var t = Film.Tal(C.AnimHead); return t == null || C.Anim <= 0 ? 0 : Film.Fee(t) * 0.3 / 12.0; }

        /// <summary>Freie Kapazität verdient mit Aufträgen anderer Studios Geld und sammelt Erfahrung.</summary>
        public static double JobIncome(int d)
        {
            int l = DeptLevel(d); if (l <= 0 || d == 2) return 0;
            double idle = d == 0 ? G.Clamp((AnimSlots - AnimRunning) / (double)AnimSlots, 0, 1) : Adaptations.All.Any(a => a.Own && a.Status == 1 && a.Format == 0 && UsesVfx(a.Genre)) ? 0.45 : 1;
            double xp = d == 0 ? C.AnimXp : C.VfxXp;
            double demand = d == 1 ? (G.YearF < 1993 ? 0.8 : G.YearF < 2005 ? 1.1 : 1.0) : G.YearF < 1990 ? 0.9 : 1.05;
            return DeptMonthly(d) * (0.55 + xp / 100.0 * 1.15) * demand * idle;
        }

        static void DeptMonthlyRun()
        {
            for (int d = 0; d < 3; d++)
            {
                double c = DeptMonthly(d) + (d == 0 ? AnimHeadMonthly() : 0);
                if (c > 0) { G.Pay(c, Book.MiscExpense, "film.dept"); F.YearCost += c; C.DeptCostYear += c; }
                bool jobs = d == 0 ? C.AnimJobs : d == 1 && C.VfxJobs;
                if (!jobs || DeptLevel(d) <= 0) continue;
                double inc = JobIncome(d) * G.Rand(0.75, 1.2);
                if (inc > 0) { G.Earn(inc, Book.MiscIncome, "film.jobs"); F.YearIncome += inc; C.JobsYear += inc; C.JobsTotal += inc; }
                if (d == 0) C.AnimXp = Math.Min(100, C.AnimXp + 0.12 * DeptLevel(0)); else C.VfxXp = Math.Min(100, C.VfxXp + 0.14 * DeptLevel(1));
            }
        }

        // ===================================================================== Exklusivverträge
        public static double DealFee(Talent t) => Film.Fee(t) * 0.78;
        public static double DealRetainer(Talent t, int films) => DealFee(t) * films * 0.12;

        /// <summary>Vertrag über mehrere Filme: Gage eingefroren und 22 % günstiger, dafür 12 % der Summe sofort.</summary>
        public static string SignDeal(Talent t, int films)
        {
            if (!Film.HasStudio) return Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this.");
            if (t == null) return Loc.T("Wähle jemanden.", "Pick someone.");
            if (DealOf(t.Id) != null) return Loc.T($"{t.Name} steht schon unter Vertrag.", $"{t.Name} is already under contract.");
            if (C.Deals.Count(d => DealOf(d.TalentId) == d) >= 25) return Loc.T("Höchstens 25 Verträge gleichzeitig.", "At most 25 contracts at a time.");
            if (F.Studio.Reputation < t.Fame * 0.35 - 6 && BossT() == null) return Loc.T($"{t.Name} traut deinem Studio noch keinen langen Vertrag zu (Ruf zu niedrig).", $"{t.Name} doesn't trust your studio with a long contract yet (reputation too low).");
            double c = DealRetainer(t, films);
            if (!Film.Afford(c)) return Need(c);
            G.Pay(c, Book.MiscExpense, "film.talent"); F.YearCost += c;
            C.Deals.RemoveAll(d => d.TalentId == t.Id);
            C.Deals.Add(new TalentDeal { TalentId = t.Id, Films = films, Fee = DealFee(t), Paid = c, SignWeek = G.Now, UntilWeek = G.Now + films * 100 });
            News.Add(Loc.T($"{t.Name} unterschreibt bei {Film.StudioName} für {films} Filme.", $"{t.Name} signs with {Film.StudioName} for {films} films."), News.Own, G.PlayerId, true);
            return null;
        }

        // ===================================================================== Koproduktion
        public class CoOffer { public string Name; public double Max, Reach; }
        public static string FundName() => Loc.T("Private Investoren (Filmfonds)", "Private investors (film fund)");
        static double CoReach(string name) { var p = Adaptations.PartnerByName(name); return p != null ? Math.Min(1.05, p.Reach + 0.04) : 0; }

        /// <summary>Wer steigt mit wie viel ein? Große Studios wollen Zugkraft sehen, Investoren nehmen fast alles.</summary>
        public static List<CoOffer> CoOffers(FilmPackage p)
        {
            double score = StrengthOf(p) * 0.45 + Film.EnsemblePower(p.Cast) * 22 + (Film.Tal(p.Director)?.Fame ?? 30) * 0.15 + F.Studio.Reputation * 0.25;
            var l = new List<CoOffer> { new CoOffer { Name = FundName(), Max = G.Clamp(0.2 + F.Studio.Reputation / 400.0, 0.2, 0.4) } };
            foreach (var x in Adaptations.PartnersFor(p.Format).OrderByDescending(x => x.Reach))
            {
                double max = G.Clamp((score - (22 + x.Q * 38) + 18) / 60.0, 0, 0.5);
                if (max >= 0.1) l.Add(new CoOffer { Name = x.Name, Max = Math.Floor(max * 20) / 20.0, Reach = x.Reach });
            }
            return l;
        }

        // ===================================================================== Filmbibliothek
        static double MediaFactor(double y) => y < 1998 ? 0.85 : y < 2010 ? 1.2 : y < 2018 ? 0.9 : 1.1;

        /// <summary>Jahreseinnahme eines fertig ausgewerteten eigenen Films oder einer Serie.</summary>
        public static double LibIncome(Adaptation a)
        {
            if (!a.Own || a.Status != 2 || a.InRun || a.Ver < 112 || a.Quality < 0) return 0;
            bool film = a.Format <= 1;
            if (film && a.Window < 4) return 0;
            return LibAt(a, a.Gross, G.Now);
        }
        /// <summary>Bibliothekseinnahmen im Jahr ab einer bestimmten Woche.</summary>
        static double LibAt(Adaptation a, double gross, int week)
        {
            double yrs = (week - a.ReleaseWeek) / 48.0;
            double b = a.Format <= 1 ? gross * 0.009 : a.Budget * 0.03;
            return b * (0.5 + a.Audience / 100.0) * (a.Cult ? 2 : 1) * (a.FestWin ? 1.15 : 1) * Math.Max(0.25, Math.Pow(0.93, yrs)) * MediaFactor(week == G.Now ? G.YearF : week / 48.0) * (1 - a.CoShare) * (1 - a.Royalty);
        }
        public static double PackIncome(LibPack p) => p.Income * Math.Max(0.5, Math.Pow(0.975, G.Year - p.Year)) * (Econ.Cpi() / Econ.Cpi(p.Year)) * MediaFactor(G.YearF) / MediaFactor(p.Year);
        public static double LibraryIncome() => (Adaptations.All.Sum(LibIncome) + C.Packs.Sum(PackIncome)) * (1 + C.Dist * 0.06);
        public static double LibraryValue() => LibraryIncome() * 9;
        public static int LibraryTitles() => Adaptations.All.Count(a => LibIncome(a) > 0) + C.Packs.Sum(p => p.Titles);
        public static bool Licensed => C.LibLicUntil >= G.Now;

        public class PackDef { public string Key, De, En; public int From, To, Titles; public double Price, Yield; }
        // Preis in Mio. $ von 2020, Rendite pro Jahr
        public static readonly PackDef[] PackDefs =
        {
            P("rko", "RKO-Klassiker", "RKO classics", 1985, 1988, 740, 130, 0.105), P("aip", "American International Pictures", "American International Pictures", 1985, 1990, 500, 65, 0.11),
            P("mgm86", "MGM-Altbestand bis 1986", "MGM back catalogue to 1986", 1986, 1989, 2200, 1500, 0.09), P("newworld", "New World Pictures", "New World Pictures", 1987, 1992, 250, 55, 0.115),
            P("delaurentiis", "De Laurentiis Entertainment", "De Laurentiis Entertainment", 1988, 1993, 60, 26, 0.115), P("cannon", "Cannon Films", "Cannon Films", 1989, 1994, 120, 38, 0.115),
            P("vestron", "Vestron Pictures", "Vestron Pictures", 1990, 1994, 110, 42, 0.115), P("hammer", "Hammer Films", "Hammer Films", 1990, 2007, 295, 40, 0.11),
            P("shaw", "Shaw Brothers", "Shaw Brothers", 1990, 2000, 760, 85, 0.105), P("orion", "Orion Pictures", "Orion Pictures", 1991, 1997, 750, 480, 0.10), P("hemdale", "Hemdale", "Hemdale", 1992, 1997, 70, 32, 0.12),
            P("goldwyn", "Samuel Goldwyn Company", "Samuel Goldwyn Company", 1994, 1997, 850, 180, 0.10), P("carolco", "Carolco", "Carolco", 1996, 2000, 45, 88, 0.12), P("polygram", "PolyGram Filmed Entertainment", "PolyGram Filmed Entertainment", 1998, 2000, 1000, 370, 0.105),
            P("artisan", "Artisan Entertainment", "Artisan Entertainment", 2001, 2004, 6700, 250, 0.10), P("kirch", "Filmpaket aus dem Kirch-Nachlass", "Film package from the Kirch estate", 2002, 2006, 1500, 230, 0.105),
            P("miramax", "Miramax-Bibliothek", "Miramax library", 2010, 2015, 700, 740, 0.095), P("weinstein", "Weinstein-Bibliothek", "Weinstein library", 2018, 2021, 277, 290, 0.10), P("mgm", "MGM-Bibliothek", "MGM library", 2019, 2022, 4000, 5200, 0.085),
        };
        static PackDef P(string k, string de, string en, int f, int t, int n, double pr, double y) => new PackDef { Key = k, De = de, En = en, From = f, To = t, Titles = n, Price = pr * 1e6, Yield = y };
        public static double PackPrice(PackDef d) => d.Price * CpiIdx * (G.YearF < 1995 ? 0.7 : 1);
        public static IEnumerable<PackDef> PackOffers() => PackDefs.Where(d => G.Year >= d.From && G.Year <= d.To && !C.Packs.Any(p => p.Key == d.Key));

        public static string BuyPack(PackDef d)
        {
            if (!Film.HasStudio) return Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this.");
            if (d == null || !PackOffers().Contains(d)) return Loc.T("Steht nicht mehr zum Verkauf.", "No longer for sale.");
            double c = PackPrice(d);
            if (!Film.Afford(c)) return Need(c);
            G.Pay(c, Book.MiscExpense, "film.library.buy"); F.Studio.Invested += c;
            C.Packs.Add(new LibPack { Key = d.Key, Name = Loc.De ? d.De : d.En, Titles = d.Titles, Year = G.Year, Price = c, Income = c * d.Yield });
            News.Add(Loc.T($"{Film.StudioName} kauft die Filmbibliothek „{d.De}“ ({d.Titles} Titel) für {G.MoneyShort(c)}.", $"{Film.StudioName} buys the film library \"{d.En}\" ({d.Titles} titles) for {G.MoneyShort(c)}."), News.Own, G.PlayerId, true);
            return null;
        }

        public static double PackSale(LibPack p) => PackIncome(p) * 7.5;
        public static string SellPack(LibPack p)
        {
            if (p == null || !C.Packs.Contains(p)) return Loc.T("Nicht vorhanden.", "Not available.");
            double v = PackSale(p); C.Packs.Remove(p);
            G.Earn(v, Book.MiscIncome, "film.library.buy"); F.YearIncome += v;
            return null;
        }

        public static double LibLicenceOffer() => LibraryIncome() * 2.65;
        public static string LibLicenceBuyer() => G.Year >= 2013 ? "Netflix" : G.Year >= 2006 ? Loc.T("ein Onlinedienst", "an online service") : Loc.T("eine Senderkette", "a TV network");
        /// <summary>Gesamte Bibliothek drei Jahre exklusiv vergeben: Geld sofort, danach drei Jahre keine Bibliothekseinnahmen.</summary>
        public static string LicenseLibrary()
        {
            if (Licensed) return Loc.T("Die Bibliothek ist schon vergeben.", "The library is already licensed.");
            double v = LibLicenceOffer(); if (v < 1000) return Loc.T("Dafür ist die Bibliothek noch zu klein.", "The library is still too small for that.");
            G.Earn(v, Book.MiscIncome, "film.library"); F.YearIncome += v; C.LibYear += v; C.LibTotal += v;
            C.LibLicUntil = G.Now + 3 * 48; C.LibLicTo = LibLicenceBuyer();
            News.Add(Loc.T($"Bibliotheksdeal: {C.LibLicTo} zahlt {G.MoneyShort(v)} für drei Jahre deiner Filme.", $"Library deal: {C.LibLicTo} pays {G.MoneyShort(v)} for three years of your films."), News.Own, G.PlayerId, true);
            return null;
        }

        static void LibraryMonthly()
        {
            if (Licensed) return;
            double y = LibraryIncome(), m = y / 12.0;
            if (m < 1) return;
            foreach (var a in Adaptations.All) { double x = LibIncome(a) / 12.0; if (x > 0) { a.LibIncome += x; a.Income += x; } }
            G.Earn(m, Book.MiscIncome, "film.library"); F.YearIncome += m; C.LibYear += m; C.LibTotal += m;
        }

        // ------------------------------------------------------------ Wiederaufführung
        public static bool CanReissue(Adaptation a, out string why)
        {
            why = null;
            if (!a.Own || a.Format > 1 || a.Status != 2 || a.Window < 4) { why = Loc.T("Nur eigene, fertig ausgewertete Kinofilme.", "Only own films that finished their run."); return false; }
            if (G.Now - a.ReleaseWeek < 8 * 48) { why = Loc.T("Frühestens acht Jahre nach dem Start.", "Eight years after release at the earliest."); return false; }
            if (a.LastReissue >= 0 && G.Now - a.LastReissue < 8 * 48) { why = Loc.T("Die letzte Neuauflage ist noch zu frisch.", "The last re-release is too recent."); return false; }
            return true;
        }
        public static double ReissueCost(Adaptation a) => Math.Max(0.35e6 * CpiIdx, a.Budget * (Econ.Cpi() / Econ.Cpi(a.ReleaseWeek / 48.0)) * 0.02);
        public static string ReissueName() => G.Year >= 2010 ? Loc.T("Jubiläumsfassung (4K & 3D)", "Anniversary edition (4K & 3D)") : G.Year >= 1997 ? "Director's Cut" : Loc.T("Wiederaufführung", "Re-release");
        public static string Reissue(Adaptation a)
        {
            if (!CanReissue(a, out string why)) return why;
            double c = ReissueCost(a); if (!Film.Afford(c)) return Need(c);
            Adaptations.OwnCost(a, c, "film.library");
            double nom = a.Gross * (Econ.Cpi() / Econ.Cpi(a.ReleaseWeek / 48.0));
            double g = nom * G.Clamp((a.Audience - 45) / 100.0, 0.01, 0.5) * 0.18 * (a.Cult ? 2.2 : 1) * G.Rand(0.7, 1.4);
            double mine = g * 0.6 * (1 - a.CoShare) * (1 - a.Royalty);
            G.Earn(mine, Book.MiscIncome, "film.library"); F.YearIncome += mine; a.Income += mine; a.LibIncome += mine; a.LastReissue = G.Now;
            var b = Brand(a.BrandId); if (b != null) b.Strength = Math.Min(100, b.Strength + 3);
            string t = Loc.T($"{ReissueName()} von „{a.Title}“ spielt {G.MoneyShort(g)} ein.", $"{ReissueName()} of \"{a.Title}\" grosses {G.MoneyShort(g)}.");
            a.Log.Add(G.MonthYear(G.Now) + ": " + t); News.Add(t, News.Own, G.PlayerId, true);
            return null;
        }

        // ===================================================================== Marken nach dem Start
        public static void OnPremiere(Adaptation a)
        {
            if (C == null) return;
            if (a.Format == 1 || a.Format == 3) C.AnimXp = Math.Min(100, C.AnimXp + (a.Dept ? 9 : 4));
            else if (UsesVfx(a.Genre) && C.Vfx > 0) C.VfxXp = Math.Min(100, C.VfxXp + 6);
            if (!a.Original) return;
            var b = Brand(a.BrandId) ?? BrandByProp(a.PropKey);
            var pr = RealFilms.FindProp(a.PropKey);
            if (b == null)
            {
                b = new FilmBrand { Id = C.BrandNext++, Genre = a.Genre, PropKey = a.PropKey, Name = pr != null ? pr.Name : a.SetName != "" ? a.SetName : a.PartOf < 0 ? a.Title.Replace(Loc.T(" – Teil 1", " – Part One"), "") : a.IpName, Strength = pr != null ? pr.Strength : a.Strength * 0.5 };
                C.Brands.Add(b);
            }
            a.BrandId = b.Id; a.IpName = b.Name;
            foreach (var x in Adaptations.All) if (x.PartOf == a.Id) { if (!x.Plan) x.Src = 3; x.BrandId = b.Id; x.IpName = b.Name; }   // geplante Teile behalten Drehbuch und Vorlage
            // Das Spiel zum ersten Film gehört ab jetzt zur neuen Marke
            var tg = a.TieInGameId >= 0 ? G.Game(a.TieInGameId) : null;
            if (tg && (tg.mainIP == tg.myID || tg.mainIP < 0) && FilmTie(tg) == null) { b.Games.Add(tg.myID); if (a.IpGameId < 0) a.IpGameId = tg.myID; }
            double hit = HitOf(a.Audience, a.Quality, Math.Max(a.Target, a.Viewers)); bool other = EnterLine(b, a); if (a.Reboot) b.Fatigue *= 0.5;
            b.Strength = G.Clamp(b.Entries == 0 && pr == null ? hit * 0.95 - 8 : b.Strength * 0.55 + hit * 0.42, 5, 100);
            b.Peak = Math.Max(b.Peak, b.Strength);
            b.Fatigue = Math.Min(80, b.Fatigue + (G.Now - b.LastWeek < 60 && !(a.Plan && a.Part > 1) ? 22 : 8));
            b.Entries++; b.LastWeek = G.Now;
            if (a.TeamUp.Count == 0)
            {
                var leads = a.Cast.Where(c => c.Kind == 0).Select(c => c.Id).Take(3).ToList();
                if (leads.Count > 0 && (other || b.Stars.Count == 0 || a.Audience >= 60)) b.Stars = leads;
            }
            // Teamfilme ziehen alle beteiligten Marken mit
            foreach (int id in a.TeamUp) { var x = Brand(id); if (x != null) { x.Strength = G.Clamp(x.Strength + (a.Audience - 55) * 0.15, 5, 100); x.LastWeek = Math.Max(x.LastWeek, G.Now - 24); } }
            foreach (int gid in b.Games)
            {
                var ip = G.Game(gid); if (!ip) continue;
                try { ip.AddIpPoints((float)G.Clamp((a.Audience - 50) * 3, -80, 160)); } catch { }
                if (gid != a.IpGameId) Adaptations.SetIpBoost(gid, (a.Audience - 45) / 45.0 * Adaptations.Synergy(a), 20);
            }
            var right = C.PropRights.FirstOrDefault(r => r.Key == a.PropKey);
            if (right != null) right.UntilWeek = Math.Max(right.UntilWeek, G.Now + 8 * 48);   // wer dreht, behält die Rechte
        }

        public static void OnRunEnd(Adaptation a) { var b = Brand(a.BrandId); if (a.Original && b != null) b.Gross += a.Gross; }

        public static void OnAward(Adaptation a, bool worst, bool won, bool bestPicture)
        {
            var b = a.Original ? Brand(a.BrandId) : null;
            if (b != null) b.Strength = G.Clamp(b.Strength + (worst ? -4 : won ? (bestPicture ? 8 : 4) : 1), 5, 100);
        }

        // ------------------------------------------------------------ Aus Filmmarken und gekauften Rechten werden Spiele
        public static bool GameRights(FilmBrand b) => b != null && (b.PropKey == "" || HasProp(b.PropKey));
        public static FilmBrand BrandOfGame(gameScript g) => !g || C == null ? null : C.Brands.FirstOrDefault(b => b.Games.Contains(g.myID) || g.mainIP >= 0 && b.Games.Contains(g.mainIP));
        /// <summary>Ein Spiel trägt höchstens eine Filmlizenz: Filmmarke, Lizenz eines fremden Films oder Filmlizenz aus dem Spielmenü (null = noch frei).</summary>
        public static string FilmTie(gameScript g)
        {
            if (!g || C == null) return null;
            var b = BrandOfGame(g); if (b != null) return Loc.T($"Das Spiel gehört schon zur Filmmarke „{b.Name}“.", $"The game already belongs to the film brand \"{b.Name}\".");
            var l = C.Lics.FirstOrDefault(x => x.Status == 1 && x.GameId == g.myID); if (l != null) return Loc.T($"Das Spiel trägt schon die Lizenz zu „{l.Title}“.", $"The game already carries the licence for \"{l.Title}\".");
            string n = MenuLicence(g); if (n != null) return Loc.T($"Das Spiel nutzt schon die Filmlizenz „{n}“ aus dem Spielmenü.", $"The game already uses the film licence \"{n}\" from the game menu.");
            return null;
        }

        /// <summary>Filmlizenz, die beim Entwicklungsstart im normalen Spielmenü gewählt wurde.</summary>
        static string MenuLicence(gameScript g)
        {
            try
            {
                if (g.gameLicence < 0) return null;
                var li = G.M ? G.M.GetComponent<licences>() : null;
                if (!li || li.licence_TYP == null || g.gameLicence >= li.licence_TYP.Length || li.licence_TYP[g.gameLicence] != 0) return null;
                return li.licence_EN[g.gameLicence];
            }
            catch { return null; }
        }

        public static IEnumerable<gameScript> LinkCandidates() => Adaptations.DevGames().Where(g => (g.mainIP == g.myID || g.mainIP < 0) && FilmTie(g) == null);
        /// <summary>Spiele für die Lizenz eines fremden Films.</summary>
        public static IEnumerable<gameScript> LicCandidates() => Adaptations.DevGames().Where(g => FilmTie(g) == null && Adaptations.TieInOf(g) == null);

        /// <summary>Spiel zum Film und Spiel zur Marke sind dasselbe: Wer eins davon wählt, bekommt beides.</summary>
        public static void OnTieIn(Adaptation a, gameScript g)
        {
            if (!On || a == null || !a.Own || !a.Original || !g) return;
            var b = Brand(a.BrandId) ?? BrandByProp(a.PropKey);
            if (b != null && GameRights(b) && LinkCandidates().Contains(g)) LinkGame(b, g);
        }

        /// <summary>
        /// Ein neues Spiel übernimmt die Filmmarke oder gekaufte Lizenz: Es startet mit Hype und Markenpunkten, verkauft sich besser,
        /// solange du die Rechte hast, und jeder weitere Film schiebt es an. Eine Marke darf beliebig viele Spielreihen haben.
        /// </summary>
        public static string LinkGame(FilmBrand b, gameScript g)
        {
            if (b == null || !g || !g.inDevelopment) return Loc.T("Wähle ein eigenes Spiel in Entwicklung.", "Pick an own game in development.");
            if (!GameRights(b)) return Loc.T("Dafür fehlen dir die Rechte.", "You don't hold the rights for this.");
            string tie = FilmTie(g); if (tie != null) return tie;
            b.Games.Add(g.myID);
            try { g.AddHype((float)(b.Strength * 0.35)); if (g.hype > 100) g.hype = 100; g.AddIpPoints((float)(b.Strength * 3)); } catch { }
            if (b.Games.Count == 1) foreach (var a in Adaptations.All.Where(x => x.Original && x.BrandId == b.Id)) a.IpGameId = g.myID;
            var film = Adaptations.TieInOf(g) != null ? null : Adaptations.All.Where(x => x.Own && x.Original && x.Status == 1 && x.TieInGameId < 0 && x.BrandId == b.Id).OrderBy(x => x.ReleaseWeek).FirstOrDefault();
            if (film != null) { film.TieInGameId = g.myID; film.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Spiel zum Film: „{g.GetNameSimple()}“", $"tie-in game: \"{g.GetNameSimple()}\"")); }
            News.Add(Loc.T($"„{g.GetNameSimple()}“ wird ein {b.Name}-Spiel.", $"\"{g.GetNameSimple()}\" becomes a {b.Name} game."), News.Own, G.PlayerId, true);
            return null;
        }

        /// <summary>Lizenzspiele verkaufen sich mit starken Marken besser; ohne Rechte müssen sie aus den Regalen.</summary>
        static void BrandDemand()
        {
            foreach (var b in C.Brands.Where(b => b.Games.Count > 0))
            {
                bool ok = GameRights(b);
                double f = ok ? 1 + 0.4 * Math.Pow(b.Strength / 100.0, 1.5) : 0.45;
                foreach (var g in G.AllGames.Where(x => x.isOnMarket && (b.Games.Contains(x.myID) || x.mainIP >= 0 && b.Games.Contains(x.mainIP))))
                    Macro.Mul(g.myID, f, ok ? Loc.T("Filmmarke ", "Film brand ") + b.Name : Loc.T("Filmrechte verloren (ausgelistet)", "film rights lost (delisted)"));
            }
        }

        public static string AddBrandToUniverse(FilmUniverse u, FilmBrand b)
        {
            if (u == null || b == null) return Loc.T("Nichts gewählt.", "Nothing selected.");
            if (UniverseOfBrand(b.Id) != null) return Loc.T("Die Marke gehört schon zu einem Universum.", "The brand already belongs to a universe.");
            if (u.Brands == null) u.Brands = new List<int>();
            if (u.Ips.Count + u.Brands.Count >= 40) return Loc.T("Höchstens 40 Marken pro Universum.", "At most 40 brands per universe.");
            u.Brands.Add(b.Id);
            return null;
        }

        public static string CreateUniverse(string name, FilmBrand b)
        {
            if (!Film.HasStudio) return Loc.T("Ein Filmuniversum braucht ein eigenes Filmstudio.", "A film universe needs your own film studio.");
            if (b == null) return Loc.T("Wähle eine Filmmarke.", "Pick a film brand.");
            if (UniverseOfBrand(b.Id) != null) return Loc.T("Die Marke gehört schon zu einem Universum.", "The brand already belongs to a universe.");
            var u = new FilmUniverse { Id = F.UniNext++, Name = string.IsNullOrWhiteSpace(name) ? b.Name + Loc.T("-Universum", " Universe") : name.Trim() };
            u.Brands.Add(b.Id);
            F.Universes.Add(u);
            return null;
        }

        // ===================================================================== Rekorde
        // Titel | Studio | Jahr | Einspiel Mio.
        const string OldRecords = "E.T. – Der Außerirdische|Universal Pictures|1982|619;Star Wars|20th Century Fox|1977|503;Der weiße Hai|Universal Pictures|1975|470;Das Imperium schlägt zurück|20th Century Fox|1980|401;Vom Winde verweht|MGM|1939|390;Die Rückkehr der Jedi-Ritter|20th Century Fox|1983|374;Jäger des verlorenen Schatzes|Paramount Pictures|1981|367;Grease|Paramount Pictures|1978|366;Der Exorzist|Warner Bros.|1973|357;Indiana Jones und der Tempel des Todes|Paramount Pictures|1984|333;Superman|Warner Bros.|1978|300;Unheimliche Begegnung der dritten Art|Columbia Pictures|1977|288;Ghostbusters|Columbia Pictures|1984|282;Der Pate|Paramount Pictures|1972|246;Beverly Hills Cop|Paramount Pictures|1984|234;Rocky|United Artists|1976|225;Gremlins|Warner Bros.|1984|212;Moonraker|United Artists|1979|210";

        static void EnsureRecords()
        {
            if (C.Records.Count > 0) return;
            foreach (var line in OldRecords.Split(';'))
            {
                var p = line.Split('|'); int y = int.Parse(p[2]);
                if (y < G.Year || y == G.Year && Film.RealOn) C.Records.Add(new FilmRecord { Title = p[0], Studio = p[1], Year = y, Gross = double.Parse(p[3]) * 1e6 });
            }
        }

        public static void Record(ChartFilm c)
        {
            if (C == null || c.Total <= 0) return;
            EnsureRecords();
            C.Records.RemoveAll(r => r.Title == c.Title && r.Year == c.ReleaseWeek / 48);
            C.Records.Add(new FilmRecord { Title = c.Title, Studio = c.Studio, Year = c.ReleaseWeek / 48, Gross = c.Total, Opening = c.Opening, Budget = c.Budget, Mine = c.AdaptId >= 0 });
            if (C.Records.Count > 150) { var keep = C.Records.OrderByDescending(r => r.Gross).Take(90).Concat(C.Records.Where(r => r.Mine)).Distinct().ToList(); C.Records = keep; }
            int rank = C.Records.OrderByDescending(r => r.Gross).ToList().FindIndex(r => r.Title == c.Title) + 1;
            if (c.AdaptId >= 0 && rank > 0 && rank <= 10) News.Add(Loc.T($"Rekord: „{c.Title}“ steht auf Platz {rank} der erfolgreichsten Filme aller Zeiten.", $"Record: \"{c.Title}\" is #{rank} among the highest-grossing films of all time."), News.Own, G.PlayerId, true);
        }

        /// <summary>Echte Kinohits ankündigen: große Starts stehen gut zwei Jahre vorher im Kalender.</summary>
        public static void AnnounceReal()
        {
            if (!On || !Film.RealOn) return;
            foreach (var f in RealFilms.Films)
            {
                if (f.Week > G.Now + 110 || C.RealSeen.Contains(f.Title)) continue;
                if (f.Week <= G.Now + 2) { C.RealSeen.Add(f.Title); continue; }                 // vor dem Update oder dem Spielstart gelaufen
                if (f.Prop != "" && RightOf(f.Prop) != null) continue;      // die Rechte liegen bei dir: kein echter Film (kommt nach einem Verkauf vielleicht doch noch)
                if (Film.OwnedStudio(f.Studio)) { C.RealSeen.Add(f.Title); continue; }
                C.RealSeen.Add(f.Title);
                F.Upcoming.Add(new ChartFilm { Title = f.Title, Studio = f.Studio, Animated = f.Animated, Adapted = f.Adapted, Budget = f.Budget, Quality = f.Quality, Fix = f.Gross, Real = true, Prop = f.Prop, Genre = f.Genre, ReleaseWeek = f.Week, Director = f.Director, Star = f.Animated ? "" : f.Star });
            }
        }
    }
}
