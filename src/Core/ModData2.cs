using System;
using System.Collections.Generic;

namespace Realwirtschaft
{
    /// <summary>Zustand der Erweiterungen (Konjunktur, Rating, Vorstand, Studios, Deals, Personal, Recht …).
    /// Liegt in <see cref="ModState.X"/>, alte Spielstände erhalten automatisch leere Standardwerte.</summary>
    public class ExtState
    {
        public Dictionary<int, List<int>> CrossGenPaid = new Dictionary<int, List<int>>();   // seit 1.17: bezahlte Last-Gen-Portierungen je Spiel in Entwicklung
        public double LastYearRevenue, PrevYearRevenue;
        /// <summary>Gehaltsmodell, mit dem die gespeicherten Grundgehälter berechnet sind: 0 = Spiel (Fähigkeiten), 1 = Marktgehalt (seit 1.12.7).</summary>
        public int WageModel;

        // ---------------------------------------------------------- Bilanz-Unterposten (seit 1.2)
        public FinLog Fin = new FinLog();

        // ---------------------------------------------------------- Halbleiter (seit 1.3)
        public ChipState Chip = new ChipState();

        // ---------------------------------------------------------- Auslagerung (seit 1.4)
        public OutState Out = new OutState();

        // ---------------------------------------------------------- Branche: Stores, Messen, Awards, Streamer, Insolvenzen (seit 1.5)
        public IndustryState Ind = new IndustryState();
        public DeptState Dept = new DeptState();
        public EsportState Es = new EsportState();             // seit 1.6
        public Dictionary<int, List<int>> ExtraPlat = new Dictionary<int, List<int>>();   // seit 1.7.3: Plattformen 5–16 je Spiel
        public MediaState Media = new MediaState();            // seit 1.7: Verfilmungen, Reviews, Early Access, KI, Convention
        public ArchiveState Arch = new ArchiveState();         // seit 1.8: Wochenberichte, Jahresbilanzen, Fenster-Einstellungen
        public SalesState Sales = new SalesState();            // seit 1.8: Steam-Sales
        public ModdingState Mods = new ModdingState();         // seit 1.8: Mod-Support
        public List<ShortPos> Shorts = new List<ShortPos>();   // seit 1.8: Leerverkäufe
        public int NextShortId = 1;
        public List<Installment> Installments = new List<Installment>();   // seit 1.8: Rückkauf in Raten
        public TeamState Teams = new TeamState();              // seit 1.9: Entwicklerteams
        public SoftwareState Soft = new SoftwareState();       // seit 1.9: Kopierschutz/Anti-Cheat-Automatik
        public BankState Bank = new BankState();               // seit 1.11: erweiterte Bank
        public ControllerState Ctrl = new ControllerState();
        public FilmState Film = new FilmState();   // seit 1.11: eigene Controller
        public PubState Pub = new PubState();      // seit 1.13: Publishing-Börse, externe Fertigung
        public MagState Mags = new MagState();     // seit 1.14: echte Spielemagazine
        public SportState Sport = new SportState(); // seit 1.15: Sportlizenzen
        public LocState Lang = new LocState();      // seit 1.15: Lokalisierung
        public MmoState Mmo = new MmoState();       // seit 1.15: MMO-Pflege
        public F2pState F2p = new F2pState();       // seit 1.16: Free-to-Play-Umbau

        // ---------------------------------------------------------- Konjunktur
        public double Demand = 1.0;
        public string DemandPhase = "";
        public List<float> DemandHist = new List<float>();
        public double CycleTarget = 1.0;
        public int CycleUntil = -1;
        public int NextCycleYear = -1;
        public string CyclePhase = "";

        // ---------------------------------------------------------- Prognose
        public GuidanceData Guide;
        public List<GuidanceData> GuideHist = new List<GuidanceData>();
        public double Credibility = 60;

        // ---------------------------------------------------------- Rating & Anleihen
        public int Notch = -1;
        public int Outlook;
        public int RatingWeek = -1;
        public List<string> RatingLog = new List<string>();
        public List<Bond> Bonds = new List<Bond>();
        public int NextBondId = 1;
        public Dictionary<int, int> NpcNotch = new Dictionary<int, int>();

        // ---------------------------------------------------------- Vorstand
        public List<Exec> Board = new List<Exec>();
        public List<Exec> ExecPool = new List<Exec>();
        public int NextExecId = 1;
        public int PoolWeek = -999;

        // ---------------------------------------------------------- Rivalen
        public int LastRivalCheck = -1;
        public List<string> DealLog = new List<string>();
        public Dictionary<int, int> SubOfferWeek = new Dictionary<int, int>();

        // ---------------------------------------------------------- Studios
        public Dictionary<int, StudioSite> Sites = new Dictionary<int, StudioSite>();

        // ---------------------------------------------------------- Kalender
        public Dictionary<int, int> ClashWarned = new Dictionary<int, int>();

