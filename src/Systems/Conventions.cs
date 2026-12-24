using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Eigene Fan-Convention (seit 1.7, ab 1996 – wie QuakeCon oder BlizzCon). Du wählst Stadt, Halle, Termin und Ticketpreis,
    /// buchst Panels, Konzert, E-Sport-Finale und Cosplay-Wettbewerb und kannst eigene Spiele dort ankündigen.
    /// Ab 2011 gibt es virtuelle Tickets. Erfolg bringt Fans, Hype, Markenstärke, Vertrauen und motivierte Mitarbeiter.
    /// </summary>
    public static class Conventions
    {
        static ModState S => State.S;
        static MediaState M => State.S?.X?.Media;
        public static bool On => Cfg.Conventions.Value && M != null && G.Year >= 1996;
        public static bool VirtualPossible => G.Year >= 2011;

        public class City { public string Name, Country; public double CostF, FansF; }
        public static readonly City[] Cities =
        {
            new City { Name = "Anaheim", Country = "USA", CostF = 1.1, FansF = 1.1 },
            new City { Name = "Dallas", Country = "USA", CostF = 0.85, FansF = 0.9 },
            new City { Name = "Los Angeles", Country = "USA", CostF = 1.25, FansF = 1.15 },
            new City { Name = "Las Vegas", Country = "USA", CostF = 1.0, FansF = 1.0 },
            new City { Name = "Seattle", Country = "USA", CostF = 1.1, FansF = 1.0 },
            new City { Name = "Boston", Country = "USA", CostF = 1.1, FansF = 0.95 },
            new City { Name = "Toronto", Country = "Kanada", CostF = 1.0, FansF = 0.85 },
            new City { Name = "Köln", Country = "Deutschland", CostF = 0.9, FansF = 1.0 },
            new City { Name = "Berlin", Country = "Deutschland", CostF = 0.95, FansF = 0.95 },
            new City { Name = "Leipzig", Country = "Deutschland", CostF = 0.75, FansF = 0.8 },
            new City { Name = "London", Country = "Großbritannien", CostF = 1.35, FansF = 1.05 },
            new City { Name = "Paris", Country = "Frankreich", CostF = 1.2, FansF = 1.0 },
            new City { Name = "Amsterdam", Country = "Niederlande", CostF = 1.05, FansF = 0.85 },
            new City { Name = "Stockholm", Country = "Schweden", CostF = 1.1, FansF = 0.8 },
            new City { Name = "Warschau", Country = "Polen", CostF = 0.7, FansF = 0.85 },
            new City { Name = "Tokio", Country = "Japan", CostF = 1.3, FansF = 1.15 },
            new City { Name = "Seoul", Country = "Südkorea", CostF = 1.0, FansF = 1.05 },
            new City { Name = "Shanghai", Country = "China", CostF = 0.9, FansF = 1.0 },
            new City { Name = "São Paulo", Country = "Brasilien", CostF = 0.75, FansF = 0.9 },
            new City { Name = "Sydney", Country = "Australien", CostF = 1.15, FansF = 0.8 },
        };

        public static readonly int[] Capacity = { 2000, 15000, 40000, 60000 };
        static readonly double[] VenueBase = { 80e3, 600e3, 1.8e6, 3.5e6 };     // Stand 2020
        public static string SizeName(int s)
        {
            switch (s)
            {
                case 0: return Loc.T("Hotel-Ballsaal (2.000)", "Hotel ballroom (2,000)");
                case 1: return Loc.T("Kongresszentrum (15.000)", "Convention centre (15,000)");
                case 2: return Loc.T("Messehalle (40.000)", "Exhibition hall (40,000)");
                default: return Loc.T("Arena und Messegelände (60.000)", "Arena and fairground (60,000)");
            }
        }

        static double Idx => Econ.Cpi() / Econ.Cpi(2020);
        public static string DefaultName() => string.IsNullOrEmpty(M?.ConName) ? G.CompanyName + "Con" : M.ConName;
        public static Convention Planned => M?.Conventions.FirstOrDefault(c => c.Status == 0);
        public static double DefaultTicket() => Math.Round(Econ.RetailPrice(G.YearF) * 1.5);

        public static double VenueCost(int size, int city) => VenueBase[G.Clamp(size, 0, 3)] * Cities[G.Clamp(city, 0, Cities.Length - 1)].CostF * Idx;
        public static double ContentCost(Convention c)
        {
            double v = 0;
            if (c.Panels) v += 50e3;
            if (c.Concert) v += 400e3 * (0.5 + c.Size * 0.25);
            if (c.Esport) v += 250e3 * (0.6 + c.Size * 0.2);
            if (c.Cosplay) v += 60e3;
            if (c.Virtual) v += 100e3;
            return v * Idx;
        }
        public static double TotalCost(Convention c) => c.Cost > 0 ? c.Cost : VenueCost(c.Size, CityIdx(c)) * 1.2 + ContentCost(c);
        static int CityIdx(Convention c) { int i = Array.FindIndex(Cities, x => x.Name == c.City); return i < 0 ? 0 : i; }

        static double ContentF(Convention c) => 1 + (c.Panels ? 0.1 : 0) + (c.Concert ? 0.15 : 0) + (c.Esport ? 0.15 : 0) + (c.Cosplay ? 0.1 : 0) + Math.Min(4, c.Announce.Count) * 0.08;

        static double TopIp()
        {
            try { return Adaptations.MyIps().Select(Adaptations.IpScore).DefaultIfEmpty(0).Max(); } catch { return 0; }
        }

        /// <summary>Wie viele Leute kommen wollen (vor der Kapazitätsgrenze).</summary>
        public static double Desire(Convention c)
        {
            double fans = 0; try { fans = G.Genres.GetAmountFans(); } catch { }
            double ip = TopIp();
            double hype = 0;
            try { hype = c.Announce.Select(G.Game).Where(g => g).Sum(g => (double)g.hype) * 40; } catch { }
            double era = G.Year < 2005 ? 0.5 : G.Year < 2012 ? 0.8 : 1;
            double price = Math.Pow(Math.Max(1, DefaultTicket()) / Math.Max(1, c.TicketPrice), 1.3);
            return (fans * 0.003 + ip * 300 + hype) * (0.6 + S.Rep.Trust / 100.0) * ContentF(c) * (1 + Departments.BrandStrength()) * price * era * Cities[CityIdx(c)].FansF;
        }

        public static void Forecast(Convention c, out double attendance, out double income, out double cost)
        {
            double d = Desire(c);
            attendance = Math.Min(Capacity[G.Clamp(c.Size, 0, 3)], d);
            double virt = c.Virtual && VirtualPossible ? Math.Max(0, d - attendance) * 0.3 + d * 0.15 : 0;
            income = attendance * c.TicketPrice + virt * c.TicketPrice * 0.2 + Merch(attendance) + Sponsors(c);
            cost = TotalCost(c);
        }

        static double Merch(double att) => att * Econ.RetailPrice(G.YearF) * 0.6 * (1 + TopIp() / 200.0);
        static double Sponsors(Convention c) => 20e3 * (1 + c.Size * 2) * (1 + Departments.Mkt * 0.1) * (1 + TopIp() / 100.0) * Idx;

        public static string Plan(int city, int size, int monthsAhead, double ticket, bool virt, bool panels, bool concert, bool esport, bool cosplay, IEnumerable<int> announce, string name)
        {
            if (!On) return Loc.T("Fan-Conventions sind in diesem Spielstand aus oder es ist vor 1996.", "Fan conventions are off in this save or it is before 1996.");
            if (Planned != null) return Loc.T("Es ist schon eine Convention geplant.", "A convention is already planned.");
            monthsAhead = G.Clamp(monthsAhead, 4, 18);
            int week = G.Now + monthsAhead * 4;
            int year = week / 48;
            if (M.Conventions.Any(x => x.Status == 1 && x.Year == year)) return Loc.T($"Für {year} gab es schon eine Convention.", $"There was already a convention in {year}.");
            var c = new Convention
            {
                Id = M.Conventions.Count + 1, Year = year, Week = week, Size = G.Clamp(size, 0, 3), City = Cities[G.Clamp(city, 0, Cities.Length - 1)].Name,
                TicketPrice = Math.Max(0, Math.Round(ticket)), Virtual = virt && VirtualPossible, Panels = panels, Concert = concert, Esport = esport, Cosplay = cosplay,
                Capacity = Capacity[G.Clamp(size, 0, 3)],
            };
            if (!string.IsNullOrWhiteSpace(name)) M.ConName = name.Trim();
            c.Name = DefaultName() + " " + year;
            foreach (int id in announce ?? Enumerable.Empty<int>()) { var g = G.Game(id); if (g && g.inDevelopment && g.developerID == G.PlayerId && !c.Announce.Contains(id) && c.Announce.Count < 4) c.Announce.Add(id); }
            c.Cost = VenueCost(c.Size, city) * 1.2 + ContentCost(c);
            c.Deposit = VenueCost(c.Size, city) * 0.3;
            if (!G.CanSpend(c.Deposit)) return Loc.T($"Für die Anzahlung fehlen {G.MoneyShort(c.Deposit)}.", $"You need {G.MoneyShort(c.Deposit)} for the deposit.");
            G.Pay(c.Deposit, Book.MiscExpense, "con.deposit");
            M.Conventions.Add(c);
            News.Add(Loc.T($"{G.CompanyName} lädt zur {c.Name} nach {c.City} ein ({G.MonthYear(c.Week)}).", $"{G.CompanyName} invites fans to {c.Name} in {c.City} ({G.MonthYear(c.Week)})."), News.Own, G.PlayerId, true);
            return null;
        }

        public static void ToggleAnnounce(Convention c, int gameId)
        {
            if (c == null || c.Status != 0) return;
            if (c.Announce.Contains(gameId)) c.Announce.Remove(gameId);
            else if (c.Announce.Count < 4) c.Announce.Add(gameId);
        }

        public static void Cancel(Convention c)
        {
            if (c == null || c.Status != 0) return;
            c.Status = 2;
            Reputation.Change(-1.5, Loc.T($"{c.Name} abgesagt", $"{c.Name} cancelled"));
            News.Add(Loc.T($"{c.Name} wird abgesagt. Die Anzahlung von {G.MoneyShort(c.Deposit)} ist verloren.", $"{c.Name} is cancelled. The {G.MoneyShort(c.Deposit)} deposit is lost."), News.Own, G.PlayerId, true);
        }

        public static void Weekly()
        {
            if (!On) return;
            var c = Planned;
            if (c == null) return;
            c.Announce.RemoveAll(id => { var g = G.Game(id); return !g || !g.inDevelopment; });
            if (G.Now >= c.Week) Run(c);
        }

        static void Run(Convention c)
        {
            c.Status = 1;
            double d = Desire(c) * G.Rand(0.85, 1.15);
            c.Attendance = Math.Round(Math.Min(c.Capacity, d));
            c.VirtualSold = c.Virtual ? Math.Round(Math.Max(0, d - c.Attendance) * 0.3 + d * 0.15) : 0;
            double tickets = c.Attendance * c.TicketPrice, virt = c.VirtualSold * c.TicketPrice * 0.2, merch = Merch(c.Attendance), spons = Sponsors(c);
            c.Income = tickets + virt + merch + spons;
            double rest = Math.Max(0, c.Cost - c.Deposit);
            G.Pay(rest * 0.7, Book.MiscExpense, "con.venue");
            G.Pay(rest * 0.3, Book.MiscExpense, "con.production");
            G.Earn(tickets, Book.Events, "con.tickets");
            G.Earn(virt, Book.Events, "con.virtual");
            G.Earn(merch, Book.Events, "con.merch");
            G.Earn(spons, Book.Events, "con.sponsor");

            // Zufriedenheit
            double fill = c.Attendance / Math.Max(1, c.Capacity);
            double sat = 45 + (ContentF(c) - 1) * 60 + (fill > 0.9 ? 10 : fill < 0.5 ? -15 : 0) + G.Clamp((DefaultTicket() - c.TicketPrice) / Math.Max(1, DefaultTicket()) * 20, -20, 10) + G.Gauss() * 8;
            if (d > c.Capacity * 1.6) sat -= 4;     // ausverkauft, viele gingen leer aus
            sat = G.Clamp(sat, 5, 98);

            int fans = (int)Math.Min(2_000_000, c.Attendance * 3 * sat / 60 + c.VirtualSold);
            try { if (fans > 0) G.M.AddFans(fans, -1); } catch { }
            c.FansGained = fans;
            double f = (sat - 50) / 50.0;
            Reputation.Change(G.Clamp(f * 3, -3, 3), c.Name);
            Departments.AddBrand(G.Clamp(1 + c.Size + f * 3, 0, 8));
            Staff.AdjustMotivation(G.Clamp(2 + f * 3, -2, 5));
            foreach (int id in c.Announce)
            {
                var g = G.Game(id); if (!g) continue;
                if (Fairs.On && !Fairs.IsAnnounced(g)) Fairs.Announce(g, 1, c.Name);
                g.AddHype((float)G.Clamp(5 + c.Size * 3 + f * 6, 0, 20)); if (g.hype > 100) g.hype = 100;
            }
            foreach (var g in Fairs.MyDevGames().Where(g => !c.Announce.Contains(g.myID) && Fairs.IsAnnounced(g))) { g.AddHype((float)G.Clamp(2 + f * 2, 0, 5)); if (g.hype > 100) g.hype = 100; }
            if (c.Esport && Esports.On && Esports.E.Leagues != null)
                foreach (var lg in Esports.E.Leagues.Where(l => l.Active)) lg.Satisfaction = G.Clamp(lg.Satisfaction + 4, 0, 100);

            double profit = c.Income - c.Cost;
            c.Report = Loc.T($"{G.Num(c.Attendance)} Besucher ({fill:P0} der Halle)" + (c.Virtual ? $", {G.Num(c.VirtualSold)} virtuelle Tickets" : "") + $", Stimmung {sat:0}/100, {G.Num(fans)} neue Fans, Ergebnis {G.MoneyShort(profit)}.",
                             $"{G.Num(c.Attendance)} visitors ({fill:P0} of capacity)" + (c.Virtual ? $", {G.Num(c.VirtualSold)} virtual tickets" : "") + $", mood {sat:0}/100, {G.Num(fans)} new fans, result {G.MoneyShort(profit)}.");
            string verdict = sat >= 80 ? Loc.T("Fans feiern die Show.", "Fans love the show.") : sat >= 55 ? Loc.T("Ein gelungenes Wochenende.", "A good weekend.") : Loc.T("Viele Besucher sind enttäuscht.", "Many visitors are disappointed.");
            News.Add($"{c.Name} ({c.City}): " + c.Report + " " + verdict, News.Own, G.PlayerId, true);
        }
    }
}
