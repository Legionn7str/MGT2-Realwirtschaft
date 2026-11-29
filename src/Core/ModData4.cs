using System;
using System.Collections.Generic;

namespace Realwirtschaft
{
    /// <summary>Auslagerung (seit Version 1.4): Dienstleister, Server-Miete, Live-Betrieb, Tochter-Hilfe und IP-Aufträge.</summary>
    public class OutState
    {
        public List<Vendor> Vendors = new List<Vendor>();
        public int NextVendorId = 1;
        public int VendorYear = -1;                     // letztes Jahr, in dem der Markt aktualisiert wurde
        public List<OutJob> Jobs = new List<OutJob>();
        public int NextJobId = 1;
        public List<HostingContract> Hosting = new List<HostingContract>();
        public int NextHostingId = 1;
        public int HostRoomId = -1;                     // Serverraum, an den die Mietkapazität angebunden ist
        public long HostApplied;                        // aktuell dort eingerechnete Zusatzkapazität
        public int OutageUntil = -1;                    // Ausfall der Mietserver bis Woche
        public List<LiveOpsDeal> LiveOps = new List<LiveOpsDeal>();
        public int NextLiveOpsId = 1;
        public List<SubHelp> Helps = new List<SubHelp>();
        public int NextHelpId = 1;
        public List<IpCommission> Commissions = new List<IpCommission>();
        public int NextCommissionId = 1;
        public List<ServiceContract> Services = new List<ServiceContract>();   // seit 1.5: Support, Marketing, Merchandising
        public int NextServiceId = 1;
        // Statistik: Ausgaben je Bereich (Schlüssel wie Vendor.Kind bzw. "host", "liveops", "help", "ip")
        public Dictionary<string, double> SpendYear = new Dictionary<string, double>();
        public Dictionary<string, double> SpendLastYear = new Dictionary<string, double>();
        public Dictionary<string, double> SpendTotal = new Dictionary<string, double>();
        public double InHouseYear, InHouseTotal;        // geschätzte interne Kosten für dieselbe Arbeit
        public double OutYear, OutTotal;                // tatsächliche Kosten der Dienstleister (nur Arbeitspakete)
        public List<float> SpendHist = new List<float>();
        public double SpendMonth;
        public List<string> EventsShown = new List<string>();
    }

    /// <summary>Externer Dienstleister (fiktiv).</summary>
    public class Vendor
    {
        public int Id;
        public string Name = "";
        public int Kind;                // 0 Grafik, 1 Sound, 2 Motion Capture, 3 QA, 4 Live-Betrieb
        public int City;                // Index in Studios.Cities
        public double Quality = 50;     // 0–100
        public double PriceF = 1.5;     // Aufschlag gegenüber den internen Kosten
        public double Reliability = 0.85;
        public int Slots = 2;           // gleichzeitige Aufträge
        public int FoundedYear;
        public double Rep;              // eigene Erfahrung −1 … +1
        public int JobsDone;
        public bool Closed;
    }

    /// <summary>Arbeitspaket bei einem Dienstleister für ein eigenes Spiel in Entwicklung.</summary>
    public class OutJob
    {
        public int Id;
        public int VendorId;
        public int GameId;
        public string GameName = "";
        public int Kind;                // wie Vendor.Kind (0–3)
        public List<int> Adds = new List<int>();   // Arbeitspakete (Slots 0–5 des Spiels)
        public bool Bugfix;             // QA: zusätzlich Bugs suchen
        public int StartWeek, Weeks, WeeksDone, DelayWeeks;
        public double Price, Paid;
        public double InHouse;          // Kosten im eigenen Studio
        public double Units, UnitsDone; // Arbeitseinheiten wie im Spiel
        public double PerUnit;          // Punkte je Einheit
        public double Roll = 1;         // Ergebnis-Abweichung (0,7–1,25)
        public double PointsAdded, BugsRemoved;
        public int Status;              // 0 läuft, 1 fertig, 2 abgebrochen, 3 gestoppt (Spiel erschienen)
        public bool Rework;             // Nacharbeit angefordert
        public int TotalWeeks => Weeks + DelayWeeks;
    }

