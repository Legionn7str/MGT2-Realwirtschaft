using System;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    // ======================================================================= Stores (seit 1.5)

    /// <summary>Digitalverkäufe eigener Spiele: Store-, Konsolen- und Mobile-Gebühren abziehen.</summary>
    [HarmonyPatch(typeof(gameScript), "SellGame")]
    static class P_SellGameStores
    {
        static void Prefix(gameScript __instance, out long[] __state)
        {
            __state = null;
            if (!State.Active || !__instance || __instance.publisherID != G.PlayerId) return;
            __state = new[] { __instance.sellsTotalOnline, __instance.umsatzInApp };
        }

        static void Postfix(gameScript __instance, long[] __state)
        {
            if (__state == null) return;
            try { Stores.OnSold(__instance, __state[0], __state[1]); } catch (Exception e) { Plugin.Err("Stores.OnSold", e); }
        }
    }

    /// <summary>Steam wird nicht als eigene Firma freigeschaltet – es ist Valves Store.</summary>
    [HarmonyPatch(typeof(publisherScript), "Unlock")]
    static class P_BlockSteamUnlock
    {
        static bool Prefix(publisherScript __instance)
        {
            if (!State.Active) return true;
            try { return !Stores.BlockUnlock(__instance); } catch { return true; }
        }
    }

    // ======================================================================= Auslagerung: Merchandising

    [HarmonyPatch(typeof(gameScript), "SellMerchandise")]
    static class P_SellMerch
    {
        static void Postfix(gameScript __instance)
        {
            if (!State.Active) return;
            try { OutServices.OnSellMerchandise(__instance); } catch (Exception e) { Plugin.Err("Merch", e); }
        }
    }

    // ======================================================================= Messen & Awards

    /// <summary>Die Mad Games Convention im Juli entfällt – die Messe ihrer Zeit kommt über den Mod.</summary>
    [HarmonyPatch(typeof(mainScript), "MadGamesConvention")]
    static class P_Convention
    {
        static bool Prefix() => !(State.Active && Fairs.On);
    }

    /// <summary>Die Mad Games Awards entfallen – im Dezember laufen die Awards ihrer Zeit (The Game Awards ab 2014).</summary>
    [HarmonyPatch(typeof(mainScript), "MadGamesAward")]
    static class P_Award
    {
        static bool Prefix(bool force) => force || !(State.Active && Awards.On);
    }

    /// <summary>NPC-Ankündigungen sammeln sich auf den Messen.</summary>
    [HarmonyPatch(typeof(publisherScript), "NewsAnkuendigung")]
    static class P_NpcAnnounce
    {
        static bool Prefix(publisherScript __instance, gameScript script_)
        {
            if (!State.Active || !script_) return true;
            try
            {
                if (Fairs.AllowNpcAnnouncement(__instance, script_)) return true;
                script_.angekuendigt = false;
                return false;
            }
            catch { return true; }
        }
    }

    /// <summary>Auf der Messe gezeigte Spiele in Entwicklung gelten als angekündigt.</summary>
    [HarmonyPatch(typeof(Menu_MesseErgebnis), "BUTTON_Abbrechen")]
    static class P_MesseResult
    {
        static readonly AccessTools.FieldRef<Menu_MesseErgebnis, Menu_MesseSelect> MenuRef = AccessTools.FieldRefAccess<Menu_MesseErgebnis, Menu_MesseSelect>("menu_");
        static void Prefix(Menu_MesseErgebnis __instance)
        {
            if (!State.Active) return;
            try { var m = MenuRef(__instance); if (m != null) Fairs.OnBoothResult(m.games); } catch (Exception e) { Plugin.Err("MesseResult", e); }
        }
    }

    /// <summary>Kampagnen der eigenen Marketingabteilung für nicht angekündigte Spiele wirken nur als Teaser.</summary>
    [HarmonyPatch(typeof(taskMarketing), "Complete")]
    static class P_MarketingTeaser
    {
        static void Prefix(taskMarketing __instance, out float __state)
        {
            __state = -1;
            if (!State.Active) return;
            try { if (__instance.typ == 0 && __instance.gS_ && Fairs.TeaserOnly(__instance.gS_)) __state = __instance.gS_.hype; } catch { }
        }

        static void Postfix(taskMarketing __instance, float __state)
        {
            if (__state < 0) return;
            try
            {
                var g = __instance.gS_;
                if (!g) return;
                float gain = g.hype - __state;
                if (gain > 0) { g.hype = __state + gain * (float)Fairs.TeaserFactor; Fairs.TeaserHint(g); }
            }
            catch { }
        }
    }

    /// <summary>„Mad Games Convention/Awards“ in Spieltexten durch die echten Namen ersetzen.</summary>
    [HarmonyPatch(typeof(textScript), "GetText")]
    static class P_TextRename
    {
        static void Postfix(ref string __result)
        {
            if (__result == null || !State.Active) return;
            try { __result = Fairs.RenameText(__result); } catch { }
        }
    }

    // ======================================================================= Insolvenzen

    /// <summary>Die Meldung „Firma geschlossen“ des Spiels unterdrücken, wenn die Schließung abgefangen wurde.</summary>
    [HarmonyPatch(typeof(GUI_Main), "CreateTopNewsRemovePublisher")]
    static class P_RemovePublisherNews
    {
        static bool Prefix(string name_)
        {
            if (Auctions.SuppressRemoveNews == null) return true;
            bool skip = name_ == Auctions.SuppressRemoveNews;
            Auctions.SuppressRemoveNews = null;
            return !skip;
        }
    }

    /// <summary>Firmen schließen nicht mehr einfach: erst Sanierung, Übernahme oder Versteigerung.</summary>
    [HarmonyPatch(typeof(publisherScript), "CloseNpcStudio")]
    static class P_CloseNpc
    {
        static bool Prefix(publisherScript __instance)
        {
            if (!State.Active) return true;
            try { return Auctions.AllowClose(__instance); } catch { return true; }
        }
    }
}
