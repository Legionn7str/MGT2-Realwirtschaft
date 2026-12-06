using System.Collections.Generic;

namespace Realwirtschaft
{
    // ======================================================================= Version 1.13: Publishing-Börse

    /// <summary>Publishing fremder Spiele: Kandidaten (Angebote, Pitches, Neuauflagen), Verträge, Ruf, Label, externe Fertigung.</summary>
    public class PubState
    {
        public Dictionary<int, PubCand> Cands = new Dictionary<int, PubCand>();   // Spiel-ID → Kandidat
        public List<PubContract> Deals = new List<PubContract>();
        public int NextDealId = 1;

        // Ruf als Publisher (0–100)
        public double Rep = 50;
        public List<string> RepLog = new List<string>();

        // Angebote pro Jahr (zusätzlich zur Grenze des Spiels)
        public int OffersCap = 8;
        public int CapYear, CapCount;

        // Eigenes Indie-Label
        public string Label = "";
        public int LabelWeek = -1;

        // Studios, mit denen über einen Kauf gesprochen wurde
        public List<int> StudioOffered = new List<int>();
        // Studios, die nach geplatzten Verhandlungen eine Weile nicht mit dir reden
        public Dictionary<int, int> Cooldown = new Dictionary<int, int>();   // Spiel-ID → bis Woche

        public int LastRerelScan = -999;

        // Externe Fertigung (Presswerk)
        public List<int> PressOff = new List<int>();
        public bool PressEditions = true;
        public int PressCover = 2;
        public double PressCostYear, PressCostLastYear;
        public long PressUnitsYear, PressUnitsLastYear;
        public int PressYear;
        public Dictionary<int, PressInfo> Press = new Dictionary<int, PressInfo>();
    }

    public class PressInfo
    {
        public long Units, LastUnits;
        public double Cost, LastCost;
        public int LastWeek = -1;
        public long LastStd = -1, LastDeluxe = -1, LastColl = -1;   // Verkaufszähler der Vorwoche
        public long WeekStd, WeekDeluxe, WeekColl;                    // Verkäufe der letzten Woche
    }

    public class PubCand
    {
        public int GameId;
        public int Kind;                     // 0 fertiges Spiel (Angebot), 1 Pitch (in Entwicklung), 2 Neuauflage
        public int DevId = -1;
        public int FirstWeek;
        public int Deadline = -1;
        public double Noise;                 // Schätzfehler der Wertung ohne Gutachten
        public double Flex;                  // verborgener Spielraum des Studios
        public double AskAdvance, AskRoyalty;
        public double Mood = 100;            // Pitches und Neuauflagen (Angebote: pubAngebot_Stimmung)
        public bool Appraised;
        public int TrueReview = -1;
        public double Bugs;
        public bool Hit, Flop;               // vorab gewürfelt, sichtbar nur mit Gutachten
        public List<PubBid> Bids = new List<PubBid>();
        public bool Exclusive;               // Option aus einem früheren Vertrag
        public bool Seen;
        public int Rejections;
        public string LastAnswer = "";
    }

    public class PubBid
    {
        public int PubId;
        public double Mult;                  // Gebot im Verhältnis zur Forderung des Studios
        public int FromWeek;
    }

    public class PubContract
    {
        public int Id, GameId, DevId = -1;
        public int Kind;                     // 0 fertiges Spiel, 1 Pitch, 2 Neuauflage, 3 klassisch (Spielmenü)
        public string DevName = "", Title = "";
        public int Model;                    // 0 Garantie (verloren), 1 Vorschuss mit Verrechnung
        public double Advance, Royalty, Royalty2;
        public long EscUnits;                // Staffel: ab so vielen Stück gilt Royalty2 (0 = aus)
        public int TermYears;                // 0 = unbefristet
        public int EndWeek = -1;
        public bool Option, OptionUsed;
        public double Marketing;
        public bool MarketingDone;
        public bool Brand;
        public double BrandPrice;
        public bool AllRights;
        public bool Hit, Flop;
        public List<int> Ports = new List<int>();          // bestellte Ports (fertig)
        public List<int> PortsPending = new List<int>();   // in Arbeit
        public int PortDue = -1;
        public int Status;                   // 0 in Arbeit, 1 bereit, 2 veröffentlicht, 3 Rechte zurück, 4 abgebrochen
        public int SignWeek, PublishWeek = -1, ReleaseWeek = -1, DueWeek = -1, EndedWeek = -1;

        // Pitch: Mitfinanzierung
        public double DevBudget, Paid;
        public int Milestone;
        public int ExtraWeeks;
        public double ExtraBudget, QualityBonus;
        public int ShowcaseWeek = -1;
        public string ShowcaseName = "";
        public int StartWeeks;

        // Abrechnung
        public double RoyaltyEarned, RoyaltyPaid, RevenueTotal;
        public long LastUmsatz, UmsatzStart, UnitsStart, ProdStart, MktStart;
        public double MarketingPaid, PortPaid, AppraisalCost, RenewPaid, KillPaid;
        public int Review = -1;
        public double ForecastRev;
        public bool SuccessChecked;
        public List<string> Log = new List<string>();
    }

    // ======================================================================= Version 1.14: Spielemagazine

    /// <summary>Echte Spielemagazine: gespeicherte Pressespiegel, exklusive Vorschauen, Titelstorys.</summary>
    public class MagState
    {
        public Dictionary<int, MagRec> Recs = new Dictionary<int, MagRec>();       // Spiel-ID → Pressespiegel
        public Dictionary<int, int> Previews = new Dictionary<int, int>();         // Spiel-ID → Magazin mit exklusiver Vorschau
        public List<MagCover> Covers = new List<MagCover>();
        public int LastCoverMonth = -1;
        public int PruneYear;
    }

    public class MagRec
    {
        public int R0;                      // Wertung des Spiels ohne Presse
        public int Avg;                     // Durchschnitt der Tests (= neue Wertung)
        public int Week;
        public string S = "";               // "Id=Wertung;…", Famitsu "13=9-9-8-9"
    }

    public class MagCover
    {
        public int Week, MagId, GameId;
        public string Title = "";
        public bool Mine;
    }
}
