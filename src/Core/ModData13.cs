using System.Collections.Generic;

namespace Realwirtschaft
{
    // ======================================================================= Version 1.15: Sportlizenzen, Lokalisierung, MMO-Pflege

    public class SportState
    {
        public Dictionary<string, LeagueState> Leagues = new Dictionary<string, LeagueState>();
        public List<int> Licensed = new List<int>();                    // Spiele, die je eine Lizenz hatten (Auslistung nach Ablauf)
        public Dictionary<int, int> RosterUntil = new Dictionary<int, int>();   // Kader-Update aktiv bis Woche
        public Dictionary<int, int> RosterYear = new Dictionary<int, int>();    // Kader-Update zuletzt im Jahr
        public List<string> Log = new List<string>();
        public bool Init;
    }

    public class LeagueState
    {
        public string Key = "";
        public int PeriodStart, PeriodEnd;          // laufende Lizenzperiode (Jahre, inklusive)
        public List<LicHolder> Holders = new List<LicHolder>();
        public SportTender Tender;                  // offene Ausschreibung für die nächste Periode
    }

    public class LicHolder
    {
        public int CompanyId = -1;
        public string Name = "";
        public bool Mine, Excl;
        public double Fee;                          // Pauschale pro Jahr (0 bei Beteiligung)
        public double Royalty, MG;                  // Beteiligung am Umsatz und Mindestgarantie pro Jahr
        public int StartYear, EndYear;
        public int PaidYear;                        // Pauschale bezahlt bis Jahr
        public double RoyYear;                      // Beteiligung im laufenden Jahr
        public double PaidTotal;
        public Dictionary<int, long> LastUmsatz = new Dictionary<int, long>();
    }

    public class SportTender
    {
        public int OpenWeek, CloseWeek;
        public int Years;
        public List<SportBid> Bids = new List<SportBid>();
        public SportBid Mine;
        public bool Resolved;
        public List<LicHolder> Next = new List<LicHolder>();   // Gewinner für die nächste Periode
    }

    public class SportBid
    {
        public int CompanyId = -1;
        public string Name = "";
        public bool Excl;
        public int Model;                           // 0 Pauschale, 1 Mindestgarantie + Beteiligung
        public double Fee, Royalty, MG;
        public double Value;                        // Bewertung durch die Liga (pro Jahr)
    }

    public class LocState
    {
        public Dictionary<int, int> Cheap = new Dictionary<int, int>();   // Spiel-ID → Bitmaske Billig-Übersetzungen
        public Dictionary<int, int> Dub = new Dictionary<int, int>();     // Spiel-ID → Bitmaske Synchronisation
        public List<LocJob> Jobs = new List<LocJob>();
    }

    public class LocJob
    {
        public int GameId, Lang, Kind;              // Kind 0 Übersetzung, 1 Billig-Übersetzung, 2 Synchronisation
        public int DueWeek;
        public double Cost;
    }

    public class MmoState
    {
        public Dictionary<int, MmoInfo> Games = new Dictionary<int, MmoInfo>();
        public Dictionary<int, int> AddonPenalty = new Dictionary<int, int>();   // Add-on-ID → Abzug durch Add-on-Müdigkeit
    }

    public class MmoInfo
    {
        public int GameId;
        public double Content = 80, Tech = 70;      // Inhalt und Zustand (0–100)
        public double PatchWork;                    // Patch-Arbeit seit dem letzten Add-on (1 = ein großer Patch)
        public int AddonStreak, AddonCount, PatchCount;
        public int LastPatchWeek = -1, LastAddonWeek = -1;
        public int BacklashUntil = -1, EventUntil = -1;
        public int JobKind = -1, JobDue = -1, JobStart = -1;
        public double JobCost;
        public double LastChurn, LastInflow, LastNet;
        public List<float> Hist = new List<float>();
        public List<string> Log = new List<string>();
    }
}
