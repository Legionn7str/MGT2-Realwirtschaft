using System.Collections.Generic;

namespace Realwirtschaft
{
    // ======================================================================= Version 1.11: Bank, Controller

    /// <summary>Erweiterte Bank: Kredite mit Laufzeit neben dem Kontokorrent des Spiels.</summary>
    public class BankState
    {
        public List<BankLoan> Loans = new List<BankLoan>();
        public int NextId = 1;
        /// <summary>Bankbeziehung 0–100: pünktliche Raten verbessern sie, ein Konto im Minus verschlechtert sie.</summary>
        public double Relationship = 50;
        public int BridgeOfferedWeek = -999;
    }

    public class BankLoan
    {
        public int Id;
        public int Kind;                  // 0 Betriebsmittel, 1 Investition, 2 Förderkredit, 3 Überbrückung
        public double Principal;          // ursprünglicher Betrag
        public double Outstanding;        // Restschuld
        public double Rate;               // Zins p. a.
        public int Months, MonthsLeft;
        public int GraceLeft;             // tilgungsfreie Monate
        public bool Bullet;               // Tilgung in einem Betrag am Ende (Überbrückung)
        public bool Collateral;           // Marken (IP) verpfändet
        public bool Penalty;              // Auflagen verletzt: Zinsaufschlag
        public double InterestPaid;
        public int StartWeek;
        public bool Repaid;
    }

    /// <summary>Eigene Controller und Zubehör aus der Hardwareabteilung.</summary>
    public class ControllerState
    {
        public List<ControllerProduct> Products = new List<ControllerProduct>();
        public int NextId = 1;
        public double Brand;              // Markenstärke 0–100
        public double RevenueYear, ProfitYear, RevenueLastYear, ProfitLastYear;
        public long SoldTotal;
        public int Released;              // Anzahl veröffentlichter Controller
    }

    public class ControllerProduct
    {
        public int Id;
        public string Name = "";
        public int Kind;                  // 0 Gamepad, 1 Arcade-Stick, 2 Lenkrad, 3 Motion-Controller, 4 Pro-Controller
        public List<int> Features = new List<int>();
        public int Platform = -1;         // Zielplattform (PC oder Konsole)
        public int RoomId = -1;           // Hardwareraum, der entwickelt
        public int Status;                // 0 in Entwicklung, 1 im Handel, 2 eingestellt
        public double Work, WorkTotal;    // Entwicklungspunkte (erledigt / gesamt)
        public double DevCost;            // bisher für die Entwicklung ausgegeben
        public double Quality;            // 0–100 nach Abschluss
        public double Price;              // Verkaufspreis
        public double UnitCost;           // Herstellkosten je Stück
        public int ReleaseWeek = -1, EndWeek = -1;
        public long Sold, SoldWeek;
        public double Revenue, Profit;
        public double License;            // Lizenzgebühr je Stück an den Plattformhalter (fremde Konsolen)
        public int Comp = -1;             // erforschte Controller-Technik (Hardware-Komponente des Spiels)
        public int Tech = 1;              // deren Technikstufe
        public int Care = 1;              // Sorgfalt: 0 schnell, 1 normal, 2 gründlich
        public double SkillSum; public int SkillN;
        public double WorkWeek, WorkLastWeek;
        public double Hype;               // 0–100, Werbung und Neuheit
        public double FairPrice;          // marktüblicher Preis zum Release
        public int LowWeeks;              // Wochen mit sehr wenig Absatz (automatisch einstellen)
        public double RevWeek, ProfitWeek;  // letzte Verkaufswoche
        public int StartWeek = -1;
    }
}
