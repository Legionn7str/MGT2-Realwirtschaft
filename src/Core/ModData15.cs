using System.Collections.Generic;

namespace Realwirtschaft
{
    // ======================================================================= Version 1.18: Filmstudio groß ausgebaut

    /// <summary>Eine Rolle im Ensemble.</summary>
    public class CastSlot
    {
        public int Id = -1;                 // Talent
        public int Kind;                    // 0 Hauptrolle, 1 Nebenrolle, 2 Gastauftritt
        public double Fee;                  // vereinbarte Gage
    }

    /// <summary>Alles rund um das ausgebaute Filmstudio.</summary>
    public class CineState
    {
        // Stoffe
        public List<Screenplay> Scripts = new List<Screenplay>();
        public int ScriptNext = 1, ScriptWeek = -999;
        public List<PropRight> PropRights = new List<PropRight>();
        public List<FilmBrand> Brands = new List<FilmBrand>();
        public int BrandNext = 1;

        // Chef, Abteilungen, Verträge
        public FilmBoss Boss = new FilmBoss();
        public int Anim, Vfx, Dist;                         // Ausbaustufen 0–3
        public double AnimXp, VfxXp;                        // Erfahrung 0–100
        public int AnimHead = -1;                           // Leitung der Animationsabteilung (Talent)
        public bool AnimJobs = true, VfxJobs = true;        // Aufträge anderer Studios annehmen
        public double JobsYear, JobsTotal, DeptCostYear;
        public List<TalentDeal> Deals = new List<TalentDeal>();

        // Bibliothek
        public List<LibPack> Packs = new List<LibPack>();
        public int LibLicUntil = -1;
        public string LibLicTo = "";
        public double LibYear, LibTotal;

        // Sender und Streaming
        public Outlet Tv = new Outlet { Kind = 0 };
        public Outlet Stream = new Outlet { Kind = 1 };

        // Spiele zu fremden Filmen
        public List<MovieLic> Lics = new List<MovieLic>();
        public int LicNext = 1;
        public double LicPaidTotal;

        // Branche
        public List<string> RealSeen = new List<string>();  // schon angekündigte echte Filme
        public List<FilmRecord> Records = new List<FilmRecord>();
        public List<string> Strikes = new List<string>();   // schon erlebte Streiks
        public int StrikeUntil = -1;
        public string StrikeName = "";
        public FilmPackage Pending;                         // Vorschlag des Studiochefs
        public int BoxOfficeYear;
        public List<string> Log = new List<string>();
    }

    /// <summary>Ein geplantes Filmprojekt (Formular im Fenster „Filmstudio“ und Vorschläge des Chefs).</summary>
    public class FilmPackage
    {
        public int Src = 1;                 // 0 Spielmarke, 1 Drehbuch, 2 Vorlage, 3 Filmmarke
        public int IpId = -1, Ip2 = -1, ScriptId = -1, BrandId = -1, UniverseId = -1;
        public string PropKey = "", Title = "";
        public List<int> TeamUp = new List<int>();
        public int Genre = -1, Format, Level = 1, Fidelity = 1, Tone = 1, Mkt = 1, Loc, Style, China;
        public int Director = -1, Writer = -1, Composer = -1, Producer = -1;
        public List<CastSlot> Cast = new List<CastSlot>();
        public bool Premium, Dub = true;
        public int Parts = 1;               // so viele Filme am Stück (seit 1.20, nur Kino)
        public List<string> Subs = new List<string>();   // Untertitel der Teile, leer = „Teil 1“
        public List<int> Dates = new List<int>();        // Zeitfenster: Startmonat je Film als Woche / 4, 0 = ohne Vorgabe (seit 1.21)
        public string CoName = "";
        public double CoShare;
        public int PrevId = -1;             // Fortsetzung: Vorgänger, von dem Besetzung und Team stammen (seit 1.19.2)
        public List<int> Out = new List<int>();   // von Hand gestrichen: Das Auffüllen holt sie nicht zurück
        public bool Reboot;                 // Neustart der Marke statt Fortsetzung (seit 1.22)
        /// <summary>Eigenständige Kopie für „Was wäre, wenn“-Rechnungen.</summary>
        public FilmPackage Copy()
        {
            var c = (FilmPackage)MemberwiseClone();
            c.TeamUp = new List<int>(TeamUp); c.Subs = new List<string>(Subs); c.Dates = new List<int>(Dates); c.Out = new List<int>(Out); c.Cast = Cast.ConvertAll(x => new CastSlot { Id = x.Id, Kind = x.Kind, Fee = x.Fee });
            return c;
        }
    }