    /// <summary>Gemietete Serverkapazität.</summary>
    public class HostingContract
    {
        public int Id;
        public int Model;               // 0 Rechenzentrum (12 Monate fest), 1 Cloud (monatlich)
        public long Capacity;           // Serverplätze (1 Platz = 1 Abonnent/aktiver Spieler)
        public double MonthlyCost;
        public int StartWeek, MinUntilWeek;
        public bool Active = true;
        public double PaidTotal;
        public string Provider = "";
    }

    /// <summary>Betrieb eines MMO/F2P-Spiels durch einen Partner.</summary>
    public class LiveOpsDeal
    {
        public int Id;
        public int GameId;
        public string GameName = "";
        public int VendorId;
        public int Model;               // 0 Umsatzbeteiligung, 1 feste Monatsgebühr
        public double Share;            // Anteil am laufenden Umsatz
        public double Fee;              // Monatsgebühr
        public int StartWeek;
        public bool Active = true;
        public long LastUmsatz;
        public double PaidTotal, RevenueTotal, InterestAdded;
        public int NextContentWeek;
    }

    /// <summary>Tochterstudio unterstützt ein eigenes Spiel.</summary>
    public class SubHelp
    {
        public int Id;
        public int PubId;
        public int GameId;
        public string GameName = "";
        public double Share = 1;        // Anteil der Kapazität (0,25–1)
        public int StartWeek;
        public bool Active = true;
        public double CostTotal, PointsAdded, WorkDone;
    }

    /// <summary>Fremdentwickler arbeitet an einer eigenen IP.</summary>
    public class IpCommission
    {
        public int Id;
        public int DevId;               // NPC-Entwickler
        public string DevName = "";
        public Order Spec = new Order();// Art, Basisspiel, Größe, Zeit, Budget, Vision …
        public int Model;               // 0 Publisher (Vorschuss gegen Tantiemen), 1 Lizenz (Entwickler finanziert und veröffentlicht)
        public double Royalty;          // Modell 0: Anteil des Studios nach Recoup; Modell 1: dein Anteil am Umsatz
        public double Upfront;          // Modell 1: Lizenz-Einmalzahlung an dich
        public double Paid;             // Modell 0: gezahlte Vorschüsse
        public int Status;              // 0 läuft, 1 fertig – wartet auf Veröffentlichung, 2 veröffentlicht, 3 abgebrochen
        public int StartWeek, DoneWeek = -1, ReleaseWeek = -1;
        public int GameId = -1;
        public int Milestone;
        public double Stars;            // Fähigkeit beim Vertragsschluss
        public double ForecastLo = -1, ForecastMid = -1, ForecastHi = -1;
        public double FinalScore = -1;
        public int Review = -1;
        public int BonusTarget;         // seit 1.5: Wertungsbonus für das Studio (0 = keiner)
        public double BonusPct;         // Anteil am Budget
        public int MinRating;           // seit 1.6: Mindestwertung für die Veröffentlichung (0 = keine)
        public int TestScore = -1;      // Testwertung bei Fertigstellung
        public int Extensions, Restarts, Handovers;
        public bool InHouse;            // vom eigenen Studio übernommen
        public bool MinWaived;          // trotz verfehlter Mindestwertung freigegeben
        public double InHouseWeekly;    // Kosten je Woche der eigenen Fertigstellung
        public double InHouseBonus;     // Qualitätsgewinn durch das eigene Studio
        public long LastUmsatz;
        public double RoyaltyPaid;      // Modell 0: an das Studio gezahlt; Modell 1: an dich gezahlt
        public double RevenueTotal;
        public List<string> Log = new List<string>();
        public List<int> EventsSeen = new List<int>();
    }
}
