using System;
using System.Collections.Generic;

namespace Realwirtschaft
{
    // ======================================================================= Auslagerung II (seit 1.5)

    /// <summary>Laufender Dienstleistungsvertrag: Callcenter (Support), Agentur (Marketing) oder Merchandising-Partner.</summary>
    public class ServiceContract
    {
        public int Id;
        public int VendorId;
        public int Kind;                    // 5 Support, 6 Marketing, 7 Merchandising
        public int Model;                   // Support: 0 Standard, 1 Premium · Marketing: 0 Kampagne, 1 Dauerbetreuung · Merch: 0 Fulfillment, 1 Lizenz
        public int Capacity;                // Support: Anrufe je Woche · Merch-Fulfillment: Artikel je Woche
        public int GameId = -1;             // Marketing: Spiel
        public int PlatformId = -1;         // Marketing: Konsole
        public int Campaign = -1;           // Marketing: Kampagnentyp des Spiels (0 Plakate … 5 TV)
        public int WeeksTotal, WeeksLeft;
        public double Price;                // Support: Grundpreis je Anruf · Marketing: Gesamtpreis bzw. Monatsrate · Merch: Provision/Lizenzsatz
        public double Rate;                 // Support: Erledigungsquote · Marketing: Hype-Faktor · Merch: Reichweite
        public double PaidTotal, RevenueTotal;
        public long Handled;                // erledigte Anrufe / verkaufte Artikel / abgeschlossene Kampagnen
        public double HypeAdded;
        public int StartWeek;
        public int MinUntilWeek = -1;
        public bool Active = true, Paused;
        public List<int> Ips = new List<int>();                         // Merch: betreute IPs (Haupt-IP)
        public Dictionary<int, bool> PrevNoSale = new Dictionary<int, bool>(); // Merch: Zustand des eigenen Fanshops vorher
        public long LastHandledWeek;
        public double LastWeekCost, LastWeekRevenue;
        public string EndReason = "";
    }

    // ======================================================================= Branche (seit 1.5)

    public class IndustryState
    {
        // ---------------------------------------------------------- Stores
        public List<StoreInfo> Stores = new List<StoreInfo>();
        public OwnStore Own = new OwnStore();
        public Dictionary<int, GameStore> Games = new Dictionary<int, GameStore>();
        public Dictionary<string, double> FeesYear = new Dictionary<string, double>();
        public Dictionary<string, double> FeesLastYear = new Dictionary<string, double>();
        public Dictionary<string, double> FeesTotal = new Dictionary<string, double>();
        public Dictionary<int, int> StoreOfferWeek = new Dictionary<int, int>();
        public bool ValveMerged;
        public int ValveId = -1, SteamId = -1;

        // ---------------------------------------------------------- Messen & Ankündigungen
        public Dictionary<int, Announcement> Announced = new Dictionary<int, Announcement>();
        public List<FairRecord> Fairs = new List<FairRecord>();
        public List<int> ShowcaseGames = new List<int>();       // für den nächsten Showcase angemeldet
        public int ShowcaseKey = -1;                            // Woche des Showcase, für den angemeldet wurde
        public int LastFairWeek = -1;
        public int NpcAnnounceBudget;                           // erlaubte eigene NPC-Ankündigungen außerhalb der Messen

        // ---------------------------------------------------------- Awards
        public List<AwardShow> Awards = new List<AwardShow>();
        public int LastAwardYear = -1;
        public int MyWinsTotal, MyNomsTotal;

        // ---------------------------------------------------------- Streamer
        public List<Streamer> Streamers = new List<Streamer>();
        public int NextStreamerId = 1;
        public List<StreamPromo> Promos = new List<StreamPromo>();
        public int NextPromoId = 1;
        public Dictionary<int, StreamStat> Streams = new Dictionary<int, StreamStat>();
        public double StreamSpendYear, StreamSpendTotal;
        public int StreamersYear = -1;

        // ---------------------------------------------------------- Insolvenzen
        public List<Auction> Auctions = new List<Auction>();
        public int NextAuctionId = 1;
        public Dictionary<int, int> Postponed = new Dictionary<int, int>();   // Firma → Anzahl Verschiebungen

        // ---------------------------------------------------------- Wertungsboni
        public List<ReviewClause> Clauses = new List<ReviewClause>();
        public int NextClauseId = 1;
        public List<int> ClauseChecked = new List<int>();     // Spiele, für die ein Publisher-Vertrag geprüft wurde
    }

