using System;

namespace Realwirtschaft
{
    /// <summary>
    /// Echte Spielemagazine und Testseiten (seit 1.14) mit Erscheinungszeitraum, Land, Plattformen, Wertungsskala,
    /// Strenge und Vorlieben. Strenge in Punkten auf der 100er-Skala (positiv = großzügig).
    /// </summary>
    public class RealMag
    {
        public int Id;
        public string Name;
        public string Country;     // US, UK, DE, FR, JP
        public int From, To;       // To = 0: erscheint bis heute
        public int Cov;            // Plattformarten (Magazines.PC …)
        public string Only = "";   // nur bestimmte Systeme: nintendo, sony, pc, c64, amiga, zx (mehrere mit |)
        public int Scale = 100;    // 100 %, 10 Punkte, 5 Sterne, 20 Punkte, 12 Punkte, 40 (Famitsu: 4 × 10)
        public double Step = 1;
        public double Strict;
        public double Spread = 4;
        public int Reach = 5;      // 1–10
        public bool Online;
        public bool JpBias, BigBias, IndieBias;
        public int[] Likes = new int[0], Dislikes = new int[0];
        public string Note = "", NoteEn = "";
        public int StepChangeYear;  // ab diesem Jahr ganze Punkte (GameSpot 2013)

        public bool ActiveIn(int y) => y >= From && (To == 0 || y <= To);
        public string Years => To == 0 ? Loc.T($"seit {From}", $"since {From}") : $"{From}–{To}";
    }

    public static class RealMagazines
    {
        // Genres des Spiels: 0 Geschicklichkeit, 1 Puzzle, 2 Adventure, 3 Rollenspiel, 4 Strategie, 5 Action, 6 Jump & Run, 7 Simulation,
        // 8 Sport, 9 Wirtschaftssimulation, 10 Beat 'em up, 11 Aufbau, 12 Interaktiver Film, 13 Echtzeitstrategie, 14 Ego-Shooter,
        // 15 Visual Novel, 16 Third-Person-Shooter, 17 Rennspiel, 18 Survival
        const int PC = Magazines.PC, HC = Magazines.HC, CON = Magazines.CON, HH = Magazines.HH, MOB = Magazines.MOB, ARC = Magazines.ARC;
        const int ALL = PC | HC | CON | HH | MOB, ALLA = ALL | ARC;