    public class Screenplay
    {
        public int Id, Genre, Week, WriterId = -1;
        public string Title = "", LogDe = "", LogEn = "";
        public double Quality = 50, Commercial = 50, Price;
        public bool Owned, Used;
        public int DueWeek = -1;            // Auftragsarbeit: fertig ab
        public int Polishes;
    }

    public class PropRight
    {
        public string Key = "";
        public double Paid;
        public bool Forever;                // gehört dir, bis du verkaufst
        public int Films = 3;               // noch erlaubte Filme (nur ohne Forever)
        public int FromWeek, UntilWeek;     // ohne Forever: läuft aus, wenn acht Jahre lang kein Film kommt
    }

    /// <summary>Filmmarke: entsteht aus einem Film und trägt Fortsetzungen, Teamfilme und Spiele.</summary>
    public class FilmBrand
    {
        public int Id, Genre, Entries, LastWeek = -999;
        public List<int> Games = new List<int>();   // Spielreihen zur Filmmarke (Haupt-IP)
        public string Name = "", PropKey = "";
        public double Strength, Peak, Fatigue, Gross;
        public List<int> Stars = new List<int>();
        public int Line, Run = -1;          // laufende Reihe (0 = erste, sonst Id des Neustarts) und ihre Titel (−1: alle) – seit 1.22
    }

    public class FilmBoss
    {
        public int TalentId = -1, SinceWeek = -1, UntilWeek = -1;
        public double Salary;               // pro Jahr
        public int Strategy;                // 0 ausgewogen, 1 Blockbuster, 2 Autorenkino, 3 Genre & Horror, 4 Familie & Animation, 5 Spielmarken
        public int Mode;                    // 0 berät nur, 1 schlägt Filme vor, 2 entscheidet selbst
        public bool SetAuto;                // entscheidet am Set allein
        public double BudgetYear = 20e6, SpentYear;
        public int LastPitch = -999, Films;
    }

    public class TalentDeal
    {
        public int TalentId, Films, Used, SignWeek, UntilWeek;
        public double Fee, Paid;
    }

    public class LibPack
    {
        public string Key = "", Name = "";
        public int Titles, Year;
        public double Income, Price;        // Jahreseinnahme beim Kauf
    }

    public class Outlet
    {
        public int Kind;                    // 0 Fernsehsender, 1 Streamingdienst
        public bool Active;
        public string Name = "";
        public int SinceWeek = -1;
        public double Programme;            // zugekauftes Programm pro Jahr
        public double Marketing;            // Werbung pro Jahr
        public double Price = 1;            // Preisfaktor (nur Streaming)
        public bool Ads, OwnFilms = true, OwnSeries = true, Bundle;
        public double Share, Subs, Revenue, Cost, RevYear, CostYear, RevTotal, CostTotal;
        public List<OutletShow> Shows = new List<OutletShow>();
        public List<float> Hist = new List<float>();
    }

    public class OutletShow { public string Title = ""; public double Points; public int Week; }

    public class MovieLic
    {
        public int Id, Genre, FilmWeek, CloseWeek, GameId = -1, BoostUntil = -1, GameWeek = -1;
        public string Title = "", Studio = "";
        public double Budget, Guarantee, Royalty, Bid, Paid, Recouped, Boost = 1, Gross;
        public long LastRev;
        public int Status;                  // 0 offen, 1 gehört dir, 2 an andere, 3 abgeschlossen
        public string Result = "";
        public bool FilmDone, GameDone;
    }

    public class FilmRecord
    {
        public string Title = "", Studio = "";
        public int Year;
        public double Gross, Opening, Budget;
        public bool Mine;
    }
}
