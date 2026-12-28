using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Filmbranche rund um die Verfilmungen (seit 1.12): Talente (Regie, Drehbuch, Hauptrolle), eigenes Filmstudio
    /// (gründen oder kaufen, ausbauen), Filmuniversen mit Crossover und Ermüdung, Kinocharts mit Konkurrenzfilmen und
    /// NPC-Spieleverfilmungen, Rechte an fremden Marken, Freizeitpark-Lizenzen und Filmpreise (Golden Globes, Annie,
    /// Oscars, Goldene Himbeere, Emmys). Die Verfilmungen selbst laufen in <see cref="Adaptations"/>.
    /// </summary>
    public static class Film
    {
        public static FilmState F => State.S?.X?.Film;
        public static bool On => Adaptations.On && F != null;
        /// <summary>Seit 1.12.2: echte Filmleute ab ihrem Karrierestart, niemand verschwindet.</summary>
        public static bool RealOn => Cfg.RealTalents.Value;
        public static bool IsReal(Talent t) => t != null && !string.IsNullOrEmpty(t.Key);
        static double CpiIdx => Econ.Cpi() / Econ.Cpi(2020);

        public static void EnsureState(ExtState x)
        {
            if (x.Film == null) x.Film = new FilmState();
            var f = x.Film;
            if (f.Talents == null) f.Talents = new List<Talent>();
            if (f.Studio == null) f.Studio = new FilmStudio();
            if (f.Universes == null) f.Universes = new List<FilmUniverse>();
            foreach (var u in f.Universes) if (u.Ips == null) u.Ips = new List<int>();
            if (f.Charts == null) f.Charts = new List<ChartFilm>();
            if (f.Upcoming == null) f.Upcoming = new List<ChartFilm>();
            if (f.Series == null) f.Series = new List<ChartFilm>();
            if (f.Rights == null) f.Rights = new List<FilmRight>();
            if (f.Parks == null) f.Parks = new List<ParkDeal>();
            if (f.Awards == null) f.Awards = new List<FilmAward>();
            if (f.ShowDone == null) f.ShowDone = new Dictionary<string, int>();
            if (f.NpcAdapted == null) f.NpcAdapted = new Dictionary<int, int>();
            if (f.Cine == null) f.Cine = new CineState();
            Cinema.EnsureState(f.Cine);
            _idx = null;
        }

        public static bool Afford(double x) => G.UnlimitedMoney || (G.M && !G.M.NotEnoughMoney(Math.Max(1, (long)x)));
        static string NoMoney(double x) => Loc.T($"Nicht genug Geld ({G.MoneyShort(x)}).", $"Not enough money ({G.MoneyShort(x)}).");

        // ===================================================================== Talente
        public static string RoleName(int r, bool series = false)
        {
            if (r == 0) return series ? "Showrunner" : Loc.T("Regie", "Director");
            if (r == 1) return Loc.T("Drehbuch", "Writer");
            if (r == 3) return Loc.T("Filmmusik", "Composer");
            if (r == 4) return Loc.T("Produktion", "Producer");
            return Loc.T("Hauptrolle", "Lead");
        }

        static Dictionary<int, Talent> _idx; static List<Talent> _idxOf; static int _idxCount;
        public static Talent Tal(int id)
        {
            if (id < 0 || F == null) return null;
            if (_idx == null || !ReferenceEquals(_idxOf, F.Talents) || _idxCount != F.Talents.Count)
            {
                _idx = new Dictionary<int, Talent>();
                foreach (var t in F.Talents) _idx[t.Id] = t;
                _idxOf = F.Talents; _idxCount = F.Talents.Count;
            }
            return _idx.TryGetValue(id, out var r) ? r : null;
        }

        /// <summary>Genre-Stärken und Alter (seit 1.18). Ab 2026 altert niemand mehr.</summary>
        public static string TagsOf(Talent t) => t == null ? "" : IsReal(t) ? RealTalents.Find(t.Key)?.Tags ?? "" : t.Tags ?? "";
        public static int BornOf(Talent t) => t == null ? 0 : IsReal(t) ? RealTalents.Find(t.Key)?.Born ?? 0 : t.Born;
        public static int AgeOf(Talent t) { int b = BornOf(t); return b <= 0 ? -1 : Math.Max(0, Math.Min(G.Year, RealTalents.AgeStop) - b); }
        static double AgeYearF => Math.Min(G.YearF, RealTalents.AgeStop);
        public static string TalName(int id) { var t = Tal(id); return t != null ? t.Name : "–"; }
        public static bool Free(Talent t) => t != null && t.BusyUntil <= G.Now;

        static readonly double[] FeeBase = { 10e6, 4e6, 20e6, 3e6, 5e6 };
        /// <summary>Gage: Bekanntheit treibt den Preis, Können etwas weniger.</summary>
        public static double Fee(Talent t)
        {
            if (t == null) return 0;
            double era = G.YearF < 1995 ? 0.6 : G.YearF < 2005 ? 0.8 : 1;
            return Math.Round(FeeBase[G.Clamp(t.Role, 0, 4)] * (0.04 + 0.6 * Math.Pow(t.Fame / 100, 2) + 0.36 * Math.Pow(t.Skill / 100, 3)) * CpiIdx * era / 1e4) * 1e4;
        }

        static Talent NewTalent(int role, bool star)
        {
            _idx = null;
            bool fem = G.Chance(role == 2 ? 0.5 : 0.3);
            const string kinds = "ASCDTHRMFWV";
            string tags = kinds[UnityEngine.Random.Range(0, kinds.Length)].ToString() + kinds[UnityEngine.Random.Range(0, kinds.Length)];
            var first = fem ? RealData.FirstF : RealData.FirstM;
            string name = "";
            for (int i = 0; i < 25; i++)
            {
                name = first[UnityEngine.Random.Range(0, first.Length)] + " " + RealData.Last[UnityEngine.Random.Range(0, RealData.Last.Length)];
                if (!F.Talents.Any(t => t.Name == name)) break;
            }
            return new Talent
            {
                Id = F.TalentNext++, Role = role, Name = name, Female = fem, Since = G.Year - (star ? UnityEngine.Random.Range(5, 20) : UnityEngine.Random.Range(0, 6)),
                Skill = G.Clamp(48 + G.Gauss() * 13 + (star ? 14 : 0), 20, 97),
                Fame = star ? G.Rand(55, 95) : G.Rand(3, 40),
                FanLove = G.Clamp(50 + G.Gauss() * 22, 0, 100),
                Born = G.Year - UnityEngine.Random.Range(22, 36) - (star ? 10 : 0), Tags = tags,
            };
        }

        static int Hash(string n) { int h = 7; foreach (char ch in n) h = (h * 31 + ch) & 0x7fffffff; return h; }

        /// <summary>
        /// Echte Filmleute: Wer seinen Karrierestart erreicht hat, kommt dazu und bleibt für immer. Bekanntheit und Können
        /// folgen grob der echten Laufbahn, Hits, Flops und Preise im Spiel wirken nach. Erfundene Leute ohne eigene
        /// Geschichte machen Platz; nur wenn ein Bereich noch zu dünn ist, gibt es erfundenen Nachwuchs.
        /// </summary>
        /// <param name="onlyNew">Mitten im Jahr nach einem Update: nur fehlende Leute ergänzen, niemanden ein zweites Mal altern lassen.</param>
        static void RealPool(bool onlyNew)
        {
            if (!onlyNew) foreach (var t in F.Talents)
            {
                if (!IsReal(t)) continue;
                var e = RealTalents.Find(t.Key); if (e == null) continue;
                t.Fame = G.Clamp(t.Fame + (RealTalents.FameAt(e, AgeYearF) - t.Fame) * 0.35, 0, 100);
                t.Skill = G.Clamp(t.Skill + (RealTalents.SkillAt(e, AgeYearF) - t.Skill) * 0.35 + G.Rand(-1, 1), 15, 99);
            }
            _idx = null;
            var have = new HashSet<string>(F.Talents.Where(IsReal).Select(t => t.Key));
            foreach (var e in RealTalents.All)
            {
                if (e.From > G.Year || have.Contains(e.Name)) continue;
                F.Talents.Add(new Talent
                {
                    Id = F.TalentNext++, Key = e.Name, Name = e.Name, Role = e.Role, Female = e.Female, Since = Math.Min(e.Debut, G.Year),
                    Skill = RealTalents.SkillAt(e, AgeYearF), Fame = RealTalents.FameAt(e, AgeYearF), FanLove = 25 + Hash(e.Name) % 70,
                });
            }
            var used = new HashSet<int>();
            foreach (var a in Adaptations.All) foreach (int id in PeopleOf(a)) used.Add(id);
            foreach (var d in F.Cine.Deals) used.Add(d.TalentId);
            used.Add(F.Cine.Boss.TalentId); used.Add(F.Cine.AnimHead);
            for (int r = 0; r < 5; r++)
            {
                int real = F.Talents.Count(t => t.Role == r && IsReal(t));
                if (real >= 10)
                    F.Talents.RemoveAll(t => t.Role == r && !IsReal(t) && Free(t) && !used.Contains(t.Id) && t.Hits + t.Flops + t.Wins == 0 && t.Since < RealTalents.AgeStop);
                // Nach 2026 kommen keine echten Neulinge mehr dazu: jedes Jahr ein paar erfundene Entdeckungen
                if (!onlyNew && G.Year > RealTalents.AgeStop) for (int k = 0; k < (r == 2 ? 4 : 1); k++) { var nt = NewTalent(r, false); nt.Since = G.Year; nt.Skill = G.Clamp(nt.Skill + 12, 20, 95); F.Talents.Add(nt); }
                int stars = F.Talents.Count(t => t.Role == r && t.Fame >= 55);
                while (F.Talents.Count(t => t.Role == r) < 10) { bool st = stars < 3; F.Talents.Add(NewTalent(r, st)); if (st) stars++; }
            }
        }

        /// <summary>Talentpool: zum Jahreswechsel entwickeln sich alle, manche hören auf, Neue kommen dazu (mit echten Leuten hört niemand auf).</summary>
        public static void EnsurePool()
        {
            if (F == null) return;
            bool done = F.TalentYear == G.Year && F.Talents.Count > 0 && (!RealOn || F.Talents.Any(IsReal));
            if (done && F.TalentPack == RealTalents.Pack) return;
            // Bis 1.18.4 kamen Leute aus einem Update erst im nächsten Januar dazu – Filmmusik und Produktion blieben so lange leer
            F.TalentPack = RealTalents.Pack;
            if (RealOn) { RealPool(done); F.TalentYear = G.Year; _idx = null; return; }
            if (done)
            {
                _idx = null;
                for (int r = 0; r < 5; r++) for (int k = F.Talents.Count(t => t.Role == r); k < (r == 2 ? 60 : 14); k++) F.Talents.Add(NewTalent(r, k < 3));
                return;
            }
            bool first = F.Talents.Count == 0;
            _idx = null;
            if (!first && G.Year <= RealTalents.AgeStop)   // ab 2026 altert niemand mehr
            {
                foreach (var t in F.Talents.ToList())
                {
                    int age = G.Year - t.Since;
                    t.Skill = G.Clamp(t.Skill + G.Rand(-2, 3) + (age < 8 ? 1.5 : age > 25 ? -2 : 0), 15, 99);
                    t.Fame = G.Clamp(t.Fame * 0.95 + (age < 15 ? 1.5 : 0), 0, 100);
                    if (t.BusyUntil <= G.Now && ((age > 30 && G.Chance(0.25)) || (t.Fame < 4 && G.Chance(0.2)))) F.Talents.Remove(t);
                }
            }
            for (int r = 0; r < 5; r++)
            {
                int stars = F.Talents.Count(t => t.Role == r && t.Fame >= 55);
                while (F.Talents.Count(t => t.Role == r) < (r == 2 ? 60 : 14)) { bool st = stars < 4; F.Talents.Add(NewTalent(r, st)); if (st) stars++; }
                if (!first) for (int k = 0; k < 2; k++) F.Talents.Add(NewTalent(r, G.Chance(0.1)));
                var extra = F.Talents.Where(t => t.Role == r && t.BusyUntil <= G.Now).OrderBy(t => t.Fame + t.Skill).ToList();
                int over = F.Talents.Count(t => t.Role == r) - (r == 2 ? 80 : 20);
                for (int k = 0; k < over && k < extra.Count; k++) F.Talents.Remove(extra[k]);
            }
            F.TalentYear = G.Year;
        }

        public static IEnumerable<Talent> Pool(int role) => F == null ? Enumerable.Empty<Talent>() : F.Talents.Where(t => t.Role == role).OrderByDescending(t => t.Skill + t.Fame * 0.5);

        /// <summary>Der Partner stellt das Team zusammen: bessere Partner bekommen bessere Leute.</summary>
        public static int PartnerPick(int role, double partnerQ, bool needStar)
        {
            var free = Pool(role).Where(Free).ToList();
            if (free.Count == 0) return -1;
            int k = G.Clamp((int)Math.Round(10 - partnerQ * 9), 1, free.Count);
            if (needStar) free = free.OrderByDescending(t => t.Fame).ToList();
            return free[UnityEngine.Random.Range(0, k)].Id;
        }

        /// <summary>Alle Beteiligten ohne Doppelte: Regie, Drehbuch, Ensemble, Musik, Produktion.</summary>
        public static IEnumerable<int> PeopleOf(Adaptation a)
        {
            var seen = new HashSet<int>();
            foreach (int id in new[] { a.Director, a.Writer, a.Star, a.Composer, a.Producer }) if (id >= 0 && seen.Add(id)) yield return id;
            if (a.Cast != null) foreach (var c in a.Cast) if (c.Id >= 0 && seen.Add(c.Id)) yield return c.Id;
        }

        /// <summary>
        /// Wer wie lange gebunden ist: Regie bis zum Start, Hauptrollen und Drehbuch bis etwa zum Drehschluss, Nebenrollen,
        /// Gastauftritte, Musik und Produktion blockieren niemanden (seit 1.18, vorher waren alle bis zum Start belegt).
        /// </summary>
        public static void Bind(Adaptation a)
        {
            int len = Math.Max(0, a.ReleaseWeek - a.StartWeek);
            if (a.ShootEnd >= 0)      // am Stück: Regie bis zum letzten Start, alle anderen bis zum Ende des gemeinsamen Drehs
            {
                void Until(int id, int week) { var t = Tal(id); if (t != null) t.BusyUntil = Math.Max(t.BusyUntil, week); }
                Until(a.Director, a.ReleaseWeek); if (G.Now >= a.ShootEnd) return;
                Until(a.Writer, a.StartWeek + (int)((a.ShootEnd - a.StartWeek) * 0.85)); Until(a.Star, a.ShootEnd);
                if (a.Cast != null) foreach (var c in a.Cast) if (c.Kind == 0) Until(c.Id, a.ShootEnd);
                return;
            }
            void B(int id, double f) { var t = Tal(id); if (t != null) t.BusyUntil = Math.Max(t.BusyUntil, a.StartWeek + (int)(len * f)); }
            B(a.Director, 1); B(a.Writer, 0.5); B(a.Star, 0.7);
            if (a.Cast != null) foreach (var c in a.Cast) if (c.Kind == 0) B(c.Id, 0.7);
        }

        public static void Rebind(Adaptation a) => Bind(a);

        /// <summary>Qualitätsbeitrag des Teams (Kritik).</summary>
        public static double TeamQ(Adaptation a, double fallback, List<Part> t = null)
        {
            double d = Tal(a.Director)?.Skill ?? fallback, w = Tal(a.Writer)?.Skill ?? fallback, s = Tal(a.Star)?.Skill ?? fallback;
            return Part.Add(t, "dir", (d - 60) * 0.15, Loc.T($"Können {d:0}", $"skill {d:0}")) + Part.Add(t, "writer", (w - 60) * 0.12, Loc.T($"Können {w:0}", $"skill {w:0}"))
                 + Part.Add(t, "cast", (s - 60) * 0.05);
        }

        /// <summary>Wessen Vorlagentreue die Fans überzeugt: das Drehbuch, außer Regie oder eine Hauptrolle steht immer auf 100 (seit 1.19.6).</summary>
        public static Talent Faithful(Adaptation a)
        {
            var d = Tal(a.Director); if (d != null && d.Top) return d;
            if (a.Cast != null) foreach (var c in a.Cast) { var t = c.Kind == 0 ? Tal(c.Id) : null; if (t != null && t.Top) return t; }
            var s = Tal(a.Star); return s != null && s.Top ? s : Tal(a.Writer);
        }

        /// <summary>Zugkraft des Stars an der Kasse.</summary>
        public static double StarPull(Adaptation a)
        {
            if (a.Cast == null || a.Cast.Count == 0) return 0.85 + (Tal(a.Star)?.Fame ?? 30) / 100.0 * 0.5;
            double p = EnsemblePower(a.Cast);
            return 0.85 + 0.42 * Math.Min(1, p) + 0.2 * Math.Max(0, p - 1);   // der erste Star zählt am meisten, ein großes Ensemble legt noch etwas drauf
        }

        static readonly double[] EnsW = { 1, 0.22, 0.17, 0.13, 0.10, 0.08, 0.06, 0.05, 0.04, 0.03 };
        /// <summary>Zugkraft des ganzen Ensembles: Der größte Name zählt voll, jeder weitere etwas weniger (0–1,8).</summary>
        public static double EnsemblePower(List<CastSlot> cast)
        {
            var l = cast.Select(c => (Tal(c.Id)?.Fame ?? 0) / 100.0 * (c.Kind == 0 ? 1 : c.Kind == 1 ? 0.6 : 0.35)).OrderByDescending(x => x).ToList();
            double s = 0;
            for (int i = 0; i < l.Count; i++) s += l[i] * (i < EnsW.Length ? EnsW[i] : 0.02);
            return Math.Max(0.2, s);
        }

        public static void AfterRelease(Adaptation a)
        {
            bool hit = a.Quality >= 70 || a.Audience >= 75, flop = a.Quality < 40;
            foreach (int id in PeopleOf(a).ToList())
            {
                var t = Tal(id); if (t == null) continue;
                if (hit) { t.Hits++; t.Fame = Math.Min(100, t.Fame + 8); t.Skill = Math.Min(99, t.Skill + 1); }
                else if (flop) { t.Flops++; t.Fame = Math.Max(0, t.Fame - 5); }
                else t.Fame = Math.Min(100, t.Fame + 2);
            }
        }

        // ===================================================================== Eigenes Filmstudio
        public const int StudioFrom = 1985;
        public class StudioOffer { public string Name; public int From, To, Level; public double Rep, Price; }
        public static readonly StudioOffer[] ForSale =
        {
            new StudioOffer { Name = "Carolco Pictures", From = 1985, To = 1995, Level = 2, Rep = 55, Price = 90e6 },
            new StudioOffer { Name = "Miramax", From = 1990, To = 2010, Level = 1, Rep = 68, Price = 70e6 },
            new StudioOffer { Name = "New Line Cinema", From = 1990, To = 2007, Level = 2, Rep = 60, Price = 160e6 },
            new StudioOffer { Name = "Legendary Pictures", From = 2005, To = 9999, Level = 2, Rep = 60, Price = 250e6 },
            new StudioOffer { Name = "Blumhouse", From = 2010, To = 9999, Level = 1, Rep = 55, Price = 120e6 },
            new StudioOffer { Name = "A24", From = 2015, To = 9999, Level = 1, Rep = 72, Price = 200e6 },
        };

        public static bool HasStudio => F?.Studio != null && F.Studio.Owned;
        public static string StudioName => HasStudio ? F.Studio.Name : "";
        public const int MaxLevel = 6;
        /// <summary>Produktionsplätze je Ausbaustufe, im Studio wie in der Animationsabteilung (bis 1.20.0 einer).</summary>
        public const int SlotsPerLevel = 2;
        public static int Capacity => HasStudio ? G.Clamp(F.Studio.Level, 1, MaxLevel) * SlotsPerLevel : 0;
        /// <summary>Laufende Eigenproduktionen im Studio; Filme der Animationsabteilung zählen dort.</summary>
        public static int OwnRunning => Adaptations.All.Count(a => a.Own && a.Status == 1 && !a.Dept && !Cinema.Waits(a));
        public static bool OwnedStudio(string name) => HasStudio && F.Studio.BoughtFrom == name;
        public static IEnumerable<StudioOffer> Offers() => ForSale.Where(o => G.Year >= o.From && G.Year <= o.To);
        public static double OfferPrice(StudioOffer o) => o.Price * CpiIdx;
        public static double FoundCost() => 25e6 * CpiIdx;
        public static double UpgradeCost() => HasStudio && F.Studio.Level < MaxLevel ? new[] { 0, 50e6, 120e6, 260e6, 480e6, 850e6 }[F.Studio.Level] * CpiIdx : 0;
        public static double Overhead() => HasStudio ? 0.35e6 * (F.Studio.Level <= 3 ? F.Studio.Level : F.Studio.Level * 2.2 - 3.6) * CpiIdx * (G.YearF < 1995 ? 0.6 : 1) : 0;
        /// <summary>Qualität und Reichweite des eigenen Studios wie bei einem Partner.</summary>
        public static double StudioQ() => HasStudio ? 0.35 + F.Studio.Reputation / 100.0 * 0.4 : 0.45;
        public static double StudioReach() => HasStudio ? 0.55 + Math.Min(3, F.Studio.Level) * 0.12 + Math.Max(0, F.Studio.Level - 3) * 0.05 + F.Studio.Reputation / 100.0 * 0.1 : 0.6;

        public static string Found(string name)
        {
            if (!On) return Loc.T("Verfilmungen sind aus.", "Adaptations are off.");
            if (HasStudio) return Loc.T("Du hast schon ein Filmstudio.", "You already own a film studio.");
            if (G.Year < StudioFrom) return Loc.T($"Ein eigenes Filmstudio geht ab {StudioFrom}.", $"An own film studio is possible from {StudioFrom}.");
            double c = FoundCost();
            if (!Afford(c)) return NoMoney(c);
            G.Pay(c, Book.MiscExpense, "film.studio.buy");
            F.Studio = new FilmStudio { Owned = true, Name = string.IsNullOrWhiteSpace(name) ? G.CompanyName + " Pictures" : name.Trim(), Level = 1, Reputation = 30, FoundedWeek = G.Now, Invested = c };
            News.Add(Loc.T($"Eigenes Filmstudio gegründet: {F.Studio.Name}.", $"Own film studio founded: {F.Studio.Name}."), News.Own, G.PlayerId, true);
            return null;
        }

        public static string Buy(StudioOffer o)
        {
            if (!On) return Loc.T("Verfilmungen sind aus.", "Adaptations are off.");
            if (HasStudio) return Loc.T("Du hast schon ein Filmstudio.", "You already own a film studio.");
            if (o == null || G.Year < o.From || G.Year > o.To) return Loc.T("Dieses Studio steht nicht zum Verkauf.", "This studio is not for sale.");
            if (Adaptations.All.Any(a => a.Status <= 1 && a.Partner == o.Name && !a.Own)) return Loc.T($"Mit {o.Name} läuft gerade ein Projekt – erst danach.", $"A project with {o.Name} is running – only afterwards.");
            double c = OfferPrice(o);
            if (!Afford(c)) return NoMoney(c);
            G.Pay(c, Book.MiscExpense, "film.studio.buy");
            F.Studio = new FilmStudio { Owned = true, Name = o.Name, Level = o.Level, Reputation = o.Rep, FoundedWeek = G.Now, BoughtFrom = o.Name, Invested = c };
            News.Add(Loc.T($"Übernahme: Du kaufst {o.Name} für {G.MoneyShort(c)}.", $"Acquisition: you buy {o.Name} for {G.MoneyShort(c)}."), News.Own, G.PlayerId, true);
            return null;
        }

        public static string Upgrade()
        {
            if (!HasStudio) return Loc.T("Kein Filmstudio.", "No film studio.");
            if (F.Studio.Level >= MaxLevel) return Loc.T("Das Studio ist voll ausgebaut.", "The studio is fully expanded.");
            double c = UpgradeCost();
            if (!Afford(c)) return NoMoney(c);
            G.Pay(c, Book.MiscExpense, "film.studio.buy");
            F.Studio.Level++; F.Studio.Invested += c;
            return null;
        }

        public static void StudioReputation(Adaptation a)
        {
            if (!HasStudio || !a.Own) return;
            F.Studio.Reputation = G.Clamp(F.Studio.Reputation + (a.Quality - 55) * 0.25 + (a.Audience - 55) * 0.1, 0, 100);
        }

        // ===================================================================== Universen
        public static FilmUniverse Uni(int id) => id < 0 || F == null ? null : F.Universes.FirstOrDefault(u => u.Id == id);
        public static FilmUniverse UniverseOf(int ipId) => F?.Universes.FirstOrDefault(u => u.Ips.Contains(ipId));

        public static string CreateUniverse(string name, gameScript ip)
        {
            if (!HasStudio) return Loc.T("Ein Filmuniversum braucht ein eigenes Filmstudio.", "A film universe needs your own film studio.");
            if (!ip) return Loc.T("Wähle eine Marke.", "Pick a brand.");
            if (UniverseOf(ip.myID) != null) return Loc.T("Die Marke gehört schon zu einem Universum.", "The brand already belongs to a universe.");
            var u = new FilmUniverse { Id = F.UniNext++, Name = string.IsNullOrWhiteSpace(name) ? ip.GetIpName() + Loc.T("-Universum", " Universe") : name.Trim() };
            u.Ips.Add(ip.myID);
            F.Universes.Add(u);
            return null;
        }

        public static string AddToUniverse(FilmUniverse u, gameScript ip)
        {
            if (u == null || !ip) return Loc.T("Nichts gewählt.", "Nothing selected.");
            if (UniverseOf(ip.myID) != null) return Loc.T("Die Marke gehört schon zu einem Universum.", "The brand already belongs to a universe.");
            if (u.Ips.Count >= 6) return Loc.T("Höchstens sechs Marken pro Universum.", "At most six brands per universe.");
            u.Ips.Add(ip.myID);
            return null;
        }

        /// <summary>Universum: Vorfreude aus früheren Erfolgen, Ermüdung bei zu vielen Teilen in kurzer Zeit.</summary>
        public static double UniverseFactor(FilmUniverse u) => u == null ? 1 : (1 + u.Hype / 200.0) * (1 - Math.Min(0.6, u.Fatigue / 150.0));

        public static void UniverseRelease(Adaptation a)
        {
            var u = Uni(a.UniverseId); if (u == null) return;
            u.Hype = G.Clamp(u.Hype * 0.8 + (a.Audience - 55) * 0.8 + 10, 0, 100);
            u.Fatigue += 12 + (G.Now - u.LastWeek < 48 ? 10 : 0);
            u.Entries++; u.LastWeek = G.Now;
        }

        // ===================================================================== Kinocharts
        static readonly string[] TAdj = { "Last", "Silent", "Crimson", "Hidden", "Broken", "Eternal", "Midnight", "Iron", "Golden", "Lost", "Dark", "Final", "Wild", "Frozen", "Burning", "Distant", "Fallen", "Electric", "Savage", "Quiet" };
        static readonly string[] TNoun = { "Horizon", "Protocol", "Kingdom", "Frontier", "Legacy", "Signal", "Empire", "Storm", "Harbor", "Dawn", "Code", "Shadow", "Orbit", "Run", "Promise", "Summer", "River", "Heist", "Witness", "Garden" };
        static string FilmTitle()
        {
            string t;
            for (int i = 0; ; i++)
            {
                string a = TAdj[UnityEngine.Random.Range(0, TAdj.Length)], n = TNoun[UnityEngine.Random.Range(0, TNoun.Length)];
                int k = UnityEngine.Random.Range(0, 4);
                t = k == 0 ? $"The {a} {n}" : k == 1 ? $"{a} {n}" : k == 2 ? $"{n} of the {a}" : $"{n} {UnityEngine.Random.Range(2, 5)}";
                if (i > 20 || !F.Charts.Any(c => c.Title == t) && !F.Upcoming.Any(c => c.Title == t)) return t;
            }
        }

        /// <summary>Für Filme anderer Studios: echte Leute, bekanntere öfter (keine Bindung, damit dir niemand weggeschnappt wird).</summary>
        static string RealPerson(int role, Func<Talent, bool> ok = null)
        {
            if (!RealOn || F == null) return "";
            var l = F.Talents.Where(t => t.Role == role && IsReal(t) && (ok == null || ok(t))).ToList();
            if (l.Count == 0) return "";
            Talent best = null; double bs = -1;
            for (int i = 0; i < 6; i++)
            {
                var t = l[UnityEngine.Random.Range(0, l.Count)];
                double sc = t.Fame + t.Skill * 0.5 + G.Rand(0, 40);
                if (sc > bs) { bs = sc; best = t; }
            }
            return best.Name;
        }

        static string PersonFor(int role, Func<Talent, bool> ok = null) { string n = RealPerson(role, ok); return n != "" ? n : Person(); }

        static Talent ByName(string name) => string.IsNullOrEmpty(name) || F == null ? null : F.Talents.FirstOrDefault(t => t.Name == name);

        static string Person() => (G.Chance(0.35) ? RealData.FirstF[UnityEngine.Random.Range(0, RealData.FirstF.Length)] : RealData.FirstM[UnityEngine.Random.Range(0, RealData.FirstM.Length)]) + " " + RealData.Last[UnityEngine.Random.Range(0, RealData.Last.Length)];

        static string RandomStudio(bool animated)
        {
            var l = Adaptations.Partners.Where(p => G.Year >= p.From && G.Year <= p.To && (animated ? p.Kind == 1 || p.Name == "Walt Disney Pictures" : p.Kind == 0) && !OwnedStudio(p.Name)).ToList();
            return l.Count > 0 ? l[UnityEngine.Random.Range(0, l.Count)].Name : "Universal Pictures";
        }

        /// <summary>Vielfaches des Budgets an der Kasse je nach Bewertung.</summary>
        public static double BoxMultiple(double score)
        {
            return score < 35 ? G.Rand(0.4, 1.0) : score < 55 ? G.Rand(1.0, 2.2) : score < 75 ? G.Rand(2.0, 3.8) : score < 90 ? G.Rand(3.5, 6) : G.Rand(5, 9);
        }

        public static double LegsFor(double audience) => G.Clamp(0.62 - (audience - 50) / 100.0 * 0.5, 0.25, 0.8);

        static void Announce()
        {
            int n = G.Chance(0.35) ? 2 : G.Chance(0.6) ? 1 : 0;
            double era = G.YearF < 1990 ? 0.35 : G.YearF < 2000 ? 0.7 : 1;
            Cinema.AnnounceReal();
            bool withReal = RealOn && G.Year >= 1985 && G.Year <= 2025;   // die großen Starts sind dann echte Filme
            for (int i = 0; i < n; i++)
            {
                bool anim = G.Chance(0.15);
                double budget = Math.Min(withReal ? 70e6 : 380e6, (withReal ? 28e6 : 40e6) * Math.Exp(G.Gauss() * 0.8)) * CpiIdx * era;
                F.Upcoming.Add(new ChartFilm
                {
                    Title = FilmTitle(), Studio = RandomStudio(anim), Animated = anim, Adapted = G.Chance(0.4),
                    Budget = budget, Quality = G.Clamp(55 + G.Gauss() * 15, 8, 96), Genre = anim ? 11 : UnityEngine.Random.Range(0, 15),
                    ReleaseWeek = G.Now + (budget >= 60e6 * CpiIdx * era ? UnityEngine.Random.Range(30, 80) : UnityEngine.Random.Range(6, 24)),
                    Director = PersonFor(0), Star = anim ? "" : PersonFor(2), Writer = PersonFor(1),
                });
            }
        }

        static void StartFilm(ChartFilm c)
        {
            double total = c.Fix > 0 ? c.Fix * G.Rand(0.92, 1.08) : c.Budget * BoxMultiple(c.Quality) * (0.8 + G.Rand(0, 0.4));
            c.Legs = LegsFor(c.Quality + G.Gauss() * 6);
            c.Opening = total * c.Legs;
            c.WeekGross = c.Opening; c.Total = c.Opening; c.Week = 0;
            if (c.AdaptId < 0 && RealOn)
            {
                // Filme anderer Studios prägen die Laufbahn echter Leute mit
                foreach (var n in new[] { c.Director, c.Writer, c.Star })
                {
                    var t = ByName(n); if (t == null) continue;
                    if (c.Quality >= 70) { t.Hits++; t.Fame = Math.Min(100, t.Fame + 2); }
                    else if (c.Quality < 40) { t.Flops++; t.Fame = Math.Max(0, t.Fame - 1.5); }
                }
            }
            if (c.GameAdapt)
            {
                F.Climate = G.Clamp(F.Climate + (c.Quality - 50) * 0.05, -20, 20);
                if (c.IpId >= 0) Adaptations.SetIpBoost(c.IpId, (c.Quality - 45) / 45.0, 20);
                News.Add(Loc.T($"Kinostart: „{c.Title}“ ({c.Studio}), Verfilmung einer Marke von {G.PubName(c.OwnerId)} – Kritiken {c.Quality:0} %, Startwoche {G.MoneyShort(c.Opening)}.",
                               $"Box office: \"{c.Title}\" ({c.Studio}), adapted from a {G.PubName(c.OwnerId)} brand – reviews {c.Quality:0}%, opening week {G.MoneyShort(c.Opening)}."), News.Market);
            }
        }

        static void Advance(ChartFilm c)
        {
            c.Week++;
            c.WeekGross = c.Opening * Math.Pow(1 - c.Legs, c.Week);
            c.Total += c.WeekGross;
            if (c.WeekGross < c.Opening * 0.02 || c.Week >= 20) { c.Done = true; Cinema.Record(c); }
        }

        /// <summary>Konkurrenz am Starttermin: Startwochen anderer Filme eine Woche davor bis eine danach.</summary>
        public static double CompetitionAt(int week, int exceptAdapt = -1)
        {
            if (F == null) return 0;
            double s = 0;
            foreach (var c in F.Upcoming.Concat(F.Charts))
            {
                if (c.AdaptId == exceptAdapt && exceptAdapt >= 0) continue;
                if (Math.Abs(c.ReleaseWeek - week) > 1) continue;
                s += c.Opening > 0 ? c.Opening : (c.Fix > 0 ? c.Fix : c.Budget * 2.5) * LegsFor(c.Quality);
            }
            return s;
        }

        public static IEnumerable<ChartFilm> ThisWeek() => F == null ? Enumerable.Empty<ChartFilm>() : F.Charts.Where(c => !c.Done || c.Week == 0).OrderByDescending(c => c.WeekGross);
        public static int Rank(int adaptId) { int i = 1; foreach (var c in ThisWeek()) { if (c.AdaptId == adaptId) return i; i++; } return -1; }

        public static ChartFilm Mirror(Adaptation a) => F?.Charts.FirstOrDefault(c => c.AdaptId == a.Id);

        // ===================================================================== NPC-Verfilmungen
        static IEnumerable<gameScript> NpcIps(int take)
        {
            return G.AllGames.Where(g => g && g.mainIP == g.myID && g.ownerID != G.PlayerId && !g.inDevelopment && g.reviewTotal > 0)
                             .OrderByDescending(g => g.ipPunkte).Take(take);
        }

        static void NpcAdaptations()
        {
            if (G.Year < 1993) return;
            double ch = (G.Year < 2005 ? 0.02 : G.Year < 2019 ? 0.035 : 0.06) / 12.0;
            foreach (var ip in NpcIps(40).ToList())
            {
                if (F.NpcAdapted.TryGetValue(ip.myID, out int w) && G.Now - w < 6 * 48) continue;
                if (F.Rights.Any(r => r.IpId == ip.myID && r.UntilWeek >= G.Now)) continue;
                double sc = Adaptations.IpScore(ip);
                if (sc < 60 || !G.Chance(ch * sc / 70.0)) continue;
                if (Cinema.On && Cinema.PropOfGame(ip.GetIpName()) != null) continue;      // „Dune“ & Co. kommen als echte Filme oder von dir, nicht doppelt
                bool anim = G.Chance(0.25);
                F.NpcAdapted[ip.myID] = G.Now;
                F.Upcoming.Add(new ChartFilm
                {
                    Title = ip.GetIpName(), Studio = RandomStudio(anim), GameAdapt = true, Adapted = true, Animated = anim, IpId = ip.myID, OwnerId = ip.ownerID,
                    Budget = Adaptations.BudgetFor(anim ? 1 : 0, sc, null), Quality = G.Clamp(Adaptations.EraQuality() + F.Climate * 0.3 + (sc - 50) * 0.15 + G.Gauss() * 13, 5, 96),
                    ReleaseWeek = G.Now + UnityEngine.Random.Range(40, 100), Director = PersonFor(0), Star = anim ? "" : PersonFor(2), Writer = PersonFor(1),
                });
            }
        }

        // ===================================================================== Rechte an fremden Marken
        public static IEnumerable<gameScript> RightsMarket()
        {
            if (F == null) return Enumerable.Empty<gameScript>();
            return NpcIps(60).Where(ip => !HasRights(ip.myID) && !(F.NpcAdapted.TryGetValue(ip.myID, out int w) && G.Now - w < 4 * 48) && Adaptations.IpScore(ip) >= 50 && (!Cinema.On || Cinema.PropOfGame(ip.GetIpName()) == null))
                             .OrderByDescending(Adaptations.IpScore).Take(25);
        }

        public static double RightsPrice(gameScript ip) => Adaptations.BaseFee(0, Adaptations.IpScore(ip)) * 1.6;
        public static bool HasRights(int ipId) => F != null && F.Rights.Any(r => r.IpId == ipId && r.UntilWeek >= G.Now);
        public static IEnumerable<gameScript> RightsIps() => F == null ? Enumerable.Empty<gameScript>() : F.Rights.Where(r => r.UntilWeek >= G.Now).Select(r => G.Game(r.IpId)).Where(g => g);

        public static string BuyRights(gameScript ip)
        {
            if (!HasStudio) return Loc.T("Fremde Marken verfilmt nur ein eigenes Filmstudio.", "Only your own film studio can adapt other brands.");
            if (!ip || ip.ownerID == G.PlayerId) return Loc.T("Keine fremde Marke.", "Not another company's brand.");
            if (HasRights(ip.myID)) return Loc.T("Du hast die Rechte schon.", "You already hold the rights.");
            double c = RightsPrice(ip);
            if (!Afford(c)) return NoMoney(c);
            G.Pay(c, Book.PassLicenses, "film.rights");
            F.Rights.Add(new FilmRight { IpId = ip.myID, OwnerId = ip.ownerID, IpName = ip.GetIpName(), Paid = c, FromWeek = G.Now, UntilWeek = G.Now + 8 * 48 });
            News.Add(Loc.T($"Du sicherst dir die Filmrechte an „{ip.GetIpName()}“ von {G.PubName(ip.ownerID)} ({G.MoneyShort(c)}, acht Jahre).", $"You secure the film rights to \"{ip.GetIpName()}\" from {G.PubName(ip.ownerID)} ({G.MoneyShort(c)}, eight years)."), News.Own, G.PlayerId, true);
            return null;
        }

        // ===================================================================== Freizeitparks
        static string ParkName(Adaptation a)
        {
            if (a.Partner.Contains("Disney")) return "Disney Parks";
            if (a.Partner.Contains("Universal") || a.Partner.Contains("Illumination") || a.Partner.Contains("DreamWorks")) return "Universal Parks & Resorts";
            string[] o = { "Universal Parks & Resorts", "Six Flags", "Merlin Entertainments" };
            return o[UnityEngine.Random.Range(0, o.Length)];
        }

        // Filmmarken ohne Spiel (seit 1.18) stehen mit negativem Schlüssel in der Parkliste
        static int ParkKey(Adaptation a) => a.Original ? -1000 - a.BrandId : a.IpGameId;
        static double ParkScore(int key)
        {
            if (key <= -1000) return Cinema.Brand(-1000 - key)?.Strength ?? 45;
            var ip = G.Game(key); return ip ? Adaptations.IpScore(ip) : 50;
        }

        static void ParkOffers()
        {
            if (G.Year < 2010 || State.S.Decisions.Any(d => d.Type == "film_park")) return;
            foreach (var a in Adaptations.All.Where(x => x.Status == 2 && !x.Foreign && x.Ver >= 112).ToList())
            {
                bool hit = (a.Format <= 1 ? a.Gross >= a.Budget * 3 : a.Viewers >= 2e8) && a.Audience >= 68;
                if (!hit || F.Parks.Any(p => p.IpId == ParkKey(a)) || G.Now - a.ReleaseWeek > 96) continue;
                if (!G.Chance(0.08)) continue;
                if (a.Original ? Cinema.Brand(a.BrandId) == null : !G.Game(a.IpGameId)) continue;
                double sc = ParkScore(ParkKey(a));
                double up = 20e6 * CpiIdx * sc / 70.0, yearly = 6e6 * CpiIdx * sc / 70.0;
                string park = ParkName(a);
                var d = Decisions.Push("film_park", Loc.T("Freizeitpark: ", "Theme park: ") + a.IpName,
                    Loc.T($"{park} möchte einen eigenen Bereich zu „{a.IpName}“ bauen. Angebot: {G.MoneyShort(up)} bei Vertragsschluss und ab Eröffnung (in drei Jahren) etwa {G.MoneyShort(yearly)} pro Jahr, zehn Jahre lang – je nachdem, wie stark die Marke dann ist.",
                          $"{park} wants to build a land themed on \"{a.IpName}\". Offer: {G.MoneyShort(up)} on signing and from the opening (in three years) about {G.MoneyShort(yearly)} per year for ten years – depending on how strong the brand is then."),
                    Loc.T("Annehmen", "Accept"), Loc.T("Mehr verlangen (+35 %, Risiko)", "Ask for more (+35%, risky)"), Loc.T("Ablehnen", "Decline"));
                if (d != null) { d.A = ParkKey(a); d.X = up; d.Y = yearly; d.ExpireWeek = G.Now + 8; d.B = a.Id; }
                F.Parks.Add(new ParkDeal { IpId = ParkKey(a), IpName = a.IpName, Park = park, SignWeek = -1 });   // vorgemerkt, damit nicht doppelt
                break;
            }
        }

        static void OnPark(Decision d, int opt)
        {
            var pd = F?.Parks.FirstOrDefault(p => p.IpId == d.A && p.SignWeek < 0);
            if (pd == null) return;
            if (opt == 2) { F.Parks.Remove(pd); return; }
            double up = d.X, yearly = d.Y;
            if (opt == 1)
            {
                if (!G.Chance(0.55 + Departments.Law * 0.05)) { F.Parks.Remove(pd); News.Add(Loc.T($"{pd.Park} lässt die Pläne für „{pd.IpName}“ fallen.", $"{pd.Park} drops its plans for \"{pd.IpName}\"."), News.Own, G.PlayerId); return; }
                up *= 1.35; yearly *= 1.35;
            }
            pd.SignWeek = G.Now; pd.OpenWeek = G.Now + 3 * 48; pd.EndWeek = pd.OpenWeek + 10 * 48; pd.Upfront = up; pd.Yearly = yearly;
            G.Earn(up, Book.IpIncome, "film.park"); pd.Paid += up; F.ParkTotal += up; F.YearIncome += up;
            News.Add(Loc.T($"{pd.Park} baut einen Bereich zu „{pd.IpName}“ – Eröffnung {G.MonthYear(pd.OpenWeek)}.", $"{pd.Park} builds a \"{pd.IpName}\" land – opening {G.MonthYear(pd.OpenWeek)}."), News.Own, G.PlayerId, true);
        }

        static void ParkMonthly()
        {
            foreach (var pd in F.Parks.ToList())
            {
                if (pd.SignWeek < 0 && !State.S.Decisions.Any(d => d.Type == "film_park" && d.A == pd.IpId)) { F.Parks.Remove(pd); continue; }
                if (pd.SignWeek < 0 || G.Now < pd.OpenWeek || G.Now > pd.EndWeek) continue;
                if (Math.Abs(G.Now - pd.OpenWeek) < 4 && pd.Paid <= pd.Upfront + 1) News.Add(Loc.T($"Eröffnet: der „{pd.IpName}“-Bereich bei {pd.Park}.", $"Now open: the \"{pd.IpName}\" land at {pd.Park}."), News.Own, G.PlayerId, true);
                double sc = ParkScore(pd.IpId);
                double m = pd.Yearly / 12.0 * G.Clamp(sc / 70.0, 0.4, 1.5);
                G.Earn(m, Book.IpIncome, "film.park"); pd.Paid += m; F.ParkTotal += m; F.YearIncome += m;
            }
        }

        // ===================================================================== Filmpreise
        class Cat
        {
            public string Show, Key, De, En; public int Kind; // 0 Film, 1 Serie
            public Func<ChartFilm, bool> Pool; public Func<ChartFilm, double> Score; public Func<ChartFilm, string> Who; public bool Worst;
        }

        static double Noise() => G.Gauss() * 6;
        /// <summary>Zuschlag bei Preisen: Kampagne, Festivalerfolge und preisverdächtige Genres (seit 1.18).</summary>
        static double Push(ChartFilm c, Cat cat)
        {
            var a = MineOf(c);
            double g = cat.Worst ? 0 : c.Genre == 6 || c.Genre == 13 ? 3 : c.Genre == 5 || c.Genre == 8 || c.Genre == 4 ? -3 : 0;
            return cat.Worst ? 0 : g + (a?.AwardPush ?? 0);
        }
        static Adaptation MineOf(ChartFilm c) => c.AdaptId >= 0 ? Adaptations.All.FirstOrDefault(a => a.Id == c.AdaptId) : null;
        static double TalentScore(ChartFilm c, Func<Adaptation, int> role, double npc)
        {
            var a = MineOf(c);
            var t = a != null ? Tal(role(a)) : null;
            return t != null ? c.Quality * 0.6 + t.Skill * 0.4 : c.Quality * 0.6 + npc * 0.4;
        }

        static List<Cat> Cats() => new List<Cat>
        {
            new Cat { Show = "Golden Globes", Key = "gg_film", De = "Bester Film", En = "Best Motion Picture", Pool = c => !c.Animated, Score = c => c.Quality + Noise() },
            new Cat { Show = "Golden Globes", Key = "gg_actor", De = "Beste Hauptrolle (Film)", En = "Best Actor (Film)", Pool = c => !c.Animated, Score = c => TalentScore(c, a => a.Star, G.Rand(50, 90)) + Noise(), Who = c => Who(c, 2) },
            new Cat { Show = "Golden Globes", Key = "gg_series", De = "Beste Serie", En = "Best Television Series", Kind = 1, Pool = c => !c.Animated, Score = c => c.Quality + Noise() },
            new Cat { Show = "Annie Awards", Key = "annie_film", De = "Bester Animationsfilm", En = "Best Animated Feature", Pool = c => c.Animated, Score = c => c.Quality + Noise() },
            new Cat { Show = "Annie Awards", Key = "annie_series", De = "Beste Animationsserie", En = "Best Animated Series", Kind = 1, Pool = c => c.Animated, Score = c => c.Quality + Noise() },
            new Cat { Show = "Oscars", Key = "osc_film", De = "Bester Film", En = "Best Picture", Pool = c => !c.Animated, Score = c => c.Quality * 1.05 + Noise() },
            new Cat { Show = "Oscars", Key = "osc_dir", De = "Beste Regie", En = "Best Director", Pool = c => true, Score = c => TalentScore(c, a => a.Director, G.Rand(55, 92)) + Noise(), Who = c => Who(c, 0) },
            new Cat { Show = "Oscars", Key = "osc_script", De = "Bestes adaptiertes Drehbuch", En = "Best Adapted Screenplay", Pool = c => c.Adapted, Score = c => TalentScore(c, a => a.Writer, G.Rand(55, 92)) + Noise(), Who = c => Who(c, 1) },
            new Cat { Show = "Oscars", Key = "osc_actor", De = "Beste Hauptrolle", En = "Best Actor", Pool = c => !c.Animated, Score = c => TalentScore(c, a => a.Star, G.Rand(55, 92)) + Noise(), Who = c => Who(c, 2) },
            new Cat { Show = "Oscars", Key = "osc_supp", De = "Beste Nebenrolle", En = "Best Supporting Actor", Pool = c => !c.Animated, Score = c => TalentScore(c, a => SupportId(a), G.Rand(55, 92)) + Noise(), Who = c => Who(c, 5) },
            new Cat { Show = "Oscars", Key = "osc_music", De = "Beste Filmmusik", En = "Best Original Score", Pool = c => true, Score = c => TalentScore(c, a => a.Composer, G.Rand(55, 92)) + Noise(), Who = c => Who(c, 3) },
            new Cat { Show = "Golden Globes", Key = "gg_comedy", De = "Beste Komödie / Musical", En = "Best Comedy or Musical", Pool = c => c.Genre == 5 || c.Genre == 12, Score = c => c.Quality + 3 + Noise() },
            new Cat { Show = "Oscars", Key = "osc_anim", De = "Bester Animationsfilm", En = "Best Animated Feature", Pool = c => c.Animated && G.Year >= 2002, Score = c => c.Quality + Noise() },
            new Cat { Show = "Oscars", Key = "osc_vfx", De = "Beste visuelle Effekte", En = "Best Visual Effects", Pool = c => !c.Animated, Score = c => c.Quality * 0.5 + Math.Log10(1 + c.Budget / Math.Max(0.1, CpiIdx) / 1e6) * 20 + Noise() },
            new Cat { Show = "Goldene Himbeere", Key = "razzie_film", De = "Schlechtester Film", En = "Worst Picture", Pool = c => c.Quality < 42, Score = c => 100 - c.Quality + Noise(), Worst = true },
            new Cat { Show = "Goldene Himbeere", Key = "razzie_actor", De = "Schlechteste Hauptrolle", En = "Worst Actor", Pool = c => c.Quality < 42 && !c.Animated, Score = c => 100 - c.Quality + Noise(), Who = c => Who(c, 2), Worst = true },
            new Cat { Show = "Emmys", Key = "emmy_drama", De = "Beste Dramaserie", En = "Outstanding Drama Series", Kind = 1, Pool = c => !c.Animated, Score = c => c.Quality + Noise() },
            new Cat { Show = "Emmys", Key = "emmy_actor", De = "Beste Hauptrolle (Serie)", En = "Lead Actor (Series)", Kind = 1, Pool = c => !c.Animated, Score = c => TalentScore(c, a => a.Star, G.Rand(55, 92)) + Noise(), Who = c => Who(c, 2) },
            new Cat { Show = "Emmys", Key = "emmy_writing", De = "Bestes Drehbuch (Serie)", En = "Writing (Series)", Kind = 1, Pool = c => true, Score = c => TalentScore(c, a => a.Writer, G.Rand(55, 92)) + Noise(), Who = c => Who(c, 1) },
            new Cat { Show = "Emmys", Key = "emmy_anim", De = "Beste Animationsserie", En = "Outstanding Animated Program", Kind = 1, Pool = c => c.Animated, Score = c => c.Quality + Noise() },
        };

        static int SupportId(Adaptation a) { var s = a.Cast?.Where(x => x.Kind == 1).OrderByDescending(x => Tal(x.Id)?.Skill ?? 0).FirstOrDefault(); return s != null ? s.Id : -1; }
        static int RoleId(Adaptation a, int role) => role == 0 ? a.Director : role == 1 ? a.Writer : role == 3 ? a.Composer : role == 5 ? SupportId(a) : a.Star;

        static string Who(ChartFilm c, int role)
        {
            var a = MineOf(c);
            if (a != null) { var t = Tal(RoleId(a, role)); if (t != null) return t.Name; }
            if (role == 3) { if (string.IsNullOrEmpty(c.Composer)) c.Composer = PersonFor(3); return c.Composer; }
            if (role == 5) { if (string.IsNullOrEmpty(c.Support)) c.Support = PersonFor(2); return c.Support; }
            if (role == 0) { if (string.IsNullOrEmpty(c.Director)) c.Director = PersonFor(0); return c.Director; }
            if (role == 2) { if (string.IsNullOrEmpty(c.Star)) c.Star = PersonFor(2); return c.Star; }
            if (string.IsNullOrEmpty(c.Writer)) c.Writer = PersonFor(1);
            return c.Writer;
        }

        /// <summary>Termine: Golden Globes im Januar, Annie Awards im Februar, Oscars und Goldene Himbeere im März, Emmys im September.</summary>
        public static string NextShows()
        {
            var l = new List<string>();
            if (G.Year >= 1976) l.Add(Loc.T("Golden Globes (Januar)", "Golden Globes (January)"));
            if (G.Year >= 1992) l.Add(Loc.T("Annie Awards (Februar)", "Annie Awards (February)"));
            l.Add(Loc.T("Oscars (März)", "Oscars (March)"));
            if (G.Year >= 1981) l.Add(Loc.T("Goldene Himbeere (März)", "Golden Raspberries (March)"));
            l.Add(Loc.T("Emmys (September)", "Emmys (September)"));
            return string.Join(" · ", l);
        }

        static void Awards()
        {
            string show = G.Month == 1 ? "Golden Globes" : G.Month == 2 ? "Annie Awards" : G.Month == 3 ? "Oscars" : G.Month == 9 ? "Emmys" : null;
            if (show == null) return;
            var shows = new List<string> { show };
            if (show == "Oscars" && G.Year >= 1981) shows.Add("Goldene Himbeere");
            foreach (var sh in shows)
            {
                if (sh == "Annie Awards" && G.Year < 1992) continue;
                if (F.ShowDone.TryGetValue(sh, out int y) && y == G.Year) continue;
                F.ShowDone[sh] = G.Year;
                RunShow(sh);
            }
        }

        static List<ChartFilm> SeriesPool()
        {
            var l = new List<ChartFilm>();
            int from = G.Now - 48;
            foreach (var a in Adaptations.All.Where(x => x.Ver >= 112 && x.Format >= 2 && x.Status == 2 && x.ReleaseWeek >= from))
                l.Add(new ChartFilm { Title = a.Title + (a.Season > 1 ? Loc.T($" (Staffel {a.Season})", $" (season {a.Season})") : ""), Studio = a.Own ? a.SoldTo : a.Partner, AdaptId = a.Id, Animated = a.Format == 3, Quality = a.Quality, Adapted = true, GameAdapt = true });
            F.Series.RemoveAll(c => c.ReleaseWeek < G.Now - 96);
            if (!F.Series.Any(c => c.ReleaseWeek >= from))
                for (int i = 0; i < 9; i++)
                {
                    bool anim = i >= 6;
                    var partners = Adaptations.Partners.Where(p => G.Year >= p.From && G.Year <= p.To && (anim ? p.Kind == 3 : p.Kind == 2)).ToList();
                    F.Series.Add(new ChartFilm { Title = FilmTitle(), Studio = partners.Count > 0 ? partners[UnityEngine.Random.Range(0, partners.Count)].Name : "HBO", Animated = anim, Quality = G.Clamp(68 + G.Gauss() * 12, 30, 98), ReleaseWeek = G.Now - UnityEngine.Random.Range(0, 40), Star = anim ? "" : PersonFor(2), Director = PersonFor(0), Writer = PersonFor(1) });
                }
            l.AddRange(F.Series.Where(c => c.ReleaseWeek >= from));
            return l;
        }

        static void RunShow(string show)
        {
            var films = F.Charts.Where(c => c.ReleaseWeek >= (G.Year - 1) * 48 && c.ReleaseWeek < G.Year * 48).ToList();
            List<ChartFilm> series = null;
            int myNoms = 0, myWins = 0; var mineWon = new List<string>();
            foreach (var cat in Cats().Where(c => c.Show == show))
            {
                var pool = cat.Kind == 0 ? films : (series ?? (series = SeriesPool()));
                var cands = pool.Where(cat.Pool).Select(c => new { c, s = cat.Score(c) + Push(c, cat) }).OrderByDescending(x => x.s).Take(5).ToList();
                if (cands.Count < 2) continue;
                var win = cands.OrderByDescending(x => x.s + G.Gauss() * 4).First();
                foreach (var x in cands)
                {
                    bool mine = x.c.AdaptId >= 0;
                    string who = cat.Who != null ? cat.Who(x.c) : "";
                    F.Awards.Add(new FilmAward { Year = G.Year, Show = show, Cat = Loc.De ? cat.De : cat.En, Title = x.c.Title, Who = who, Mine = mine, Won = x == win });
                    if (!mine)
                    {
                        if (x == win && !cat.Worst) { var t = ByName(who); if (t != null) { t.Wins++; t.Fame = Math.Min(100, t.Fame + 4); } }
                        continue;
                    }
                    myNoms++;
                    if (x == win) { myWins++; mineWon.Add((Loc.De ? cat.De : cat.En) + (who != "" ? " (" + who + ")" : "")); Effect(x.c, cat, true); }
                    else Effect(x.c, cat, false);
                }
            }
            if (F.Awards.Count > 1500) F.Awards.RemoveRange(0, F.Awards.Count - 1500);
            if (myNoms > 0)
            {
                bool worst = show == "Goldene Himbeere";
                string sname = worst && !Loc.De ? "Golden Raspberry Awards" : show;
                News.Add(worst
                    ? Loc.T($"{sname}: {myNoms} „Nominierung(en)“ für deine Verfilmungen" + (myWins > 0 ? $", {myWins} „Preis(e)“: {string.Join(", ", mineWon)}." : "."), $"{sname}: {myNoms} \"nomination(s)\" for your adaptations" + (myWins > 0 ? $", {myWins} \"award(s)\": {string.Join(", ", mineWon)}." : "."))
                    : Loc.T($"{sname}: {myNoms} Nominierung(en) für deine Verfilmungen" + (myWins > 0 ? $", {myWins} gewonnen: {string.Join(", ", mineWon)}." : ", leider kein Preis."), $"{sname}: {myNoms} nomination(s) for your adaptations" + (myWins > 0 ? $", {myWins} won: {string.Join(", ", mineWon)}." : ", no wins this time.")),
                    News.Own, G.PlayerId, true);
            }
        }

        static void Effect(ChartFilm c, Cat cat, bool won)
        {
            var a = MineOf(c); if (a == null) return;
            var ip = G.Game(a.IpGameId);
            double pts = cat.Worst ? (won ? -25 : -5) : won ? (cat.Key == "osc_film" ? 80 : 40) : 8;
            if (ip && !a.Foreign) { try { ip.AddIpPoints((float)pts); } catch { } }
            if (!cat.Worst && won) { try { Reputation.Change(1, c.Title); } catch { } }
            if (HasStudio && a.Own) F.Studio.Reputation = G.Clamp(F.Studio.Reputation + (cat.Worst ? (won ? -3 : -1) : won ? 4 : 1), 0, 100);
            Cinema.OnAward(a, cat.Worst, won, cat.Key == "osc_film");
            int role = cat.Key.Contains("dir") ? 0 : cat.Key.Contains("script") || cat.Key.Contains("writing") ? 1 : cat.Key.Contains("actor") ? 2 : cat.Key.Contains("music") ? 3 : cat.Key.Contains("supp") ? 5 : -1;
            if (role >= 0)
            {
                var t = Tal(RoleId(a, role));
                if (t != null) { if (cat.Worst) t.Fame = Math.Max(0, t.Fame - (won ? 6 : 2)); else { t.Fame = Math.Min(100, t.Fame + (won ? 8 : 3)); if (won) { t.Wins++; t.Skill = Math.Min(99, t.Skill + 1); } } }
            }
        }

        public static IEnumerable<FilmAward> MyAwards() => F == null ? Enumerable.Empty<FilmAward>() : F.Awards.Where(x => x.Mine);

        // ===================================================================== Takt
        public static void RegisterHandlers() { Decisions.Register("film_park", OnPark); Cinema.RegisterHandlers(); }

        public static void Weekly()
        {
            if (!On) return;
            EnsurePool();
            Announce();
            foreach (var c in F.Upcoming.Where(c => c.ReleaseWeek <= G.Now).ToList()) { F.Upcoming.Remove(c); StartFilm(c); F.Charts.Add(c); }
            foreach (var c in F.Charts.Where(c => !c.Done && c.AdaptId < 0 && c.ReleaseWeek < G.Now)) Advance(c);
            F.Charts.RemoveAll(c => c.Done && c.ReleaseWeek < G.Now - 2 * 48 && c.AdaptId < 0);
            if (F.Charts.Count > 500) F.Charts.RemoveRange(0, F.Charts.Count - 500);
            Cinema.Weekly();
        }

        public static void Monthly()
        {
            if (!On) return;
            NpcAdaptations();
            ParkOffers();
            ParkMonthly();
            if (HasStudio)
            {
                double o = Overhead();
                G.Pay(o, Book.MiscExpense, "film.studio"); F.StudioCostTotal += o; F.YearCost += o;
            }
            foreach (var u in F.Universes) u.Fatigue = Math.Max(0, u.Fatigue * 0.97 - 0.3);
            F.Climate *= 0.985;
            Awards();
            Cinema.Monthly();
        }

        public static void YearStart() { if (F != null) { F.YearIncome = 0; F.YearCost = 0; Cinema.YearStart(); } }

        // ===================================================================== Hinweise
        public static IEnumerable<Reports.Alert> Alerts()
        {
            if (!On) yield break;
            foreach (var a in Adaptations.All.Where(x => x.Status == 1 && x.Format <= 1 && x.ReleaseWeek - G.Now <= 8 && x.ReleaseWeek >= G.Now && (x.Own || x.Control >= 2)).ToList())
            {
                double comp = CompetitionAt(a.ReleaseWeek, a.Id);
                double mine = a.Budget * 2.5 * 0.45;
                if (comp > mine * 1.2)
                    yield return new Reports.Alert { Level = 1, Bar = "film", Link = a.Own && Cinema.Ext ? "w:CineWin:2" : "w:FilmWin:0", Entry = a.Own && Cinema.Ext ? "w:CineWin:2" : "w:FilmWin:0", Text = Loc.T($"„{a.Title}“: starke Konkurrenz am Starttermin ({G.MonthYear(a.ReleaseWeek)}) – Termin verschieben?", $"\"{a.Title}\": strong competition on the release date ({G.MonthYear(a.ReleaseWeek)}) – move the date?") };
            }
            if (HasStudio && OwnRunning == 0 && !Adaptations.All.Any(a => a.Own && a.InRun))
                yield return new Reports.Alert { Level = 0, Bar = "film", Link = Cinema.Ext ? "w:CineWin:1" : "w:FilmWin:1", Entry = Cinema.Ext ? "w:CineWin:1" : "w:FilmWin:1", Text = Loc.T($"Filmstudio {StudioName} ohne Projekt – die Gemeinkosten laufen weiter ({G.MoneyShort(Overhead())} im Monat)", $"Film studio {StudioName} has no project – overhead keeps running ({G.MoneyShort(Overhead())} a month)") };
        }
    }
}