    /// <summary>Laufzeitdaten eines PC-Stores (Definition siehe Stores.Defs).</summary>
    public class StoreInfo
    {
        public string Key = "";
        public string Name = "";
        public int OwnerId = -1;
        public bool Active;
        public double Share;                // Anteil am digitalen PC-Umsatz
        public double Cut = 0.3;            // Standardanteil des Betreibers
        public double Users;                // aktive Konten (geschätzt)
        public int OpenedWeek = -1, ClosedWeek = -1;
        public double Budget;               // Exklusiv-Budget im Jahr
        public List<float> ShareHist = new List<float>();
    }

    /// <summary>Eigener PC-Store des Spielers.</summary>
    public class OwnStore
    {
        public bool Active;
        public string Name = "";
        public int DevWeeksLeft = -1;       // ≥0: Client in Entwicklung
        public int LaunchWeek = -1;
        public double Cut = 0.3;
        public double Users;
        public double Share;
        public int[] Features = new int[8];  // Ausbaustufen 0–3
        public double MarketingMonthly;
        public bool FreeGames;              // wöchentliche Gratisspiele (Nutzerwachstum, kostet Lizenzen)
        public double Reputation = 50;      // Ruf bei Entwicklern
        public double CatalogShare;         // Anteil der Fremdspiele, die auch im eigenen Store erscheinen
        public double GmvMonth, CommissionMonth, CostMonth;
        public double GmvYear, CommissionYear, CostYear;
        public double GmvTotal, CommissionTotal, CostTotal, SetupTotal;
        public List<float> UserHist = new List<float>();
        public List<float> ProfitHist = new List<float>();
        public List<int> Exclusives = new List<int>();     // Fremdspiele, die exklusiv im eigenen Store laufen
        public int OutageUntil = -1;
        public int LastFreeGameWeek = -1;
        // ---- Geschäftsbedingungen (seit 1.6)
        public bool Tiered;                 // Gebührenstaffel: große Spiele zahlen weniger (wie Steam ab 2018)
        public bool FirstRun;               // Startbonus: neue Spiele 6 Monate ohne Gebühr (wie Epic First Run)
        public int Curation = 1;            // 0 offen, 1 Standard, 2 streng kuratiert
        public int ListingFee = 1;          // Einstellgebühr je Spiel: 0 keine, 1 100 $, 2 1.000 $, 3 5.000 $
        public bool RegionalPricing;        // Regionalpreise (braucht Funktion 5)
        public int SaleFreq = 1;            // 0 keine, 1 Sommer & Winter, 2 vierteljährlich, 3 ständig Flash-Sales
        public int SaleDepth = 33;          // durchschnittlicher Rabatt in %
        public int Refunds = 1;             // 0 keine, 1 nur bei Defekt, 2 kulant (14 Tage, 2 Stunden)
        public int FreeGameFreq = -1;       // 0 aus, 1 monatlich, 2 alle zwei Wochen, 3 wöchentlich (-1 = aus altem Spielstand übernehmen)
        public int FreeGameTier = 1;        // 0 Indies, 1 AA, 2 große Hits
        public double Affiliate;            // Partnerprogramm für Creator (Anteil am Umsatz, 0–10 %)
        public bool DrmFree;                // DRM-frei wie GOG
        public bool PaidPlacement;          // bezahlte Startseiten-Plätze
        public bool PaidMods;               // kostenpflichtige Mods im Workshop (braucht Funktion 3)
        public double ExtraIncomeYear, ExtraCostYear, RefundYear;
    }

    /// <summary>Wo ein eigenes Spiel auf dem PC verkauft wird.</summary>
    public class GameStore
    {
        public int GameId;
        public bool Auto = true;                                 // automatisch in allen erreichbaren Stores
        public List<string> Listed = new List<string>();         // Store-Schlüssel, "own" = eigener Store
        public string Exclusive = "";                            // Exklusivpartner
        public int ExclusiveUntil = -1;
        public int ExclusiveMonths = 12;
        public double Guarantee, Recouped;
        public double CutReduction;                              // z. B. Epic First Run
        public Dictionary<string, double> Revenue = new Dictionary<string, double>();
        public Dictionary<string, double> CutPaid = new Dictionary<string, double>();
        public double ConsoleCut, MobileCut;
        public double Unclaimed;                                 // für Publishing-Verträge (Erlös nach Storeanteil)
        public long LastOnline = -1, LastInApp = -1;
        public double LastWeekRevenue, LastWeekCut;
    }

