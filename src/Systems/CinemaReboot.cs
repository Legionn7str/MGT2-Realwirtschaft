using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Neustarts (seit 1.22): dieselbe Marke noch einmal von vorn, mit neuer Besetzung und neuer Geschichte. Jede Marke besteht aus Reihen:
    /// Reihe 0 ist die erste, jeder Neustart eröffnet eine weitere (Nummer = Id seines ersten Films). Fortsetzungen gehören zur Reihe ihres
    /// Vorgängers, deshalb lässt sich auch eine alte Reihe weiterdrehen. Gilt für Filmmarken und Spielmarken.
    /// </summary>
    public static partial class Cinema
    {
        /// <summary>Platzhalter für die Reihe eines geplanten Neustarts, bevor der Film angelegt ist.</summary>
        const int NewLine = -1;

        // ===================================================================== Reihen einer Marke
        /// <summary>Erschienene eigene Titel derselben Marke.</summary>
        static IEnumerable<Adaptation> Titles(bool original, int brandId, int ipId) =>
            Adaptations.All.Where(a => a.Own && a.Status == 2 && a.Ver >= 112 && a.Original == original && (original ? brandId >= 0 && a.BrandId == brandId : ipId >= 0 && a.IpGameId == ipId));
        static IEnumerable<Adaptation> Titles(Adaptation a) => Titles(a.Original, a.BrandId, a.IpGameId).Where(x => x.Id != a.Id);

        /// <summary>Die Reihe, zu der zuletzt etwas erschienen ist.</summary>
        static int CurrentLine(FilmPackage p) => p.Src == 3 ? Brand(p.BrandId)?.Line ?? 0 : Entries(p).OrderByDescending(a => a.ReleaseWeek).ThenByDescending(a => a.Id).FirstOrDefault()?.Line ?? 0;

        /// <summary>Zu welcher Reihe ein geplanter Film gehört: die des Vorgängers, sonst die laufende.</summary>
        static int LineOf(FilmPackage p)
        {
            if (p.Src != 3 && p.Src != 0) return 0;
            if (Reboots(p)) return NewLine;
            var prev = p.PrevId >= 0 ? Entries(p).FirstOrDefault(a => a.Id == p.PrevId) : null;
            return prev?.Line ?? CurrentLine(p);
        }

        /// <summary>Der letzte Titel jeder Reihe, die laufende zuerst.</summary>
        public static List<Adaptation> Lines(FilmPackage p)
        {
            if (p.Src != 3 && p.Src != 0) return new List<Adaptation>();
            int cur = CurrentLine(p);
            return Entries(p).GroupBy(a => a.Line).OrderByDescending(g => g.Key == cur).ThenByDescending(g => g.Max(a => a.ReleaseWeek)).Select(g => Newest(g)).ToList();
        }
        static Adaptation Newest(IEnumerable<Adaptation> l) => l.OrderByDescending(Adaptations.IsFilm).ThenByDescending(a => a.ReleaseWeek).ThenByDescending(a => a.Id).FirstOrDefault();

        /// <summary>So viele Titel hat eine Reihe schon. Marken von vor 1.22 kennen nur eine.</summary>
        public static int LineCount(FilmBrand b, int line) => line == NewLine ? 0 : line == b.Line ? (b.Run < 0 ? b.Entries : b.Run) : Titles(true, b.Id, -1).Count(a => a.Line == line);

        /// <summary>Noch nichts aus dieser Reihe im Kino, obwohl die Marke schon Filme hat: ein Neustart oder seine gleich mitgedrehten Teile.</summary>
        static bool Fresh(Adaptation a, FilmBrand b) => b != null && b.Entries > 0 && a.Line != b.Line && LineCount(b, a.Line) == 0;

        /// <summary>Stammbesetzung der Reihe, zu der ein Film gehört.</summary>
        static List<int> StarsOf(FilmBrand b, int line)
        {
            if (line == b.Line) return b.Stars;
            var s = new List<int>();
            foreach (var a in Titles(true, b.Id, -1).Where(a => a.Line == line && a.TeamUp.Count == 0).OrderBy(a => a.ReleaseWeek).ThenBy(a => a.Id))
            {
                var leads = CastOf(a).Where(c => c.Kind == 0).Select(c => c.Id).Take(3).ToList();
                if (leads.Count > 0 && (s.Count == 0 || a.Audience >= 60)) s = leads;
            }
            return s;
        }

        /// <summary>Nach dem Start: Reihe wechseln oder weiterzählen. Liefert, ob die Stammbesetzung in jedem Fall neu ist.</summary>
        static bool EnterLine(FilmBrand b, Adaptation a)
        {
            if (a.Line == b.Line) { if (b.Run >= 0) b.Run++; return false; }
            b.Run = Titles(a).Count(x => x.Line == a.Line) + 1; b.Line = a.Line;
            return true;
        }

        // ===================================================================== Neustart
        /// <summary>Neu anfangen lässt sich nur, was es schon einmal gab.</summary>
        public static bool CanReboot(FilmPackage p) => (p.Src == 3 || p.Src == 0) && Entries(p).Any();
        static bool Reboots(FilmPackage p) => p.Reboot && CanReboot(p);

        /// <summary>Ist die Zeit reif? Jahre seit dem letzten Titel gegen den Abstand, den die Fans brauchen.</summary>
        public class Ripeness
        {
            public Adaptation Last; public double Years, Need; public int Again; public bool OldCast;
            /// <summary>Jahre über dem nötigen Abstand; unter 0 ist es zu früh.</summary>
            public double Over => Years - Need;
            /// <summary>Ab wann die Fans bereit sind und ab wann ein Neustart am meisten bringt.</summary>
            public int ReadyWeek => Last.ReleaseWeek + (int)Math.Ceiling(Need * 48);
            public int BestWeek => ReadyWeek + 4 * 48;
        }

        static Ripeness RipeAt(IEnumerable<Adaptation> brand, int week)
        {
            var l = brand.Where(x => x.ReleaseWeek < week).ToList();
            var last = l.OrderByDescending(x => x.ReleaseWeek).ThenByDescending(x => x.Id).FirstOrDefault(); if (last == null) return null;
            int again = l.Count(x => x.Reboot && week - x.ReleaseWeek < 15 * 48);
            // Nach einem Reinfall darf es schnell gehen, einen Liebling vermisst man länger. Ständige Neuanfänge ermüden.
            return new Ripeness { Last = last, Years = (week - last.ReleaseWeek) / 48.0, Again = again, Need = 2.5 + 3 * G.Clamp((last.Audience - 55) / 25.0, 0, 1) + Math.Min(2, again) * 1.5 };
        }

        /// <summary>Für die Planung: Der Film kommt zum gewählten Termin oder nach der üblichen Zeit.</summary>
        public static Ripeness RipeFor(FilmPackage p)
        {
            var r = RipeAt(Entries(p), Schedule(p)[0].Week);
            if (r != null) r.OldCast = Familiar(p.Cast, r.Last);
            return r;
        }

        static Ripeness RipeFor(Adaptation a)
        {
            var r = RipeAt(Titles(a), a.Status == 2 ? a.ReleaseWeek : Math.Max(a.ReleaseWeek, G.Now)); if (r != null) r.OldCast = Familiar(a.Cast, r.Last);
            return r;
        }

        /// <summary>Spielt mindestens die Hälfte der alten Hauptrollen wieder eine Hauptrolle? Dann wirkt es nicht wie ein Neuanfang.</summary>
        static bool Familiar(List<CastSlot> cast, Adaptation last)
        {
            var old = CastOf(last).Where(c => c.Kind == 0).Select(c => c.Id).Distinct().ToList();
            return old.Count > 0 && old.Count(id => cast.Any(c => c.Kind == 0 && c.Id == id)) * 2 >= old.Count;
        }

        /// <summary>
        /// Wirkung des Neustarts. Kritik −2 bis +2, Publikum −5 bis +4: Zu früh fragen alle nach der alten Besetzung, nach ein paar Jahren
        /// sind sie neugierig. Die Abnutzung der alten Reihe ist in jedem Fall weg. Spielmarken bekommen höchstens die Hälfte, weil dort
        /// auch Fortsetzungen ohne Abzug laufen.
        /// </summary>
        static double RebootEffect(Adaptation a, bool audience, List<Part> t)
        {
            if (!a.Reboot) return 0;
            var r = RipeFor(a); if (r == null) return 0;
            double v = audience ? G.Clamp(r.Over, -5, 4) : G.Clamp(r.Over * 0.5, -2, 2);
            if (v > 0) v *= r.OldCast ? 0 : a.Original ? 1 : 0.5;
            return Part.Add(t, "reboot", v, r.Over < 0 ? Loc.T($"erst {r.Years:0.#} Jahre nach „{r.Last.Title}“", $"only {r.Years:0.#} years after \"{r.Last.Title}\"") : r.OldCast ? Loc.T("mit der alten Besetzung wirkt es nicht neu", "doesn't feel new with the old cast") : Loc.T($"{r.Years:0.#} Jahre nach „{r.Last.Title}“, alle sind gespannt", $"{r.Years:0.#} years after \"{r.Last.Title}\", everyone is curious"));
        }

        static readonly string[] RebootNames = { "Der Neubeginn|A New Beginning", "Das erste Jahr|Year One", "Die Auferstehung|Rebirth", "Die Legende|The Legend", "Der Ursprung|Origins", "Die neue Generation|The New Generation" };
        /// <summary>„Batman“ → „Batman: Der Neubeginn“. Jeder Name kommt je Marke nur einmal, danach hilft die Jahreszahl.</summary>
        static string RebootTitle(FilmPackage p)
        {
            var films = Entries(p).ToList(); var first = films.OrderBy(a => a.ReleaseWeek).ThenBy(a => a.Id).FirstOrDefault(); if (first == null) return "";
            string b = BaseName(first); int cut = b.IndexOf(": ", StringComparison.Ordinal); if (cut > 0) b = b.Substring(0, cut);
            var own = Adaptations.All.Where(a => a.Own && a.Status < 3).ToList();
            bool Taken(string t) => own.Any(a => BaseName(a) == t || BaseName(a).StartsWith(t + " "));
            foreach (var n in RebootNames) { string t = b + ": " + (Loc.De ? n.Split('|')[0] : n.Split('|')[1]); if (!Taken(t)) return t; }
            for (int y = (G.Now + MidWeeks(p)) / 48; ; y++) if (!Taken($"{b} ({y})")) return $"{b} ({y})";
        }

        /// <summary>Planung für einen Neustart: Größe, Werbung und Format wie zuletzt, aber niemand aus der alten Besetzung.</summary>
        public static void StartOver(FilmPackage p)
        {
            if (!CanReboot(p)) return;
            var last = LastOf(p); p.Reboot = true; p.PrevId = -1;
            if (p.Src != 0 || G.Year >= Adaptations.FormatFrom[last.Format]) p.Format = last.Format;
            p.Level = G.Clamp(last.BudgetLevel, 0, 4); p.Mkt = G.Clamp(last.Mkt, 0, 4); p.Style = last.Style; p.Loc = last.Loc; p.China = last.China; p.Premium = last.Premium; p.Dub = last.Dub;
            p.Title = DefaultTitle(p);
        }
    }
}
