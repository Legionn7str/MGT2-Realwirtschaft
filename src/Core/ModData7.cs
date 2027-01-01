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

        // seit 1.18: Originalfilme, Ensemble, Drehtagebuch, Regionen, Koproduktion
        public bool Original;                             // keine Spielmarke: Drehbuch, Vorlage oder Filmmarke
        public int Src;                                   // 0 Spielmarke, 1 Drehbuch, 2 Vorlage, 3 Filmmarke
        public int Genre = -1, BrandId = -1, ScriptId = -1;
        public string PropKey = "";
        public List<int> TeamUp = new List<int>();        // weitere Filmmarken im Teamfilm
        public double Strength, Script = 50, Royalty;     // Stoffstärke, Drehbuchqualität, Abgabe an Rechteinhaber
        public List<CastSlot> Cast = new List<CastSlot>();
        public int Composer = -1, Producer = -1;
        public bool Rolled;
        public double NoiseQ, NoiseA, QAdj, AAdj, BoxAdj; // Tagesform und Entscheidungen beim Dreh
        public int Mkt = 1, Loc, Style, China;            // Werbung 0–4, Drehort, Animationsstil, China 0 nein 1 Import 2 Partner
        public bool Premium, Dub = true, Dept;  // Dept: läuft in der Animationsabteilung
        public double Rent = -1;                          // Anteil an den Kinoeinnahmen (nach Regionen gewichtet)
        public double[] Region;                           // Einspielergebnis je Region
        public string CoName = "";
        public double CoShare, CoReach;                   // Koproduktion: Anteil an Kosten und Einnahmen
        public List<int> EventWeeks = new List<int>();
        public List<int> EventsDone = new List<int>();
        public int StrikeHit;
        public string Fest = "";                          // eingereicht bei
        public List<string> FestDone = new List<string>();
        public double AwardPush;
        public bool FestWin, Campaigned;
        public int PartOf = -1, LastReissue = -1;
        public double LibIncome;

        // seit 1.18.3: Projektansicht – Testvorführungen und Eingriffe während der Produktion
        public List<TestScreen> Screens = new List<TestScreen>();
        public List<string> Tweaks = new List<string>();  // schon genutzte Eingriffe

        // seit 1.19.3: Filmleiste am linken Rand
        public List<double> Views = new List<double>();   // Abrufstunden je Woche (Serien; bei Filmen ergibt sich der Verlauf aus der Formel)
        public bool TabMin;                               // Karte eingeklappt

        // seit 1.19.4: Schwächen aus Testvorführungen beheben, Nachdreh gleicht Pech aus
        public List<string> Fixes = new List<string>();   // behobene Schwächen, eine je Testvorführung
        public bool Softened;                             // schlechte Tagesform durch den Nachdreh schon halbiert

        // seit 1.20: zwei oder drei Filme am Stück
        public int Part, Parts;                           // welcher Teil von wie vielen (0 = Einzelfilm)
        public bool Plan;                                 // von Anfang an als Reihe geplant (nicht erst im Schnitt geteilt)
        public string SetName = "";                       // Name der Reihe ohne Teil und Untertitel
        public int ShootEnd = -1, CutWeek = -1;           // Ende des gemeinsamen Drehs, Beginn des Schnitts (−1: Einzelfilm oder noch offen)
        public double Thrift = 1;                         // Kosten im Vergleich zum Einzelfilm; der Film wirkt trotzdem so groß wie einer

        // Zeitfenster (seit 1.21)
        public int PlanWeek = -1;                         // vorgegebener Start (−1: ohne Vorgabe)
        public double Pace = 1;                           // Zeit der Crew im Verhältnis zum Üblichen
        public int Usual;                                 // übliche Dauer in Wochen (0: ohne Zeitfenster geplant)
        public int Slack;                                 // Wochen Luft, bevor eine Verzögerung den Start verschiebt
        public int TightWeek = -1, TightBy;               // wann der Zeitplan wackelt und um wie viele Wochen

        // Neustarts (seit 1.22)
        public int Line;                                  // Reihe innerhalb der Marke: 0 = erste, sonst die Id des Neustarts, mit dem sie begann
        public bool Reboot;                               // erster Film einer neuen Reihe

        /// <summary>Flache Kopie für „Was wäre, wenn“ – Listen werden geteilt, also nur Zahlen ändern.</summary>
        public Adaptation Shallow() => (Adaptation)MemberwiseClone();
    }

    /// <summary>Ergebnis einer Testvorführung.</summary>
    public class TestScreen { public int Week; public double Q, A, Err; public string Praise = "", Blame = ""; }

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