        // ---------------------------------------------------------- Projektfinanzierung
        public List<Campaign> Campaigns = new List<Campaign>();
        public int NextCampaignId = 1;
        public List<PubDeal> PubDeals = new List<PubDeal>();
        public int NextPubDealId = 1;
        public Dictionary<int, int> PubOfferWeek = new Dictionary<int, int>();

        // ---------------------------------------------------------- Plattformen & Abodienste
        public List<RivalService> Services = new List<RivalService>();
        public List<PlatDeal> PlatDeals = new List<PlatDeal>();
        public int NextPlatDealId = 1;
        public Dictionary<int, int> PlatOfferWeek = new Dictionary<int, int>();

        // ---------------------------------------------------------- Seasons
        public List<Season> Seasons = new List<Season>();
        public int NextSeasonId = 1;

        // ---------------------------------------------------------- Jugendschutz
        public Dictionary<int, AgeInfo> Age = new Dictionary<int, AgeInfo>();
        public List<string> AgeNewsShown = new List<string>();

        // ---------------------------------------------------------- Belegschaft
        public EquityPlan Equity = new EquityPlan();
        public int Remote;                 // 0 Büro, 1 Hybrid, 2 Remote-first
        public int RemoteSince = -1;
        public double LayoffStigma;        // 0..100, klingt ab
        public List<LayoffRecord> Layoffs = new List<LayoffRecord>();

        // ---------------------------------------------------------- Recht
        public List<LawCase> Cases = new List<LawCase>();
        public int NextCaseId = 1;

        // ---------------------------------------------------------- Ranking
        public List<RankYear> Rankings = new List<RankYear>();
        public List<AnnualReport> Reports = new List<AnnualReport>();
    }

    public class GuidanceData
    {
        public int Year;
        public int Style;                  // 0 keine, 1 vorsichtig, 2 realistisch, 3 ambitioniert
        public double RevLow, RevHigh, ProfitLow, ProfitHigh;
        public bool Warned;                // Gewinnwarnung ausgegeben
        public bool Raised;
        public double ActualRev, ActualProfit;
        public int Outcome = -9;           // -1 verfehlt, 0 erreicht, 1 übertroffen, -9 offen
        public double PriceReaction;
    }

    public class Bond
    {
        public int Id;
        public double Principal;
        public double Coupon;              // p. a.
        public int IssueWeek, MaturityWeek;
        public int RatingAtIssue;
        public bool Repaid;
        public double InterestPaid;
    }

    public class Exec
    {
        public int Id;
        public string Name = "";
        public int Role;                   // 0 CFO, 1 CTO, 2 CMO, 3 COO
        public int Skill;
        public int Age;
        public int Country;
        public double Salary;              // pro Jahr
        public int ContractEnd;            // Woche
        public int SeveranceMonths = 12;
        public double Loyalty = 60;
        public int FromCompany = -1;
        public int FromCeoId = -1;
        public int HiredWeek = -1;
        public string Trait = "";
    }

    public class StudioSite
    {
        public int PubId;
        public int City;                   // Index in Studios.Cities
        public int Headcount;
        public int FoundedWeek;
        public double SetupCost;
        public double SubsidyYear;         // Fördermittel dieses Jahr
        public double SubsidyTotal;
        public double IdleCostTotal;
        public double SpentThisYear;
    }

    public class Campaign
    {
        public int Id;
        public int GameId = -1;            // eigenes Spiel in Entwicklung
        public int OrderId = -1;           // oder Tochterfirmen-Auftrag
        public string Title = "";
        public double Goal;
        public double Pledged;
        public int Backers;
        public int StartWeek, EndWeek;
        public int Status;                 // 0 läuft, 1 erfolgreich, 2 gescheitert, 3 ausgeliefert, 4 verspätet/enttäuscht
        public double Fulfilment;          // Kosten der Dankeschöns
        public int PromisedWeek = -1;      // versprochener Release
        public List<float> Curve = new List<float>();
        public double Potential;
    }

    /// <summary>Unterposten aller Mod-Buchungen, Schlüssel "Index|Unterposten". Rollt zusammen mit der Spielbilanz.</summary>
    public class FinLog
    {
        public Dictionary<string, double> Month = new Dictionary<string, double>();
        public Dictionary<string, double> MonthLast = new Dictionary<string, double>();
        public Dictionary<string, double> Year = new Dictionary<string, double>();
        public Dictionary<string, double> YearLast = new Dictionary<string, double>();
        /// <summary>Gehälter und Köpfe des laufenden Jahres je Raumart (seit 1.18.4), monatlich gemessen. Dient nur als Verteilschlüssel.</summary>
        public Dictionary<string, double> Wages = new Dictionary<string, double>(), Heads = new Dictionary<string, double>();
        public int WageMonths;
    }

