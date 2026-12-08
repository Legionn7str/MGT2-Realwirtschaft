namespace Realwirtschaft
{
    /// <summary>
    /// Echte Ligen, Verbände, Turniere und Spielergewerkschaften für Sportlizenzen (seit 1.15).
    /// Beliebtheit je Region 0–1 (US, Europa, Japan, Rest der Welt), Gebühr pro Jahr in Dollar von 2000 (nicht exklusiv).
    /// </summary>
    public class RealLeague
    {
        public string Key, Name, Sport;
        public int From, To;                 // To = 0: bis heute
        public int Prestige;                 // 1–10
        public double Fee;
        public double US, EU, JP, World;
        public int ExclFrom = 9999;          // ab diesem Jahr sind Exklusivverträge üblich
        public string Union = "";            // Schlüssel der Spielergewerkschaft (Spielernamen)
        public bool IsUnion;                 // Eintrag ist selbst eine Spielergewerkschaft
        public int Cycle, CycleStart;        // Turnier alle Cycle Jahre ab CycleStart (0 = Ligabetrieb)
        public string Note = "", NoteEn = "";

        public bool ActiveIn(int y) => y >= From && (To == 0 || y <= To);
        public bool TournamentYear(int y) => Cycle > 0 && y >= CycleStart && (y - CycleStart) % Cycle == 0;
        public string NameIn(int y) => Key == "wwe" ? (y >= 2002 ? "WWE" : "WWF") : Name;
    }

    public static class RealLeagues
    {
        public static readonly RealLeague[] All =
        {
            // ---------------------------------------------------------------- Fußball
            new RealLeague { Key = "fifa", Name = "FIFA (Weltmeisterschaft & Nationalteams)", Sport = "soccer", From = 1976, Prestige = 10, Fee = 4.0e6, US = 0.2, EU = 1, JP = 0.5, World = 1, ExclFrom = 1993, Union = "fifpro", Cycle = 4, CycleStart = 1978,
                Note = "WM alle vier Jahre; der wertvollste Name im Sportspiel", NoteEn = "World Cup every four years; the most valuable name in sports games" },
            new RealLeague { Key = "ucl", Name = "UEFA Champions League", Sport = "soccer", From = 1992, Prestige = 9, Fee = 2.5e6, US = 0.05, EU = 1, JP = 0.2, World = 0.7, ExclFrom = 1995, Union = "fifpro",
                Note = "Königsklasse seit 1992", NoteEn = "premier club competition since 1992" },
            new RealLeague { Key = "euro", Name = "UEFA EURO", Sport = "soccer", From = 1976, Prestige = 7, Fee = 1.2e6, US = 0.02, EU = 1, JP = 0.1, World = 0.3, ExclFrom = 1996, Union = "fifpro", Cycle = 4, CycleStart = 1976,
                Note = "Europameisterschaft alle vier Jahre", NoteEn = "European Championship every four years" },
            new RealLeague { Key = "epl", Name = "Premier League", Sport = "soccer", From = 1992, Prestige = 8, Fee = 2.0e6, US = 0.1, EU = 0.9, JP = 0.2, World = 0.8, ExclFrom = 1995, Union = "fifpro",
                Note = "englische Liga, weltweit am meisten gesehen", NoteEn = "English league, the most watched worldwide" },
            new RealLeague { Key = "bl", Name = "Bundesliga", Sport = "soccer", From = 1976, Prestige = 7, Fee = 1.0e6, US = 0.03, EU = 0.6, JP = 0.1, World = 0.3, ExclFrom = 1995, Union = "fifpro",
                Note = "vor allem in Deutschland wertvoll", NoteEn = "valuable mainly in Germany" },
            new RealLeague { Key = "laliga", Name = "La Liga", Sport = "soccer", From = 1976, Prestige = 7, Fee = 1.0e6, US = 0.05, EU = 0.5, JP = 0.1, World = 0.6, ExclFrom = 1995, Union = "fifpro",
                Note = "spanische Liga, stark in Lateinamerika", NoteEn = "Spanish league, strong in Latin America" },
            new RealLeague { Key = "seriea", Name = "Serie A", Sport = "soccer", From = 1976, Prestige = 7, Fee = 1.0e6, US = 0.03, EU = 0.5, JP = 0.1, World = 0.4, ExclFrom = 1995, Union = "fifpro",
                Note = "italienische Liga, in den 90ern die beste der Welt", NoteEn = "Italian league, the world's best in the 90s" },
            new RealLeague { Key = "fifpro", Name = "FIFPro", Sport = "soccer", From = 1990, Prestige = 8, Fee = 0.8e6, US = 0.2, EU = 1, JP = 0.5, World = 1, IsUnion = true,
                Note = "Spielergewerkschaft: echte Spielernamen und Gesichter", NoteEn = "players' union: real player names and faces" },

            // ---------------------------------------------------------------- American Football
            new RealLeague { Key = "nfl", Name = "NFL", Sport = "afootball", From = 1976, Prestige = 10, Fee = 4.0e6, US = 1, EU = 0.1, JP = 0.05, World = 0.2, ExclFrom = 2004, Union = "nflpa",
                Note = "seit 2004 üblicherweise exklusiv vergeben", NoteEn = "usually exclusive since 2004" },
            new RealLeague { Key = "nflpa", Name = "NFLPA", Sport = "afootball", From = 1976, Prestige = 7, Fee = 1.0e6, US = 1, EU = 0.1, JP = 0.05, World = 0.2, IsUnion = true,
                Note = "Spielergewerkschaft der NFL", NoteEn = "NFL players' union" },
            new RealLeague { Key = "ncaa", Name = "NCAA Football", Sport = "afootball", From = 1976, Prestige = 6, Fee = 0.8e6, US = 0.7, EU = 0.02, JP = 0.01, World = 0.05, ExclFrom = 2005,
                Note = "College-Football: Unis, Stadien, Rivalitäten", NoteEn = "college football: universities, stadiums, rivalries" },

            // ---------------------------------------------------------------- Basketball, Baseball, Eishockey
            new RealLeague { Key = "nba", Name = "NBA", Sport = "basketball", From = 1976, Prestige = 9, Fee = 2.5e6, US = 1, EU = 0.3, JP = 0.2, World = 0.6, Union = "nbpa",
                Note = "traditionell an mehrere Hersteller vergeben", NoteEn = "traditionally licensed to several publishers" },
            new RealLeague { Key = "nbpa", Name = "NBPA", Sport = "basketball", From = 1976, Prestige = 7, Fee = 0.6e6, US = 1, EU = 0.3, JP = 0.2, World = 0.6, IsUnion = true,
                Note = "Spielergewerkschaft der NBA", NoteEn = "NBA players' union" },
            new RealLeague { Key = "mlb", Name = "MLB", Sport = "baseball", From = 1976, Prestige = 8, Fee = 2.0e6, US = 1, EU = 0.02, JP = 0.6, World = 0.2, ExclFrom = 2005, Union = "mlbpa",
                Note = "auch in Japan beliebt", NoteEn = "popular in Japan too" },
            new RealLeague { Key = "mlbpa", Name = "MLBPA", Sport = "baseball", From = 1976, Prestige = 6, Fee = 0.6e6, US = 1, EU = 0.02, JP = 0.6, World = 0.2, IsUnion = true,
                Note = "Spielergewerkschaft der MLB", NoteEn = "MLB players' union" },
            new RealLeague { Key = "npb", Name = "Nippon Professional Baseball", Sport = "baseball", From = 1976, Prestige = 7, Fee = 0.8e6, US = 0.02, EU = 0.01, JP = 1, World = 0.05, ExclFrom = 1995,
                Note = "japanische Profiliga – Gold wert in Japan", NoteEn = "Japanese pro league – gold in Japan" },
            new RealLeague { Key = "nhl", Name = "NHL", Sport = "hockey", From = 1976, Prestige = 7, Fee = 1.2e6, US = 0.5, EU = 0.35, JP = 0.02, World = 0.25, Union = "nhlpa",
                Note = "stark in Nordamerika, Skandinavien und Osteuropa", NoteEn = "strong in North America, Scandinavia and Eastern Europe" },
            new RealLeague { Key = "nhlpa", Name = "NHLPA", Sport = "hockey", From = 1976, Prestige = 5, Fee = 0.4e6, US = 0.5, EU = 0.35, JP = 0.02, World = 0.25, IsUnion = true,
                Note = "Spielergewerkschaft der NHL", NoteEn = "NHL players' union" },

            // ---------------------------------------------------------------- Motorsport
            new RealLeague { Key = "f1", Name = "Formel 1", Sport = "motor", From = 1976, Prestige = 9, Fee = 2.5e6, US = 0.15, EU = 1, JP = 0.5, World = 0.8, ExclFrom = 1996,
                Note = "Fahrer, Teams und Strecken; oft exklusiv", NoteEn = "drivers, teams and circuits; often exclusive" },
            new RealLeague { Key = "nascar", Name = "NASCAR", Sport = "motor", From = 1976, Prestige = 6, Fee = 1.0e6, US = 0.9, EU = 0.02, JP = 0.02, World = 0.05, ExclFrom = 2005,
                Note = "nur in den USA wirklich groß", NoteEn = "only really big in the US" },
            new RealLeague { Key = "wrc", Name = "WRC (Rallye-WM)", Sport = "motor", From = 1976, Prestige = 5, Fee = 0.6e6, US = 0.05, EU = 0.6, JP = 0.3, World = 0.3, ExclFrom = 2000,
                Note = "Rallye-Weltmeisterschaft", NoteEn = "World Rally Championship" },
            new RealLeague { Key = "motogp", Name = "MotoGP", Sport = "moto", From = 1976, Prestige = 6, Fee = 0.6e6, US = 0.05, EU = 0.7, JP = 0.5, World = 0.5, ExclFrom = 2000,
                Note = "Motorrad-WM", NoteEn = "motorcycle world championship" },

            // ---------------------------------------------------------------- Einzelsport, Wrestling, Turniere
            new RealLeague { Key = "atp", Name = "ATP Tour", Sport = "tennis", From = 1990, Prestige = 6, Fee = 0.6e6, US = 0.4, EU = 0.5, JP = 0.3, World = 0.4,
                Note = "Profi-Tennis der Herren seit 1990", NoteEn = "men's pro tennis since 1990" },
            new RealLeague { Key = "pga", Name = "PGA Tour", Sport = "golf", From = 1976, Prestige = 6, Fee = 0.8e6, US = 0.8, EU = 0.2, JP = 0.4, World = 0.3, ExclFrom = 1998,
                Note = "Profi-Golf, beliebt in den USA und Japan", NoteEn = "pro golf, popular in the US and Japan" },
            new RealLeague { Key = "wwe", Name = "WWF / WWE", Sport = "wrestling", From = 1979, Prestige = 7, Fee = 1.5e6, US = 1, EU = 0.3, JP = 0.3, World = 0.4, ExclFrom = 1999,
                Note = "seit 1999 an einen Hersteller exklusiv; 2002 in WWE umbenannt", NoteEn = "exclusive to one publisher since 1999; renamed WWE in 2002" },
            new RealLeague { Key = "olympics", Name = "Olympische Spiele (IOC)", Sport = "olympics", From = 1976, Prestige = 8, Fee = 2.0e6, US = 0.6, EU = 0.7, JP = 0.6, World = 0.7, ExclFrom = 1996, Cycle = 4, CycleStart = 1976,
                Note = "Sommerspiele alle vier Jahre", NoteEn = "Summer Games every four years" },
            new RealLeague { Key = "icc", Name = "ICC Cricket World Cup", Sport = "cricket", From = 1976, Prestige = 5, Fee = 0.4e6, US = 0.01, EU = 0.3, JP = 0.01, World = 0.5, Cycle = 4, CycleStart = 1979,
                Note = "riesig in Indien, Pakistan, Australien und England", NoteEn = "huge in India, Pakistan, Australia and England" },
            new RealLeague { Key = "rwc", Name = "Rugby World Cup", Sport = "rugby", From = 1987, Prestige = 5, Fee = 0.4e6, US = 0.02, EU = 0.4, JP = 0.1, World = 0.3, Cycle = 4, CycleStart = 1987,
                Note = "Weltmeisterschaft seit 1987", NoteEn = "World Cup since 1987" },
        };

        public static RealLeague Get(string key)
        {
            foreach (var l in All) if (l.Key == key) return l;
            return null;
        }

        public static string SportName(string s)
        {
            switch (s)
            {
                case "soccer": return Loc.T("Fußball", "Football (soccer)");
                case "afootball": return Loc.T("American Football", "American football");
                case "basketball": return "Basketball";
                case "baseball": return "Baseball";
                case "hockey": return Loc.T("Eishockey", "Ice hockey");
                case "motor": return Loc.T("Motorsport", "Motorsport");
                case "moto": return Loc.T("Motorradsport", "Motorcycle racing");
                case "tennis": return "Tennis";
                case "golf": return "Golf";
                case "wrestling": return "Wrestling";
                case "olympics": return Loc.T("Olympia & Leichtathletik", "Olympics & athletics");
                case "cricket": return "Cricket";
                case "rugby": return "Rugby";
                default: return s;
            }
        }

        /// <summary>Sportart eines Themas (englischer Themenname des Spiels).</summary>
        public static string SportOfTheme(string en)
        {
            switch ((en ?? "").Trim().ToLowerInvariant())
            {
                case "soccer": return "soccer";
                case "american football": return "afootball";
                case "basketball": return "basketball";
                case "baseball": return "baseball";
                case "ice hockey": return "hockey";
                case "motorsports": return "motor";
                case "motorcycles": return "moto";
                case "tennis": return "tennis";
                case "golf": return "golf";
                case "wrestling": return "wrestling";
                case "athletics": case "sports": case "skiing": return "olympics";
                case "cricket": return "cricket";
                case "rugby": return "rugby";
                default: return null;
            }
        }
    }
}
