using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Filmstudio groß ausgebaut (seit 1.18): Originalfilme aus Drehbüchern, gekauften Vorlagen und eigenen Filmmarken, Ensemble mit
    /// vielen Darstellern, Studiochef, Animations- und Effektabteilung, Drehtagebuch, Kino nach Regionen, Koproduktionen, Filmbibliothek,
    /// eigener Sender und Streamingdienst, Festivals und Spiele zu fremden Blockbustern. Die Filme selbst laufen als
    /// <see cref="Adaptation"/> durch <see cref="Adaptations"/> (Kino, Verwertung, Serien, Preise).
    /// Dieser Teil: Grundlagen, Stoffe, Projektplanung und Prognose.
    /// </summary>
    public static partial class Cinema
    {
        public static CineState C => Film.F?.Cine;
        public static bool On => Film.On && Cfg.CineStudio.Value && C != null;
        static MediaState M => Adaptations.M;
        static FilmState F => Film.F;
        static double CpiIdx => Econ.Cpi() / Econ.Cpi(2020);
        static double Era => G.YearF < 1995 ? 0.6 : 1;
        static string Need(double x) => Loc.T($"Nicht genug Geld ({G.MoneyShort(x)}).", $"Not enough money ({G.MoneyShort(x)}).");

        public static void EnsureState(CineState c)
        {
            if (c.Scripts == null) c.Scripts = new List<Screenplay>();
            if (c.PropRights == null) c.PropRights = new List<PropRight>();
            if (c.Brands == null) c.Brands = new List<FilmBrand>();
            if (c.Boss == null) c.Boss = new FilmBoss();
            if (c.Deals == null) c.Deals = new List<TalentDeal>();
            if (c.Packs == null) c.Packs = new List<LibPack>();
            if (c.Tv == null) c.Tv = new Outlet { Kind = 0 };
            if (c.Stream == null) c.Stream = new Outlet { Kind = 1 };
            if (c.Lics == null) c.Lics = new List<MovieLic>();
            if (c.RealSeen == null) c.RealSeen = new List<string>();
            if (c.Records == null) c.Records = new List<FilmRecord>();
            if (c.Strikes == null) c.Strikes = new List<string>();
            if (c.Log == null) c.Log = new List<string>();
        }

        static void Log(string s)
        {
            C.Log.Add(G.DateOf(G.Now) + ": " + s);
            if (C.Log.Count > 80) C.Log.RemoveAt(0);
        }

        /// <summary>Gehört das große Filmstudio zu diesem Spielstand? Dann stehen Studio, Talente und Rechte nur dort (seit 1.18.1).</summary>
        public static bool Ext => Cfg.CineStudio.Value;

        /// <summary>
        /// Ist eine Spielmarke in Wahrheit eine Vorlage vom Rechtemarkt („Dune“, „Star Wars: X-Wing“)? Dann gibt es sie nur dort:
        /// nicht noch einmal als Spielmarke einer anderen Firma und nicht als zweiter Film neben den echten.
        /// </summary>
        public static RealFilms.Prop PropOfGame(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            name = name.Trim();
            RealFilms.Prop best = null; int len = 0;
            foreach (var p in RealFilms.Props)
                foreach (var n in new[] { p.De, p.En })
                    if (n.Length > len && SameBrand(name, n)) { best = p; len = n.Length; }
            return best;
        }
        static bool SameBrand(string game, string prop)
        {
            if (!game.StartsWith(prop, StringComparison.OrdinalIgnoreCase)) return false;
            if (game.Length == prop.Length) return true;
            string rest = game.Substring(prop.Length);
            if (rest[0] == ':' || rest.StartsWith(" -") || rest.StartsWith(" –") || rest.StartsWith(" vs", StringComparison.OrdinalIgnoreCase)) return true;
            if (rest[0] != ' ' || rest.Length < 2) return false;
            string next = rest.Substring(1).Split(' ', ':')[0];
            return prop.Contains(" ") || char.IsDigit(rest[1]) || next.Length > 0 && next.All(ch => ch == 'I' || ch == 'V' || ch == 'X');      // Einwortnamen nur mit Nummer: „Alien 3“ ja, „Alien Breed“ nein
        }

        static double Lerp(double[] v, double y)
        {
            // Stützjahre 1985, 1995, 2005, 2015, 2025
            double t = G.Clamp((y - 1985) / 10.0, 0, v.Length - 1.0001);
            int i = (int)t; return v[i] + (v[Math.Min(v.Length - 1, i + 1)] - v[i]) * (t - i);
        }

        // ===================================================================== Genres
        public class GenreDef
        {
            public string De, En, Tags; public double Cost, Mult, Critic, Merch; public double[] Pop, Taste; public int Tone;
        }

        // Beliebtheit: 1985/1995/2005/2015/2025 · Geschmack: USA, Europa, Japan, China, übrige Welt
        public static readonly GenreDef[] Genres =
        {
            new GenreDef { De = "Action", En = "Action", Tags = "A", Cost = 1.15, Mult = 1, Critic = -2, Merch = 0.8, Tone = 1, Pop = new[] { 1.15, 1.15, 1.05, 1.0, 0.95 }, Taste = new[] { 1, 0.95, 0.95, 1.35, 1.2 } },
            new GenreDef { De = "Abenteuer", En = "Adventure", Tags = "AF", Cost = 1.15, Mult = 1, Critic = 0, Merch = 1.1, Tone = 1, Pop = new[] { 1.1, 1.0, 1.15, 1.0, 0.95 }, Taste = new[] { 1, 1.05, 1, 1.2, 1.1 } },
            new GenreDef { De = "Science-Fiction", En = "Science fiction", Tags = "S", Cost = 1.25, Mult = 1, Critic = 0, Merch = 1.3, Tone = 1, Pop = new[] { 1.05, 1.1, 1.05, 1.15, 1.1 }, Taste = new[] { 1, 0.95, 1, 1.3, 1 } },
            new GenreDef { De = "Fantasy", En = "Fantasy", Tags = "SF", Cost = 1.3, Mult = 1, Critic = 0, Merch = 1.3, Tone = 1, Pop = new[] { 0.85, 0.8, 1.25, 1.05, 1.0 }, Taste = new[] { 1, 1.1, 1.1, 1.1, 1 } },
            new GenreDef { De = "Superhelden", En = "Superhero", Tags = "AS", Cost = 1.4, Mult = 1, Critic = -1, Merch = 1.6, Tone = 1, Pop = new[] { 0.7, 0.85, 1.15, 1.4, 1.05 }, Taste = new[] { 1.1, 0.9, 0.75, 1.2, 1.1 } },
            new GenreDef { De = "Komödie", En = "Comedy", Tags = "C", Cost = 0.6, Mult = 1.25, Critic = -2, Merch = 0.3, Tone = 1, Pop = new[] { 1.15, 1.15, 1.05, 0.85, 0.8 }, Taste = new[] { 1.2, 0.85, 0.5, 0.5, 0.8 } },
            new GenreDef { De = "Drama", En = "Drama", Tags = "D", Cost = 0.5, Mult = 0.95, Critic = 5, Merch = 0.1, Tone = 1, Pop = new[] { 1.0, 1.0, 0.85, 0.75, 0.75 }, Taste = new[] { 1.05, 1.1, 0.9, 0.6, 0.8 } },
            new GenreDef { De = "Thriller", En = "Thriller", Tags = "T", Cost = 0.7, Mult = 1.1, Critic = 1, Merch = 0.1, Tone = 2, Pop = new[] { 1.0, 1.1, 0.95, 0.85, 0.85 }, Taste = new[] { 1.05, 1, 0.9, 0.7, 0.9 } },
            new GenreDef { De = "Horror", En = "Horror", Tags = "H", Cost = 0.3, Mult = 1.7, Critic = -3, Merch = 0.3, Tone = 2, Pop = new[] { 0.95, 0.8, 0.95, 1.1, 1.25 }, Taste = new[] { 1.1, 0.9, 1, 0, 1 } },
            new GenreDef { De = "Krimi", En = "Crime", Tags = "T", Cost = 0.65, Mult = 1, Critic = 3, Merch = 0.1, Tone = 2, Pop = new[] { 1, 1, 0.95, 0.8, 0.85 }, Taste = new[] { 1.05, 1.1, 0.8, 0.6, 0.8 } },
            new GenreDef { De = "Romanze", En = "Romance", Tags = "R", Cost = 0.5, Mult = 1.2, Critic = 0, Merch = 0.2, Tone = 1, Pop = new[] { 1.0, 1.1, 1.0, 0.75, 0.85 }, Taste = new[] { 1, 1.05, 1.1, 0.8, 1 } },
            new GenreDef { De = "Familie", En = "Family", Tags = "FC", Cost = 0.9, Mult = 1.1, Critic = 0, Merch = 1.5, Tone = 0, Pop = new[] { 1, 1.1, 1.1, 1.1, 1.1 }, Taste = new[] { 1, 1.1, 1.1, 1, 1 } },
            new GenreDef { De = "Musical", En = "Musical", Tags = "M", Cost = 0.8, Mult = 1, Critic = 2, Merch = 0.6, Tone = 0, Pop = new[] { 0.8, 0.9, 0.9, 1.0, 1.1 }, Taste = new[] { 1.1, 1, 1.2, 0.5, 0.8 } },
            new GenreDef { De = "Krieg & Historie", En = "War & history", Tags = "DA", Cost = 1.0, Mult = 0.95, Critic = 3, Merch = 0.1, Tone = 2, Pop = new[] { 0.95, 1.0, 1.0, 0.9, 0.95 }, Taste = new[] { 1, 1.05, 0.8, 0.8, 0.9 } },
            new GenreDef { De = "Western", En = "Western", Tags = "W", Cost = 0.75, Mult = 1, Critic = 1, Merch = 0.2, Tone = 1, Pop = new[] { 0.8, 0.75, 0.6, 0.65, 0.65 }, Taste = new[] { 1.1, 0.9, 0.5, 0.3, 0.7 } },
        };
        public static GenreDef Gen(int g) => Genres[G.Clamp(g, 0, Genres.Length - 1)];
        public static string GenreName(int g) => g < 0 || g >= Genres.Length ? "–" : Loc.De ? Genres[g].De : Genres[g].En;
        public static double GenrePop(int g) => g < 0 ? 1 : Lerp(Gen(g).Pop, G.YearF);

        static readonly Dictionary<char, string[]> TagNames = new Dictionary<char, string[]>
        {
            ['A'] = new[] { "Action", "action" }, ['S'] = new[] { "Sci-Fi/Fantasy", "sci-fi/fantasy" }, ['C'] = new[] { "Komödie", "comedy" }, ['D'] = new[] { "Drama", "drama" }, ['T'] = new[] { "Thriller", "thriller" },
            ['H'] = new[] { "Horror", "horror" }, ['R'] = new[] { "Romanze", "romance" }, ['M'] = new[] { "Musik", "music" }, ['F'] = new[] { "Familie", "family" }, ['W'] = new[] { "Western", "western" }, ['V'] = new[] { "Animation", "animation" },
        };
        public static string TagText(string tags) => string.IsNullOrEmpty(tags) ? "–" : tags.Length >= TagNames.Count ? Loc.T("alle Genres", "all genres") : string.Join(", ", tags.Select(ch => TagNames.TryGetValue(ch, out var n) ? (Loc.De ? n[0] : n[1]) : ""));

        /// <summary>Passt jemand zum Genre? 1 = Spezialist, 0 = unbekannt, −0,5 = fremdes Fach.</summary>
        public static double Fit(int talentId, int genre, bool animated)
        {
            string tags = Film.TagsOf(Film.Tal(talentId));
            if (tags == "" || genre < 0) return 0;
            if (animated && tags.Contains("V")) return 1;
            return tags.Any(ch => Gen(genre).Tags.IndexOf(ch) >= 0) ? 1 : animated ? 0 : -0.5;
        }

        // ===================================================================== Orte, Stile, Werbung, Fassungen
        public class LocDef { public string De, En; public int From; public double Cost, Q; public int[] Good; public double Risk; }
        public static readonly LocDef[] Locs =
        {
            new LocDef { De = "Hollywood (Studio)", En = "Hollywood (studio)", From = 0, Cost = 1.0, Q = 1, Good = new int[0], Risk = 0.3 },
            new LocDef { De = "Vancouver & Toronto", En = "Vancouver & Toronto", From = 1985, Cost = 0.85, Q = 0, Good = new[] { 2, 7, 8 }, Risk = 0.8 },
            new LocDef { De = "Pinewood, London", En = "Pinewood, London", From = 0, Cost = 0.95, Q = 0.5, Good = new[] { 0, 2, 3, 4 }, Risk = 0.4 },
            new LocDef { De = "Bavaria-Studios, München", En = "Bavaria Studios, Munich", From = 0, Cost = 0.88, Q = 0, Good = new[] { 6, 9, 13 }, Risk = 0.5 },
            new LocDef { De = "Babelsberg, Potsdam", En = "Babelsberg, Potsdam", From = 1992, Cost = 0.82, Q = 0, Good = new[] { 0, 6, 7, 13 }, Risk = 0.5 },
            new LocDef { De = "Prag", En = "Prague", From = 1991, Cost = 0.75, Q = -0.5, Good = new[] { 3, 9, 13 }, Risk = 0.7 },
            new LocDef { De = "Budapest", En = "Budapest", From = 1996, Cost = 0.72, Q = -0.5, Good = new[] { 0, 2, 7 }, Risk = 0.7 },
            new LocDef { De = "Cinecittà, Rom", En = "Cinecittà, Rome", From = 0, Cost = 0.88, Q = 0, Good = new[] { 10, 13, 14 }, Risk = 0.5 },
            new LocDef { De = "Almería & Marokko", En = "Almería & Morocco", From = 0, Cost = 0.8, Q = 0, Good = new[] { 1, 13, 14 }, Risk = 1.1 },
            new LocDef { De = "Australien", En = "Australia", From = 1988, Cost = 0.9, Q = 0, Good = new[] { 0, 1, 2 }, Risk = 1.0 },
            new LocDef { De = "Neuseeland", En = "New Zealand", From = 1994, Cost = 0.88, Q = 0.5, Good = new[] { 1, 3 }, Risk = 1.2 },
            new LocDef { De = "Atlanta", En = "Atlanta", From = 2008, Cost = 0.8, Q = 0, Good = new[] { 0, 4, 5 }, Risk = 0.5 },
            new LocDef { De = "Virtuelle Kulissen (eigene Engine)", En = "Virtual sets (own engine)", From = 2019, Cost = 0.86, Q = 0.5, Good = new[] { 1, 2, 3, 4 }, Risk = 0.1 },
        };
        public const int VirtualSet = 12;
        public static bool LocOk(int i, out string why)
        {
            why = null;
            if (i < 0 || i >= Locs.Length || G.Year < Locs[i].From) { why = Loc.T("Noch nicht verfügbar.", "Not available yet."); return false; }
            if (i == VirtualSet && (C.Vfx < 2 || EngineTech() < 0.7)) { why = Loc.T("Virtuelle Kulissen brauchen Effektabteilung Stufe 2 und eine moderne eigene Engine.", "Virtual sets need effects department level 2 and a modern own engine."); return false; }
            return true;
        }
        public static string LocName(int i) => i < 0 || i >= Locs.Length ? "–" : Loc.De ? Locs[i].De : Locs[i].En;

        public class StyleDef { public string De, En; public int From; public double Cost; public double[] Pop; }
        public static readonly StyleDef[] Styles =
        {
            new StyleDef { De = "Zeichentrick", En = "Hand-drawn", From = 0, Cost = 1.0, Pop = new[] { 1.0, 1.15, 0.8, 0.7, 0.75 } },
            new StyleDef { De = "Stop-Motion", En = "Stop motion", From = 0, Cost = 0.65, Pop = new[] { 0.7, 0.8, 0.85, 0.75, 0.75 } },
            new StyleDef { De = "Anime", En = "Anime", From = 0, Cost = 0.35, Pop = new[] { 0.5, 0.6, 0.75, 0.85, 1.15 } },
            new StyleDef { De = "Computeranimation", En = "Computer animation", From = 1995, Cost = 1.5, Pop = new[] { 1.2, 1.25, 1.15, 1.1, 1.0 } },
            new StyleDef { De = "Stilmix (Comic-Look)", En = "Stylised mix", From = 2018, Cost = 1.4, Pop = new[] { 1, 1, 1, 1.05, 1.12 } },
        };
        public static string StyleName(int i) => i < 0 || i >= Styles.Length ? "–" : Loc.De ? Styles[i].De : Styles[i].En;
        /// <summary>Computeranimation kommt mit starker Animationsabteilung zwei Jahre früher (die erste ihrer Art macht Schlagzeilen).</summary>
        public static bool StyleOk(int i) => i >= 0 && i < Styles.Length && (G.Year >= Styles[i].From || i == 3 && G.Year >= 1993 && C.Anim >= 3);

        static readonly double[] Mkts = { 0.2, 0.4, 0.6, 0.9, 1.3 }, MktReach = { 0.84, 1, 1.11, 1.2, 1.27 };
        public static double MktPct(int m) => Mkts[G.Clamp(m, 0, 4)];
        public static string MktName(int m) => m == 0 ? Loc.T("sparsam", "small") : m == 1 ? Loc.T("normal", "normal") : m == 2 ? Loc.T("groß", "large") : m == 3 ? Loc.T("riesig", "huge") : Loc.T("weltweites Ereignis", "global event");
        public static string PremiumName() => G.Year >= 2009 ? "IMAX & 3D" : G.Year >= 2003 ? "IMAX" : Loc.T("70-mm-Fassung", "70 mm version");

        // ===================================================================== Regionen
        public static readonly string[] RegDe = { "USA & Kanada", "Europa", "Japan", "China", "Übrige Welt" }, RegEn = { "US & Canada", "Europe", "Japan", "China", "Rest of world" };
        static readonly double[][] RegWeight =
        {
            new[] { 0.55, 0.47, 0.42, 0.31, 0.31 }, new[] { 0.24, 0.28, 0.30, 0.24, 0.25 }, new[] { 0.09, 0.10, 0.09, 0.06, 0.06 }, new[] { 0, 0.005, 0.02, 0.19, 0.13 }, new[] { 0.12, 0.145, 0.17, 0.20, 0.25 },
        };
        static readonly double[] RegRent = { 0.52, 0.47, 0.47, 0.25, 0.43 };
        public static string RegName(int i) => Loc.De ? RegDe[i] : RegEn[i];
        public const int ChinaFrom = 1994;

        /// <summary>Anteile am Welteinspiel (Summe um 1): Geschmack je Region, Synchronisation, Zugang zu China.</summary>
        public static double[] RegionShares(Adaptation a)
        {
            var g = Gen(a.Genre < 0 ? 0 : a.Genre);
            var r = new double[5];
            for (int i = 0; i < 5; i++)
            {
                double x = Lerp(RegWeight[i], G.YearF) * (a.Genre < 0 ? 1 : g.Taste[i]);
                if (i > 0 && !a.Dub) x *= i == 3 ? 0.7 : 0.82;
                if (i == 3) x *= G.Year < ChinaFrom || a.China == 0 || a.Tone == 2 || a.Genre == 8 ? 0 : a.China == 1 ? 0.75 : 1;
                if (i == 2 && a.Format == 1 && a.Style == 2) x *= 1.6;   // Anime in Japan
                r[i] = x;
            }
            return r;
        }

        /// <summary>Einspielergebnis auf die Regionen verteilen und den eigenen Anteil bestimmen.</summary>
        public static void SplitRegions(Adaptation a)
        {
            if (a.Genre < 0) return;
            var s = RegionShares(a); double sum = s.Sum(); if (sum <= 0) return;
            a.Region = s.Select(x => x / sum).ToArray();
            double rent = 0;
            for (int i = 0; i < 5; i++) rent += a.Region[i] * (i == 3 && a.China == 2 ? 0.40 : RegRent[i]);
            a.Rent = rent + C.Dist * 0.015;
        }

        /// <summary>
        /// Zwei weiche Obergrenzen: Kein Film sprengt den Weltmarkt, und teure Filme spielen selten mehr als das Sieben- bis Achtfache
        /// des Budgets ein. Kleine Überraschungshits, starke Marken und Teamfilme schaffen mehr.
        /// </summary>
        public static double SoftCap(double t, double budget, double boost = 1)
        {
            double cap = 4.2e9 * CpiIdx * (G.YearF < 2000 ? 0.8 : 1), mult = budget * 10 * boost * Math.Pow(90e6 * CpiIdx * Era / Math.Max(1e4, budget), 0.3);
            t /= Math.Sqrt(1 + t / mult * (t / mult));
            return t / Math.Sqrt(1 + t / cap * (t / cap));
        }

        // ===================================================================== Drehbücher
        static readonly string[][] TitleA =
        {
            new[] { "Hard", "Final", "Rogue", "Steel", "Maximum", "Dead" }, new[] { "Lost", "Hidden", "Golden", "Forgotten", "Emerald", "Last" }, new[] { "Silent", "Outer", "Infinite", "Neon", "Zero", "Distant" },
            new[] { "Crimson", "Ancient", "Broken", "Enchanted", "Moonlit", "Shattered" }, new[] { "Mighty", "Astonishing", "Crimson", "Solar", "Atomic", "Nocturnal" }, new[] { "Totally", "Accidental", "Unlikely", "Half", "Perfect", "Double" },
            new[] { "Quiet", "Ordinary", "Winter", "Fragile", "Borrowed", "Distant" }, new[] { "Cold", "Perfect", "Blind", "Deadly", "Double", "Hollow" }, new[] { "Pale", "Hungry", "Whispering", "Rotten", "Cursed", "Midnight" },
            new[] { "Dirty", "Black", "Crooked", "Loaded", "Midnight", "Concrete" }, new[] { "Secret", "Sweet", "Second", "Paper", "Summer", "Forever" }, new[] { "Magic", "Little", "Runaway", "Marvelous", "Secret", "Tiny" },
            new[] { "Dancing", "Velvet", "Electric", "Golden", "Broadway", "Midnight" }, new[] { "Fallen", "Iron", "Last", "Burning", "Glorious", "Frozen" }, new[] { "Lonesome", "Dusty", "Bitter", "Red", "Crooked", "Blazing" },
        };
        static readonly string[][] TitleN =
        {
            new[] { "Target", "Impact", "Vendetta", "Convoy", "Extraction", "Countdown", "Overdrive" }, new[] { "Compass", "Expedition", "Temple", "Island", "Map", "Horizon", "Caravan" }, new[] { "Orbit", "Signal", "Colony", "Protocol", "Eclipse", "Station", "Paradox" },
            new[] { "Crown", "Dragon", "Realm", "Witch", "Prophecy", "Throne", "Ember" }, new[] { "Guardian", "Sentinel", "Comet", "Vigilante", "Titan", "Shield", "League" }, new[] { "Roommates", "Wedding", "Vacation", "Boss", "Neighbors", "Reunion", "Mayor" },
            new[] { "Letters", "Harvest", "Father", "Promise", "Garden", "Silence", "Bridge" }, new[] { "Witness", "Alibi", "Motive", "Verdict", "Stranger", "Obsession", "Pattern" }, new[] { "House", "Cellar", "Doll", "Ritual", "Lullaby", "Woods", "Visitor" },
            new[] { "Heist", "Money", "Precinct", "Syndicate", "Ledger", "Harbor", "Snitch" }, new[] { "Kiss", "Letter", "Summer", "Stranger", "Waltz", "Chance", "Train" }, new[] { "Circus", "Puppy", "Treehouse", "Holiday", "Wizard", "Penguin", "Attic" },
            new[] { "Stage", "Melody", "Chorus", "Spotlight", "Serenade", "Encore", "Jukebox" }, new[] { "Regiment", "Empire", "Frontline", "Emperor", "Siege", "Bastion", "Armada" }, new[] { "Trail", "Marshal", "Canyon", "Saloon", "Outlaw", "Railroad", "Creek" },
        };

        static string MakeTitle(int g)
        {
            var a = TitleA[g]; var n = TitleN[g];
            for (int i = 0; ; i++)
            {
                string A = a[UnityEngine.Random.Range(0, a.Length)], N = n[UnityEngine.Random.Range(0, n.Length)];
                int k = UnityEngine.Random.Range(0, 4);
                string t = k == 0 ? $"The {A} {N}" : k == 1 ? $"{A} {N}" : k == 2 ? $"The {N}" : $"{N}: {A}";
                if (i > 20 || !C.Scripts.Any(s => s.Title == t) && !C.Brands.Any(b => b.Name == t)) return t;
            }
        }

        // Held und Aufgabe je Genre: Deutsch, Englisch im Wechsel
        static readonly string[][] Heroes =
        {
            new[] { "Eine suspendierte Polizistin", "A suspended cop", "Ein Fahrer im Ruhestand", "A retired getaway driver", "Ein Doppelagent", "A double agent" },
            new[] { "Eine Kartografin", "A mapmaker", "Ein gescheiterter Archäologe", "A failed archaeologist", "Eine Buschpilotin", "A bush pilot" },
            new[] { "Die letzte Funkerin einer Raumstation", "The last radio operator of a space station", "Ein Androide ohne Erinnerung", "An android without memories", "Eine Kolonie am Rand des Alls", "A colony at the edge of space" },
            new[] { "Eine junge Diebin", "A young thief", "Ein verbannter Ritter", "An exiled knight", "Der Lehrling einer Hexe", "A witch's apprentice" },
            new[] { "Eine schüchterne Laborantin", "A shy lab assistant", "Ein gealterter Held", "An ageing hero", "Ein Außenseiter mit Kräften", "A misfit with powers" },
            new[] { "Ein Hochzeitsplaner", "A wedding planner", "Ein Hausmeister", "A janitor", "Eine Bürgermeisterin wider Willen", "A reluctant mayor" },
            new[] { "Eine Landärztin", "A country doctor", "Ein Vater nach der Haft", "A father just out of prison", "Ein alter Fischer", "An old fisherman" },
            new[] { "Eine Gerichtsreporterin", "A court reporter", "Ein Nachtportier", "A night porter", "Ein Chirurg", "A surgeon" },
            new[] { "Eine Familie", "A family", "Eine Studentin", "A student", "Eine Nachtschwester", "A night nurse" },
            new[] { "Ein Safeknacker", "A safecracker", "Eine Buchhalterin der Mafia", "A mob accountant", "Ein müder Kommissar", "A tired inspector" },
            new[] { "Eine Buchhändlerin", "A bookseller", "Ein Schlafwagenschaffner", "A sleeping-car attendant", "Ein Pianist", "A pianist" },
            new[] { "Ein Mädchen und ihr Pinguin", "A girl and her penguin", "Ein Zirkuskind", "A circus kid", "Eine Großfamilie", "A big family" },
            new[] { "Eine Kellnerin mit großer Stimme", "A waitress with a big voice", "Ein Steptänzer", "A tap dancer", "Eine Schulband", "A school band" },
            new[] { "Ein junger Leutnant", "A young lieutenant", "Eine Kurierin des Widerstands", "A resistance courier", "Ein General im Exil", "A general in exile" },
            new[] { "Ein alter Marshal", "An old marshal", "Eine Farmerin", "A homesteader", "Eine Bahnräuberin", "A train robber" },
        };
        static readonly string[][] Plots =
        {
            new[] { "muss in einer Nacht durch die ganze Stadt.", "must cross the city in one night.", "jagt einen gestohlenen Geldtransporter.", "hunts a stolen armoured truck.", "bekommt 24 Stunden, um die Unschuld zu beweisen.", "has 24 hours to prove their innocence." },
            new[] { "sucht eine Insel, die auf keiner Karte steht.", "searches for an island on no map.", "folgt einem Tagebuch in den Dschungel.", "follows a diary into the jungle.", "stiehlt den falschen Schatz.", "steals the wrong treasure." },
            new[] { "empfängt ein Signal aus der eigenen Zukunft.", "receives a signal from their own future.", "stößt auf ein leeres Schiff.", "finds an empty ship.", "wehrt sich gegen eine Maschine, die alles weiß.", "fights a machine that knows everything." },
            new[] { "stiehlt ausgerechnet das Ei des letzten Drachen.", "steals the last dragon's egg, of all things.", "muss einen Fluch bis zum Neumond brechen.", "must break a curse before the new moon.", "führt ein Heer aus Märchenfiguren an.", "leads an army of fairy-tale creatures." },
            new[] { "bekommt nach einem Unfall Kräfte, die niemand will.", "gains powers nobody wants after an accident.", "muss die Stadt gegen den eigenen Bruder verteidigen.", "must defend the city against their own brother.", "schließt ein Bündnis mit dem alten Feind.", "allies with an old enemy." },
            new[] { "gerät an einen sehr falschen Koffer.", "ends up with a very wrong suitcase.", "muss ein Wochenende lang so tun, als wäre alles normal.", "must pretend all is normal for a weekend.", "macht aus einer Lüge ein Volksfest.", "turns a lie into a town fair." },
            new[] { "kehrt nach zwanzig Jahren in das Heimatdorf zurück.", "returns to their home village after twenty years.", "kämpft um das Sorgerecht.", "fights for custody.", "schreibt Briefe, die nie ankommen.", "writes letters that never arrive." },
            new[] { "wird Zeuge eines Mordes, den es nie gab.", "witnesses a murder that never happened.", "bekommt jede Nacht denselben Anruf.", "gets the same call every night.", "erkennt das eigene Haus auf einem Tatortfoto.", "recognises their own home in a crime-scene photo." },
            new[] { "zieht in ein Haus, in dem eine Tür zu viel ist.", "moves into a house with one door too many.", "findet eine Kassette ohne Absender.", "finds a tape without a sender.", "hört etwas im Keller mitsingen.", "hears something singing along in the cellar." },
            new[] { "plant den letzten Coup und traut niemandem.", "plans one last job and trusts no one.", "verschwindet mit dem falschen Geld.", "disappears with the wrong money.", "ermittelt gegen die eigene Wache.", "investigates their own precinct." },
            new[] { "verliebt sich über eine falsch zugestellte Karte.", "falls in love over a misdelivered card.", "hat genau einen Sommer.", "has exactly one summer.", "trifft die große Liebe auf der falschen Hochzeit.", "meets the love of their life at the wrong wedding." },
            new[] { "rettet das Weihnachtsfest aus Versehen.", "saves Christmas by accident.", "entdeckt ein Zimmer, das wächst.", "discovers a room that grows.", "reist mit dem Dachboden um die Welt.", "travels the world with the attic." },
            new[] { "singt sich durch eine Stadt, die Musik verboten hat.", "sings through a town that banned music.", "will die Bühne vor dem Abriss retten.", "wants to save the stage from demolition.", "schreibt den Hit, der allen gehört.", "writes the hit that belongs to everyone." },
            new[] { "hält eine Brücke, die niemand mehr braucht.", "holds a bridge nobody needs any more.", "trägt eine Botschaft durch die Front.", "carries a message through the front line.", "steht vor der letzten Schlacht eines Reiches.", "faces the last battle of an empire." },
            new[] { "stellt sich allein gegen die Eisenbahn.", "stands alone against the railroad.", "reitet dem Mann nach, der tot sein sollte.", "rides after a man who should be dead.", "verteidigt die letzte Quelle im Tal.", "defends the last spring in the valley." },
        };

        static Screenplay NewScript(int genre)
        {
            int h = UnityEngine.Random.Range(0, Heroes[genre].Length / 2) * 2, p = UnityEngine.Random.Range(0, Plots[genre].Length / 2) * 2;
            var s = new Screenplay { Id = C.ScriptNext++, Genre = genre, Week = G.Now, Title = MakeTitle(genre), Quality = G.Clamp(54 + G.Gauss() * 15, 12, 97), Commercial = G.Clamp(50 + G.Gauss() * 19, 8, 97) };
            s.LogDe = Heroes[genre][h] + " " + Plots[genre][p]; s.LogEn = Heroes[genre][h + 1] + " " + Plots[genre][p + 1];
            s.Price = ScriptPrice(s);
            return s;
        }

        static double ScriptPrice(Screenplay s) => Math.Round((0.08e6 + 3.6e6 * Math.Pow((s.Quality * 0.55 + s.Commercial * 0.45) / 100.0, 3)) * CpiIdx * Era / 1e3) * 1e3;
        public static string Logline(Screenplay s) => Loc.De ? s.LogDe : s.LogEn;
        public static Screenplay Script(int id) => id < 0 || C == null ? null : C.Scripts.FirstOrDefault(s => s.Id == id);
        public static IEnumerable<Screenplay> MarketScripts() => C.Scripts.Where(s => !s.Owned && !s.Used).OrderByDescending(s => s.Quality + s.Commercial);
        public static IEnumerable<Screenplay> MyScripts(bool ready = false) => C.Scripts.Where(s => s.Owned && !s.Used && (!ready || s.DueWeek <= G.Now)).OrderByDescending(s => s.Quality + s.Commercial);

        public static void RefreshScripts()
        {
            C.Scripts.RemoveAll(s => !s.Owned && G.Now - s.Week > 30 || s.Used && !Adaptations.All.Any(a => a.ScriptId == s.Id && a.Status <= 1));
            for (int i = 0; i < 40 && C.Scripts.Count(s => !s.Owned) < 14; i++)
            {
                // beliebte Genres öfter
                int g = UnityEngine.Random.Range(0, Genres.Length);
                if (G.Chance(GenrePop(g) / 1.4)) { var s = NewScript(g); s.Week -= UnityEngine.Random.Range(0, 12); C.Scripts.Add(s); }
            }
            C.ScriptWeek = G.Now;
        }

        public static string BuyScript(Screenplay s)
        {
            if (!Film.HasStudio) return Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this.");
            if (s == null || s.Owned || s.Used) return Loc.T("Nicht mehr zu haben.", "No longer available.");
            if (!Film.Afford(s.Price)) return Need(s.Price);
            G.Pay(s.Price, Book.MiscExpense, "film.scripts"); F.YearCost += s.Price;
            s.Owned = true;
            return null;
        }

        public static double CommissionCost(int writerId) => Film.Fee(Film.Tal(writerId)) * 0.4;

        /// <summary>Drehbuch in Auftrag geben: Genre, Titel und Autor bestimmst du.</summary>
        public static string Commission(int genre, int writerId, string title)
        {
            if (!Film.HasStudio) return Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this.");
            var w = Film.Tal(writerId);
            if (w == null || !Film.Free(w)) return Loc.T("Wähle jemanden, der gerade frei ist.", "Pick someone who is available.");
            if (InStrike(0)) return Loc.T($"Während des Streiks ({C.StrikeName}) schreibt niemand.", $"Nobody writes during the strike ({C.StrikeName}).");
            double c = CommissionCost(writerId);
            if (!Film.Afford(c)) return Need(c);
            G.Pay(c, Book.MiscExpense, "film.scripts"); F.YearCost += c;
            var s = NewScript(G.Clamp(genre, 0, Genres.Length - 1));
            if (!string.IsNullOrWhiteSpace(title)) s.Title = title.Trim();
            s.Owned = true; s.WriterId = writerId; s.DueWeek = G.Now + UnityEngine.Random.Range(12, 22);
            s.Quality = G.Clamp(w.Skill * 0.8 + 4 + Fit(writerId, s.Genre, false) * 5 + G.Gauss() * 8, 15, 98);
            s.Commercial = G.Clamp(42 + w.Fame * 0.25 + G.Gauss() * 14, 10, 97);
            w.BusyUntil = Math.Max(w.BusyUntil, s.DueWeek);
            C.Scripts.Add(s);
            return null;
        }

        public static double PolishCost(Screenplay s) => 0.45e6 * CpiIdx * Era * (1 + s.Polishes * 0.6);
        public static string Polish(Screenplay s)
        {
            if (s == null || !s.Owned || s.Used || s.DueWeek > G.Now) return Loc.T("Das Drehbuch ist gerade nicht verfügbar.", "The script isn't available right now.");
            if (s.Polishes >= 3) return Loc.T("Noch mehr Überarbeitungen schaden nur.", "More rewrites would only hurt.");
            double c = PolishCost(s);
            if (!Film.Afford(c)) return Need(c);
            G.Pay(c, Book.MiscExpense, "film.scripts"); F.YearCost += c;
            s.Polishes++;
            s.Quality = Math.Min(97, s.Quality + Math.Max(1, (92 - s.Quality) * G.Rand(0.10, 0.24)));
            s.Commercial = G.Clamp(s.Commercial + G.Rand(-2, 7), 5, 97);
            return null;
        }

        // ===================================================================== Filmrechte (Comics, Romane, Spielzeug, Filmreihen …)
        /*
         * Zwei Arten: „drei Filme“ (günstig, mit Beteiligung des Rechteinhabers, läuft nach acht Jahren ohne Film aus) und „für immer“
         * (teuer, ohne Beteiligung, bis du verkaufst). In beiden Fällen gehören die Spielerechte dazu, und die echten Filme zu dieser
         * Marke kommen nicht ins Kino, solange du die Rechte hast.
         */
        public static bool PublicDomain(RealFilms.Prop p) => p.Kind >= 5 && p.Kind != 7 && p.Price <= 0;
        static bool Active(PropRight r) => r.Forever || r.UntilWeek >= G.Now && (r.Films > 0 || Adaptations.All.Any(a => a.PropKey == r.Key && a.Status == 1));
        public static PropRight RightOf(string key) => string.IsNullOrEmpty(key) || C == null ? null : C.PropRights.FirstOrDefault(r => r.Key == key && Active(r));
        public static bool HasProp(string key)
        {
            var p = RealFilms.FindProp(key); if (p == null) return false;
            return PublicDomain(p) && G.Year >= p.From || RightOf(key) != null;
        }
        /// <summary>Darf noch ein Film gedreht werden (Drei-Filme-Verträge zählen herunter)?</summary>
        public static bool CanFilm(string key, int films) { var p = RealFilms.FindProp(key); if (p == null) return false; if (PublicDomain(p)) return true; var r = RightOf(key); return r != null && (r.Forever || r.Films >= films); }

        /// <summary>Nur komplett zu haben: große Reihen von Anfang an, andere Marken, sobald ein Studio sie sich gesichert hat.</summary>
        public static bool OnlyForever(RealFilms.Prop p) => p.To == 0 || G.Year > p.To;
        public static double PropPrice(RealFilms.Prop p) => Math.Round(p.Price * CpiIdx * Era / 1e4) * 1e4;

        public static double ForeverPrice(RealFilms.Prop p)
        {
            double x = p.Price * CpiIdx * Era;
            if (p.To == 0) x *= 1 + RealFilms.Films.Count(f => f.Prop == p.Key && f.Week <= G.Now) * 0.12;      // jeder Erfolg macht die Reihe teurer
            else if (G.Year <= p.To) x *= 4;
            else x *= 14 * Math.Pow(p.Strength / 70.0, 4);                                                      // jetzt sitzt ein großes Studio darauf
            return Math.Round(x / 1e4) * 1e4;
        }

        public static IEnumerable<RealFilms.Prop> PropMarket() => RealFilms.Props.Where(p => !PublicDomain(p) && G.Year >= p.From && !HasProp(p.Key)).OrderByDescending(p => p.Strength);
        /// <summary>Vorlagen ohne eigenen Film. Danach laufen sie als Filmmarke weiter und stehen nur noch dort.</summary>
        public static IEnumerable<RealFilms.Prop> FreshProps() => MyProps().Where(p => (BrandByProp(p.Key)?.Entries ?? 0) == 0 && CanFilm(p.Key, 1));
        public static IEnumerable<RealFilms.Prop> MyProps() => RealFilms.Props.Where(p => HasProp(p.Key)).OrderByDescending(p => PublicDomain(p) ? p.Strength - 100 : p.Strength);

        static FilmBrand Acquire(RealFilms.Prop p, double paid, bool forever)
        {
            C.PropRights.RemoveAll(r => r.Key == p.Key);
            C.PropRights.Add(new PropRight { Key = p.Key, Paid = paid, Forever = forever, Films = 3, FromWeek = G.Now, UntilWeek = G.Now + 8 * 48 });
            var b = BrandByProp(p.Key);
            if (b == null) { b = new FilmBrand { Id = C.BrandNext++, Genre = p.Genre, PropKey = p.Key, Name = p.Name, Strength = p.Strength, Peak = p.Strength }; C.Brands.Add(b); }
            // Angekündigte echte Filme fallen aus, wenn der Dreh noch nicht begonnen hat
            foreach (var u in F.Upcoming.Where(u => u.Real && u.Prop == p.Key && u.ReleaseWeek - G.Now > 40).ToList())
            {
                F.Upcoming.Remove(u); C.RealSeen.Remove(u.Title);
                News.Add(Loc.T($"{u.Studio} stoppt „{u.Title}“ – die Rechte liegen jetzt bei dir.", $"{u.Studio} drops \"{u.Title}\" – the rights are yours now."), News.Market);
            }
            return b;
        }

        public static string BuyProp(RealFilms.Prop p, bool forever)
        {
            if (!Film.HasStudio) return Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this.");
            if (p == null || PublicDomain(p) || G.Year < p.From) return Loc.T("Diese Rechte sind nicht zu haben.", "These rights are not available.");
            var have = RightOf(p.Key);
            if (have != null && (have.Forever || !forever)) return Loc.T("Die Rechte hast du schon.", "You already hold these rights.");
            if (!forever && OnlyForever(p)) return Loc.T("Diese Marke gibt es nur komplett.", "This brand is only sold outright.");
            double c = forever ? ForeverPrice(p) - (have != null ? have.Paid * 0.5 : 0) : PropPrice(p);
            if (!Film.Afford(c)) return Need(c);
            G.Pay(c, Book.PassLicenses, "film.rights"); F.YearCost += c;
            Acquire(p, c + (have?.Paid ?? 0), forever);
            News.Add(forever ? Loc.T($"„{p.Name}“ gehört dir: Film- und Spielerechte für immer ({G.MoneyShort(c)}).", $"\"{p.Name}\" is yours: film and game rights for good ({G.MoneyShort(c)}).")
                             : Loc.T($"Du sicherst dir „{p.Name}“ für drei Filme samt Spielerechten ({G.MoneyShort(c)}).", $"You secure \"{p.Name}\" for three films including game rights ({G.MoneyShort(c)})."), News.Own, G.PlayerId, true);
            return null;
        }

        // ------------------------------------------------------------ Komplettpakete
        public static List<RealFilms.Prop> BundleParts(RealFilms.Bundle b) => RealFilms.Props.Where(p => b.Has(p) && G.Year >= p.From && RightOf(p.Key)?.Forever != true).ToList();
        public static double BundlePrice(RealFilms.Bundle b) { var l = BundleParts(b); return l.Sum(ForeverPrice) * (l.Count >= 6 ? 0.7 : l.Count >= 2 ? 0.85 : 1); }
        public static string BuyBundle(RealFilms.Bundle b)
        {
            if (!Film.HasStudio) return Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this.");
            var l = BundleParts(b); if (l.Count == 0) return Loc.T("Gehört dir schon komplett.", "You already own all of it.");
            double c = BundlePrice(b), sum = l.Sum(ForeverPrice);
            if (!Film.Afford(c)) return Need(c);
            G.Pay(c, Book.PassLicenses, "film.rights"); F.YearCost += c;
            var brands = l.Select(p => Acquire(p, c * ForeverPrice(p) / Math.Max(1, sum), true)).ToList();
            if (b.UniDe != null)
            {
                // Das Universum steht damit schon: Vorfreude und Teamfilme inklusive
                string n = Loc.De ? b.UniDe : b.UniEn;
                var u = F.Universes.FirstOrDefault(x => x.Name == n) ?? F.Universes.FirstOrDefault(x => x.Brands != null && brands.Any(z => x.Brands.Contains(z.Id)));
                if (u == null) { u = new FilmUniverse { Id = F.UniNext++, Name = n }; F.Universes.Add(u); }
                if (u.Brands == null) u.Brands = new List<int>();
                foreach (var x in brands) if (UniverseOfBrand(x.Id) == null) u.Brands.Add(x.Id);
            }
            News.Add(Loc.T($"Paukenschlag: Du kaufst „{b.De}“ für {G.MoneyShort(c)} – {l.Count} Marken mit Film- und Spielerechten, für immer.", $"Bombshell: you buy \"{b.En}\" for {G.MoneyShort(c)} – {l.Count} brands with film and game rights, for good."), News.Own, G.PlayerId, true);
            return null;
        }

        /// <summary>Verkaufswert: Marktpreis, bewegt durch das, was du aus der Marke gemacht hast.</summary>
        public static double PropSale(string key)
        {
            var p = RealFilms.FindProp(key); var r = RightOf(key); if (p == null || r == null || !r.Forever) return 0;
            var b = BrandByProp(key);
            return ForeverPrice(p) * 0.8 * G.Clamp(Math.Pow((b?.Strength ?? p.Strength) / p.Strength, 2), 0.25, 2.5);
        }

        public static string SellProp(string key)
        {
            var p = RealFilms.FindProp(key); var r = RightOf(key);
            if (p == null || r == null || !r.Forever) return Loc.T("Verkaufen lassen sich nur Rechte, die dir für immer gehören.", "Only rights you own outright can be sold.");
            if (Adaptations.All.Any(a => a.PropKey == key && a.Status == 1)) return Loc.T("Dazu läuft noch eine Produktion.", "A production is still running for it.");
            double v = PropSale(key);
            C.PropRights.Remove(r);
            var b = BrandByProp(key); if (b != null) { var u = UniverseOfBrand(b.Id); u?.Brands.Remove(b.Id); }
            G.Earn(v, Book.IpIncome, "film.rights.sale"); F.YearIncome += v;
            News.Add(Loc.T($"Du verkaufst „{p.Name}“ für {G.MoneyShort(v)}. Künftige echte Filme kommen damit wieder ins Kino.", $"You sell \"{p.Name}\" for {G.MoneyShort(v)}. Future real films will come to cinemas again."), News.Own, G.PlayerId, true);
            return null;
        }

        // ===================================================================== Filmmarken
        public static FilmBrand Brand(int id) => id < 0 || C == null ? null : C.Brands.FirstOrDefault(b => b.Id == id);
        public static FilmBrand BrandByProp(string key) => string.IsNullOrEmpty(key) ? null : C.Brands.FirstOrDefault(b => b.PropKey == key);
        public static FilmUniverse UniverseOfBrand(int id) => F.Universes.FirstOrDefault(u => u.Brands != null && u.Brands.Contains(id));
        /// <summary>Filmmarken mit gültigen Rechten: eigene Schöpfungen immer, gekaufte Vorlagen nur solange die Rechte laufen.</summary>
        public static IEnumerable<FilmBrand> UsableBrands() => C.Brands.Where(b => b.PropKey == "" || HasProp(b.PropKey)).OrderByDescending(b => b.Strength);

        static int TeamGroup(string prop) => RealFilms.FindProp(prop)?.Team ?? 0;
        /// <summary>Welche Filmmarken können in einem Teamfilm dazustoßen? Gleiches Universum oder gleiche Comic-Familie.</summary>
        public static IEnumerable<FilmBrand> TeamCandidates(FilmPackage p)
        {
            var main = p.Src == 3 ? Brand(p.BrandId) : p.Src == 2 ? BrandByProp(p.PropKey) : null;
            int group = TeamGroup(p.Src == 2 ? p.PropKey : main?.PropKey);
            var uni = main != null ? UniverseOfBrand(main.Id) : null;
            return UsableBrands().Where(b => (main == null || b.Id != main.Id) && (group > 0 && TeamGroup(b.PropKey) == group || uni != null && uni.Brands.Contains(b.Id)));
        }

        public static double BrandPull(FilmBrand b) => b == null ? 45 : BrandPull(b, b.Line);
        static double BrandPull(FilmBrand b, int line)
        {
            if (b == null) return 45;
            bool fresh = b.Entries > 0 && line != b.Line && LineCount(b, line) == 0;            // Neustart: Ermüdung nur halb, keine Abnutzung
            double s = b.Strength * (b.Entries == 0 ? 0.65 : 1) - b.Fatigue * (fresh ? 0.175 : 0.35) - Wear(b, line);   // ohne eigenen Film zieht der Name nur halb
            return G.Clamp(s, 8, 100);
        }

        /// <summary>Abnutzung langer Reihen ab dem vierten Teil. Eine lange Pause hilft, ein Neustart fängt wieder bei null an.</summary>
        public static double Wear(FilmBrand b) => Wear(b, b.Line);
        static double Wear(FilmBrand b, int line) => Math.Min(40, Math.Max(0, LineCount(b, line) - 3) * 5) * G.Clamp(1 - (G.Now - b.LastWeek - 96) / 384.0, 0.2, 1);

        /// <summary>Zugkraft des Stoffs 0–100: entspricht der Markenstärke bei Spieleverfilmungen.</summary>
        public static double StrengthOf(Adaptation a)
        {
            double s = a.Src == 3 ? BrandPull(Brand(a.BrandId), a.Line) : a.Strength;
            if (a.Src == 2 || a.Src == 1 && a.Part > 1) { var b = Brand(a.BrandId); if (b != null && b.Entries > 0) s = Math.Max(s * 0.8, BrandPull(b, a.Line)); }
            if (a.TeamUp != null && a.TeamUp.Count > 0)
            {
                var t = a.TeamUp.Select(Brand).Where(b => b != null).Select(b => BrandPull(b)).ToList();
                if (t.Count > 0) s = Math.Min(100, Math.Max(s, t.Max()) + t.Sum() * 0.06);
            }
            return G.Clamp(s, 5, 100);
        }

        public static double StrengthOf(FilmPackage p)
        {
            if (p.Src == 0) { double sc = Adaptations.IpScore(G.Game(p.IpId)); return p.Ip2 >= 0 ? Math.Min(100, Math.Max(sc, Adaptations.IpScore(G.Game(p.Ip2))) + 8) : sc; }
            return StrengthOf(Shell(p));
        }

        static Adaptation Shell(FilmPackage p)
        {
            var a = new Adaptation { Original = p.Src != 0, Src = p.Src, BrandId = p.Src == 2 ? BrandByProp(p.PropKey)?.Id ?? -1 : p.Src == 3 ? p.BrandId : -1, PropKey = p.PropKey, TeamUp = p.TeamUp.ToList(), Reboot = Reboots(p), Line = LineOf(p) };
            if (p.Src == 1) { var s = Script(p.ScriptId); a.Strength = s != null ? 22 + s.Commercial * 0.5 : 30; }
            else if (p.Src == 2) a.Strength = RealFilms.FindProp(p.PropKey)?.Strength ?? 30;
            else if (p.Src == 3) a.Strength = BrandPull(Brand(p.BrandId), a.Line);
            return a;
        }

        // ===================================================================== Kosten
        public static bool Animated(FilmPackage p) => p.Format == 1 || p.Format == 3;
        /// <summary>Animationsprojekte laufen in der eigenen Abteilung, solange dort ein Platz frei ist.</summary>
        public static bool InAnimDept(FilmPackage p) => Animated(p) && C.Anim > 0 && AnimRunning + PartsOf(p) <= AnimSlots;
        public static int AnimRunning => Adaptations.All.Count(a => a.Own && a.Status == 1 && a.Dept && !Waits(a));
        static bool UsesVfx(int genre) => genre <= 4 || genre == 13;

        public static double Budget(FilmPackage p)
        {
            double b = Adaptations.BudgetFor(p.Format, 50, null) * (0.85 + StrengthOf(p) / 100.0 * 0.3) * Adaptations.LevelMul[G.Clamp(p.Level, 0, 4)];
            if (p.Genre >= 0) b *= p.Format == 3 ? 0.6 + Gen(p.Genre).Cost * 0.4 : Gen(p.Genre).Cost;
            if (Animated(p)) b *= Styles[G.Clamp(p.Style, 0, Styles.Length - 1)].Cost * (1 - 0.06 * C.Anim) * (p.Style >= 3 ? 1 - 0.12 * EngineTech() : 1);
            else
            {
                b *= Locs[G.Clamp(p.Loc, 0, Locs.Length - 1)].Cost;
                if (UsesVfx(p.Genre)) b *= 1 - 0.05 * C.Vfx;
            }
            if (p.Premium) b *= 1.05;
            if (p.Dub) b *= 1.02;
            b *= CostShare(PartsOf(p)) * TimeCost(p);
            return Math.Round(b / 1e4) * 1e4;
        }

        public static TalentDeal DealOf(int id) => id < 0 || C == null ? null : C.Deals.FirstOrDefault(d => d.TalentId == id && d.Used < d.Films && d.UntilWeek >= G.Now);

        /// <summary>Gage: <paramref name="kind"/> −1 Regie, Drehbuch, Musik, Produktion; 0 Haupt-, 1 Nebenrolle, 2 Gastauftritt.</summary>
        public static double FeeOf(int id, int kind, bool voice = false)
        {
            var t = Film.Tal(id); if (t == null) return 0;
            var d = DealOf(id);
            double f = d != null ? d.Fee : Film.Fee(t);
            if (C.Boss.TalentId == id) f *= 0.3;                       // steht schon auf der Gehaltsliste
            else if (BossT() != null) f *= 1 - 0.06 * BossT().Fame / 100.0;   // ein großer Name an der Spitze öffnet Türen
            if (kind == 1) f *= 0.35; else if (kind == 2) f *= 0.07;
            if (voice && kind >= 0) f *= 0.4;
            return Math.Round(f / 1e3) * 1e3;
        }

        public static double WriterFee(FilmPackage p)
        {
            double f = FeeOf(p.Writer, -1);
            var s = p.Src == 1 ? Script(p.ScriptId) : null;
            return s != null && s.WriterId >= 0 && s.WriterId == p.Writer ? f * 0.5 : f;   // Auftragsdrehbuch ist schon angezahlt
        }

        public static double CastFees(FilmPackage p) => p.Cast.Sum(c => FeeOf(c.Id, c.Kind, Animated(p)));
        /// <summary>Alle Darsteller zusammen, bei Filmen am Stück für alle Teile.</summary>
        public static double CastTotal(FilmPackage p) => CastFees(p) * FeeScale(p) * PartsOf(p) * FeeShare(PartsOf(p));
        public static double Fees(FilmPackage p) => (FeeOf(p.Director, -1) + WriterFee(p) + FeeOf(p.Composer, -1) + FeeOf(p.Producer, -1) + CastFees(p)) * PartsOf(p) * FeeShare(PartsOf(p)) * FeeScale(p);
        /// <summary>Serien zahlen pro Kopf weniger als das Kino.</summary>
        public static double FeeScale(FilmPackage p) => p.Format >= 2 ? 0.6 : 1;
        public static double ScriptCost(FilmPackage p) { var s = p.Src == 1 ? Script(p.ScriptId) : null; return s != null && !s.Owned ? s.Price : 0; }
        /// <summary>Sofort fällig: dein Anteil an Gagen und 30 % des Budgets, dazu ein noch nicht gekauftes Drehbuch.</summary>
        public static double Upfront(FilmPackage p) => (Fees(p) + Budget(p) * 0.3 * PartsOf(p)) * (1 - p.CoShare) + ScriptCost(p);
        public static double Total(FilmPackage p) { double b = Budget(p) * PartsOf(p); return (b + Fees(p) + (p.Format <= 1 ? b * MktPct(p.Mkt) : 0)) * (1 - p.CoShare) + ScriptCost(p); }

        public const int MaxLead = 6, MaxSupport = 12, MaxCameo = 8;
        public static int Count(FilmPackage p, int kind) => p.Cast.Count(c => c.Kind == kind);

        // ===================================================================== Bauen
        public static string DefaultTitle(FilmPackage p)
        {
            if (p.Src == 1) return Script(p.ScriptId)?.Title ?? "";
            if (p.Src == 2) return RealFilms.FindProp(p.PropKey)?.Name ?? "";
            if (Reboots(p) && p.TeamUp.Count == 0) return RebootTitle(p);
            var prev = p.PrevId >= 0 && p.TeamUp.Count == 0 && p.Format <= 1 && (p.Src == 0 || p.Src == 3) ? Adaptations.Get(p.PrevId) : null;
            if (prev != null && Adaptations.IsFilm(prev)) return SequelTitle(p, prev);
            if (p.Src == 3)
            {
                var b = Brand(p.BrandId); if (b == null) return "";
                return p.TeamUp.Count > 0 ? b.Name + ": " + Loc.T("Vereint", "United") : b.Entries > 0 ? b.Name + " " + (b.Entries + 1) : b.Name;
            }
            var ip = G.Game(p.IpId); return ip ? ip.GetIpName() + (p.Format <= 1 ? "" : Loc.T(" – Die Serie", ": The Series")) : "";
        }

        public static int DefaultGenre(FilmPackage p) => p.Src == 1 ? Script(p.ScriptId)?.Genre ?? 0 : p.Src == 2 ? RealFilms.FindProp(p.PropKey)?.Genre ?? 0 : p.Src == 3 ? Brand(p.BrandId)?.Genre ?? 0 : 0;

        static int Weeks(FilmPackage p)
        {
            int w = p.Format == 0 ? UnityEngine.Random.Range(48, 72) + p.Level * 16 : p.Format == 1 ? UnityEngine.Random.Range(92, 128) + p.Level * 8 : p.Format == 2 ? UnityEngine.Random.Range(48, 72) : UnityEngine.Random.Range(44, 64);
            if (Animated(p)) w = (int)(w * (1 - 0.06 * C.Anim));
            return w;
        }
        /// <summary>Übliche Dauer, für Termine in der Planung.</summary>
        static int MidWeeks(FilmPackage p) => p.Format == 1 ? (int)((110 + p.Level * 8) * (1 - 0.06 * C.Anim)) : p.Format == 3 ? (int)(54 * (1 - 0.06 * C.Anim)) : p.Format == 2 ? 60 : 60 + p.Level * 16;

        static Adaptation Make(FilmPackage p)
        {
            var a = Shell(p);
            var prop = p.Src == 2 ? RealFilms.FindProp(p.PropKey) : p.Src == 3 ? RealFilms.FindProp(Brand(p.BrandId)?.PropKey) : null;
            var ip = p.Src == 0 ? G.Game(p.IpId) : null;
            var sp = p.Src == 1 ? Script(p.ScriptId) : null;
            var br = Brand(a.BrandId);
            a.Ver = 112; a.Own = true; a.Partner = Film.StudioName; a.Format = p.Format; a.Control = 3; a.Status = 1; a.StartWeek = G.Now; a.PitchWeek = G.Now; a.Answered = true;
            a.IpGameId = ip ? ip.myID : br != null && br.Games.Count > 0 ? br.Games[0] : -1;
            a.IpName = ip ? ip.GetIpName() : br?.Name ?? prop?.Name ?? sp?.Title ?? p.Title;
            a.Foreign = ip && ip.ownerID != G.PlayerId; a.OwnerId = a.Foreign ? ip.ownerID : -1;
            a.Title = string.IsNullOrWhiteSpace(p.Title) ? DefaultTitle(p) : p.Title.Trim();
            a.Genre = p.Genre < 0 ? DefaultGenre(p) : p.Genre; a.ScriptId = p.ScriptId;
            a.PropKey = prop?.Key ?? ""; a.Royalty = prop != null && !PublicDomain(prop) && RightOf(prop.Key)?.Forever != true ? prop.Royalty : 0;
            a.Script = sp?.Quality ?? 50; a.BudgetLevel = p.Level; a.Budget = Budget(p);
            int n = PartsOf(p); if (n > 1) { a.Parts = n; a.Part = 1; a.Plan = true; a.SetName = a.Title; }
            a.Thrift = CostShare(n) * TimeCost(p); Window(a, Schedule(p)[0]); if (a.Reboot) a.ReleaseWeek = Schedule(p)[0].Week;   // der Abstand zum letzten Film zählt
            a.Fidelity = p.Fidelity; a.Tone = p.Tone; a.UniverseId = p.Src == 0 ? p.UniverseId : br != null ? UniverseOfBrand(br.Id)?.Id ?? -1 : -1; a.IpGameId2 = p.Src == 0 ? p.Ip2 : -1;
            a.Director = p.Director; a.Writer = p.Writer; a.Composer = p.Composer; a.Producer = p.Producer;
            bool voice = Animated(p);
            a.Cast = p.Cast.Select(c => new CastSlot { Id = c.Id, Kind = c.Kind, Fee = FeeOf(c.Id, c.Kind, voice) * FeeScale(p) * FeeShare(n) }).OrderBy(c => c.Kind).ThenByDescending(c => Film.Tal(c.Id)?.Fame ?? 0).ToList();
            a.Star = a.Cast.Count > 0 && a.Cast[0].Kind == 0 ? a.Cast[0].Id : -1;
            a.Mkt = p.Mkt; a.Loc = p.Loc; a.Style = p.Style; a.China = G.Year >= ChinaFrom ? p.China : 0; a.Premium = p.Premium; a.Dub = p.Dub;
            a.CoName = p.CoShare > 0 ? p.CoName : ""; a.CoShare = p.CoShare; a.CoReach = p.CoShare > 0 ? CoReach(p.CoName) : 0;
            a.Dept = InAnimDept(p);
            return a;
        }

        /// <summary>Zeitfenster der Planung auf den Film übertragen.</summary>
        static void Window(Adaptation a, StartSlot s) { a.PlanWeek = s.Fixed ? s.Week : -1; a.Pace = s.Pace; a.Slack = s.Slack; a.Usual = s.Fixed ? s.Usual : 0; }

        public static string Check(FilmPackage p)
        {
            if (!On) return Loc.T("Das ausgebaute Filmstudio ist aus.", "The extended film studio is off.");
            if (!Film.HasStudio) return Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this.");
            if (p.Src == 0)
            {
                var ip = G.Game(p.IpId);
                if (!ip) return Loc.T("Wähle eine Spielmarke.", "Pick a game brand.");
                if (ip.ownerID != G.PlayerId && !Film.HasRights(ip.myID)) return Loc.T("Für fremde Marken brauchst du erst die Filmrechte.", "You need the film rights for other companies' brands first.");
                if (G.Year < Adaptations.FormatFrom[p.Format]) return Loc.T($"{Adaptations.FormatName(p.Format)} gibt es für Spielmarken erst ab {Adaptations.FormatFrom[p.Format]}.", $"{Adaptations.FormatName(p.Format)} for game brands only from {Adaptations.FormatFrom[p.Format]}.");
                if (M.Adaptations.Where(a => a.IpGameId == ip.myID && a.Status <= 1).Select(a => a.Plan ? SetId(a) : a.Id).Distinct().Count() >= 2) return Loc.T("Für diese Marke laufen schon zwei Projekte.", "Two projects are already running for this brand.");
            }
            if (p.Src == 0 && p.UniverseId >= 0)
            {
                var u = Film.Uni(p.UniverseId);
                if (u == null || !u.Ips.Contains(p.IpId)) return Loc.T("Die Marke gehört nicht zu diesem Universum.", "The brand isn't part of this universe.");
                if (p.Ip2 >= 0 && (p.Ip2 == p.IpId || !u.Ips.Contains(p.Ip2) || !Adaptations.All.Any(a => a.Status == 2 && a.UniverseId == u.Id && a.IpGameId == p.Ip2))) return Loc.T("Die zweite Marke braucht erst eine eigene Verfilmung im Universum.", "The second brand needs its own released adaptation in the universe first.");
            }
            if (p.Src == 1) { var s = Script(p.ScriptId); if (s == null || s.Used) return Loc.T("Wähle ein Drehbuch.", "Pick a script."); if (s.DueWeek > G.Now) return Loc.T($"Das Drehbuch ist erst {G.DateOf(s.DueWeek)} fertig.", $"The script is only finished {G.DateOf(s.DueWeek)}."); }
            if (p.Src == 2 && (BrandByProp(p.PropKey)?.Entries ?? 0) == 0 && Adaptations.All.Any(a => a.Own && a.Status == 1 && a.PropKey == p.PropKey)) return Loc.T("Der erste Film dazu entsteht gerade – danach geht es mit Fortsetzungen weiter.", "The first film for it is being made – sequels come after that.");
            if (p.Src == 2 && !HasProp(p.PropKey)) return Loc.T("Du brauchst erst die Filmrechte an der Vorlage.", "You need the film rights to the source first.");
            string pk = p.Src == 2 ? p.PropKey : p.Src == 3 ? Brand(p.BrandId)?.PropKey ?? "" : "";
            if (pk != "" && !CanFilm(pk, PartsOf(p))) return PartsOf(p) > 1 && CanFilm(pk, 1) ? Loc.T($"Dein Vertrag reicht nicht für {PartsOf(p)} Filme – plane weniger Teile oder kaufe die Rechte für immer.", $"Your deal doesn't cover {PartsOf(p)} films – plan fewer parts or buy the rights outright.") : Loc.T("Dein Vertrag erlaubt keinen weiteren Film – kaufe die Rechte neu oder für immer.", "Your deal doesn't allow another film – buy the rights again or outright.");
            if (p.Src == 3 && !UsableBrands().Any(b => b.Id == p.BrandId)) return Loc.T("Wähle eine deiner Filmmarken.", "Pick one of your film brands.");
            int need = PartsOf(p);
            if (!InAnimDept(p) && Film.OwnRunning + need > Film.Capacity) return NoRoom(need);
            if (p.Director < 0 || p.Writer < 0) return Loc.T("Es fehlen noch Regie und Drehbuch.", "Director and writer are still missing.");
            if (!Film.Free(Film.Tal(p.Director))) return Loc.T($"{Film.TalName(p.Director)} ist gerade gebunden.", $"{Film.TalName(p.Director)} is currently booked.");
            if (!Film.Free(Film.Tal(p.Writer)) && Script(p.ScriptId)?.WriterId != p.Writer) return Loc.T($"{Film.TalName(p.Writer)} ist gerade gebunden.", $"{Film.TalName(p.Writer)} is currently booked.");
            foreach (var c in p.Cast.Where(c => c.Kind == 0)) if (!Film.Free(Film.Tal(c.Id))) return Loc.T($"{Film.TalName(c.Id)} dreht gerade etwas anderes.", $"{Film.TalName(c.Id)} is filming something else.");
            if (!Animated(p) && p.Cast.All(c => c.Kind != 0)) return Loc.T("Mindestens eine Hauptrolle muss besetzt sein.", "At least one lead must be cast.");
            if (Animated(p) ? !StyleOk(p.Style) : !LocOk(p.Loc, out _)) return Loc.T("Drehort oder Stil ist noch nicht verfügbar.", "Location or style isn't available yet.");
            if (InStrike(1) && !Animated(p)) return Loc.T($"Wegen des Streiks ({C.StrikeName}) kann kein Dreh beginnen.", $"No shoot can start because of the strike ({C.StrikeName}).");
            double up = Upfront(p);
            if (!Film.Afford(up)) return Need(up);
            return null;
        }

        public static string Start(FilmPackage p)
        {
            string e = Check(p); if (e != null) return e;
            var sp = p.Src == 1 ? Script(p.ScriptId) : null;
            int n = PartsOf(p), weeks = 0; double fees = Fees(p) / n; var plan = Schedule(p);
            var films = Enumerable.Range(0, n).Select(_ => Make(p)).ToList(); var a = films[0];   // erst alle anlegen: freie Plätze zählen für die ganze Reihe
            if (sp != null) { if (!sp.Owned) { string be = BuyScript(sp); if (be != null) return be; } sp.Used = true; }
            foreach (int id in Film.PeopleOf(a)) { var d = DealOf(id); if (d != null) d.Used = Math.Min(d.Films, d.Used + n); }
            var right = RightOf(a.PropKey); if (right != null && !right.Forever) right.Films -= n;
            string coTxt = a.CoShare > 0 ? Loc.T($", {G.Pct(a.CoShare, 0)} von {a.CoName}", $", {G.Pct(a.CoShare, 0)} from {a.CoName}") : "";
            for (int i = 0; i < n; i++)
            {
                var x = films[i]; x.Id = M.NextId++; if (x.Line == NewLine) { x.Line = a.Id; x.Reboot = i == 0; }   // alle Teile gehören zur neuen Reihe
                Window(x, plan[i]);
                if (i == 0)
                {
                    weeks = Weeks(p); if (plan.Any(s => s.Fixed)) weeks = plan[0].Fixed ? MidWeeks(p) : Math.Min(weeks, MidWeeks(p));      // feste Termine dahinter sollen halten
                    x.ReleaseWeek = plan[0].Fixed ? plan[0].Week : G.Now + weeks + MoreShoot * (n - 1);
                }
                else { x.PartOf = a.Id; x.ReleaseWeek = plan[i].Fixed ? plan[i].Week : films[i - 1].ReleaseWeek + PartGap; }
                if (n > 1) { x.Part = i + 1; x.Title = PartTitle(p, x.SetName, i + 1); x.ShootEnd = G.Now + ShootWeeks(weeks, n, plan[0].Pace); }
                Adaptations.OwnCost(x, fees, "film.talent");
                Adaptations.OwnCost(x, x.Budget * 0.3, "film.budget");
                M.Adaptations.Add(x); Film.Bind(x); if (i == 0) PlanTight(x);
                x.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Produktion gestartet ({Adaptations.LevelName(x.BudgetLevel)}, Budget {G.MoneyShort(x.Budget)}{coTxt}), Start geplant {G.MonthYear(x.ReleaseWeek)}", $"production started ({Adaptations.LevelName(x.BudgetLevel)}, budget {G.MoneyShort(x.Budget)}{coTxt}), release planned {G.MonthYear(x.ReleaseWeek)}"));
                if (n > 1) x.Log.Add(G.MonthYear(G.Now) + ": " + Loc.T($"Alle {n} Teile werden am Stück gedreht, etwa bis {G.MonthYear(x.ShootEnd)}", $"all {n} parts are shot back to back, until about {G.MonthYear(x.ShootEnd)}"));
                x.Log.Add(G.MonthYear(G.Now) + ": " + Adaptations.TeamLine(x));
            }
            var names = a.Cast.Where(c => c.Kind == 0).Take(3).Select(c => Film.TalName(c.Id)).ToList();
            string who = names.Count > 0 ? Loc.T(" mit ", " with ") + string.Join(", ", names) : "";
            if (a.Reboot)
            {
                var ripe = RipeFor(a); string nt = (ripe?.OldCast == true ? Loc.T($"Neustart von „{a.IpName}“: neue Geschichte mit bekannten Gesichtern.", $"Reboot of \"{a.IpName}\": new story with familiar faces.") : Loc.T($"Neustart von „{a.IpName}“: neue Besetzung, neue Geschichte.", $"Reboot of \"{a.IpName}\": new cast, new story.")) + (ripe == null || ripe.OldCast && ripe.Over >= 0 ? "" : ripe.Over < 0 ? Loc.T($" Viele Fans finden das zu früh, „{ripe.Last.Title}“ ist noch nicht lange her.", $" Many fans think it's too soon after \"{ripe.Last.Title}\".") : Loc.T(" Die Fans sind gespannt.", " Fans are curious."));
                a.Log.Add(G.MonthYear(G.Now) + ": " + nt); News.Add(nt, News.Own, G.PlayerId);
            }
            if (n > 1) News.Add(Loc.T($"{Film.StudioName} dreht „{a.SetName}“ in {n} Teilen am Stück ({GenreName(a.Genre)}){who}. Regie: {Film.TalName(a.Director)}. Die Fans freuen sich, dass es von Anfang an einen Plan gibt. Teil 1 soll {G.MonthYear(a.ReleaseWeek)} starten.", $"{Film.StudioName} shoots \"{a.SetName}\" in {n} parts back to back ({GenreName(a.Genre)}){who}. Directed by {Film.TalName(a.Director)}. Fans are glad there is a plan from the start. Part one is due {G.MonthYear(a.ReleaseWeek)}."), News.Own, G.PlayerId, true);
            else News.Add(Loc.T($"{Film.StudioName} dreht „{a.Title}“ ({GenreName(a.Genre)}){who}. Regie: {Film.TalName(a.Director)}. Start geplant für {G.MonthYear(a.ReleaseWeek)}.", $"{Film.StudioName} shoots \"{a.Title}\" ({GenreName(a.Genre)}){who}. Directed by {Film.TalName(a.Director)}. Planned release {G.MonthYear(a.ReleaseWeek)}."), News.Own, G.PlayerId, true);
            return null;
        }

        /// <summary>Nächste Staffel einer eigenen Serie: Besetzung, Genre, Sender und Koproduktion übernehmen.</summary>
        public static void CopySeason(Adaptation from, Adaptation to)
        {
            to.Original = from.Original; to.Src = from.Src; to.Genre = from.Genre; to.BrandId = from.BrandId; to.PropKey = from.PropKey; to.Strength = from.Strength; to.Script = from.Script; to.Royalty = from.Royalty;
            to.Line = from.Line;   // eine weitere Staffel gehört zur selben Reihe
            to.Composer = from.Composer; to.Producer = from.Producer; to.Mkt = from.Mkt; to.Loc = from.Loc; to.Style = from.Style; to.Dub = from.Dub; to.China = from.China;
            to.CoName = from.CoName; to.CoShare = from.CoShare; to.CoReach = from.CoReach;
            if (from.Cast != null) to.Cast = from.Cast.Where(c => Film.Tal(c.Id) != null && (c.Kind > 0 || Film.Free(Film.Tal(c.Id)))).Select(c => new CastSlot { Id = c.Id, Kind = c.Kind, Fee = FeeOf(c.Id, c.Kind, from.Format == 3) }).ToList();
            if (to.Star < 0 && to.Cast.Any(c => c.Kind == 0)) to.Star = to.Cast.First(c => c.Kind == 0).Id;
            to.Dept = from.Dept && AnimRunning < AnimSlots;
            if (from.Genre >= 0) to.ReleaseWeek = G.Now + (from.Format == 3 ? UnityEngine.Random.Range(40, 56) : UnityEngine.Random.Range(44, 64));
        }

        // ===================================================================== Qualität und Reichweite
        /// <summary>Grundniveau von Filmen ohne Spielvorlage: Drehbuch und Genre entscheiden.</summary>
        public static double BaseQuality(Adaptation a, List<Part> t = null)
        {
            double b = Part.Add(t, "base", 34.5);
            if (a.Src == 1) b += Part.Add(t, "script", (a.Script - 50) * 0.24, Loc.T($"Qualität {a.Script:0}", $"quality {a.Script:0}"));
            else if (a.Src == 2)
            {
                var p = RealFilms.FindProp(a.PropKey);
                b += Part.Add(t, "prop", p == null ? 0 : p.Kind == 0 ? (G.YearF < 2000 ? -4 : 1) : p.Kind == 2 || p.Kind == 5 ? 4 : p.Kind == 6 ? 3 : p.Kind == 3 || p.Kind == 4 ? -3 : 0,
                    p == null ? null : p.Kind == 0 && G.YearF < 2000 ? Loc.T("Comics nimmt die Kritik vor 2000 nicht ernst", "critics don't take comics seriously before 2000") : RealFilms.KindName(p.Kind));
            }
            else if (a.Src == 3 && !a.Reboot) { var br = Brand(a.BrandId); int n = br == null ? 0 : LineCount(br, a.Line); double wear = br == null ? 0 : Wear(br, a.Line); if (br != null) b += Part.Add(t, "sequel", (a.Plan && a.Part > 1 ? 0 : -1.5) - wear * 0.3, Loc.T($"{n} Film(e) bisher", $"{n} film(s) so far") + (wear >= 5 ? Loc.T(", nutzt sich ab", ", wearing out") : "")); }   // Fortsetzungen haben es schwerer
            return b + Part.Add(t, "genre", Gen(a.Genre).Critic, GenreName(a.Genre));
        }

        /// <summary>Streuung des Ergebnisses: gute Produzenten und ein erfahrener Chef machen Filme berechenbarer.</summary>
        public static double Spread(Adaptation a)
        {
            double s = a.Original ? 12.5 : 13;
            var p = Film.Tal(a.Producer); if (p != null) s *= 1 - 0.18 * p.Skill / 100.0;
            var b = BossT(); if (b != null) s *= 1 - 0.10 * b.Skill / 100.0;
            return s;
        }

        static double Chemistry(Adaptation a)
        {
            var l = a.Cast.Where(c => c.Kind == 0).Select(c => c.Id).Take(5).ToList();
            if (l.Count < 2) return 0;
            double s = 0; int n = 0;
            var past = Adaptations.All.Where(x => x.Status == 2 && x.Audience >= 70 && x.Cast != null && x.Cast.Count > 1).ToList();
            for (int i = 0; i < l.Count; i++)
                for (int j = i + 1; j < l.Count; j++)
                {
                    int h = (Math.Min(l[i], l[j]) * 7919 + Math.Max(l[i], l[j]) * 104729) & 0xffff;
                    bool crew = RealTalents.SameGroup(Film.Tal(l[i])?.Key, Film.Tal(l[j])?.Key);   // eingespielte Truppe: immer im guten Bereich
                    s += (crew ? 0.75 + h % 100 / 400.0 : h % 100 / 50.0 - 1) + Math.Min(2, past.Count(x => x.Cast.Any(c => c.Id == l[i]) && x.Cast.Any(c => c.Id == l[j])));
                    n++;
                }
            return G.Clamp(s / n * 1.8, -2, 3.5);
        }
        public static string ChemistryText(FilmPackage p)
        {
            double c = Chemistry(Make(p));
            return Count(p, 0) < 2 ? "–" : c >= 1.2 ? Loc.T("knistert", "sparks fly") : c >= 0.2 ? Loc.T("stimmt", "good") : c > -0.8 ? Loc.T("neutral", "neutral") : Loc.T("schwierig", "difficult");
        }

        static string FitText(double fit) => fit > 0 ? Loc.T("passt zum Genre", "fits the genre") : fit < 0 ? Loc.T("fremdes Fach", "off genre") : null;

        public static double ExtraQ(Adaptation a, List<Part> t = null)
        {
            if (a.Genre < 0) return BossQ(a, t);
            double rq = RebootEffect(a, false, t);
            bool anim = a.Format == 1 || a.Format == 3;
            double q = a.Original ? 0 : Part.Add(t, "base", -10);   // Spielmarken: der alte Fluch bleibt, bis die Zeiten besser werden
            q += TimePart(a, t, 1);
            if (a.Cast.Count > 0)
            {
                double w = 0, s = 0;
                foreach (var c in a.Cast) { double k = c.Kind == 0 ? 1 : c.Kind == 1 ? 0.45 : 0.05; w += k; s += k * (Film.Tal(c.Id)?.Skill ?? 50); }
                q += Part.Add(t, "cast", (s / w - 60) * 0.07, Loc.T($"Können im Schnitt {s / w:0}", $"average skill {s / w:0}")) + Part.Add(t, "cast", Math.Min(2, a.Cast.Count(c => c.Kind == 1) * 0.25));
                var leads = a.Cast.Where(c => c.Kind == 0).ToList();
                if (leads.Count > 0) { double lf = leads.Average(c => Fit(c.Id, a.Genre, anim)); q += Part.Add(t, "cast", lf * 1.5, FitText(lf)); }
                q += Part.Add(t, "chem", Chemistry(a));
            }
            else if (!anim) q += Part.Add(t, "cast", -2, Loc.T("niemand besetzt", "nobody cast"));
            double fd = Fit(a.Director, a.Genre, anim);
            if (anim && !Film.TagsOf(Film.Tal(a.Director)).Contains("V")) fd = -1.2;            // Animation ist ein eigenes Handwerk
            q += Part.Add(t, "dir", fd * 2.5, fd < -1 ? Loc.T("kann keine Animation", "no animation experience") : FitText(fd));
            { double fw = Fit(a.Writer, a.Genre, anim); q += Part.Add(t, "writer", fw * 1.5, FitText(fw)); }
            var m = Film.Tal(a.Composer); q += m != null ? Part.Add(t, "music", (m.Skill - 55) * 0.05 + Fit(a.Composer, a.Genre, anim) * 0.5, Loc.T($"{m.Name}, Können {m.Skill:0}", $"{m.Name}, skill {m.Skill:0}")) : Part.Add(t, "music", -1, Loc.T("niemand besetzt", "nobody assigned"));
            var p = Film.Tal(a.Producer); q += p != null ? Part.Add(t, "prod", (p.Skill - 55) * 0.05 + Fit(a.Producer, a.Genre, anim) * 0.5, Loc.T($"{p.Name}, Können {p.Skill:0}", $"{p.Name}, skill {p.Skill:0}")) : Part.Add(t, "prod", 0, Loc.T("niemand besetzt", "nobody assigned"));
            if (anim)
            {
                q += Part.Add(t, "dept", C.Anim * 1.2 + C.AnimXp * 0.05, C.Anim > 0 ? Loc.T($"Animation Stufe {C.Anim}, Erfahrung {C.AnimXp:0}", $"animation level {C.Anim}, experience {C.AnimXp:0}") : Loc.T("keine Animationsabteilung", "no animation department"));
                var h = Film.Tal(C.AnimHead); if (h != null && C.Anim > 0) q += Part.Add(t, "dept", (h.Skill - 55) * 0.05, Loc.T($"Leitung {h.Name}", $"led by {h.Name}"));
                if (a.Style >= 3) q += Part.Add(t, "dept", EngineTech() * 2, Loc.T("eigene Engine", "own engine"));
            }
            else
            {
                var l = Locs[G.Clamp(a.Loc, 0, Locs.Length - 1)];
                q += Part.Add(t, "loc", l.Q + (l.Good.Contains(a.Genre) ? 1.5 : 0), LocName(a.Loc) + (l.Good.Contains(a.Genre) ? ", " + FitText(1) : ""));
                if (UsesVfx(a.Genre)) q += Part.Add(t, "dept", C.Vfx * 1.0 + C.VfxXp * 0.03, C.Vfx > 0 ? Loc.T($"Effekte Stufe {C.Vfx}, Erfahrung {C.VfxXp:0}", $"effects level {C.Vfx}, experience {C.VfxXp:0}") : Loc.T("kein Effektstudio", "no effects studio"));
            }
            return q + rq + BossQ(a, t);
        }

        static double BossQ(Adaptation a, List<Part> t = null)
        {
            var b = BossT(); if (b == null) return Part.Add(t, "boss", 0, Loc.T("kein Studiochef", "no studio head"));
            return Part.Add(t, "boss", G.Clamp((b.Skill - 55) * 0.06, 0, 2.6) + (a.Genre >= 0 && Fit(C.Boss.TalentId, a.Genre, a.Format == 1 || a.Format == 3) > 0 ? 1 : 0), Loc.T($"{b.Name}, Können {b.Skill:0}", $"{b.Name}, skill {b.Skill:0}"));
        }

        public static double ExtraA(Adaptation a, List<Part> t = null)
        {
            if (a.Genre < 0) return 0;
            double r = 0;
            if (a.Genre == 5 || a.Genre == 11 || a.Genre == 4 || a.Genre == 0) r += Part.Add(t, "genre", 3, GenreName(a.Genre));     // Publikumsgenres
            if (a.Genre == 6 || a.Genre == 13) r += Part.Add(t, "genre", -1, GenreName(a.Genre));
            if (a.Src == 1) { double cm = Script(a.ScriptId)?.Commercial ?? 50; r += Part.Add(t, "script", (cm - 50) * 0.06, Loc.T($"Publikumsnähe {cm:0}", $"audience appeal {cm:0}")); }
            r += Part.Add(t, "chem", Chemistry(a));
            var b = Brand(a.BrandId);
            r += RebootEffect(a, true, t);
            if (b != null && b.Entries > 0 && !a.Reboot && !Fresh(a, b) && (a.Src != 1 || a.Part > 1)) { var stars = StarsOf(b, a.Line); bool back = Returning(a, stars) >= 0.5; r += Part.Add(t, "return", back ? 4 : stars.Count > 0 ? -5 : 0, back ? Loc.T("ist wieder dabei", "is back") : Loc.T("wurde umbesetzt", "was recast")); }
            r += Trust(a, t) + TimePart(a, t, 0.5);
            if (a.TeamUp != null && a.TeamUp.Count > 0) r += Part.Add(t, "team", 2);
            var m = Film.Tal(a.Composer); if (m != null) r += Part.Add(t, "music", (m.Fame - 50) * 0.03, Loc.T($"{m.Name}: bekannt {m.Fame:0}", $"{m.Name}: fame {m.Fame:0}"));
            return r;
        }

        /// <summary>Anteil der Stammbesetzung, der wieder dabei ist (Umbesetzungen ärgern Fans).</summary>
        static double Returning(Adaptation a, List<int> stars) => stars.Count == 0 ? 1 : stars.Count(id => a.Cast.Any(c => c.Id == id)) / (double)stars.Count;

        public static double ReachMul(Adaptation a, List<Part> t = null)
        {
            double r = Part.Mul(t, "mkt", MktReach[G.Clamp(a.Mkt, 0, 4)], MktName(a.Mkt));
            if (a.Genre < 0) return r;
            var g = Gen(a.Genre);
            r *= Part.Mul(t, "genre", g.Mult * GenrePop(a.Genre), GenreName(a.Genre)) * 0.71 * (a.BudgetLevel == 0 ? 1.35 : a.BudgetLevel == 1 ? 1.12 : 1);   // kleine Filme holen im Verhältnis zum Budget mehr heraus
            if (a.Premium) r *= Part.Mul(t, "premium", UsesVfx(a.Genre) || a.Format == 1 ? 1.10 : 1.02, PremiumName());
            if (a.Format == 1 || a.Format == 3)
            {
                r *= Part.Mul(t, "style", Lerp(Styles[G.Clamp(a.Style, 0, Styles.Length - 1)].Pop, G.YearF), StyleName(a.Style));
                if (a.Style == 3 && G.Year <= 1996 && !Adaptations.All.Any(x => x != a && x.Status == 2 && x.Style == 3 && x.Format == 1)) r *= Part.Mul(t, "style", 1.2, Loc.T("eine der ersten ihrer Art", "one of the first of its kind"));   // eine der ersten ihrer Art
            }
            r *= Part.Mul(t, "team", 1 + TeamBonus(a));
            if (a.FestWin) r *= 1.08;
            r *= Part.Mul(t, "dist", 1 + C.Dist * 0.05, Loc.T($"Verleih Stufe {C.Dist}", $"distribution level {C.Dist}"));
            return r * Part.Mul(t, "regions", RegionShares(a).Sum());
        }

        /// <summary>Avengers-Prinzip: Jede Figur mit eigenem Film zieht deutlich mehr Zuschauer in den Teamfilm als eine unbekannte.</summary>
        public static double TeamBonus(Adaptation a) => a.TeamUp == null ? 0 : Math.Min(0.5, a.TeamUp.Sum(id => (Brand(id)?.Entries ?? 0) > 0 ? 0.09 : 0.02));

        public static double SoundBonus(Adaptation a)
        {
            var m = Film.Tal(a.Composer);
            return (m != null ? G.Clamp((m.Skill * 0.5 + m.Fame * 0.5 - 45) / 100.0, 0, 0.5) * 0.7 : 0) + (a.Genre == 12 ? 0.25 : 0);
        }

        public static double MerchFactor(Adaptation a) => (a.Genre < 0 || !a.Original ? 1 : Gen(a.Genre).Merch) * (1 - a.CoShare) * (a.Royalty > 0 ? 0.6 : 1);

        /// <summary>Tagesform einmal würfeln – damit Testvorführungen und Festivals etwas verraten können.</summary>
        public static void Roll(Adaptation a)
        {
            if (!a.Rolled) { a.Rolled = true; a.NoiseQ = G.Clamp(G.Gauss(), -2.4, 2.4); a.NoiseA = G.Clamp(G.Gauss(), -2.4, 2.4); }
            if (!a.Softened && a.Status == 1 && a.Tweaks.Contains("reshoot")) SoftenLuck(a);      // Nachdrehs aus Spielständen vor 1.19.4
        }

        /// <summary>Ein Nachdreh ersetzt die misslungenen Szenen: Die Hälfte einer schlechten Tagesform verschwindet, eine gute bleibt.</summary>
        static void SoftenLuck(Adaptation a) { if (a.Softened) return; a.Softened = true; if (a.NoiseQ < 0) a.NoiseQ *= 0.5; if (a.NoiseA < 0) a.NoiseA *= 0.5; }

        /// <summary>Spanne für eine laufende Produktion (Testvorführung, Tagebuch).</summary>
        public static double TrueScore(Adaptation a) { Roll(a); var e = Adaptations.Evaluate(a, a.NoiseQ, a.NoiseA); return 0.55 * e.Q + 0.45 * e.Aud; }

        // ===================================================================== Eigene Engine
        static float _engT = -99; static double _eng;
        /// <summary>Stand der eigenen Engine-Technik 0–1 im Vergleich zur besten Engine am Markt.</summary>
        public static double EngineTech()
        {
            if (UnityEngine.Time.unscaledTime - _engT < 5f) return _eng;
            _engT = UnityEngine.Time.unscaledTime; _eng = 0;
            try
            {
                double mine = 0, best = 0;
                foreach (var go in UnityEngine.GameObject.FindGameObjectsWithTag("Engine"))
                {
                    var e = go ? go.GetComponent<engineScript>() : null; if (!e || !e.isUnlocked && e.ownerID != G.PlayerId) continue;
                    double t = e.GetTechLevel();
                    if (e.ownerID == G.PlayerId && e.Complete()) mine = Math.Max(mine, t);
                    best = Math.Max(best, t);
                }
                _eng = best > 0 ? G.Clamp(mine / best, 0, 1) : 0;
            }
            catch { }
            return _eng;
        }
    }
}
