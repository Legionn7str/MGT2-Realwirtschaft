using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>Hält den Mod-Zustand und speichert ihn neben dem Spielstand.</summary>
    public static class State
    {
        public static ModState S;
        public static int Slot = -1;
        public static bool Active => S != null && G.Ready && !G.M.multiplayer;

        static string Dir
        {
            get
            {
                string d = Path.Combine(Application.persistentDataPath, "Realwirtschaft");
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                return d;
            }
        }
        static string FileFor(int slot) => Path.Combine(Dir, "savegame" + slot + ".json");

        static readonly JsonSerializerSettings Js = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Include,
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            Formatting = Formatting.None,
        };

        /// <summary>Statische Zwischenspeicher gehören zum vorher geladenen Spielstand: vor jedem Laden leeren.</summary>
        static void ResetCaches()
        {
            try { Market.ResetCaches(); } catch { }
            try { Fairs.ResetCaches(); } catch { }
            try { Controllers.ResetCaches(); } catch { }
            try { Bank.ResetCaches(); } catch { }
            try { Publishing.ResetCaches(); } catch { }
            try { Magazines.ResetCaches(); } catch { }
            try { SportLicenses.ResetCaches(); } catch { }
        }

        public static void NewGame(bool fresh = false)
        {
            ResetCaches();
            S = new ModState();
            Feat.Snapshot(S, fresh);
            try { UI.MainBar.Rebuild(); } catch { }
            S.CreatedWeek = G.Now;
            S.Ledger.Year = G.Year;
            S.Initialized = false; // Aufbau erfolgt beim ersten Frame im Spiel (Sim.EnsureInit)
            Plugin.Log.LogInfo("Mod-Zustand angelegt – Aufbau folgt, sobald das Spiel bereit ist.");
        }

        /// <summary>Falls ein Spiel ohne Mod-Daten läuft (z. B. erster Start mit dem Mod).</summary>
        public static void Ensure()
        {
            if (S != null) return;
            if (!G.Ready || G.M.multiplayer) return;
            NewGame();
        }

        public static void Save(int slot)
        {
            if (S == null || !G.Ready || G.M.multiplayer) return;
            try
            {
                Slot = slot;
                string json = JsonConvert.SerializeObject(S, Js);
                string f = FileFor(slot);
                File.WriteAllText(f + ".tmp", json);
                if (File.Exists(f)) File.Delete(f);
                File.Move(f + ".tmp", f);
                Plugin.Dbg("Mod-Daten gespeichert: " + f + " (" + json.Length / 1024 + " KB)");
            }
            catch (Exception e) { Plugin.Err("Save", e); }
        }

        public static void Load(int slot)
        {
            ResetCaches();
            if (!G.Ready || G.M.multiplayer) { S = null; return; }
            Slot = slot;
            string f = FileFor(slot);
            try
            {
                if (File.Exists(f))
                {
                    S = JsonConvert.DeserializeObject<ModState>(File.ReadAllText(f), Js);
                    Feat.Snapshot(S, false);
                    try { UI.MainBar.Rebuild(); } catch { }
                    Sim.AfterLoad();
                    Plugin.Log.LogInfo("Mod-Daten geladen: Slot " + slot);
                    return;
                }
            }
            catch (Exception e) { Plugin.Err("Load", e); }
            Plugin.Log.LogInfo("Keine Mod-Daten für Slot " + slot + " – starte mit aktuellem Spielstand.");
            NewGame();
        }
    }
}
