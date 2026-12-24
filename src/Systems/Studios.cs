using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace Realwirtschaft
{
    /// <summary>
    /// Eigene Studios an echten Standorten gründen. Gehälter relativ zu den USA (2025, Spielentwicklung) mit historischer
    /// Annäherung (Polen und China waren um 1990 sehr viel günstiger). Förderungen nach echtem Vorbild:
    /// Québec ab 1996 (Multimedia-Steuergutschrift), Ontario ab 1998 (ab 2009 40 %), British Columbia ab 2010,
    /// Frankreich ab 2008 (CIJV, ab 2017 30 %), Großbritannien ab 2014 (VGTR), Deutschland ab 2019 (Bundesförderung),
    /// Irland ab 2022, Italien ab 2021, Georgia (USA) ab 2008, Polen (GameINN) 2016–2023.
    /// </summary>
    public static class Studios
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;

        public class City
        {
            public string De, En; public int Country; public double W2025, W1990; public int Region;
            public City(string de, string en, int country, double w2025, double w1990, int region = 0) { De = de; En = en; Country = country; W2025 = w2025; W1990 = w1990; Region = region; }
            public string Name => Loc.De ? De : En;
        }

        // Region: 1 Québec, 2 Ontario, 3 British Columbia, 4 Texas, 5 Georgia
        public static readonly City[] Cities =
        {
            new City("San Francisco", "San Francisco", 0, 1.25, 1.15),
            new City("Los Angeles", "Los Angeles", 0, 1.05, 1.05),
            new City("Seattle", "Seattle", 0, 1.1, 1.0),
            new City("Austin", "Austin", 0, 0.95, 0.9, 4),
            new City("Atlanta", "Atlanta", 0, 0.85, 0.85, 5),
            new City("Raleigh", "Raleigh", 0, 0.85, 0.85),
            new City("Boston", "Boston", 0, 1.05, 1.0),
            new City("Montréal", "Montreal", 7, 0.62, 0.7, 1),
            new City("Québec", "Quebec City", 7, 0.58, 0.65, 1),
            new City("Toronto", "Toronto", 7, 0.7, 0.75, 2),
            new City("Vancouver", "Vancouver", 7, 0.72, 0.75, 3),
            new City("London", "London", 2, 0.7, 0.75),
            new City("Guildford", "Guildford", 2, 0.62, 0.68),
            new City("Leamington Spa", "Leamington Spa", 2, 0.55, 0.6),
            new City("Dundee", "Dundee", 2, 0.5, 0.55),
            new City("Berlin", "Berlin", 5, 0.55, 0.65),
            new City("Hamburg", "Hamburg", 5, 0.58, 0.7),
            new City("München", "Munich", 5, 0.65, 0.75),
            new City("Frankfurt am Main", "Frankfurt", 5, 0.62, 0.72),
            new City("Paris", "Paris", 6, 0.58, 0.7),
            new City("Lyon", "Lyon", 6, 0.5, 0.62),
            new City("Montpellier", "Montpellier", 6, 0.48, 0.6),
            new City("Stockholm", "Stockholm", 12, 0.58, 0.65),
            new City("Malmö", "Malmö", 12, 0.53, 0.6),
            new City("Helsinki", "Helsinki", 15, 0.55, 0.6),
            new City("Warschau", "Warsaw", 11, 0.35, 0.1),
            new City("Krakau", "Kraków", 11, 0.32, 0.09),
            new City("Tokio", "Tokyo", 1, 0.55, 0.8),
            new City("Osaka", "Osaka", 1, 0.48, 0.72),
            new City("Seoul", "Seoul", 4, 0.45, 0.25),
            new City("Shanghai", "Shanghai", 3, 0.35, 0.05),
            new City("Chengdu", "Chengdu", 3, 0.22, 0.03),
            new City("Barcelona", "Barcelona", 9, 0.4, 0.45),
            new City("Mailand", "Milan", 10, 0.42, 0.5),
            new City("Amsterdam", "Amsterdam", 18, 0.6, 0.65),
            new City("Dublin", "Dublin", 40, 0.6, 0.45),
            new City("Wien", "Vienna", 14, 0.55, 0.65),
            new City("Zürich", "Zurich", 16, 1.0, 1.05),
        };

        public static readonly int[] Sizes = { 15, 50, 150 };
        public static string SizeLabel(int i) => i == 0 ? Loc.T("Klein (15 Leute)", "Small (15 people)") : i == 1 ? Loc.T("Mittel (50 Leute)", "Medium (50 people)") : Loc.T("Groß (150 Leute)", "Large (150 people)");

        public static double WageRel(City c, double year) => year <= 1990 ? c.W1990 : year >= 2025 ? c.W2025 : G.Lerp(c.W1990, c.W2025, (year - 1990) / 35.0);
        public static double LocalWage(City c) => Econ.AvgWage(G.YearF) * WageRel(c, G.YearF) / 0.8;

        public static double SubsidyRate(City c, double year, out string name)
        {
            name = "";
            switch (c.Region)
            {
                case 1: if (year >= 1996) { name = Loc.T("Steuergutschrift Multimedia (Québec, 37,5 % der Löhne)", "Quebec multimedia tax credit (37.5% of wages)"); return 0.26; } break;
                case 2: if (year >= 1998) { name = Loc.T("Ontario Interactive Digital Media Tax Credit", "Ontario Interactive Digital Media Tax Credit"); return year >= 2009 ? 0.28 : 0.14; } break;
                case 3: if (year >= 2010) { name = Loc.T("Interactive Digital Media Tax Credit (BC)", "BC Interactive Digital Media Tax Credit"); return year >= 2023 ? 0.175 : 0.12; } break;
                case 4: if (year >= 2007) { name = Loc.T("Texas Moving Image Incentive", "Texas Moving Image Incentive"); return 0.05; } break;
                case 5: if (year >= 2008) { name = Loc.T("Georgia Entertainment Tax Credit", "Georgia entertainment tax credit"); return 0.2; } break;
            }
            switch (c.Country)
            {
                case 6: if (year >= 2008) { name = Loc.T("Crédit d'impôt jeu vidéo (CIJV)", "French video game tax credit (CIJV)"); return year >= 2017 ? 0.24 : 0.16; } break;
                case 2: if (year >= 2014.25) { name = year >= 2024 ? Loc.T("Video Games Expenditure Credit", "Video Games Expenditure Credit") : Loc.T("Video Games Tax Relief", "Video Games Tax Relief"); return 0.2; } break;
                case 5: if (year >= 2019) { name = Loc.T("Computerspieleförderung des Bundes", "German federal games fund"); return 0.2; } break;
                case 40: if (year >= 2022) { name = Loc.T("Digital Games Tax Credit (Irland)", "Irish Digital Games Tax Credit"); return 0.25; } break;
                case 10: if (year >= 2021) { name = Loc.T("Tax Credit Videogiochi", "Italian video game tax credit"); return 0.2; } break;
                case 11: if (year >= 2016 && year < 2024) { name = Loc.T("GameINN (Forschungsförderung)", "GameINN (R&D programme)"); return 0.08; } break;
            }
            return 0;
        }

        public static double SubsidyCap(City c) => c.Country == 6 ? 6e6 * Econ.Cpi() : c.Country == 5 ? 4e6 * Econ.Cpi() : c.Country == 11 ? 2e6 * Econ.Cpi() : 1e12;

        /// <summary>Wie weit das Budget an diesem Standort reicht (Durchschnitt der Entwicklerstandorte = 1).</summary>
        public static double BudgetEfficiency(int pubId)
        {
            if (S == null || !Cfg.Studios.Value || !X.Sites.TryGetValue(pubId, out var site)) return 1;
            var c = Cities[G.Clamp(site.City, 0, Cities.Length - 1)];
            return G.Clamp(Math.Pow(0.75 / Math.Max(0.05, WageRel(c, G.YearF)), 0.45), 0.72, 1.5);
        }

        public static double FoundCost(City c, int sizeIdx)
        {
            int h = Sizes[G.Clamp(sizeIdx, 0, 2)];
            return h * (LocalWage(c) * 0.25 + 10000 * Econ.Cpi()) + 50000 * Econ.Cpi();
        }

        public static double IdleCostMonthly(StudioSite s)
        {
            var c = Cities[G.Clamp(s.City, 0, Cities.Length - 1)];
            return s.Headcount * LocalWage(c) / 12.0 * 0.7;
        }

        public static string Validate(int cityIdx, int sizeIdx, string name)
        {
            if (!Cfg.Studios.Value) return Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.");
            if (cityIdx < 0 || cityIdx >= Cities.Length) return Loc.T("Bitte einen Standort wählen.", "Please choose a location.");
            var c = Cities[cityIdx];
            if (c.Country == 3 && G.Year < 2001) return Loc.T("Ausländische Studios in China sind erst nach dem WTO-Beitritt 2001 realistisch.", "Foreign studios in China only become realistic after WTO accession in 2001.");
            if (c.Country == 11 && G.Year < 1990) return Loc.T("Vor 1990 kannst du in Polen kein Studio gründen.", "You can't found a studio in Poland before 1990.");
            if (string.IsNullOrWhiteSpace(name) || name.Trim().Length < 2) return Loc.T("Bitte einen Namen eingeben.", "Please enter a name.");
            if (G.Publishers.Any(p => p.GetName() == name.Trim())) return Loc.T("Diesen Namen gibt es schon.", "That name already exists.");
            double cost = FoundCost(c, sizeIdx);
            if (!G.CanSpend(cost)) return Loc.T($"Die Gründung kostet {G.MoneyShort(cost)}.", $"Founding costs {G.MoneyShort(cost)}.");
            return null;
        }

        static publisher Factory()
        {
            publisher f = null;
            try { f = Traverse.Create(G.M).Field("publisher_").GetValue<publisher>(); } catch { }
            if (!f) f = G.M.GetComponent<publisher>();
            if (!f) f = UnityEngine.Object.FindObjectOfType<publisher>();
            return f;
        }

        public static string Found(int cityIdx, int sizeIdx, string name, int genre)
        {
            string err = Validate(cityIdx, sizeIdx, name);
            if (err != null) return err;
            var c = Cities[cityIdx];
            var f = Factory();
            if (!f) return Loc.T("Interner Fehler: Firmenvorlage nicht gefunden.", "Internal error: company template not found.");
            double cost = FoundCost(c, sizeIdx);
            int newId = 1;
            foreach (var p0 in G.Publishers) if (p0.myID >= newId && p0.myID != G.PlayerId) newId = p0.myID + 1;
            if (newId == G.PlayerId) newId++;
            var p = f.CreatePublisher();
            p.myID = newId;
            p.newGameInWeeks = 999; p.newGameInWeeksORG = 999;
            p.Init();
            string n = name.Trim();
            p.name_EN = n; p.name_GE = n; p.name_TU = n; p.name_CH = n; p.name_FR = n; p.name_JA = n; p.name_UA = n; p.name_TH = n;
            try { p.logoID = G.M.GetCompanyLogoID(); } catch { p.logoID = 0; }
            p.date_year = G.Year; p.date_month = G.Month; p.isUnlocked = true; p.lockToBuy = 0;
            p.developer = true; p.publisher = false; p.onlyMobile = false; p.ownPlatform = false; p.exklusive = false;
            p.stars = sizeIdx == 0 ? 20 : sizeIdx == 1 ? 32 : 45;
            p.share = 1; p.relation = 100;
            p.country = c.Country;
            p.fanGenre = genre;
            p.developmentSpeed = 3;
            p.firmenwert = (long)(cost * 1.2);
            p.notForSale = false;
            p.SetAsTochterfirma(G.PlayerId);
            p.tf_geschlossen = false; p.tf_autoRelease = false; p.tf_onlyPlayerConsole = false;
            p.tf_allowMMO = true; p.tf_allowF2P = true; p.tf_allowAddon = true;
            p.tf_publisher = false; p.tf_developer = true; p.tf_ownPublisher = true;
            p.tf_gameTopic = -1; p.tf_autoReleaseVal = 0; p.tf_ownPublisherPriority = -1; p.tf_umsatz_allTime = 0; p.tf_engine = -1;
            for (int j = 0; j < p.tf_ipFocus.Length; j++) p.tf_ipFocus[j] = -1;
            for (int k = 0; k < p.tf_platformFocus.Length; k++) p.tf_platformFocus[k] = -1;
            for (int l = 0; l < p.tf_umsatz.Length; l++) p.tf_umsatz[l] = 0;
            G.Pay(cost, Book.MiscExpense, "studio.found");
            G.InvalidateCaches();
            try { G.M.FindPublishers(); } catch { }
            Market.SyncCompanies();
            var co = Market.Get(p.myID);
            if (co != null) { co.Country = c.Country; co.FoundedYear = G.Year; co.Employees = Sizes[sizeIdx]; }
            X.Sites[p.myID] = new StudioSite { PubId = p.myID, City = cityIdx, Headcount = Sizes[sizeIdx], FoundedWeek = G.Now, SetupCost = cost };
            Subsidiaries.EnsureSub(p.myID);
            News.Add(Loc.T($"{G.CompanyName} gründet „{n}“ in {c.De} ({Sizes[sizeIdx]} Beschäftigte). Kosten: {G.MoneyShort(cost)}.", $"{G.CompanyName} founds \"{n}\" in {c.En} ({Sizes[sizeIdx]} staff). Cost: {G.MoneyShort(cost)}."), News.Subs, p.myID, true);
            return null;
        }

        public static void OnSpend(int pubId, double amount)
        {
            if (S != null && X.Sites.TryGetValue(pubId, out var s)) s.SpentThisYear += amount;
        }

        public static void Monthly()
        {
            if (S == null || !Cfg.Studios.Value) return;
            foreach (var kv in X.Sites.ToList())
            {
                var p = G.Pub(kv.Key);
                if (!p || !G.IsMySub(p)) { X.Sites.Remove(kv.Key); continue; }
                if (Subsidiaries.ActiveOrder(kv.Key) == null && !Outsource.IsHelping(kv.Key))
                {
                    double idle = IdleCostMonthly(kv.Value);
                    G.Pay(idle, Book.MiscExpense, "studio.idle");
                    kv.Value.IdleCostTotal += idle;
                }
            }
        }

        /// <summary>Im Januar: Förderung auf die Ausgaben des Vorjahres (wie die jährliche Steuergutschrift).</summary>
        public static void YearStart()
        {
            if (S == null || !Cfg.Studios.Value) return;
            foreach (var s in X.Sites.Values)
            {
                var c = Cities[G.Clamp(s.City, 0, Cities.Length - 1)];
                double rate = SubsidyRate(c, G.YearF - 0.5, out string name);
                double sub = Math.Min(s.SpentThisYear * rate, SubsidyCap(c));
                s.SubsidyYear = sub; s.SpentThisYear = 0;
                if (sub > 0)
                {
                    G.Earn(sub, Book.Subsidy, "studio.subsidy");
                    s.SubsidyTotal += sub;
                    var p = G.Pub(s.PubId);
                    News.Add(Loc.T($"{name}: {G.MoneyShort(sub)} für {(p ? p.GetName() : "?")}.", $"{name}: {G.MoneyShort(sub)} for {(p ? p.GetName() : "?")}."), News.Tax, s.PubId);
                }
            }
        }
    }
}
