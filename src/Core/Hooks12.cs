using System;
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
    /// <item>Abgelegter Gegenstand (seit 1.18.2): fest verankert. Er verrutscht nicht mehr, und keine Berührung hebt ihn auf.
    /// Nur wenn sein Platz nicht mehr zum Raum gehört, gibt ihn das Spiel zurück (<c>UpdateUnkorrekterRoom</c>).</item>
    /// <item>Während der automatischen Einrichtung bleibt alles wie im Spiel, weil sie überlappende Teile über die
    /// Kollisionen wieder entfernt.</item>
    /// </list>
    /// </summary>
    static class FreePlace
    {
        public static bool On { get { try { return Cfg.FreePlace.Value; } catch { return false; } } }

        static int _logged;

        /// <summary>Kollision, die ignoriert werden soll?</summary>
        public static bool Ignore(objectScript self, Collision c)
        {
            try
            {
                if (!On || !self || c == null || !c.gameObject) return false;
                if (AutoBuild) return false;
                if (!self.picked) return true;                                   // abgelegt: nichts zählt
                if (c.gameObject.CompareTag("HideWall")) return false;
                var other = c.gameObject.GetComponentInParent<objectScript>();
                return other && other != self;                                   // in der Hand: andere Gegenstände zählen nicht
            }
            catch { return false; }
        }

        static bool AutoBuild { get { var ai = G.M ? G.M.autoInventar_ : null; return ai && ai.autoBuildEnabled; } }

        /// <summary>
        /// Abgelegten Gegenstand verankern (seit 1.18.2). Vorher blieb er ein beweglicher Körper: Die Physik schob überlappende
        /// Gegenstände bei jedem Aufwecken ein Stück weiter, bis sie eine Wand berührten – und das Spiel hob sie dann auf.
        /// Ein verankerter (kinematischer) Körper wandert nicht und meldet keine Berührung mit Wänden; Gegenstände in der Hand
        /// stoßen weiter an ihn.
        /// </summary>
        public static void Pin(objectScript o)
        {
            if (!o || o.picked) return;
            var rb = o.rigidbody ? o.rigidbody : o.GetComponent<Rigidbody>();
            if (!rb) return;
            if (AutoBuild) { if (!rb.isKinematic) rb.constraints = RigidbodyConstraints.FreezeAll; return; }   // die Einrichtung entfernt Überlappungen über Kollisionen
            if (!rb.isKinematic) rb.isKinematic = true;
            o.colided = false;
        }

        static float _next;
        /// <summary>Einmal pro Sekunde alles nachverankern, was nach der automatischen Einrichtung noch beweglich ist.</summary>
        public static void Tick()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1f;
            if (!On || AutoBuild || G.M.arrayObjectScripts == null) return;
            foreach (var o in G.M.arrayObjectScripts) if (o && o.gekauft && !o.picked && !(o.rigidbody && o.rigidbody.isKinematic)) Pin(o);
        }

        /// <summary>Diagnose: automatisches Aufheben, das nicht vom eigenen Mausklick kommt.</summary>
        public static void TraceClick(GameObject go)
        {
            try
            {
                if (!On || _logged >= 40 || !go) return;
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
            // Abgelegt: Diese Methode ist der Auslöser, der Gegenstände nach einer Berührung in die Hand legt
            if (FreePlace.On && __instance && !__instance.picked) return false;
            return !FreePlace.Ignore(__instance, collision);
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

    /// <summary>Beim Ablegen und beim Laden verankern, damit die Physik überlappende Teile nicht auseinanderschiebt.</summary>
    [HarmonyPatch(typeof(objectScript), "PlatziereObject")]
    static class P_FreePlaceFreeze
    {
        static void Postfix(objectScript __instance)
        {
            if (!FreePlace.On || !__instance || __instance.picked) return;
            try { FreePlace.Pin(__instance); }
            catch (Exception e) { Plugin.Err("FreePlace.Freeze", e); }
        }
    }
}
