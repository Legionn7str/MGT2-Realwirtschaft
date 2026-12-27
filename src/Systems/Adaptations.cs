using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Verfilmungen und Serien deiner Spielmarken (seit 1.7, stark ausgebaut in 1.12). Du schlägst eine Marke Filmstudios
    /// und Streamingdiensten vor (Universal, Warner, Sony, Netflix, HBO, Amazon, Disney+ …), bekommst Angebote – ab 2015 oft
    /// mehrere Gebote – oder produzierst im eigenen Filmstudio selbst. Kreativteam (Regie/Showrunner, Drehbuch, Hauptrolle),
    /// Werktreue und Ton bestimmen Kritik und Publikum. Kinofilme laufen Woche für Woche in den Kinocharts und danach
    /// durch die Verwertungskette (Heimkino, Pay-TV/Streaming, Free-TV), Serien sammeln wöchentlich Abrufe und werden
    /// verlängert oder abgesetzt. Ein Hit schiebt alle Spiele der Marke an („Fallout-Effekt“), bringt Merch, Soundtrack und
    /// Freizeitpark-Angebote; ein Flop schadet ihr. Früher waren Spieleverfilmungen meist Flops, ab etwa 2019 werden sie besser.
    /// </summary>
    public static class Adaptations
    {
        static ModState S => State.S;
        public static MediaState M => State.S?.X?.Media;
        public static bool On => Cfg.Adaptations.Value && M != null && G.Year >= 1982;
        static FilmState FS => Film.F;
        public static IEnumerable<Adaptation> All => M?.Adaptations ?? Enumerable.Empty<Adaptation>();
        public static Adaptation Get(int id) => All.FirstOrDefault(a => a.Id == id);

        public class Partner
        {
            public string Name; public int Kind;      // 0 Filmstudio, 1 Animationsstudio (Film), 2 Fernsehen/Streaming, 3 Anime/Animation (TV)
            public int From, To; public double Q, Reach;
        }

        // Name | Art | ab | bis | Qualität | Reichweite
        const string Data = @"
Universal Pictures|0|1976|0|0.60|1.0
Warner Bros.|0|1976|0|0.60|1.0
Paramount Pictures|0|1976|0|0.55|0.95
Columbia Pictures|0|1976|1989|0.50|0.9
Sony Pictures|0|1989|0|0.55|0.95
20th Century Fox|0|1976|2019|0.55|0.95
Walt Disney Pictures|0|1976|0|0.65|1.0
New Line Cinema|0|1976|2008|0.45|0.8
Lionsgate|0|1997|0|0.50|0.8
Legendary Pictures|0|2000|0|0.55|0.85
DreamWorks Animation|1|1994|0|0.60|0.9
Sony Pictures Animation|1|2002|0|0.60|0.85
Illumination|1|2007|0|0.65|1.0
HBO|2|1976|0|0.80|0.7
Netflix|2|2013|0|0.62|1.0
Amazon Prime Video|2|2015|0|0.62|0.85
Hulu|2|2008|0|0.55|0.5
Disney+|2|2019|0|0.60|0.8
Apple TV+|2|2019|0|0.68|0.5
Paramount+|2|2021|0|0.55|0.45
DiC Entertainment|3|1976|2008|0.35|0.6
Nickelodeon|3|1979|0|0.50|0.7
Cartoon Network|3|1992|0|0.55|0.7
Toei Animation|3|1976|0|0.55|0.6
Fuji TV|3|1976|0|0.50|0.55
Crunchyroll|3|2009|0|0.60|0.6
Netflix Animation|3|2017|0|0.65|1.0
";

        static List<Partner> _partners;
        public static List<Partner> Partners
        {
            get
            {
                if (_partners != null) return _partners;
                _partners = new List<Partner>();
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                foreach (var line in Data.Split('\n'))
                {
                    var p = line.Trim().Split('|'); if (p.Length < 6) continue;
                    _partners.Add(new Partner { Name = p[0], Kind = int.Parse(p[1]), From = int.Parse(p[2]), To = int.Parse(p[3]) == 0 ? 9999 : int.Parse(p[3]), Q = double.Parse(p[4], ci), Reach = double.Parse(p[5], ci) });
                }
                return _partners;
            }
        }

        public static readonly int[] FormatFrom = { 1985, 1986, 1995, 1983 };
        public static string FormatName(int f)
        {
            switch (f)
            {
                case 0: return Loc.T("Kinofilm", "Feature film");
                case 1: return Loc.T("Animationsfilm", "Animated film");
                case 2: return Loc.T("Serie", "Live-action series");
                default: return Loc.T("Animationsserie / Anime", "Animated series / anime");
            }
        }
        public static bool IsFilm(Adaptation a) => a.Format <= 1;

        public static string ControlName(int c)
        {
            switch (c)
            {
                case 0: return Loc.T("keine (nur Lizenz)", "none (licence only)");
                case 1: return Loc.T("Beratung", "consulting");
                case 2: return Loc.T("Mitsprache beim Drehbuch", "say in the script");
                default: return Loc.T("Ausführende Produktion", "executive producer");
            }
        }

        public static string FidelityName(int f) => f == 0 ? Loc.T("Freie Interpretation", "Loose interpretation") : f == 2 ? Loc.T("Werkgetreu", "Faithful") : Loc.T("Ausgewogen", "Balanced");
        public static string FidelityInfo(int f) => f == 0 ? Loc.T("Breiteres Publikum, aber Fans können auf die Barrikaden gehen.", "Wider audience, but fans may revolt.")
                                                  : f == 2 ? Loc.T("Fans jubeln und tragen das Publikumsurteil, das breite Publikum ist etwas kleiner.", "Fans cheer and lift the audience score, the general audience is a bit smaller.")
                                                  : Loc.T("Ein Mittelweg zwischen Fans und breitem Publikum.", "A middle way between fans and the general audience.");
        public static string ToneName(int t) => t == 0 ? Loc.T("Familie (ab 6)", "Family (PG)") : t == 2 ? Loc.T("Hart (ab 16/18)", "Mature (R)") : Loc.T("Abenteuer (ab 12)", "Adventure (PG-13)");

        static bool KindFits(Partner p, int format) => format == 0 ? p.Kind == 0 : format == 1 ? p.Kind == 1 || p.Name == "Walt Disney Pictures" || p.Name == "Sony Pictures" : format == 2 ? p.Kind == 2 : p.Kind == 3 || p.Name == "Netflix";
        public static IEnumerable<Partner> PartnersFor(int format) => Partners.Where(p => G.Year >= p.From && G.Year <= p.To && KindFits(p, format) && !Film.OwnedStudio(p.Name));
        public static Partner PartnerByName(string n) => Partners.FirstOrDefault(p => p.Name == n);

        // ===================================================================== Marken
        public static IEnumerable<gameScript> MyIps() => G.AllGames.Where(g => g && g.mainIP == g.myID && g.ownerID == G.PlayerId && !g.inDevelopment && g.reviewTotal > 0);
        public static IEnumerable<gameScript> IpGames(gameScript ip) => G.AllGames.Where(g => g && g.mainIP == ip.myID && !g.inDevelopment && g.reviewTotal > 0);

        /// <summary>Stärke einer Marke 0–100: IP-Punkte des Spiels, Wertungen und Verkäufe.</summary>
        public static double IpScore(gameScript ip)
        {
            if (!ip) return 0;
            var games = IpGames(ip).ToList();
            double avg = games.Count > 0 ? games.Average(g => (double)g.reviewTotal) : ip.reviewTotal;
            double sales = games.Sum(g => (double)Math.Max(0, g.sellsTotal));
            double pts = G.Clamp(ip.ipPunkte, 0, 1000) / 10.0;
            return G.Clamp(0.45 * pts + 0.3 * avg + 0.25 * Math.Min(100, Math.Log10(1 + sales) * 13), 0, 100);
        }

        static double ScoreOf(Adaptation a)
        {
            if (a.Original) return Cinema.StrengthOf(a);
            double s = IpScore(G.Game(a.IpGameId));
            if (a.IpGameId2 >= 0) s = Math.Min(100, Math.Max(s, IpScore(G.Game(a.IpGameId2))) + 8);
            return s;
        }

        public static double EraQuality()
        {
            double y = G.YearF;
            return y < 1995 ? 30 : y < 2005 ? 37 : y < 2016 ? 44 : y < 2021 ? 54 : 62;
        }

        static double CpiIdx => Econ.Cpi() / Econ.Cpi(2020);
        /// <summary>Eigener Anteil an Heimkino, Pay-TV und Free-TV nach Herstellung, Vertrieb und Beteiligungen.</summary>
        public static double AncShare => AncShareIn(G.Year);
        static double AncShareIn(int y) => y < 2009 ? 0.4 : 0.55;   // Kassetten und DVDs kosten Herstellung und Handelsspanne

        /// <summary>Streamingkriege: 2019–2022 zahlen die Dienste Rekordsummen für Serien, danach wird gespart.</summary>
        public static double StreamingWar(int format) => format < 2 ? 1 : G.Year >= 2019 && G.Year <= 2022 ? 1.5 : G.Year >= 2023 ? 1.1 : 1;

        public static double BaseFee(int format, double ipScore)
        {
            double b = new[] { 3e6, 2e6, 1.5e6, 0.6e6 }[format];
            return b * Math.Pow(Math.Max(5, ipScore) / 60.0, 1.5) * CpiIdx;
        }

        public static double FeeFor(int format, double ipScore, int control) => BaseFee(format, ipScore) * (1 - 0.15 * control) * StreamingWar(format);
        public static double BackendFor(int format, int control) => format <= 1 ? 0.02 + 0.01 * control : 0;
        public static double BudgetFor(int format, double ipScore, Partner p)
        {
            double b = new[] { 90e6, 100e6, 60e6, 12e6 }[format];
            return b * (0.5 + ipScore / 100.0) * (0.7 + (p != null ? p.Reach : 0.7) * 0.4) * CpiIdx * (G.YearF < 2000 ? 0.6 : 1);
        }

        /// <summary>Wahrscheinlichkeit, dass ein Partner einen Vorschlag annimmt.</summary>
        public static double AcceptChance(gameScript ip, Partner p, int format, int control)
        {
            if (ip == null || p == null) return 0;
            double sc = IpScore(ip);
            double need = 35 + p.Q * 30 + (format == 0 ? 8 : format == 2 ? 5 : 0);
            double c = 0.5 + (sc - need) / 40.0 - control * 0.08 + Departments.Mkt * 0.02 + (FS != null ? FS.Climate * 0.005 : 0);
            if (M.Adaptations.Any(a => a.IpGameId == ip.myID && a.Status == 2 && a.Quality >= 70)) c += 0.15;      // frühere Hits
            return G.Clamp(c, 0.03, 0.95);
        }

        /// <summary>Wunsch-Team, Werktreue und Ton (gelten bei Lizenzen nur mit Mitsprache, sonst entscheidet der Partner).</summary>
        public class TeamPick { public int Director = -1, Writer = -1, Star = -1, Fidelity = 1, Tone = 1; }

        public static string Pitch(gameScript ip, Partner p, int format, int control, double coFinance, TeamPick pick = null)
        {
            if (!On) return Loc.T("Verfilmungen sind in diesem Spielstand aus oder es ist noch zu früh.", "Adaptations are off in this save or it is too early.");
            if (!ip || ip.ownerID != G.PlayerId) return Loc.T("Nur eigene Marken.", "Only your own brands.");
            if (p == null || !KindFits(p, format) || G.Year < p.From || G.Year > p.To) return Loc.T("Dieser Partner macht dieses Format nicht.", "This partner doesn't do this format.");
            if (G.Year < FormatFrom[format]) return Loc.T($"{FormatName(format)} gibt es für Spielmarken erst ab {FormatFrom[format]}.", $"{FormatName(format)} for game brands only from {FormatFrom[format]}.");
            if (M.Adaptations.Count(a => a.IpGameId == ip.myID && a.Status <= 1) >= 2) return Loc.T("Für diese Marke laufen schon zwei Projekte.", "Two projects are already running for this brand.");
            string key = p.Name + "|" + ip.myID;
            if (M.PitchCooldown.TryGetValue(key, out int w) && G.Now - w < 48) return Loc.T($"{p.Name} hat diese Marke innerhalb des letzten Jahres schon geprüft.", $"{p.Name} already reviewed this brand within the last year.");
            M.PitchCooldown[key] = G.Now;
            double sc = IpScore(ip);
            var a = new Adaptation
            {
                Id = M.NextId++, Ver = 112, IpGameId = ip.myID, IpName = ip.GetIpName(), Partner = p.Name, Format = format, Control = control, CoFinance = G.Clamp(coFinance, 0, 0.5),
                Fee = FeeFor(format, sc, control), Backend = BackendFor(format, control), Budget = BudgetFor(format, sc, p), PitchWeek = G.Now, Status = 0,
            };
            if (pick != null && control >= 2)
            {
                a.Fidelity = G.Clamp(pick.Fidelity, 0, 2); a.Tone = G.Clamp(pick.Tone, 0, 2);
                a.Director = Film.Free(Film.Tal(pick.Director)) ? pick.Director : -1;
                a.Writer = Film.Free(Film.Tal(pick.Writer)) ? pick.Writer : -1;
                a.Star = Film.Free(Film.Tal(pick.Star)) ? pick.Star : -1;
            }
            else { a.Fidelity = -1; a.Tone = -1; }   // entscheidet der Partner
            a.Title = ip.GetIpName() + (format == 0 || format == 1 ? "" : Loc.T(" – Die Serie", ": The Series"));
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Vorschlag an {p.Name}", $"pitched to {p.Name}"));
            M.Adaptations.Add(a);
            return null;
        }

        static void Answer(Adaptation a)
        {
            var ip = G.Game(a.IpGameId);
            var p = PartnerByName(a.Partner);
            a.Answered = true;
            if (!ip || p == null) { a.Status = 3; return; }
            double ch = AcceptChance(ip, p, a.Format, a.Control);
            if (!G.Chance(ch))
            {
                a.Status = 3;
                a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T("abgelehnt", "declined"));
                News.Add(Loc.T($"{p.Name} lehnt eine {FormatName(a.Format)}-Umsetzung von „{a.IpName}“ ab.", $"{p.Name} declines a {FormatName(a.Format)} adaptation of \"{a.IpName}\"."), News.Own, G.PlayerId, true);
                return;
            }
            var d = Decisions.Push("adapt_offer", Loc.T("Angebot: ", "Offer: ") + FormatName(a.Format) + " – " + a.IpName,
                OfferText(a, true), Loc.T("Unterschreiben", "Sign"), Loc.T("Höhere Gebühr verlangen (+30 %, Risiko)", "Ask for a higher fee (+30%, risky)"), Loc.T("Ablehnen", "Decline"));
            if (d != null) { d.A = a.Id; d.ExpireWeek = G.Now + 8; }
        }

        static string Terms(Adaptation a)
        {
            string back = a.Backend > 0 ? Loc.T($" + {G.Pct(a.Backend, 0)} vom Einspielergebnis", $" + {G.Pct(a.Backend, 0)} of the gross") : Loc.T(" + Bonus bei Erfolg", " + bonus if successful");
            return Loc.T($"{G.MoneyShort(a.Fee)}{back}, Rolle: {ControlName(a.Control)}", $"{G.MoneyShort(a.Fee)}{back}, role: {ControlName(a.Control)}");
        }

        static string OfferText(Adaptation a, bool pitched)
        {
            string intro = pitched ? Loc.T($"{a.Partner} will deine Marke „{a.IpName}“ als {FormatName(a.Format)} umsetzen.", $"{a.Partner} wants to adapt your brand \"{a.IpName}\" as a {FormatName(a.Format)}.")
                                   : Loc.T($"{a.Partner} bietet an, „{a.IpName}“ als {FormatName(a.Format)} umzusetzen.", $"{a.Partner} offers to adapt \"{a.IpName}\" as a {FormatName(a.Format)}.");
            string back = a.Backend > 0 ? Loc.T($", dazu {G.Pct(a.Backend, 0)} vom Einspielergebnis und der Verwertung", $", plus {G.Pct(a.Backend, 0)} of the gross and later windows") : Loc.T(", bei Erfolg ein Bonus je Staffel", ", plus a bonus per season if successful");
            string co = a.CoFinance > 0 ? Loc.T($" Du finanzierst {G.Pct(a.CoFinance, 0)} des Budgets ({G.MoneyShort(a.Budget * a.CoFinance)}) und bekommst den gleichen Anteil am Gewinn.", $" You fund {G.Pct(a.CoFinance, 0)} of the budget ({G.MoneyShort(a.Budget * a.CoFinance)}) and get the same share of profits.") : "";
            string team = a.Control >= 2 ? Loc.T(" Mit deiner Mitsprache bestimmst du Team, Werktreue und Ton mit.", " With your say you help choose the team, faithfulness and tone.") : Loc.T(" Team, Werktreue und Ton bestimmt der Partner.", " The partner picks team, faithfulness and tone.");
            return intro + Loc.T($" Lizenzgebühr {G.MoneyShort(a.Fee)}{back}. Budget etwa {G.MoneyShort(a.Budget)}, deine Rolle: {ControlName(a.Control)}.", $" Licence fee {G.MoneyShort(a.Fee)}{back}. Budget about {G.MoneyShort(a.Budget)}, your role: {ControlName(a.Control)}.") + co + team;
        }

        static void OnOffer(Decision d, int opt)
        {
            var a = M?.Adaptations.FirstOrDefault(x => x.Id == d.A);
            if (a == null || a.Status != 0) return;
            if (opt == 2) { a.Status = 3; a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T("von dir abgelehnt", "declined by you")); return; }
            if (opt == 1)
            {
                if (!G.Chance(0.55 + Departments.Law * 0.05))
                {
                    a.Status = 3; a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T("Verhandlung gescheitert", "negotiation failed"));
                    News.Add(Loc.T($"{a.Partner} zieht sich aus den Gesprächen über „{a.IpName}“ zurück.", $"{a.Partner} walks away from the \"{a.IpName}\" talks."), News.Own, G.PlayerId);
                    return;
                }
                a.Fee *= 1.3;
            }
            Sign(a);
        }

        /// <summary>Bieterkampf: mehrere Partner wollen dieselbe Marke.</summary>
        static void OnBids(Decision d, int opt)
        {
            var ids = new[] { d.A, d.B, d.C }.Where(i => i >= 0).ToList();
            for (int i = 0; i < ids.Count; i++)
            {
                var a = Get(ids[i]); if (a == null || a.Status != 0) continue;
                if (i == opt) Sign(a);
                else { a.Status = 3; a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T("Gebot nicht angenommen", "bid not accepted")); }
            }
        }

        /// <summary>Partner entscheidet Team, Werktreue und Ton, wo du nicht mitredest.</summary>
        static void PartnerChoices(Adaptation a, Partner p)
        {
            var ip = G.Game(a.IpGameId);
            if (a.Fidelity < 0) a.Fidelity = G.Year >= 2019 ? (G.Chance(0.55) ? 2 : 1) : G.Year >= 2005 ? (G.Chance(0.6) ? 1 : 0) : (G.Chance(0.55) ? 0 : 1);
            if (a.Tone < 0)
            {
                int usk = ip ? ip.usk : 2;
                a.Tone = usk >= 4 ? (G.Chance(0.6) ? 2 : 1) : usk <= 1 ? (a.Format == 1 || a.Format == 3 || G.Chance(0.5) ? 0 : 1) : 1;
            }
            double q = p != null ? p.Q : 0.5;
            if (a.Director < 0) a.Director = Film.PartnerPick(0, q, false);
            if (a.Writer < 0) a.Writer = Film.PartnerPick(1, q, false);
            if (a.Star < 0 && a.Format != 3) a.Star = Film.PartnerPick(2, q, q >= 0.6);
        }

        public static int ProductionWeeks(int format) => format == 0 ? UnityEngine.Random.Range(120, 200) : format == 1 ? UnityEngine.Random.Range(130, 190) : format == 2 ? UnityEngine.Random.Range(80, 130) : UnityEngine.Random.Range(60, 100);

        static void Sign(Adaptation a)
        {
            double co = a.Budget * a.CoFinance;
            if (co > 0 && !G.CanSpend(co * 0.5)) { a.CoFinance = 0; co = 0; }
            a.Status = 1; a.StartWeek = G.Now; a.Ver = 112;
            a.ReleaseWeek = G.Now + ProductionWeeks(a.Format);
            Film.EnsurePool();
            PartnerChoices(a, PartnerByName(a.Partner));
            Film.Bind(a);
            G.Earn(a.Fee, Book.IpIncome, "adapt.fee");
            M.AdaptIncomeYear += a.Fee; M.AdaptIncomeTotal += a.Fee; a.Income += a.Fee;
            if (co > 0) { G.Pay(co * 0.5, Book.MiscExpense, "adapt.cofinance"); a.Paid += co * 0.5; a.Spent += co * 0.5; M.AdaptCostTotal += co * 0.5; }
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Vertrag unterschrieben, Start geplant {G.MonthYear(a.ReleaseWeek)}", $"contract signed, release planned {G.MonthYear(a.ReleaseWeek)}"));
            a.Log.Add(G.MonthYear(G.Now) + ": " + TeamLine(a));
            News.Add(Loc.T($"{a.Partner} verfilmt „{a.IpName}“ ({FormatName(a.Format)}). Start geplant für {G.MonthYear(a.ReleaseWeek)}.", $"{a.Partner} adapts \"{a.IpName}\" ({FormatName(a.Format)}). Planned release {G.MonthYear(a.ReleaseWeek)}."), News.Own, G.PlayerId, true);
            BoostIp(a, 0.25, 8, 3);
        }

        public static string TeamLine(Adaptation a)
        {
            var l = new List<string>();
            if (a.Director >= 0) l.Add(Film.RoleName(0, a.Format >= 2) + ": " + Film.TalName(a.Director));
            if (a.Writer >= 0) l.Add(Film.RoleName(1) + ": " + Film.TalName(a.Writer));
            if (a.Star >= 0) l.Add(Film.RoleName(2) + ": " + Film.TalName(a.Star));
            l.Add(FidelityName(a.Fidelity < 0 ? 1 : a.Fidelity) + ", " + ToneName(a.Tone < 0 ? 1 : a.Tone));
            return string.Join(" · ", l);
        }

        // ===================================================================== Eigenproduktion
        public static readonly double[] LevelMul = { 0.45, 0.8, 1.3, 2.0, 2.75 };
        public static string LevelName(int l) => l == 0 ? Loc.T("Klein", "Small") : l == 1 ? Loc.T("Mittel", "Medium") : l == 2 ? Loc.T("Groß", "Large") : l == 3 ? "Blockbuster" : Loc.T("Event-Film", "Event film");

        public static double OwnBudget(int format, double sc, int level) => BudgetFor(format, sc, null) * LevelMul[G.Clamp(level, 0, 4)];
        public static double TeamFees(TeamPick t) => t == null ? 0 : Film.Fee(Film.Tal(t.Director)) + Film.Fee(Film.Tal(t.Writer)) + Film.Fee(Film.Tal(t.Star));

        /// <summary>Kosten zum Start einer Eigenproduktion: Gagen plus 30 % des Budgets (40 % zur Halbzeit, 30 % zum Start, Kinofilme dazu 40 % Werbung).</summary>
        public static double OwnUpfront(int format, double sc, int level, TeamPick t) => TeamFees(t) + OwnBudget(format, sc, level) * 0.3;

        public static string CheckOwn(gameScript ip, int format, TeamPick t, int universeId, int ip2)
        {
            if (!On) return Loc.T("Verfilmungen sind aus.", "Adaptations are off.");
            if (!Film.HasStudio) return Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this.");
            if (Film.OwnRunning >= Film.Capacity) return Loc.T($"Dein Studio produziert schon {Film.OwnRunning} Projekt(e) – mehr geht erst nach einem Ausbau.", $"Your studio is already producing {Film.OwnRunning} project(s) – expand it for more.");
            if (!ip) return Loc.T("Wähle eine Marke.", "Pick a brand.");
            bool foreign = ip.ownerID != G.PlayerId;
            if (foreign && !Film.HasRights(ip.myID)) return Loc.T("Für fremde Marken brauchst du erst die Filmrechte.", "You need the film rights for other companies' brands first.");
            if (G.Year < FormatFrom[format]) return Loc.T($"{FormatName(format)} gibt es erst ab {FormatFrom[format]}.", $"{FormatName(format)} only from {FormatFrom[format]}.");
            if (M.Adaptations.Count(a => a.IpGameId == ip.myID && a.Status <= 1) >= 2) return Loc.T("Für diese Marke laufen schon zwei Projekte.", "Two projects are already running for this brand.");
            if (t == null || !Film.Free(Film.Tal(t.Director)) || !Film.Free(Film.Tal(t.Writer))) return Loc.T("Wähle freie Leute für Regie und Drehbuch.", "Pick available people for director and writer.");
            if (t.Star >= 0 && !Film.Free(Film.Tal(t.Star))) return Loc.T("Die Hauptrolle ist schon anderweitig gebunden.", "The lead is already committed elsewhere.");
            if (ip2 >= 0)
            {
                var u = Film.Uni(universeId);
                if (u == null || !u.Ips.Contains(ip.myID) || !u.Ips.Contains(ip2) || ip2 == ip.myID) return Loc.T("Ein Crossover braucht zwei Marken desselben Universums.", "A crossover needs two brands from the same universe.");
                if (!All.Any(a => a.Status == 2 && a.UniverseId == universeId && a.IpGameId == ip2)) return Loc.T("Die zweite Marke braucht schon eine eigene Verfilmung im Universum.", "The second brand needs its own released adaptation in the universe first.");
            }
            if (universeId >= 0)
            {
                var u = Film.Uni(universeId);
                if (u == null || !u.Ips.Contains(ip.myID)) return Loc.T("Die Marke gehört nicht zu diesem Universum.", "The brand isn't part of this universe.");
            }
            return null;
        }

        public static string StartOwn(gameScript ip, int format, int level, TeamPick t, int universeId, int ip2)
        {
            string e = CheckOwn(ip, format, t, universeId, ip2);
            if (e != null) return e;
            double sc = IpScore(ip);
            if (ip2 >= 0) sc = Math.Min(100, Math.Max(sc, IpScore(G.Game(ip2))) + 8);
            double budget = OwnBudget(format, sc, level), fees = TeamFees(t), up = fees + budget * 0.3;
            if (!Film.Afford(up)) return Loc.T($"Nicht genug Geld ({G.MoneyShort(up)}).", $"Not enough money ({G.MoneyShort(up)}).");
            bool foreign = ip.ownerID != G.PlayerId;
            var a = new Adaptation
            {
                Id = M.NextId++, Ver = 112, Own = true, Foreign = foreign, OwnerId = foreign ? ip.ownerID : -1, IpGameId = ip.myID, IpGameId2 = ip2, IpName = ip.GetIpName(),
                Partner = Film.StudioName, Format = format, Control = 3, Budget = budget, BudgetLevel = level, Status = 1, StartWeek = G.Now, PitchWeek = G.Now, Answered = true,
                Director = t.Director, Writer = t.Writer, Star = format == 3 ? -1 : t.Star, Fidelity = G.Clamp(t.Fidelity, 0, 2), Tone = G.Clamp(t.Tone, 0, 2), UniverseId = universeId,
            };
            var ip2g = ip2 >= 0 ? G.Game(ip2) : null;
            a.Title = ip2g ? ip.GetIpName() + " × " + ip2g.GetIpName() : ip.GetIpName() + (format <= 1 ? "" : Loc.T(" – Die Serie", ": The Series"));
            a.ReleaseWeek = G.Now + (int)(ProductionWeeks(format) * (level >= 3 ? 1.15 : 1));
            G.Pay(fees, Book.MiscExpense, "film.talent");
            G.Pay(budget * 0.3, Book.MiscExpense, "film.budget");
            a.Spent += up; FS.YearCost += up;
            M.Adaptations.Add(a);
            Film.Bind(a);
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Eigenproduktion gestartet ({LevelName(level)}, Budget {G.MoneyShort(budget)}), Start geplant {G.MonthYear(a.ReleaseWeek)}", $"own production started ({LevelName(level)}, budget {G.MoneyShort(budget)}), release planned {G.MonthYear(a.ReleaseWeek)}"));
            a.Log.Add(G.MonthYear(G.Now) + ": " + TeamLine(a));
            News.Add(Loc.T($"{Film.StudioName} produziert „{a.Title}“ ({FormatName(format)}). Start geplant für {G.MonthYear(a.ReleaseWeek)}.", $"{Film.StudioName} produces \"{a.Title}\" ({FormatName(format)}). Planned release {G.MonthYear(a.ReleaseWeek)}."), News.Own, G.PlayerId, true);
            BoostIp(a, 0.25, 8, 3);
            return null;
        }

        /// <summary>Weitere Staffel einer eigenen Serie.</summary>
        static void OwnNextSeason(Adaptation prev)
        {
            var ip = G.Game(prev.IpGameId);
            var a = new Adaptation
            {
                Id = M.NextId++, Ver = 112, Own = true, Foreign = prev.Foreign, OwnerId = prev.OwnerId, IpGameId = prev.IpGameId, IpGameId2 = prev.IpGameId2, IpName = prev.IpName,
                Partner = Film.StudioName, Format = prev.Format, Control = 3, Budget = prev.Budget * 1.12, BudgetLevel = prev.BudgetLevel, Status = 1, StartWeek = G.Now, PitchWeek = G.Now, Answered = true,
                Director = Film.Free(Film.Tal(prev.Director)) ? prev.Director : Film.PartnerPick(0, Film.StudioQ(), false),
                Writer = Film.Free(Film.Tal(prev.Writer)) ? prev.Writer : Film.PartnerPick(1, Film.StudioQ(), false),
                Star = prev.Star >= 0 && Film.Free(Film.Tal(prev.Star)) ? prev.Star : -1,
                Fidelity = prev.Fidelity, Tone = prev.Tone, UniverseId = prev.UniverseId, Season = prev.Season + 1, Title = prev.Title, Quality = prev.Quality, Hype = prev.Cliff ? 15 : 5,
            };
            a.ReleaseWeek = G.Now + ProductionWeeks(a.Format);
            Cinema.CopySeason(prev, a);
            double fees = Film.Fee(Film.Tal(a.Director)) + Film.Fee(Film.Tal(a.Writer)) + (a.Cast.Count > 0 ? a.Cast.Sum(c => c.Fee) : Film.Fee(Film.Tal(a.Star))) + Film.Fee(Film.Tal(a.Composer)) + Film.Fee(Film.Tal(a.Producer));
            OwnCost(a, fees, "film.talent");
            OwnCost(a, a.Budget * 0.3, "film.budget");
            M.Adaptations.Add(a);
            Film.Bind(a);
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Staffel {a.Season} in Produktion", $"season {a.Season} in production"));
        }

        static void OnSeason(Decision d, int opt)
        {
            var a = Get(d.A); if (a == null) return;
            if (opt == 0)
            {
                if (Film.OwnRunning >= Film.Capacity) { News.Add(Loc.T($"Keine Kapazität im Studio – Staffel {a.Season + 1} von „{a.Title}“ fällt aus.", $"No studio capacity – season {a.Season + 1} of \"{a.Title}\" is dropped."), News.Own, G.PlayerId); return; }
                OwnNextSeason(a);
            }
            else EndSeries(a);
        }

        /// <summary>Kosten einer Eigenproduktion; bei Koproduktionen zahlt der Partner seinen Anteil (seit 1.18).</summary>
        public static void OwnCost(Adaptation a, double x, string key)
        {
            double mine = x * (1 - a.CoShare);
            if (mine <= 0) return;
            G.Pay(mine, Book.MiscExpense, key);
            a.Spent += mine; FS.YearCost += mine;
        }

        // ===================================================================== Aktionen während der Produktion
        public static bool CanReschedule(Adaptation a) => a != null && a.Status == 1 && (a.Own || a.Control >= 2) && a.ReleaseWeek - G.Now >= 4;

        static int NextMonthStart(int month)
        {
            int w = G.Year * 48 + (month - 1) * 4;
            while (w <= G.Now + 3) w += 48;
            return w;
        }

        /// <summary>Starttermin: 1 nächster Sommer (Juni), 2 Weihnachtsgeschäft (Mitte November), 3 drei Monate später.</summary>
        public static int ShiftTarget(Adaptation a, int mode)
        {
            int w = mode == 1 ? NextMonthStart(6) : mode == 2 ? NextMonthStart(11) + 2 : a.ReleaseWeek + 12;
            while (w <= a.ReleaseWeek) w += 48;
            return w;
        }

        public static double ShiftCost(Adaptation a, int target) => a.Own ? a.Budget * 0.01 * Math.Max(0, target - a.ReleaseWeek) / 4.0 : 0;

        public static string Reschedule(Adaptation a, int mode)
        {
            if (!CanReschedule(a)) return Loc.T("Den Starttermin kannst du nur mit Mitsprache oder bei Eigenproduktionen ändern, und nicht mehr in den letzten vier Wochen.", "You can only move the date with a say or for own productions, and not in the last four weeks.");
            return Move(a, ShiftTarget(a, mode));
        }

        /// <summary>Eigenen Film in einen bestimmten Monat legen (Woche / 4).</summary>
        public static string MoveTo(Adaptation a, int month)
        {
            if (!CanReschedule(a) || !a.Own) return Loc.T("In den letzten vier Wochen geht das nicht mehr.", "Not possible in the last four weeks.");
            int w = Cinema.StartIn(a, month);
            return w < Cinema.EarliestStart(a) && w != a.ReleaseWeek ? Loc.T("So schnell wird der Film nicht fertig.", "The film won't be ready that soon.") : Move(a, w);
        }

        static string Move(Adaptation a, int w)
        {
            if (w == a.ReleaseWeek) return null;
            double c = ShiftCost(a, w);
            if (c > 0) { if (!Film.Afford(c)) return Loc.T($"Nicht genug Geld ({G.MoneyShort(c)}).", $"Not enough money ({G.MoneyShort(c)})."); OwnCost(a, c, "film.budget"); }
            int moved = w - a.ReleaseWeek; a.ReleaseWeek = w;
            Film.Bind(a); if (a.Own) Cinema.Moved(a, moved);
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Start verschoben auf {G.MonthYear(w)}", $"release moved to {G.MonthYear(w)}"));
            return null;
        }

        public static double CampaignCost(Adaptation a) => Math.Max(0.5e6 * CpiIdx, a.Budget * 0.02);

        /// <summary>Begleitkampagne: Spiele der Marke, Trailer im Spiel, Aktionen im Handel – mehr Schub für Film und Spiele.</summary>
        public static string StartCampaign(Adaptation a)
        {
            if (a == null || a.Status != 1) return Loc.T("Nur vor dem Start.", "Only before release.");
            if (a.Campaign) return Loc.T("Die Kampagne läuft schon.", "The campaign is already running.");
            if (!CampaignFits(a)) return Loc.T("Dafür braucht der Film ein eigenes Spiel.", "The film needs a game of yours for this.");
            double c = CampaignCost(a);
            if (!Film.Afford(c)) return Loc.T($"Nicht genug Geld ({G.MoneyShort(c)}).", $"Not enough money ({G.MoneyShort(c)}).");
            G.PayGame(c, 12, "adapt.campaign");
            a.Campaign = true; a.Spent += c;
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Begleitkampagne gebucht ({G.MoneyShort(c)})", $"tie-in campaign booked ({G.MoneyShort(c)})"));
            return null;
        }

        /// <summary>Die Begleitkampagne läuft über deine Spiele. Für Filme ohne Spiel gibt es die Kinowerbung.</summary>
        public static bool CampaignFits(Adaptation a) => !a.Original || a.TieInGameId >= 0 || (Cinema.Brand(a.BrandId)?.Games.Count ?? 0) > 0;

        public static IEnumerable<gameScript> DevGames() => G.AllGames.Where(g => g && g.inDevelopment && g.developerID == G.PlayerId);
        /// <summary>Film, zu dem das Spiel gerade als „Spiel zum Film“ gehört.</summary>
        public static Adaptation TieInOf(gameScript g) => g ? All.FirstOrDefault(x => x.TieInGameId == g.myID && !x.TieInDone) : null;
        /// <summary>Spiele in Entwicklung, die zu diesem Film passen: bei Filmmarken Spiele der Marke oder neue Reihen, sonst jedes ohne andere Filmlizenz.</summary>
        public static IEnumerable<gameScript> TieInCandidates(Adaptation a)
        {
            var b = a.Original ? Cinema.Brand(a.BrandId) ?? Cinema.BrandByProp(a.PropKey) : null;
            var link = a.Original ? Cinema.LinkCandidates().ToList() : null;
            return DevGames().Where(g => TieInOf(g) == null && (a.Original ? link.Contains(g) || b != null && Cinema.BrandOfGame(g) == b : Cinema.FilmTie(g) == null));
        }

        public static double StarCost(Adaptation a) => Film.Fee(Film.Tal(a.Star)) * 0.25;

        /// <summary>Spiel zum Film: ein eigenes Spiel in Entwicklung wird mit dem Start verknüpft, auf Wunsch mit dem Star (Motion Capture, Stimme).</summary>
        public static string AttachTieIn(Adaptation a, gameScript g, bool star)
        {
            if (a == null || a.Status != 1) return Loc.T("Nur vor dem Start.", "Only before release.");
            if (a.Foreign) return Loc.T("Für fremde Marken darfst du kein Spiel machen.", "You may not make a game for another company's brand.");
            if (!g || !g.inDevelopment) return Loc.T("Wähle ein Spiel in Entwicklung.", "Pick a game in development.");
            if (All.Any(x => x != a && x.TieInGameId == g.myID && !x.TieInDone)) return Loc.T("Das Spiel gehört schon zu einer anderen Verfilmung.", "That game already belongs to another adaptation.");
            if (a.TieInGameId != g.myID)
            {
                if (!TieInCandidates(a).Contains(g)) return Cinema.FilmTie(g) ?? Loc.T("Dieses Spiel gehört zu einer anderen Reihe.", "This game belongs to another series.");
                a.TieInGameId = g.myID;
                a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Spiel zum Film: „{g.GetNameSimple()}“", $"tie-in game: \"{g.GetNameSimple()}\""));
                Cinema.OnTieIn(a, g);
            }
            if (star && a.Star >= 0 && !a.TieInStar)
            {
                double c = StarCost(a);
                if (!Film.Afford(c)) return Loc.T($"Spiel verknüpft, aber kein Geld für den Star ({G.MoneyShort(c)}).", $"Game linked, but no money for the star ({G.MoneyShort(c)}).");
                G.Pay(c, Book.MiscExpense, "film.tiein.star");
                a.Spent += c; a.TieInStar = true;
                g.points_grafik *= 1.03f; g.points_sound *= 1.03f;
                g.AddHype(10); if (g.hype > 100) g.hype = 100;
                a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"{Film.TalName(a.Star)} spielt im Spiel mit (Motion Capture, Stimme)", $"{Film.TalName(a.Star)} appears in the game (motion capture, voice)"));
            }
            return null;
        }

        // ===================================================================== Produktion
        static void Produce(Adaptation a)
        {
            if (a.Own) Cinema.SetWeek(a);
            if (!a.Halfway && (a.ShootEnd >= 0 ? a.CutWeek >= 0 : G.Now >= a.StartWeek + (a.ReleaseWeek - a.StartWeek) / 2))
            {
                a.Halfway = true;
                double co = a.Budget * a.CoFinance * 0.5;
                if (co > 0) { if (G.CanSpend(co)) { G.Pay(co, Book.MiscExpense, "adapt.cofinance"); a.Paid += co; a.Spent += co; M.AdaptCostTotal += co; } else { a.CoFinance *= 0.5; } }
                if (a.Own) OwnCost(a, a.Budget * 0.4, "film.budget");
                string what = a.Format <= 1 ? Loc.T("Erster Trailer", "First trailer") : Loc.T("Besetzung bekannt", "Cast announced");
                News.Add(Loc.T($"{what}: „{a.Title}“ von {a.Partner} sorgt für Gesprächsstoff.", $"{what}: \"{a.Title}\" by {a.Partner} gets people talking."), News.Own, G.PlayerId, true);
                BoostIp(a, 0.4, 8, 5);
                if (!a.Own && !a.Delayed && G.Chance(a.Format <= 1 ? 0.22 : 0.12))
                {
                    a.Delayed = true;
                    int add = UnityEngine.Random.Range(20, 50);
                    a.ReleaseWeek += add;
                    Film.Bind(a);
                    a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Verschiebung um {add} Wochen", $"delayed by {add} weeks"));
                    News.Add(Loc.T($"Produktionsprobleme: „{a.Title}“ verschiebt sich auf {G.MonthYear(a.ReleaseWeek)}.", $"Production trouble: \"{a.Title}\" slips to {G.MonthYear(a.ReleaseWeek)}."), News.Own, G.PlayerId);
                }
            }
            if (a.Own) Cinema.ShootWeek(a);
            if (G.Now >= a.ReleaseWeek) Premiere(a);
        }

        // ===================================================================== Start
        public static double ReleaseSeason(int week)
        {
            int m = (week % 48) / 4 + 1;
            return m == 6 || m == 7 ? 1.25 : m == 11 || m == 12 ? 1.2 : m == 5 ? 1.1 : m == 1 || m == 2 ? 0.85 : m == 9 ? 0.9 : 1.0;
        }

        static bool ToneMismatch(Adaptation a, gameScript ip, out int dir)
        {
            dir = 0; if (!ip) return false;
            if (a.Tone == 0 && ip.usk >= 4) { dir = -1; return true; }
            if (a.Tone == 2 && ip.usk <= 1) { dir = 1; return true; }
            return false;
        }

        static void Income(Adaptation a, double x, string key, Book own = Book.MiscIncome)
        {
            if (x <= 0) return;
            if (a.Own) x *= 1 - a.CoShare;
            if (a.Own) { G.Earn(x, own, key); FS.YearIncome += x; }
            else { G.Earn(x, Book.IpIncome, key); M.AdaptIncomeYear += x; M.AdaptIncomeTotal += x; }
            a.Income += x;
        }

        /// <summary>Alles, was Kritik, Publikum und Reichweite eines Projekts bestimmt (seit 1.18 auch für die Prognose).</summary>
        public class Eval { public double Q, Aud, Sc, Reach, Mul, Sd; public bool Mism; }

        /// <param name="tq">Aufschlüsselung der Kritik (seit 1.18.3): Jeder Posten wird beim Rechnen mitgeschrieben, damit Anzeige und Rechnung nie auseinanderlaufen.</param>
        /// <param name="ta">dasselbe fürs Publikum</param>
        /// <param name="tm">Faktoren für die Zuschauerzahl</param>
        /// <summary>Bremse für sehr gute Filme: Dieser Anteil jedes Punkts über 64 geht verloren (bis 1.19.4 die Hälfte).</summary>
        public static double QBrake = 0.35;

        public static Eval Evaluate(Adaptation a, double noiseQ, double noiseA, List<Part> tq = null, List<Part> ta = null, List<Part> tm = null)
        {
            var e = new Eval();
            var ip = G.Game(a.IpGameId);
            if (a.Original) ip = null;
            var p = a.Own ? null : PartnerByName(a.Partner);
            double sc = e.Sc = ScoreOf(a);
            double pq = a.Own ? Film.StudioQ() : (p?.Q ?? 0.5);
            e.Reach = a.Own ? Math.Max(Film.StudioReach(), a.CoReach) : (p?.Reach ?? 0.7);
            double ctrl = new[] { 0.0, 3, 6, 8 }[G.Clamp(a.Control, 0, 3)];
            e.Sd = a.Own ? Cinema.Spread(a) : a.Control == 3 ? 15 : 13;
            double fb = 48 + pq * 20;   // Können eines nicht besetzten Platzes
            int fid = a.Original && a.Src != 2 ? 1 : a.Fidelity < 0 ? 1 : a.Fidelity, tone = a.Tone < 0 ? 1 : a.Tone;

            string fidWhy = a.Original && a.Src != 2 ? null : FidelityName(fid);   // ohne Vorlage gibt es nichts, dem man treu sein kann

            // --- Kritik
            double q = (a.Original ? Cinema.BaseQuality(a, tq) : Part.Add(tq, "base", EraQuality()) + Part.Add(tq, "climate", (FS?.Climate ?? 0) * 0.3) + Part.Add(tq, "brand", (sc - 50) * 0.2, Loc.T($"Stärke {sc:0}", $"strength {sc:0}")))
                     + Part.Add(tq, "base", 0.35 * 18 - 9) + Part.Add(tq, "rep", (pq - 0.35) * 18, Film.HasStudio && a.Own ? Loc.T($"Ruf {FS.Studio.Reputation:0} von 100", $"reputation {FS.Studio.Reputation:0} of 100") : null)
                     + Part.Add(tq, "base", ctrl) + Part.Add(tq, "cofin", a.CoFinance > 0 ? 2 : 0) + Film.TeamQ(a, fb, tq)
                     + Part.Add(tq, "fid", fid == 0 ? -2 : fid == 2 ? 2 : 0, fidWhy) + (a.Own ? Part.Add(tq, "size", a.BudgetLevel * 1.5, LevelName(a.BudgetLevel)) + Part.Add(tq, "base", -1.5) + Cinema.ExtraQ(a, tq) : 0) + Part.Add(tq, "shoot", a.QAdj);
            if (a.Own && a.Genre >= 0 && q > 64) q += Part.Add(tq, "cap", (64 - q) * QBrake);   // von gut zu herausragend ist es ein weiter Weg
            q += Part.Add(tq, "form", noiseQ * e.Sd);
            e.Mism = ToneMismatch(a, ip, out _);
            if (e.Mism) q += Part.Add(tq, "tone", -3, Loc.T("passt nicht zur Altersfreigabe des Spiels", "doesn't fit the game's age rating"));
            if (tone == 2 && ip && ip.usk >= 4) q += Part.Add(tq, "tone", 2, Loc.T("hart, passt zum Spiel", "mature, fits the game"));
            if (a.Season > 1 && a.Quality >= 0) q += Part.Add(tq, "season", (a.Quality - 60) * 0.3);
            e.Q = G.Clamp(q, 5, 98);
            Part.Add(tq, "limit", e.Q - q);

            // --- Publikum
            var w = Film.Faithful(a); var st = Film.Tal(a.Star);
            double aud = Part.Add(ta, "crit", e.Q) + Part.Add(ta, "fid", fid == 0 ? -6 : fid == 2 ? 8 : 0, fidWhy) + (a.Original ? 0 : Part.Add(ta, "fanlove", ((w?.FanLove ?? 50) - 50) * 0.1, w == null ? null : Loc.T($"{w.Name}: Vorlagentreue {w.FanLove:0}", $"{w.Name}: respect for source {w.FanLove:0}")))
                       + Part.Add(ta, "fame", ((st?.Fame ?? 40) - 50) * 0.05, st == null ? Loc.T("kein bekannter Name", "no known name") : Loc.T($"{st.Name}: bekannt {st.Fame:0}", $"{st.Name}: fame {st.Fame:0}")) + Part.Add(ta, "tone", e.Mism ? -8 : 0, !e.Mism ? null : Loc.T("passt nicht zur Altersfreigabe des Spiels", "doesn't fit the game's age rating"))
                       + (a.Own ? Cinema.ExtraA(a, ta) : 0) + Part.Add(ta, "shoot", a.AAdj);
            if (a.Own && a.Genre >= 0 && aud > 74) aud += Part.Add(ta, "cap", (74 - aud) * 0.45);
            aud += Part.Add(ta, "form", noiseA * 6);
            e.Aud = G.Clamp(aud, 5, 98);
            Part.Add(ta, "limit", e.Aud - aud);

            // --- Reichweite
            var u = Film.Uni(a.UniverseId);
            e.Mul = Part.Mul(tm, "cast", Film.StarPull(a)) * Part.Mul(tm, "fid", fid == 0 ? 1.1 : fid == 2 ? 0.92 : 1.0, FidelityName(fid))
                       * Part.Mul(tm, "tone", tone == 0 ? (!ip || ip.usk <= 2 ? 1.12 : 0.95) : tone == 2 ? (ip && ip.usk >= 4 ? 0.85 : 0.75) : 1.0, ToneName(tone))
                       * Part.Mul(tm, "uni", Film.UniverseFactor(u), u?.Name) * (a.TieInGameId >= 0 ? 1.05 : 1) * (a.Campaign ? 1.1 : 1) * Part.Mul(tm, "team", a.IpGameId2 >= 0 ? 1.25 : 1) * (1 + a.Hype / 100.0)
                       * (a.Own ? Cinema.ReachMul(a, tm) : 1);
            return e;
        }

        /// <summary>Wer eine eigene Staffel kauft: der stärkste Sender oder Dienst des Jahres.</summary>
        public static Partner SeriesBuyer(int format) => PartnersFor(format).OrderByDescending(x => x.Reach + x.Q).FirstOrDefault();

        /// <summary>Was ein Sender oder Dienst für eine eigene Staffel zahlt.</summary>
        public static double SeriesLicence(Adaptation a, double audience, double reach) => a.Budget * (0.75 + audience / 100.0 * 0.85) * (0.8 + reach * 0.3) * StreamingWar(a.Format);

        /// <summary>Voraussichtliches Einspielergebnis (ohne Konkurrenz am Starttermin).</summary>
        public static double GrossFor(Adaptation a, Eval e, double multiple, int week)
        {
            double size = Cinema.Scope(a), t = size * multiple * (0.7 + e.Sc / 100.0) * (0.8 + e.Reach * 0.2) * e.Mul * ReleaseSeason(week);
            return Cinema.SoftCap(t, size, 1 + Math.Max(0, e.Sc - 60) / 100.0 * 0.8 + (a.Own ? Cinema.TeamBonus(a) * 0.5 : 0));
        }

        static void Premiere(Adaptation a)
        {
            var ip = a.Original ? null : G.Game(a.IpGameId);
            var p = a.Own ? null : PartnerByName(a.Partner);
            a.Ver = 112;
            Film.EnsurePool();
            if (!a.Own) PartnerChoices(a, p);
            if (a.Fidelity < 0) a.Fidelity = 1; if (a.Tone < 0) a.Tone = 1;
            Cinema.Roll(a);
            var ev = Evaluate(a, a.NoiseQ, a.NoiseA);
            double sc = ev.Sc, reach = ev.Reach, mul = ev.Mul, aud = ev.Aud;
            a.Quality = ev.Q;
            if (!a.Original && a.Fidelity == 0 && sc >= 60 && G.Chance(0.35))
            {
                a.Backlash = true; aud -= 14;
                if (ip && !a.Foreign) { try { ip.AddIpPoints(-30); } catch { } }
                News.Add(Loc.T($"Fans gehen auf die Barrikaden: „{a.Title}“ hat mit der Vorlage kaum noch etwas zu tun.", $"Fans revolt: \"{a.Title}\" barely resembles the source material."), News.Own, G.PlayerId, true);
            }
            a.Audience = G.Clamp(aud, 5, 98);
            string res;
            a.Status = 2; a.ReleaseWeek = G.Now; a.RunWeek = 0; a.InRun = true;
            if (IsFilm(a))
            {
                if (a.Own) { OwnCost(a, a.Budget * 0.3, "film.budget"); OwnCost(a, a.Budget * Cinema.MktPct(a.Mkt), "film.marketing"); }
                double comp = Film.CompetitionAt(G.Now, a.Id);
                double score = 0.55 * a.Quality + 0.45 * a.Audience;
                a.Target = GrossFor(a, ev, Film.BoxMultiple(score) * (1 + a.BoxAdj) * (a.Own && a.Genre >= 0 ? G.Clamp(Math.Exp(G.Gauss() * 0.27 - 0.03), 0.45, 1.9) : 1), G.Now);   // Publikumslaune: auch gute Filme können untergehen
                double estOpen = a.Target * Film.LegsFor(a.Audience);
                a.Target *= 1 - 0.35 * comp / (comp + estOpen + 1);
                a.Legs = Film.LegsFor(a.Audience);
                a.Opening = a.Target * a.Legs; a.WeekGross = a.Opening; a.Gross = a.Opening;
                if (a.Own) Cinema.SplitRegions(a);
                FS.Charts.Add(new ChartFilm
                {
                    Title = a.Title, Studio = a.Partner, GameAdapt = !a.Original, Adapted = a.Src != 1, Animated = a.Format == 1, Genre = a.Genre, IpId = a.IpGameId, OwnerId = a.Foreign ? a.OwnerId : G.PlayerId, AdaptId = a.Id,
                    ReleaseWeek = G.Now, Week = 0, Budget = a.Budget, Quality = a.Quality, Opening = a.Opening, WeekGross = a.Opening, Total = a.Opening, Legs = a.Legs,
                    Director = Film.TalName(a.Director), Star = Film.TalName(a.Star), Writer = Film.TalName(a.Writer), Composer = Film.TalName(a.Composer),
                });
                FilmWeekIncome(a, a.WeekGross);
                int rank = Film.Rank(a.Id);
                res = Loc.T($"„{a.Title}“ startet im Kino: Kritik {a.Quality:0} %, Publikum {a.Audience:0} %, Startwoche {G.MoneyShort(a.Opening)}" + (rank > 0 ? $" (Platz {rank} der Kinocharts)." : "."),
                            $"\"{a.Title}\" opens in cinemas: critics {a.Quality:0}%, audience {a.Audience:0}%, opening week {G.MoneyShort(a.Opening)}" + (rank > 0 ? $" (#{rank} at the box office)." : "."));
            }
            else
            {
                if (a.Own) OwnCost(a, a.Budget * 0.3, "film.budget");
                var seller = a.Own ? SeriesBuyer(a.Format) : p;
                var outlet = a.Own ? Cinema.OutletFor(a) : null;
                if (outlet != null) { a.SoldTo = outlet.Name; reach = Math.Max(reach, Cinema.OutletReach(outlet)); seller = null; }
                else if (a.Own) { a.SoldTo = seller?.Name ?? "HBO"; reach = Math.Max(reach, seller?.Reach ?? 0.6); }
                a.Binge = outlet != null ? outlet.Kind == 1 : (seller?.Name ?? a.Partner).Contains("Netflix") || (seller?.Name ?? a.Partner).Contains("Amazon");
                a.Episodes = a.Format == 3 ? UnityEngine.Random.Range(10, 14) : UnityEngine.Random.Range(8, 11);
                a.Target = reach * (0.4 + a.Audience / 60.0) * (0.6 + sc / 100.0) * 1e8 * (G.YearF < 2013 ? 0.4 : 1) * mul;
                a.Legs = a.Binge ? G.Clamp(0.5 - (a.Audience - 50) / 100.0 * 0.4, 0.2, 0.7) : 0;
                if (outlet != null) Cinema.OutletAdd(outlet, a, a.Budget * 1.7);
                else if (a.Own)
                {
                    double lic = SeriesLicence(a, a.Audience, reach);
                    Income(a, lic, "film.license");
                }
                SeriesWeek(a);
                res = Loc.T($"„{a.Title}“ (Staffel {a.Season}) startet bei {(a.Own ? a.SoldTo : a.Partner)}" + (a.Binge ? " (alle Folgen auf einmal)" : $" ({a.Episodes} Folgen, wöchentlich)") + $": Kritik {a.Quality:0} %, Publikum {a.Audience:0} %.",
                            $"\"{a.Title}\" (season {a.Season}) premieres on {(a.Own ? a.SoldTo : a.Partner)}" + (a.Binge ? " (all episodes at once)" : $" ({a.Episodes} episodes, weekly)") + $": critics {a.Quality:0}%, audience {a.Audience:0}%.");
            }
            string verdict = a.Quality >= 85 ? Loc.T(" Ein Triumph – Fans und Kritik feiern die Umsetzung.", " A triumph – fans and critics love it.")
                           : a.Quality >= 65 ? Loc.T(" Gelungen.", " Well done.")
                           : a.Quality >= 45 ? Loc.T(" Durchwachsen.", " Mixed.")
                           : a.Original ? Loc.T(" Ein Reinfall bei der Kritik.", " A critical failure.")
                           : Loc.T(" Ein Flop – der „Fluch der Spieleverfilmungen“ schlägt wieder zu.", " A flop – the \"video game movie curse\" strikes again.");
            if (a.Quality < 50 && a.Audience >= 70) verdict = Loc.T(" Die Kritik verreißt es, das Publikum liebt es.", " Critics pan it, audiences love it.");
            News.Add(res + verdict, News.Own, G.PlayerId, true);
            a.Log.Add(G.MonthYear(G.Now) + ": " + res);

            // --- Wirkung auf Marke, Spiele, Branche
            double f = (a.Audience * 0.6 + a.Quality * 0.4 - 45) / 45.0;
            BoostIp(a, f * Synergy(a), IsFilm(a) ? 20 : 30, IsFilm(a) ? 1 : 0.8);
            if (ip && !a.Foreign) { try { ip.AddIpPoints((float)G.Clamp((a.Quality - 50) * 4 * (IsFilm(a) ? 1 : 0.8), -150, 220)); } catch { } }
            if (a.Quality >= 80) Reputation.Change(1, a.Title);
            if (FS != null && !a.Original) FS.Climate = G.Clamp(FS.Climate + (a.Quality - 50) * 0.06, -20, 20);
            Film.AfterRelease(a);
            Film.StudioReputation(a);
            Film.UniverseRelease(a);
            a.SoundHit = a.SoundHit || a.Audience >= 60 && G.Chance((a.Audience - 50) / 60.0 + Cinema.SoundBonus(a));
            if (a.SoundHit) a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T("Der Soundtrack steigt in die Charts ein", "the soundtrack enters the charts"));
            TieInPremiere(a);
            if (a.Own) Cinema.OnPremiere(a);
        }

        /// <summary>Fallout-Effekt: Serien schieben die Spiele stärker an als Filme, seit 2019 noch mehr; die Begleitkampagne verstärkt.</summary>
        public static double Synergy(Adaptation a) => (IsFilm(a) ? 1.0 : 1.6) * (a.Campaign ? 1.3 : 1) * (G.Year >= 2019 ? 1.2 : 1);

        // ===================================================================== Kinoauswertung
        static void FilmWeekIncome(Adaptation a, double gross)
        {
            if (a.Own)
            {
                double part = a.Rent > 0 ? a.Rent : 0.5;
                Income(a, gross * RentShare(a), "film.boxoffice");
                FS.BoxOfficeTotal += gross * part * (1 - a.CoShare);
            }
            else if (a.Backend > 0) Income(a, gross * a.Backend, "adapt.backend");
        }

        static void RunFilm(Adaptation a)
        {
            a.RunWeek++;
            a.WeekGross = GrossInWeek(a, a.RunWeek);
            a.Gross += a.WeekGross;
            FilmWeekIncome(a, a.WeekGross);
            var c = Film.Mirror(a);
            if (c != null) { c.Week = a.RunWeek; c.WeekGross = a.WeekGross; c.Total = a.Gross; }
            if (RunOver(a, a.RunWeek))
            {
                a.InRun = false;
                if (c != null) c.Done = true;
                if (!a.Own && a.CoFinance > 0)
                {
                    double inc = Math.Max(0, a.Gross * 0.5 - a.Budget) * a.CoFinance + Math.Min(a.Paid, a.Gross * 0.5 * a.CoFinance);
                    Income(a, inc, "adapt.backend");
                }
                bool flop = a.Gross < a.Budget * 1.3;
                if (flop && Math.Max(a.Quality, a.Audience) >= 65 && G.Chance(0.3))
                {
                    a.Cult = true;
                    a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T("Im Kino gefloppt – aber auf dem Weg zum Kultfilm", "flopped in cinemas – but on its way to cult status"));
                }
                a.Window = 0; a.NextWindowWeek = G.Now + WindowGap(0);
                if (a.Own) Cinema.OnRunEnd(a);
                if (c != null) Cinema.Record(c);
                string sum = Loc.T($"„{a.Title}“ verlässt die Kinos: {G.MoneyShort(a.Gross)} eingespielt (Budget {G.MoneyShort(a.Budget)}).", $"\"{a.Title}\" leaves cinemas: {G.MoneyShort(a.Gross)} grossed (budget {G.MoneyShort(a.Budget)}).");
                News.Add(sum, News.Own, G.PlayerId);
                a.Log.Add(G.MonthYear(G.Now) + ": " + sum);
            }
        }

        public static double HomeVideoFactor(int y) => y < 1985 ? 0.3 : y < 1998 ? 0.7 : y < 2009 ? 0.8 : y < 2015 ? 0.45 : y < 2020 ? 0.25 : 0.15;
        public static double PayTvFactor(int y) => y >= 2019 ? 0.2 : y >= 2012 ? 0.12 : 0.1;
        public const double FreeTvFactor = 0.07;
        public static string WindowName(int w) => WindowName(w, G.Year);
        public static string WindowName(int w, int y)
        {
            switch (w)
            {
                case 1: return y < 1998 ? Loc.T("Videokassette", "VHS") : y < 2009 ? "DVD" : y < 2015 ? Loc.T("DVD & Blu-ray", "DVD & Blu-ray") : Loc.T("Digital & Blu-ray", "Digital & Blu-ray");
                case 2: return y >= 2012 ? Loc.T("Streaming", "Streaming") : Loc.T("Pay-TV", "Pay TV");
                case 3: return Loc.T("Free-TV", "Free TV");
                default: return "–";
            }
        }

        // ----- Die Auswertung in Einzelteilen: Buchung und Vorschau (Pending) rechnen mit denselben Formeln
        /// <summary>Dein Anteil an der Kinokasse nach Abzug des Rechteinhabers.</summary>
        static double RentShare(Adaptation a) => (a.Rent > 0 ? a.Rent : 0.5) - (a.Foreign ? 0.03 : a.Royalty);
        /// <summary>Was aus den Kinos bisher bei dir angekommen ist.</summary>
        public static double BoxShare(Adaptation a) => a.Gross * RentShare(a) * (1 - a.CoShare);
        static double GrossInWeek(Adaptation a, int week) => a.Opening * Math.Pow(1 - a.Legs, week);
        static bool RunOver(Adaptation a, int week) => GrossInWeek(a, week) < a.Opening * 0.02 || week >= 20;
        /// <summary>Wochen bis zum nächsten Fenster: Kino → Heimkino → Pay-TV/Streaming → Free-TV.</summary>
        static int WindowGap(int w) => w == 0 ? 12 : w == 1 ? 36 : 60;
        static double WindowSales(Adaptation a, int w, double gross, int y) => w == 1 ? gross * HomeVideoFactor(y) * (a.Cult ? 2.5 : 1) : w == 2 ? gross * PayTvFactor(y) : gross * FreeTvFactor;
        static double WindowMine(Adaptation a, int w, double sales, int y)
        {
            if (!a.Own) return sales * a.Backend + sales * 0.5 * a.CoFinance;
            double m = sales * AncShareIn(y) * (a.Foreign ? 0.97 : 1 - a.Royalty);
            return w == 2 && Cinema.OutletFor(a) != null ? m * 0.25 : m;      // läuft im eigenen Kanal statt bei anderen: weniger Geld sofort, dafür Zuschauer
        }

        /// <summary>Eine Einnahme, die noch kommt. Key: cinema, extra, w1–w3, rerun.</summary>
        public class Due { public string Key; public int Week; public double Mine, Sales; }

        /// <summary>
        /// Was ein erschienener eigener Film noch einbringt (seit 1.19.2), nach Terminen sortiert: Rest der Kinolaufzeit, Merch und
        /// Soundtrack, Heimkino, Pay-TV, Free-TV. Die Filmbibliothek danach steht extra (<see cref="Cinema.LibLater"/>).
        /// </summary>
        public static List<Due> Pending(Adaptation a)
        {
            var l = new List<Due>();
            if (a == null || !a.Own || a.Status != 2 || a.Ver < 112) return l;
            double part = 1 - a.CoShare, gross = a.Gross, extra = 0;
            for (int s = Math.Max(0, G.Now - a.ReleaseWeek + 1); s < ExtraWeeks; s++) { ExtrasAt(a, s, out double m, out double so); extra += m + so; }
            if (!IsFilm(a))
            {
                if (a.InRun) l.Add(new Due { Key = "rerun", Week = a.ReleaseWeek + (a.Binge ? 10 : Math.Max(1, a.Episodes - 1)), Mine = SeriesRerun(a) * part });
                if (extra >= 1000) l.Add(new Due { Key = "extra", Week = a.ReleaseWeek + ExtraWeeks, Mine = extra });
                return l.OrderBy(d => d.Week).ToList();
            }
            int next = a.NextWindowWeek, w = a.Window + 1;
            if (a.InRun)
            {
                int k = a.RunWeek; double rest = 0;
                do { k++; rest += GrossInWeek(a, k); } while (!RunOver(a, k));
                gross += rest; int end = a.ReleaseWeek + k;
                l.Add(new Due { Key = "cinema", Week = end, Mine = rest * RentShare(a) * part, Sales = rest });
                next = end + WindowGap(0); w = 1;
            }
            if (extra >= 1000) l.Add(new Due { Key = "extra", Week = a.ReleaseWeek + ExtraWeeks, Mine = extra });
            if (next >= 0)
                for (; w <= 3; w++)
                {
                    int week = Math.Max(next, G.Now + 1), y = week / 48; double sales = WindowSales(a, w, gross, y);
                    l.Add(new Due { Key = "w" + w, Week = week, Mine = WindowMine(a, w, sales, y) * part, Sales = sales });
                    next = week + WindowGap(w);
                }
            return l.OrderBy(d => d.Week).ToList();
        }

        /// <summary>Verwertungskette nach dem Kino: Heimkino, Pay-TV/Streaming, Free-TV.</summary>
        static void AncillaryWindows(Adaptation a)
        {
            if (a.InRun || a.Window >= 4 || a.NextWindowWeek < 0 || G.Now < a.NextWindowWeek) return;
            a.Window++;
            double rev = WindowSales(a, a.Window, a.Gross, G.Year), mine = WindowMine(a, a.Window, rev, G.Year);
            if (a.Own && a.Window == 2) { var o = Cinema.OutletFor(a); if (o != null) Cinema.OutletAdd(o, a, rev * 1.4); }
            Income(a, mine, a.Own ? "film.ancillary" : "adapt.backend");
            double got = a.Own ? mine * (1 - a.CoShare) : mine;      // Koproduzenten bekommen ihren Teil
            a.Ancillary += rev; FS.AncillaryTotal += got;
            if (a.Window == 1 && a.Cult)
            {
                var ip = G.Game(a.IpGameId);
                if (ip && !a.Foreign) { try { ip.AddIpPoints(40); } catch { } }
                News.Add(Loc.T($"Kultfilm: „{a.Title}“ wird auf {WindowName(1)} zum Renner, nachdem er im Kino unterging.", $"Cult classic: \"{a.Title}\" becomes a hit on {WindowName(1)} after sinking in cinemas."), News.Own, G.PlayerId, true);
            }
            else if (a.Own && got >= 1) News.Add(Loc.T($"„{a.Title}“: {WindowName(a.Window)} bringt dir {G.MoneyShort(got)}.", $"\"{a.Title}\": {WindowName(a.Window)} earns you {G.MoneyShort(got)}."), News.Own, G.PlayerId);
            a.Log.Add(G.MonthYear(G.Now) + ": " + WindowName(a.Window) + " " + G.MoneyShort(rev) + Loc.T($" (dein Anteil {G.MoneyShort(got)})", $" (your share {G.MoneyShort(got)})"));
            a.NextWindowWeek = a.Window < 3 ? G.Now + WindowGap(a.Window) : -1;
            if (a.Window >= 3) a.Window = 4;
        }

        // ===================================================================== Serien
        /// <summary>Abrufstunden einer Woche ohne die kleine Wochenschwankung.</summary>
        static double ViewsPlan(Adaptation a, int week)
        {
            if (a.Binge) return a.Target * a.Legs * Math.Pow(1 - a.Legs, week);
            double trend = 1 + (a.Audience - 60) / 200.0 * week / Math.Max(1, a.Episodes);
            return a.Target / Math.Max(1, a.Episodes) * trend * (week == a.Episodes - 1 ? 1.2 : 1);
        }

        /// <summary>Einspiel (Film) oder Abrufstunden (Serie) je Woche seit dem Start, älteste zuerst. Wochen vor 1.19.3 kommen bei Serien aus der Formel.</summary>
        public static List<double> WeekHistory(Adaptation a)
        {
            var l = new List<double>(); int n = a.RunWeek + 1, miss = n - a.Views.Count;
            for (int w = 0; w < n; w++) l.Add(IsFilm(a) ? GrossInWeek(a, w) : w < miss ? ViewsPlan(a, w) : a.Views[w - miss]);
            return l;
        }

        static void SeriesWeek(Adaptation a)
        {
            double v = ViewsPlan(a, a.RunWeek) * (a.Binge ? 1 : G.Rand(0.95, 1.05));
            a.Views.Add(v);
            a.WeekViews = v; a.Viewers += v; a.PeakViews = Math.Max(a.PeakViews, v);
            bool end = a.Binge ? (a.RunWeek >= 10 || v < a.Target * 0.01) : a.RunWeek >= a.Episodes - 1;
            if (end) SeasonEnd(a);
        }

        static void SeasonEnd(Adaptation a)
        {
            a.InRun = false;
            if (!a.Own)
            {
                if (a.Quality >= 75) Income(a, a.Fee * 0.5, "adapt.backend");
                if (a.CoFinance > 0) Income(a, a.Budget * Math.Pow(a.Audience / 60.0, 1.5) * 1.1 * a.CoFinance, "adapt.backend");
            }
            else
            {
                // Zweitverwertung eigener Serien (Ausland, Free-TV, Box-Sets)
                Income(a, SeriesRerun(a), "film.ancillary");
            }
            a.Cliff = G.Chance(0.4);
            string sum = Loc.T($"„{a.Title}“ Staffel {a.Season} ist durch: {G.Num(a.Viewers)} Abrufstunden" + (a.Cliff ? ", Ende mit Cliffhanger." : "."), $"\"{a.Title}\" season {a.Season} is over: {G.Num(a.Viewers)} hours viewed" + (a.Cliff ? ", ending on a cliffhanger." : "."));
            a.Log.Add(G.MonthYear(G.Now) + ": " + sum);
            double chance = G.Clamp((a.Quality * 0.5 + a.Audience * 0.5 - 45) / 45.0, 0, 0.95);
            if (a.Binge && a.Season >= 2) chance *= 0.7;              // Streamer setzen gern früh ab
            if (G.Year >= 2023) chance *= 0.85;
            if (a.Own)
            {
                var d = Decisions.Push("film_season", Loc.T("Weitere Staffel: ", "Another season: ") + a.Title,
                    sum + Loc.T($" Soll {Film.StudioName} Staffel {a.Season + 1} produzieren? Budget etwa {G.MoneyShort(a.Budget * 1.12)}, davon 30 % plus Gagen jetzt.", $" Should {Film.StudioName} produce season {a.Season + 1}? Budget about {G.MoneyShort(a.Budget * 1.12)}, 30% plus fees now."),
                    Loc.T("Staffel produzieren", "Produce the season"), Loc.T("Serie beenden", "End the series"));
                if (d != null) { d.A = a.Id; d.ExpireWeek = G.Now + 8; }
            }
            else if (a.Quality >= 55 && G.Chance(chance)) RenewalOffer(a);
            else EndSeries(a);
            SpinOffOffer(a);
        }

        static void RenewalOffer(Adaptation a)
        {
            var n = new Adaptation
            {
                Id = M.NextId++, Ver = 112, IpGameId = a.IpGameId, IpName = a.IpName, Partner = a.Partner, Format = a.Format, Control = a.Control, CoFinance = a.CoFinance,
                Fee = a.Fee * (a.Quality >= 75 ? 1.3 : 1.1), Backend = a.Backend, Budget = a.Budget * 1.15, Season = a.Season + 1, Title = a.Title, Quality = a.Quality, Status = 0, PitchWeek = G.Now, FromOffer = true,
                Director = a.Director, Writer = a.Writer, Star = a.Star, Fidelity = a.Fidelity, Tone = a.Tone, Hype = a.Cliff ? 15 : 5,
            };
            foreach (var id in new[] { n.Director, n.Writer, n.Star }) { var t = Film.Tal(id); if (t != null && !Film.Free(t)) { if (id == n.Director) n.Director = -1; else if (id == n.Writer) n.Writer = -1; else n.Star = -1; } }
            M.Adaptations.Add(n);
            var d = Decisions.Push("adapt_offer", Loc.T("Verlängerung: ", "Renewal: ") + a.Title, Loc.T($"{a.Partner} möchte eine Staffel {n.Season} von „{a.Title}“. ", $"{a.Partner} wants season {n.Season} of \"{a.Title}\". ") + OfferText(n, true),
                Loc.T("Unterschreiben", "Sign"), Loc.T("Höhere Gebühr verlangen (+30 %, Risiko)", "Ask for a higher fee (+30%, risky)"), Loc.T("Ablehnen", "Decline"));
            if (d != null) { d.A = n.Id; d.ExpireWeek = G.Now + 8; }
        }

        static void EndSeries(Adaptation a)
        {
            a.Cancelled = true;
            if (!a.Cliff) return;
            var ip = G.Game(a.IpGameId);
            if (ip && !a.Foreign) { try { ip.AddIpPoints(-20); } catch { } }
            News.Add(Loc.T($"Fans sind wütend: „{a.Title}“ endet nach Staffel {a.Season} mit einem offenen Cliffhanger.", $"Fans are furious: \"{a.Title}\" ends after season {a.Season} on an unresolved cliffhanger."), News.Own, G.PlayerId, true);
        }

        static readonly string[][] SpinSuffix = { new[] { "Die Anfänge", "Origins" }, new[] { "Legenden", "Legends" }, new[] { "Chroniken", "Chronicles" }, new[] { "Die Abenteuer", "Adventures" } };

        /// <summary>Spin-off: Nach einer starken Staffel will der Partner einen Ableger (Anime oder Realserie).</summary>
        static void SpinOffOffer(Adaptation a)
        {
            if (a.Quality < 75 || a.Season < 2 || a.ParentId >= 0 || All.Any(x => x.ParentId == a.Id) || !G.Chance(0.4)) return;
            int format = a.Format == 2 ? 3 : 2;
            if (G.Year < FormatFrom[format]) return;
            var sx = SpinSuffix[UnityEngine.Random.Range(0, SpinSuffix.Length)];
            string title = a.IpName + ": " + (Loc.De ? sx[0] : sx[1]);
            if (a.Own)
            {
                News.Add(Loc.T($"Fans wünschen sich einen Ableger von „{a.Title}“ – starte ihn als Eigenproduktion ({FormatName(format)}).", $"Fans want a spin-off of \"{a.Title}\" – start it as an own production ({FormatName(format)})."), News.Own, G.PlayerId, true);
                return;
            }
            var parts = PartnersFor(format).ToList();
            var p = parts.FirstOrDefault(x => x.Name == a.Partner) ?? (parts.Count > 0 ? parts[UnityEngine.Random.Range(0, parts.Count)] : null);
            if (p == null) return;
            double sc = IpScore(G.Game(a.IpGameId));
            var n = new Adaptation
            {
                Id = M.NextId++, Ver = 112, IpGameId = a.IpGameId, IpName = a.IpName, Partner = p.Name, Format = format, Control = Math.Min(a.Control, 2),
                Fee = FeeFor(format, sc, a.Control) * 0.9, Backend = BackendFor(format, a.Control), Budget = BudgetFor(format, sc, p) * 0.85, Title = title, Status = 0, PitchWeek = G.Now, FromOffer = true, ParentId = a.Id, Hype = 10,
                Fidelity = a.Fidelity, Tone = a.Tone,
            };
            M.Adaptations.Add(n);
            var d = Decisions.Push("adapt_offer", Loc.T("Spin-off: ", "Spin-off: ") + title, Loc.T($"Nach dem Erfolg von „{a.Title}“ möchte {p.Name} einen Ableger: „{title}“. ", $"After the success of \"{a.Title}\", {p.Name} wants a spin-off: \"{title}\". ") + OfferText(n, true),
                Loc.T("Unterschreiben", "Sign"), Loc.T("Höhere Gebühr verlangen (+30 %, Risiko)", "Ask for a higher fee (+30%, risky)"), Loc.T("Ablehnen", "Decline"));
            if (d != null) { d.A = n.Id; d.ExpireWeek = G.Now + 8; }
        }

        // ===================================================================== Merch, Soundtrack, Spiel zum Film
        static double MerchScale(Adaptation a) => IsFilm(a) ? Math.Max(a.Target, a.Gross) * 0.02 : Math.Max(a.Target, a.Viewers) * 0.04 * CpiIdx;

        const int ExtraWeeks = 30;
        static double SeriesRerun(Adaptation a) => a.Budget * 0.15 * (0.5 + a.Audience / 100.0);
        /// <summary>Dein Anteil an Merch und Soundtrack in der angegebenen Woche nach dem Start.</summary>
        static void ExtrasAt(Adaptation a, int since, out double merch, out double sound)
        {
            merch = sound = 0;
            if (since < 0 || since >= ExtraWeeks) return;
            double qf = G.Clamp((a.Audience - 40) / 40.0, 0, 1.5);
            double tf = a.Tone == 0 ? 1.5 : a.Tone == 2 ? 0.6 : 1.0;
            if (!a.Foreign && qf > 0) merch = Math.Max(0, MerchScale(a) * qf * tf / 30.0 * (a.Own ? Cinema.MerchFactor(a) : 1));
            if (since >= 20) return;
            double share = a.Own ? 1 : a.Control >= 1 ? 0.5 : 0.25;
            sound = Math.Max(0, MerchScale(a) * (a.SoundHit ? 0.5 : 0.15) / 20.0 * share * (1 + Cinema.SoundBonus(a) * 2) * (a.Own ? 1 - a.CoShare : 1));
        }

        static void Extras(Adaptation a)
        {
            ExtrasAt(a, G.Now - a.ReleaseWeek, out double m, out double s);
            if (m > 0) { G.EarnGame(m, 11, "adapt.merch"); a.Merch += m; a.Income += m; FS.MerchTotal += m; if (a.Own) FS.YearIncome += m; else { M.AdaptIncomeYear += m; M.AdaptIncomeTotal += m; } }
            if (s > 0) { G.Earn(s, Book.IpIncome, "adapt.soundtrack"); a.Soundtrack += s; a.Income += s; FS.SoundtrackTotal += s; if (a.Own) FS.YearIncome += s; else { M.AdaptIncomeYear += s; M.AdaptIncomeTotal += s; } }
        }

        static void TieInPremiere(Adaptation a)
        {
            var g = a.TieInGameId >= 0 ? G.Game(a.TieInGameId) : null;
            if (!g) return;
            if (g.inDevelopment) { g.AddHype(25); if (g.hype > 100) g.hype = 100; }
        }

        /// <summary>Erscheint das Spiel zum Film höchstens acht Wochen vor oder nach dem Start, profitiert es kräftig.</summary>
        static void TieInCheck(Adaptation a)
        {
            if (a.TieInGameId < 0 || a.TieInDone || a.Status != 2) return;
            var g = G.Game(a.TieInGameId);
            if (!g) { a.TieInDone = true; return; }
            if (g.inDevelopment) { if (G.Now - a.ReleaseWeek > 8) { a.TieInDone = true; a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T("Spiel zum Film kam zu spät", "tie-in game came too late")); } return; }
            int rel = S.Tracks.TryGetValue(g.myID, out var tr) && tr.ReleaseWeek >= 0 ? tr.ReleaseWeek : G.Now;
            a.TieInDone = true;
            if (Math.Abs(rel - a.ReleaseWeek) <= 8)
            {
                double f = G.Clamp(1.15 + (a.Audience - 50) / 100.0, 1.05, 1.6);
                SetIpBoost(g.mainIP >= 0 ? g.mainIP : g.myID, (f - 1) / 0.25, 12);
                News.Add(Loc.T($"Spiel zum Film: „{g.GetNameSimple()}“ profitiert vom Start von „{a.Title}“ (etwa +{(f - 1) * 100:0} % Verkäufe für zwölf Wochen).", $"Tie-in game: \"{g.GetNameSimple()}\" rides on \"{a.Title}\" (about +{(f - 1) * 100:0}% sales for twelve weeks)."), News.Own, G.PlayerId, true);
            }
            else a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T("Spiel zum Film erschien zu weit entfernt vom Start", "tie-in game released too far from the premiere"));
        }

        // ===================================================================== Wirkung auf die Marke
        /// <summary>Nachfrage, Katalog und Hype aller Spiele der Marke anschieben (negativ bei Flops).</summary>
        static void BoostIp(Adaptation a, double f, int weeks, double hypeScale)
        {
            foreach (int id in new[] { a.IpGameId, a.IpGameId2 })
            {
                var ip = id >= 0 ? G.Game(id) : null; if (!ip) continue;
                foreach (var g in IpGames(ip).Concat(G.AllGames.Where(x => x && x.mainIP == ip.myID && x.inDevelopment)).Distinct().ToList())
                {
                    if (g.inDevelopment) { g.AddHype((float)G.Clamp(f * 20 * hypeScale, -10, 30)); if (g.hype > 100) g.hype = 100; if (g.hype < 0) g.hype = 0; continue; }
                    if (S.Catalog.TryGetValue(g.myID, out var e) && !g.isOnMarket && f > 0)
                    {
                        e.BoostUntil = Math.Max(e.BoostUntil, G.Now + weeks);
                        e.BoostFactor = Math.Max(e.BoostFactor > 1 && e.BoostUntil > G.Now ? e.BoostFactor : 1, 1 + f * 1.4);
                    }
                }
                SetIpBoost(ip.myID, f, weeks);
            }
        }

        public static void SetIpBoost(int ipId, double f, int weeks)
        {
            if (M == null) return;
            double nf = G.Clamp(1 + f * 0.25, 0.85, 1.9);
            if (M.IpBoostUntil.TryGetValue(ipId, out int until) && until >= G.Now && M.IpBoostF.TryGetValue(ipId, out double old) && old > nf && nf >= 1) nf = old;
            M.IpBoostUntil[ipId] = Math.Max(G.Now + weeks, until); M.IpBoostF[ipId] = nf;
        }

        public static double CurrentBoost(int ipId) => M != null && M.IpBoostUntil.TryGetValue(ipId, out int u) && u >= G.Now && M.IpBoostF.TryGetValue(ipId, out double f) ? f : 1;

        public static void ContributeDemand()
        {
            if (!On) return;
            foreach (var kv in M.IpBoostUntil.ToList())
            {
                if (kv.Value < G.Now) { M.IpBoostUntil.Remove(kv.Key); M.IpBoostF.Remove(kv.Key); continue; }
                if (!M.IpBoostF.TryGetValue(kv.Key, out double f)) continue;
                foreach (var g in G.AllGames.Where(x => x && x.mainIP == kv.Key && x.isOnMarket))
                    Macro.Mul(g.myID, f, Loc.T("Verfilmung", "Adaptation"));
            }
        }

        // ===================================================================== Angebote
        static double BidChance() => G.Year >= 2019 ? 0.6 : G.Year >= 2015 ? 0.35 : 0.15;

        static Adaptation MakeOffer(gameScript ip, Partner p, int format, double feeMul)
        {
            double sc = IpScore(ip);
            int control = UnityEngine.Random.Range(0, 3);
            var a = new Adaptation
            {
                Id = M.NextId++, Ver = 112, IpGameId = ip.myID, IpName = ip.GetIpName(), Partner = p.Name, Format = format, Control = control,
                Fee = FeeFor(format, sc, control) * feeMul, Backend = BackendFor(format, control), Budget = BudgetFor(format, sc, p), PitchWeek = G.Now, FromOffer = true, Fidelity = -1, Tone = -1,
            };
            a.Title = ip.GetIpName() + (format <= 1 ? "" : Loc.T(" – Die Serie", ": The Series"));
            M.Adaptations.Add(a);
            return a;
        }

        static void Offers()
        {
            if (S.Decisions.Any(d => d.Type == "adapt_offer" || d.Type == "adapt_bids")) return;
            foreach (var ip in MyIps().OrderByDescending(IpScore).Take(10).ToList())
            {
                double sc = IpScore(ip);
                if (sc < 45 || M.Adaptations.Any(a => a.IpGameId == ip.myID && a.Status <= 1)) continue;
                if (!G.Chance(0.025 * Math.Pow(sc / 60.0, 2) * (1 + (FS?.Climate ?? 0) / 40.0))) continue;
                int format = Enumerable.Range(0, 4).Where(f => G.Year >= FormatFrom[f] && PartnersFor(f).Any()).OrderBy(_ => UnityEngine.Random.value).FirstOrDefault();
                var parts = PartnersFor(format).OrderBy(_ => UnityEngine.Random.value).ToList();
                if (parts.Count == 0) continue;
                if (sc >= 58 && parts.Count >= 2 && G.Chance(BidChance()))
                {
                    var bids = parts.Take(Math.Min(3, parts.Count)).Select(p => MakeOffer(ip, p, format, G.Rand(1.0, 1.35))).ToList();
                    var opts = bids.Select(b => b.Partner + ": " + Terms(b)).ToList();
                    opts.Add(Loc.T("Alle ablehnen", "Decline all"));
                    var d = Decisions.Push("adapt_bids", Loc.T("Bieterkampf: ", "Bidding war: ") + FormatName(format) + " – " + ip.GetIpName(),
                        Loc.T($"Gleich {bids.Count} Partner wollen „{ip.GetIpName()}“ als {FormatName(format)}. Mehr Mitsprache heißt meist weniger Geld – aber mehr Einfluss auf Team, Werktreue und Ton.",
                              $"{bids.Count} partners want \"{ip.GetIpName()}\" as a {FormatName(format)}. More say usually means less money – but more influence on team, faithfulness and tone."),
                        opts.ToArray());
                    if (d != null) { d.A = bids[0].Id; d.B = bids.Count > 1 ? bids[1].Id : -1; d.C = bids.Count > 2 ? bids[2].Id : -1; d.ExpireWeek = G.Now + 8; }
                    break;
                }
                var a = MakeOffer(ip, parts[0], format, G.Rand(0.9, 1.2));
                var d2 = Decisions.Push("adapt_offer", Loc.T("Angebot: ", "Offer: ") + FormatName(format) + " – " + a.IpName, OfferText(a, false),
                    Loc.T("Unterschreiben", "Sign"), Loc.T("Höhere Gebühr verlangen (+30 %, Risiko)", "Ask for a higher fee (+30%, risky)"), Loc.T("Ablehnen", "Decline"));
                if (d2 != null) { d2.A = a.Id; d2.ExpireWeek = G.Now + 8; }
                break;
            }
        }

        // ===================================================================== Takt
        public static void RegisterHandlers()
        {
            Decisions.Register("adapt_offer", OnOffer);
            Decisions.Register("adapt_bids", OnBids);
            Decisions.Register("film_season", OnSeason);
            Film.RegisterHandlers();
        }

        public static void Weekly()
        {
            if (!On) return;
            foreach (var a in M.Adaptations.ToList())
            {
                if (a.Status == 0 && !a.FromOffer && !a.Answered && G.Now - a.PitchWeek >= 6) Answer(a);
                else if (a.Status == 0 && (a.FromOffer || a.Answered) && G.Now - a.PitchWeek > 16 && !S.Decisions.Any(d => (d.Type == "adapt_offer" || d.Type == "adapt_bids") && (d.A == a.Id || d.B == a.Id || d.C == a.Id))) a.Status = 3;
                else if (a.Status == 1) Produce(a);
                else if (a.Status == 2 && a.Ver >= 112 && a.ReleaseWeek < G.Now)
                {
                    if (a.InRun) { if (IsFilm(a)) RunFilm(a); else { a.RunWeek++; SeriesWeek(a); } }
                    else if (IsFilm(a)) AncillaryWindows(a);
                    Extras(a);
                    TieInCheck(a);
                }
            }
            Film.Weekly();
        }

        public static void Monthly() { if (On) { Offers(); Film.Monthly(); } }
        public static void YearStart() { if (M != null) M.AdaptIncomeYear = 0; Film.YearStart(); }

        // ===================================================================== Hinweise
        public static IEnumerable<Reports.Alert> Alerts() => Film.Alerts().Concat(Cinema.Alerts());
    }
}