    public class PubDeal
    {
        public int Id;
        public int GameId;
        public int PubId;                  // NPC-Publisher
        public double Advance;
        public double PubShare;            // Anteil des Publishers am Umsatz
        public double Recouped;            // bisher verrechnet
        public double PaidOut;             // an den Publisher abgeführt
        public int ReleaseWeek = -1;       // Lizenzlaufzeit zählt ab Release
        public long LastUmsatz;
        public double MarketingBoost;
        public int SignedWeek;
        public bool Active = true;
        public bool Released;
    }

    public class RivalService
    {
        public string Key = "";
        public string Name = "";
        public int OwnerId = -1;           // NPC-Publisher (Plattformhalter), -1 = unabhängig
        public int LaunchYear;
        public int EndYear = 9999;
        public double Subs;                // Abonnenten
        public double Price;               // pro Monat (heutige $)
        public double Strength = 50;       // Bibliothek 0..100
        public bool Active;
        public List<float> SubsHist = new List<float>();
    }

    public class PlatDeal
    {
        public int Id;
        public int Kind;                   // 0 Co-Marketing, 1 Zeitexklusiv, 2 Store-Exklusiv, 3 Day-One-Abo
        public int GameId;
        public int PartnerId = -1;         // NPC-Publisher (Plattformhalter)
        public string Partner = "";        // Anzeigename (z. B. Abodienst)
        public double Payment;
        public int Weeks;                  // Laufzeit ab Release
        public double DemandMod = 1.0;     // während der Laufzeit
        public int SignedWeek;
        public int StartWeek = -1;         // Release
        public bool Active = true;
        public bool Breached;
        public int Status;                 // 0 offen (Angebot), 1 aktiv, 2 erfüllt, 3 gebrochen
    }

    public class Season
    {
        public int Id;
        public int GameId;
        public int StudioId = -1;          // -1 = eigenes Studio, sonst Tochter
        public int Number;
        public int StartWeek;
        public int DevWeeks;
        public int LiveWeeks = 12;
        public double CostWeekly;
        public double Spent;
        public double Quality = 60;
        public int Status;                 // 0 Entwicklung, 1 live, 2 beendet, 3 abgebrochen
        public double Revenue;
        public double Players;
        public int OrderId = -1;
    }

    public class AgeInfo
    {
        public bool Checked;
        public bool Cut;                   // entschärfte Fassung
        public bool IndexedDE;
        public int IndexedWeek = -1;
        public bool AdultsOnlyUS;
        public bool BannedAU;
        public bool BannedCN;
        public bool LootboxEU;
        public bool Decided;
        public double DemandMod = 1.0;
    }

    public class EquityPlan
    {
        public bool Active;
        public int Kind;                   // 0 Aktienoptionen/RSU (börsennotiert), 1 virtuelle Anteile (VSOP)
        public double PoolPct;             // jährliche Zuteilung in % der Anteile
        public double GrantedPct;          // insgesamt zugeteilt
        public double VestedPct;
        public List<EquityGrant> Grants = new List<EquityGrant>();
        public double PaidOut;
        public int StartWeek = -1;
    }

    public class EquityGrant
    {
        public int Week;
        public double Pct;
        public double ValueAtGrant;
        public double VestedPct;
    }

    public class LayoffRecord
    {
        public int Week;
        public int Count;
        public double Severance;
        public int Country;
        public double Share;
    }

    public class LawCase
    {
        public int Id;
        public int Kind;                   // 0 Klon/Urheberrecht (wir klagen), 1 Klon (gegen uns), 2 Marke, 3 Sammelklage, 4 Patent, 5 Arbeitsrecht
        public int GameId = -1;
        public int OtherId = -1;           // Gegenpartei (Publisher)
        public string Other = "";
        public double Claim;               // Streitwert
        public double Costs;               // Anwaltskosten bisher
        public double WinChance = 0.5;
        public int StartWeek;
        public int NextStepWeek;
        public int Stage;                  // 0 Abmahnung, 1 Verfahren, 2 Urteil
        public int Status;                 // 0 offen, 1 gewonnen, 2 verloren, 3 Vergleich, 4 zurückgezogen
        public bool PlayerIsPlaintiff;
        public double Result;
        public bool Injunction;            // einstweilige Verfügung
    }

    public class RankYear
    {
        public int Year;
        public double MarketTotal;
        public List<RankEntry> Top = new List<RankEntry>();
        public RankEntry Player;
        public bool ExHardware;          // seit 1.16.2: eigener Umsatz ohne Konsolen- und Controllerverkäufe
    }

    public class RankEntry
    {
        public int Id;
        public string Name = "";
        public double Revenue, Profit, Value;
        public int Rank, PrevRank;
        public bool IsPlayer, IsMine;
    }

    public class AnnualReport
    {
        public int Year;
        public double Revenue, Profit, PrevRevenue, Valuation, Cash, Debt, MarketShare;
        public int Rank, Employees, Releases, Hits, Flops;
        public double AvgReview;
        public string BestGame = "";
        public int BestReview;
        public string Rating = "";
        public int GuidanceOutcome = -9;
        public double Dividends;
        public List<string> Highlights = new List<string>();
    }
}
