using System;
using System.Linq;
using HarmonyLib;

namespace Realwirtschaft
{
    // ======================================================================= Cross-Gen-Fassungen (seit 1.17)

    /// <summary>Entwicklungsstart: Engine-Features dürfen eine Stufe über der schwächsten Plattform liegen, solange
    /// mindestens eine Plattform (auch Plätze 5–16) die volle Stufe erreicht.</summary>
    [HarmonyPatch(typeof(Menu_DevGame), "EngineFeatureToHighTechLevel")]
    static class P_CrossGenStart
    {
        static void Postfix(Menu_DevGame __instance, ref bool __result)
        {
            if (!__result || !CrossGen.On || !__instance || __instance.g_GamePlatform == null) return;
            try
            {
                var techs = __instance.g_GamePlatform.Where(id => id != -1).Concat(ExtraPlatforms.Pending)
                    .Select(ExtraPlatforms.P).Where(p => p).Select(p => p.tech);
                if (CrossGen.Check(CrossGen.FeatureTech(__instance.g_GameEngineFeature), techs) == null) __result = false;
            }
            catch (Exception e) { Plugin.Err("CrossGen.Start", e); }
        }
    }

    /// <summary>„Plattform ändern“: auch Plattformen eine Technikstufe unter den Engine-Features anbieten.</summary>
    [HarmonyPatch(typeof(Menu_DevGame_Platform), "GetMindestTechStufe")]
    static class P_CrossGenMinTech
    {
        static void Postfix(ref int __result)
        {
            if (CrossGen.On && __result > 1) __result = Math.Max(1, __result - CrossGen.Gap);
        }
    }

    /// <summary>„Plattform ändern“ bestätigen: Wer eine Last-Gen-Plattform neu dazunimmt, braucht eine Hauptfassung.</summary>
    [HarmonyPatch(typeof(Menu_Dev_ChangePlatform), "BUTTON_Ok")]
    static class P_CrossGenChangeOk
    {
        [HarmonyPriority(Priority.High)]
        static bool Prefix(Menu_Dev_ChangePlatform __instance)
        {
            if (!CrossGen.On || !__instance || !__instance.gS_ || __instance.g_GamePlatform == null) return true;
            try
            {
                var g = __instance.gS_;
                int t = CrossGen.FeatureTech(g);
                var old = g.gamePlatform ?? new int[0];
                bool addsLast = __instance.g_GamePlatform.Where(id => id != -1 && !old.Contains(id)).Select(ExtraPlatforms.P).Any(p => p && p.tech < t);
                if (!addsLast) return true;
                var techs = __instance.g_GamePlatform.Where(id => id != -1).Concat(ExtraPlatforms.Of(g.myID)).Select(ExtraPlatforms.P).Where(p => p).Select(p => p.tech);
                string why = CrossGen.Check(t, techs);
                if (why == null) return true;
                G.Gui.MessageBox(why, false);
                return false;
            }
            catch (Exception e) { Plugin.Err("CrossGen.ChangeOk", e); return true; }
        }
    }
}
