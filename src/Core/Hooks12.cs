using System;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    // ======================================================================= Gegenstände frei platzieren (seit 1.16.1)

    /// <summary>
    /// Das Spiel verbietet das Ablegen, sobald sich die Kollisionsboxen zweier Gegenstände berühren (bei Tischen samt
    /// Stuhl und Bewegungsraum), und hebt überlappende Gegenstände sogar automatisch wieder auf. Mit der Option dürfen sich
    /// Gegenstände überlappen – Wände, Raumgrenzen und die richtige Raumart gelten weiter. Während der automatischen
    /// Einrichtung bleibt alles wie im Spiel, weil sie überlappende Teile über die Kollisionen wieder entfernt.
    /// </summary>
    static class FreePlace
    {
        public static bool On { get { try { return Cfg.FreePlace.Value; } catch { return false; } } }

        /// <summary>Kollision zweier Gegenstände, die ignoriert werden soll?</summary>
        public static bool Ignore(objectScript self, Collision c)
        {
            try
            {
                if (!On || !self || c == null || !c.gameObject) return false;
                if (c.gameObject.CompareTag("HideWall")) return false;
                var other = c.gameObject.GetComponentInParent<objectScript>();
                if (!other || other == self) return false;
                var ai = G.M ? G.M.autoInventar_ : null;
                if (ai && ai.autoBuildEnabled) return false;
                return true;
            }
            catch { return false; }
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
        static bool Prefix(objectScript __instance, Collision collision) => !FreePlace.Ignore(__instance, collision);
    }

    [HarmonyPatch(typeof(objectScript), "OnCollisionExit")]
    static class P_FreePlaceExit
    {
        static bool Prefix(objectScript __instance, Collision collision) => !FreePlace.Ignore(__instance, collision);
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
            }
            catch (Exception e) { Plugin.Err("FreePlace.Freeze", e); }
        }
    }
}
