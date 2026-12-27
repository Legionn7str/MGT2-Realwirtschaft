using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Filmstudio (seit 1.20): zwei oder drei Filme am Stück drehen. Alle Teile stehen zusammen vor der Kamera. Danach geht Teil 1 in den
    /// Schnitt und ins Kino, und erst mit seinem Start beginnt der Schnitt des nächsten Teils. Wer von Anfang an so plant, bekommt mehr
    /// Vertrauen der Fans. Enttäuscht ein Teil, leidet der nächste.
    /// </summary>
    public static partial class Cinema
    {
        public const int MaxParts = 3;
        const double ShootShare = 0.6;      // so viel der Produktion ist Vorbereitung und Dreh, der Rest Schnitt
        const int MoreShoot = 8;            // jeder weitere Teil verlängert den Dreh um so viele Wochen
        const int PartGap = 48;             // geplanter Abstand zwischen zwei Teilen
        static readonly double[] SetCost = { 1, 0.92, 0.88 }, SetFees = { 1, 1.7, 2.4 };

        /// <summary>So viele Filme entstehen aus dieser Planung (nur im Kino mehr als einer).</summary>
        public static int PartsOf(FilmPackage p) => p.Format > 1 ? 1 : G.Clamp(p.Parts, 1, MaxParts);
        /// <summary>Gemeinsame Kulissen, Kostüme und Leute: So viel kostet ein Film im Vergleich zum Einzelfilm.</summary>
        public static double CostShare(int parts) => SetCost[G.Clamp(parts, 1, MaxParts) - 1];
        /// <summary>Gage je Film im Vergleich zum Einzelfilm.</summary>
        public static double FeeShare(int parts) { int n = G.Clamp(parts, 1, MaxParts); return SetFees[n - 1] / n; }
        /// <summary>Was auf der Leinwand zu sehen ist: Der Sparvorteil macht den Film billiger, nicht kleiner.</summary>
        public static double Scope(Adaptation a) => a.Thrift > 0.5 ? a.Budget / a.Thrift : a.Budget;

        public static string PartLabel(int k) => Loc.T("Teil " + k, "Part " + (k == 1 ? "One" : k == 2 ? "Two" : "Three"));
        static string PartTitle(FilmPackage p, string name, int k)
        {
            string s = p.Subs != null && p.Subs.Count >= k ? (p.Subs[k - 1] ?? "").Trim() : "";
            return s == "" ? name + " – " + PartLabel(k) : name + (name.Contains(": ") ? " – " : ": ") + s;
        }

        /// <summary>Für schmale Karten: Bei langen Titeln mit eigenem Untertitel reicht der Untertitel.</summary>
        public static string ShortTitle(Adaptation a)
        {
            foreach (string sep in new[] { ": ", " – " }) if (a.Part > 0 && a.Title.Length > 26 && a.Title.StartsWith(a.SetName + sep) && a.Title != a.SetName + " – " + PartLabel(a.Part)) return a.Title.Substring(a.SetName.Length + sep.Length);
            return a.Title;
        }

        /// <summary>Bekannte Reihen bringen ihre Untertitel mit; alles bleibt änderbar.</summary>
        static readonly Dictionary<string, string[]> KnownSubs = new Dictionary<string, string[]>
        {
            ["lotr"] = new[] { "Die Gefährten", "Die zwei Türme", "Die Rückkehr des Königs", "The Fellowship of the Ring", "The Two Towers", "The Return of the King" },
            ["hobbit"] = new[] { "Eine unerwartete Reise", "Smaugs Einöde", "Die Schlacht der Fünf Heere", "An Unexpected Journey", "The Desolation of Smaug", "The Battle of the Five Armies" },
            ["starwars"] = new[] { "Eine neue Hoffnung", "Das Imperium schlägt zurück", "Die Rückkehr der Jedi-Ritter", "A New Hope", "The Empire Strikes Back", "Return of the Jedi" },
            ["narnia"] = new[] { "Der König von Narnia", "Prinz Kaspian", "Die Reise auf der Morgenröte", "The Lion, the Witch and the Wardrobe", "Prince Caspian", "The Voyage of the Dawn Treader" },
        };
        public static void SuggestSubs(FilmPackage p)
        {
            while (p.Subs.Count < MaxParts) p.Subs.Add("");
            if (p.Src == 2 && p.Subs.All(string.IsNullOrWhiteSpace) && KnownSubs.TryGetValue(p.PropKey, out var s)) for (int i = 0; i < MaxParts; i++) p.Subs[i] = s[i + (Loc.De ? 0 : 3)];
        }

        // ===================================================================== Wer gehört zusammen?
        static int SetId(Adaptation a) => a.PartOf >= 0 ? a.PartOf : a.Id;
        /// <summary>Alle Teile in ihrer Reihenfolge, auch erschienene und eingestellte. Einzelfilme: leer.</summary>
        public static List<Adaptation> SetOf(Adaptation a) { int id = SetId(a); return a.Part < 1 ? new List<Adaptation>() : Adaptations.All.Where(x => x.Own && x.Part > 0 && SetId(x) == id).OrderBy(x => x.Part).ToList(); }
        public static Adaptation PrevPart(Adaptation a) { if (a.Part < 2) return null; int id = SetId(a); return Adaptations.All.FirstOrDefault(x => x.Own && x.Part == a.Part - 1 && SetId(x) == id); }
        /// <summary>Teile nach diesem, die noch nicht im Kino waren.</summary>
        public static List<Adaptation> NextParts(Adaptation a) => SetOf(a).Where(x => x.Part > a.Part && x.Status == 1 && x.ShootEnd >= 0).ToList();

        // ===================================================================== Ablauf
        /// <summary>Läuft gerade der gemeinsame Dreh?</summary>
        public static bool Shoots(Adaptation a) => a.Status == 1 && a.ShootEnd >= 0 && a.CutWeek < 0 && G.Now < a.ShootEnd;
        /// <summary>Abgedreht, aber der vorige Teil ist noch nicht im Kino. Belegt keinen Studioplatz.</summary>
        public static bool Waits(Adaptation a) => a.Status == 1 && a.Part > 1 && a.ShootEnd >= 0 && a.CutWeek < 0 && G.Now >= a.ShootEnd;

        /// <summary>Ab wann dieser Teil geschnitten wird (geplant oder tatsächlich).</summary>
        public static int CutFrom(Adaptation a)
        {
            if (a.CutWeek >= 0) return a.CutWeek;
            var p = PrevPart(a); return p != null && p.Status != 3 ? Math.Max(a.ShootEnd, p.ReleaseWeek) : a.ShootEnd;
        }

        /// <summary>Fortschritt 0–1 in einer bestimmten Woche.</summary>
        static double ProgressAt(Adaptation a, int week)
        {
            if (a.ReleaseWeek <= a.StartWeek) return 1;
            if (a.ShootEnd < 0) return G.Clamp((week - a.StartWeek) / (double)(a.ReleaseWeek - a.StartWeek), 0, 1);
            if (week < a.ShootEnd) return G.Clamp((week - a.StartWeek) / (double)Math.Max(1, a.ShootEnd - a.StartWeek), 0, 1) * ShootShare;
            int cut = CutFrom(a); return week <= cut ? ShootShare : G.Clamp(ShootShare + (1 - ShootShare) * (week - cut) / Math.Max(1, a.ReleaseWeek - cut), 0, 1);
        }

        public static string PhaseName(Adaptation a) => Waits(a) ? Loc.T("Wartet auf Schnitt", "Waiting for edit") : PhaseName(Progress(a));

        /// <summary>So viele Wochen braucht ein Teil mindestens zwischen dem Start des vorigen und seinem eigenen.</summary>
        static int MinCut(Adaptation a) => a.Format == 1 ? 42 : 36;

        /// <summary>Der gemeinsame Dreh ist vorbei und der vorige Teil im Kino: Schnitt beginnen.</summary>
        public static void SetWeek(Adaptation a)
        {
            if (a.ShootEnd < 0 || a.CutWeek >= 0 || G.Now < a.ShootEnd) return;
            var prev = PrevPart(a); if (prev != null && prev.Status == 1) return;
            a.CutWeek = G.Now;
            if (a.Part > 1 && a.ReleaseWeek < G.Now + MinCut(a)) { a.ReleaseWeek = G.Now + MinCut(a); Push(a); Film.Bind(a); }
            PlanCut(a);
            string when = G.MonthYear(a.ReleaseWeek);
            if (prev == null || prev.Status != 2)
            {
                if (a.Parts > 1) a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Alle {a.Parts} Teile sind abgedreht, der Schnitt beginnt", $"all {a.Parts} parts are shot, editing begins"));
                return;
            }
            string mood = "";
            if (a.Plan)
            {
                double d = HypeAfter(prev.Audience); a.Hype += d;
                mood = d >= 3 ? Loc.T(" Die Fans können es kaum erwarten.", " Fans can hardly wait.") : d <= -3 ? Loc.T(" Die Fans sind skeptisch geworden.", " Fans have grown sceptical.") : "";
            }
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"„{prev.Title}“ ist im Kino, der Schnitt beginnt", $"\"{prev.Title}\" is in cinemas, editing begins"));
            News.Add(Loc.T($"„{a.Title}“ geht in den Schnitt, geplanter Start {when}.{mood}", $"\"{a.Title}\" goes into the edit, planned release {when}.{mood}"), News.Own, G.PlayerId, true);
        }

        /// <summary>Ereignisse im gemeinsamen Dreh: Teil 1 erlebt mehr als die übrigen, sonst stünde jede Woche etwas an.</summary>
        static void PlanShoot(Adaptation a)
        {
            a.EventWeeks.Add(-1);
            Scatter(a, a.Part <= 1 ? 1 + (G.Chance(0.6) ? 1 : 0) : G.Chance(0.6) ? 1 : 0, a.ShootEnd - G.Now);
        }
        static void PlanCut(Adaptation a) { a.EventWeeks.RemoveAll(w => w > 0); if (a.EventWeeks.Count == 0) a.EventWeeks.Add(-1); Scatter(a, a.ReleaseWeek - G.Now < 10 ? 0 : 1 + (G.Chance(0.6) ? 1 : 0), a.ReleaseWeek - G.Now); }
        static void Scatter(Adaptation a, int n, int left) { for (int i = 0; i < n; i++) a.EventWeeks.Add(G.Now + (int)(left * G.Clamp((i + G.Rand(0.25, 0.95)) / n, 0.05, 0.95))); }

        // ===================================================================== Termine
        /// <summary>Verzögerung: Beim gemeinsamen Dreh trifft sie alle, danach nur diesen Teil. Spätere Teile rücken nur, wenn die Zeit für den Schnitt nicht mehr reicht.</summary>
        static void Delay(Adaptation a, int weeks)
        {
            if (Shoots(a))
            {
                var l = SetOf(a).Where(x => x.Status == 1 && x.ShootEnd >= 0).ToList();
                foreach (var x in l) x.ShootEnd += weeks;
                l[0].ReleaseWeek += weeks; Push(l[0]);
                foreach (var x in l) Film.Bind(x);
                return;
            }
            a.ReleaseWeek += weeks; Push(a); Film.Bind(a);
        }

        static void Push(Adaptation a)
        {
            int r = a.ReleaseWeek;
            foreach (var x in NextParts(a))
            {
                if (x.ReleaseWeek < r + MinCut(x)) { x.ReleaseWeek = r + MinCut(x); Film.Bind(x); x.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"rückt nach, neuer Start {G.MonthYear(x.ReleaseWeek)}", $"moves back, new release {G.MonthYear(x.ReleaseWeek)}")); }
                r = x.ReleaseWeek;
            }
        }

        /// <summary>Startwoche, wenn sich die Arbeit um so viele Wochen verzögert (gleiche Regel wie <see cref="Delay"/>, ohne etwas zu ändern).</summary>
        public static int ReleaseAfter(Adaptation a, int weeks)
        {
            if (weeks == 0 || !Shoots(a)) return a.ReleaseWeek + weeks;
            int r = -1;
            foreach (var x in SetOf(a).Where(x => x.Status == 1 && x.ShootEnd >= 0)) { r = r < 0 ? x.ReleaseWeek + weeks : Math.Max(x.ReleaseWeek, r + MinCut(x)); if (x.Id == a.Id) return r; }
            return a.ReleaseWeek + weeks;
        }

        /// <summary>Neuer Starttermin von Hand: Die übrigen Teile behalten ihren Abstand.</summary>
        public static void ShiftNext(Adaptation a, int weeks)
        {
            foreach (var x in NextParts(a)) { x.ReleaseWeek += weeks; Film.Bind(x); x.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"rückt mit, neuer Start {G.MonthYear(x.ReleaseWeek)}", $"moves along, new release {G.MonthYear(x.ReleaseWeek)}")); }
        }

        /// <summary>Grobe Termine für die Planung: Drehschluss und der Start jedes Teils.</summary>
        public static List<int> SetDates(FilmPackage p)
        {
            int n = PartsOf(p), w = MidWeeks(p), shoot = (int)(w * ShootShare); var l = new List<int> { G.Now + shoot + MoreShoot * (n - 1) };
            for (int i = 0; i < n; i++) l.Add(l[0] + w - shoot + PartGap * i);
            return l;
        }

        /// <summary>Warum gerade kein Platz ist, und ab wann es ginge.</summary>
        static string NoRoom(int need)
        {
            int cap = Film.Capacity, run = Film.OwnRunning, free = Math.Max(0, cap - run);
            if (need == 1) return Loc.T($"Dein Studio produziert schon {run} von {cap} Projekten. Erst fertig drehen oder ausbauen.", $"Your studio already produces {run} of {cap} projects. Finish one or expand.");
            string s = Loc.T($"{need} Filme am Stück brauchen beim Dreh {need} freie Studioplätze, frei {(free == 1 ? "ist" : "sind")} {free} von {cap}.", $"{need} films back to back need {need} free studio slots while shooting, {free} of {cap} are free.");
            if (need > cap) return s + Loc.T(" Dafür musst du das Studio ausbauen.", " You need to expand the studio.");
            // Ein Platz wird frei, wenn ein Projekt ins Kino kommt und kein weiterer Teil nachrückt
            var ends = Adaptations.All.Where(a => a.Own && a.Status == 1 && !a.Dept && !Waits(a)).Select(a => Shoots(a) && a.Part > 1 ? a.ShootEnd : NextParts(a).LastOrDefault()?.ReleaseWeek ?? a.ReleaseWeek).OrderBy(x => x).ToList();
            int k = run + need - cap;
            return s + (k <= ends.Count ? Loc.T($" Voraussichtlich geht es ab {G.MonthYear(ends[k - 1])}.", $" It should work from {G.MonthYear(ends[k - 1])}.") : "");
        }

        // ===================================================================== Vertrauen der Fans
        static double TrustAfter(double audience) => G.Clamp((audience - 57) * 0.18, -5, 5);
        static double HypeAfter(double audience) => G.Clamp((audience - 60) * 0.3, -12, 12);
        /// <summary>Wie stark ein Start seine Filmmarke macht: Publikum, Kritik und Einspiel.</summary>
        static double HitOf(double audience, double quality, double gross) => 0.55 * audience + 0.25 * quality + 0.2 * Math.Min(100, Math.Log10(1 + gross / Math.Max(0.01, CpiIdx) / 1e5) * 25);

        /// <summary>Für die Prognose: der nächste Teil, wenn der vorige so ankommt wie erwartet. Kommt er gut an, zieht die Marke mehr, und umgekehrt.</summary>
        static Adaptation NextGuess(Adaptation a, Adaptations.Eval e, double gross)
        {
            var x = a.Shallow(); x.Part = a.Part + 1; var b = Brand(a.BrandId); double hit = HitOf(e.Aud, e.Q, gross);
            x.Hype = HypeAfter(e.Aud); x.AAdj = TrustAfter(e.Aud) - PlanBonus(a.Parts);
            if (!a.Original) return x;
            if ((b?.Entries ?? 0) == 0) x.AAdj += 4;      // Stammbesetzung ist wieder dabei; bei bestehenden Marken schon in der Rechnung
            if (a.Src == 1) x.Strength = Math.Max(a.Strength * 0.8, a.Part > 1 ? a.Strength * 0.55 + hit * 0.42 - 1 : hit * 0.95 - 11);
            else if (a.Src == 2) x.Strength = Math.Max(a.Strength * 0.8, a.Strength * 0.55 + hit * 0.42 - 3);
            return x;
        }
        static double PlanBonus(int parts) => parts >= 3 ? 3 : 2;

        /// <summary>
        /// Von Anfang an als Reihe geplant: Fans merken, dass es einen Plan gibt. Sobald der vorige Teil im Kino war, zählt nur noch,
        /// wie er ankam.
        /// </summary>
        static double Trust(Adaptation a, List<Part> t)
        {
            if (!a.Plan || a.Parts < 2) return 0;
            var prev = PrevPart(a);
            if (prev == null || prev.Status != 2) return Part.Add(t, "plan", PlanBonus(a.Parts), Loc.T($"von Anfang an auf {a.Parts} Filme angelegt", $"planned as {a.Parts} films from the start"));
            double x = prev.Audience, v = TrustAfter(x);
            return Part.Add(t, "plan", v, x >= 68 ? Loc.T($"{PartLabel(prev.Part)} kam gut an ({x:0} %)", $"{PartLabel(prev.Part)} went down well ({x:0}%)") : x >= 55 ? Loc.T($"{PartLabel(prev.Part)} kam ordentlich an ({x:0} %)", $"{PartLabel(prev.Part)} did all right ({x:0}%)") : Loc.T($"{PartLabel(prev.Part)} hat enttäuscht ({x:0} %)", $"{PartLabel(prev.Part)} disappointed ({x:0}%)"));
        }
    }
}
