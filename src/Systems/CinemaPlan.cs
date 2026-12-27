using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Filmstudio (seit 1.21): Zeitfenster. In der Planung legst du fest, wann welcher Film ins Kino kommt. Die Crew arbeitet über das ganze
    /// Fenster daran: Mehr Zeit als üblich macht den Film besser und lässt Luft für Pannen, weniger Zeit kostet Qualität und Überstunden, und der
    /// Zeitplan kann wackeln. Ohne Vorgabe dauert ein Film so lange wie immer.
    /// </summary>
    public static partial class Cinema
    {
        public const int PlanMonths = 36;       // so viele Monate weit reicht die Auswahl
        const double MinPace = 0.75;            // schneller als in drei Vierteln der üblichen Zeit geht es nicht

        /// <summary>Ein Film der Planung: frühester und gewählter Start, vorhandene und übliche Zeit in Wochen.</summary>
        public class StartSlot { public int First, Week, Have, Usual; public bool Fixed; public double Pace => Fixed ? Have / (double)Math.Max(1, Usual) : 1; public int Slack => Fixed ? Math.Max(0, Have - Usual) : 0; }

        /// <summary>Alle Starttermine einer Planung. Ohne Vorgabe: übliche Dauer, weitere Teile ein Jahr nach dem vorigen.</summary>
        public static List<StartSlot> Schedule(FilmPackage p)
        {
            int n = PartsOf(p), from = G.Now; var l = new List<StartSlot>();
            for (int i = 0; i < n; i++)
            {
                int usual = i == 0 ? MidWeeks(p) + MoreShoot * (n - 1) : PartGap, first = from + (i == 0 ? (int)Math.Ceiling(usual * MinPace) : MinCut(p.Format)), m = i < p.Dates.Count ? p.Dates[i] : 0;
                var s = new StartSlot { First = first, Usual = usual, Fixed = m > 0, Week = m > 0 ? QuietWeek(G.Clamp(m, first / 4, first / 4 + PlanMonths), first) : from + usual };
                s.Have = s.Week - from; from = s.Week; l.Add(s);
            }
            return l;
        }

        /// <summary>Die Woche des Monats, in der am wenigsten andere Filme anlaufen; eigene zählen zuerst.</summary>
        public static int QuietWeek(int month, int first, int except = -1)
        {
            int best = -1; double low = 0;
            foreach (int d in new[] { 1, 2, 0, 3 })
            {
                int w = month * 4 + d; if (w < first) continue;
                double x = OwnStarts(w - 1, w + 1, except).Count() * 1e12 + Film.CompetitionAt(w, except);
                if (best < 0 || x < low - 1) { best = w; low = x; }
            }
            return best < 0 ? first : best;
        }
        /// <summary>Eigene Kinofilme in Arbeit, die in diesen Wochen starten sollen.</summary>
        public static IEnumerable<Adaptation> OwnStarts(int from, int to, int except = -1) => Adaptations.All.Where(a => a.Own && a.Status == 1 && a.Format <= 1 && a.Id != except && a.ReleaseWeek >= from && a.ReleaseWeek <= to);

        // ===================================================================== Was die Zeit ausmacht
        /// <summary>Zeit im Verhältnis zum Üblichen. Bei weiteren Teilen zählt die Zeit seit dem Start des vorigen.</summary>
        public static double PaceOf(Adaptation a) => a.PlanWeek < 0 ? 1 : Unedited(a) ? Math.Max(0.1, (a.ReleaseWeek - CutFrom(a)) / (double)PartGap) : a.Pace;
        static bool Unedited(Adaptation a) => a.Status == 1 && a.Part > 1 && a.ShootEnd >= 0 && a.CutWeek < 0;

        /// <summary>Punkte bei der Kritik; beim Publikum zählt die Hälfte. Weitere Teile sind schon gedreht, dort geht es nur noch um den Schnitt.</summary>
        public static double PaceQ(double pace, bool later)
        {
            // Zeit allein macht keinen Meisterfilm: höchstens MaxCare Punkte, ab anderthalbfacher Zeit kommt nichts mehr dazu. Zu viel Zeit schadet nie.
            double rest = 1 - Math.Min(1, (pace - 1) / 0.5), v = pace < 1 ? (pace - 1) * 22 : MaxCare * (1 - rest * rest);
            return v * (later ? 0.5 : 1);
        }
        const double MaxCare = 2.5;
        /// <summary>Hetze kostet Überstunden, mehr Zeit bezahlt die Crew länger (höchstens 12 %).</summary>
        public static double PaceCost(double pace, bool later) => 1 + (pace < 1 ? (1 - pace) * 0.4 : Math.Min(1, pace - 1) * 0.12) * (later ? 0.4 : 1);
        static double TimeCost(FilmPackage p) => p.Dates.All(m => m <= 0) ? 1 : Schedule(p).Select((s, i) => PaceCost(s.Pace, i > 0)).Average();

        static double TimePart(Adaptation a, List<Part> t, double share)
        {
            if (a.PlanWeek < 0) return 0;
            double x = PaceOf(a), v = PaceQ(x, a.Part > 1) * share;
            return Part.Add(t, "time", v, x < 0.97 ? Loc.T($"{(1 - x) * 100:0} % weniger Zeit als üblich", $"{(1 - x) * 100:0}% less time than usual") : x > 1.03 ? Loc.T($"{(x - 1) * 100:0} % mehr Zeit als üblich", $"{(x - 1) * 100:0}% more time than usual") : Loc.T("übliche Zeit", "usual time"));
        }

        /// <summary>Wie wahrscheinlich es ist, dass der Zeitplan nicht hält (ohne Streiks und deine eigenen Entscheidungen). Gute Produzenten senken es.</summary>
        public static double SlipRisk(double pace, int slack, int producer) => SlipChance(pace, producer) * G.Clamp((10 - Math.Max(2, slack)) / 8.0, 0, 1);
        static double SlipChance(double pace, int producer) => G.Clamp(0.15 + Math.Max(0, 1 - pace) * 2, 0, 0.8) * (1 - 0.4 * (Film.Tal(producer)?.Skill ?? 0) / 100.0);

        /// <summary>Entscheiden, ob und wann der Zeitplan ins Wackeln kommt.</summary>
        static void PlanTight(Adaptation a)
        {
            a.TightWeek = -1; if (a.PlanWeek < 0 || !G.Chance(SlipChance(PaceOf(a), a.Producer))) return;
            a.TightBy = UnityEngine.Random.Range(3, 11); a.TightWeek = G.Now + (int)((a.ReleaseWeek - G.Now) * G.Rand(0.35, 0.85));
        }

        /// <summary>Die Crew liegt zurück: Mit genug Luft im Fenster fällt es nicht auf, sonst musst du entscheiden.</summary>
        static void Tight(Adaptation a)
        {
            a.TightWeek = -1; if (a.ReleaseWeek - G.Now < 3) return;
            if (a.TightBy > a.Slack) { var e = Build(a, 18); if (e != null) Raise(a, 18, e); return; }
            a.Slack -= a.TightBy;
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Die Crew lag {a.TightBy} Wochen zurück, das Zeitfenster hat gereicht", $"the crew was {a.TightBy} weeks behind, the time window was enough"));
        }

        // ===================================================================== Termine laufender Projekte
        /// <summary>Verzögerung: Zuerst wird die Luft im Zeitfenster aufgebraucht, erst danach rückt der Start. Liefert, um wie viele Wochen er rückt.</summary>
        static int Slip(Adaptation a, int weeks) { int used = Math.Min(a.Slack, weeks); a.Slack -= used; a.ReleaseWeek += weeks - used; return weeks - used; }
        static string LateText(int weeks) => weeks > 0 ? Loc.T($"{weeks} Wochen später", $"{weeks} weeks later") : Loc.T("das Zeitfenster reicht noch", "the time window still holds");
        static int SlipTo(Adaptation a, int weeks) => a.ReleaseWeek + Math.Max(0, weeks - a.Slack);

        /// <summary>Früher als in dieser Woche kann der Film nicht starten: Es muss Luft da sein, und die restliche Arbeit lässt sich höchstens halbieren.</summary>
        public static int EarliestStart(Adaptation a) => Math.Max(G.Now + 4, Unedited(a) ? CutFrom(a) + MinCut(a.Format) : Math.Max(a.ReleaseWeek - a.Slack, G.Now + (a.ReleaseWeek - G.Now + 1) / 2));
        /// <summary>Startwoche, wenn der Film in diesen Monat (Woche / 4) gelegt wird.</summary>
        public static int StartIn(Adaptation a, int month) => month == a.ReleaseWeek / 4 ? a.ReleaseWeek : QuietWeek(month, EarliestStart(a), a.Id);

        /// <summary>Von Hand verlegt: Mehr Zeit wird Luft für Pannen, weniger nimmt sie weg, und mit ihr den Vorteil der langen Arbeit. Spätere Teile bleiben auf ihrem Termin, solange die Zeit für ihren Schnitt reicht.</summary>
        public static void Moved(Adaptation a, int weeks)
        {
            a.PlanWeek = a.ReleaseWeek;
            if (!Unedited(a))
            {
                a.Slack = Math.Max(0, a.Slack + weeks);
                if (weeks < 0 && a.Usual > 0) a.Pace = Math.Min(a.Pace, Math.Max(1, (a.ReleaseWeek - (a.Part > 1 ? a.CutWeek : a.StartWeek)) / (double)a.Usual));
                if (weeks < 0 && Shoots(a))      // auch der gemeinsame Dreh geht schneller, sonst bliebe keine Zeit für den Schnitt
                {
                    double f = (a.ReleaseWeek - G.Now) / (double)Math.Max(1, a.ReleaseWeek - weeks - G.Now);
                    foreach (var x in SetOf(a).Where(x => x.Status == 1 && x.CutWeek < 0)) x.ShootEnd = G.Now + (int)((x.ShootEnd - G.Now) * f);
                }
            }
            Push(a);
        }
    }
}
