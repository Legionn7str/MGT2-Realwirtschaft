using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Verfilmungen und Serien deiner Spielmarken (seit 1.7). Du schlägst eine Marke Filmstudios und Streamingdiensten vor
    /// (Universal, Warner, Sony, Netflix, HBO, Amazon, Disney+ …) oder bekommst Angebote. Lizenzgebühr, Umsatzbeteiligung,
    /// Mitsprache und Mitfinanzierung bestimmen Einnahmen und Risiko. Ein Hit stärkt die Marke, belebt Verkäufe und Katalog;
    /// ein Flop schadet ihr. Früher waren Spieleverfilmungen meist Flops, ab etwa 2019 werden sie besser.
    /// </summary>
    public static class Adaptations
    {
        static ModState S => State.S;
        public static MediaState M => State.S?.X?.Media;
        public static bool On => Cfg.Adaptations.Value && M != null && G.Year >= 1982;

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

        static bool KindFits(Partner p, int format) => format == 0 ? p.Kind == 0 : format == 1 ? p.Kind == 1 || p.Name == "Walt Disney Pictures" || p.Name == "Sony Pictures" : format == 2 ? p.Kind == 2 : p.Kind == 3 || p.Name == "Netflix";
        public static IEnumerable<Partner> PartnersFor(int format) => Partners.Where(p => G.Year >= p.From && G.Year <= p.To && KindFits(p, format));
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

        static double EraQuality()
        {
            double y = G.YearF;
            return y < 1995 ? 30 : y < 2005 ? 37 : y < 2016 ? 44 : y < 2021 ? 54 : 62;
        }

        static double CpiIdx => Econ.Cpi() / Econ.Cpi(2020);

        public static double BaseFee(int format, double ipScore)
        {
            double b = new[] { 3e6, 2e6, 1.5e6, 0.6e6 }[format];
            return b * Math.Pow(Math.Max(5, ipScore) / 60.0, 1.5) * CpiIdx;
        }

        public static double FeeFor(int format, double ipScore, int control) => BaseFee(format, ipScore) * (1 - 0.15 * control);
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
            double c = 0.5 + (sc - need) / 40.0 - control * 0.08 + Departments.Mkt * 0.02;
            if (M.Adaptations.Any(a => a.IpGameId == ip.myID && a.Status == 2 && a.Quality >= 70)) c += 0.15;      // frühere Hits
            return G.Clamp(c, 0.03, 0.95);
        }

        public static string Pitch(gameScript ip, Partner p, int format, int control, double coFinance)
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
                Id = M.NextId++, IpGameId = ip.myID, IpName = ip.GetIpName(), Partner = p.Name, Format = format, Control = control, CoFinance = G.Clamp(coFinance, 0, 0.5),
                Fee = FeeFor(format, sc, control), Backend = BackendFor(format, control), Budget = BudgetFor(format, sc, p), PitchWeek = G.Now, Status = 0,
            };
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

        static string OfferText(Adaptation a, bool pitched)
        {
            string intro = pitched ? Loc.T($"{a.Partner} will deine Marke „{a.IpName}“ als {FormatName(a.Format)} umsetzen.", $"{a.Partner} wants to adapt your brand \"{a.IpName}\" as a {FormatName(a.Format)}.")
                                   : Loc.T($"{a.Partner} bietet an, „{a.IpName}“ als {FormatName(a.Format)} umzusetzen.", $"{a.Partner} offers to adapt \"{a.IpName}\" as a {FormatName(a.Format)}.");
            string back = a.Backend > 0 ? Loc.T($", dazu {G.Pct(a.Backend, 0)} vom Einspielergebnis", $", plus {G.Pct(a.Backend, 0)} of the gross") : Loc.T(", bei Erfolg ein Bonus je Staffel", ", plus a bonus per season if successful");
            string co = a.CoFinance > 0 ? Loc.T($" Du finanzierst {G.Pct(a.CoFinance, 0)} des Budgets ({G.MoneyShort(a.Budget * a.CoFinance)}) und bekommst den gleichen Anteil am Gewinn.", $" You fund {G.Pct(a.CoFinance, 0)} of the budget ({G.MoneyShort(a.Budget * a.CoFinance)}) and get the same share of profits.") : "";
            return intro + Loc.T($" Lizenzgebühr {G.MoneyShort(a.Fee)}{back}. Budget etwa {G.MoneyShort(a.Budget)}, deine Rolle: {ControlName(a.Control)}.", $" Licence fee {G.MoneyShort(a.Fee)}{back}. Budget about {G.MoneyShort(a.Budget)}, your role: {ControlName(a.Control)}.") + co;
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

        static void Sign(Adaptation a)
        {
            double co = a.Budget * a.CoFinance;
            if (co > 0 && !G.CanPay(co * 0.5)) { a.CoFinance = 0; co = 0; }
            a.Status = 1; a.StartWeek = G.Now;
            int weeks = a.Format == 0 ? UnityEngine.Random.Range(120, 200) : a.Format == 1 ? UnityEngine.Random.Range(130, 190) : a.Format == 2 ? UnityEngine.Random.Range(80, 130) : UnityEngine.Random.Range(60, 100);
            a.ReleaseWeek = G.Now + weeks;
            G.Earn(a.Fee, Book.IpIncome, "adapt.fee");
            M.AdaptIncomeYear += a.Fee; M.AdaptIncomeTotal += a.Fee; a.Income += a.Fee;
            if (co > 0) { G.Pay(co * 0.5, Book.MiscExpense, "adapt.cofinance"); a.Paid += co * 0.5; M.AdaptCostTotal += co * 0.5; }
            a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Vertrag unterschrieben, Start geplant {G.MonthYear(a.ReleaseWeek)}", $"contract signed, release planned {G.MonthYear(a.ReleaseWeek)}"));
            News.Add(Loc.T($"{a.Partner} verfilmt „{a.IpName}“ ({FormatName(a.Format)}). Start geplant für {G.MonthYear(a.ReleaseWeek)}.", $"{a.Partner} adapts \"{a.IpName}\" ({FormatName(a.Format)}). Planned release {G.MonthYear(a.ReleaseWeek)}."), News.Own, G.PlayerId, true);
            BoostIp(a, 0.25, 8, 3);
        }

        // ===================================================================== Ablauf
        static void Produce(Adaptation a)
        {
            if (!a.Halfway && G.Now >= a.StartWeek + (a.ReleaseWeek - a.StartWeek) / 2)
            {
                a.Halfway = true;
                double co = a.Budget * a.CoFinance * 0.5;
                if (co > 0) { if (G.CanPay(co)) { G.Pay(co, Book.MiscExpense, "adapt.cofinance"); a.Paid += co; M.AdaptCostTotal += co; } else { a.CoFinance *= 0.5; } }
                string what = a.Format <= 1 ? Loc.T("Erster Trailer", "First trailer") : Loc.T("Besetzung bekannt", "Cast announced");
                News.Add(Loc.T($"{what}: „{a.Title}“ von {a.Partner} sorgt für Gesprächsstoff.", $"{what}: \"{a.Title}\" by {a.Partner} gets people talking."), News.Own, G.PlayerId, true);
                BoostIp(a, 0.4, 8, 5);
                if (!a.Delayed && G.Chance(a.Format <= 1 ? 0.22 : 0.12))
                {
                    a.Delayed = true;
                    int add = UnityEngine.Random.Range(20, 50);
                    a.ReleaseWeek += add;
                    a.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Verschiebung um {add} Wochen", $"delayed by {add} weeks"));
                    News.Add(Loc.T($"Produktionsprobleme: „{a.Title}“ verschiebt sich auf {G.MonthYear(a.ReleaseWeek)}.", $"Production trouble: \"{a.Title}\" slips to {G.MonthYear(a.ReleaseWeek)}."), News.Own, G.PlayerId);
                }
            }
            if (G.Now >= a.ReleaseWeek) Release(a);
        }

        static void Release(Adaptation a)
        {
            var ip = G.Game(a.IpGameId);
            var p = PartnerByName(a.Partner);
            double sc = ip ? IpScore(ip) : 40;
            double ctrl = new[] { 0.0, 3, 6, 8 }[G.Clamp(a.Control, 0, 3)];
            double sd = a.Control == 3 ? 16 : 13;
            double q = EraQuality() + (p != null ? p.Q : 0.5) * 18 - 9 + (sc - 50) * 0.2 + ctrl + (a.CoFinance > 0 ? 2 : 0) + G.Gauss() * sd;
            if (a.Season > 1) q += (a.Quality - 60) * 0.3;
            a.Quality = G.Clamp(q, 5, 98);
            a.Status = 2;
            double income = 0;
            string res;
            if (a.Format <= 1)
            {
                double m = a.Quality < 35 ? G.Rand(0.4, 1.0) : a.Quality < 55 ? G.Rand(1.0, 2.2) : a.Quality < 75 ? G.Rand(2.0, 3.8) : a.Quality < 90 ? G.Rand(3.5, 6) : G.Rand(5, 9);
                a.Gross = a.Budget * m * (0.7 + sc / 100.0) * (p != null ? 0.8 + p.Reach * 0.2 : 1);
                income = a.Gross * a.Backend;
                if (a.CoFinance > 0) income += Math.Max(0, a.Gross * 0.5 - a.Budget) * a.CoFinance + Math.Min(a.Paid, a.Gross * 0.5 * a.CoFinance);
                res = Loc.T($"„{a.Title}“ läuft im Kino: Kritiken {a.Quality:0} %, Einspielergebnis {G.MoneyShort(a.Gross)} (Budget {G.MoneyShort(a.Budget)}).", $"\"{a.Title}\" hits cinemas: reviews {a.Quality:0}%, box office {G.MoneyShort(a.Gross)} (budget {G.MoneyShort(a.Budget)}).");
            }
            else
            {
                a.Viewers = (p != null ? p.Reach : 0.6) * (0.4 + a.Quality / 60.0) * (0.6 + sc / 100.0) * 1e8 * (G.YearF < 2013 ? 0.4 : 1);
                if (a.Quality >= 75) income = a.Fee * 0.5;
                double value = a.Budget * Math.Pow(a.Quality / 60.0, 1.5) * 1.1;
                if (a.CoFinance > 0) income += value * a.CoFinance;
                res = Loc.T($"„{a.Title}“ (Staffel {a.Season}) startet bei {a.Partner}: Kritiken {a.Quality:0} %, {G.Num(a.Viewers)} Abrufstunden.", $"\"{a.Title}\" (season {a.Season}) premieres on {a.Partner}: reviews {a.Quality:0}%, {G.Num(a.Viewers)} hours viewed.");
            }
            if (income > 0) { G.Earn(income, Book.IpIncome, "adapt.backend"); a.Income += income; M.AdaptIncomeYear += income; M.AdaptIncomeTotal += income; }
            string verdict = a.Quality >= 85 ? Loc.T(" Ein Triumph – Fans und Kritik feiern die Umsetzung.", " A triumph – fans and critics love it.")
                           : a.Quality >= 65 ? Loc.T(" Gelungen.", " Well done.")
                           : a.Quality >= 45 ? Loc.T(" Durchwachsen.", " Mixed.")
                           : Loc.T(" Ein Flop – der „Fluch der Spieleverfilmungen“ schlägt wieder zu.", " A flop – the \"video game movie curse\" strikes again.");
            News.Add(res + verdict, News.Own, G.PlayerId, true);
            a.Log.Add(G.MonthYear(G.Now) + ": " + res);
            double f = (a.Quality - 45) / 45.0;
            BoostIp(a, f, a.Format <= 1 ? 20 : 26, a.Format <= 1 ? 1 : 0.8);
            if (ip) { try { ip.AddIpPoints((float)G.Clamp((a.Quality - 50) * 4 * (a.Format <= 1 ? 1 : 0.8), -150, 220)); } catch { } }
            if (a.Quality >= 80) Reputation.Change(1, a.Title);
            int fans = (int)Math.Max(0, Math.Min(400000, (a.Quality - 40) / 50.0 * (a.Format <= 1 ? a.Gross / 1000.0 : a.Viewers / 400.0)));
            if (fans > 0) { try { G.M.AddFans(fans, ip ? ip.maingenre : -1); } catch { } }
            // Serien: Verlängerung
            if (a.Format >= 2 && a.Quality >= 55 && G.Chance((a.Quality - 45) / 45.0))
            {
                var n = new Adaptation
                {
                    Id = M.NextId++, IpGameId = a.IpGameId, IpName = a.IpName, Partner = a.Partner, Format = a.Format, Control = a.Control, CoFinance = a.CoFinance,
                    Fee = a.Fee * (a.Quality >= 75 ? 1.3 : 1.1), Backend = a.Backend, Budget = a.Budget * 1.15, Season = a.Season + 1, Title = a.Title, Quality = a.Quality, Status = 0, PitchWeek = G.Now, FromOffer = true,
                };
                M.Adaptations.Add(n);
                var d = Decisions.Push("adapt_offer", Loc.T("Verlängerung: ", "Renewal: ") + a.Title, Loc.T($"{a.Partner} möchte eine Staffel {n.Season} von „{a.Title}“. ", $"{a.Partner} wants season {n.Season} of \"{a.Title}\". ") + OfferText(n, true),
                    Loc.T("Unterschreiben", "Sign"), Loc.T("Höhere Gebühr verlangen (+30 %, Risiko)", "Ask for a higher fee (+30%, risky)"), Loc.T("Ablehnen", "Decline"));
                if (d != null) { d.A = n.Id; d.ExpireWeek = G.Now + 8; }
            }
        }

        /// <summary>Nachfrage, Katalog und Hype aller Spiele der Marke anschieben (negativ bei Flops).</summary>
        static void BoostIp(Adaptation a, double f, int weeks, double hypeScale)
        {
            var ip = G.Game(a.IpGameId); if (!ip) return;
            foreach (var g in IpGames(ip).Concat(G.AllGames.Where(x => x && x.mainIP == ip.myID && x.inDevelopment)).Distinct().ToList())
            {
                if (g.inDevelopment) { g.AddHype((float)G.Clamp(f * 20 * hypeScale, -10, 30)); if (g.hype > 100) g.hype = 100; if (g.hype < 0) g.hype = 0; continue; }
                if (S.Catalog.TryGetValue(g.myID, out var e) && !g.isOnMarket && f > 0)
                {
                    e.BoostUntil = Math.Max(e.BoostUntil, G.Now + weeks);
                    e.BoostFactor = Math.Max(e.BoostFactor > 1 && e.BoostUntil > G.Now ? e.BoostFactor : 1, 1 + f * 1.4);
                }
            }
            M.IpBoostUntil[ip.myID] = G.Now + weeks; M.IpBoostF[ip.myID] = G.Clamp(1 + f * 0.25, 0.85, 1.4);
        }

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
        static void Offers()
        {
            if (S.Decisions.Any(d => d.Type == "adapt_offer")) return;
            foreach (var ip in MyIps().OrderByDescending(IpScore).Take(10).ToList())
            {
                double sc = IpScore(ip);
                if (sc < 45 || M.Adaptations.Any(a => a.IpGameId == ip.myID && a.Status <= 1)) continue;
                if (!G.Chance(0.025 * Math.Pow(sc / 60.0, 2))) continue;
                int format = Enumerable.Range(0, 4).Where(f => G.Year >= FormatFrom[f] && PartnersFor(f).Any()).OrderBy(_ => UnityEngine.Random.value).FirstOrDefault();
                var parts = PartnersFor(format).ToList();
                if (parts.Count == 0) continue;
                var p = parts[UnityEngine.Random.Range(0, parts.Count)];
                int control = UnityEngine.Random.Range(0, 2);
                var a = new Adaptation
                {
                    Id = M.NextId++, IpGameId = ip.myID, IpName = ip.GetIpName(), Partner = p.Name, Format = format, Control = control,
                    Fee = FeeFor(format, sc, control) * G.Rand(0.9, 1.2), Backend = BackendFor(format, control), Budget = BudgetFor(format, sc, p), PitchWeek = G.Now, FromOffer = true,
                };
                a.Title = ip.GetIpName() + (format <= 1 ? "" : Loc.T(" – Die Serie", ": The Series"));
                M.Adaptations.Add(a);
                var d = Decisions.Push("adapt_offer", Loc.T("Angebot: ", "Offer: ") + FormatName(format) + " – " + a.IpName, OfferText(a, false),
                    Loc.T("Unterschreiben", "Sign"), Loc.T("Höhere Gebühr verlangen (+30 %, Risiko)", "Ask for a higher fee (+30%, risky)"), Loc.T("Ablehnen", "Decline"));
                if (d != null) { d.A = a.Id; d.ExpireWeek = G.Now + 8; }
                break;
            }
        }

        // ===================================================================== Takt
        public static void RegisterHandlers() { Decisions.Register("adapt_offer", OnOffer); }

        public static void Weekly()
        {
            if (!On) return;
            foreach (var a in M.Adaptations.ToList())
            {
                if (a.Status == 0 && !a.FromOffer && !a.Answered && G.Now - a.PitchWeek >= 6) Answer(a);
                else if (a.Status == 0 && (a.FromOffer || a.Answered) && G.Now - a.PitchWeek > 16 && !S.Decisions.Any(d => d.Type == "adapt_offer" && d.A == a.Id)) a.Status = 3;
                else if (a.Status == 1) Produce(a);
            }
        }

        public static void Monthly() { if (On) Offers(); }
        public static void YearStart() { if (M != null) M.AdaptIncomeYear = 0; }
    }
}
