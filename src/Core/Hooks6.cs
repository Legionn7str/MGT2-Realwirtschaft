using System;
using HarmonyLib;

namespace Realwirtschaft
{
    // ======================================================================= Sandbox-Wissen (seit 1.7.1)

    /// <summary>Ideale Designschwerpunkte immer bekannt.</summary>
    [HarmonyPatch(typeof(genres), "GetFocusKnown")]
    static class P_SbFocusKnown
    {
        static bool Prefix(ref bool __result) { if (!SandboxKnow.On) return true; __result = true; return false; }
    }

    /// <summary>Ideale Designausrichtung immer bekannt.</summary>
    [HarmonyPatch(typeof(genres), "GetAlignKnown")]
    static class P_SbAlignKnown
    {
        static bool Prefix(ref bool __result) { if (!SandboxKnow.On) return true; __result = true; return false; }
    }

    /// <summary>Themenliste: passend/unpassend wie im Sandbox-Modus des Spiels.</summary>
    [HarmonyPatch(typeof(Menu_DevGame_Theme), "FitGenre")]
    static class P_SbThemeFit
    {
        static void Prefix(out bool[] __state) { __state = null; try { __state = SandboxKnow.Force(); } catch (Exception e) { Plugin.Err("Sandbox.Theme", e); } }
        static Exception Finalizer(Exception __exception, bool[] __state) { SandboxKnow.Restore(__state); return __exception; }
    }

    /// <summary>Zielgruppe: passend/unpassend wie im Sandbox-Modus des Spiels.</summary>
    [HarmonyPatch(typeof(Menu_DevGame_Zielgruppe), "FitTargetGroup")]
    static class P_SbTargetFit
    {
        static void Prefix(out bool[] __state) { __state = null; try { __state = SandboxKnow.Force(); } catch (Exception e) { Plugin.Err("Sandbox.Target", e); } }
        static Exception Finalizer(Exception __exception, bool[] __state) { SandboxKnow.Restore(__state); return __exception; }
    }

    /// <summary>Genreliste: Kombination mit dem gewählten Haupt- bzw. Subgenre einfärben.</summary>
    [HarmonyPatch(typeof(Item_DevGame_Genre), "SetData")]
    static class P_SbGenreItem
    {
        static void Postfix(Item_DevGame_Genre __instance) { try { SandboxKnow.GenreItem(__instance); } catch (Exception e) { Plugin.Err("Sandbox.GenreItem", e); } }
    }

    [HarmonyPatch(typeof(Menu_DevGame), "SetMainGenre")]
    static class P_SbMainGenre
    {
        static void Postfix(Menu_DevGame __instance) { try { SandboxKnow.DevGame(__instance); } catch (Exception e) { Plugin.Err("Sandbox.MainGenre", e); } }
    }

    [HarmonyPatch(typeof(Menu_DevGame), "SetSubGenre")]
    static class P_SbSubGenre
    {
        static void Postfix(Menu_DevGame __instance) { try { SandboxKnow.DevGame(__instance); } catch (Exception e) { Plugin.Err("Sandbox.SubGenre", e); } }
    }

    /// <summary>Nach jeder Reglerbewegung die Idealwerte neben die Prozentanzeigen schreiben.</summary>
    [HarmonyPatch(typeof(Menu_DevGame), "UpdateGesamtArbeitsprioritaet")]
    static class P_SbDevAp
    {
        static void Postfix(Menu_DevGame __instance) { try { SandboxKnow.DevGame(__instance); } catch (Exception e) { Plugin.Err("Sandbox.DevAp", e); } }
    }

    /// <summary>Knopf „Konzept automatisch“ setzt auch die Arbeitsprioritäten ideal.</summary>
    [HarmonyPatch(typeof(Menu_DevGame), "BUTTON_AutoDesignSettings")]
    static class P_SbAuto
    {
        static void Postfix(Menu_DevGame __instance) { try { SandboxKnow.AutoAp(__instance); } catch (Exception e) { Plugin.Err("Sandbox.Auto", e); } }
    }

