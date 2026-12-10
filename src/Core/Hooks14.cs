using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft
{
    // ======================================================================= Eigene Chips in der Konsolenentwicklung (seit 1.17.1)

    [HarmonyPatch(typeof(Menu_Dev_KonsoleComponent), "Init", new[] { typeof(int), typeof(int) })]
    static class P_OwnChipList
    {
        static void Postfix(Menu_Dev_KonsoleComponent __instance) { try { ConsoleChips.Inject(__instance); } catch (Exception e) { Plugin.Err("OwnChip.List", e); } }
    }

    [HarmonyPatch(typeof(Item_DevKonsole_Componente), "SetData")]
    static class P_OwnChipItem
    {
        static void Prefix(Item_DevKonsole_Componente __instance, out Color __state)
        {
            __state = Color.white;
            try { var img = __instance.GetComponent<Image>(); if (img) __state = img.color; } catch { }
        }
        static void Postfix(Item_DevKonsole_Componente __instance, Color __state) { try { ConsoleChips.Decorate(__instance, __state); } catch (Exception e) { Plugin.Err("OwnChip.Item", e); } }
    }

    [HarmonyPatch(typeof(Item_DevKonsole_Componente), "BUTTON_Click")]
    static class P_OwnChipClick
    {
        static bool Prefix(Item_DevKonsole_Componente __instance)
        {
            var tag = __instance ? __instance.GetComponent<OwnChipTag>() : null;
            if (!tag) return true;
            try
            {
                G.Sound(3);
                ConsoleChips.Pick(tag);
                G.Gui.uiObjects[319].GetComponent<Menu_Dev_KonsoleComponent>().BUTTON_Close();
            }
            catch (Exception e) { Plugin.Err("OwnChip.Click", e); }
            return false;
        }
    }

    [HarmonyPatch(typeof(Menu_Dev_Konsole), "GetPerformance")]
    static class P_OwnChipPerf
    {
        static void Postfix(Menu_Dev_Konsole __instance, ref int __result) { try { __result = ConsoleChips.AdjustPerformance(__instance, __result); } catch { } }
    }

    [HarmonyPatch(typeof(Menu_Dev_Konsole), "GetDevCosts")]
    static class P_OwnChipCosts
    {
        static void Postfix(Menu_Dev_Konsole __instance, ref int __result) { try { __result = ConsoleChips.AdjustDevCosts(__instance, __result); } catch { } }
    }

    [HarmonyPatch(typeof(Menu_Dev_Konsole), "SetComponent")]
    static class P_OwnChipSetComp
    {
        static void Postfix(int typ_) { try { ConsoleChips.OnSetComponent(typ_); } catch { } }
    }

    [HarmonyPatch(typeof(Menu_Dev_Konsole), "Init", new[] { typeof(roomScript), typeof(int) })]
    static class P_OwnChipMenuInit
    {
        static void Prefix() => ConsoleChips.ClearPending();
    }

    [HarmonyPatch(typeof(Menu_Dev_Konsole), "InitPro", new[] { typeof(roomScript), typeof(platformScript) })]
    static class P_OwnChipMenuInitPro
    {
        static void Prefix() => ConsoleChips.ClearPending();
    }

    [HarmonyPatch(typeof(Menu_Dev_Konsole), "BUTTON_Start")]
    static class P_OwnChipStart
    {
        static void Prefix() => ConsoleChips.BeginStart();
        static Exception Finalizer(Exception __exception) { ConsoleChips.EndStart(); return __exception; }
    }

    [HarmonyPatch(typeof(platforms), "CreatePlatform")]
    static class P_OwnChipCreated
    {
        static void Postfix(platformScript __result) => ConsoleChips.Created(__result);
    }

    /// <summary>Leistungsvorsprung eigener Chips: <c>GetSellsCurve</c> wird nur aus <c>SellPlayer</c> aufgerufen.</summary>
    [HarmonyPatch(typeof(platformScript), "SellPlayer")]
    static class P_OwnChipSell
    {
        static void Prefix(platformScript __instance) => ConsoleChips.BeginSell(__instance);
        static Exception Finalizer(Exception __exception) { ConsoleChips.EndSell(); return __exception; }
    }

    [HarmonyPatch(typeof(platforms), "GetSellsCurve")]
    static class P_OwnChipSellsCurve
    {
        static void Postfix(ref float __result) { try { __result = ConsoleChips.AdjustSellsCurve(__result); } catch { } }
    }
}
