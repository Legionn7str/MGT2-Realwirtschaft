using System;
using System.Collections.Generic;

namespace Realwirtschaft
{
    /// <summary>Halbleitersparte (seit Version 1.3). Eigene Chips liegen nur in den Mod-Daten, nicht in den Hardware-Arrays des Spiels.</summary>
    public class ChipState
    {
        public bool Founded;
        public int FoundedWeek = -1;
        public string Name = "";
        public double Skill = 35;               // Erfahrung des Entwicklerteams 0–100
        public int Completed;                   // fertige Entwürfe
        public double Brand;                    // Bekanntheit am PC-Markt 0–1
        public double FoundrySpendYear, FoundrySpendLastYear;
        public List<ChipDesign> Designs = new List<ChipDesign>();
        public int NextDesignId = 1;
        public List<Fab> Fabs = new List<Fab>();
        public int NextFabId = 1;
        public List<ChipContract> Contracts = new List<ChipContract>();
        public int NextContractId = 1;
        public List<OwnConsoleChip> OwnConsoles = new List<OwnConsoleChip>();
        public List<ChipLicense> Licenses = new List<ChipLicense>();
        public Dictionary<int, int> TenderWeek = new Dictionary<int, int>();   // Plattform-ID → Woche der Ausschreibung
        public double RevenueYear, RevenueLastYear, ProfitYear, ProfitLastYear, RevenueMonth, ProfitMonth;
        public List<float> RevHist = new List<float>();
        public List<float> ProfitHist = new List<float>();
        public double WafersWeek, WafersAllocWeek, ShortageWeek;
        public int PatentWeek = -1;
        public List<string> EventsShown = new List<string>();

        // seit 1.19: ehrliche Rechnung, Chefentwickler, Kundenansprache
        /// <summary>Ersparnis in eigenen Konsolen je Jahr – taucht in keiner Bilanz auf, weil sie nur die Konsolen billiger macht.</summary>
        public Dictionary<int, double> SaveYear = new Dictionary<int, double>();
        public int BooksVer, SaveEstYear = -1;  // bis zu diesem Jahr ist die Ersparnis nachträglich auf Jahre verteilt
        public ChipChief Chief = new ChipChief();
        public Dictionary<string, int> Pitch = new Dictionary<string, int>();   // Kunde → Woche der letzten Absage
    }

    public class ChipChief { public string Name = ""; public double Skill, Salary; public int Type = -1, Since = -1; }

    public class ChipDesign
    {
        public int Id;
        public string Name = "";
        public int Type;                        // 0 CPU, 1 Grafik, 2 Sound, 3 SoC
        public double Node;                     // Fertigungsknoten in nm
        public double Target = 1.0;             // Zielleistung gegenüber der Marktspitze zum Release
        public double Budget;
        public int Weeks;
        public int StartWeek;
        public double Spent;
        public int Status;                      // 0 Entwurf, 1 Respin, 2 in Produktion, 3 abgebrochen, 4 ausgelaufen
        public double Score;                    // absolute Leistung (Marktspitze im Jahr x = Chips.MarketBest)
        public double Quality = 1;
        public double Area;                     // mm²
        public bool TapedOut;
        public int Respins;
        public int ExtraWeeks;
        public int ReleaseWeek = -1;
        public int FabId = -1;                  // −1 = Auftragsfertiger
        public int PriceTier = 1;               // 0 günstig, 1 normal, 2 Premium
        public bool PcMarket = true;
        public double Share;                    // Anteil am PC-Markt des Typs
        public double UnitsTotal, Revenue, Cost, UnitsWeek, RevenueWeek;
        public double UnitCostLast;
        // seit 1.19
        public int Focus;                       // 0 ausgewogen, 1 Leistung, 2 stromsparend, 3 günstig
        public int ParentId = -1, Gen = 1;      // Vorgänger und Generation der Chip-Familie
        public bool Shrink;                     // gleiche Leistung, neuere Fertigung
        public bool Lineup;                     // drei Modelle aus einem Chip
        public double Save, SaveUnits, Royalty; // Ersparnis in eigenen Konsolen, x86-Gebühren
        public ChipDesign Copy() => (ChipDesign)MemberwiseClone();
    }

    public class Fab
    {
        public int Id;
        public string Name = "";
        public double Node;
        public int Size;                        // 0 klein, 1 mittel, 2 Gigafab
        public double Capacity;                 // Wafer pro Monat
        public int BuildStart, ReadyWeek;
        public double Cost;                     // aktivierte Baukosten
        public double CostPlanned;
        public int Status;                      // 0 im Bau, 1 in Betrieb, 2 ausgegliedert, 3 stillgelegt
        public double Stake = 1;                // eigener Anteil nach Ausgliederung
        public double Depreciated;              // bisher abgeschrieben
        public double UsedWeek, ExternalWeek;   // Wafer pro Woche (eigene Chips / Fremdkunden)
        public double ExternalRevenue;
        public int SpinWeek = -1;
        public string SpinName = "";
    }

    public class ChipContract
    {
        public int Id;
        public int DesignId;
        public int PlatformId;
        public string Platform = "", Partner = "";
        public double Price;                    // Erlös je Konsole
        public int StartWeek;
        public int LastUnits = -1;
        public double Units, Revenue, Shortfall;
        public bool Active = true;
        // seit 1.19: Kind 1 = Vertrag mit einem PC-Hersteller über feste Mengen
        public int Kind, UntilWeek = -1;
        public double UnitsPerWeek;
    }

    public class OwnConsoleChip
    {
        public int PlatformId;
        public int DesignId;
        public int Slot;                        // 0 CPU, 1 Grafik, 2 Sound, 3 SoC
        public int AssignedWeek;
        public int LastUnits = -1;
        public bool BeforeLaunch;               // seit 1.17.1: vor dem Konsolenstart eingebaut → Leistungsvorsprung zählt
        public int PerfDelta;                   // seit 1.17.1: Änderung der Konsolenleistung gegenüber der Trägerkomponente
        public double Units, Saving;
        public double SavingPerUnit;            // zuletzt berechnete Ersparnis je Konsole
        public double UnitsAvg;                 // seit 1.19: geglättete Verkäufe pro Woche
    }

    public class ChipLicense
    {
        public int DesignId;
        public string Licensee = "";
        public double Upfront, RoyaltyPerChip;
        public int StartWeek;
        public double Units, Revenue;
        public bool Active = true;
    }
}
