using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Auslagerung: externe Dienstleister erledigen die Arbeitspakete, die sonst Grafik-, Sound-, Motion-Capture- und
    /// QA-Räume übernehmen (gleiche Flags und Punkte wie im Spiel), gemietete Server erweitern die Serverkapazität,
    /// Partner betreiben MMOs und F2P-Spiele, Tochterstudios helfen bei eigenen Spielen.
    /// Extern ist flexibel (kein Raum, kein Personal), kostet aber einen Aufschlag und birgt Qualitäts- und Terminrisiken.
    /// </summary>
    public static class Outsource
    {
        static ModState S => State.S;
        public static OutState O => State.S.X.Out;
        public static bool On => Cfg.Outsourcing.Value && S != null && S.X != null && S.X.Out != null;

        public const int KGfx = 0, KSfx = 1, KMocap = 2, KQa = 3, KLive = 4, KSupport = 5, KMarketing = 6, KMerch = 7;
        public const int KindCount = 8;

        public static void RegisterHandlers()
        {
            Decisions.Register("out_rework", OnRework);
            Decisions.Register("out_delay", (d, o) => { });
            Commissions.RegisterHandlers();
        }

        // ===================================================================== Bereiche
        public static string KindName(int k)
        {
            switch (k)
            {
                case KGfx: return Loc.T("Grafik", "Art");
                case KSfx: return Loc.T("Sound & Musik", "Sound & music");
                case KMocap: return "Motion Capture";
                case KQa: return Loc.T("Qualitätssicherung", "Quality assurance");
                case KSupport: return Loc.T("Support-Callcenter", "Support call centre");
                case KMarketing: return Loc.T("Marketing-Agentur", "Marketing agency");
                case KMerch: return Loc.T("Merchandising", "Merchandising");
                default: return Loc.T("Live-Betrieb", "Live operations");
            }
        }
        public static string KindIcon(int k) => k == KGfx ? "iconGrafikstudio" : k == KSfx ? "iconSoundstudio" : k == KMocap ? "iconMoCap1" : k == KQa ? "iconQA" : k == KSupport ? "iconSupport" : k == KMarketing ? "iconMarketing" : k == KMerch ? "iconFanshop" : "iconMMOWorld";
        public static string DetailKey(int k) => k == KGfx ? "out.gfx" : k == KSfx ? "out.sfx" : k == KMocap ? "out.mocap" : "out.qa";
        public static string StatKey(int k) => k == KGfx ? "gfx" : k == KSfx ? "sfx" : k == KMocap ? "mocap" : k == KQa ? "qa" : k == KSupport ? "support" : k == KMarketing ? "marketing" : k == KMerch ? "merch" : "liveops";

        public static bool MocapUnlocked { get { try { return G.M.unlock_ != null && G.M.unlock_.Get(8); } catch { return G.Year >= 1995; } } }

        public static bool KindAvailable(int k, out string why)
        {
            int y = G.Year;
            switch (k)
            {
                case KGfx: why = Loc.T("Externe Grafikdienstleister gibt es ab 1982.", "External art vendors exist from 1982."); return y >= 1982;
                case KSfx: why = Loc.T("Externe Sound- und Musikstudios gibt es ab 1985.", "External sound and music studios exist from 1985."); return y >= 1985;
                case KMocap: why = Loc.T("Motion Capture ist noch nicht freigeschaltet.", "Motion capture isn't unlocked yet."); return MocapUnlocked;
                case KQa: why = Loc.T("Externe Testfirmen gibt es ab 1988.", "External testing companies exist from 1988."); return y >= 1988;
                case KSupport: why = Loc.T("Externe Callcenter gibt es ab 1986.", "External call centres exist from 1986."); return y >= 1986;
                case KMarketing: why = ""; return true;
                case KMerch: why = Loc.T("Merchandising-Partner gibt es ab 1982.", "Merchandising partners exist from 1982."); return y >= 1982;
                default: why = Loc.T("Betreiber für Online-Spiele gibt es ab 2000.", "Online game operators exist from 2000."); return y >= 2000;
            }
        }

        // ===================================================================== Standorte der Dienstleister
        public class VCity
        {
            public string De, En; public double W1990, W2025; public int From; public double Gap; // Qualitätsrückstand beim Markteintritt
            public int Kinds;   // Bitmaske der typischen Bereiche
            public VCity(string de, string en, double w1990, double w2025, int from, double gap, int kinds) { De = de; En = en; W1990 = w1990; W2025 = w2025; From = from; Gap = gap; Kinds = kinds; }
            public string Name => Loc.De ? De : En;
        }
        const int AllK = 255, Art = 1 << KGfx, Snd = 1 << KSfx, Moc = 1 << KMocap, Qa = 1 << KQa, Live = 1 << KLive, Sup = 1 << KSupport, Mkt = 1 << KMarketing, Mer = 1 << KMerch;

        public static readonly VCity[] Cities =
        {
            new VCity("Los Angeles", "Los Angeles", 1.05, 1.05, 1976, 0, Art | Snd | Moc | Qa | Live | Mkt | Mer),
            new VCity("San Francisco", "San Francisco", 1.15, 1.25, 1976, 0, Art | Snd | Live | Mkt),
            new VCity("Seattle", "Seattle", 1.0, 1.1, 1976, 0, Art | Snd | Qa | Live | Sup),
            new VCity("Austin", "Austin", 0.9, 0.95, 1976, 0, Art | Qa | Live | Sup),
            new VCity("Montréal", "Montreal", 0.7, 0.62, 1985, 0, Art | Snd | Qa | Sup),
            new VCity("Vancouver", "Vancouver", 0.75, 0.72, 1985, 0, Art | Moc | Qa),
            new VCity("London", "London", 0.75, 0.7, 1976, 0, Art | Snd | Moc | Live | Mkt | Mer),
            new VCity("Dundee", "Dundee", 0.55, 0.5, 1985, 0, Art | Qa),
            new VCity("Berlin", "Berlin", 0.65, 0.55, 1976, 0, Art | Snd | Live | Mkt | Sup),
            new VCity("Hamburg", "Hamburg", 0.7, 0.58, 1976, 0, Art | Snd | Live | Mkt | Mer),
            new VCity("Paris", "Paris", 0.7, 0.58, 1976, 0, Art | Snd | Moc | Mkt),
            new VCity("Stockholm", "Stockholm", 0.65, 0.58, 1976, 0, Snd | Art | Mkt),
            new VCity("Tokio", "Tokyo", 0.8, 0.55, 1976, 0, Art | Snd | Moc | Mkt | Mer),
            new VCity("Osaka", "Osaka", 0.72, 0.48, 1976, 0, Art | Snd | Mer),
            new VCity("Seoul", "Seoul", 0.25, 0.45, 1990, 8, Art | Live | Qa | Mkt),
            new VCity("Dublin", "Dublin", 0.45, 0.6, 1988, 0, Qa | Live | Sup),
            new VCity("Warschau", "Warsaw", 0.1, 0.35, 1992, 12, Art | Qa | Sup),
            new VCity("Krakau", "Kraków", 0.09, 0.32, 1995, 12, Art | Qa | Sup),
            new VCity("Bukarest", "Bucharest", 0.08, 0.28, 1995, 14, Qa | Art | Sup),
            new VCity("Shanghai", "Shanghai", 0.05, 0.35, 2002, 16, Art | Live | Qa | Mkt | Mer),
            new VCity("Chengdu", "Chengdu", 0.03, 0.22, 2005, 18, Art | Qa | Mer),
            new VCity("Kuala Lumpur", "Kuala Lumpur", 0.05, 0.2, 2005, 14, Art | Sup),
            new VCity("Bangalore", "Bangalore", 0.04, 0.18, 2003, 16, Art | Qa | Sup),
            new VCity("Manila", "Manila", 0.04, 0.15, 2005, 16, Qa | Sup),
        };

        public static double CityWage(VCity c, double year) => year <= 1990 ? c.W1990 : year >= 2025 ? c.W2025 : G.Lerp(c.W1990, c.W2025, (year - 1990) / 35.0);

        /// <summary>Qualitätsabschlag neuer Standorte, der sich über etwa 15 Jahre schließt (wie bei Virtuos oder Lemon Sky).</summary>
        public static double CityGap(VCity c, double year) => c.Gap <= 0 ? 0 : c.Gap * Math.Max(0, 1 - (year - c.From) / 15.0);

        public static bool FarAway(VCity c) => c.Gap > 0 || c.En == "Tokyo" || c.En == "Osaka" || c.En == "Seoul";

        // ===================================================================== Markt der Dienstleister
        static readonly string[][] NameA =
        {
            new[] { "Pixel", "Polygon", "Canvas", "Inkwell", "Vertex", "Studio Kranich", "Brushfire", "Lightbox", "Texel", "Silverleaf", "Northlight", "Paperkite" },
            new[] { "Soundforge", "Echo", "Resonance", "Tonwerk", "Bluenote", "Harmonix Audio", "Clockwork Audio", "Studio Wellenlänge", "Reverb", "Lowfreq", "Choir & Wire", "Analog Heart" },
            new[] { "MotionLab", "Captiv", "Marker", "Kinetic", "Puppetworks", "Stagehand", "Bodyline", "Studio Bewegung", "Actorhouse", "Volume" },
            new[] { "Bughunters", "Testlab", "QA Force", "Glitchless", "Checkpoint", "Prüfstand", "Sentinel QA", "Fixpoint", "Redline Testing", "Clearpass" },
            new[] { "Live Ops", "Serverside", "Afterlaunch", "Evergreen Games", "Longtail", "Keepalive", "Persistent Worlds", "Uptime", "Shardkeepers", "Second Wind" },
            new[] { "Callpoint", "Helpdesk", "Supportline", "Kundenwerk", "Voicebridge", "Answerhouse", "Servicebay", "Telewave", "CareDesk", "Studio Hörer" },
            new[] { "Spotlight", "Buzzline", "Agentur Leuchtturm", "Megaphone", "Headline", "Bright Banner", "Clickstorm", "Fanfare", "Studio Rampenlicht", "Loudmouth" },
            new[] { "Fanware", "Collectorium", "Plushworks", "Shirtfabrik", "Figurine", "Licenseworks", "Fan Forge", "Goodies", "Treasure Chest", "Pin & Patch" },
        };
        static readonly string[][] NameB =
        {
            new[] { " Art", " Studios", " Visuals", " Digital", " Graphics", " Works" },
            new[] { " Audio", " Sound", " Music", " Studios", " Recording", "" },
            new[] { " Studios", " Capture", " Motion", "", " Stage" },
            new[] { "", " Services", " Testing", " QA", " Labs" },
            new[] { " Entertainment", " Services", " Online", " Operations", "" },
            new[] { " Services", " Solutions", " Contact", " Center", "" },
            new[] { " Media", " PR", " Communications", " Agency", "" },
            new[] { " Merchandise", " Licensing", " Goods", " Products", "" },
        };

        static string NewName(int kind, VCity c)
        {
            for (int t = 0; t < 30; t++)
            {
                string a = NameA[kind][UnityEngine.Random.Range(0, NameA[kind].Length)];
                string b = a.StartsWith("Studio ") ? "" : NameB[kind][UnityEngine.Random.Range(0, NameB[kind].Length)];
                string n = (a + b).Trim();
                if (t > 10) n += " " + c.Name;
                if (!O.Vendors.Any(v => v.Name == n)) return n;
            }
            return KindName(kind) + " " + c.Name + " " + O.NextVendorId;
        }

        internal static int TargetCount(int kind)
        {
            int y = G.Year;
            int n = kind == KMocap ? 4 : kind == KLive ? 5 : kind == KMerch ? 4 : 6;
            if (y >= 2000) n += 2;
            if (y >= 2010) n += 1;
            return n;
        }

        internal static Vendor Create(int kind, double year)
        {
            var cand = Enumerable.Range(0, Cities.Length).Where(i => Cities[i].From <= (int)year && (Cities[i].Kinds & (1 << kind)) != 0).ToList();
            if (cand.Count == 0) cand = Enumerable.Range(0, Cities.Length).Where(i => Cities[i].From <= (int)year).ToList();
            int ci = cand[UnityEngine.Random.Range(0, cand.Count)];
            var c = Cities[ci];
            double q = G.Clamp(52 + G.Gauss() * 14 - CityGap(c, year), 18, 92);
            var v = new Vendor
            {
                Id = O.NextVendorId++, Kind = kind, City = ci, Quality = q, FoundedYear = (int)year,
                Reliability = G.Clamp(0.86 + G.Gauss() * 0.06 - (FarAway(c) ? 0.03 : 0), 0.6, 0.98),
                Slots = q > 70 ? 3 : q > 45 ? 2 : 1,
            };
            if (kind == KLive) v.Slots = q > 60 ? 4 : 2;
            if (kind == KSupport) v.Slots = q > 60 ? 3 : 2;
            if (kind == KMarketing) v.Slots = q > 70 ? 4 : 2;
            if (kind == KMerch) v.Slots = 3;
            v.PriceF = PriceFactor(v, year);
            v.Name = NewName(kind, c);
            return v;
        }

        /// <summary>Aufschlag gegenüber den internen Sachkosten. Teuer sind gute Studios an Hochlohnstandorten.</summary>
        public static double PriceFactor(Vendor v, double year)
        {
            var c = Cities[G.Clamp(v.City, 0, Cities.Length - 1)];
            double loc = G.Clamp(Math.Pow(CityWage(c, year) / 0.8, 0.5), 0.55, 1.25);
            double q = 1.25 + (v.Quality - 50) / 100.0 * 0.9;
            return G.Clamp(q * loc * (1 + Math.Max(0, v.Rep) * 0.08), 0.5, 2.6);
        }

        /// <summary>Jährlich: Firmen schließen, neue entstehen, Qualität verändert sich.</summary>
        public static void RefreshMarket()
        {
            double y = G.YearF;
            foreach (var v in O.Vendors.Where(x => !x.Closed))
            {
                var c = Cities[G.Clamp(v.City, 0, Cities.Length - 1)];
                // Niedriglohnstandorte holen auf, alle anderen schwanken leicht
                double drift = c.Gap > 0 ? 1.2 : 0;
                v.Quality = G.Clamp(v.Quality + G.Gauss() * 3 + drift + v.Rep * 1.5, 15, 95);
                v.Reliability = G.Clamp(v.Reliability + G.Gauss() * 0.015, 0.55, 0.98);
                v.PriceF = PriceFactor(v, y);
                bool busy = O.Jobs.Any(j => j.VendorId == v.Id && j.Status == 0) || O.LiveOps.Any(l => l.VendorId == v.Id && l.Active) || O.Services.Any(x => x.VendorId == v.Id && x.Active);
                if (!busy && G.Chance(v.Quality < 35 ? 0.18 : 0.05)) v.Closed = true;
            }
            for (int k = 0; k < KindCount; k++)
            {
                if (!KindAvailable(k, out _)) continue;
                int have = O.Vendors.Count(v => v.Kind == k && !v.Closed);
                int target = TargetCount(k);
                int add = Math.Max(0, target - have);
                if (have >= target && G.Chance(0.35)) add = 1;
                for (int i = 0; i < add; i++) O.Vendors.Add(Create(k, y));
            }
            O.VendorYear = G.Year;
        }

        public static IEnumerable<Vendor> Market(int kind) => O.Vendors.Where(v => v.Kind == kind && !v.Closed).OrderByDescending(v => v.Quality);
        public static Vendor VendorById(int id) => O.Vendors.FirstOrDefault(v => v.Id == id);
        public static string VendorName(int id) { var v = VendorById(id); return v != null ? v.Name : "?"; }
        public static string CityName(Vendor v) => Cities[G.Clamp(v.City, 0, Cities.Length - 1)].Name;
        public static int Load(Vendor v) => O.Jobs.Count(j => j.VendorId == v.Id && j.Status == 0) + O.LiveOps.Count(l => l.VendorId == v.Id && l.Active) + O.Services.Count(x => x.VendorId == v.Id && x.Active);
        public static bool HasCapacity(Vendor v) => Load(v) < v.Slots;

        // ===================================================================== Arbeitspakete
        static int MenuIndex(int kind) => kind == KGfx ? 174 : kind == KSfx ? 176 : kind == KMocap ? 178 : 172;

        /// <summary>Kosten und Umfang eines Arbeitspakets laut Spielmenü (wie im eigenen Raum).</summary>
        public static bool MenuData(int kind, int slot, gameScript g, out int cost, out float pct)
        {
            cost = 0; pct = 0;
            try
            {
                var go = G.Gui.uiObjects[MenuIndex(kind)];
                switch (kind)
                {
                    case KGfx: { var m = go.GetComponent<Menu_GFX_GrafikVerbessern>(); cost = m.GetCosts(slot, g); pct = m.pointsInPercent[slot]; break; }
                    case KSfx: { var m = go.GetComponent<Menu_SFX_SoundVerbessern>(); cost = m.GetCosts(slot, g); pct = m.pointsInPercent[slot]; break; }
                    case KMocap: { var m = go.GetComponent<Menu_MOCAP_AnimationVerbessern>(); cost = m.GetCosts(slot, g); pct = m.pointsInPercent[slot]; break; }
                    default: { var m = go.GetComponent<Menu_QA_GameplayVerbessern>(); cost = m.GetCosts(slot, g); pct = m.pointsInPercent[slot]; break; }
                }
                return true;
            }
            catch { return false; }
        }

        static bool[] Flags(gameScript g, int kind)
        {
            switch (kind)
            {
                case KGfx: return g.grafikStudio;
                case KSfx: return g.soundStudio;
                case KMocap: return g.motionCaptureStudio;
                default: return g.gameplayStudio;
            }
        }

        /// <summary>Pakete, an denen ein eigener Raum gerade arbeitet oder die er in der Warteschlange hat.</summary>
        static HashSet<int> InHouseSlots(gameScript g, int kind)
        {
            var res = new HashSet<int>();
            try
            {
                switch (kind)
                {
                    case KGfx: foreach (var t in UnityEngine.Object.FindObjectsOfType<taskGrafikVerbessern>()) if (t && t.targetID == g.myID) for (int i = 0; i < t.adds.Length; i++) if (t.adds[i] || t.aktuellerAdd == i) res.Add(i); break;
                    case KSfx: foreach (var t in UnityEngine.Object.FindObjectsOfType<taskSoundVerbessern>()) if (t && t.targetID == g.myID) for (int i = 0; i < t.adds.Length; i++) if (t.adds[i] || t.aktuellerAdd == i) res.Add(i); break;
                    case KMocap: foreach (var t in UnityEngine.Object.FindObjectsOfType<taskAnimationVerbessern>()) if (t && t.targetID == g.myID) for (int i = 0; i < t.adds.Length; i++) if (t.adds[i] || t.aktuellerAdd == i) res.Add(i); break;
                    default: foreach (var t in UnityEngine.Object.FindObjectsOfType<taskGameplayVerbessern>()) if (t && t.targetID == g.myID) for (int i = 0; i < t.adds.Length; i++) if (t.adds[i] || t.aktuellerAdd == i) res.Add(i); break;
                }
            }
            catch { }
            return res;
        }

        /// <summary>Freie Pakete eines Spiels für einen Bereich (nicht erledigt, nicht im eigenen Raum, nicht schon vergeben).</summary>
        public static List<int> OpenSlots(gameScript g, int kind, out string note)
        {
            note = null;
            var res = new List<int>();
            var f = Flags(g, kind);
            if (f == null) return res;
            var house = InHouseSlots(g, kind);
            var taken = new HashSet<int>(O.Jobs.Where(j => j.Status == 0 && j.GameId == g.myID && j.Kind == kind).SelectMany(j => j.Adds));
            for (int i = 0; i < Math.Min(6, f.Length); i++)
            {
                if (f[i] || house.Contains(i) || taken.Contains(i)) continue;
                if (i == 5 && kind == KGfx && !(g.gameGameplayFeatures != null && g.gameGameplayFeatures.Length > 40 && g.gameGameplayFeatures[40])) continue;
                if (i == 5 && kind == KSfx && !(g.gameGameplayFeatures != null && g.gameGameplayFeatures.Length > 41 && g.gameGameplayFeatures[41])) continue;
                res.Add(i);
            }
            if (house.Count > 0) note = Loc.T($"{house.Count} Paket(e) bearbeitet bereits ein eigener Raum.", $"{house.Count} package(s) are already handled by an own room.");
            return res;
        }

        public static IEnumerable<gameScript> GamesInDevelopment =>
            G.AllGames.Where(g => g.inDevelopment && g.developerID == G.PlayerId && !g.isOnMarket && !g.schublade).OrderByDescending(g => g.myID);

        public class Quote
        {
            public double Price, InHouse, Units, PerUnit, ExpPoints, BugPrice;
            public int Weeks;
            public List<string> Notes = new List<string>();
        }

        public static Quote GetQuote(Vendor v, gameScript g, List<int> slots, bool bugfix)
        {
            var q = new Quote();
            double y = G.YearF;
            foreach (int s in slots)
            {
                if (!MenuData(v.Kind, s, g, out int cost, out float pct)) { cost = 1000; pct = 0.1f; }
                q.InHouse += cost;
                q.Units += Math.Max(1, g.GetGesamtDevPoints() * pct);
            }
            q.Price = q.InHouse * v.PriceF;
            if (v.Kind == KQa && bugfix)
            {
                double bp = Math.Max(15000 * Econ.Cpi(), Econ.RefBudget(Math.Max(0, g.gameSize)) * 0.015);
                q.BugPrice = bp * v.PriceF / 1.25;
                q.Price += q.BugPrice;
            }
            var c = Cities[G.Clamp(v.City, 0, Cities.Length - 1)];
            double skill = 15 + (v.Quality - CityGap(c, y) * 0.3) * 0.75;
            q.PerUnit = 0.05 * skill * 1.25;
            q.ExpPoints = q.Units * q.PerUnit;
            double w = 2 + slots.Count * (1.0 + Math.Max(0, g.gameSize) * 0.35) + (bugfix ? 2 : 0);
            w *= 1.1 - v.Quality / 500.0;
            if (FarAway(c)) { w *= 1.2; q.Notes.Add(Loc.T("Andere Zeitzone: Abstimmung dauert länger (+20 % Zeit).", "Different time zone: coordination takes longer (+20% time).")); }
            q.Weeks = Math.Max(2, (int)Math.Round(w));
            if (v.Reliability < 0.8) q.Notes.Add(Loc.T("Unzuverlässig: Verzug und Nacharbeit wahrscheinlicher.", "Unreliable: delays and rework more likely."));
            if (v.Rep > 0.3) q.Notes.Add(Loc.T("Gute Erfahrungen aus früheren Aufträgen.", "Good experience from earlier jobs."));
            if (v.Rep < -0.3) q.Notes.Add(Loc.T("Schlechte Erfahrungen aus früheren Aufträgen.", "Bad experience from earlier jobs."));
            if (q.InHouse > 0) q.Notes.Add(Loc.T($"Eigener Raum: {G.MoneyShort(q.InHouse)} Sachkosten plus Gehälter und Raumzeit.", $"Own room: {G.MoneyShort(q.InHouse)} material cost plus salaries and room time."));
            return q;
        }

        public static string Validate(Vendor v, gameScript g, List<int> slots, bool bugfix)
        {
            if (!On) return Loc.T("Auslagerung ist in der Konfiguration deaktiviert.", "Outsourcing is disabled in the config.");
            if (v == null || v.Closed) return Loc.T("Bitte einen Dienstleister wählen.", "Please choose a vendor.");
            if (!KindAvailable(v.Kind, out string why)) return why;
            if (!g || !g.inDevelopment || g.developerID != G.PlayerId) return Loc.T("Bitte ein eigenes Spiel in Entwicklung wählen.", "Please choose an own game in development.");
            if (slots.Count == 0 && !(v.Kind == KQa && bugfix)) return Loc.T("Bitte mindestens ein Arbeitspaket wählen.", "Please choose at least one package.");
            if (!HasCapacity(v)) return Loc.T($"{v.Name} ist ausgebucht.", $"{v.Name} is fully booked.");
            if (v.Kind == KQa && bugfix && O.Jobs.Any(j => j.Status == 0 && j.GameId == g.myID && j.Bugfix)) return Loc.T("Für dieses Spiel läuft schon ein externer Bugtest.", "An external bug test is already running for this game.");
            var q = GetQuote(v, g, slots, bugfix);
            if (!G.CanSpend(q.Price * 0.25)) return Loc.T($"Die Anzahlung von {G.MoneyShort(q.Price * 0.25)} ist nicht gedeckt.", $"The down payment of {G.MoneyShort(q.Price * 0.25)} isn't covered.");
            return null;
        }

        public static string StartJob(Vendor v, gameScript g, List<int> slots, bool bugfix)
        {
            string err = Validate(v, g, slots, bugfix);
            if (err != null) return err;
            var q = GetQuote(v, g, slots, bugfix);
            double sd = 0.07 + (1 - v.Reliability) * 0.35;
            var j = new OutJob
            {
                Id = O.NextJobId++, VendorId = v.Id, GameId = g.myID, GameName = g.GetNameSimple(), Kind = v.Kind, Adds = new List<int>(slots), Bugfix = bugfix,
                StartWeek = G.Now, Weeks = q.Weeks, Price = q.Price, InHouse = q.InHouse, Units = q.Units, PerUnit = q.PerUnit,
                Roll = G.Clamp(1 + G.Gauss() * sd + v.Rep * 0.05, 0.6, 1.3),
            };
            // Anzahlung 25 %
            double down = q.Price * 0.25;
            PayJob(j, g, down);
            O.Jobs.Add(j);
            Plugin.Log.LogInfo($"[Auslagerung] {KindName(v.Kind)} für {j.GameName}: Sachkosten intern {q.InHouse:N0}, Preis {q.Price:N0} (x{v.PriceF:0.00}), Einheiten {q.Units:N0}, Punkte/Einheit {q.PerUnit:0.00}, erwartet +{q.ExpPoints:N0}, {q.Weeks} Wo. | Spiel: DevPoints {g.GetGesamtDevPoints()}, Gameplay {g.points_gameplay:N0}, Grafik {g.points_grafik:N0}, Sound {g.points_sound:N0}, Technik {g.points_technik:N0}, Bugs {g.points_bugs:N0}");
            News.Add(Loc.T($"{v.Name} übernimmt {KindName(v.Kind)} für „{j.GameName}“ ({slots.Count} Pakete{(bugfix ? ", Bugtest" : "")}, {G.Weeks(j.Weeks)}, {G.MoneyShort(q.Price)}).",
                           $"{v.Name} takes over {KindName(v.Kind)} for \"{j.GameName}\" ({slots.Count} packages{(bugfix ? ", bug test" : "")}, {G.Weeks(j.Weeks)}, {G.MoneyShort(q.Price)})."), News.Own, -1, true);
            return null;
        }

        static void PayJob(OutJob j, gameScript g, double amount)
        {
            if (amount <= 0) return;
            G.Pay(amount, Book.OutsourceDev, DetailKey(j.Kind));
            j.Paid += amount;
            if (g) g.costs_entwicklung += (long)Math.Round(amount);
            Spend(StatKey(j.Kind), amount);
        }

        public static void Spend(string key, double amount)
        {
            if (amount <= 0) return;
            Add(O.SpendYear, key, amount); Add(O.SpendTotal, key, amount);
            O.SpendMonth += amount;
        }
        static void Add(Dictionary<string, double> d, string k, double v) => d[k] = (d.TryGetValue(k, out var o) ? o : 0) + v;

        static void WeeklyJobs()
        {
            foreach (var j in O.Jobs.Where(x => x.Status == 0).ToList())
            {
                var g = G.Game(j.GameId);
                var v = VendorById(j.VendorId);
                if (!g || !g.inDevelopment || g.developerID != G.PlayerId)
                {
                    Stop(j, g, v, Loc.T("Spiel erschienen oder eingestellt", "game released or cancelled"));
                    continue;
                }
                int remaining = Math.Max(1, j.TotalWeeks - j.WeeksDone);
                double pay = Math.Max(0, (j.Price - j.Paid) / remaining);
                if (pay > 0 && !G.CanSpend(pay))
                {
                    if (G.Now % 4 == 0) News.Add(Loc.T($"{(v != null ? v.Name : "?")}: Zahlung ausgeblieben – Arbeit an „{j.GameName}“ ruht.", $"{(v != null ? v.Name : "?")}: payment missed – work on \"{j.GameName}\" paused."), News.Own, -1, true);
                    if (v != null) v.Rep = G.Clamp(v.Rep - 0.02, -1, 1);
                    continue;
                }
                PayJob(j, g, pay);
                // Verzug
                if (v != null && j.WeeksDone > 0 && G.Chance((1 - v.Reliability) * 0.05) && j.DelayWeeks < j.Weeks)
                {
                    int dw = UnityEngine.Random.Range(1, 4);
                    j.DelayWeeks += dw;
                    News.Add(Loc.T($"{v.Name} meldet {dw} Woche(n) Verzug bei „{j.GameName}“.", $"{v.Name} reports a {dw}-week delay on \"{j.GameName}\"."), News.Own, -1, true);
                    continue;
                }
                double unitsWeek = j.Units / Math.Max(1, j.Weeks);
                double units = Math.Min(unitsWeek, j.Units - j.UnitsDone);
                if (units > 0)
                {
                    j.UnitsDone += units;
                    double pts = units * j.PerUnit * j.Roll;
                    AddPoints(g, j.Kind, pts);
                    j.PointsAdded += pts;
                }
                if (j.Bugfix)
                {
                    double q = v != null ? v.Quality : 50;
                    double rate = (0.10 + q / 700.0) * j.Roll;
                    double b1 = g.points_bugs * rate, b2 = g.points_bugsInvis * rate * 0.8;
                    g.points_bugs = Mathf.Max(0, g.points_bugs - (float)b1);
                    g.points_bugsInvis = Mathf.Max(0, g.points_bugsInvis - (float)b2);
                    j.BugsRemoved += b1 + b2;
                }
                j.WeeksDone++;
                // Flags für fertige Pakete (der Reihe nach)
                if (j.Adds.Count > 0 && j.Units > 0)
                {
                    int done = (int)Math.Floor(j.UnitsDone / j.Units * j.Adds.Count + 1e-6);
                    var f = Flags(g, j.Kind);
                    for (int i = 0; i < Math.Min(done, j.Adds.Count); i++) if (f != null && j.Adds[i] < f.Length) f[j.Adds[i]] = true;
                }
                // Nacharbeit bei schwachem Ergebnis
                if (!j.Rework && j.Roll < 0.85 && j.WeeksDone >= j.TotalWeeks * 0.6 && j.WeeksDone < j.TotalWeeks && v != null && !S.Decisions.Any(d => d.Type == "out_rework" && d.A == j.Id))
                {
                    j.Rework = true;
                    var d = Decisions.Push("out_rework", Loc.T($"Qualitätsprobleme: {v.Name}", $"Quality problems: {v.Name}"),
                        Loc.T($"Die Zwischenstände von {v.Name} für „{j.GameName}“ ({KindName(j.Kind)}) bleiben hinter der Absprache zurück. Bisher geliefert: etwa {G.Pct(j.Roll, 0)} der vereinbarten Qualität.",
                              $"The interim deliveries of {v.Name} for \"{j.GameName}\" ({KindName(j.Kind)}) fall short of the agreement. So far about {G.Pct(j.Roll, 0)} of the agreed quality."),
                        Loc.T($"Nacharbeit verlangen (+3 Wochen, +{G.MoneyShort(j.Price * 0.1)})", $"Demand rework (+3 weeks, +{G.MoneyShort(j.Price * 0.1)})"),
                        Loc.T("Auftrag beenden (Geliefertes behalten, Rest nicht zahlen)", "End the job (keep deliveries, don't pay the rest)"),
                        Loc.T("Akzeptieren", "Accept"));
                    d.A = j.Id; d.ExpireWeek = G.Now + 3;
                }
                if (j.WeeksDone >= j.TotalWeeks) Complete(j, g, v);
            }
        }

        static void AddPoints(gameScript g, int kind, double pts)
        {
            float p = (float)pts;
            switch (kind)
            {
                case KGfx: g.points_grafik += p; break;
                case KSfx: g.points_sound += p; break;
                case KMocap: g.points_technik += p; break;
                default: g.points_gameplay += p; break;
            }
        }

        static void OnRework(Decision d, int opt)
        {
            var j = O.Jobs.FirstOrDefault(x => x.Id == d.A); if (j == null || j.Status != 0) return;
            var g = G.Game(j.GameId); var v = VendorById(j.VendorId);
            if (opt == 0)
            {
                j.DelayWeeks += 3;
                double extra = j.Price * 0.1;
                j.Price += extra;
                // Nachbessern hebt das Ergebnis, nachträglich auch für schon gelieferte Teile
                double old = j.Roll; j.Roll = Math.Max(j.Roll, 0.92 + G.Rand(0, 0.06));
                if (g && j.UnitsDone > 0) { double add = j.UnitsDone * j.PerUnit * (j.Roll - old); AddPoints(g, j.Kind, add); j.PointsAdded += add; }
                if (v != null) v.Rep = G.Clamp(v.Rep - 0.05, -1, 1);
            }
            else if (opt == 1)
            {
                if (v != null) v.Rep = G.Clamp(v.Rep - 0.25, -1, 1);
                Stop(j, g, v, Loc.T("vom Spieler beendet", "ended by player"));
            }
            else if (v != null) v.Rep = G.Clamp(v.Rep - 0.1, -1, 1);
        }

        static void Complete(OutJob j, gameScript g, Vendor v)
        {
            j.Status = 1;
            if (g)
            {
                var f = Flags(g, j.Kind);
                if (f != null) foreach (int s in j.Adds) if (s < f.Length) f[s] = true;
            }
            if (v != null)
            {
                v.JobsDone++;
                v.Rep = G.Clamp(v.Rep * 0.8 + (j.Roll - 1) * 1.2 + (j.DelayWeeks == 0 ? 0.08 : -0.04 * j.DelayWeeks), -1, 1);
            }
            O.InHouseYear += j.InHouse; O.InHouseTotal += j.InHouse;
            O.OutYear += j.Paid; O.OutTotal += j.Paid;
            News.Add(Loc.T($"{(v != null ? v.Name : "?")} hat {KindName(j.Kind)} für „{j.GameName}“ geliefert (+{j.PointsAdded:0} Punkte{(j.Bugfix ? $", {j.BugsRemoved:0} Bugs behoben" : "")}).",
                           $"{(v != null ? v.Name : "?")} delivered {KindName(j.Kind)} for \"{j.GameName}\" (+{j.PointsAdded:0} points{(j.Bugfix ? $", {j.BugsRemoved:0} bugs fixed" : "")})."), News.Own, -1, true);
        }

        public static void Stop(OutJob j, gameScript g, Vendor v, string reason)
        {
            if (j.Status != 0) return;
            j.Status = j.UnitsDone >= j.Units * 0.999 ? 1 : 3;
            if (g && j.Adds.Count > 0 && j.Units > 0)
            {
                int done = (int)Math.Floor(j.UnitsDone / j.Units * j.Adds.Count + 1e-6);
                var f = Flags(g, j.Kind);
                for (int i = 0; i < Math.Min(done, j.Adds.Count); i++) if (f != null && j.Adds[i] < f.Length) f[j.Adds[i]] = true;
            }
            double share = j.Units > 0 ? j.UnitsDone / j.Units : 1;
            O.InHouseYear += j.InHouse * share; O.InHouseTotal += j.InHouse * share;
            O.OutYear += j.Paid; O.OutTotal += j.Paid;
            News.Add(Loc.T($"Auftrag „{KindName(j.Kind)}“ für „{j.GameName}“ beendet ({reason}). Gezahlt: {G.MoneyShort(j.Paid)}, geliefert: {G.Pct(share, 0)}.",
                           $"Job \"{KindName(j.Kind)}\" for \"{j.GameName}\" ended ({reason}). Paid: {G.MoneyShort(j.Paid)}, delivered: {G.Pct(share, 0)}."), News.Own);
        }

        public static void CancelJob(OutJob j)
        {
            if (j == null || j.Status != 0) return;
            var v = VendorById(j.VendorId);
            if (v != null) v.Rep = G.Clamp(v.Rep - 0.05, -1, 1);
            Stop(j, G.Game(j.GameId), v, Loc.T("vom Spieler abgebrochen", "cancelled by player"));
        }

        // ===================================================================== Gemietete Server
        public static bool HostingAvailable(int model, out string why)
        {
            if (model == 0) { why = Loc.T("Serverplätze im Rechenzentrum gibt es ab 1995.", "Data centre hosting exists from 1995."); return G.Year >= 1995; }
            why = Loc.T("Cloud-Server gibt es ab 2006 (wie AWS EC2).", "Cloud servers exist from 2006 (like AWS EC2)."); return G.YearF >= 2006.6;
        }

        /// <summary>Preis je 1.000 Serverplätze und Monat (nominal).</summary>
        public static double PricePer1000(int model, double year)
        {
            double[] x = { 1995, 2000, 2005, 2010, 2015, 2020, 2025 };
            double[] y = { 2600, 1600, 950, 620, 420, 320, 260 };
            double p = year <= x[0] ? y[0] : year >= x[x.Length - 1] ? y[y.Length - 1] * Econ.Cpi(year) / Econ.Cpi(2025) : 0;
            if (p == 0) for (int i = 1; i < x.Length; i++) if (year <= x[i]) { p = y[i - 1] + (y[i] - y[i - 1]) * (year - x[i - 1]) / (x[i] - x[i - 1]); break; }
            return model == 1 ? p * 1.3 : p;
        }

        public static readonly long[] Packages = { 10000, 50000, 250000, 1000000, 5000000 };
        static readonly string[] DcProviders = { "Rackspace-Hosting", "Datapoint Center", "Nordrack", "Ironvault Hosting", "Telehaus" };
        static readonly string[] CloudProviders = { "Skycompute", "Nimbus Cloud", "Stratus Web Services", "Cumulus Platform" };

        public static long HostCapacity
        {
            get
            {
                long c = O.Hosting.Where(h => h.Active).Sum(h => h.Capacity);
                if (O.OutageUntil >= G.Now) c /= 2;
                return c;
            }
        }

        public static roomScript FindServerRoom()
        {
            if (!G.M || G.M.arrayRoomScripts == null) return null;
            roomScript best = null;
            foreach (var r in G.M.arrayRoomScripts)
            {
                if (!r || r.typ != 15) continue;
                if (r.myID == O.HostRoomId) return r;
                if (best == null || (r.serverReservieren == 0 && best.serverReservieren != 0)) best = r;
            }
            return best;
        }

        static AccessTools.FieldRef<roomScript, long> _srvField;
        static AccessTools.FieldRef<roomScript, long> SrvField => _srvField ?? (_srvField = AccessTools.FieldRefAccess<roomScript, long>("serverplatz"));

        /// <summary>Rechnet die Mietkapazität in den angebundenen Serverraum ein (nach jeder Änderung und wöchentlich).</summary>
        public static void ApplyHosting()
        {
            if (S == null || S.X?.Out == null) return;
            long want = On ? HostCapacity : 0;
            var room = FindServerRoom();
            var srv = SrvField;
            roomScript old = null;
            if (G.M && G.M.arrayRoomScripts != null && O.HostRoomId >= 0) foreach (var r in G.M.arrayRoomScripts) if (r && r.myID == O.HostRoomId) { old = r; break; }
            try
            {
                if (old != null && (room == null || old != room))
                {
                    srv(old) = Math.Max(0, srv(old) - O.HostApplied);
                    O.HostApplied = 0; O.HostRoomId = -1;
                }
                if (room == null) { O.HostApplied = 0; O.HostRoomId = -1; return; }
                if (O.HostRoomId != room.myID) { O.HostRoomId = room.myID; O.HostApplied = 0; }
                long delta = want - O.HostApplied;
                if (delta != 0)
                {
                    srv(room) = Math.Max(0, srv(room) + delta);
                    O.HostApplied = want;
                }
            }
            catch (Exception e) { Plugin.Err("ApplyHosting", e); }
        }

        /// <summary>Aus dem Hook nach <c>roomScript.UpdateListInventar</c>: Das Spiel hat die Kapazität neu gezählt.</summary>
        public static void OnRoomRecount(roomScript r)
        {
            if (S == null || S.X?.Out == null || !r || r.myID != O.HostRoomId || O.HostApplied <= 0) return;
            try { var srv = SrvField; srv(r) = srv(r) + O.HostApplied; } catch { }
        }

        public static string RentServers(int model, int pkg)
        {
            if (!On) return Loc.T("Auslagerung ist deaktiviert.", "Outsourcing is disabled.");
            if (!HostingAvailable(model, out string why)) return why;
            if (FindServerRoom() == null) return Loc.T("Mietserver brauchen mindestens einen eigenen Serverraum als Netzanbindung.", "Rented servers need at least one own server room as network uplink.");
            long cap = Packages[G.Clamp(pkg, 0, Packages.Length - 1)];
            double monthly = cap / 1000.0 * PricePer1000(model, G.YearF);
            double setup = model == 0 ? monthly : monthly * 0.1;
            if (!G.CanSpend(setup + monthly)) return Loc.T($"Einrichtung und erster Monat kosten {G.MoneyShort(setup + monthly)}.", $"Setup and first month cost {G.MoneyShort(setup + monthly)}.");
            var names = model == 0 ? DcProviders : CloudProviders;
            var h = new HostingContract
            {
                Id = O.NextHostingId++, Model = model, Capacity = cap, MonthlyCost = monthly, StartWeek = G.Now,
                MinUntilWeek = model == 0 ? G.Now + 48 : G.Now + 4, Provider = names[UnityEngine.Random.Range(0, names.Length)],
            };
            G.Pay(setup, Book.Hosting, "host.setup");
            G.Pay(monthly, Book.Hosting, model == 0 ? "host.dc" : "host.cloud");
            h.PaidTotal = setup + monthly;
            Spend("host", setup + monthly);
            AllocateServerCost(setup + monthly);
            O.Hosting.Add(h);
            ApplyHosting();
            News.Add(Loc.T($"{G.Num(cap)} Serverplätze bei {h.Provider} gemietet ({G.MoneyShort(monthly)} im Monat).", $"Rented {G.Num(cap)} server slots from {h.Provider} ({G.MoneyShort(monthly)} per month)."), News.Own);
            return null;
        }

        public static double EndPenalty(HostingContract h)
        {
            if (h.Model == 1 || G.Now >= h.MinUntilWeek) return 0;
            int monthsLeft = (int)Math.Ceiling((h.MinUntilWeek - G.Now) / 4.0);
            return monthsLeft * h.MonthlyCost * 0.5;
        }

        public static string EndHosting(HostingContract h)
        {
            if (h == null || !h.Active) return null;
            double pen = EndPenalty(h);
            if (pen > 0 && !G.CanSpend(pen)) return Loc.T($"Die vorzeitige Kündigung kostet {G.MoneyShort(pen)}.", $"Early termination costs {G.MoneyShort(pen)}.");
            if (pen > 0) { G.Pay(pen, Book.Hosting, "host.dc"); h.PaidTotal += pen; Spend("host", pen); }
            h.Active = false;
            ApplyHosting();
            News.Add(Loc.T($"Mietvertrag mit {h.Provider} beendet ({G.Num(h.Capacity)} Serverplätze).", $"Hosting contract with {h.Provider} ended ({G.Num(h.Capacity)} server slots)."), News.Own);
            return null;
        }

        /// <summary>Verteilt Serverkosten auf die eigenen Online-Spiele (für die Spielstatistik).</summary>
        static void AllocateServerCost(double amount)
        {
            var games = G.AllGames.Where(g => g.isOnMarket && g.IsMyGame() && (g.gameTyp == 1 || g.gameTyp == 2)).ToList();
            if (games.Count == 0) return;
            double tot = games.Sum(g => Weight(g));
            foreach (var g in games)
            {
                double w = tot > 0 ? Weight(g) / tot : 1.0 / games.Count;
                g.costs_server += (long)Math.Round(amount * w);
            }
        }
        static double Weight(gameScript g) => g.gameTyp == 1 ? Math.Max(0, g.abonnements) : Math.Max(0, g.inAppPurchaseWeek) + 1;

        static void MonthlyHosting()
        {
            foreach (var h in O.Hosting.Where(x => x.Active))
            {
                if (h.Model == 1) h.MonthlyCost = h.Capacity / 1000.0 * PricePer1000(1, G.YearF);
                if (!G.CanSpend(h.MonthlyCost))
                {
                    h.Active = false;
                    News.Add(Loc.T($"{h.Provider} schaltet {G.Num(h.Capacity)} Serverplätze ab: Rechnung nicht bezahlt.", $"{h.Provider} shuts down {G.Num(h.Capacity)} server slots: invoice unpaid."), News.Own, -1, true);
                    continue;
                }
                G.Pay(h.MonthlyCost, Book.Hosting, h.Model == 0 ? "host.dc" : "host.cloud");
                h.PaidTotal += h.MonthlyCost;
                Spend("host", h.MonthlyCost);
                AllocateServerCost(h.MonthlyCost);
            }
            // Ausfall (selten): halbe Kapazität für eine Woche, SLA-Gutschrift
            var act = O.Hosting.Where(x => x.Active).ToList();
            if (act.Count > 0 && G.Chance(act.Any(x => x.Model == 0) ? 0.015 : 0.01))
            {
                O.OutageUntil = G.Now + 1;
                double credit = act.Sum(x => x.MonthlyCost) * 0.1;
                G.Earn(credit, Book.OutsourceRefund, "host.sla");
                News.Add(Loc.T($"Störung bei {act[0].Provider}: Die Mietserver laufen eine Woche nur mit halber Kapazität. SLA-Gutschrift: {G.MoneyShort(credit)}.", $"Outage at {act[0].Provider}: rented servers run at half capacity for a week. SLA credit: {G.MoneyShort(credit)}."), News.Own, -1, true);
            }
            ApplyHosting();
        }

        // ===================================================================== Live-Betrieb durch Partner
        public static IEnumerable<gameScript> LiveCandidates =>
            G.AllGames.Where(g => g.isOnMarket && g.developerID == G.PlayerId && g.publisherID == G.PlayerId && (g.gameTyp == 1 || g.gameTyp == 2) && !O.LiveOps.Any(l => l.Active && l.GameId == g.myID));

        public static double LiveShare(Vendor v) => G.Clamp(0.25 + v.Quality * 0.002, 0.25, 0.45);
        public static double LiveFee(Vendor v, gameScript g)
        {
            var c = Cities[G.Clamp(v.City, 0, Cities.Length - 1)];
            double heads = 6 + Math.Max(0, g.gameSize) * 5;
            return heads * Econ.AvgWage(G.YearF) * CityWage(c, G.YearF) / 0.8 / 12.0 * 1.35;
        }
        public static double LiveInterest(Vendor v) => 0.9 + v.Quality * 0.02;

        public static string StartLiveOps(Vendor v, gameScript g, int model)
        {
            if (!On) return Loc.T("Auslagerung ist deaktiviert.", "Outsourcing is disabled.");
            if (v == null || v.Closed || v.Kind != KLive) return Loc.T("Bitte einen Betreiber wählen.", "Please choose an operator.");
            if (!KindAvailable(KLive, out string why)) return why;
            if (!g || !LiveCandidates.Contains(g)) return Loc.T("Bitte ein eigenes MMO oder F2P-Spiel im Handel wählen.", "Please choose an own MMO or F2P game on the market.");
            if (!HasCapacity(v)) return Loc.T($"{v.Name} betreut schon genug Spiele.", $"{v.Name} already runs enough games.");
            var l = new LiveOpsDeal
            {
                Id = O.NextLiveOpsId++, GameId = g.myID, GameName = g.GetNameSimple(), VendorId = v.Id, Model = model,
                Share = LiveShare(v), Fee = LiveFee(v, g), StartWeek = G.Now, LastUmsatz = g.umsatzAbos + g.umsatzInApp, NextContentWeek = G.Now + 16,
            };
            O.LiveOps.Add(l);
            News.Add(Loc.T($"{v.Name} übernimmt den Betrieb von „{l.GameName}“ ({(model == 0 ? G.Pct(l.Share, 0) + " vom Umsatz" : G.MoneyShort(l.Fee) + " im Monat")}).",
                           $"{v.Name} takes over operating \"{l.GameName}\" ({(model == 0 ? G.Pct(l.Share, 0) + " of revenue" : G.MoneyShort(l.Fee) + " per month")})."), News.Own, -1, true);
            return null;
        }

        public static double Buyout(LiveOpsDeal l)
        {
            int months = Math.Max(1, (G.Now - l.StartWeek) / 4);
            double avg = l.PaidTotal / months;
            return Math.Max(l.Model == 1 ? l.Fee : 0, avg) * 3;
        }

        public static string EndLiveOps(LiveOpsDeal l)
        {
            if (l == null || !l.Active) return null;
            double b = Buyout(l);
            if (!G.CanSpend(b)) return Loc.T($"Der Rückkauf der Betriebsrechte kostet {G.MoneyShort(b)}.", $"Buying back the operating rights costs {G.MoneyShort(b)}.");
            G.Pay(b, Book.PartnerShare, "liveops.buyout");
            l.PaidTotal += b; Spend("liveops", b);
            l.Active = false;
            News.Add(Loc.T($"Betrieb von „{l.GameName}“ zurückgeholt (Ablöse {G.MoneyShort(b)}).", $"Operation of \"{l.GameName}\" taken back (buy-out {G.MoneyShort(b)})."), News.Own);
            return null;
        }

        static void MonthlyLiveOps()
        {
            foreach (var l in O.LiveOps.Where(x => x.Active).ToList())
            {
                var g = G.Game(l.GameId); var v = VendorById(l.VendorId);
                if (!g || !g.isOnMarket || v == null || v.Closed)
                {
                    l.Active = false;
                    News.Add(Loc.T($"Live-Betrieb von „{l.GameName}“ endet ({(v == null || v.Closed ? "Betreiber aufgelöst" : "Spiel nicht mehr im Handel")}).", $"Live operation of \"{l.GameName}\" ends ({(v == null || v.Closed ? "operator dissolved" : "game no longer on the market")})."), News.Own, -1, true);
                    continue;
                }
                long ums = g.umsatzAbos + g.umsatzInApp;
                double delta = Math.Max(0, ums - l.LastUmsatz);
                l.LastUmsatz = ums;
                l.RevenueTotal += delta;
                double pay = l.Model == 0 ? delta * l.Share : l.Fee;
                if (pay > 0)
                {
                    G.Pay(pay, Book.PartnerShare, l.Model == 0 ? "liveops.share" : "liveops.fee");
                    l.PaidTotal += pay; Spend("liveops", pay);
                    g.costs_updates += (long)Math.Round(pay);
                }
                // Laufende Pflege: Interesse wie bei Updates, schwächer als ein gutes eigenes Team
                float add = (float)(LiveInterest(v) * G.Rand(0.8, 1.2));
                if (G.Now >= l.NextContentWeek) { add += (float)G.Rand(3, 6) * (float)(v.Quality / 60.0); l.NextContentWeek = G.Now + UnityEngine.Random.Range(14, 22); }
                if (g.gameTyp == 1) g.AddMMOInteresse(add); else g.AddF2PInteresse(add);
                l.InterestAdded += add;
                g.points_bugs = Mathf.Max(0, g.points_bugs * 0.95f);
            }
        }

        // ===================================================================== Tochterstudios helfen bei eigenen Spielen
        public static bool IsHelping(int pubId) => S?.X?.Out != null && O.Helps.Any(h => h.Active && h.PubId == pubId);

        public static IEnumerable<publisherScript> HelpCandidates =>
            Subsidiaries.MySubs.Where(p => Subsidiaries.IsControlled(p.myID) && Subsidiaries.ActiveOrder(p.myID) == null && !p.FindGameInDevelopment() && !IsHelping(p.myID) && !G.IsClosed(p));

        public static int Headcount(publisherScript p)
        {
            if (S.X.Sites.TryGetValue(p.myID, out var s)) return s.Headcount;
            return Math.Max(8, Econ.NpcEmployees(p, G.YearF) / 2);
        }

        public static double HelpWeeklyCost(publisherScript p, double share)
        {
            double wage = Econ.AvgWage(G.YearF) * 0.9;
            if (S.X.Sites.TryGetValue(p.myID, out var s)) wage = Studios.LocalWage(Studios.Cities[G.Clamp(s.City, 0, Studios.Cities.Length - 1)]);
            return Headcount(p) * share * wage / 48.0 * 1.15;
        }

        public static string StartHelp(publisherScript p, gameScript g, double share)
        {
            if (!On) return Loc.T("Auslagerung ist deaktiviert.", "Outsourcing is disabled.");
            if (!p || !HelpCandidates.Contains(p)) return Loc.T("Dieses Studio ist nicht frei.", "This studio isn't available.");
            if (!g || !g.inDevelopment || g.developerID != G.PlayerId) return Loc.T("Bitte ein eigenes Spiel in Entwicklung wählen.", "Please choose an own game in development.");
            var h = new SubHelp { Id = O.NextHelpId++, PubId = p.myID, GameId = g.myID, GameName = g.GetNameSimple(), Share = G.Clamp(share, 0.25, 1), StartWeek = G.Now };
            O.Helps.Add(h);
            p.newGameInWeeks = 999; p.newGameInWeeksORG = 999;
            Plugin.Log.LogInfo($"[Auslagerung] Hilfe {p.GetName()} → {h.GameName}: {Headcount(p)} Leute, {p.stars:0} Sterne, Kosten/Woche {HelpWeeklyCost(p, h.Share):N0}, Einheiten/Woche ~{Math.Max(1, g.devPointsStart_Gesamt) * 0.012 * Math.Pow(Headcount(p) / 30.0, 0.7) * h.Share:N0} von {g.devPointsStart_Gesamt:N0} (offen {g.devPoints_Gesamt:N0})");
            News.Add(Loc.T($"{p.GetName()} unterstützt jetzt „{h.GameName}“ ({G.Pct(h.Share, 0)} der Kapazität).", $"{p.GetName()} now supports \"{h.GameName}\" ({G.Pct(h.Share, 0)} of capacity)."), News.Subs, p.myID, true);
            return null;
        }

        public static void EndHelp(SubHelp h, string reason)
        {
            if (h == null || !h.Active) return;
            h.Active = false;
            var p = G.Pub(h.PubId);
            if (p) { p.newGameInWeeks = 1; }
            News.Add(Loc.T($"{(p ? p.GetName() : "?")} beendet die Hilfe bei „{h.GameName}“ ({reason}). Kosten: {G.MoneyShort(h.CostTotal)}, +{h.PointsAdded:0} Punkte.", $"{(p ? p.GetName() : "?")} stops helping \"{h.GameName}\" ({reason}). Cost: {G.MoneyShort(h.CostTotal)}, +{h.PointsAdded:0} points."), News.Subs, h.PubId);
        }

        /// <summary>Koordination: Das zweite helfende Studio bringt 80 %, das dritte 60 % …</summary>
        public static double Coordination(int rank) => Math.Max(0.35, 1 - 0.2 * rank);

        static void WeeklyHelps()
        {
            foreach (var grp in O.Helps.Where(x => x.Active).GroupBy(x => x.GameId).ToList())
            {
                var g = G.Game(grp.Key);
                int rank = 0;
                foreach (var h in grp.OrderBy(x => x.StartWeek).ToList())
                {
                    var p = G.Pub(h.PubId);
                    if (!p || !G.IsMySub(p) || G.IsClosed(p)) { EndHelp(h, Loc.T("keine Tochter mehr", "no longer a subsidiary")); continue; }
                    if (!g || !g.inDevelopment || g.developerID != G.PlayerId) { EndHelp(h, Loc.T("Spiel fertig", "game finished")); continue; }
                    if (Subsidiaries.ActiveOrder(h.PubId) != null) { EndHelp(h, Loc.T("eigener Auftrag gestartet", "own order started")); continue; }
                    double cost = HelpWeeklyCost(p, h.Share);
                    if (!G.CanSpend(cost)) continue;
                    G.PayGame(cost, 29, "help.sub");
                    Studios.OnSpend(h.PubId, cost);
                    g.costs_entwicklung += (long)Math.Round(cost);
                    h.CostTotal += cost; Spend("help", cost);
                    p.newGameInWeeks = 999; p.newGameInWeeksORG = 999;

                    double eff = Coordination(rank++) * (0.6 + p.stars / 250.0);
                    var sub = Subsidiaries.EnsureSub(h.PubId);
                    eff *= 0.8 + sub.Morale / 250.0;
                    double units = Math.Max(1, g.devPointsStart_Gesamt) * 0.012 * Math.Pow(Headcount(p) / 30.0, 0.7) * h.Share * eff;
                    double perUnit = 0.05 * (20 + p.stars * 0.6);
                    if (g.devPoints_Gesamt > 1)
                    {
                        double cut = Math.Min(units, Math.Max(0, g.devPoints - 1));
                        g.devPoints -= (float)cut;
                        g.devPoints_Gesamt = Mathf.Max(1, g.devPoints_Gesamt - (float)cut);
                        h.WorkDone += cut;
                    }
                    else
                    {
                        // Entwicklung durch: Studio hilft beim Polieren und Bugfixen
                        float b = Mathf.Min(g.points_bugs, (float)(units * 0.4));
                        g.points_bugs -= b;
                    }
                    double pts = units * perUnit;
                    g.points_gameplay += (float)(pts * 0.3); g.points_grafik += (float)(pts * 0.3);
                    g.points_sound += (float)(pts * 0.15); g.points_technik += (float)(pts * 0.25);
                    h.PointsAdded += pts;
                    // Fremde Projekte drücken etwas auf die Stimmung
                    sub.Morale = G.Clamp(sub.Morale - 0.25, 0, 100);
                }
            }
        }

        // ===================================================================== Takt
        public static void Weekly()
        {
            if (!On) { if (S?.X?.Out != null && O.HostApplied != 0) ApplyHosting(); return; }
            if (O.VendorYear < 0) RefreshMarket();
            WeeklyJobs();
            WeeklyHelps();
            Commissions.Weekly();
            OutServices.Weekly();
            ApplyHosting();
        }

        public static void Monthly()
        {
            if (!On) return;
            MonthlyHosting();
            MonthlyLiveOps();
            Commissions.Monthly();
            OutServices.Monthly();
            O.SpendHist.Add((float)O.SpendMonth);
            if (O.SpendHist.Count > 120) O.SpendHist.RemoveAt(0);
            O.SpendMonth = 0;
        }

        public static void YearStart()
        {
            if (!On) return;
            O.SpendLastYear = O.SpendYear; O.SpendYear = new Dictionary<string, double>();
            O.InHouseYear = 0; O.OutYear = 0;
            RefreshMarket();
        }

        public static void AfterLoad()
        {
            if (S.X.Out == null) S.X.Out = new OutState();
            // Die Serverkapazität wird nicht gespeichert. Beim Laden aus einem laufenden Spiel kann der Hook aber noch mit dem
            // alten Zustand gerechnet haben: Serverräume deshalb ohne Zusatz neu zählen lassen und dann einrechnen.
            O.HostApplied = 0; O.HostRoomId = -1;
            try { if (G.M && G.M.arrayRoomScripts != null) foreach (var r in G.M.arrayRoomScripts) if (r && r.typ == 15) r.UpdateListInventar(); } catch (Exception e) { Plugin.Err("RecountServers", e); }
            ApplyHosting();
        }

        public static double SpendOf(Dictionary<string, double> d, string key) => d != null && d.TryGetValue(key, out var v) ? v : 0;
        public static readonly string[] StatKeys = { "gfx", "sfx", "mocap", "qa", "support", "marketing", "merch", "help", "host", "liveops", "ip" };
        public static string StatName(string k)
        {
            switch (k)
            {
                case "gfx": return KindName(KGfx);
                case "sfx": return KindName(KSfx);
                case "mocap": return KindName(KMocap);
                case "qa": return KindName(KQa);
                case "support": return KindName(KSupport);
                case "marketing": return KindName(KMarketing);
                case "merch": return Loc.T("Merchandising (Provisionen)", "Merchandising (fees)");
                case "help": return Loc.T("Tochterstudios (Hilfe)", "Subsidiaries (support)");
                case "host": return Loc.T("Gemietete Server", "Rented servers");
                case "liveops": return Loc.T("Live-Betrieb durch Partner", "Partner live operations");
                default: return Loc.T("Fremdentwickler (IP-Aufträge)", "External developers (IP deals)");
            }
        }
    }
}
