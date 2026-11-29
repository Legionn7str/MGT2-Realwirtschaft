using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Markenreservierung (seit 1.7): Vor dem Spielstart wählst du aus allen NPC-Marken des Spiels (beim Realism Mod die
    /// echten Reihen wie Call of Duty, FIFA oder Street Fighter) deine Lieblingsmarken. NPC-Firmen entwickeln sie dann nie –
    /// die Namen bleiben für dich frei, sobald ihre Zeit gekommen ist. Reserviert wird nur beim Spielstart, freigeben geht jederzeit.
    /// </summary>
    public static class Brands
    {
        public class Entry
        {
            public string Name = "";
            public int Pub = -1, Genre = -1, SubGenre = -1, Year, Quality;
            public bool Mmo, F2p;
        }

        static List<Entry> _all;
        static Dictionary<int, string> _pubs;

        static string DataDir
        {
            get
            {
                string r = Application.dataPath + "/RealismMod/Text/DATA/";
                if (File.Exists(r + "NpcIPs.txt") || File.Exists(r + "npcIPs.txt")) return r;
                return Application.dataPath + "/Extern/Text/DATA/";
            }
        }

        static string ReadData(string file)
        {
            string dir = DataDir;
            string p = dir + file;
            if (!File.Exists(p))
            {
                var hit = Directory.Exists(dir) ? Directory.GetFiles(dir).FirstOrDefault(f => string.Equals(Path.GetFileName(f), file, StringComparison.OrdinalIgnoreCase)) : null;
                if (hit == null) return "";
                p = hit;
            }
            // Unicode wie im Spiel; StreamReader erkennt eine BOM selbst
            using (var r = new StreamReader(p, System.Text.Encoding.Unicode, true)) return r.ReadToEnd();
        }

        static readonly Regex RxPub = new Regex(@"<[РP](\d+)>"), RxG = new Regex(@"<G(\d+)>"), RxSG = new Regex(@"<SG(\d+)>"), RxY = new Regex(@"<Y(\d+)>"), RxQ = new Regex(@"<%(\d+)>");

        public static string NameOf(string line)
        {
            if (string.IsNullOrEmpty(line)) return "";
            int i = line.IndexOf('<');
            return (i >= 0 ? line.Substring(0, i) : line).Trim();
        }

        static int Num(Regex rx, string s) { var m = rx.Match(s); return m.Success ? int.Parse(m.Groups[1].Value) : -1; }

        /// <summary>Alle NPC-Marken aus den Spieldaten, nach Jahr sortiert.</summary>
        public static List<Entry> All
        {
            get
            {
                if (_all != null) return _all;
                _all = new List<Entry>();
                try
                {
                    foreach (var raw in ReadData("NpcIPs.txt").Split('\n'))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("//") || !line.Contains("<Y")) continue;
                        var e = new Entry { Name = NameOf(line), Pub = Num(RxPub, line), Genre = Num(RxG, line), SubGenre = Num(RxSG, line), Year = Num(RxY, line), Quality = Num(RxQ, line), Mmo = line.Contains("<MMO>"), F2p = line.Contains("<F2P>") };
                        if (e.Name.Length == 0 || _all.Any(x => x.Name == e.Name)) continue;
                        _all.Add(e);
                    }
                    _all = _all.OrderBy(e => e.Year).ThenBy(e => e.Name).ToList();
                }
                catch (Exception ex) { Plugin.Err("Brands.Load", ex); }
                return _all;
            }
        }

        public static string PubName(int id)
        {
            if (id < 0) return "–";
            try { var p = G.Pub(id); if (p) return p.GetName(); } catch { }
            if (_pubs == null)
            {
                _pubs = new Dictionary<int, string>();
                try
                {
                    int cur = -1;
                    foreach (var raw in ReadData("Publisher.txt").Split('\n'))
                    {
                        string l = raw.Trim();
                        if (l.StartsWith("[ID]")) int.TryParse(l.Substring(4), out cur);
                        else if (cur >= 0 && l.StartsWith("[NAME EN]") && !_pubs.ContainsKey(cur)) _pubs[cur] = l.Substring(9).Trim();
                    }
                }
                catch { }
            }
            return _pubs.TryGetValue(id, out var n) ? n : "#" + id;
        }

        // ------------------------------------------------------------------ Reservierung
        /// <summary>Aktuell gültige Reservierungen: im Menü „Neues Spiel“ die Auswahl, sonst die des Spielstands.</summary>
        public static ICollection<string> Reserved
        {
            get
            {
                if (Feat.PendingActive) return Feat.PendingIps;
                var s = State.S;
                return s?.ReservedIps != null ? (ICollection<string>)s.ReservedIps : Array.Empty<string>();
            }
        }

        public static bool IsReserved(string name) => !string.IsNullOrEmpty(name) && Reserved.Contains(name);

        static string[] _ipNamesFor; static string[] _ipNames;
        static string[] _gameNamesFor; static string[] _gameNames;
        static int _logged;

        /// <summary>Vor jeder Markenvergabe an NPC-Firmen: reservierte Marken als vergeben markieren.</summary>
        public static void BlockIps(textScript t)
        {
            var res = Reserved;
            if (t == null || res.Count == 0 || t.npcIPs == null) return;
            if (t.npcIPsInUse == null || t.npcIPsInUse.Length != t.npcIPs.Length)
            {
                var old = t.npcIPsInUse ?? new bool[0];
                t.npcIPsInUse = new bool[t.npcIPs.Length];
                Array.Copy(old, t.npcIPsInUse, Math.Min(old.Length, t.npcIPsInUse.Length));
            }
            if (!ReferenceEquals(_ipNamesFor, t.npcIPs)) { _ipNamesFor = t.npcIPs; _ipNames = t.npcIPs.Select(NameOf).ToArray(); }
            int n = 0;
            for (int i = 0; i < _ipNames.Length; i++)
                if (!t.npcIPsInUse[i] && res.Contains(_ipNames[i])) { t.npcIPsInUse[i] = true; n++; }
            if (n > 0 && _logged++ < 5) Plugin.Log.LogInfo($"Markenreservierung: {n} Marken für NPC-Firmen gesperrt.");
        }

        /// <summary>Auch der Pool der Zufallsnamen darf reservierte Namen nicht vergeben.</summary>
        public static void BlockGameNames(textScript t)
        {
            var res = Reserved;
            if (t == null || res.Count == 0 || t.npcGames == null) return;
            if (t.npcGameNameInUse == null || t.npcGameNameInUse.Length != t.npcGames.Length)
            {
                var old = t.npcGameNameInUse ?? new bool[0];
                t.npcGameNameInUse = new bool[t.npcGames.Length];
                Array.Copy(old, t.npcGameNameInUse, Math.Min(old.Length, t.npcGameNameInUse.Length));
            }
            if (!ReferenceEquals(_gameNamesFor, t.npcGames)) { _gameNamesFor = t.npcGames; _gameNames = t.npcGames.Select(NameOf).ToArray(); }
            for (int i = 0; i < _gameNames.Length; i++)
                if (!t.npcGameNameInUse[i] && res.Contains(_gameNames[i])) t.npcGameNameInUse[i] = true;
        }

        /// <summary>Reservierung im laufenden Spiel aufgeben: NPC-Firmen dürfen die Marke danach wieder nutzen.</summary>
        public static string Release(string name)
        {
            var s = State.S;
            if (s?.ReservedIps == null || !s.ReservedIps.Remove(name)) return null;
            try
            {
                var t = G.Txt;
                if (t != null && t.npcIPs != null && t.npcIPsInUse != null)
                    for (int i = 0; i < t.npcIPs.Length && i < t.npcIPsInUse.Length; i++)
                        if (NameOf(t.npcIPs[i]) == name && !G.AllGames.Any(g => g.GetNameSimple() == name)) t.npcIPsInUse[i] = false;
                if (t != null && t.npcGames != null && t.npcGameNameInUse != null)
                    for (int i = 0; i < t.npcGames.Length && i < t.npcGameNameInUse.Length; i++)
                        if (NameOf(t.npcGames[i]) == name) t.npcGameNameInUse[i] = false;
            }
            catch { }
            News.Add(Loc.T($"Du gibst die Marke „{name}“ frei – andere Firmen dürfen sie jetzt entwickeln.", $"You release the brand \"{name}\" – other companies may now develop it."), News.Own, G.PlayerId);
            return null;
        }

        /// <summary>Hast du die Marke schon umgesetzt (eigenes Spiel mit diesem Namen)?</summary>
        public static gameScript MyGameFor(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return G.AllGames.FirstOrDefault(g => (g.developerID == G.PlayerId || g.publisherID == G.PlayerId || g.ownerID == G.PlayerId)
                                                   && g.GetNameSimple().StartsWith(name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Monatlich: Hinweis, wenn eine reservierte Marke ihr ursprüngliches Startjahr erreicht.</summary>
        public static void Monthly()
        {
            var s = State.S;
            if (s?.ReservedIps == null || s.ReservedIps.Count == 0) return;
            if (s.ReservedNotified == null) s.ReservedNotified = new List<string>();
            foreach (var e in All.Where(x => s.ReservedIps.Contains(x.Name) && x.Year <= G.Year && !s.ReservedNotified.Contains(x.Name)))
            {
                s.ReservedNotified.Add(e.Name);
                if (MyGameFor(e.Name)) continue;
                if (e.Year < G.Year - 1) continue;      // Spielstart nach dem Jahr: still übernehmen
                News.Add(Loc.T($"Deine reservierte Marke „{e.Name}“ wäre jetzt dran ({Esports.GenreName(e.Genre)}, ursprünglich {e.Year} von {PubName(e.Pub)}). Niemand sonst darf sie entwickeln.",
                               $"Your reserved brand \"{e.Name}\" is due now ({Esports.GenreName(e.Genre)}, originally {e.Year} by {PubName(e.Pub)}). Nobody else may develop it."), News.Own, G.PlayerId, true);
            }
        }
    }
}