        public static readonly RealMag[] All =
        {
            new RealMag { Id = 1, Name = "Creative Computing", Country = "US", From = 1976, To = 1985, Cov = PC | HC | CON, Scale = 5, Step = 0.5, Strict = 0, Spread = 5, Reach = 2, Likes = new[] { 2, 4, 7 },
                Note = "Computerzeitschrift mit Spieletests, schätzt Denkspiele", NoteEn = "Computer magazine with game reviews, likes thinking games" },
            new RealMag { Id = 2, Name = "Compute!", Country = "US", From = 1979, To = 1994, Cov = PC | HC, Scale = 5, Step = 0.5, Strict = 1, Reach = 3, Likes = new[] { 2, 4 },
                Note = "Heimcomputer-Magazin", NoteEn = "Home computer magazine" },
            new RealMag { Id = 3, Name = "TeleMatch", Country = "DE", From = 1979, To = 1983, Cov = CON | HC | ARC, Scale = 100, Strict = 2, Reach = 2, Likes = new[] { 0, 5 },
                Note = "erstes deutsches Videospielmagazin", NoteEn = "first German video game magazine" },
            new RealMag { Id = 4, Name = "Electronic Games", Country = "US", From = 1981, To = 1985, Cov = ALLA, Scale = 10, Strict = 3, Reach = 4, Likes = new[] { 0, 5, 6 },
                Note = "erstes US-Spielemagazin, großzügig mit Action", NoteEn = "first US game magazine, generous with action" },
            new RealMag { Id = 5, Name = "Computer and Video Games", Country = "UK", From = 1981, To = 2015, Cov = ALLA, Scale = 10, Strict = 0, Reach = 6,
                Note = "C+VG, ab 2004 nur noch online", NoteEn = "C+VG, online only from 2004" },
            new RealMag { Id = 6, Name = "Computer Gaming World", Country = "US", From = 1981, To = 2006, Cov = PC | HC, Scale = 5, Step = 0.5, Strict = -2, Reach = 6, Likes = new[] { 4, 13, 7, 9, 3 }, Dislikes = new[] { 0, 6, 10 },
                Note = "die Strategie- und Simulationsbibel", NoteEn = "the strategy and simulation bible" },
            new RealMag { Id = 7, Name = "Tilt", Country = "FR", From = 1982, To = 1994, Cov = PC | HC | CON | ARC, Scale = 20, Strict = 0, Reach = 4, Likes = new[] { 2 },
                Note = "französischer Klassiker, mag Adventures", NoteEn = "French classic, likes adventures" },
            new RealMag { Id = 8, Name = "Happy Computer", Country = "DE", From = 1983, To = 1986, Cov = PC | HC | CON, Scale = 100, Strict = 1, Reach = 4,
                Note = "Vorgänger der Power Play", NoteEn = "predecessor of Power Play" },
            new RealMag { Id = 9, Name = "Crash", Country = "UK", From = 1984, To = 1991, Cov = HC, Only = "zx", Scale = 100, Strict = 3, Reach = 4, Likes = new[] { 5, 6 },
                Note = "nur ZX Spectrum, großzügig", NoteEn = "ZX Spectrum only, generous" },
            new RealMag { Id = 10, Name = "Zzap!64", Country = "UK", From = 1985, To = 1992, Cov = HC | CON, Only = "c64|amiga", Scale = 100, Strict = 0, Reach = 5, Likes = new[] { 0, 5, 6, 8 },
                Note = "C64 und Amiga, berühmt für „Sizzler“ und „Gold Medal“", NoteEn = "C64 and Amiga, famous for 'Sizzler' and 'Gold Medal'" },
            new RealMag { Id = 11, Name = "Your Sinclair", Country = "UK", From = 1986, To = 1993, Cov = HC, Only = "zx", Scale = 10, Strict = 2, Reach = 3,
                Note = "nur ZX Spectrum", NoteEn = "ZX Spectrum only" },
            new RealMag { Id = 12, Name = "ASM", Country = "DE", From = 1986, To = 1995, Cov = PC | HC | CON, Scale = 12, Strict = 0, Reach = 4, Likes = new[] { 2, 4 },
                Note = "Aktueller Software Markt, wertet mit 12 Punkten", NoteEn = "Aktueller Software Markt, rates out of 12" },
            new RealMag { Id = 13, Name = "Famitsu", Country = "JP", From = 1986, To = 0, Cov = CON | HH | MOB, Scale = 40, Strict = 3, Spread = 3, Reach = 9, JpBias = true,
                Likes = new[] { 3, 15, 10, 5, 6 }, Dislikes = new[] { 14, 4, 13, 9 },
                Note = "vier Tester je 10 Punkte; liebt Rollenspiele und japanische Konsolen", NoteEn = "four reviewers, 10 points each; loves RPGs and Japanese consoles" },
            new RealMag { Id = 14, Name = "Power Play", Country = "DE", From = 1987, To = 2000, Cov = PC | HC | CON, Scale = 100, Strict = 0, Reach = 6, Likes = new[] { 4, 7, 3 },
                Note = "Kultmagazin, mag Strategie und Simulation", NoteEn = "cult magazine, likes strategy and simulation" },
            new RealMag { Id = 15, Name = "Nintendo Power", Country = "US", From = 1988, To = 2012, Cov = CON | HH, Only = "nintendo", Scale = 10, Step = 0.5, Strict = 5, Reach = 7, Likes = new[] { 6, 3, 5 },
                Note = "Nintendos Hausmagazin, sehr wohlwollend", NoteEn = "Nintendo's house magazine, very kind" },
            new RealMag { Id = 16, Name = "Joystick", Country = "FR", From = 1988, To = 2012, Cov = PC | HC, Scale = 100, Strict = -1, Reach = 4,
                Note = "französisches PC-Magazin", NoteEn = "French PC magazine" },
            new RealMag { Id = 17, Name = "Electronic Gaming Monthly", Country = "US", From = 1989, To = 2014, Cov = CON | HH | ARC, Scale = 10, Step = 0.5, Strict = -1, Reach = 8, Likes = new[] { 10, 5, 8 },
                Note = "EGM: Review Crew aus mehreren Testern", NoteEn = "EGM: review crew of several testers" },
            new RealMag { Id = 18, Name = "GamePro", Country = "US", From = 1989, To = 2011, Cov = CON | HH | PC, Scale = 5, Step = 0.5, Strict = 3, Reach = 7, Likes = new[] { 5, 10, 8, 17 },
                Note = "Konsolenmagazin, großzügig", NoteEn = "console magazine, generous" },
            new RealMag { Id = 19, Name = "Mean Machines", Country = "UK", From = 1990, To = 1994, Cov = CON | HH, Scale = 100, Strict = 3, Reach = 4, Likes = new[] { 6, 5, 17 },
                Note = "Konsolenmagazin der 16-Bit-Ära", NoteEn = "console magazine of the 16-bit era" },
            new RealMag { Id = 20, Name = "Amiga Power", Country = "UK", From = 1991, To = 1996, Cov = HC | CON, Only = "amiga", Scale = 100, Strict = -7, Spread = 7, Reach = 4, Likes = new[] { 0, 1, 5 }, Dislikes = new[] { 12 },
                Note = "nur Amiga, berüchtigt streng", NoteEn = "Amiga only, notoriously harsh" },
            new RealMag { Id = 21, Name = "Game Informer", Country = "US", From = 1991, To = 0, Cov = CON | HH | PC, Scale = 10, Step = 0.25, Strict = 2, Reach = 8, BigBias = true,
                Note = "mag große Produktionen", NoteEn = "likes big productions" },
            new RealMag { Id = 22, Name = "PC Games", Country = "DE", From = 1992, To = 0, Cov = PC, Only = "pc", Scale = 100, Strict = 1, Reach = 7, Likes = new[] { 4, 3, 7, 9, 11 },
                Note = "PC-Magazin, mag Strategie und Aufbau", NoteEn = "PC magazine, likes strategy and building" },
            new RealMag { Id = 23, Name = "Edge", Country = "UK", From = 1993, To = 0, Cov = CON | HH | PC | MOB, Scale = 10, Strict = -8, Reach = 8, IndieBias = true, Likes = new[] { 1, 6, 0 }, Dislikes = new[] { 12 },
                Note = "berüchtigt streng, belohnt Ideen statt Fortsetzungen", NoteEn = "notoriously strict, rewards ideas over sequels" },
            new RealMag { Id = 24, Name = "PC Gamer", Country = "UK", From = 1993, To = 0, Cov = PC, Only = "pc", Scale = 100, Strict = -1, Reach = 8, Likes = new[] { 4, 13, 14, 3, 7 }, Dislikes = new[] { 15 },
                Note = "PC-Magazin aus Großbritannien und den USA", NoteEn = "PC magazine from the UK and the US" },
            new RealMag { Id = 25, Name = "Maniac", Country = "DE", From = 1993, To = 0, Cov = CON | HH, Scale = 100, Strict = -2, Reach = 4, Likes = new[] { 3, 10, 5, 6 },
                Note = "Konsolenmagazin (später M! Games), kritisch", NoteEn = "console magazine (later M! Games), critical" },
            new RealMag { Id = 26, Name = "PC Player", Country = "DE", From = 1993, To = 2001, Cov = PC, Only = "pc", Scale = 100, Strict = 0, Reach = 5, Likes = new[] { 4, 7 },
                Note = "PC-Magazin der 90er", NoteEn = "PC magazine of the 90s" },
            new RealMag { Id = 27, Name = "Next Generation", Country = "US", From = 1995, To = 2002, Cov = CON | HH | PC | ARC, Scale = 5, Strict = -4, Reach = 5,
                Note = "Branchenmagazin mit Sternen, streng", NoteEn = "industry magazine with stars, strict" },
            new RealMag { Id = 28, Name = "GameSpot", Country = "US", From = 1996, To = 0, Cov = ALL, Online = true, Scale = 10, Step = 0.1, StepChangeYear = 2013, Strict = -3, Reach = 9,
                Note = "Testseite, eher streng", NoteEn = "review site, rather strict" },
            new RealMag { Id = 29, Name = "IGN", Country = "US", From = 1996, To = 0, Cov = ALL, Online = true, Scale = 10, Step = 0.1, Strict = 1, Reach = 10, BigBias = true, Likes = new[] { 14, 5, 16 },
                Note = "größte Testseite, mag Shooter und Blockbuster", NoteEn = "biggest review site, likes shooters and blockbusters" },
            new RealMag { Id = 30, Name = "Official U.S. PlayStation Magazine", Country = "US", From = 1997, To = 2012, Cov = CON | HH, Only = "sony", Scale = 5, Step = 0.5, Strict = 3, Reach = 6,
                Note = "nur PlayStation", NoteEn = "PlayStation only" },
            new RealMag { Id = 31, Name = "GameStar", Country = "DE", From = 1997, To = 0, Cov = PC, Only = "pc", Scale = 100, Strict = -1, Reach = 8, Likes = new[] { 4, 3, 7, 14, 11 },
                Note = "größtes deutsches PC-Magazin", NoteEn = "biggest German PC magazine" },
            new RealMag { Id = 32, Name = "Jeuxvideo.com", Country = "FR", From = 1997, To = 0, Cov = ALL, Online = true, Scale = 20, Strict = 0, Reach = 7,
                Note = "größte französische Testseite, wertet mit 20 Punkten", NoteEn = "biggest French review site, rates out of 20" },
            new RealMag { Id = 33, Name = "Eurogamer", Country = "UK", From = 1999, To = 0, Cov = ALL, Online = true, Scale = 10, Strict = -2, Reach = 7,
                Note = "europäische Testseite", NoteEn = "European review site" },
            new RealMag { Id = 34, Name = "Gamekult", Country = "FR", From = 2000, To = 0, Cov = ALL, Online = true, Scale = 10, Strict = -5, Reach = 4,
                Note = "berüchtigt streng", NoteEn = "notoriously strict" },
            new RealMag { Id = 35, Name = "Pocket Gamer", Country = "UK", From = 2005, To = 0, Cov = HH | MOB, Online = true, Scale = 10, Strict = 1, Reach = 5, Likes = new[] { 1, 0 },
                Note = "Handhelds und Smartphones", NoteEn = "handhelds and smartphones" },
            new RealMag { Id = 36, Name = "Destructoid", Country = "US", From = 2006, To = 0, Cov = ALL, Online = true, Scale = 10, Step = 0.5, Strict = 0, Spread = 6, Reach = 4,
                Note = "launisch: mal gnädig, mal hart", NoteEn = "moody: sometimes kind, sometimes harsh" },
            new RealMag { Id = 37, Name = "Polygon", Country = "US", From = 2012, To = 2018, Cov = ALL, Online = true, Scale = 10, Step = 0.5, Strict = -2, Reach = 6, IndieBias = true, Likes = new[] { 2, 15, 1 },
                Note = "mag kleine, persönliche Spiele; ab 2019 ohne Wertungen", NoteEn = "likes small, personal games; no scores from 2019" },
        };

        public static RealMag Get(int id)
        {
            foreach (var m in All) if (m.Id == id) return m;
            return null;
        }

        public static string CountryName(string c)
        {
            switch (c)
            {
                case "US": return Loc.T("USA", "USA");
                case "UK": return Loc.T("Großbritannien", "UK");
                case "DE": return Loc.T("Deutschland", "Germany");
                case "FR": return Loc.T("Frankreich", "France");
                case "JP": return Loc.T("Japan", "Japan");
                default: return c;
            }
        }

        /// <summary>Ländercode des Spiels (Econ.CountryName-IDs): 0 USA, 1 Japan, 2 UK, 5 Deutschland, 6 Frankreich.</summary>
        public static int CountryId(string c)
        {
            switch (c) { case "US": return 0; case "JP": return 1; case "UK": return 2; case "DE": return 5; case "FR": return 6; default: return -99; }
        }
    }
}
