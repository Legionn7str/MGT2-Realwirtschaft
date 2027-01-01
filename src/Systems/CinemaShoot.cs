using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>Filmstudio (seit 1.18): Drehtagebuch mit Entscheidungen, Streiks, Testvorführung, Festivals und Preiskampagnen.</summary>
    public static partial class Cinema
    {
        // ===================================================================== Drehtagebuch
        class Opt { public string Text; public double Cost, V; public Action Do; }
        class Ev { public string Title, Text; public List<Opt> Opts = new List<Opt>(); }
        const int EventCount = 18;

        public static double Progress(Adaptation a) => ProgressAt(a, G.Now);
        public static string PhaseName(double p) => p < 0.18 ? Loc.T("Vorbereitung", "Pre-production") : p < 0.6 ? Loc.T("Dreh", "Shooting") : p < 0.92 ? Loc.T("Schnitt & Effekte", "Editing & effects") : Loc.T("Vor der Premiere", "Before the premiere");

        static void PlanEvents(Adaptation a)
        {
            if (a.ShootEnd >= 0) { PlanShoot(a); return; }
            int left = a.ReleaseWeek - G.Now;
            int n = left < 12 ? 0 : 2 + (a.BudgetLevel >= 2 ? 1 : 0) + (G.Chance(0.4) ? 1 : 0);
            a.EventWeeks.Add(-1);   // geplant
            for (int i = 0; i < n; i++) a.EventWeeks.Add(G.Now + (int)(left * G.Clamp((i + G.Rand(0.25, 0.95)) / n, 0.05, 0.95)));
        }

        /// <summary>Eine Produktionswoche: fällige Ereignisse auslösen.</summary>
        public static void ShootWeek(Adaptation a)
        {
            if (!On || Waits(a)) return;
            if (a.EventWeeks.Count == 0) PlanEvents(a);
            if (a.TightWeek > 0 && a.TightWeek <= G.Now && !State.S.Decisions.Any(d => d.Type == "film_shoot")) { Tight(a); return; }
            int due = a.EventWeeks.FindIndex(w => w > 0 && w <= G.Now);
            if (due < 0) return;
            if (State.S.Decisions.Any(d => d.Type == "film_shoot")) return;    // eins nach dem anderen
            a.EventWeeks.RemoveAt(due);
            var ids = Enumerable.Range(0, EventCount).Where(i => !a.EventsDone.Contains(i)).OrderBy(_ => UnityEngine.Random.value).ToList();
            // Eine Testvorführung gehört bei größeren Filmen im Schnitt immer dazu
            if (a.Format <= 1 && a.BudgetLevel >= 1 && Progress(a) > 0.62 && !a.EventsDone.Contains(5) && a.Screens.Count == 0) ids = new[] { 5 }.Concat(ids).ToList();
            foreach (int id in ids)
            {
                var e = Build(a, id); if (e == null) continue;
                a.EventsDone.Add(id);
                if (id == 5) TestScreening(a, true);      // das Ergebnis steht danach auch in der Projektansicht
                Raise(a, id, e);
                return;
            }
        }

        /// <summary>Dem Spieler vorlegen, oder der Studiochef entscheidet.</summary>
        static void Raise(Adaptation a, int id, Ev e)
        {
            if (C.Boss.SetAuto && BossT() != null) { BossDecides(a, id, e); return; }
            var d = Decisions.Push("film_shoot", a.Title + ": " + e.Title, e.Text, e.Opts.Select(o => o.Text + (o.Cost > 0 ? $" ({G.MoneyShort(o.Cost * (1 - a.CoShare))})" : o.Cost < 0 ? $" (+{G.MoneyShort(-o.Cost * (1 - a.CoShare))})" : "")).ToArray());
            if (d != null) { d.A = a.Id; d.B = id; d.ExpireWeek = G.Now + 6; }
        }

        static void BossDecides(Adaptation a, int id, Ev e)
        {
            var t = BossT();
            var opts = Enumerable.Range(0, e.Opts.Count).Where(i => e.Opts[i].Cost <= 0 || Film.Afford(e.Opts[i].Cost)).ToList();
            if (opts.Count == 0) opts.Add(e.Opts.Count - 1);
            int pick = G.Chance(0.35 + t.Skill / 160.0) ? opts.OrderByDescending(i => e.Opts[i].V).First() : opts[UnityEngine.Random.Range(0, opts.Count)];
            Resolve(a, e, pick);
            News.Add(Loc.T($"„{a.Title}“ – {e.Title}: {t.Name} entscheidet: {e.Opts[pick].Text}.", $"\"{a.Title}\" – {e.Title}: {t.Name} decides: {e.Opts[pick].Text}."), News.Own, G.PlayerId);
        }

        static void OnShoot(Decision d, int opt)
        {
            var a = Adaptations.Get(d.A); if (a == null || a.Status != 1 || C == null) return;
            var e = Build(a, d.B); if (e == null) return;
            Resolve(a, e, G.Clamp(opt, 0, e.Opts.Count - 1));
        }

        static void Resolve(Adaptation a, Ev e, int opt)
        {
            var o = e.Opts[opt];
            if (o.Cost > 0 && !Film.Afford(o.Cost * (1 - a.CoShare))) { o = e.Opts[e.Opts.Count - 1]; News.Add(Loc.T($"Kein Geld dafür – bei „{a.Title}“ bleibt es bei: {o.Text}.", $"No money for that – \"{a.Title}\" settles for: {o.Text}."), News.Own, G.PlayerId); if (o.Cost > 0) return; }
            if (o.Cost > 0) Adaptations.OwnCost(a, o.Cost, "film.budget");
            else if (o.Cost < 0) { double x = -o.Cost * (1 - a.CoShare); G.Earn(x, Book.MiscIncome, "film.placement"); F.YearIncome += x; a.Income += x; }
            o.Do?.Invoke();
            a.Log.Add(G.MonthYear(G.Now) + ": " + e.Title + " – " + o.Text);
        }

        /// <summary>Ereignis zu diesem Film; null, wenn es gerade nicht passt. Ohne Zufall, damit Anzeige und Auflösung übereinstimmen.</summary>
        static Ev Build(Adaptation a, int id)
        {
            double p = Progress(a), b = a.Budget;
            bool anim = a.Format == 1 || a.Format == 3, film = a.Format <= 1;
            var loc = Locs[G.Clamp(a.Loc, 0, Locs.Length - 1)];
            string dir = Film.TalName(a.Director);
            var e = new Ev();
            Opt O(string de, string en, double cost, double v, Action act) { var o = new Opt { Text = Loc.T(de, en), Cost = cost, V = v, Do = act }; e.Opts.Add(o); return o; }
            switch (id)
            {
                case 0:   // Budget
                    if (p < 0.2 || p > 0.75) return null;
                    e.Title = Loc.T("Das Budget platzt", "Over budget");
                    e.Text = Loc.T($"Die Produktion liegt über Plan. {dir} braucht mehr Geld, sonst müssen Szenen weg.", $"The production is over plan. {dir} needs more money, or scenes have to go.");
                    O("Nachlegen", "Pay up", b * 0.12, 1, () => a.QAdj += 1);
                    O("Szenen streichen", "Cut scenes", 0, 0, () => { a.QAdj -= 3; a.AAdj -= 1; });
                    O("Schneller drehen", "Shoot faster", 0, 0.5, () => { if (G.Chance(0.5)) a.QAdj -= 3; });
                    return e;
                case 1:   // Terminkonflikt
                {
                    if (anim || p > 0.55 || a.Star < 0) return null;
                    string star = Film.TalName(a.Star);
                    e.Title = Loc.T("Terminkonflikt", "Scheduling conflict");
                    e.Text = Loc.T($"Der Drehplan überschneidet sich mit einer anderen Zusage von {star}.", $"The schedule clashes with another commitment of {star}.");
                    O("Drehplan umstellen (vier Wochen später)", "Rearrange the schedule (four weeks later)", b * 0.02, 1, () => Delay(a, 4));
                    O("Rolle kürzen", "Shorten the role", 0, 0, () => a.AAdj -= 3);
                    O("Umbesetzen", "Recast", b * 0.01, -1, () => Recast(a));
                    return e;
                }
                case 2:   // Kreative Differenzen
                    if (p < 0.25 || p > 0.8) return null;
                    e.Title = Loc.T("Kreative Differenzen", "Creative differences");
                    e.Text = Loc.T($"{dir} will den Film düsterer und länger, deine Leute im Vertrieb wollen es gefälliger.", $"{dir} wants the film darker and longer, your sales people want it more pleasing.");
                    O("Regie bekommt freie Hand", "Give the director free rein", 0, 1, () => { a.QAdj += (Film.Tal(a.Director)?.Skill ?? 50) >= 70 ? 3.5 : 0; a.AAdj -= 2; });
                    O("Studiofassung durchsetzen", "Force the studio cut", 0, 0, () => { a.QAdj -= 3; a.AAdj += 3; });
                    O("Kompromiss suchen", "Find a compromise", b * 0.01, 0.8, () => { a.QAdj += 0.5; a.AAdj += 0.5; });
                    return e;
                case 3:   // Unwetter
                    if (anim || p < 0.18 || p > 0.6 || loc.Risk < 0.5) return null;
                    e.Title = Loc.T("Unwetter am Set", "Storm on set");
                    e.Text = Loc.T($"Ein Sturm hat die Hauptkulisse zerstört ({LocName(a.Loc)}). Niemand wurde verletzt.", $"A storm destroyed the main set ({LocName(a.Loc)}). Nobody was hurt.");
                    O("Neu bauen (drei Wochen später)", "Rebuild (three weeks later)", b * 0.05, 1, () => Delay(a, 3));
                    O("Als Effekt lösen", "Solve it with effects", b * (C.Vfx >= 2 ? 0.015 : 0.035), C.Vfx >= 2 ? 1.5 : 0.4, () => { if (C.Vfx < 2) a.QAdj -= 1.5; });
                    O("Drehbuch anpassen", "Adapt the script", 0, 0, () => a.QAdj -= 1.5);
                    return e;
                case 4:   // Gute Muster
                    if (p < 0.25 || p > 0.6 || TrueScore(a) < 62) return null;
                    e.Title = Loc.T("Die ersten Aufnahmen sind großartig", "The first footage is superb");
                    e.Text = Loc.T("Alle spüren: Da entsteht etwas Besonderes. Mit ein paar zusätzlichen Drehtagen würde es noch besser.", "Everyone feels it: something special is taking shape. A few extra shooting days would make it even better.");
                    O("Mehr Drehtage genehmigen", "Approve extra days", b * 0.04, 1, () => a.QAdj += 3);
                    O("Im Plan bleiben", "Stay on schedule", 0, 0.4, () => a.QAdj += 0.5);
                    return e;
                case 5:   // Testvorführung
                {
                    if (!film || p < 0.6 || p > 0.93 || a.Tweaks.Contains("reshoot")) return null;
                    double s = TrueScore(a);
                    e.Title = Loc.T("Testvorführung", "Test screening");
                    string mood = s >= 78 ? Loc.T("Das Testpublikum ist begeistert.", "The test audience is thrilled.") : s >= 62 ? Loc.T("Das Testpublikum ist zufrieden, der Mittelteil zieht sich.", "The test audience is satisfied, the middle drags.") : s >= 45 ? Loc.T("Durchwachsene Reaktionen, das Ende kommt schlecht an.", "Mixed reactions, the ending lands badly.") : Loc.T("Ein Desaster: Viele gehen vor dem Abspann.", "A disaster: many leave before the credits.");
                    e.Text = mood + " " + Loc.T($"Hochgerechnet liegt der Film bei etwa {s - 4:0}–{s + 4:0} von 100.", $"Projected, the film scores about {s - 4:0}–{s + 4:0} out of 100.");
                    O("Nachdreh (sechs Wochen später)", "Reshoots (six weeks later)", b * 0.09, s < 72 ? 1.5 : 0.3, () => { Delay(a, 6); a.QAdj += s < 60 ? 6 : 3.5; a.AAdj += s < 60 ? 3 : 2; SoftenLuck(a); a.Tweaks.Add("reshoot"); });
                    O("Umschneiden", "Re-edit", b * 0.012, 0.8, () => { double x = G.Rand(-1.5, 4); a.QAdj += x; a.AAdj += x * 0.6; });
                    O("So lassen", "Leave it", 0, s >= 72 ? 1 : 0, null);
                    return e;
                }
                case 6:   // Aufschrei nach dem Trailer
                    if (!film || p < 0.55 || p > 0.92 || a.Src == 1 && !anim) return null;
                    e.Title = Loc.T("Aufschrei nach dem Trailer", "Trailer backlash");
                    e.Text = Loc.T("Die Hauptfigur sieht nach Meinung der Fans völlig falsch aus. Das Netz und die Fanpost sind voll davon.", "Fans say the main character looks completely wrong. Forums and fan mail are full of it.");
                    O("Figur neu gestalten (zwölf Wochen später)", "Redesign the character (twelve weeks later)", b * 0.08, 1.2, () => { Delay(a, 12); a.AAdj += 8; a.Hype += 12; });
                    O("Erklären und durchziehen", "Explain and push on", 0, 0.3, () => a.AAdj -= G.Chance(0.4) ? 1 : 6);
                    return e;
                case 7:   // Trailer geht durch die Decke
                    if (!film || p < 0.55 || TrueScore(a) < 58) return null;
                    e.Title = Loc.T("Alle reden über den Trailer", "Everyone talks about the trailer");
                    e.Text = Loc.T("Der Trailer ist das Gesprächsthema der Woche.", "The trailer is the talk of the week.");
                    O("Sofort nachlegen", "Double down now", b * 0.03, 1, () => a.Hype += 14);
                    O("Laufen lassen", "Let it run", 0, 0.5, () => a.Hype += 6);
                    return e;
                case 8:   // Leck
                    if (p < 0.2 || p > 0.9 || G.Year < 1995) return null;
                    e.Title = Loc.T("Das Ende ist im Umlauf", "The ending has leaked");
                    e.Text = Loc.T("Ein Drehbuch ist aufgetaucht, das Ende steht überall.", "A script has surfaced, the ending is everywhere.");
                    O("Neues Ende drehen", "Shoot a new ending", b * 0.03, 0.8, () => { a.QAdj += 1; a.Hype += 5; });
                    O("Ignorieren", "Ignore it", 0, 0.2, () => a.AAdj -= 2.5);
                    return e;
                case 9:   // Altersfreigabe
                    if (!film || anim || a.Tone != 1 || p < 0.7 || !(a.Genre == 0 || a.Genre == 7 || a.Genre == 8 || a.Genre == 9 || a.Genre == 13)) return null;
                    e.Title = Loc.T("Strengere Altersfreigabe droht", "Stricter age rating looms");
                    e.Text = Loc.T("Die Prüfer halten einige Szenen für zu hart.", "The board finds some scenes too intense.");
                    O("Schneiden", "Cut them", 0, 0.5, () => a.QAdj -= 1.5);
                    O("So lassen (Freigabe ab 16/18)", "Keep them (R rating)", 0, 0.4, () => { a.Tone = 2; a.QAdj += 2.5; });
                    return e;
                case 10:  // Produktplatzierung
                    if (anim || p > 0.5 || a.Genre == 3 || a.Genre == 13 || a.Genre == 14) return null;
                    e.Title = Loc.T("Produktplatzierung", "Product placement");
                    e.Text = Loc.T("Ein Getränkehersteller zahlt gut, wenn seine Dose gut sichtbar im Bild steht.", "A drinks maker pays well if its can is clearly visible.");
                    O("Annehmen", "Accept", -b * 0.045, 0.6, () => a.QAdj -= 1);
                    O("Ablehnen", "Decline", 0, 0.5, null);
                    return e;
                case 11:  // Filmförderung
                    if (p > 0.35 || loc.Cost > 0.96) return null;
                    e.Title = Loc.T("Filmförderung", "Film subsidy");
                    e.Text = Loc.T($"Die Region ({LocName(a.Loc)}) fördert Filme, die vor Ort viele Leute beschäftigen. Dafür müsste ein Teil der Crew von hier kommen.", $"The region ({LocName(a.Loc)}) supports films that employ many locals. Part of the crew would have to come from here.");
                    O("Annehmen", "Accept", -b * 0.06, 1, () => Delay(a, 2));
                    O("Ablehnen", "Decline", 0, 0.1, null);
                    return e;
                case 12:  // Titelsong
                    if (p < 0.5 || p > 0.92) return null;
                    e.Title = Loc.T("Ein Titelsong?", "A theme song?");
                    e.Text = Loc.T("Ein großer Name aus den Charts würde den Titelsong singen.", "A big chart name would sing the theme song.");
                    O("Verpflichten", "Sign them", b * 0.025, 0.9, () => { a.Hype += 5; if (G.Chance(0.6)) a.SoundHit = true; });
                    O("Lieber nur Filmmusik", "Score only", 0, 0.4, () => a.QAdj += 0.5);
                    return e;
                case 13:  // Stunt
                    if (anim || p < 0.2 || p > 0.6 || !(a.Genre <= 4 || a.Genre == 13)) return null;
                    e.Title = Loc.T("Ein Stunt geht schief", "A stunt goes wrong");
                    e.Text = Loc.T("Zum Glück gab es nur blaue Flecken, aber die Crew ist verunsichert.", "Luckily only bruises, but the crew is shaken.");
                    O("Pause und mehr Sicherheit (zwei Wochen)", "Pause and more safety (two weeks)", b * 0.02, 1, () => { Delay(a, 2); a.QAdj += 0.5; });
                    O("Weiterdrehen", "Keep shooting", 0, -0.5, () => { a.QAdj -= 1.5; if (G.Chance(0.3)) Reputation.Change(-1, a.Title); });
                    return e;
                case 14:  // Szene nach dem Abspann
                {
                    var u = Film.Uni(a.UniverseId); if (u == null || p < 0.5 || p > 0.92) return null;
                    e.Title = Loc.T("Szene nach dem Abspann", "Post-credits scene");
                    e.Text = Loc.T($"Eine kurze Szene könnte den nächsten Film im Universum „{u.Name}“ anteasern.", $"A short scene could tease the next film in the \"{u.Name}\" universe.");
                    O("Drehen", "Shoot it", b * 0.01, 1.2, () => { u.Hype = Math.Min(100, u.Hype + 14); a.AAdj += 1.5; });
                    O("Weglassen", "Skip it", 0, 0, null);
                    return e;
                }
                case 15:  // Überlänge
                    if (!film || p < 0.62 || p > 0.9 || a.BudgetLevel < 2) return null;
                    e.Title = Loc.T("Drei Stunden Film", "Three hours of film");
                    e.Text = Loc.T($"Der Rohschnitt von {dir} ist drei Stunden lang.", $"{dir}'s rough cut runs three hours.");
                    O("Kürzen", "Trim it", 0, 0.5, () => { a.QAdj -= 1; a.AAdj += 2; });
                    O("Volle Länge zeigen", "Show it in full", 0, 0.5, () => { a.QAdj += 2.5; a.BoxAdj -= 0.06; });
                    if (a.PartOf < 0 && a.Original && !Adaptations.All.Any(x => x.PartOf == a.Id)) O("In zwei Filme teilen", "Split into two films", b * 0.28, 0.9, () => Split(a));
                    return e;
                case 16:  // Musik passt nicht
                    if (p < 0.6 || p > 0.9 || a.Composer < 0) return null;
                    e.Title = Loc.T("Die Musik zündet nicht", "The score doesn't click");
                    e.Text = Loc.T($"{Film.TalName(a.Composer)} bietet an, das Hauptthema neu zu schreiben.", $"{Film.TalName(a.Composer)} offers to rewrite the main theme.");
                    O("Neu aufnehmen", "Re-record", b * 0.012, 1, () => a.QAdj += 1.8);
                    O("Passt schon", "Good enough", 0, 0, () => a.QAdj -= 0.5);
                    return e;
                case 18:  // Das Zeitfenster ist in Gefahr (nur über Tight)
                {
                    int late = ReleaseAfter(a, a.TightBy); if (late <= a.ReleaseWeek) return null;
                    e.Title = Loc.T("Der Zeitplan wackelt", "Behind schedule");
                    e.Text = Loc.T($"Die Crew liegt {a.TightBy} Wochen zurück. So wird der Film nicht bis {G.MonthYear(a.ReleaseWeek)} fertig.", $"The crew is {a.TightBy} weeks behind. The film won't be ready by {G.MonthYear(a.ReleaseWeek)} like this.");
                    O("Überstunden, der Termin hält", "Overtime, keep the date", b * 0.05, 1, () => a.QAdj -= 1);
                    O($"Mehr Zeit geben, neuer Start {G.MonthYear(late)}", $"Allow more time, new release {G.MonthYear(late)}", 0, 0.9, () => Delay(a, a.TightBy));
                    O("Szenen vereinfachen, der Termin hält", "Simplify scenes, keep the date", 0, 0, () => { a.QAdj -= 3; a.AAdj -= 1; });
                    return e;
                }
                default:  // Entdeckung
                {
                    if (p < 0.2 || p > 0.6) return null;
                    var s = a.Cast.Where(c => c.Kind == 1).Select(c => Film.Tal(c.Id)).Where(t => t != null).OrderByDescending(t => t.Skill - t.Fame).FirstOrDefault();
                    if (s == null) return null;
                    e.Title = Loc.T("Szenenstehler", "Scene stealer");
                    e.Text = Loc.T($"{s.Name} stiehlt in jeder Szene allen die Schau. Die Rolle ließe sich ausbauen.", $"{s.Name} steals every scene. The part could be expanded.");
                    O("Rolle ausbauen", "Expand the part", b * 0.015, 1, () => { a.QAdj += 1.5; s.Fame = Math.Min(100, s.Fame + 6); });
                    O("Beim Drehbuch bleiben", "Stick to the script", 0, 0.2, null);
                    return e;
                }
            }
        }

        static void Recast(Adaptation a)
        {
            var old = a.Cast.FirstOrDefault(c => c.Id == a.Star);
            var used = new HashSet<int>(a.Cast.Select(c => c.Id));
            double fee = old != null ? old.Fee / (a.Plan ? FeeShare(a.Parts) : 1) : Film.Fee(Film.Tal(a.Star));
            var t = Film.Pool(2).Where(x => Film.Free(x) && !used.Contains(x.Id) && Film.Fee(x) <= fee * 1.1).OrderByDescending(x => x.Skill * 0.6 + x.Fame + Fit(x.Id, a.Genre, false) * 15 + G.Rand(0, 20)).FirstOrDefault();
            if (t == null) { a.AAdj -= 3; return; }
            int gone = a.Star;
            foreach (var x in Shoots(a) ? SetOf(a).Where(x => x.Star == gone && x.Status == 1).ToList() : new List<Adaptation> { a })   // beim gemeinsamen Dreh gilt es für alle Teile
            {
                var slot = x.Cast.FirstOrDefault(c => c.Id == gone); if (slot != null) slot.Id = t.Id;
                x.Star = t.Id; Film.Bind(x);
                x.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"{t.Name} übernimmt die Hauptrolle", $"{t.Name} takes over the lead"));
            }
        }

        /// <summary>Aus einem überlangen Film werden zwei: Teil 2 ist schon abgedreht, wird nach dem Start von Teil 1 geschnitten und kommt ein Jahr später.</summary>
        static void Split(Adaptation a)
        {
            var js = Newtonsoft.Json.JsonConvert.SerializeObject(a);
            var b = Newtonsoft.Json.JsonConvert.DeserializeObject<Adaptation>(js, new Newtonsoft.Json.JsonSerializerSettings { ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace });
            b.Id = M.NextId++; b.Reboot = false; b.PartOf = a.Id; b.Title = a.Title + Loc.T(" – Teil 2", " – Part Two"); b.ReleaseWeek = a.ReleaseWeek + 48; b.PlanWeek = b.TightWeek = -1; b.Slack = b.Usual = 0; b.Pace = 1; b.Rolled = false; b.Spent = b.Income = 0; b.Budget *= 0.6; b.Halfway = true; b.TieInGameId = -1; b.Fest = ""; b.Screens = new List<TestScreen>(); b.Tweaks = new List<string>(); b.Fixes = new List<string>(); b.Softened = false;
            b.EventWeeks = new List<int> { -1 }; b.ShootEnd = G.Now; b.Part = 2; b.Parts = 2; b.SetName = a.Title; b.Log = new List<string> { G.MonthYear(G.Now) + ": " + Loc.T($"Aus dem Rohschnitt von „{a.Title}“ entstanden", $"born from the rough cut of \"{a.Title}\"") };
            a.Part = 1; a.Parts = 2; a.SetName = a.Title; a.Title += Loc.T(" – Teil 1", " – Part One"); a.AAdj -= 1; a.Hype += 4;
            M.Adaptations.Add(b);
        }

        // ===================================================================== Streiks
        class StrikeDef { public string Key, De, En; public int From, To, Who; }   // Who: 0 Autoren, 1 auch Schauspieler
        static readonly StrikeDef[] StrikeDefs =
        {
            new StrikeDef { Key = "wga88", De = "Autorenstreik 1988", En = "1988 writers' strike", From = 1988 * 48 + 2 * 4, To = 1988 * 48 + 7 * 4, Who = 0 },
            new StrikeDef { Key = "wga07", De = "Autorenstreik 2007/08", En = "2007–08 writers' strike", From = 2007 * 48 + 10 * 4, To = 2008 * 48 + 1 * 4 + 1, Who = 0 },
            new StrikeDef { Key = "sag23", De = "Doppelstreik 2023 (Drehbuch und Schauspiel)", En = "2023 double strike (writers and actors)", From = 2023 * 48 + 5 * 4, To = 2023 * 48 + 10 * 4 + 2, Who = 1 },
        };

        /// <summary>Läuft gerade ein Streik? 0 = Autoren (Drehbücher), 1 = Schauspiel (Drehstart).</summary>
        public static bool InStrike(int who) => C != null && C.StrikeUntil >= G.Now && (who == 0 || StrikeDefs.Any(s => s.Who == 1 && G.Now >= s.From && G.Now <= s.To));

        static void StrikesWeekly()
        {
            foreach (var s in StrikeDefs)
            {
                if (G.Now < s.From || G.Now > s.To || C.Strikes.Contains(s.Key)) continue;
                C.Strikes.Add(s.Key); C.StrikeUntil = s.To; C.StrikeName = Loc.De ? s.De : s.En;
                int hit = 0;
                foreach (var a in Adaptations.All.Where(x => x.Status == 1 && x.Format != 1 && x.Format != 3).ToList())
                {
                    if (a.ShootEnd >= 0 && (a.Part > 1 || !Shoots(a))) continue;      // am Stück: Teil 1 verschiebt alle, Abgedrehtes trifft der Streik nicht mehr
                    double p = Progress(a); if (s.Who == 0 ? p > 0.25 : p > 0.6) continue;
                    int w = (int)((s.To - G.Now) * (s.Who == 0 ? 0.6 : 0.85));
                    int was = a.ReleaseWeek; Delay(a, w); a.StrikeHit += w; hit++;
                    a.Log.Add(G.MonthYear(G.Now) + ": " + C.StrikeName + " – " + LateText(a.ReleaseWeek - was));
                }
                foreach (var u in F.Upcoming.Where(x => !x.Real && x.ReleaseWeek > G.Now + 12)) u.ReleaseWeek += 10;
                News.Add(Loc.T($"{C.StrikeName}: Hollywood steht still.{(s.Who == 0 ? " Neue Drehbücher gibt es bis dahin nicht." : " Es werden keine neuen Drehs begonnen.")}{(hit > 0 ? $" {hit} deiner Projekte verschieben sich." : "")}", $"{C.StrikeName}: Hollywood stands still.{(s.Who == 0 ? " No new scripts until it ends." : " No new shoots begin.")}{(hit > 0 ? $" {hit} of your projects are delayed." : "")}"), News.Own, G.PlayerId, true);
            }
        }

        // ===================================================================== Festivals
        public class FestDef { public string Key, Name, PrizeDe, PrizeEn; public int Month, From; public double Bar; public bool Buzz; }
        public static readonly FestDef[] Fests =
        {
            new FestDef { Key = "sundance", Name = "Sundance", PrizeDe = "Großer Preis der Jury", PrizeEn = "Grand Jury Prize", Month = 1, From = 1985, Bar = 70 },
            new FestDef { Key = "berlin", Name = "Berlinale", PrizeDe = "Goldener Bär", PrizeEn = "Golden Bear", Month = 2, From = 1951, Bar = 73 },
            new FestDef { Key = "cannes", Name = "Cannes", PrizeDe = "Goldene Palme", PrizeEn = "Palme d'Or", Month = 5, From = 1946, Bar = 79 },
            new FestDef { Key = "comiccon", Name = "San Diego Comic-Con", PrizeDe = "", PrizeEn = "", Month = 7, From = 2000, Bar = 0, Buzz = true },
            new FestDef { Key = "venice", Name = "Venedig", PrizeDe = "Goldener Löwe", PrizeEn = "Golden Lion", Month = 9, From = 1946, Bar = 77 },
            new FestDef { Key = "toronto", Name = "Toronto", PrizeDe = "Publikumspreis", PrizeEn = "People's Choice Award", Month = 10, From = 1978, Bar = 74 },
        };

        public static int FestWeek(FestDef f) { int w = G.Year * 48 + (f.Month - 1) * 4 + 1; return w <= G.Now ? w + 48 : w; }
        public static double FestCost(FestDef f) => (f.Buzz ? 1.2e6 : 0.18e6) * CpiIdx;
        /// <summary>Festivals, die noch vor dem Start liegen, wenn der Film weit genug ist.</summary>
        public static IEnumerable<FestDef> FestsFor(Adaptation a)
        {
            if (a.Format > 1 || a.Status != 1 || !a.Own) return Enumerable.Empty<FestDef>();
            return Fests.Where(f =>
            {
                int w = FestWeek(f); if (G.Year < f.From || w >= a.ReleaseWeek || a.FestDone.Contains(f.Key)) return false;
                return ProgressAt(a, w) >= (f.Buzz ? 0.4 : 0.72);
            });
        }

        public static string Submit(Adaptation a, FestDef f)
        {
            if (a == null || f == null || !FestsFor(a).Contains(f)) return Loc.T("Der Film wird bis dahin nicht fertig oder läuft schon.", "The film won't be ready by then or is already out.");
            double c = FestCost(f); if (!Film.Afford(c)) return Need(c);
            Adaptations.OwnCost(a, c, "film.marketing");
            a.Fest = f.Key;
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Eingereicht bei: {f.Name}", $"submitted to: {f.Name}"));
            return null;
        }

        static void FestivalsMonthly()
        {
            foreach (var a in Adaptations.All.Where(x => x.Own && x.Status == 1 && x.Fest != "").ToList())
            {
                var f = Fests.FirstOrDefault(x => x.Key == a.Fest); if (f == null) { a.Fest = ""; continue; }
                if (f.Month != G.Month) continue;
                a.Fest = ""; a.FestDone.Add(f.Key);
                Roll(a); var e = Adaptations.Evaluate(a, a.NoiseQ, a.NoiseA);
                string t;
                if (f.Buzz)
                {
                    bool good = e.Sc >= 50 && G.Chance(0.45 + e.Sc / 200.0);
                    a.Hype += good ? 12 : 3;
                    t = good ? Loc.T($"Riesenjubel auf der Comic-Con für „{a.Title}“.", $"Huge cheers at Comic-Con for \"{a.Title}\".") : Loc.T($"Freundlicher Applaus auf der Comic-Con für „{a.Title}“.", $"Polite applause at Comic-Con for \"{a.Title}\".");
                }
                else
                {
                    double small = a.BudgetLevel <= 1 ? 3 : a.BudgetLevel >= 3 ? -5 : 0, art = a.Genre == 6 || a.Genre == 13 || a.Genre == 9 ? 3 : a.Genre == 5 || a.Genre <= 4 ? -4 : 0;
                    double s = e.Q + small + art + G.Gauss() * 5;
                    if (s >= f.Bar + 5)
                    {
                        a.FestWin = true; a.Hype += 10; a.AwardPush += 5;
                        F.Studio.Reputation = G.Clamp(F.Studio.Reputation + 4, 0, 100);
                        var d = Film.Tal(a.Director); if (d != null) { d.Wins++; d.Fame = Math.Min(100, d.Fame + 6); }
                        F.Awards.Add(new FilmAward { Year = G.Year, Show = f.Name, Cat = Loc.De ? f.PrizeDe : f.PrizeEn, Title = a.Title, Who = Film.TalName(a.Director), Mine = true, Won = true });
                        t = Loc.T($"{f.Name}: „{a.Title}“ gewinnt ({f.PrizeDe})!", $"{f.Name}: \"{a.Title}\" wins ({f.PrizeEn})!");
                        Reputation.Change(1, a.Title);
                    }
                    else if (s >= f.Bar - 10) { a.Hype += 4; a.AwardPush += 1.5; t = Loc.T($"{f.Name}: viel Applaus für „{a.Title}“, aber kein Preis.", $"{f.Name}: long applause for \"{a.Title}\", but no prize."); }
                    else if (s >= f.Bar - 28) { a.Hype += 1; t = Loc.T($"{f.Name}: höfliche Reaktionen auf „{a.Title}“.", $"{f.Name}: polite reactions to \"{a.Title}\"."); }
                    else { a.Hype -= 5; t = Loc.T($"{f.Name}: Buhrufe für „{a.Title}“.", $"{f.Name}: boos for \"{a.Title}\"."); }
                }
                a.Log.Add(G.MonthYear(G.Now) + ": " + t);
                News.Add(t, News.Own, G.PlayerId, true);
            }
        }

        // ===================================================================== Preiskampagne
        public static double AwardCost(int size) => (size == 0 ? 2.5e6 : 8e6) * CpiIdx * Era;
        public static bool CanCampaign(Adaptation a) => a != null && a.Own && a.Status == 2 && !a.Campaigned && a.Quality >= 60 && G.Now - a.ReleaseWeek < 60;
        /// <summary>Vorführungen, Anzeigen und Interviews für die Jurys: erhöht die Chancen bei allen Preisen der laufenden Saison.</summary>
        public static string AwardCampaign(Adaptation a, int size)
        {
            if (!CanCampaign(a)) return Loc.T("Nur für eigene Filme und Serien der letzten Monate mit ordentlichen Kritiken.", "Only for own recent films and series with decent reviews.");
            double c = AwardCost(size); if (!Film.Afford(c)) return Need(c);
            Adaptations.OwnCost(a, c, "film.awards");
            a.Campaigned = true; a.AwardPush += size == 0 ? 4 : 8;
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T("Preiskampagne gestartet", "awards campaign started"));
            return null;
        }

        // ===================================================================== Takt
        public static void RegisterHandlers()
        {
            Decisions.Register("film_boss", OnBoss);
            Decisions.Register("film_shoot", OnShoot);
        }

        public static void Weekly()
        {
            if (!On) return;
            EnsureRecords();
            StrikesWeekly();
            LicsWeekly();
        }

        public static void Monthly()
        {
            if (!On) return;
            RefreshScripts();
            if (Film.HasStudio)
            {
                DeptMonthlyRun();
                BossMonthly();
                FestivalsMonthly();
                LibraryMonthly();
                OutletsMonthly();
            }
            LicsMonthly();
            // Ein guter Ruf muss verteidigt werden: ohne neue Erfolge sinkt er langsam
            if (Film.HasStudio && F.Studio.Reputation > 45) F.Studio.Reputation -= (F.Studio.Reputation - 45) * 0.011;
            foreach (var b in C.Brands)
            {
                b.Fatigue = Math.Max(0, b.Fatigue * 0.96 - 0.2);
                double floor = Math.Max(b.Peak * 0.45, b.PropKey != "" ? (RealFilms.FindProp(b.PropKey)?.Strength ?? 0) * 0.8 : 0);
                if (G.Now - b.LastWeek > 96 && b.Entries > 0 && b.Strength > floor) b.Strength = Math.Max(floor, b.Strength - 0.12);   // verblasst langsam, nie ganz
            }
            foreach (var r in C.PropRights.Where(r => !Active(r)).ToList())
            {
                C.PropRights.Remove(r);
                var p = RealFilms.FindProp(r.Key);
                News.Add(Loc.T($"Deine Rechte an „{p?.Name}“ sind ausgelaufen.", $"Your rights to \"{p?.Name}\" have expired."), News.Own, G.PlayerId, true);
            }
        }

        public static void YearStart()
        {
            if (C == null) return;
            C.LibYear = 0; C.JobsYear = 0; C.DeptCostYear = 0; C.Boss.SpentYear = 0;
            foreach (var o in new[] { C.Tv, C.Stream }) { o.RevYear = 0; o.CostYear = 0; }
        }

        public static void ContributeDemand() { if (!On) return; BrandDemand(); LicDemand(); }

        public static IEnumerable<Reports.Alert> Alerts()
        {
            if (!On) yield break;
            foreach (var r in C.PropRights.Where(r => !r.Forever && r.Films > 0 && r.UntilWeek - G.Now < 48 && r.UntilWeek >= G.Now && !Adaptations.All.Any(a => a.PropKey == r.Key && a.Status == 1)))
                yield return new Reports.Alert { Level = 1, Bar = "film", Link = "w:CineWin:3", Entry = "w:CineWin:3", Text = Loc.T($"Filmrechte an „{RealFilms.FindProp(r.Key)?.Name}“ laufen {G.MonthYear(r.UntilWeek)} aus – ein Drehstart verlängert sie", $"Film rights to \"{RealFilms.FindProp(r.Key)?.Name}\" expire {G.MonthYear(r.UntilWeek)} – starting a film extends them") };
            foreach (var l in C.Lics.Where(l => l.Status == 1 && l.GameId < 0 && l.FilmWeek - G.Now < 60 && l.FilmWeek > G.Now))
                yield return new Reports.Alert { Level = 1, Bar = "film", Link = "w:FilmWin:7", Entry = "w:FilmWin:7", Text = Loc.T($"Lizenz „{l.Title}“: noch kein Spiel zugeordnet, Filmstart {G.MonthYear(l.FilmWeek)}", $"Licence \"{l.Title}\": no game assigned yet, film opens {G.MonthYear(l.FilmWeek)}") };
        }
    }
}