    public class Announcement
    {
        public int GameId;
        public int Week;
        public int Via;                     // 0 eigene News, 1 Messe, 2 Showcase/Weltpremiere, 3 mit dem Release, 4 Agentur
        public string Where = "";
        public double Hype;
    }

    public class FairRecord
    {
        public int Year, Week;
        public string Name = "";
        public int Kind;                    // 0 Messe mit Ständen, 1 Showcase, 2 Awards-Premieren
        public int NpcAnnounced;
        public List<string> Highlights = new List<string>();
        public List<string> Mine = new List<string>();
    }

    public class AwardShow
    {
        public int Year;
        public string Name = "";
        public List<AwardCat> Cats = new List<AwardCat>();
        public int MyWins, MyNoms;
    }

    public class AwardCat
    {
        public string Key = "";
        public string Name = "";
        public List<AwardNom> Noms = new List<AwardNom>();
        public int Winner = -1;
    }

    public class AwardNom
    {
        public int GameId = -1;
        public string Name = "", Studio = "";
        public bool Mine;
        public double Score;
    }

    public class Streamer
    {
        public int Id;
        public string Name = "";
        public int Style;                   // 0 Variety, 1 Competitive, 2 Horror/Survival, 3 Story, 4 Cozy/Sim, 5 Retro/Speedrun, 6 Strategie
        public bool German;
        public double Followers;
        public double AvgViewers;
        public int StartYear;
        public bool Retired;
        public int CurrentGame = -1;
        public int CurrentSince = -1;
        public double Mood = 50;            // Verhältnis zu dir
        public int Sponsored;               // Anzahl bezahlter Streams für dich
        public string Key = "";             // seit 1.6: echter Creator (Name in RealStreamers), leer = Nachwuchs
        public string Country = "";
        public string Platform = "";
    }

    public class StreamPromo
    {
        public int Id;
        public int Kind;                    // 0 Keys verteilen, 1 gesponserter Stream, 2 Creator-Programm
        public int GameId = -1;
        public int StreamerId = -1;
        public int StartWeek, EndWeek;
        public double Cost;
        public bool Active = true;
    }

    public class StreamStat
    {
        public int GameId;
        public double HoursWeek, HoursTotal, PeakViewers;
        public int Streamers;
        public string Top = "";
        public List<float> Hist = new List<float>();
    }

    public class Auction
    {
        public int Id;
        public int CompanyId;
        public string Name = "";
        public int StartWeek, EndWeek;
        public int Round;
        public int Status;                  // 0 offen, 1 abgeschlossen, 2 saniert
        public List<AuctionLot> Lots = new List<AuctionLot>();
        public string Outcome = "";
        public bool Seen;
        public bool Rescue;                 // Sanierung in Eigenverwaltung: Firma bleibt, nur einzelne IPs werden verkauft
        public double Proceeds;
    }

    public class AuctionLot
    {
        public int Kind;                    // 0 ganze Firma, 1 IP
        public int GameId = -1;             // Haupt-IP
        public string Name = "";
        public double Value, Reserve, Bid;
        public int BidderId = -1;           // -1 niemand, PlayerId = du
        public double PlayerMax;            // Höchstgebot des Spielers (automatisch mitbieten)
        public int Status;                  // 0 offen, 1 verkauft, 2 nicht verkauft
        public List<int> Bidders = new List<int>();
        public Dictionary<int, double> NpcMax = new Dictionary<int, double>();
    }

    public class ReviewClause
    {
        public int Id;
        public int GameId;
        public int PartnerId = -1;
        public string Partner = "";
        public int Dir;                     // 0 Partner zahlt dir, 1 du zahlst dem Partner
        public int Target;
        public double Bonus;
        public int Target2;                 // zweite Stufe (doppelter Bonus), 0 = keine
        public int Status;                  // 0 offen, 1 gezahlt, 2 verfehlt
        public string Source = "";          // "pub", "deal", "ip"
        public int Score = -1;
    }

    /// <summary>Konzernabteilungen (seit 1.6).</summary>
    public class DeptState
    {
        public int MktLevel, LegalLevel;
        public double BrandBudget;              // Markenbudget je Monat
        public double Brand;                    // Markenstärke 0–100
        public bool CrisisTeam;                 // Krisen-PR (ab Stufe 2)
        public double FycBudget;                // Award-Kampagne je Monat im Oktober/November
        public bool FycActive;
        public double MktCostYear, MktCostLastYear, LegalCostYear, LegalCostLastYear, SetupTotal;
        public double SavedYear, SavedLastYear, SavedTotal;
        public List<float> BrandHist = new List<float>();
    }
}
