using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>Besondere Aktionärs-IDs. Fonds/Investoren haben IDs &lt;= -100.</summary>
    public static class Holders
    {
        public const int FreeFloat = -1;
        public const int Insiders = -2;
        public const int Institutions = -3;
        public const int Treasury = -4;
    }

    /// <summary>Gesamter Mod-Zustand eines Spielstands.</summary>
    public class ModState
    {
        public int Version = 1;
        public bool Initialized;
        /// <summary>Features dieses Spielstands (seit 1.6, null = noch nicht festgeschrieben).</summary>
        public Dictionary<string, bool> FeatB;
        public Dictionary<string, float> FeatF;
        public List<string> ReservedIps;            // seit 1.7: für dich reservierte NPC-Marken
        public List<string> ReservedNotified;
        public int CreatedWeek;
        public int LastWeeklyTick = -1;
        public int LastMonthlyTick = -1;

        public Dictionary<int, Company> Companies = new Dictionary<int, Company>();
        public Dictionary<int, Ceo> Ceos = new Dictionary<int, Ceo>();
        public int NextCeoId = 1;
        public Dictionary<int, Investor> Investors = new Dictionary<int, Investor>();
        public MarketState Market = new MarketState();
        public OwnCorpData Own = new OwnCorpData();

        public Dictionary<int, SubState> Subs = new Dictionary<int, SubState>();
        public List<Order> Orders = new List<Order>();
        public int NextOrderId = 1;

        public List<FundingRound> Rounds = new List<FundingRound>();
        public int NextRoundId = 1;
        public List<Contract> Contracts = new List<Contract>();
        public int NextContractId = 1;
        public int NextOfferId = 1;

        public List<PassDeal> PassDeals = new List<PassDeal>();
        public int NextPassDealId = 1;
        public PassState PassInfo = new PassState();

        public Dictionary<int, CatalogEntry> Catalog = new Dictionary<int, CatalogEntry>();
        public List<UpdateProject> Updates = new List<UpdateProject>();
        public int NextUpdateId = 1;
        public Dictionary<int, GameTrack> Tracks = new Dictionary<int, GameTrack>();

        public TaxState Tax = new TaxState();
        public PersonnelState Staff = new PersonnelState();
        public RepData Rep = new RepData();

        public List<NewsItem> News = new List<NewsItem>();
        public LedgerData Ledger = new LedgerData();
        public List<Decision> Decisions = new List<Decision>();
        public ExtState X = new ExtState();
    }

    public class NewsItem
    {
        public int Week;
        public string Text;
        public int Kind;       // 0 Markt, 1 Unternehmen, 2 eigene Firma, 3 Personal, 4 Steuern, 5 Finanzierung
        public int CompanyId = -1;
    }

    public class LedgerData
    {
        public int Year;
        public Dictionary<string, double> ThisYear = new Dictionary<string, double>();
        public Dictionary<string, double> LastYear = new Dictionary<string, double>();
        public void Add(string key, double v)
        {
            if (!ThisYear.ContainsKey(key)) ThisYear[key] = 0;
            ThisYear[key] += v;
        }
        public double Get(string key, bool last = false)
        {
            var d = last ? LastYear : ThisYear;
            return d.TryGetValue(key, out var v) ? v : 0;
        }
        public void Roll(int newYear)
        {
            LastYear = ThisYear; ThisYear = new Dictionary<string, double>(); Year = newYear;
        }
    }

    /// <summary>Entscheidung, die dem Spieler als Ereignisfenster gezeigt wird.</summary>
    public class Decision
    {
        public int Id;
        public string Type;
        public int A = -1, B = -1, C = -1;
        public double X, Y, Z;
        public string Title = "", Text = "";
        public List<string> Options = new List<string>();
        public int CreatedWeek;
        public int ExpireWeek = -1;
    }

    // =================================================================== Börse
    public class Company
    {
        public int Id;
        public bool IsPlayer;
        public bool Listed;
        public int ListedWeek = -1;
        public string Ticker = "";
        public string Exchange = "";
        public bool Delisted;
        public int DelistedWeek = -1;
        public string DelistReason = "";
        public int ParentId = -1;         // NPC-Mutterkonzern (nur Finanzschicht)

        public long Shares;
        public double Price;
        public double PrevPrice;
        public double YearOpenPrice;
        public double High52, Low52;
        public List<float> HistW = new List<float>();  // letzte 104 Wochen
        public List<float> HistM = new List<float>();  // Monatsschlusskurse
        public int HistMStart = -1;                     // abs. Woche des ersten Monatswertes
        public Dictionary<int, long> Holders = new Dictionary<int, long>();

        public double Cash;
        public double Debt;
        public double[] RevW = new double[48];
        public double[] CostW = new double[48];
        public int Ring;
        public double RevQ, CostQ, LastQProfit, LastQRev, ExpQProfit;
        public double RevY, CostY, LastYProfit, LastYRev, PrevYRev;
        public double Fair;
        public double Sentiment;
        public double PendingShock;
        public double Beta = 1, Vol = 0.04;
        public double Payout = 0.25;
        public double DPS;
        public double PrivateValue;
        public int Employees;
        public double Trust = 60;
        public double Pressure;
        public double TaxLoss;
        public int CeoId = -1;
        public int LastFundingWeek = -999;
        public int LastIpoCheckYear;
        public bool FounderLed = true;
        public double Pipeline;          // erwarteter Wert der Spiele in Entwicklung
        public double IpValue;
        public List<int> RecentReviews = new List<int>();
        public int Flops, Hits;
        public int RaiderId = -999;      // Aktivist / Raider beim Spieler
        public double MyCost;            // Einstandswert der Spieler-Position
        public double MyDividends;       // erhaltene Dividenden
        public int LastDisclosure;       // zuletzt gemeldete Schwelle in %
        public bool ViaStock;            // Kontrolle über Aktien erlangt
        public long SubUmsatzSeen = -1;  // seit 1.8: Gewinnabführung der börsennotierten Tochter (für Minderheitsaktionäre)
        public double MinorityPaid;
        public double WeekRev;           // Umsatz der laufenden Woche (temporär)
        public int Country;
        public int FoundedYear;
        public string LastNews = "";
        public bool Closed;
        public double AvgLaunchUnits;
        public int Launches;
        public string Name = "";
        public double BaseValue;         // Firmenwert laut Spiel (monatlich zwischengespeichert)

        public double RevTTM => RevW.Sum();
        public double CostTTM => CostW.Sum();
        public double ProfitTTM => RevTTM - CostTTM;
        public double MarketCap => Shares * Price;

        public long Held(int holder) => Holders.TryGetValue(holder, out var v) ? v : 0;
        public double Stake(int holder) => Shares > 0 ? (double)Held(holder) / Shares : 0;
        public void AddHolding(int holder, long delta)
        {
            long v = Held(holder) + delta;
            if (v <= 0) Holders.Remove(holder); else Holders[holder] = v;
        }
    }

    public class Ceo
    {
        public int Id;
        public string Name = "";
        public bool Real;
        public bool Female;
        public int BirthYear = 1960;
        public int Vision = 50, Mgmt = 50, Finance = 50, Charisma = 50;
        public int CompanyId = -1;
        public int StartWeek = -1;
        public int EndWeek = -1;
        public int PlanStartYear = -1, PlanEndYear = -1; // echte Amtszeit
        public string PlanCompany = "";
        public double Reputation = 50;
        public int Games;
        public double ReviewSum;
        public double SalaryYear;
        public bool Retired;
        public bool Fired;
        public List<int> History = new List<int>(); // Firmen-IDs

        public double Overall => (Vision + Mgmt + Finance + Charisma) / 4.0;
        public double AvgReview => Games > 0 ? ReviewSum / Games : 0;
        public int Age => G.Year - BirthYear;
    }

    public class Investor
    {
        public int Id;
        public string Name = "";
        public int Kind;          // 0 VC, 1 Private Equity, 2 Staatsfonds, 3 Business Angel, 4 Pensionsfonds, 5 Förderbank, 6 Strategisch (NPC-Firma)
        public double Capital;
        public double Risk = 0.5;
        public double Activism = 0.3;
        public int PubId = -1;    // bei strategischen Investoren
    }

    public class MarketState
    {
        public double Index = 1000;
        public double IndexPrev = 1000;
        public List<float> IndexW = new List<float>();
        public List<float> IndexM = new List<float>();
        public int IndexMStart = -1;
        public int Regime;              // 0 Aufwärts, 1 Abwärts, 2 Seitwärts
        public int RegimeWeeks;
        public double PE = 16;
        public double Mood;             // -1..1
        public int LastCrashWeek = -999;
        public string Phase = "";
    }

    public class OwnCorpData
    {
        public double Satisfaction = 60;
        public double Payout;            // Ausschüttungsquote
        public double LastDividendTotal;
        public double[] MonthProfit = new double[12];   // seit 1.10: Gewinn nach normalisierter Steuer (ohne Steuerzahlungen)
        public double[] MonthPreTax;                     // seit 1.10: Gewinn vor Steuern (null = alter Spielstand, wird umgerechnet)
        public double[] MonthRev = new double[12];
        public int MonthRing;
        public double Consensus;         // erwarteter Quartalsgewinn
        public double QProfit;
        public int QMonths;
        public IpoPlan Ipo;
        public int LastAgmYear;
        public List<string> Demands = new List<string>();
        public double FoundedWeek = -1;
    }

    public class IpoPlan
    {
        public int Stage;                // 0 Vorbereitung/Bookbuilding, 1 abgeschlossen
        public int StartWeek;
        public int ListingWeek;
        public double FloatPct = 0.25;
        public double LowPrice, HighPrice;
        public long NewShares;
        public long TotalShares;
        public string Exchange = "";
        public double Demand;
    }

    // =================================================================== Tochterfirmen
    public class SubState
    {
        public int PubId;
        public bool Controlled = true;
        public double Morale = 70;
        public Dictionary<int, int> GenreXp = new Dictionary<int, int>();
        public int LastDeliveredWeek = -1;
        public int Delivered;
        public double ReviewSum;
    }

    public class Order
    {
        public int Id;
        public int PubId;
        public int Status;              // 0 Warteschlange, 1 aktiv, 2 fertig, 3 abgebrochen
        public int Kind;                // 0 Neue IP, 1 Fortsetzung, 2 Spin-off, 3 Remaster, 4 Add-on, 5 Port, 6 GOTY-Edition, 7 Live-Service-Season, 8 Co-Dev-Unterstützung
        public int BaseGameId = -1;
        public string Name = "";
        public int Genre, SubGenre = -1, Theme, SubTheme = -1, Target = 4, Size = 2;
        public int Platform;            // 0 auto, 1 PC, 2 Konsole, 3 Handheld, 4 Multiplattform
        public int Vision;              // 0 Genre-Standard, 1 Story, 2 Gameplay-Tiefe, 3 Zugänglich, 4 Innovativ, 5 Technik
        public int Weeks;
        public double Budget;
        public double Marketing;
        public bool AutoRelease;
        public bool DayOnePass;

        public int StartWeek = -1;
        public int WeeksDone;
        public int ExtraWeeks;
        public double Spent;
        public double MarketingSpent;
        public double ExtraBudget;
        public int GameId = -1;
        public double RefBudget, RefWeeks;
        public double QualitySeed;      // zufällige Abweichung, festgelegt bei Start
        public double Crunch;           // 0..1
        public double Bugs;             // 0..1
        public double Scope = 1;        // Umfangsfaktor
        public double EventBonus;       // Summe Qualitätsboni aus Ereignissen
        public int Milestone;
        public double ForecastLo = -1, ForecastHi = -1, ForecastMid = -1;
        public int ReviewResult = -1;
        public long UnitsResult;
        public double RevenueResult;
        public int DoneWeek = -1;
        public List<string> Log = new List<string>();
        public List<int> EventsSeen = new List<int>();
        public List<int> Support = new List<int>();   // Co-Development: unterstützende Tochterstudios
        public int MainOrderId = -1;    // Kind 8: Auftrag, den dieses Studio unterstützt
        public int DelayWeeks;          // Verschiebungen über den Releasekalender
        public int PortPlatform;        // Kind 5: 0 Konsole/PC, 1 Handy

        public int TotalWeeks => Weeks + ExtraWeeks;
        public double TotalBudget => Budget + ExtraBudget;
        public float Progress => TotalWeeks > 0 ? Math.Min(1f, (float)WeeksDone / TotalWeeks) : 0f;
    }

    // =================================================================== Finanzierung
    public class FundingRound
    {
        public int Id;
        public int CompanyId;
        public int StartWeek, EndWeek;
        public double Target;
        public double Raised;
        public int Stage;               // 0 Seed, 1 Series A, 2 Series B, 3 Series C, 4 Pre-IPO, 5 Projektfinanzierung
        public bool AllowEquity = true, AllowRevShare = true, AllowConvertible = true, AllowLoan = true;
        public int ProjectGameId = -1;
        public int ProjectOrderId = -1;
        public int Status;              // 0 offen, 1 abgeschlossen, 2 gescheitert, 3 abgebrochen
        public double PreMoney;
        public string Purpose = "";
        public List<Offer> Offers = new List<Offer>();
        public bool Notified;
    }

    public class Offer
    {
        public int Id;
        public int InvestorId;
        public int Kind;                // 0 Eigenkapital, 1 Umsatzbeteiligung, 2 Wandeldarlehen, 3 Darlehen, 4 Förderung
        public double Amount;
        public double EquityPct;
        public double RevPct;
        public double CapMultiple;
        public double Interest;
        public double Discount;
        public int TermWeeks;
        public bool BoardSeat;
        public bool Milestone;          // Bedingung: Release innerhalb der Laufzeit
        public int Status;              // 0 offen, 1 angenommen, 2 abgelehnt, 3 abgelaufen, 4 Gegenangebot läuft
        public int ExpireWeek;
        public bool FromPlayer;
        public int CounterTries;
    }

    public class Contract
    {
        public int Id;
        public int Kind;                // 0 Eigenkapital, 1 Umsatzbeteiligung, 2 Wandeldarlehen, 3 Darlehen, 4 Förderung
        public int Investor;            // Geldgeber
        public int Investee;            // Geldnehmer (Firmen-ID, Spieler = PlayerId)
        public double Amount;
        public double RevPct;
        public double Cap;
        public double Repaid;
        public double Interest;
        public double Discount;
        public double EquityPct;
        public int StartWeek, EndWeek;
        public int ProjectGameId = -1;
        public bool Active = true;
        public bool Converted;
        public bool Defaulted;
        public double Outstanding;
        public bool BoardSeat;
    }

    // =================================================================== Gamepass
    public class PassDeal
    {
        public int Id;
        public int GameId;
        public int PubId;
        public int Model;               // 0 Einmalzahlung, 1 pro Spieler, 2 monatliche Pauschale
        public double Price;
        public int StartWeek;
        public int EndWeek = -1;        // -1 unbegrenzt
        public bool DayOne;
        public bool Active = true;
        public bool PendingRelease;     // Day-One-Deal für unveröffentlichtes Spiel
        public double PaidTotal;
        public long PlayersTotal;
        public long LastPlayers;
        public int AddedSubs;
    }

    public class PassState
    {
        public double Attractiveness = 50;
        public double Fresh;
        public List<float> AttrHist = new List<float>();
        public long ExtraSubsTotal;
    }

    // =================================================================== Katalog
    public class CatalogEntry
    {
        public int GameId;
        public int SinceWeek;
        public int PriceTier;           // 0 Vollpreis, 1 Reduziert, 2 Budget
        public bool Npc;
        public bool Withdrawn;
        public double BaseRate;
        public long Units;
        public double Revenue;
        public double LastUnits, LastRevenue;
        public int SaleUntil = -1;
        public double SaleDiscount;
        public int BoostUntil = -1;
        public double BoostFactor = 1;
        public double[] RevMonths = new double[12];
        public int Ring;
        public double MonthAcc;
        public long PriceBase;
        public bool Rerelease;          // seit 1.13: Neuauflage (läuft auf heutigen Plattformen)
    }

    public class UpdateProject
    {
        public int Id;
        public int GameId;
        public int Scope;               // 0 Patchpaket, 1 Großes Update, 2 Komplette Überarbeitung (2.0)
        public double Cost;
        public int StartWeek;
        public int Weeks;
        public bool Done;
        public bool Success;
        public string Result = "";
    }

    public class GameTrack
    {
        public long LastSells;
        public bool Released;
        public int ReleaseWeek = -1;
        public int Review = -1;
        public bool Judged;
        public long PeakWeekly;
        public long FirstMonthUnits;
        public double Expected;
        public int ShitstormWeek = -1;
        public int Response = -1;       // 0 Entschuldigung+Fix, 1 Erstattung, 2 Ignorieren, 3 Preissenkung
        public int FixDeadline = -1;
        public bool FixDelivered;
        public int PrevPrice;
        public int Updates;
    }

    // =================================================================== Steuern
    public class TaxState
    {
        public double LossCarry;
        public double Prepaid;
        public double LastYearTax;
        public double PrepayQuarter = -1;   // herabgesetzte Vorauszahlung je Quartal (seit 1.10)
        public int PrepayYear = -1;         // Jahr, für das die Herabsetzung gilt
        public int PrepayAdjustWeek = -999; // letzter Antrag
        public int Advisor;             // 0 keine, 1 Kanzlei, 2 Big Four
        public bool Holding;
        public int HoldingSince = -1;
        public double AggressiveSavings;
        public double RealizedGains;
        public double PayrollYear;
        public double GrantClaim;
        public bool GrantApplied;
        public int GrantYear = -1;
        public int LastAuditYear = -1;
        public List<TaxYear> History = new List<TaxYear>();
    }

    public class TaxYear
    {
        public int Year;
        public double Profit;
        public double Taxable;
        public double LossUsed;
        public double Rate;
        public double Tax;
        public double Credits;
        public double Prepaid;
        public double Settlement;
        public double Payroll;
        public string Note = "";
    }

    // =================================================================== Personal
    public class PersonnelState
    {
        public Dictionary<int, int> HireWeek = new Dictionary<int, int>();
        public double Level = 1.0;
        public double[] ProfAdj = new double[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };
        public TarifContract Tarif;
        public TarifDemand Demand;
        public double Trust = 60;
        public Waiver Waiver;
        public List<WaiverDebt> Debts = new List<WaiverDebt>();
        public int StrikeWeeks;
        public int WarnStrikeWeeks;
        public double UnionPressure = 20;
        public bool Kurzarbeit;
        public double KurzPct = 0.3;
        public int KurzUntil = -1;
        public int LastBonusWeek = -999;
        public int LastNegotiationWeek = -999;
        public double CumulativeRaise = 1.0;
        public List<string> Log = new List<string>();
        // Gehaltsobergrenze (seit 1.12.8): wirkt ohne Beschwerden, Gehaltsverhandlungen oder Motivationsverlust
        public bool CapOn = true;
        public double SalaryCap = 10000;
        public bool CapStars;               // auch für Stars und Legenden
    }

    public class TarifContract
    {
        public int StartWeek;
        public int EndWeek;
        public double YearlyRaise = 0.03;
        public double SeniorityStep = 0.01;
        public double SeniorityCap = 0.10;
        public double ProfitShare;
        public int Benefits;            // 0 keine, 1 Weiterbildung, 2 Weiterbildung + Urlaub
        public int LastRaiseYear;
    }

    public class TarifDemand
    {
        public double YearlyRaise, SeniorityStep, ProfitShare;
        public int Benefits, Years;
        public int ValidUntil;
    }

    public class Waiver
    {
        public double Pct;
        public int StartWeek;
        public int UntilWeek;
        public bool Promise;
        public List<int> Accepted = new List<int>();
        public List<int> Declined = new List<int>();
        public double Saved;
    }

    public class WaiverDebt
    {
        public double Amount;
        public int SinceWeek;
        public bool Paid;
    }

    public class RepData
    {
        public double Trust = 60;
        public List<float> Hist = new List<float>();
        public List<string> Log = new List<string>();
    }
}
