using System.Collections.Generic;

namespace Realwirtschaft
{
    // ======================================================================= Übersicht & Archive (seit 1.8)

    /// <summary>Wochenberichte, Jahresbilanzen und Fenster-Einstellungen. Alles bleibt dauerhaft im Spielstand.</summary>
    public class ArchiveState
    {
        public List<WeekReport> Weeks = new List<WeekReport>();
        public List<YearReport> Years = new List<YearReport>();
        public int LastReadWeek = -1;              // zuletzt geöffneter Wochenbericht
        // Wochenwerte aus den Monatszählern des Spiels ableiten
        public long SnapInc, SnapExp; public int SnapMonthKey = -1; public long SnapMoney = long.MinValue;
        public List<string> PendingTicker = new List<string>();   // gebündelte Tickermeldungen der laufenden Woche
        public Dictionary<string, int> Prefs = new Dictionary<string, int>();
    }

    public class WeekReport
    {
        public int Week;                 // absolute Woche (G.Now) der abgeschlossenen Woche
        public long Money, MoneyDelta, Income, Expenses;
        public double SharePrice, SharePrev, Value;
        public List<RepLine> Lines = new List<RepLine>();
    }

    /// <summary>Eine Zeile im Bericht. Link führt in ein Fenster (siehe <c>Nav</c>).</summary>
    public class RepLine
    {
        public string Text;
        public string Link;
        public int Kind;                 // 0 Info, 1 gut, 2 Warnung, 3 Überschrift
        public string Section;
    }

    public class YearReport
    {
        public int Year;
        public long[] Arr = new long[100];                              // finanzenJahr des Spiels (Ausgaben 0–49, Einnahmen 50–99)
        public Dictionary<string, double> Log = new Dictionary<string, double>();   // Unterposten der Mod („Index|Schlüssel“)
        public long MoneyEnd;
        public double Value, SharePrice, MarketCap, Debt, Cash;
        public int Employees, Released, AwardsWon, AwardsNominated, Subsidiaries, Studios;
        public long Units, Fans;
        public double AvgReview, Trust, MyStake;
        public List<string> TopGames = new List<string>();             // „Name|Umsatz im Jahr|Wertung“
        public int Rank = -1;
        public double Tax;
        public Dictionary<string, double> Wages, Heads;                // seit 1.18.4: Gehälter und Köpfe je Raumart (null = nicht gemessen, wird geschätzt)
        public Dictionary<int, long> UmsatzByGame;                     // nur im jüngsten Bericht: Umsatz je Spiel zum Jahresende
    }

    // ======================================================================= Steam-Sales (seit 1.8)
    public class SalesState
    {
        public Dictionary<int, double> Plan = new Dictionary<int, double>();        // Spiel → Rabatt für den nächsten Sale
        public Dictionary<int, int[]> SavedPrices = new Dictionary<int, int[]>();   // Originalpreise während des Sales
        public string Active = "";       // Schlüssel des laufenden Sales
        public int ActiveUntil = -1, ActiveFrom = -1;
        public Dictionary<int, double> Running = new Dictionary<int, double>();     // Spiel → Rabatt im laufenden Sale
        public Dictionary<int, long> UnitsBefore = new Dictionary<int, long>();
        public Dictionary<int, long> RevBefore = new Dictionary<int, long>();
        public List<SaleResult> History = new List<SaleResult>();
        public int AfterDipUntil = -1;
        public bool AutoAll;             // alle passenden Spiele automatisch mit Standardrabatt
        public double AutoDiscount = 0.33;
    }

    public class SaleResult
    {
        public string Key; public int Year; public int GameId; public string Name;
        public double Discount; public long Units; public long Revenue; public bool Featured;
    }

    // ======================================================================= Modding (seit 1.8)
    public class ModdingState
    {
        public Dictionary<int, ModSupport> Games = new Dictionary<int, ModSupport>();
    }

    public class ModSupport
    {
        public int GameId;
        public int SinceWeek;
        public int Level;                // 1 Mod-Tools, 2 Mod-Tools + Workshop/Mod-Portal
        public double Mods;              // Zahl der Fan-Mods
        public int HitUntil = -1; public double HitF = 1; public string HitName = "";
        public bool HitOffered;
        public double CostTotal;
    }

    // ======================================================================= Leerverkäufe (seit 1.8)
    public class ShortPos
    {
        public int Id;
        public int CompanyId;
        public long Shares;
        public double EntryPrice, Proceeds;
        public int OpenWeek;
        public double FeeRate;           // Leihgebühr p. a.
        public double FeesPaid;
        public bool MarginWarned;
    }

    // ======================================================================= Rückkauf in Raten (seit 1.8)
    public class Installment
    {
        public int Holder;
        public double Rest;              // offener Kaufpreis
        public double Rate;              // Zins p. a.
        public int MonthsLeft;
        public double Paid;
        public string Name = "";
    }
}
