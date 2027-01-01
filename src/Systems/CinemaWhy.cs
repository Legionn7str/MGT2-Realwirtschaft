using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>Ein Posten einer Rechnung (seit 1.18.3). Die Formeln schreiben ihre Summanden und Faktoren beim Rechnen mit.</summary>
    public class Part
    {
        public string Key = "", Why = ""; public double V;

        static Part Get(List<Part> t, string key, double start)
        {
            var x = t.FirstOrDefault(o => o.Key == key);
            if (x == null) t.Add(x = new Part { Key = key, V = start });
            return x;
        }
        static void Note(Part x, string why) { if (!string.IsNullOrEmpty(why) && !x.Why.Contains(why)) x.Why += (x.Why == "" ? "" : ", ") + why; }

        /// <summary>Summand notieren und unverändert zurückgeben. Posten mit gleichem Schlüssel werden zusammengezählt.</summary>
        public static double Add(List<Part> t, string key, double v, string why = null)
        {
            if (t != null && (Math.Abs(v) > 1e-9 || why != null)) { var x = Get(t, key, 0); x.V += v; Note(x, why); }
            return v;
        }
        /// <summary>Faktor notieren und unverändert zurückgeben.</summary>
        public static double Mul(List<Part> t, string key, double f, string why = null)
        {
            if (t != null && Math.Abs(f - 1) > 1e-9) { var x = Get(t, key, 1); x.V *= f; Note(x, why); }
            return f;
        }
    }

    public static partial class Cinema
    {
        // ===================================================================== Prognose mit Rechenweg
        /// <summary>Eine Zeile der Geldrechnung für schwachen, normalen und starken Verlauf.</summary>
        public class Money { public string Key = "", Why = ""; public double[] V = new double[3]; }

        public class Forecast
        {
            public double QLow, QMid, QHigh, ALow, AMid, AHigh, GLow, GMid, GHigh, PLow, PMid, PHigh, Cost, Pull;
            /// <summary>Einnahmen und Kosten; die Summe jeder Spalte ist genau das Ergebnis.</summary>
            public List<Money> Rows = new List<Money>();
            /// <summary>Rechenweg im mittleren Fall: Kritik, Publikum (Summanden), Zuschauerzahl (Faktoren).</summary>
            public List<Part> Q = new List<Part>(), A = new List<Part>(), Reach = new List<Part>();
            public string Buyer = "", Outlet = "";
            public double Rent;

            public void Row(string key, int i, double v, string why = null)
            {
                if (Math.Abs(v) < 0.5) return;
                var r = Rows.FirstOrDefault(x => x.Key == key); if (r == null) Rows.Add(r = new Money { Key = key });
                r.V[i] += v; if (!string.IsNullOrEmpty(why)) r.Why = why;
            }
            public double Sum(int i) => Rows.Sum(r => r.V[i]);
            public void Put(int i, Adaptations.Eval e, double g)
            {
                if (i == 0) { QLow = e.Q; ALow = e.Aud; GLow = g; } else if (i == 1) { QMid = e.Q; AMid = e.Aud; GMid = g; } else { QHigh = e.Q; AHigh = e.Aud; GHigh = g; }
            }
            public void Close() { PLow = Sum(0); PMid = Sum(1); PHigh = Sum(2); }
        }

        static double MidMultiple(double s)
        {
            double[] x = { 20, 45, 65, 82, 95 }, y = { 0.6, 1.6, 2.9, 4.6, 6.8 };
            if (s <= x[0]) return y[0];
            for (int i = 1; i < x.Length; i++) if (s <= x[i]) return y[i - 1] + (y[i] - y[i - 1]) * (s - x[i - 1]) / (x[i] - x[i - 1]);
            return y[4];
        }

        /// <summary>Einnahmen nach dem Start, so wie sie das Spiel später bucht: Kino, Heimkino, Fernsehen oder Serienverkauf.</summary>
        static void IncomeRows(Forecast f, Adaptation a, int i, Adaptations.Eval e, double g)
        {
            double sum = 0;
            void Inc(string key, double x, string why = null) { f.Row(key, i, x, why); sum += x; }
            if (a.Format <= 1)
            {
                double cut = a.Foreign ? 0.03 : a.Royalty, anc = Adaptations.AncShare, home = g * Adaptations.HomeVideoFactor(G.Year), pay = g * Adaptations.PayTvFactor(G.Year), free = g * Adaptations.FreeTvFactor;
                var o = OutletFor(a); if (o != null) { f.Outlet = o.Name; pay *= 0.25; }
                Inc("rent", g * f.Rent, Loc.T($"{f.Rent * 100:0} % der Kasse, den Rest behalten die Kinos", $"{f.Rent * 100:0}% of the box office, cinemas keep the rest"));
                Inc("home", home * anc, Loc.T($"{anc * 100:0} % der Umsätze", $"{anc * 100:0}% of sales"));
                Inc("tv", (pay + free) * anc, o != null ? Loc.T($"weniger, weil der Film bei {o.Name} läuft", $"less, because the film runs on {o.Name}") : Loc.T($"{anc * 100:0} % der Umsätze", $"{anc * 100:0}% of sales"));
                if (cut > 0) Inc("owner", -(g + (home + pay + free) * anc) * cut, Loc.T($"{cut * 100:0.#} % für den Rechteinhaber", $"{cut * 100:0.#}% for the rights owner"));
            }
            else
            {
                var o = OutletFor(a); var buy = o == null ? Adaptations.SeriesBuyer(a.Format) : null;
                double reach = Math.Max(e.Reach, o != null ? OutletReach(o) : buy?.Reach ?? 0.6);
                if (o != null) f.Outlet = o.Name;
                else { f.Buyer = buy?.Name ?? "HBO"; Inc("sale", Adaptations.SeriesLicence(a, e.Aud, reach), Loc.T($"voraussichtlich {f.Buyer}, je beliebter, desto mehr", $"probably {f.Buyer}, the more popular the better")); }
                Inc("rerun", a.Budget * 0.15 * (0.5 + e.Aud / 100.0), Loc.T("Ausland, Wiederholungen, Box-Sets", "abroad, reruns, box sets"));
            }
            if (a.CoShare > 0) f.Row("co", i, -sum * a.CoShare, Loc.T($"{a.CoShare * 100:0} % der Einnahmen", $"{a.CoShare * 100:0}% of income"));
        }

        public static Forecast Predict(FilmPackage p)
        {
            var a = Make(p);
            var f = new Forecast { Cost = Total(p) };
            f.Pull = Film.StarPull(a);
            SplitRegions(a); f.Rent = a.Rent > 0 ? a.Rent : 0.45;
            var plan = Schedule(p); int parts = PartsOf(p); double own = 1 - p.CoShare, b = Budget(p) * parts;
            for (int i = 0; i < 3; i++)
            {
                double z = i == 0 ? -0.9 : i == 1 ? 0 : 0.9;
                var e = i == 1 ? Adaptations.Evaluate(a, 0, 0, f.Q, f.A, f.Reach) : Adaptations.Evaluate(a, z, z * 0.5);
                double Gross(Adaptation x, Adaptations.Eval v, StartSlot s) => p.Format > 1 ? 0 : Adaptations.GrossFor(x, v, MidMultiple(0.55 * v.Q + 0.45 * v.Aud), s.Fixed ? s.Week : G.Now + 80) / (s.Fixed ? 1 : Adaptations.ReleaseSeason(G.Now + 80)) * (i == 0 ? 0.70 : i == 2 ? 1.12 : 0.90);   // übliche Konkurrenz am Starttermin ist eingerechnet
                double g = Gross(a, e, plan[0]), all = g;
                IncomeRows(f, a, i, e, g);
                // Filme am Stück: Die weiteren Teile hängen davon ab, wie der vorige ankommt
                var part = a; var ev = e; double last = g;
                for (int k = 2; k <= parts; k++) { part = NextGuess(part, ev, last); Window(part, plan[k - 1]); ev = Adaptations.Evaluate(part, z, z * 0.5); last = Gross(part, ev, plan[k - 1]); all += last; IncomeRows(f, part, i, ev, last); }
                f.Row("budget", i, -b * own); f.Row("fees", i, -Fees(p) * own);
                if (p.Format <= 1) f.Row("mkt", i, -b * MktPct(p.Mkt) * own, MktName(p.Mkt));
                f.Row("script", i, -ScriptCost(p));
                f.Put(i, e, all);
            }
            f.Close();
            return f;
        }

        // ===================================================================== Laufende Projekte
        /// <summary>
        /// Wie viel von der Tagesform ist schon zu sehen (0–1)? Am Anfang nichts, mit jeder Drehwoche etwas mehr, nach einer
        /// Testvorführung das meiste. Verborgen bleibt der Rest bis zur Premiere.
        /// </summary>
        public static double Known(Adaptation a)
        {
            double k = G.Clamp((Progress(a) - 0.2) / 0.7, 0, 1) * 0.5;
            return a.Screens.Count == 0 ? k : Math.Max(k, a.Screens.Count == 1 ? 0.75 : a.Screens.Count == 2 ? 0.88 : 0.96);
        }

        /// <summary>Was die eigene Produktion bis zum Start noch kostet (Budget-Raten und Kinowerbung).</summary>
        public static double StillDue(Adaptation a) => a.Status != 1 ? 0 : (a.Budget * ((a.Halfway ? 0 : 0.4) + 0.3) + (a.Format <= 1 ? a.Budget * MktPct(a.Mkt) : 0)) * (1 - a.CoShare);

        /// <summary>Erwartung für ein laufendes Projekt: echter Starttermin, echte Konkurrenz, bisherige Ausgaben.</summary>
        public static Forecast PredictRun(Adaptation src)
        {
            Roll(src);
            var a = src.Shallow();
            if (a.Format <= 1) SplitRegions(a);
            var f = new Forecast { Rent = a.Rent > 0 ? a.Rent : 0.45, Pull = Film.StarPull(a) };
            double k = Known(src), due = StillDue(a); f.Cost = a.Spent + due;
            for (int i = 0; i < 3; i++)
            {
                double w = i == 0 ? -0.9 : i == 1 ? 0 : 0.9, zq = a.NoiseQ * k + w * (1 - k), za = a.NoiseA * k + w * 0.5 * (1 - k);
                var e = i == 1 ? Adaptations.Evaluate(a, zq, za, f.Q, f.A, f.Reach) : Adaptations.Evaluate(a, zq, za);
                double score = 0.55 * e.Q + 0.45 * e.Aud, g = 0;
                if (a.Format <= 1)
                {
                    g = Adaptations.GrossFor(a, e, MidMultiple(score) * (1 + a.BoxAdj), a.ReleaseWeek) * (i == 0 ? 0.78 : i == 1 ? 1 : 1.24);
                    double comp = Film.CompetitionAt(a.ReleaseWeek, a.Id);
                    g *= 1 - 0.35 * comp / (comp + g * Film.LegsFor(e.Aud) + 1);
                }
                IncomeRows(f, a, i, e, g);
                f.Row("got", i, a.Income); f.Row("spent", i, -a.Spent, Loc.T("schon bezahlt", "already paid")); f.Row("due", i, -due, Loc.T("Budget-Raten und Werbung bis zum Start", "budget instalments and marketing until release"));
                f.Put(i, e, g);
            }
            f.Close();
            return f;
        }

        static string WaitText(Adaptation a) { var p = PrevPart(a); return Loc.T($"Der Schnitt beginnt, sobald „{p?.Title}“ im Kino ist.", $"Editing starts once \"{p?.Title}\" is in cinemas."); }

        // ------------------------------------------------------------ Testvorführung
        public const int MaxTests = 3;
        public static double TestCost(Adaptation a) => Math.Max(0.04e6 * CpiIdx, a.Budget * 0.004);
        public static bool CanTest(Adaptation a, out string why)
        {
            why = null; double p = Progress(a);
            if (a.Status != 1 || !a.Own) why = Loc.T("Nur während der Produktion.", "Only during production.");
            else if (a.Screens.Count >= MaxTests) why = Loc.T("Drei Vorführungen sind genug, mehr verraten nichts Neues.", "Three screenings are enough, more won't tell you anything new.");
            else if (Waits(a)) why = WaitText(a);
            else if (p < 0.6) why = Loc.T("Erst wenn ein Rohschnitt steht (nach dem Dreh).", "Only once there is a rough cut (after shooting).");
            else if (G.Now >= a.ReleaseWeek - 1) why = Loc.T("Zu spät, die Premiere steht an.", "Too late, the premiere is coming.");
            else if (a.Screens.Count > 0 && G.Now - a.Screens.Last().Week < 3) why = Loc.T("Drei Wochen Abstand zur letzten Vorführung.", "Three weeks after the last screening.");
            return why == null;
        }

        /// <summary>Testpublikum einladen: verrät recht genau, wo der Film steht, und nennt Stärken und Schwächen.</summary>
        public static string TestScreening(Adaptation a, bool free = false)
        {
            if (!free) { if (!CanTest(a, out string why)) return why; double c = TestCost(a); if (!Film.Afford(c * (1 - a.CoShare))) return Need(c); Adaptations.OwnCost(a, c, "film.budget"); }
            AddScreen(a);
            var s = a.Screens.Last();
            string t = Loc.T($"Testvorführung von „{a.Title}“: Kritik etwa {s.Q:0} %, Publikum etwa {s.A:0} %.", $"Test screening of \"{a.Title}\": critics about {s.Q:0}%, audience about {s.A:0}%.");
            a.Log.Add(G.MonthYear(G.Now) + ": " + t); if (!free) News.Add(t, News.Own, G.PlayerId, true);
            return null;
        }

        static void AddScreen(Adaptation a)
        {
            Roll(a);
            var q = new List<Part>(); var au = new List<Part>();
            var e = Adaptations.Evaluate(a, a.NoiseQ, a.NoiseA, q, au);
            double err = a.Screens.Count == 0 ? 4 : 2.5;
            var s = new TestScreen { Week = G.Now, Err = err, Q = G.Clamp(e.Q + G.Rand(-err, err) * 0.8, 5, 98), A = G.Clamp(e.Aud + G.Rand(-err, err) * 0.8, 5, 98) };
            // Das Testpublikum lobt, was in der Rechnung am stärksten zählt, und bemängelt, was am weitesten von „richtig gut“ weg ist
            s.Praise = string.Join(",", Praised(q, au)); s.Blame = string.Join(",", Weak(a, q, au).Take(MaxTests).Select(x => x.Key));
            a.Screens.Add(s);
        }

        static List<string> Praised(List<Part> q, List<Part> au)
        {
            string[] seen = { "dir", "writer", "script", "cast", "chem", "music", "dept", "loc", "fid", "tone", "sequel", "return", "reboot", "genre" };
            return q.Concat(au.Where(x => x.Key == "return" || x.Key == "reboot" || x.Key == "fid" || x.Key == "tone")).Where(x => seen.Contains(x.Key)).GroupBy(x => x.Key).Select(g => new Part { Key = g.Key, V = g.Sum(x => x.V) })
                .Where(x => x.V >= 1).OrderByDescending(x => x.V).Take(3).Select(x => x.Key).ToList();
        }

        // ------------------------------------------------------------ Schwächen beheben (seit 1.19.4)
        /// <summary>Was sich im Schnitt noch beheben lässt, das Schwächste zuerst. <c>V</c> ist der Abstand zu einem richtig guten Wert. Gelobtes und schon Behobenes fehlt.</summary>
        static List<Part> Weak(Adaptation a, List<Part> q, List<Part> au)
        {
            bool anim = a.Format == 1 || a.Format == 3; var good = Praised(q, au); var l = new List<Part>();
            void Goal(string key, double goal, bool on = true) { double gap = goal - q.Where(x => x.Key == key).Sum(x => x.V); if (on && gap >= 0.5 && !good.Contains(key) && !a.Fixes.Contains(key)) l.Add(new Part { Key = key, V = gap }); }
            Goal("dir", 9); Goal("writer", 6.5); Goal("script", 9, a.Src == 1); Goal("cast", 7); Goal("chem", 3.5, a.Cast.Count(c => c.Kind == 0) > 1);
            Goal("music", 3.5); Goal("dept", anim ? 10 : 6.5, anim || a.Genre >= 0 && UsesVfx(a.Genre)); Goal("loc", 3.5, !anim); Goal("fid", 2, a.Fidelity == 0 && (a.Src == 0 || a.Src == 2));
            return l.OrderByDescending(x => x.V).ToList();
        }

        static string FixName(string key, bool anim)
        {
            switch (key)
            {
                case "dir": return Loc.T("Tempo anziehen", "Tighten the pacing");
                case "writer": return Loc.T("Dialoge neu aufnehmen", "Re-record dialogue");
                case "script": return Loc.T("Handlung klarer erzählen", "Tell the story more clearly");
                case "cast": return Loc.T("Rollen besser zur Geltung bringen", "Give the roles more room");
                case "chem": return Loc.T("Gemeinsame Szenen nachlegen", "Add scenes for the leads together");
                case "music": return Loc.T("Filmmusik überarbeiten", "Rework the score");
                case "dept": return anim ? Loc.T("Animation ausbessern", "Polish the animation") : Loc.T("Effekte nachbessern", "Polish the effects");
                case "loc": return Loc.T("Schauplätze aufwerten", "Improve the settings");
                default: return Loc.T("Näher an die Vorlage rücken", "Move closer to the source");
            }
        }

        /// <summary>Die drei größten Schwächen als Eingriff. Wie viel es bringt, hängt davon ab, wie groß die Schwäche ist.</summary>
        public static List<Tweak> Fixes(Adaptation a)
        {
            if (a.Genre < 0 || a.Screens.Count == 0) return new List<Tweak>();
            var q = new List<Part>(); var au = new List<Part>(); Adaptations.Evaluate(a, 0, 0, q, au); bool anim = a.Format == 1 || a.Format == 3;
            return Weak(a, q, au).Take(MaxTests).Select(w =>
            {
                double g = G.Clamp(1.2 + w.V * 0.35, 1.6, 3.4), gq = w.Key == "fid" ? g * 0.5 : g, ga = w.Key == "fid" ? g * 1.5 : g * 0.6; bool big = w.Key == "dept" || w.Key == "loc" || w.Key == "chem";
                return new Tweak { Key = w.Key, Name = FixName(w.Key, anim), Info = Loc.T("Das hat das Testpublikum bemängelt. Je größer die Schwäche, desto mehr bringt es.", "The test audience criticised this. The bigger the weakness, the more it helps."), Cost = a.Budget * (big ? 0.015 : 0.01), From = 0.6, To = 0.95, NeedTest = true, Fx = x => { x.QAdj += gq; x.AAdj += ga; } };
            }).ToList();
        }

        /// <summary>So viele Schwächen lassen sich gerade noch beheben: eine je Testvorführung.</summary>
        public static int FixesFree(Adaptation a) => Math.Max(0, a.Screens.Count - a.Fixes.Count);

        /// <summary>null = geht; sonst der Grund.</summary>
        public static string FixBlock(Adaptation a)
        {
            if (a.Status != 1 || !a.Own) return Loc.T("Nur während der Produktion.", "Only during production.");
            if (Progress(a) > 0.95 || G.Now >= a.ReleaseWeek - 2) return Loc.T("dafür ist es zu spät", "too late for that");
            if (a.Screens.Count == 0) return Loc.T("erst nach einer Testvorführung", "only after a test screening");
            if (FixesFree(a) == 0) return Loc.T("nach der nächsten Testvorführung", "after the next test screening");
            return null;
        }

        public static string DoFix(Adaptation a, string key)
        {
            string e = FixBlock(a); if (e != null) return e;
            var t = Fixes(a).FirstOrDefault(x => x.Key == key); if (t == null) return Loc.T("Das ist schon behoben.", "That is already fixed.");
            if (!Film.Afford(t.Cost * (1 - a.CoShare))) return Need(t.Cost);
            Adaptations.OwnCost(a, t.Cost, "film.budget");
            t.Fx(a); a.Fixes.Add(key);
            a.Log.Add(G.MonthYear(G.Now) + ": " + t.Name);
            return null;
        }

        // ------------------------------------------------------------ Eingriffe
        /// <summary>Etwas, das sich während der Produktion noch ändern lässt. <c>Fx</c> ändert nur Zahlen – damit lässt sich die Wirkung vorher ausrechnen.</summary>
        public class Tweak { public string Key, Name, Info; public double Cost, From, To = 1; public int Weeks; public bool NeedTest, Film; public Func<Adaptation, bool> Fits; public Action<Adaptation> Fx; }

        public static List<Tweak> Tweaks(Adaptation a)
        {
            double b = a.Budget; bool anim = a.Format == 1 || a.Format == 3;
            double s = a.Screens.Count > 0 ? 0.55 * a.Screens.Last().Q + 0.45 * a.Screens.Last().A : 60;
            var l = new List<Tweak>
            {
                new Tweak { Key = "rewrite", Name = Loc.T("Drehbuch noch einmal überarbeiten", "Rewrite the script once more"), Info = Loc.T("Ein frischer Blick auf Dialoge und Ende, bevor es losgeht.", "A fresh look at dialogue and ending before it starts."), Cost = b * 0.01, To = 0.18, Weeks = 2, Fx = x => x.QAdj += 1.5 },
                new Tweak { Key = "rehearse", Name = Loc.T("Mehr Proben", "More rehearsals"), Info = Loc.T("Die Darsteller spielen sich ein.", "The cast finds its rhythm."), Cost = b * 0.01, To = 0.25, Weeks = 1, Fits = x => !anim, Fx = x => { x.QAdj += 0.7; x.AAdj += 0.7; } },
                new Tweak { Key = "days", Name = anim ? Loc.T("Mehr Zeit für die Animation", "More time for the animation") : Loc.T("Zusätzliche Drehtage", "Extra shooting days"), Info = Loc.T("Mehr Sorgfalt statt Hetze.", "Care instead of haste."), Cost = b * 0.05, From = 0.18, To = 0.6, Weeks = 3, Fx = x => x.QAdj += 2 },
                new Tweak { Key = "fx", Name = Loc.T("Effekte aufwerten", "Upgrade the effects"), Info = Loc.T("Mehr Schauwerte für Genres, in denen sie zählen.", "More spectacle for genres where it matters."), Cost = b * 0.06, From = 0.3, To = 0.85, Fits = x => x.Genre >= 0 && UsesVfx(x.Genre) && !anim, Fx = x => { x.QAdj += 1; x.AAdj += 2; } },
                new Tweak { Key = "premium", Name = PremiumName(), Info = Loc.T("Größere Bilder, teurere Karten: mehr Einspiel.", "Bigger pictures, pricier tickets: more box office."), Cost = b * 0.05, To = 0.85, Film = true, Fits = x => !x.Premium, Fx = x => x.Premium = true },
                new Tweak { Key = "reshoot", Name = Loc.T("Nachdreh", "Reshoots"), Info = Loc.T("Schwache Szenen neu drehen. Hilft am meisten, wenn der Film noch nicht funktioniert: Was beim Dreh unglücklich lief, zählt danach nur noch halb.", "Shoot weak scenes again. Helps most when the film doesn't work yet: whatever went wrong on set counts only half afterwards."), Cost = b * 0.09, From = 0.6, To = 0.95, Weeks = 6, NeedTest = true, Fx = x => { SoftenLuck(x); x.QAdj += s < 60 ? 6 : s < 75 ? 3.5 : 1.5; x.AAdj += s < 60 ? 3 : s < 75 ? 2 : 1; } },
                new Tweak { Key = "cutA", Name = Loc.T("Schnitt fürs Publikum", "Cut for the audience"), Info = Loc.T("Schneller und gefälliger: Das Publikum freut sich, die Kritik weniger.", "Faster and more pleasing: audiences like it, critics less so."), Cost = b * 0.006, From = 0.6, To = 0.95, Fits = x => !x.Tweaks.Contains("cutQ"), Fx = x => { x.QAdj -= 1.5; x.AAdj += 4.5; } },
                new Tweak { Key = "cutQ", Name = Loc.T("Schnitt für die Kritik", "Cut for the critics"), Info = Loc.T("Länger und mutiger: gut für Festivals und Preise, etwas weniger Zuschauer.", "Longer and bolder: good for festivals and awards, slightly fewer viewers."), Cost = b * 0.006, From = 0.6, To = 0.95, Fits = x => !x.Tweaks.Contains("cutA"), Fx = x => { x.QAdj += 3; x.AAdj -= 2; x.BoxAdj -= 0.04; } },
            };
            return l.Where(t => (!t.Film || a.Format <= 1) && (t.Fits == null || t.Fits(a) || a.Tweaks.Contains(t.Key))).ToList();
        }

        /// <summary>null = geht; sonst der Grund. <paramref name="later"/>: kommt erst noch.</summary>
        public static string TweakBlock(Adaptation a, Tweak t, out bool later)
        {
            later = false; double p = Progress(a);
            if (a.Status != 1 || !a.Own) return Loc.T("Nur während der Produktion.", "Only during production.");
            if (a.Tweaks.Contains(t.Key)) return Loc.T("erledigt", "done");
            if (Waits(a) && t.To > 0.6) { later = true; return Loc.T("ab dem Schnitt", "once editing starts"); }
            if (p > t.To || Waits(a) || G.Now >= a.ReleaseWeek - 2) return Loc.T("dafür ist es zu spät", "too late for that");
            if (p < t.From) { later = true; return Loc.T("ab: ", "from: ") + PhaseName(t.From + 0.001); }
            if (t.NeedTest && a.Screens.Count == 0) { later = true; return Loc.T("erst nach einer Testvorführung", "only after a test screening"); }
            return null;
        }

        public class Effect { public double Q, A, Money; public int Weeks; }
        /// <summary>Wirkung vorher ausrechnen: gleiche Rechnung wie die Erwartung, einmal mit und einmal ohne den Eingriff.</summary>
        public static Effect TweakEffect(Adaptation a, Tweak t, Forecast now)
        {
            var x = a.Shallow(); t.Fx(x); x.ReleaseWeek = ReleaseAfter(a, t.Weeks); x.Spent += t.Cost * (1 - a.CoShare);
            var f = PredictRun(x);
            return new Effect { Q = f.QMid - now.QMid, A = f.AMid - now.AMid, Money = f.PMid - now.PMid, Weeks = x.ReleaseWeek - a.ReleaseWeek };
        }

        public static string DoTweak(Adaptation a, string key)
        {
            var t = Tweaks(a).FirstOrDefault(x => x.Key == key); if (t == null) return Loc.T("Passt nicht zu diesem Projekt.", "Doesn't fit this project.");
            string e = TweakBlock(a, t, out _); if (e != null) return e;
            if (!Film.Afford(t.Cost * (1 - a.CoShare))) return Need(t.Cost);
            Adaptations.OwnCost(a, t.Cost, "film.budget");
            t.Fx(a); a.Tweaks.Add(t.Key);
            int was = a.ReleaseWeek; if (t.Weeks > 0) Delay(a, t.Weeks);
            a.Log.Add(G.MonthYear(G.Now) + ": " + t.Name + (t.Weeks > 0 ? " (" + LateText(a.ReleaseWeek - was) + ")" : ""));
            return null;
        }

        /// <summary>Kinowerbung lässt sich bis kurz vor dem Start ändern, bezahlt wird sie erst dann.</summary>
        public static bool CanMarket(Adaptation a) => a.Own && a.Status == 1 && a.Format <= 1 && a.Genre >= 0 && a.ReleaseWeek - G.Now >= 3;
        public static string SetMarketing(Adaptation a, int m)
        {
            if (!CanMarket(a)) return Loc.T("Die Plakate sind schon gedruckt.", "The posters are already printed.");
            a.Mkt = G.Clamp(m, 0, 4); a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T("Kinowerbung: ", "marketing: ") + MktName(a.Mkt));
            return null;
        }

        public static bool CanAddMusic(Adaptation a) => a.Own && a.Status == 1 && a.Genre >= 0 && Progress(a) < 0.8;
        public static string SetComposer(Adaptation a, Talent t)
        {
            if (!CanAddMusic(a) || t == null || t.Id == a.Composer) return Loc.T("Dafür ist es zu spät.", "Too late for that.");
            double c = FeeOf(t.Id, -1) * (a.Format >= 2 ? 0.6 : 1); if (!Film.Afford(c * (1 - a.CoShare))) return Need(c);
            Adaptations.OwnCost(a, c, "film.talent"); a.Composer = t.Id;
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"{t.Name} schreibt die Musik", $"{t.Name} writes the score"));
            return null;
        }

        public static bool CanAddCameo(Adaptation a) => a.Own && a.Status == 1 && a.Genre >= 0 && Progress(a) < 0.6 && a.Cast.Count(c => c.Kind == 2) < MaxCameo;
        public static string AddCameo(Adaptation a, Talent t)
        {
            if (!CanAddCameo(a)) return Loc.T("Der Dreh ist vorbei.", "Shooting is over.");
            if (t == null || a.Cast.Any(c => c.Id == t.Id)) return Loc.T("Ist schon dabei.", "Is already on board.");
            double c1 = FeeOf(t.Id, 2, a.Format == 1 || a.Format == 3) * (a.Format >= 2 ? 0.6 : 1); if (!Film.Afford(c1 * (1 - a.CoShare))) return Need(c1);
            Adaptations.OwnCost(a, c1, "film.talent"); a.Cast.Add(new CastSlot { Id = t.Id, Kind = 2, Fee = c1 });
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Gastauftritt: {t.Name}", $"cameo: {t.Name}"));
            return null;
        }

        /// <summary>Produktion einstellen: Das Ausgegebene ist weg, die restlichen Raten entfallen, alle werden frei. Spätere Teile einer Reihe entfallen mit.</summary>
        public static string Abandon(Adaptation a)
        {
            if (a == null || !a.Own || a.Status != 1) return Loc.T("Nur während der Produktion.", "Only during production.");
            var all = new List<Adaptation> { a }; all.AddRange(NextParts(a));
            foreach (var x in all)
            {
                x.Status = 3; x.Cancelled = true; x.TieInDone = true;
                foreach (int id in Film.PeopleOf(x)) { var t = Film.Tal(id); if (t != null) t.BusyUntil = Math.Min(t.BusyUntil, G.Now); }
            }
            foreach (var x in Adaptations.All.Where(x => x.Status == 1)) Film.Bind(x);
            F.Studio.Reputation = G.Clamp(F.Studio.Reputation - 3, 0, 100);
            string lost = G.MoneyShort(all.Sum(x => x.Spent)), more = all.Count == 1 ? "" : all.Count == 2 ? Loc.T(" und den Teil danach", " and the part after it") : Loc.T($" und die {all.Count - 1} Teile danach", $" and the {all.Count - 1} parts after it");
            string s = Loc.T($"{Film.StudioName} stellt „{a.Title}“{more} ein. {lost} sind verloren.", $"{Film.StudioName} shelves \"{a.Title}\"{more}. {lost} are lost.");
            foreach (var x in all) x.Log.Add(G.MonthYear(G.Now) + ": " + s);
            News.Add(s, News.Own, G.PlayerId, true);
            return null;
        }

        // ===================================================================== Tipps für die Planung
        /// <summary>Vorschlag, der die Kritik hebt – ausgerechnet mit derselben Formel, einmal mit und einmal ohne.</summary>
        public class Hint { public string Key = "", Name = ""; public double Q, Money; public FilmPackage To; }

        public static List<Hint> Hints(FilmPackage p, Forecast now, int max = 6)
        {
            var l = new List<Hint>(); double b = Budget(p); bool anim = Animated(p);
            void Try(string key, string name, FilmPackage n)
            {
                var f = Predict(n); double dq = f.QMid - now.QMid;
                if (dq >= 0.4) l.Add(new Hint { Key = key, Name = name, Q = dq, Money = f.PMid - now.PMid, To = n });
            }
            double Worth(Talent t, int role) => t.Skill * (role == 0 ? 0.15 : role == 1 ? 0.12 : role == 2 ? 0.12 : 0.05) + (role == 0 && anim && !Film.TagsOf(t).Contains("V") ? -1.2 : Fit(t.Id, p.Genre, anim)) * (role == 0 ? 2.5 : role <= 2 ? 1.5 : 0.5);
            Talent Best(int role, double share, int current)
            {
                double cap = Math.Max(b * share, FeeOf(current, role == 2 ? 0 : -1, anim) * 1.25);
                return Film.Pool(role).Where(t => t.Id != current && (role >= 3 || Film.Free(t)) && p.Cast.All(c => c.Id != t.Id) && FeeOf(t.Id, role == 2 ? 0 : -1, anim) * FeeScale(p) <= cap).OrderByDescending(t => Worth(t, role)).FirstOrDefault();
            }
            var d = Best(0, 0.14, p.Director); if (d != null) { var n = p.Copy(); n.Director = d.Id; Try("dir", d.Name, n); }
            var w = Best(1, 0.08, p.Writer); if (w != null) { var n = p.Copy(); n.Writer = w.Id; Try("writer", w.Name, n); }
            var m = Best(3, 0.05, p.Composer); if (m != null) { var n = p.Copy(); n.Composer = m.Id; Try("music", m.Name, n); }
            var pr = Best(4, 0.06, p.Producer); if (pr != null) { var n = p.Copy(); n.Producer = pr.Id; Try("prod", pr.Name, n); }
            var weak = p.Cast.Where(c => c.Kind == 0).OrderBy(c => Worth(Film.Tal(c.Id), 2)).FirstOrDefault();
            var s = Best(2, 0.14, weak?.Id ?? -1);
            if (s != null) { var n = p.Copy(); if (weak != null) n.Cast.RemoveAll(c => c.Id == weak.Id); n.Cast.Add(new CastSlot { Id = s.Id, Kind = 0 }); Try("cast", weak != null ? Loc.T($"{s.Name} statt {Film.TalName(weak.Id)}", $"{s.Name} instead of {Film.TalName(weak.Id)}") : s.Name, n); }
            if (!anim)
            {
                int best = Enumerable.Range(0, Locs.Length).Where(i => LocOk(i, out _)).OrderByDescending(i => Locs[i].Q + (Locs[i].Good.Contains(p.Genre) ? 1.5 : 0) - Locs[i].Cost * 0.5).First();
                if (best != p.Loc) { var n = p.Copy(); n.Loc = best; Try("loc", LocName(best), n); }
            }
            if ((p.Src == 0 || p.Src == 2) && p.Fidelity != 2) { var n = p.Copy(); n.Fidelity = 2; Try("fid", Adaptations.FidelityName(2), n); }
            if (p.Level < 4) { var n = p.Copy(); n.Level++; if (Film.Afford(Upfront(n))) Try("size", Adaptations.LevelName(n.Level), n); }
            return l.OrderByDescending(h => h.Q).Take(max).ToList();
        }
    }
}
