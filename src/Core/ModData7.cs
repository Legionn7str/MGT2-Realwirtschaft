using System;
using System.Collections.Generic;

namespace Realwirtschaft
{
    // =================================================================== Medien & Community (seit 1.7)
    public class MediaState
    {
        // Verfilmungen und Serien
        public List<Adaptation> Adaptations = new List<Adaptation>();
        public int NextId = 1;
        public double AdaptIncomeYear, AdaptIncomeTotal, AdaptCostTotal;
        public Dictionary<string, int> PitchCooldown = new Dictionary<string, int>();   // Partner|IP → Woche
        public Dictionary<int, double> IpBoostF = new Dictionary<int, double>();          // Haupt-IP → Nachfragefaktor
        public Dictionary<int, int> IpBoostUntil = new Dictionary<int, int>();

        // Reviews und Early Access
        public int DefaultEmbargo = 1;                    // 0 früh, 1 zum Release, 2 nach dem Release
        public bool PressKeys = true;
        public Dictionary<int, int> EmbargoFor = new Dictionary<int, int>();
        public Dictionary<int, GameReview> Reviews = new Dictionary<int, GameReview>();
        public Dictionary<int, EarlyAccess> EA = new Dictionary<int, EarlyAccess>();
        public double RefundsYear, RefundsTotal, EaRevenueTotal;

        // KI-Werkzeuge
        public int AiLevel;
        public bool AiDisclose = true;
        public int AiSince = -1;
        public double AiCostYear, AiCostTotal, AiWorkTotal;
        public Dictionary<int, float> LastDev = new Dictionary<int, float>();
        public Dictionary<int, int> AiUsed = new Dictionary<int, int>();                // Spiel → höchste KI-Stufe in der Entwicklung
        public int AiScandalWeek = -1, AiStrikeWeek = -1;

        // Fan-Convention
        public List<Convention> Conventions = new List<Convention>();
        public string ConName = "";
    }

    public class Adaptation
    {
        public int Id, IpGameId, Format, Control, Season = 1;
        public string IpName = "", Partner = "", Title = "";
        public double Fee, Backend, CoFinance, Budget, Paid;
        public int PitchWeek = -1, StartWeek, ReleaseWeek;
        public int Status;                    // 0 Vorschlag läuft, 1 in Produktion, 2 erschienen, 3 abgelehnt/abgebrochen
        public bool FromOffer, Delayed, Halfway, Answered;
        public double Quality = -1, Gross, Income, Viewers;
        public List<string> Log = new List<string>();

        // seit 1.12: Kreativteam, Auswertung, Synergien, Eigenproduktion
        public int Ver;                                   // 112 = neues System (ältere Einträge bleiben, wie sie sind)
        public int Director = -1, Writer = -1, Star = -1; // Talent-IDs
        public int Fidelity = 1, Tone = 1;                // Werktreue 0 frei … 2 werkgetreu; Ton 0 Familie, 1 Abenteuer, 2 hart
        public bool Own, Foreign;                         // Eigenproduktion des eigenen Filmstudios; fremde Marke (Rechte gekauft)
        public int OwnerId = -1;                          // Besitzer einer fremden Marke
        public int BudgetLevel = 1;                       // Eigenproduktion: 0 klein … 3 Blockbuster
        public int UniverseId = -1, IpGameId2 = -1;       // Filmuniversum, zweite Marke beim Crossover
        public int TieInGameId = -1;                      // Spiel zum Film
        public bool TieInStar, TieInDone, Campaign, Backlash;
        public double Audience = -1, Target, Opening, WeekGross, Legs, Ancillary, Merch, Soundtrack, Spent, Hype;
        public int RunWeek = -1;                          // Woche seit Start (Kino oder Staffel)
        public bool InRun, Cult, Cliff, Cancelled, Binge, SoundHit;
        public int Window, NextWindowWeek = -1;           // Verwertung: 1 Heimkino, 2 Pay-TV/Streaming, 3 Free-TV, 4 fertig
        public int Episodes;
        public double WeekViews, PeakViews;
        public int ParentId = -1;                         // Spin-off von
        public string SoldTo = "";                        // Eigenproduktion Serie: verkauft an
    }

    public class GameReview
    {
        public int GameId, Embargo = 1, ReleaseWeek;
        public bool Keys = true, Ai, AiFound;
        public int AiLvl;
        public double Sat;                    // Sättigung durch Early-Access-Käufer (dämpft den Launch)
        public double User = -1, Votes, BombDepth, Refunds, LaunchF = 1, EaBonus;
        public int BombUntil = -1, Bombs, LaunchUntil = -1;
        public long LastSells;
        public string Notes = "";
    }

    public class EarlyAccess
    {
        public int GameId, StartWeek, Community = 1, EndWeek = -1;
        public double PricePct = 0.7, Units, Revenue, Mood = 60, Feedback;
        public bool Done, Trap;
        public double Points;                 // durch Feedback gewonnene Qualitätspunkte
        public double LastProg;
        public string Name = "";
    }

    public class Convention
    {
        public int Id, Year, Week, Size, Status;            // Status 0 geplant, 1 vorbei, 2 abgesagt
        public string Name = "", City = "";
        public double TicketPrice, Capacity, Attendance, VirtualSold, Income, Cost, FansGained, Deposit;
        public bool Virtual, Panels, Concert, Esport, Cosplay;
        public List<int> Announce = new List<int>();
        public string Report = "";
    }
}
