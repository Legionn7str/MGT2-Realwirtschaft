using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace Realwirtschaft
{
    /// <summary>Eigene Chips in eigenen Konsolen senken (oder erhöhen) die Stückkosten.</summary>
    [HarmonyPatch(typeof(platformScript), "GetAktuellProductionsCosts")]
    static class P_ConsoleChipCost
    {
        static void Postfix(platformScript __instance, ref int __result)
        {
            try { if (State.Active) __result = Chips.AdjustProductionCost(__instance, __result); } catch { }
        }
    }

    // ======================================================================= Nachfrage (Konjunktur, Deals, Jugendschutz …)
    /// <summary>
    /// SellGame startet mit dem Grundfaktor <c>float num = 0.07f</c>, der später genau einmal auf die Nachfrage
    /// gerechnet wird (<c>num2 *= num</c>). Wir multiplizieren diesen Grundfaktor mit <see cref="Macro.SellFactor"/>.
    /// </summary>
    [HarmonyPatch(typeof(gameScript), "SellGame")]
    static class P_SellGameDemand
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            bool done = false;
            var factor = AccessTools.Method(typeof(Macro), nameof(Macro.SellFactor));
            foreach (var ci in instructions)
            {
                yield return ci;
                if (!done && ci.opcode == OpCodes.Ldc_R4 && ci.operand is float f && Math.Abs(f - 0.07f) < 1e-6f)
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, factor);
                    yield return new CodeInstruction(OpCodes.Mul);
                    done = true;
                }
            }
            if (!done) Plugin.Log.LogWarning("SellGame: Grundfaktor 0.07 nicht gefunden – Konjunktur wirkt nur im Katalog.");
        }
    }

    // ======================================================================= Betriebskosten (Remote-Arbeit, COO)
    [HarmonyPatch(typeof(objectScript), "Monatskosten")]
    static class P_ObjectCosts
    {
        static void Prefix(objectScript __instance, out int __state)
        {
            __state = __instance.monatsKosten;
            try
            {
                if (State.S == null || __instance.isServer || __instance.monatsKosten <= 0) return;
                double f = Workforce.OfficeCostFactor();
                if (Math.Abs(f - 1) > 1e-3) __instance.monatsKosten = Math.Max(1, (int)Math.Round(__instance.monatsKosten * f));
            }
            catch { }
        }
        static void Postfix(objectScript __instance, int __state) { __instance.monatsKosten = __state; }
    }

    // ======================================================================= Entlassungen
    [HarmonyPatch(typeof(characterScript), "Entlassen")]
    static class P_Fire
    {
        static void Prefix(characterScript __instance, bool eventMitarbeiterMotivation)
        {
            if (!eventMitarbeiterMotivation || State.S == null) return;
            try { if (__instance.perks != null && __instance.perks.Length > 0 && __instance.perks[0]) return; Workforce.OnFired(__instance); }
            catch (Exception e) { Plugin.Err("Fire", e); }
        }
    }
}
