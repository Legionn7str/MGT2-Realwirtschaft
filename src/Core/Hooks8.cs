using System;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    // ======================================================================= Kopierschutz & Anti-Cheat (seit 1.9)

    /// <summary>Neu freigeschaltete Kopierschutz-/Anti-Cheat-Produkte vormerken (das Kauffenster öffnet sich danach).</summary>
    [HarmonyPatch(typeof(unlockScript), "CheckUnlock")]
    static class P_SoftUnlock
    {
        static void Postfix(bool showMessage)
        {
            if (!showMessage) return;
            try { SoftwareAuto.Detect(); } catch (Exception e) { Plugin.Err("SoftwareAuto.Detect", e); }
        }
    }

    /// <summary>Gekauften Kopierschutz in alle Spiele in Entwicklung einbauen.</summary>
    [HarmonyPatch(typeof(Menu_W_BuyCopyProtect), "BUTTON_Yes")]
    static class P_SoftBuyCopy
    {
        static void Postfix(copyProtectScript ___cpS_)
        {
            try { SoftwareAuto.BoughtCopy(___cpS_); } catch (Exception e) { Plugin.Err("SoftwareAuto.Copy", e); }
        }
    }

    /// <summary>Gekauftes Anti-Cheat in alle Spiele in Entwicklung einbauen.</summary>
    [HarmonyPatch(typeof(Menu_W_BuyAntiCheat), "BUTTON_Yes")]
    static class P_SoftBuyCheat
    {
        static void Postfix(antiCheatScript ___acS_)
        {
            try { SoftwareAuto.BoughtCheat(___acS_); } catch (Exception e) { Plugin.Err("SoftwareAuto.Cheat", e); }
        }
    }

    // ======================================================================= Genre-Erfahrung der Teams (seit 1.10)

    /// <summary>Vor der Wertung beim Release: Erfahrungsbonus des Teams einmalig auf die Punkte.</summary>
    [HarmonyPatch(typeof(gameScript), "CalcReview")]
    static class P_TeamXp
    {
        static void Prefix(gameScript __instance, bool entwicklungsbericht)
        {
            if (entwicklungsbericht || !__instance || __instance.reviewTotal > 0) return;
            try { Teams.ApplyXp(__instance); } catch (Exception e) { Plugin.Err("Teams.Xp", e); }
        }
    }

    // ======================================================================= Mehrere Türen pro Raum (seit 1.9)

    /// <summary>
    /// Im Tür-Modus des Raumbaus löscht das Spiel beim Setzen alle anderen Türen des Raums. Ersatz:
    /// Jeder Klick setzt eine weitere Tür (bis zu vier), ein Klick auf eine gesetzte Tür entfernt sie,
    /// Entf löscht wie gewohnt alle. Speichern, Laden und Wegfindung arbeiten im Spiel ohnehin pro Feld.
    /// </summary>
    [HarmonyPatch(typeof(buildRoomScript), "SetDoor")]
    static class P_MultiDoor
    {
        public const int MaxDoors = 4;

        static bool Out(int x, int y) => x < 0 || y < 0 || x >= mapScript.mapSizeX || y >= mapScript.mapSizeY;

        static bool Prefix(buildRoomScript __instance, RaycastHit ___hit, ref bool ___errorDoor, ref bool ___makeUpdate, mapScript ___mapScript_, GUI_Main ___guiMain, sfxScript ___sfx_)
        {
            if (!MultiDoor.On) return true;
            try
            {
                var b = __instance;
                if (b.modus != 2) return false;
                if (Input.GetKeyUp(KeyCode.Delete))
                {
                    ___sfx_.PlaySound(1, force: true);
                    for (int i = 0; i < mapScript.mapSizeX; i++) for (int j = 0; j < mapScript.mapSizeY; j++) b.mapDoors[i, j] = 0;
                    ___makeUpdate = true;
                    return false;
                }
                if (!___hit.transform || ___guiMain.IsMouseOverGUI()) return false;
                int x = b.posX, y = b.posY;
                if (Out(x, y)) return false;
                ___errorDoor = false;
                // Klick auf eine schon gesetzte Tür dieses Raums: wieder entfernen
                if (b.mapDoors[x, y] > 0)
                {
                    if (Input.GetMouseButtonUp(0)) { ___sfx_.PlaySound(1, force: true); b.mapDoors[x, y] = 0; ___makeUpdate = true; }
                    return false;
                }
                var m = ___mapScript_;
                if (m.mapDoors[x, y] > 0 || m.mapWindows[x, y] > 0) { ___errorDoor = true; return false; }
                int nx = x, ny = y;
                switch (Mathf.RoundToInt(___hit.transform.eulerAngles.y))
                {
                    case 180: nx = x - 1; break;
                    case 0: nx = x + 1; break;
                    case 90: ny = y - 1; break;
                    case 270: ny = y + 1; break;
                }
                if ((nx != x || ny != y) && !Out(nx, ny) && (m.mapRoomID[nx, ny] == 0 || m.mapRoomID[nx, ny] > 1)) ___errorDoor = true;
                int count = 0;
                for (int i = 0; i < mapScript.mapSizeX; i++) for (int j = 0; j < mapScript.mapSizeY; j++) if (b.mapDoors[i, j] > 0) count++;
                if (count >= MaxDoors) ___errorDoor = true;
                if (___errorDoor || !Input.GetMouseButtonUp(0)) return false;
                ___sfx_.PlaySound(0, force: true);
                b.mapWindows[x, y] = 0;
                b.mapDoors[x, y] = Mathf.RoundToInt(___hit.transform.localEulerAngles.y + 1000f);
                ___makeUpdate = true;
                return false;
            }
            catch (Exception e) { Plugin.Err("MultiDoor", e); return true; }
        }
    }

    public static class MultiDoor
    {
        public static bool On { get { try { return Cfg.MultiDoor.Value && G.M && !G.M.multiplayer; } catch { return false; } } }
    }
}
