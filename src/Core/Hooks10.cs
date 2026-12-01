using System;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    // ======================================================================= Eigene Controller (seit 1.11)

    /// <summary>
    /// Mitarbeiter in einem freien Hardwareraum mit Controller-Projekt arbeiten wie an einer Konsole:
    /// gleiches Arbeitstempo, Technik-Punkte, Arbeitssymbole und Lernen. Das Spiel lässt Räume ohne
    /// Aufgabe ruhen; nur für diese Räume übernimmt die Mod den Arbeitsschritt. Hat der Raum eine
    /// Aufgabe des Spiels, läuft alles wie gewohnt.
    /// </summary>
    [HarmonyPatch(typeof(characterScript), "UpdateWork")]
    static class P_CtrlWork
    {
        static readonly System.Reflection.MethodInfo MiSpeed = AccessTools.Method(typeof(characterScript), "GetWorkSpeed");

        static bool Prefix(characterScript __instance, ref float ___deltaTimeUpdateWork, ref float ___timerUpdateWork, bool ___uiVisible)
        {
            if (Controllers.ActiveRooms.Count == 0) return true;
            var c = __instance;
            var r = c.roomS_;
            if (!r || r.typ != Controllers.RoomType || r.taskID != -1 || !Controllers.ActiveRooms.Contains(r.myID)) return true;
            try
            {
                var m = c.mS_;
                float dt = m.GetDeltaTime();
                if (dt <= 0f) return false;
                ___deltaTimeUpdateWork += dt;
                if (!c.IsVisible() || !___uiVisible)
                {
                    ___timerUpdateWork += Time.deltaTime;
                    if (___timerUpdateWork < 0.1f) return false;
                    ___timerUpdateWork = 0f;
                }
                float num = ___deltaTimeUpdateWork;
                ___deltaTimeUpdateWork = 0f;
                c.iDoWork = false;
                if (c.objectUsingID == -1 || !c.objectUsingS_ || !c.objectUsingS_.isArbeitsplatz || (c.moveS_ && c.moveS_.waitForceAnimation > 0f) || r.pause) return false;
                c.iDoWork = true;
                float f = 1f;
                if (!m.settings_sabotageOff && m.sabotage_work > 0) f *= 0.5f;
                if (m.devTimeSetting == 2) f *= 2f;
                float speed = MiSpeed != null ? (float)MiSpeed.Invoke(c, null) : 0.5f;
                c.workProgress += num * speed * f;
                if (c.workProgress < 1f) return false;
                c.workProgress = 0f;
                Controllers.WorkTick(c, r, ___uiVisible);
                return false;
            }
            catch (Exception e)
            {
                Plugin.Err("Ctrl.Work", e);
                Controllers.ActiveRooms.Clear();   // lieber das Spiel normal weiterlaufen lassen
                return true;
            }
        }
    }
}