    /// <summary>Prioritäten während der Entwicklung ändern.</summary>
    [HarmonyPatch(typeof(Menu_Dev_ChangeDesignproritaet), "UpdateGesamtArbeitsprioritaet")]
    static class P_SbChangeAp
    {
        static void Postfix(Menu_Dev_ChangeDesignproritaet __instance)
        {
            try { if (__instance.gS_) SandboxKnow.ApLabels(__instance.uiObjects, 9, __instance.gS_.maingenre, new[] { __instance.g_GameAP_Gameplay, __instance.g_GameAP_Grafik, __instance.g_GameAP_Sound, __instance.g_GameAP_Technik }); }
            catch (Exception e) { Plugin.Err("Sandbox.ChangeAp", e); }
        }
    }

    // ======================================================================= Mitarbeiter mit Skill 100 (seit 1.7.2)

    /// <summary>Alle Einstellungswege (Arbeitsmarkt, Mitarbeitersuche, Mehrfachauswahl) kopieren die Daten über diese Funktion.</summary>
    [HarmonyPatch(typeof(mainScript), "CopyArbeitsmarktCharacterData")]
    static class P_SbHireSkill100
    {
        static void Postfix(characterScript cS_) { try { SandboxKnow.MaxSkills(cS_); } catch (Exception e) { Plugin.Err("Sandbox.Skill100", e); } }
    }

    /// <summary>Keine Lerngrenze von 50/60 für fachfremde Fähigkeiten (sonst kappt das Spiel beim nächsten Lernschritt).</summary>
    [HarmonyPatch(typeof(characterScript), "GetSkillCap")]
    static class P_SbSkillCap
    {
        static bool Prefix(ref float __result) { if (!SandboxKnow.Skill100) return true; __result = 100f; return false; }
    }

    /// <summary>Balken in der Mitarbeiteransicht zeigen die volle Obergrenze.</summary>
    [HarmonyPatch(typeof(GUI_Main), "SetBalkenEmployee")]
    static class P_SbSkillBar
    {
        static void Prefix(out bool[] __state) { __state = null; try { __state = SandboxKnow.ForceSkill(); } catch (Exception e) { Plugin.Err("Sandbox.SkillBar", e); } }
        static Exception Finalizer(Exception __exception, bool[] __state) { SandboxKnow.RestoreSkill(__state); return __exception; }
    }

    /// <summary>Add-ons und MMO-Erweiterungen.</summary>
    [HarmonyPatch(typeof(Menu_Dev_AddonDo), "UpdateGesamtArbeitsprioritaet")]
    static class P_SbAddonAp
    {
        static void Postfix(Menu_Dev_AddonDo __instance)
        {
            try { if (__instance.gS_) SandboxKnow.ApLabels(__instance.uiObjects, 38, __instance.gS_.maingenre, new[] { __instance.g_GameAP_Gameplay, __instance.g_GameAP_Grafik, __instance.g_GameAP_Sound, __instance.g_GameAP_Technik }); }
            catch (Exception e) { Plugin.Err("Sandbox.AddonAp", e); }
        }
    }
}

namespace Realwirtschaft
{
    /// <summary>
    /// Tooltips ohne „Shortcut: &lt;Taste&gt;“ (seit 1.7.3). Das Spiel hängt den Hinweis bei jedem Überfahren an den Text an;
    /// bei Tooltips mit festem Text (alle Mod-Elemente) wurde er dadurch immer länger. Die Tastenkürzel selbst funktionieren weiter.
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(tooltip), "OnPointerEnter")]
    static class P_TooltipNoShortcut
    {
        const string Mark = "<br><br><color=purple><i>";

        static void Prefix(tooltip __instance, out UnityEngine.KeyCode __state)
        {
            __state = __instance.shortcut;
            if (__instance.shortcut == UnityEngine.KeyCode.None) return;
            if (__instance.c != null) { int i = __instance.c.IndexOf(Mark, System.StringComparison.Ordinal); if (i >= 0) __instance.c = __instance.c.Substring(0, i); }
            __instance.shortcut = UnityEngine.KeyCode.None;
        }

        static void Postfix(tooltip __instance, UnityEngine.KeyCode __state) { __instance.shortcut = __state; }
    }
}
