using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Realwirtschaft
{
    /// <summary>Filmstudio (seit 1.19.2): Bilanz fertiger Filme und Fortsetzungen mit der Besetzung des Vorgängers.</summary>
    public static partial class Cinema
    {
        // ===================================================================== Fertige Filme
        /// <summary>Was ein erschienener Titel bisher gebracht hat, nach Quellen. Die Posten ergeben zusammen genau <see cref="Adaptation.Income"/>.</summary>
        public static List<KeyValuePair<string, double>> Earned(Adaptation a)
        {
            var l = new List<KeyValuePair<string, double>>();
            void Add(string k, double v) { if (v >= 1) l.Add(new KeyValuePair<string, double>(k, v)); }
            double box = Adaptations.IsFilm(a) ? Math.Min(a.Income, Adaptations.BoxShare(a)) : 0;
            Add("rent", box);
            Add(Adaptations.IsFilm(a) ? "after" : "sold", a.Income - box - a.Merch - a.Soundtrack - a.LibIncome);
            Add("merch", a.Merch); Add("sound", a.Soundtrack); Add("lib", a.LibIncome);
            return l;
        }

        /// <summary>Ein Jahr Filmbibliothek, sobald die Auswertung durch ist (0, wenn der Titel schon dort läuft).</summary>
        public static double LibLater(Adaptation a)
        {
            if (!a.Own || a.Status != 2 || a.Ver < 112 || a.Quality < 0 || LibIncome(a) > 0) return 0;
            var due = Adaptations.Pending(a); if (due.Count == 0) return 0;
            return LibAt(a, a.Gross + due.Where(d => d.Key == "cinema").Sum(d => d.Sales), due[due.Count - 1].Week) * (1 + C.Dist * 0.06);
        }

        /// <summary>Nominierungen und Preise eines Titels.</summary>
        public static List<FilmAward> AwardsOf(Adaptation a)
        {
            int y = a.ReleaseWeek / 48;
            return F.Awards.Where(x => x.Mine && x.Year >= y && x.Year <= y + 2 && (x.Title == a.Title && a.Season <= 1 || x.Title.StartsWith(a.Title + " (") && x.Title.EndsWith(" " + a.Season + ")"))).OrderByDescending(x => x.Won).ThenBy(x => x.Year).ToList();
        }

        // ===================================================================== Fortsetzungen
        /// <summary>Der letzte erschienene eigene Titel der gewählten Film- oder Spielmarke, Kinofilme zuerst.</summary>
        public static Adaptation LastOf(FilmPackage p)
        {
            if (p.Src != 3 && p.Src != 0) return null;
            return Entries(p).OrderByDescending(Adaptations.IsFilm).ThenByDescending(a => a.ReleaseWeek).ThenByDescending(a => a.Id).FirstOrDefault();
        }
        static IEnumerable<Adaptation> Entries(FilmPackage p) => Adaptations.All.Where(a => a.Own && a.Status == 2 && a.Ver >= 112 && (p.Src == 3 ? p.BrandId >= 0 && a.Original && a.BrandId == p.BrandId : p.IpId >= 0 && !a.Original && a.IpGameId == p.IpId));

        /// <summary>Besetzung eines Titels; ältere Filme kennen nur einen Star.</summary>
        public static List<CastSlot> CastOf(Adaptation a) =>
            a.Cast != null && a.Cast.Count > 0 ? a.Cast : a.Star >= 0 ? new List<CastSlot> { new CastSlot { Id = a.Star, Kind = 0 } } : new List<CastSlot>();

        /// <summary>
        /// Fortsetzung vorbereiten: alle Darsteller, das Kreativteam und die Machart des Vorgängers. Wer gerade nicht frei ist, bleibt
        /// trotzdem ausgewählt und wird im Formular markiert. Alles lässt sich danach ändern.
        /// </summary>
        public static void TakeOver(FilmPackage p, Adaptation prev)
        {
            if (prev == null) return;
            p.PrevId = prev.Id;
            if (p.Src != 0 || G.Year >= Adaptations.FormatFrom[prev.Format]) p.Format = prev.Format;
            if (prev.Genre >= 0) p.Genre = prev.Genre;
            p.Level = G.Clamp(prev.BudgetLevel, 0, 4); p.Mkt = G.Clamp(prev.Mkt, 0, 4);
            p.Tone = G.Clamp(prev.Tone, 0, 2); p.Fidelity = G.Clamp(prev.Fidelity, 0, 2);
            p.Style = prev.Style; p.Loc = prev.Loc; p.China = prev.China; p.Premium = prev.Premium; p.Dub = prev.Dub;
            int Known(int id) => Film.Tal(id) != null ? id : -1;
            p.Director = Known(prev.Director); p.Writer = Known(prev.Writer); p.Composer = Known(prev.Composer); p.Producer = Known(prev.Producer);
            TakeCast(p, prev);
        }

        /// <summary>Nur die Darsteller des Vorgängers übernehmen, mit derselben Rolle.</summary>
        public static void TakeCast(FilmPackage p, Adaptation prev)
        {
            p.Cast = new List<CastSlot>(); p.Out.Clear(); var seen = new HashSet<int>();
            foreach (var c in CastOf(prev))
                if (Film.Tal(c.Id) != null && Count(p, c.Kind) < (c.Kind == 0 ? MaxLead : c.Kind == 1 ? MaxSupport : MaxCameo) && seen.Add(c.Id)) p.Cast.Add(new CastSlot { Id = c.Id, Kind = c.Kind });
        }

        /// <summary>Sind noch genau die Darsteller des Vorgängers dabei?</summary>
        public static bool SameCast(FilmPackage p, Adaptation prev)
        {
            var a = CastOf(prev).Where(c => Film.Tal(c.Id) != null).Select(c => c.Id).Distinct().ToList();
            return a.Count == p.Cast.Count && a.All(id => p.Cast.Any(c => c.Id == id));
        }

        /// <summary>Wer den Drehstart aufhält: Regie, Drehbuch und Hauptrollen müssen frei sein, alle anderen drehen nebenbei mit.</summary>
        public static List<Talent> Blockers(FilmPackage p)
        {
            var ids = new List<int> { p.Director };
            if (Script(p.Src == 1 ? p.ScriptId : -1)?.WriterId != p.Writer) ids.Add(p.Writer);
            ids.AddRange(p.Cast.Where(c => c.Kind == 0).Select(c => c.Id));
            return ids.Distinct().Select(Film.Tal).Where(t => t != null && !Film.Free(t)).OrderBy(t => t.BusyUntil).ToList();
        }

        /// <summary>Alle, die gerade nicht frei sind, durch passende freie Leute ersetzen. Der Rest bleibt.</summary>
        public static void ReplaceBusy(FilmPackage p)
        {
            foreach (var t in Blockers(p))
            {
                if (p.Director == t.Id) p.Director = -1;
                if (p.Writer == t.Id) p.Writer = -1;
                p.Cast.RemoveAll(c => c.Id == t.Id && c.Kind == 0);
            }
            AutoCast(p, true);
        }

        static string NoPart(string title) => Regex.Replace(title ?? "", @" – (Teil|Part) \S+$", "");

        /// <summary>Name ohne Teil: bei Filmen am Stück der Name der Reihe, damit eigene Untertitel nicht stören.</summary>
        static string BaseName(Adaptation a) => a.SetName != "" ? a.SetName : NoPart(a.Title);

        /// <summary>
        /// „Camelot“ → „Camelot 2“ → „Camelot 3“. Eine Zahl am Ende fällt nur weg, wenn sie wirklich die Nummer des Teils ist (nicht bei
        /// „Apollo 13“): Sie passt zur Zahl der Filme, oder es gibt schon einen Film ohne sie. Geteilte Filme zählen in der Marke doppelt,
        /// deshalb geht es nach der höchsten vergebenen Nummer oder der Zahl verschiedener Filme weiter (seit 1.19.8).
        /// </summary>
        static string SequelTitle(FilmPackage p, Adaptation prev)
        {
            var films = Entries(p).Where(Adaptations.IsFilm).ToList();
            int n = p.Src == 3 ? Brand(p.BrandId)?.Entries ?? 1 : films.Count;
            string t = BaseName(prev);
            int NumberOf(string title, string b) { var x = Regex.Match(title, "^" + Regex.Escape(b) + @" (\d{1,2})(:.*)?$"); return x.Success ? int.Parse(x.Groups[1].Value) : 0; }
            bool Known(string b) => films.Any(a => a.Id != prev.Id && (BaseName(a) == b || NumberOf(BaseName(a), b) > 1));
            var m = Regex.Match(t, @"^(.+?) (\d{1,2})(:.*)?$"); var sub = Regex.Match(t, "^(.+?): ");
            if (m.Success && n > 1 && (m.Groups[2].Value == n.ToString() || Known(m.Groups[1].Value))) t = m.Groups[1].Value;
            else if (sub.Success && Known(sub.Groups[1].Value)) t = sub.Groups[1].Value;   // „Camelot: Das Erbe“ → „Camelot 3“
            int top = films.Select(a => NumberOf(BaseName(a), t)).DefaultIfEmpty(0).Max();
            return t + " " + ((top > 1 ? Math.Max(top, films.Select(a => BaseName(a)).Distinct().Count()) : Math.Max(1, n)) + 1);
        }
    }
}
