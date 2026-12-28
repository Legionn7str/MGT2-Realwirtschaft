using System.Collections.Generic;

namespace Realwirtschaft
{
    // ======================================================================= Version 1.12: Film & Serien

    /// <summary>Filmbranche: Talente, eigenes Filmstudio, Universen, Kinocharts, Rechte, Freizeitparks, Filmpreise.</summary>
    public class FilmState
    {
        public List<Talent> Talents = new List<Talent>();
        public int TalentNext = 1, TalentYear;
        public int TalentPack;              // Stand des Talentverzeichnisses, mit dem der Pool gefüllt wurde (seit 1.18.5)
        public FilmStudio Studio = new FilmStudio();
        public List<FilmUniverse> Universes = new List<FilmUniverse>();
        public int UniNext = 1;
        public List<ChartFilm> Charts = new List<ChartFilm>();      // laufende und vergangene Kinofilme (Archiv begrenzt)
        public List<ChartFilm> Upcoming = new List<ChartFilm>();    // angekündigte Starts
        public List<ChartFilm> Series = new List<ChartFilm>();      // fremde Serien (für Preise)
        public List<FilmRight> Rights = new List<FilmRight>();
        public List<ParkDeal> Parks = new List<ParkDeal>();
        public List<FilmAward> Awards = new List<FilmAward>();
        public Dictionary<string, int> ShowDone = new Dictionary<string, int>();   // Preisverleihung → Jahr
        public Dictionary<int, int> NpcAdapted = new Dictionary<int, int>();       // NPC-Marke → Woche der letzten Verfilmung
        public double Climate;                                                     // Ruf der Spieleverfilmungen (−20 … +20)
        public double MerchTotal, SoundtrackTotal, ParkTotal, AncillaryTotal, StudioCostTotal, BoxOfficeTotal;
        public double YearIncome, YearCost;
        public CineState Cine = new CineState();                                   // seit 1.18: ausgebautes Filmstudio
        public bool BarOff, BarOwnOnly;                                            // Filmleiste am linken Rand (seit 1.19.3): ausgeblendet, ohne Partnerfilme
    }

    public class Talent
    {
        public int Id, Role;                // 0 Regie/Showrunner, 1 Drehbuch, 2 Schauspiel, 3 Filmmusik, 4 Produktion
        public string Name = "";
        public string Key = "";             // echte Person (RealTalents), leer = erfunden
        double _skill, _fame, _fanLove;
        /// <summary>Steht immer auf dem Höhepunkt (seit 1.19.6, siehe RealTalents.Best): Alter, Flops und Preise ändern daran nichts.</summary>
        [Newtonsoft.Json.JsonIgnore] public bool Top => RealTalents.IsTop(Key);
        double Shown(double v) => Top ? 100 : System.Math.Max(v, RealTalents.MinOf(Key));   // Mindestwert seit 1.21.2 (RealTalents.AtLeast)
        public double Skill { get => Shown(_skill); set => _skill = value; }
        public double Fame { get => Shown(_fame); set => _fame = value; }
        public double FanLove { get => Shown(_fanLove); set => _fanLove = value; }   // Respekt vor Vorlagen (0–100)
        public int BusyUntil = -1, Hits, Flops, Wins, Since;
        public bool Female;
        public int Born;                    // Jahrgang erfundener Leute (echte: RealTalents)
        public string Tags = "";            // Genre-Stärken erfundener Leute
    }

    public class FilmStudio
    {
        public bool Owned;
        public string Name = "";
        public int Level;                   // 1–6 = parallele Eigenproduktionen
        public double Reputation = 30;
        public int FoundedWeek = -1;
        public string BoughtFrom = "";
        public double Invested;
    }

    public class FilmUniverse
    {
        public int Id;
        public string Name = "";
        public List<int> Ips = new List<int>();
        public List<int> Brands = new List<int>();   // Filmmarken (seit 1.18)
        public double Hype, Fatigue;
        public int Entries, LastWeek = -999;
    }

    public class ChartFilm
    {
        public string Title = "", Studio = "";
        public bool GameAdapt, Animated, Adapted;   // Spieleverfilmung, Animation, adaptiertes Drehbuch
        public int IpId = -1, OwnerId = -1, AdaptId = -1;
        public int ReleaseWeek, Week = -1;
        public double Budget, Quality, Opening, WeekGross, Total, Legs;
        public bool Done;
        public string Director = "", Star = "", Writer = "";
        public int Genre = -1;              // seit 1.18
        public double Fix;                  // echter Film: Einspielergebnis steht ungefähr fest
        public bool Real;
        public string Prop = "", Composer = "", Support = "";
    }

    public class FilmRight
    {
        public int IpId, OwnerId;
        public string IpName = "";
        public double Paid;
        public int FromWeek, UntilWeek;
    }

    public class ParkDeal
    {
        public int IpId, BrandId = -1;
        public string IpName = "", Park = "";
        public int SignWeek, OpenWeek, EndWeek;
        public double Upfront, Yearly, Paid;
    }

    public class FilmAward
    {
        public int Year;
        public string Show = "", Cat = "", Title = "", Who = "";
        public bool Mine, Won;
    }
}
