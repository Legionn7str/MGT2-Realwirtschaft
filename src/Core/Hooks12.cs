using System;
using System.Collections.Generic;
using System.Diagnostics;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    // ======================================================================= Gegenstände frei platzieren (seit 1.16.1)

    /// <summary>
    /// Das Spiel verbietet das Ablegen, sobald sich die Kollisionsboxen zweier Gegenstände berühren (bei Tischen samt
    /// Stuhl und Bewegungsraum), und hebt abgelegte Gegenstände bei jeder Berührung automatisch wieder auf. Mit der Option
    /// dürfen sich Gegenstände überlappen – Wände, Raumgrenzen und die richtige Raumart gelten weiter.
    /// <list type="bullet">
    /// <item>Gegenstand in der Hand: Berührungen mit anderen Gegenständen zählen nicht, Wände weiter schon.</item>
    /// <item>Abgelegter Gegenstand (seit 1.16.4): reagiert nur noch auf Wände – keine andere Berührung hebt ihn mehr auf.</item>
    /// <item>Während der automatischen Einrichtung bleibt alles wie im Spiel, weil sie überlappende Teile über die
    /// Kollisionen wieder entfernt.</item>
    /// </list>
    /// </summary>
    static class FreePlace
    {
        public static bool On { get { try { return Cfg.FreePlace.Value; } catch { return false; } } }

        static int _logged;
        static readonly HashSet<string> _seen = new HashSet<string>();

        /// <summary>Kollision, die ignoriert werden soll?</summary>
        public static bool Ignore(objectScript self, Collision c)
        {
            try
            {
                if (!On || !self || c == null || !c.gameObject) return false;
                var ai = G.M ? G.M.autoInventar_ : null;
                if (ai && ai.autoBuildEnabled) return false;
                if (c.gameObject.CompareTag("HideWall")) return false;
                if (!self.picked) return true;                                   // abgelegt: nur Wände zählen
                var other = c.gameObject.GetComponentInParent<objectScript>();
                return other && other != self;                                   // in der Hand: andere Gegenstände zählen nicht
            }
            catch { return false; }
        }

        /// <summary>Diagnose: welche Berührung hebt einen abgelegten Gegenstand trotzdem auf?</summary>
        public static void Trace(objectScript self, Collision c)
        {
            try
            {
                if (!On || _logged >= 20 || !self || self.picked || !self.gekauft || c == null || !c.gameObject) return;
                if (self.guiMain && self.guiMain.menuOpen) return;
                string key = self.name + "|" + c.gameObject.name;
                if (!_seen.Add(key)) return;
                _logged++;
                Plugin.Log.LogInfo($"Frei platzieren: „{self.name}“ wird durch Berührung mit „{c.gameObject.name}“ (Tag {c.gameObject.tag}, Ebene {c.gameObject.layer}) aufgehoben.");
            }
            catch { }
        }

        /// <summary>Diagnose: automatisches Aufheben, das nicht vom eigenen Mausklick kommt.</summary>
        public static void TraceClick(GameObject go)
        {
            try
            {
                if (!On || _logged >= 20 || !go) return;
                var st = new StackTrace(1, false);
                for (int i = 0; i < st.FrameCount && i < 10; i++)
                {
                    var m = st.GetFrame(i)?.GetMethod();
                    if (m == null) continue;
                    string type = m.DeclaringType != null ? m.DeclaringType.Name : "";
                    if (type == "pickObjectScript" && m.Name == "Pick") return;          // eigener Mausklick
                    if (type == "pickObjectScript" || m.Name.Contains("Click") || m.Name.Contains("DMD") || type.StartsWith("P_")) continue;
                    _logged++;
                    Plugin.Log.LogInfo($"Frei platzieren: „{go.name}“ automatisch aufgehoben (Auslöser {type}.{m.Name}).");
                    return;
                }
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(objectScript), "OnCollisionEnter")]
    static class P_FreePlaceEnter
    {
        static bool Prefix(objectScript __instance, Collision collision) => !FreePlace.Ignore(__instance, collision);
    }

    [HarmonyPatch(typeof(objectScript), "OnCollisionStay")]
    static class P_FreePlaceStay
    {
        static bool Prefix(objectScript __instance, Collision collision)
        {
            if (FreePlace.Ignore(__instance, collision)) return false;
            FreePlace.Trace(__instance, collision);
            return true;
        }
    }

    [HarmonyPatch(typeof(objectScript), "OnCollisionExit")]
    static class P_FreePlaceExit
    {
        static bool Prefix(objectScript __instance, Collision collision) => !FreePlace.Ignore(__instance, collision);
    }

    /// <summary>Beim Aufnehmen eine alte Kollisionsmarke löschen – sonst bleibt der Gegenstand rot und lässt sich nicht
    /// mehr ablegen. Steht er wirklich an einer Wand, setzt die nächste Berührung sie sofort wieder.</summary>
    [HarmonyPatch(typeof(objectScript), "PickUp")]
    static class P_FreePlacePickUp
    {
        static void Postfix(objectScript __instance)
        {
            if (FreePlace.On && __instance) __instance.colided = false;
        }
    }

    /// <summary>Nur Diagnose: protokolliert, was einen Gegenstand ohne Mausklick aufhebt.</summary>
    [HarmonyPatch(typeof(pickObjectScript), "Click")]
    static class P_FreePlaceClick
    {
        static void Prefix(GameObject go) => FreePlace.TraceClick(go);
    }

    /// <summary>Abgelegte Gegenstände festhalten, damit die Physik überlappende Teile nicht auseinanderschiebt.</summary>
    [HarmonyPatch(typeof(objectScript), "PlatziereObject")]
    static class P_FreePlaceFreeze
    {
        static void Postfix(objectScript __instance)
        {
            if (!FreePlace.On || !__instance || __instance.picked) return;
            try
            {
                var rb = __instance.rigidbody ? __instance.rigidbody : __instance.GetComponent<Rigidbody>();
                if (rb && !rb.isKinematic) rb.constraints = RigidbodyConstraints.FreezeAll;
                __instance.colided = false;
            }
            catch (Exception e) { Plugin.Err("FreePlace.Freeze", e); }
        }
    }
}
