using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Kopierschutz und Anti-Cheat (seit 1.9): Kommt eine bessere Lösung auf den Markt, öffnet sich sofort das
    /// Kauffenster des Spiels. Nach dem Kauf wird sie in alle eigenen Spiele in Entwicklung eingebaut
    /// (Einbaukosten wie über „Kopierschutz ändern“). Neue Spiele wählen das beste gekaufte Produkt
    /// ohnehin selbst vor.
    /// </summary>
    public static class SoftwareAuto
    {
        public static bool On { get { try { return Cfg.CopyProtectAuto.Value && G.M && !G.M.multiplayer; } catch { return false; } } }
        static SoftwareState S => State.S.X.Soft;

        public static IEnumerable<copyProtectScript> Copies()
        {
            foreach (var go in GameObject.FindGameObjectsWithTag("CopyProtect")) { var c = go ? go.GetComponent<copyProtectScript>() : null; if (c) yield return c; }
        }
        public static IEnumerable<antiCheatScript> Cheats()
        {
            foreach (var go in GameObject.FindGameObjectsWithTag("AntiCheat")) { var c = go ? go.GetComponent<antiCheatScript>() : null; if (c) yield return c; }
        }

        static bool Unlocked(int id) { try { return G.M.unlock_ && G.M.unlock_.Get(id); } catch { return false; } }
        public static bool CopyResearched => Unlocked(31);
        public static bool CheatResearched => Unlocked(64);

        public static float BestCopyOwned() { float b = 0; foreach (var c in Copies()) if (c.isUnlocked && c.inBesitz && c.effekt > b) b = c.effekt; return b; }
        public static float BestCheatOwned() { float b = 0; foreach (var c in Cheats()) if (c.isUnlocked && c.inBesitz && c.effekt > b) b = c.effekt; return b; }

        public static copyProtectScript BetterCopy() => Copies().Where(c => c.isUnlocked && !c.inBesitz && c.effekt > BestCopyOwned()).OrderByDescending(c => c.effekt).FirstOrDefault();
        public static antiCheatScript BetterCheat() => Cheats().Where(c => c.isUnlocked && !c.inBesitz && c.effekt > BestCheatOwned()).OrderByDescending(c => c.effekt).FirstOrDefault();

        /// <summary>Neu freigeschaltete Produkte vormerken (Postfix von unlockScript.CheckUnlock und wöchentlich).</summary>
        public static void Detect()
        {
            if (!On || State.S == null) return;
            var s = S;
            if (!s.Initialized)
            {
                // Beim ersten Mal nur merken, was es schon gibt – keine Kauffenster für Altbestand
                foreach (var c in Copies()) if (c.isUnlocked && !s.SeenCopy.Contains(c.myID)) s.SeenCopy.Add(c.myID);
                foreach (var c in Cheats()) if (c.isUnlocked && !s.SeenCheat.Contains(c.myID)) s.SeenCheat.Add(c.myID);
                s.Initialized = true;
                return;
            }
            float bc = BestCopyOwned(), ba = BestCheatOwned();
            foreach (var c in Copies().Where(c => c.isUnlocked && !s.SeenCopy.Contains(c.myID)).ToList())
            {
                s.SeenCopy.Add(c.myID);
                if (!c.inBesitz && c.effekt > bc && !s.PendingCopy.Contains(c.myID)) s.PendingCopy.Add(c.myID);
            }
            foreach (var c in Cheats().Where(c => c.isUnlocked && !s.SeenCheat.Contains(c.myID)).ToList())
            {
                s.SeenCheat.Add(c.myID);
                if (!c.inBesitz && c.effekt > ba && !s.PendingCheat.Contains(c.myID)) s.PendingCheat.Add(c.myID);
            }
        }

        static float _next;

        /// <summary>Aus Runtime.Update: vorgemerktes Kauffenster öffnen, sobald kein Menü offen ist.</summary>
        public static void Tick()
        {
            if (!On || State.S == null || !G.Gui) return;
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1f;
            var s = S;
            if (s.PendingCopy.Count == 0 && s.PendingCheat.Count == 0) return;
            if (G.Gui.menuOpen || UI.Windows.AnyOpen) return;
            try
            {
                if (s.PendingCopy.Count > 0 && CopyResearched)
                {
                    int id = s.PendingCopy[0]; s.PendingCopy.RemoveAt(0);
                    var c = Copies().FirstOrDefault(x => x.myID == id);
                    if (c && !c.inBesitz && c.effekt > BestCopyOwned()) OpenCopy(c);
                    return;
                }
                if (s.PendingCheat.Count > 0 && CheatResearched)
                {
                    int id = s.PendingCheat[0]; s.PendingCheat.RemoveAt(0);
                    var c = Cheats().FirstOrDefault(x => x.myID == id);
                    if (c && !c.inBesitz && c.effekt > BestCheatOwned()) OpenCheat(c);
                }
            }
            catch (Exception e) { Plugin.Err("SoftwareAuto.Tick", e); }
        }

        /// <summary>Kaufliste des Spiels öffnen und gleich das Kauffenster des neuen Produkts darüberlegen.</summary>
        public static void OpenCopy(copyProtectScript c)
        {
            G.Gui.DROPDOWN_BuyCopyProtect();
            if (!c) return;
            var w = G.Gui.uiObjects[50];
            G.Gui.ActivateMenu(w);
            w.GetComponent<Menu_W_BuyCopyProtect>().Init(c);
        }

        public static void OpenCheat(antiCheatScript c)
        {
            G.Gui.DROPDOWN_BuyAntiCheat();
            if (!c) return;
            var w = G.Gui.uiObjects[235];
            G.Gui.ActivateMenu(w);
            w.GetComponent<Menu_W_BuyAntiCheat>().Init(c);
        }

        static IEnumerable<gameScript> DevGames() => Outsource.GamesInDevelopment.Where(g => !g.arcade);

        /// <summary>Nach dem Kauf eines Kopierschutzes: in alle Spiele in Entwicklung einbauen, wenn er besser ist.</summary>
        public static void BoughtCopy(copyProtectScript c)
        {
            if (!On || !c || State.S == null) return;
            int done = 0, noMoney = 0; long spent = 0;
            foreach (var g in DevGames().ToList())
            {
                float cur = 0;
                try { var old = g.gameCopyProtect >= 0 ? Copies().FirstOrDefault(x => x.myID == g.gameCopyProtect) : null; cur = old ? old.effekt : 0; } catch { }
                if (g.gameCopyProtect == c.myID || c.effekt <= cur) continue;
                int cost = c.GetDevCosts();
                if (cost > 0 && G.M.NotEnoughMoney(cost)) { noMoney++; continue; }
                if (cost > 0) { G.M.Pay(cost, 10); g.costs_entwicklung += cost; spent += cost; }
                g.gameCopyProtect = c.myID; g.gameCopyProtectScript_ = c;
                done++;
            }
            Report(c.GetName(), done, noMoney, spent);
        }

        public static void BoughtCheat(antiCheatScript c)
        {
            if (!On || !c || State.S == null) return;
            int done = 0, noMoney = 0; long spent = 0;
            foreach (var g in DevGames().ToList())
            {
                float cur = 0;
                try { var old = g.gameAntiCheat >= 0 ? Cheats().FirstOrDefault(x => x.myID == g.gameAntiCheat) : null; cur = old ? old.effekt : 0; } catch { }
                if (g.gameAntiCheat == c.myID || c.effekt <= cur) continue;
                int cost = c.GetDevCosts();
                if (cost > 0 && G.M.NotEnoughMoney(cost)) { noMoney++; continue; }
                if (cost > 0) { G.M.Pay(cost, 10); g.costs_entwicklung += cost; spent += cost; }
                g.gameAntiCheat = c.myID; g.gameAntiCheatScript_ = c;
                done++;
            }
            Report(c.GetName(), done, noMoney, spent);
        }

        static void Report(string name, int done, int noMoney, long spent)
        {
            if (done == 0 && noMoney == 0) return;
            string t = Loc.T($"„{name}“ in {done} Spiel(e) in Entwicklung eingebaut (Einbaukosten {G.MoneyShort(spent)}).", $"\"{name}\" added to {done} game(s) in development (integration costs {G.MoneyShort(spent)}).");
            if (noMoney > 0) t += Loc.T($" {noMoney} Spiel(e) ohne Geld übersprungen.", $" {noMoney} game(s) skipped – not enough money.");
            G.TickerNow(t);
        }
    }
}
