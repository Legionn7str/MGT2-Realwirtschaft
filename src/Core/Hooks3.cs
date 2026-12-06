using System;
using System.Collections.Generic;
using HarmonyLib;

namespace Realwirtschaft
{
    // ======================================================================= Auslagerung (seit 1.4)

    /// <summary>
    /// Ein Fremdstudio, das an deiner IP arbeitet, veröffentlicht beim eigenen Release-Durchlauf alle seine Spiele in
    /// Entwicklung. Das beauftragte Spiel wird für diesen Durchlauf als „im Handel“ markiert und damit übersprungen.
    /// </summary>
    [HarmonyPatch(typeof(publisherScript), "ReleaseGameInDevelopment")]
    static class P_HideCommissionedRelease
    {
        static void Prefix(publisherScript __instance, out List<gameScript> __state)
        {
            __state = null;
            if (!State.Active) return;
            try { __state = Commissions.HideFor(__instance.myID); } catch (Exception e) { Plugin.Err("HideCommissioned", e); }
            try
            {
                var more = Publishing.HideFor(__instance.myID);
                if (more != null) { if (__state == null) __state = more; else __state.AddRange(more); }
            }
            catch (Exception e) { Plugin.Err("HidePitched", e); }
        }

        static Exception Finalizer(Exception __exception, List<gameScript> __state)
        {
            if (__state != null) foreach (var g in __state) if (g) g.isOnMarket = false;
            return __exception;
        }
    }

    /// <summary>Das Studio soll sein eigenes Projekt sehen, nicht das beauftragte Spiel.</summary>
    [HarmonyPatch(typeof(publisherScript), "FindGameInDevelopment")]
    static class P_FindDevSkipCommissioned
    {
        static void Postfix(publisherScript __instance, ref gameScript __result)
        {
            if (!State.Active || !__result) return;
            try { if (Commissions.IsCommissioned(__result.myID) || Publishing.IsPitched(__result.myID)) __result = Commissions.OwnGameInDevelopment(__instance.myID); } catch { }
        }
    }

    /// <summary>Gemietete Server: nach jeder Neuzählung der Raumkapazität wieder einrechnen (nur äußerster Aufruf, die Methode ruft sich selbst auf).</summary>
    [HarmonyPatch(typeof(roomScript), "UpdateListInventar")]
    static class P_RoomRecount
    {
        static int _depth;
        static void Prefix() { _depth++; }
        static Exception Finalizer(Exception __exception, roomScript __instance)
        {
            _depth--;
            if (_depth <= 0)
            {
                _depth = 0;
                if (__exception == null && State.Active) { try { Outsource.OnRoomRecount(__instance); } catch { } }
            }
            return __exception;
        }
    }
}
