using System.Collections.Generic;

namespace Realwirtschaft
{
    // ======================================================================= Version 1.9: Entwicklerteams, Kopierschutz-Automatik

    /// <summary>Interne Entwicklerteams (wie „Team 1, 2, 3“ bei Blizzard): Räume gehören fest zu einem Team.</summary>
    public class TeamState
    {
        public List<DevTeam> Teams = new List<DevTeam>();
        public int NextId = 1;
        /// <summary>Raum-ID → Team-ID.</summary>
        public Dictionary<int, int> RoomTeam = new Dictionary<int, int>();
        /// <summary>Reihenfolge der Zuordnung (der zuerst zugeordnete Raum eines Typs führt).</summary>
        public Dictionary<int, int> RoomOrder = new Dictionary<int, int>();
        public int NextOrder = 1;
    }

    public class DevTeam
    {
        public int Id;
        public string Name = "";
        public int Color;                 // Index in die Teamfarben
        public bool Auto = true;          // Räume automatisch steuern
        public bool BuyPackages = true;   // alle Pakete (Grafik, Sound, Motion Capture, QA) kaufen
        public bool QaPolish = true;      // QA: nach dem Bugfixing polieren, bei neuen Bugs zurück
        public bool SupportRooms = true;  // weitere Räume gleichen Typs unterstützen den ersten
        public bool BankruptcyBrake = true; // seit 1.10: keine neuen Pakete, wenn höchstens 6 Monate bis zur Pleite bleiben
        public bool NextGamePrompt;       // seit 1.10: nach einem Release das Fenster „Neues Spiel“ für den Entwicklungsraum öffnen
        public int PromptedAfter = -1;    // Spiel, nach dessen Release zuletzt angeboten wurde
        public long MinCash;              // Pakete nur kaufen, wenn danach so viel Geld übrig bleibt (0 = immer kaufen, auch im Minus)
        public int CreatedWeek;
        public int CurrentGame = -1;
        public int CurrentSince = -1;
        public double PackageSpend;       // gesamt für Pakete ausgegeben
        public string LastNote = "";      // letzter Hinweis (z. B. „wartet auf Geld“)
        public int LastNoteWeek = -1;
        public List<TeamGame> Games = new List<TeamGame>();
    }

    public class TeamGame
    {
        public int GameId;
        public string Name = "";
        public int StartWeek;
        public int EndWeek = -1;
        public int Review;
        public double Packages;           // Paketkosten für dieses Spiel
        public int Genre = -1;            // Hauptgenre (seit 1.10, für die Genre-Erfahrung)
        public bool BonusApplied;         // Erfahrungsbonus schon in die Wertung eingerechnet
        public double Bonus;              // Höhe des Erfahrungsbonus (z. B. 0,03 = +3 % Punkte)
    }

    /// <summary>Kopierschutz und Anti-Cheat: schon angebotene Neuheiten und offene Kauf-Fenster.</summary>
    public class SoftwareState
    {
        public List<int> SeenCopy = new List<int>();
        public List<int> SeenCheat = new List<int>();
        public List<int> PendingCopy = new List<int>();
        public List<int> PendingCheat = new List<int>();
        public bool Initialized;
    }
}
