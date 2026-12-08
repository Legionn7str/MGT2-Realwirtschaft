using System.Collections.Generic;

namespace Realwirtschaft
{
    // ======================================================================= Version 1.16: Free-to-Play-Umbau

    public class F2pState
    {
        public Dictionary<int, F2pInfo> Games = new Dictionary<int, F2pInfo>();
        public double Ruf = 20;                         // −100 gierig … +100 fair (Ruf als Monetarisierer)
        public List<float> RufHist = new List<float>();
        public List<string> Seen = new List<string>();  // gezeigte Gesetzes- und Ereignismeldungen
        public List<string> Log = new List<string>();
    }

    public class F2pInfo
    {
        public int GameId;
        public bool Init;
        // Pflege
        public double Content = 75, Tech = 70;
        public int BannerStreak;                        // bezahlte Banner seit dem letzten kostenlosen Inhalt
        public int JobKind = -1, JobDue = -1, JobStart = -1;
        public double JobCost;
        public int LastPatchWeek = -1, PatchCount;
        public int BacklashUntil = -1, EventUntil = -1, FeaturedUntil = -1, FeaturedLast = -1;
        // Monetarisierung: 0 Kosmetik, 1 Lootboxen/Gacha, 2 Booster, 3 Pay-to-Win, 4 Werbung, 5 VIP-Abo; Stufe 0–3
        public int[] Mon = new int[6];
        public bool Pity, KidSafe, CreatorCodes;
        public double PlayerValue = 1;                  // Wert der Spielerschaft (durch gekaufte Spieler verschoben)
        public double VipLegacy;                        // frühere MMO-Abonnenten mit VIP-Status
        // Wale
        public int WhaleExodusUntil = -1;
        public int LastWhaleEvent = -1, LastKidEvent = -1;
        // Spieler kaufen
        public double UaBudget;                         // pro Woche
        public int UaTarget;                            // 0 wie das Spiel, 1 kaufkräftige Märkte, 2 günstige Märkte
        // Server-Regionen
        public bool SrvEU = true, SrvAsia, ChinaPartner;
        public int ChinaStart = -1;
        // Banner und Kollaborationen
        public int BannerKind = -1, BannerPartner = -1, BannerStart = -1, BannerLive = -1, BannerEnd = -1;
        public double BannerBoost = 1;
        public string BannerName = "";
        public int BannerCount, CollabCount;
        // Abschalten
        public int ShutdownWeek = -1;
        public bool Refund, Offline, Silent, ShutDone;
        // Umstellung von einem MMO
        public int FromMmo = -1;
        // Kennzahlen der letzten Woche
        public double LastRev, LastAds, LastPayers, LastWhaleShare, LastInstalls, LastUa, LastR1, LastChurn, LastInflow, LastNet, LastAnger, LastCodes, LastChina;
        public double RevTotal, AdsTotal, UaSpent, CodePaid, ServerPaid;
        public List<float> Hist = new List<float>();
        public List<float> RevHist = new List<float>();
        public List<string> Log = new List<string>();
    }
}
