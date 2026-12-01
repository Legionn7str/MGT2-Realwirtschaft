using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Eigene Controller (seit 1.11). Ein freier Hardwareraum (Konsolenentwicklung ohne Aufgabe) entwickelt
    /// Gamepads, Arcade-Sticks, Lenkräder, Motion- und Pro-Controller. Grundlage ist die im Spiel erforschte
    /// Controller-Technik (Controller I bis Moderner Controller VI), dazu Ausstattungsmerkmale nach Jahr.
    /// Die Mitarbeiter arbeiten sichtbar wie an einer Konsole (Technik-Punkte, Lernen); hat der Raum eine
    /// Aufgabe des Spiels, ruht der Controller. Nach der Entwicklung verkauft er sich jede Woche an die aktiven
    /// Nutzer der Zielplattform – abhängig von Qualität, Preis, Marke, Werbung, Alter und Konjunktur.
    /// Fremde Konsolen kosten Lizenzgebühren je Stück, die eigene Konsole verkauft mehr und bekommt Hype.
    /// </summary>
    public static class Controllers
    {
        public static bool On { get { try { return Cfg.CtrlDev.Value && G.M && !G.M.multiplayer && State.S?.X?.Ctrl != null; } catch { return false; } } }
        static ControllerState C => State.S.X.Ctrl;

        public const int RoomType = 8;              // Konsolenentwicklung
        public const double RetailShare = 0.70;     // Anteil am Ladenpreis, der beim Hersteller ankommt
        public const double LicenseShare = 0.09;    // Lizenz je Stück an fremde Plattformhalter (vom Ladenpreis)

        // ================================================================== Arten
        public class KindDef
        {
            public string De, En, InfoDe, InfoEn;
            public int Year;
            public double Work, Price, CostShare, Attach, PcAttach;
        }

        /// <summary>Preise in Dollar von 2025; Attach = zusätzliche Controller je aktivem Nutzer und Jahr (Drittanbieter).</summary>
        public static readonly KindDef[] Kinds =
        {
            new KindDef { De = "Gamepad", En = "Gamepad", Year = 1976, Work = 900, Price = 50, CostShare = 0.36, Attach = 0.040, PcAttach = 0.018,
                InfoDe = "Der Standard: viele Käufer, starker Wettbewerb.", InfoEn = "The standard: many buyers, strong competition." },
            new KindDef { De = "Arcade-Stick", En = "Arcade stick", Year = 1978, Work = 1100, Price = 110, CostShare = 0.40, Attach = 0.006, PcAttach = 0.004,
                InfoDe = "Für Prügel- und Arcadespiele: kleiner Markt, gute Marge.", InfoEn = "For fighting and arcade games: small market, good margin." },
            new KindDef { De = "Lenkrad", En = "Racing wheel", Year = 1989, Work = 1600, Price = 180, CostShare = 0.45, Attach = 0.004, PcAttach = 0.006,
                InfoDe = "Für Rennspiele: teuer in Entwicklung und Herstellung, hoher Preis.", InfoEn = "For racing games: costly to develop and build, high price." },
            new KindDef { De = "Motion-Controller", En = "Motion controller", Year = 2006, Work = 1400, Price = 60, CostShare = 0.38, Attach = 0.014, PcAttach = 0.004,
                InfoDe = "Bewegungssteuerung für Sport-, Party- und VR-Spiele.", InfoEn = "Motion control for sports, party and VR games." },
            new KindDef { De = "Pro-Controller", En = "Pro controller", Year = 2009, Work = 1500, Price = 90, CostShare = 0.38, Attach = 0.010, PcAttach = 0.008,
                InfoDe = "Premium-Gamepad für ambitionierte Spieler: weniger Käufer, höherer Preis.", InfoEn = "Premium gamepad for dedicated players: fewer buyers, higher price." },
        };

        public static string KindName(int k) => k >= 0 && k < Kinds.Length ? (Loc.De ? Kinds[k].De : Kinds[k].En) : "?";
        public static string KindInfo(int k) => k >= 0 && k < Kinds.Length ? (Loc.De ? Kinds[k].InfoDe : Kinds[k].InfoEn) : "";
        public static bool KindAvailable(int k) => k >= 0 && k < Kinds.Length && G.Year >= Kinds[k].Year;

        // ================================================================== Ausstattung
        public class FeatDef
        {
            public string De, En;
            public int Year, Mask;
            public double Work, Q, Cost;
        }

        const int GP = 1, AS = 2, WH = 4, MO = 8, PRO = 16, ALL = 31;

        /// <summary>Work = Mehraufwand, Q = Qualitätspunkte, Cost = Mehrkosten (Anteil am Grundpreis).</summary>
        public static readonly FeatDef[] Features =
        {
            new FeatDef { De = "Turbo-Tasten", En = "Turbo buttons", Year = 1983, Mask = GP | AS | PRO, Work = 0.06, Q = 2, Cost = 0.02 },
            new FeatDef { De = "Ergonomische Griffe", En = "Ergonomic grips", Year = 1990, Mask = GP | MO | PRO | WH, Work = 0.10, Q = 3, Cost = 0.03 },
            new FeatDef { De = "Vibration (Rumble)", En = "Rumble", Year = 1997, Mask = GP | MO | PRO | WH, Work = 0.15, Q = 5, Cost = 0.06 },
            new FeatDef { De = "Force Feedback", En = "Force feedback", Year = 1997, Mask = WH, Work = 0.30, Q = 10, Cost = 0.25 },
            new FeatDef { De = "Kabellos (Funk)", En = "Wireless", Year = 2001, Mask = ALL, Work = 0.25, Q = 8, Cost = 0.15 },
            new FeatDef { De = "Akku mit USB-Ladung", En = "Rechargeable battery (USB)", Year = 2005, Mask = GP | MO | PRO, Work = 0.10, Q = 4, Cost = 0.08 },
            new FeatDef { De = "Headset-Anschluss", En = "Headset jack", Year = 2005, Mask = GP | PRO | AS, Work = 0.06, Q = 2, Cost = 0.03 },
            new FeatDef { De = "Bewegungssensor (Gyro)", En = "Motion sensor (gyro)", Year = 2006, Mask = GP | MO | PRO, Work = 0.20, Q = 5, Cost = 0.08 },
            new FeatDef { De = "Touchpad", En = "Touchpad", Year = 2013, Mask = GP | PRO, Work = 0.15, Q = 3, Cost = 0.07 },
            new FeatDef { De = "Rückseitige Paddles", En = "Back paddles", Year = 2015, Mask = GP | PRO, Work = 0.12, Q = 5, Cost = 0.07 },
            new FeatDef { De = "RGB-Beleuchtung", En = "RGB lighting", Year = 2016, Mask = ALL, Work = 0.06, Q = 2, Cost = 0.04 },
            new FeatDef { De = "Austauschbare Module", En = "Swappable modules", Year = 2018, Mask = PRO | AS, Work = 0.20, Q = 4, Cost = 0.10 },
            new FeatDef { De = "Direct Drive", En = "Direct drive", Year = 2019, Mask = WH, Work = 0.35, Q = 10, Cost = 0.35 },
            new FeatDef { De = "Adaptive Trigger & Haptik", En = "Adaptive triggers & haptics", Year = 2020, Mask = GP | PRO, Work = 0.25, Q = 7, Cost = 0.12 },
            new FeatDef { De = "Optische Schalter", En = "Optical switches", Year = 2021, Mask = AS | PRO, Work = 0.10, Q = 4, Cost = 0.05 },
            new FeatDef { De = "Hall-Effekt-Sticks (kein Drift)", En = "Hall effect sticks (no drift)", Year = 2023, Mask = GP | PRO | MO | AS, Work = 0.12, Q = 6, Cost = 0.06 },
        };

        public static string FeatName(int f) => f >= 0 && f < Features.Length ? (Loc.De ? Features[f].De : Features[f].En) : "?";
        public static bool FeatFits(int f, int kind) => f >= 0 && f < Features.Length && (Features[f].Mask & (1 << kind)) != 0;
        public static IEnumerable<int> FeaturesFor(int kind) => Enumerable.Range(0, Features.Length).Where(f => FeatFits(f, kind) && Features[f].Year <= G.Year);

        public static readonly string[][] CareNames =
        {
            new[] { "Schnell (−30 % Aufwand, schlechtere Qualität)", "Fast (−30% effort, lower quality)" },
            new[] { "Normal", "Normal" },
            new[] { "Gründlich (+50 % Aufwand, bessere Qualität)", "Thorough (+50% effort, better quality)" },
        };
        public static string CareName(int c) => Loc.De ? CareNames[G.Clamp(c, 0, 2)][0] : CareNames[G.Clamp(c, 0, 2)][1];
        static double CareWork(int c) => c == 0 ? 0.7 : c == 2 ? 1.5 : 1.0;
        static double CareQ(int c) => c == 0 ? -7 : c == 2 ? 6 : 0;

        // ================================================================== Controller-Technik des Spiels
        static hardware HW { get { try { return G.M.hardware_ ? G.M.hardware_ : G.Main.GetComponent<hardware>(); } catch { return null; } } }
        const int CompController = 7;

        /// <summary>Alle Controller-Komponenten des Spiels (Hardware-Typ 7).</summary>
        static IEnumerable<int> AllComps()
        {
            var h = HW;
            if (!h || h.hardware_TYP == null) yield break;
            for (int i = 0; i < h.hardware_TYP.Length; i++) if (h.hardware_TYP[i] == CompController) yield return i;
        }

        /// <summary>Wie beim Konsolenbau des Spiels: Die Stufe muss erschienen (freigeschaltet) und erforscht sein (seit 1.12.6).</summary>
        static bool Usable(hardware h, int i)
        {
            try { return h.hardware_UNLOCK != null && i < h.hardware_UNLOCK.Length && h.hardware_UNLOCK[i] && h.IsErforscht(i); }
            catch { return false; }
        }

        /// <summary>Selbst erforschte und bereits erschienene Controller-Technik, neueste zuerst.</summary>
        public static List<int> ResearchedComps()
        {
            var h = HW;
            if (!h) return new List<int>();
            return AllComps().Where(i => Usable(h, i)).OrderByDescending(i => h.hardware_TECH[i]).ToList();
        }

        /// <summary>Nächste Stufe, die noch fehlt: Name, ab wann es sie gibt und ob sie noch erforscht werden muss.</summary>
        public static string NextCompInfo()
        {
            var h = HW; if (!h) return "";
            try
            {
                int have = ResearchedComps().Select(i => h.hardware_TECH[i]).DefaultIfEmpty(0).Max();
                int next = AllComps().Where(i => !Usable(h, i) && h.hardware_TECH[i] > have).OrderBy(i => h.hardware_TECH[i]).DefaultIfEmpty(-1).First();
                if (next < 0) return "";
                bool unlocked = h.hardware_UNLOCK[next];
                string when = h.hardware_DATE_YEAR[next] > 0 ? $"{h.hardware_DATE_MONTH[next]:00}/{h.hardware_DATE_YEAR[next]}" : "?";
                return unlocked
                    ? Loc.T($"Nächste Stufe: {CompName(next)} – jetzt in der Hardware-Forschung erforschbar.", $"Next level: {CompName(next)} – can be researched in hardware research now.")
                    : Loc.T($"Nächste Stufe: {CompName(next)} – erscheint {when}, danach erforschen.", $"Next level: {CompName(next)} – appears {when}, then research it.");
            }
            catch { return ""; }
        }

        public static string CompName(int i) { try { return i >= 0 && HW ? HW.GetName(i) : "–"; } catch { return "#" + i; } }
        public static int CompTech(int i) { try { return i >= 0 && HW ? Math.Max(1, HW.hardware_TECH[i]) : 1; } catch { return 1; } }

        /// <summary>Beste Controller-Technik, die es auf dem Markt schon gibt (auch von anderen erforscht).</summary>
        public static int BestMarketTech()
        {
            var h = HW; int best = 1;
            if (!h) return best;
            foreach (int i in AllComps())
            {
                try
                {
                    bool out_ = h.hardware_DATE_YEAR[i] < G.Year || (h.hardware_DATE_YEAR[i] == G.Year && h.hardware_DATE_MONTH[i] <= G.Month);
                    if ((out_ || Usable(h, i)) && h.hardware_TECH[i] > best) best = h.hardware_TECH[i];
                }
                catch { }
            }
            return best;
        }

        // ================================================================== Plattformen
        public static bool PlatformFits(platformScript p)
        {
            try { return p && (p.typ == 0 || p.typ == 1) && p.isUnlocked && !p.vomMarktGenommen; } catch { return false; }
        }

        public static List<platformScript> TargetPlatforms() =>
            G.Platforms.Where(PlatformFits).OrderByDescending(p => p.ownerID == G.PlayerId).ThenByDescending(p => p.GetAktiveNutzer()).ToList();

        public static platformScript Plat(int id) => id < 0 ? null : G.Platforms.FirstOrDefault(p => p.myID == id);
        public static bool OwnPlatform(platformScript p) => p && p.ownerID == G.PlayerId;
        public static bool PaysLicense(platformScript p) => p && p.typ != 0 && !OwnPlatform(p);
        public static string PlatName(int id) { var p = Plat(id); try { return p ? p.GetName() : "?"; } catch { return "?"; } }

        // ================================================================== Räume
        public static IEnumerable<roomScript> HardwareRooms()
        {
            if (!G.M || G.M.arrayRoomScripts == null) yield break;
            foreach (var r in G.M.arrayRoomScripts) if (r && r.typ == RoomType) yield return r;
        }

        public static string RoomName(roomScript r)
        {
            if (!r) return "?";
            if (!string.IsNullOrEmpty(r.myName)) return r.myName;
            int n = 1;
            foreach (var o in HardwareRooms().OrderBy(x => x.myID)) { if (o == r) break; n++; }
            return Loc.T("Hardwareraum ", "Hardware room ") + n;
        }

        public static roomScript Room(int id) => HardwareRooms().FirstOrDefault(r => r.myID == id);
        public static List<characterScript> Staff(roomScript r) => r ? G.Employees.Where(c => { try { return c && c.roomID == r.myID; } catch { return false; } }).ToList() : new List<characterScript>();
        public static ControllerProduct ProjectIn(int roomId) => On ? C.Products.FirstOrDefault(p => p.Status == 0 && p.RoomId == roomId) : null;

        /// <summary>Warum ruht die Entwicklung? null = es wird gearbeitet.</summary>
        public static string Pause(ControllerProduct p)
        {
            var r = Room(p.RoomId);
            if (!r) return Loc.T("Raum existiert nicht mehr – anderen Raum wählen", "room no longer exists – pick another room");
            if (r.taskID != -1) return Loc.T("der Raum hat eine Aufgabe des Spiels", "the room has a game task");
            if (r.pause) return Loc.T("Raum pausiert", "room paused");
            if (Staff(r).Count == 0) return Loc.T("keine Mitarbeiter im Raum", "no staff in the room");
            return null;
        }

        /// <summary>Grobe Schätzung: etwa 0,6 Punkte je Technik-Punkt eines Mitarbeiters und Woche.</summary>
        public static double EstimateRate(roomScript r)
        {
            double s = 0;
            foreach (var c in Staff(r)) { try { s += Math.Max(5, c.s_technik) * 0.6; } catch { } }
            return s;
        }

        public static double Rate(ControllerProduct p) => p.WorkLastWeek > 0 ? p.WorkLastWeek : EstimateRate(Room(p.RoomId));

        // Räume mit laufendem Controller-Projekt (für den Arbeits-Hook, der in jedem Frame läuft)
        public static readonly HashSet<int> ActiveRooms = new HashSet<int>();

        public static void RefreshRooms()
        {
            ActiveRooms.Clear();
            if (!On) return;
            foreach (var p in C.Products) if (p.Status == 0 && p.RoomId >= 0) ActiveRooms.Add(p.RoomId);
        }

        public static void ResetCaches() { ActiveRooms.Clear(); }

        public static void AfterLoad() => RefreshRooms();

        // ================================================================== Kalkulation
        static double PriceIndex() => 0.35 + 0.65 * Econ.Cpi();
        public static double BasePrice(int kind) => Kinds[kind].Price * PriceIndex();
        static double FeatCost(IEnumerable<int> f) => f.Where(i => i >= 0 && i < Features.Length).Sum(i => Features[i].Cost);

        public class Plan
        {
            public double Work, DevCost, UnitCost, FairPrice, License, ExpectedQ, Units, Weeks;
            public string Error;
        }

        public static double WorkFor(int kind, int tech, IEnumerable<int> feats, int care)
            => Kinds[kind].Work * (1 + 0.15 * (tech - 1)) * (1 + feats.Where(i => i >= 0 && i < Features.Length).Sum(i => Features[i].Work)) * CareWork(care);

        public static double UnitCostFor(int kind, IEnumerable<int> feats) => BasePrice(kind) * Kinds[kind].CostShare * (1 + 1.4 * FeatCost(feats));

        /// <summary>Marktüblicher Ladenpreis: Grundpreis plus Ausstattung, gute Qualität darf mehr kosten.</summary>
        public static double FairPriceFor(int kind, IEnumerable<int> feats, double quality) => BasePrice(kind) * (1 + 1.5 * FeatCost(feats)) * (0.8 + 0.4 * quality / 100.0);

        /// <summary>Werkzeuge, Prototypen, Zertifizierung: einmalig beim Start.</summary>
        public static double DevCostFor(int kind, IEnumerable<int> feats, platformScript p)
        {
            double c = BasePrice(kind) * 4000 * (1 + FeatCost(feats));
            if (PaysLicense(p)) c += 60000 * Econ.Cpi();   // Zertifizierung beim Plattformhalter
            return c;
        }

        /// <summary>Qualität 0–100: Technikstufe im Vergleich zum Markt, Ausstattung, Technik-Können des Teams, Sorgfalt.</summary>
        public static double QualityFor(int kind, int tech, IEnumerable<int> feats, int care, double skill)
        {
            double techRatio = G.Clamp((double)tech / Math.Max(1, BestMarketTech()), 0.1, 1.0);
            var avail = FeaturesFor(kind).ToList();
            double qAvail = avail.Sum(f => Features[f].Q);
            double featRatio = qAvail <= 0 ? 0.7 : G.Clamp(feats.Where(f => f >= 0 && f < Features.Length).Sum(f => Features[f].Q) / qAvail, 0, 1);
            double q = 20 + 40 * Math.Pow(techRatio, 1.5) + 22 * featRatio + 13 * G.Clamp(skill / 100.0, 0, 1) + CareQ(care);
            return G.Clamp(q, 5, 100);
        }

        public static Plan PlanFor(int kind, int comp, IList<int> feats, int care, platformScript p, roomScript r, double price)
        {
            var pl = new Plan();
            if (!KindAvailable(kind)) { pl.Error = Loc.T("Diese Art gibt es noch nicht.", "This type does not exist yet."); return pl; }
            if (comp < 0) { pl.Error = Loc.T("Erforsche zuerst Controller-Technik (Hardware-Forschung).", "Research controller technology first (hardware research)."); return pl; }
            int tech = CompTech(comp);
            pl.Work = WorkFor(kind, tech, feats, care);
            pl.DevCost = DevCostFor(kind, feats, p);
            pl.UnitCost = UnitCostFor(kind, feats);
            double skill = r ? (Staff(r).Select(c => (double)c.s_technik).DefaultIfEmpty(30).Average()) : 30;
            pl.ExpectedQ = QualityFor(kind, tech, feats, care, skill);
            pl.FairPrice = FairPriceFor(kind, feats, pl.ExpectedQ);
            pl.License = PaysLicense(p) ? price * LicenseShare : 0;
            double rate = r ? EstimateRate(r) : 0;
            pl.Weeks = rate > 0 ? Math.Ceiling(pl.Work / rate) : -1;
            if (p) pl.Units = YearDemand(kind, p, pl.ExpectedQ, price, pl.FairPrice, tech, 0);
            if (!p) pl.Error = Loc.T("Wähle eine Zielplattform.", "Pick a target platform.");
            else if (!PlatformFits(p)) pl.Error = Loc.T("Die Plattform ist nicht (mehr) im Handel.", "The platform is not (or no longer) on the market.");
            else if (!r) pl.Error = Loc.T("Wähle einen freien Hardwareraum.", "Pick a free hardware room.");
            else if (ProjectIn(r.myID) != null) pl.Error = Loc.T("In diesem Raum entsteht schon ein Controller.", "A controller is already being built in this room.");
            else if (price <= pl.UnitCost * 0.5) pl.Error = Loc.T("Der Preis ist viel zu niedrig.", "The price is far too low.");
            else if (!G.UnlimitedMoney && G.M.NotEnoughMoney(Math.Max(1, (long)pl.DevCost))) pl.Error = Loc.T($"Nicht genug Geld ({G.MoneyShort(pl.DevCost)}).", $"Not enough money ({G.MoneyShort(pl.DevCost)}).");
            return pl;
        }

        // ================================================================== Nachfrage
        static double Season()
        {
            switch (G.Month)
            {
                case 11: return 1.30;
                case 12: return 1.70;
                case 1: return 0.80;
                case 2: return 0.85;
                default: return 1.0;
            }
        }

        /// <summary>Erwarteter Absatz pro Jahr (ohne Saison, Werbung und Zufall).</summary>
        public static double YearDemand(int kind, platformScript p, double quality, double price, double fair, int tech, int ageWeeks, int sameShelf = 1)
        {
            if (!p || price <= 0) return 0;
            double users = 0; try { users = p.GetAktiveNutzer(); } catch { }
            double attach = p.typ == 0 ? Kinds[kind].PcAttach : Kinds[kind].Attach;
            if (OwnPlatform(p)) attach *= 2.2;
            double qf = G.Clamp(Math.Pow(quality / 60.0, 2), 0.08, 3);
            double pf = G.Clamp(Math.Pow(fair / price, 2), 0.03, 2.5);
            double bf = 0.6 + (On ? C.Brand : 0) / 100.0 * 0.9;
            double life = ageWeeks < 6 ? 0.55 + 0.075 * ageWeeks : Math.Exp(-(ageWeeks - 6) / 144.0);
            double obs = Math.Pow(0.75, Math.Max(0, BestMarketTech() - tech));
            double macro = 1; try { macro = Macro.Current; } catch { }
            return users * attach * qf * pf * bf * life * obs * macro / Math.Sqrt(Math.Max(1, sameShelf));
        }

        // ================================================================== Projekt starten / abbrechen
        public static string Start(string name, int kind, int comp, IList<int> feats, int care, platformScript p, roomScript r, double price)
        {
            if (!On) return Loc.T("Controller sind ausgeschaltet.", "Controllers are disabled.");
            var pl = PlanFor(kind, comp, feats, care, p, r, price);
            if (pl.Error != null) return pl.Error;
            var prod = new ControllerProduct
            {
                Id = C.NextId++,
                Name = string.IsNullOrWhiteSpace(name) ? DefaultName(kind) : name.Trim(),
                Kind = kind, Comp = comp, Tech = CompTech(comp), Care = care,
                Features = feats.Where(f => FeatFits(f, kind)).Distinct().ToList(),
                Platform = p.myID, RoomId = r.myID, Status = 0, StartWeek = G.Now,
                WorkTotal = pl.Work, DevCost = pl.DevCost, Price = Math.Round(price, 2), UnitCost = pl.UnitCost,
            };
            G.PayGame(pl.DevCost, 22, "ctrl.dev");
            C.Products.Add(prod);
            RefreshRooms();
            News.Add(Loc.T($"Controller „{prod.Name}“ ({KindName(kind)} für {p.GetName()}) in Entwicklung: {RoomName(r)}.", $"Controller \"{prod.Name}\" ({KindName(kind)} for {p.GetName()}) in development: {RoomName(r)}."), News.Own, G.PlayerId);
            return null;
        }

        public static string DefaultName(int kind)
        {
            string co = "Mad"; try { co = G.CompanyName.Split(' ')[0]; } catch { }
            string[] de = { "Pad", "Stick", "Racer", "Motion", "Pro" };
            int n = On ? C.Products.Count(p => p.Kind == kind) + 1 : 1;
            return $"{co} {de[G.Clamp(kind, 0, 4)]}" + (n > 1 ? " " + n : "");
        }

        public static string Cancel(ControllerProduct p)
        {
            if (p == null || p.Status != 0) return Loc.T("Nicht in Entwicklung.", "Not in development.");
            C.Products.Remove(p);
            RefreshRooms();
            return null;
        }

        public static string MoveRoom(ControllerProduct p, roomScript r)
        {
            if (p == null || p.Status != 0) return Loc.T("Nicht in Entwicklung.", "Not in development.");
            if (!r) return Loc.T("Kein Raum.", "No room.");
            var o = ProjectIn(r.myID);
            if (o != null && o != p) return Loc.T("In diesem Raum entsteht schon ein Controller.", "A controller is already being built in this room.");
            p.RoomId = r.myID;
            RefreshRooms();
            return null;
        }

        // ================================================================== Arbeit (aus dem Hook)
        static readonly MethodInfo MiResult = AccessTools.Method(typeof(characterScript), "GetWorkResult");
        static readonly MethodInfo MiPop = AccessTools.Method(typeof(characterScript), "CreatePopInSeconds");
        static readonly MethodInfo MiLearn = AccessTools.Method(typeof(characterScript), "Learn");
        static readonly MethodInfo MiCritic = AccessTools.Method(typeof(characterScript), "GetCritic");
        static readonly FieldInfo FiPopHw = AccessTools.Field(typeof(characterScript), "ePop_Hardware");

        static float Points(characterScript c)
        {
            float desk = 1f;
            try { desk = (c.objectUsingS_.qualitaet - 1) / 10f + 1f; } catch { }
            float pts = UnityEngine.Random.Range(0.1f, Math.Max(0.11f, c.s_technik * 0.1f)) * desk;
            try { if (MiResult != null) pts = (float)MiResult.Invoke(c, new object[] { pts }); } catch { }
            return pts;
        }

        static void Pop(characterScript c, float pts, float wait, bool visible)
        {
            try
            {
                if (!visible || MiPop == null || (c.settings_ && c.settings_.disableWorkIcons)) return;
                int id = FiPopHw != null ? (int)FiPopHw.GetValue(c) : 16;
                c.StartCoroutine((IEnumerator)MiPop.Invoke(c, new object[] { id, pts, wait, 13 }));
            }
            catch { }
        }

        /// <summary>Ein Arbeitsschritt eines Mitarbeiters im Hardwareraum (wie WORK_Hardware des Spiels).</summary>
        public static void WorkTick(characterScript c, roomScript r, bool visible)
        {
            var p = ProjectIn(r.myID);
            if (p == null) { RefreshRooms(); return; }
            bool critic = false;
            try { if (MiCritic != null) critic = (bool)MiCritic.Invoke(c, new object[] { 0 }); } catch { }
            float pts = Points(c);
            Pop(c, pts, 0f, visible);
            double total = pts;
            if (critic) { float extra = Points(c); Pop(c, extra, 0.4f, visible); total += extra; }
            p.Work += total;
            p.WorkWeek += total;
            p.SkillSum += c.s_technik; p.SkillN++;
            try { MiLearn?.Invoke(c, new object[] { false, false, false, false, false, false, true, false }); } catch { }
            if (p.Work >= p.WorkTotal) Complete(p);
        }

        // ================================================================== Fertigstellung
        static void Complete(ControllerProduct p)
        {
            double skill = p.SkillN > 0 ? p.SkillSum / p.SkillN : 30;
            p.Quality = Math.Round(G.Clamp(QualityFor(p.Kind, p.Tech, p.Features, p.Care, skill) + G.Rand(-3, 3), 5, 100));
            p.FairPrice = FairPriceFor(p.Kind, p.Features, p.Quality);
            p.UnitCost = UnitCostFor(p.Kind, p.Features);
            p.Work = p.WorkTotal;
            p.Status = 1;
            p.ReleaseWeek = G.Now;
            p.Hype = 30;
            var plat = Plat(p.Platform);
            // Produktionsanlauf (Werkzeuge, erste Charge)
            double tooling = BasePrice(p.Kind) * 2500 * (1 + FeatCost(p.Features));
            G.PayGame(tooling, 23, "ctrl.tooling");
            p.DevCost += tooling;
            p.Profit -= p.DevCost;
            C.Released++;
            C.Brand = G.Clamp(C.Brand + (p.Quality - 45) * 0.25, 0, 100);
            if (OwnPlatform(plat)) { try { plat.hype = Mathf.Min(100f, plat.hype + (float)(p.Quality / 10.0)); } catch { } }
            RefreshRooms();
            string verdict = p.Quality >= 80 ? Loc.T("hervorragend", "excellent") : p.Quality >= 60 ? Loc.T("gut", "good") : p.Quality >= 40 ? Loc.T("mittelmäßig", "mediocre") : Loc.T("schwach", "weak");
            G.TickerNow(Loc.T($"Controller „{p.Name}“ ist fertig und im Handel: Qualität {p.Quality:0} ({verdict}), {G.Price(p.Price)}.", $"Controller \"{p.Name}\" is done and on sale: quality {p.Quality:0} ({verdict}), {G.Price(p.Price)}."));
            News.Add(Loc.T($"Controller „{p.Name}“ erschienen ({KindName(p.Kind)}, {PlatName(p.Platform)}), Qualität {p.Quality:0}.", $"Controller \"{p.Name}\" released ({KindName(p.Kind)}, {PlatName(p.Platform)}), quality {p.Quality:0}."), News.Own, G.PlayerId);
        }

        // ================================================================== Handel
        public static IEnumerable<ControllerProduct> InDev => On ? C.Products.Where(p => p.Status == 0) : Enumerable.Empty<ControllerProduct>();
        public static IEnumerable<ControllerProduct> OnMarket => On ? C.Products.Where(p => p.Status == 1) : Enumerable.Empty<ControllerProduct>();
        public static IEnumerable<ControllerProduct> Ended => On ? C.Products.Where(p => p.Status == 2) : Enumerable.Empty<ControllerProduct>();

        public static int AgeWeeks(ControllerProduct p) => p.ReleaseWeek < 0 ? 0 : Math.Max(0, G.Now - p.ReleaseWeek);
        static int Shelf(ControllerProduct p) => OnMarket.Count(o => o.Platform == p.Platform && o.Kind == p.Kind);

        /// <summary>Herstellkosten sinken mit der Erfahrung (je Jahr am Markt etwa 12 %, höchstens 40 %).</summary>
        public static double CurrentUnitCost(ControllerProduct p) => p.UnitCost * Math.Max(0.6, Math.Pow(0.88, AgeWeeks(p) / 48.0));

        public static double ExpectedYear(ControllerProduct p) => YearDemand(p.Kind, Plat(p.Platform), p.Quality, p.Price, p.FairPrice, p.Tech, AgeWeeks(p), Shelf(p));

        public static double MarginPerUnit(ControllerProduct p)
        {
            var plat = Plat(p.Platform);
            return p.Price * RetailShare - CurrentUnitCost(p) - (PaysLicense(plat) ? p.Price * LicenseShare : 0);
        }

        public static string SetPrice(ControllerProduct p, double price)
        {
            if (p == null || p.Status == 2) return Loc.T("Nicht im Handel.", "Not on sale.");
            p.Price = Math.Max(1, Math.Round(price, 2));
            return null;
        }

        /// <summary>Werbekampagne: mindestens 50.000 $ (2025), sonst etwa 4 % des erwarteten Jahresumsatzes.</summary>
        public static double AdCost(ControllerProduct p) => Math.Max(50000 * Econ.Cpi(), ExpectedYear(p) * p.Price * RetailShare * 0.04);

        public static string Advertise(ControllerProduct p)
        {
            if (p == null || p.Status != 1) return Loc.T("Nicht im Handel.", "Not on sale.");
            if (p.Hype >= 90) return Loc.T("Die Werbung läuft noch – mehr bringt gerade nichts.", "Ads are still running – more won't help right now.");
            double cost = AdCost(p);
            if (!G.UnlimitedMoney && G.M.NotEnoughMoney((long)cost)) return Loc.T($"Nicht genug Geld ({G.MoneyShort(cost)}).", $"Not enough money ({G.MoneyShort(cost)}).");
            G.PayGame(cost, 12, "ctrl.marketing");
            p.Hype = Math.Min(100, p.Hype + 40);
            p.Profit -= cost;
            return null;
        }

        public static string Discontinue(ControllerProduct p)
        {
            if (p == null || p.Status != 1) return Loc.T("Nicht im Handel.", "Not on sale.");
            p.Status = 2; p.EndWeek = G.Now; p.SoldWeek = 0; p.RevWeek = 0; p.ProfitWeek = 0;
            return null;
        }

        // ================================================================== Wochentakt
        public static void Weekly()
        {
            if (!On) { ActiveRooms.Clear(); return; }
            foreach (var p in C.Products.Where(x => x.Status == 0))
            {
                p.WorkLastWeek = p.WorkWeek;
                p.WorkWeek = 0;
            }
            foreach (var p in C.Products.Where(x => x.Status == 1).ToList()) Sell(p);
            // Marke: ohne Produkte im Handel verblasst sie langsam
            if (!C.Products.Any(x => x.Status == 1)) C.Brand = Math.Max(0, C.Brand - 0.08);
            RefreshRooms();
        }

        static void Sell(ControllerProduct p)
        {
            var plat = Plat(p.Platform);
            double units = ExpectedYear(p) / 48.0 * Season() * (1 + p.Hype / 100.0) * G.Rand(0.9, 1.1);
            long n = (long)Math.Floor(units);
            if (G.Chance(units - n)) n++;
            p.Hype = Math.Max(0, p.Hype * 0.9 - 0.5);
            p.SoldWeek = n;
            if (n <= 0) { p.RevWeek = 0; p.ProfitWeek = 0; LowSales(p, plat); return; }
            double rev = n * p.Price * RetailShare;
            double cost = n * CurrentUnitCost(p);
            double lic = PaysLicense(plat) ? n * p.Price * LicenseShare : 0;
            G.EarnGame(rev, 9, "ctrl.sales");
            G.PayGame(cost, 23, "ctrl.production");
            if (lic > 0) G.PayGame(lic, 7, "ctrl.license");
            p.Sold += n; C.SoldTotal += n;
            p.Revenue += rev;
            p.RevWeek = rev; p.ProfitWeek = rev - cost - lic;
            p.Profit += p.ProfitWeek;
            C.RevenueYear += rev; C.ProfitYear += p.ProfitWeek;
            // Zufriedene Käufer stärken die Marke
            C.Brand = G.Clamp(C.Brand + (p.Quality - 50) / 50.0 * Math.Min(0.15, Math.Log10(1 + n) * 0.03), 0, 100);
            LowSales(p, plat);
        }

        static void LowSales(ControllerProduct p, platformScript plat)
        {
            bool gone = !plat || (plat.vomMarktGenommen && plat.GetAktiveNutzer() <= 0);
            p.LowWeeks = p.SoldWeek < 20 ? p.LowWeeks + 1 : 0;
            if (gone || (p.LowWeeks >= 24 && AgeWeeks(p) > 48))
            {
                Discontinue(p);
                News.Add(Loc.T($"Controller „{p.Name}“ eingestellt: kaum noch Nachfrage. Verkauft: {G.Num(p.Sold)}, Gewinn: {G.MoneyShort(p.Profit)}.", $"Controller \"{p.Name}\" discontinued: hardly any demand left. Sold: {G.Num(p.Sold)}, profit: {G.MoneyShort(p.Profit)}."), News.Own, G.PlayerId, true);
            }
        }

        public static void YearEnd()
        {
            if (!On) return;
            C.RevenueLastYear = C.RevenueYear; C.ProfitLastYear = C.ProfitYear;
            C.RevenueYear = 0; C.ProfitYear = 0;
        }

        // ================================================================== Hinweise
        public static IEnumerable<Reports.Alert> Alerts()
        {
            if (!On) yield break;
            foreach (var p in C.Products.Where(x => x.Status == 0).ToList())
            {
                string why = Pause(p);
                if (why == null && p.StartWeek >= 0 && G.Now - p.StartWeek >= 2 && p.WorkLastWeek <= 0)
                    why = Loc.T("letzte Woche kein Fortschritt – sitzen die Mitarbeiter an ihren Arbeitsplätzen?", "no progress last week – are the staff at their desks?");
                if (why == null) continue;
                yield return new Reports.Alert { Level = 1, Bar = "prod", Link = "w:CtrlWin:0", Entry = "w:CtrlWin", Text = Loc.T($"Controller „{p.Name}“ ruht: {why}", $"Controller \"{p.Name}\" is on hold: {why}") };
            }
            foreach (var p in C.Products.Where(x => x.Status == 1 && x.SoldWeek > 0 && x.ProfitWeek < 0).ToList())
                yield return new Reports.Alert { Level = 1, Bar = "prod", Link = "w:CtrlWin:0", Entry = "w:CtrlWin", Text = Loc.T($"Controller „{p.Name}“ macht pro Stück Verlust – Preis prüfen", $"Controller \"{p.Name}\" loses money per unit – check the price") };
        }
    }
}
