using System;
using System.Collections.Generic;

namespace Realwirtschaft
{
    // =================================================================== E-Sport (seit 1.6)
    public class EsportState
    {
        public Dictionary<int, EsGame> Games = new Dictionary<int, EsGame>();
        public List<EsEvent> Events = new List<EsEvent>();
        public List<EsLeague> Leagues = new List<EsLeague>();
        public List<EsDeal> Deals = new List<EsDeal>();
        public EsTeam Team;
        public List<EsPlayer> FreeAgents = new List<EsPlayer>();
        public List<string> Log = new List<string>();
        public List<int> MilestonesShown = new List<int>();
        public Dictionary<string, double> OrgForm = new Dictionary<string, double>();
        public Dictionary<string, int> OrgTitles = new Dictionary<string, int>();
        public Dictionary<string, int> OrgTitlesYear = new Dictionary<string, int>();
        public int NextId = 1;
        public double IncomeYear, CostYear, IncomeLastYear, CostLastYear, IncomeTotal, CostTotal;
        public double HoursYear, HoursLastYear, HoursMonth;
        public List<float> HoursHist = new List<float>();
        public int LastWorldNewsWeek = -1;
        public List<EsportData.Org> NewOrgs = new List<EsportData.Org>();   // seit 1.6.1: neue Organisationen der Zukunft
    }

    public class EsGame
    {
        public int GameId;
        public string Name = "";
        public double Scene;                 // 0–100: Größe der Wettkampfszene
        public int Policy = 1;               // 0 offen, 1 lizenziert, 2 exklusiv
        public int Balance;                  // 0–2: Team für Balancing, Anti-Cheat und Turnierbetreuung
        public double Integrity = 70;
        public double HoursYear, HoursTotal, PeakViewers;
        public int Events;
        public int BumpUntil = -1;
        public double BumpF = 1;
        public int LastScandalWeek = -1;
    }

    public class EsEvent
    {
        public int Id, GameId, Tier;
        public int Week, PlannedWeek;
        public string Name = "", City = "", GameName = "";
        public double PrizePool, Production, Deposit, Crowdfund;
        public bool Crowdfunded;
        public int Status;                   // 0 geplant, 1 vorbei, 2 abgesagt
        public double Peak, Hours, Sponsor, Media, Tickets, Merch, Compendium, Cost;
        public string Winner = "", Second = "";
    }

    public class EsLeague
    {
        public int Id, GameId, Format;       // 0 offener Circuit, 1 Pro-Liga, 2 Franchise-Liga
        public string Name = "", GameName = "";
        public int StartYear, Seasons, Slots;
        public double PrizePool, FranchiseFee, FeesCollected;
        public double Rep = 40;
        public bool Active = true;
        public int EndWeek = -1;
        public double IncomeYear, CostYear, IncomeTotal, CostTotal, PeakViewers, HoursYear;
        public List<EsSlot> Teams = new List<EsSlot>();
        public List<float> Hist = new List<float>();
        public List<string> Champions = new List<string>();
        // seit 1.6.1: mehrere Disziplinen, Titelwechsel, Steuerung
        public List<int> GameIds = new List<int>();       // alle Disziplinen, GameId = Hauptspiel
        public double Budget = 1;                         // Produktion & Personal (0,5–3)
        public double Support = 1;                        // Zuschüsse und Anteile für die Teams (0,5–3)
        public bool IndexPrize = true;                    // Preisgeld wächst mit der Inflation
        public double Satisfaction = 60;                  // Zufriedenheit der Teams
        public int MigrateAskedWeek = -1;
        public List<string> Changes = new List<string>(); // Chronik: Disziplinen, Umbenennungen
    }

    public class EsSlot
    {
        public string Org = "";
        public int W, L;
        public double Paid;
        public bool Mine;
    }

    public class EsDeal
    {
        public int Id, GameId;
        public string Org = "";
        public double FeeYear, Paid;
        public int StartWeek, EndWeek;
        public bool Active = true;
    }

    public class EsTeam
    {
        public string Name = "";
        public int Founded;
        public double Fans = 5000, Brand = 10;
        public List<EsRoster> Rosters = new List<EsRoster>();
        public double SponsorYear, PrizeYear, SalaryYear, PrizeTotal, SponsorTotal, CostTotal;
        public List<string> Trophies = new List<string>();
        public int TitlesYear;
    }

    public class EsRoster
    {
        public int Id, GameId, Genre;
        public string GameName = "";
        public int Training;                 // 0–3: Trainer, Analysten, Bootcamps
        public List<EsPlayer> Players = new List<EsPlayer>();
        public double Synergy;
        public int Events, Wins, Top4, LastRank = -1;
        public double PrizeTotal;
        public List<float> RankHist = new List<float>();
    }

    public class EsPlayer
    {
        public int Id, Genre, Age, ContractEndYear;
        public string Tag = "", Country = "";
        public double Skill, Potential, Salary, Morale = 60;
    }
}
