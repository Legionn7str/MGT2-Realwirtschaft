using System;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    // ======================================================================= Zeit
    [HarmonyPatch(typeof(mainScript), "WochenUpdates")]
    static class P_Weekly
    {
        static void Postfix()
        {
            if (!G.Ready || G.M.multiplayer) return;
            try { State.Ensure(); Sim.Weekly(); } catch (Exception e) { Plugin.Err("Weekly", e); }
        }
    }

    [HarmonyPatch(typeof(mainScript), "MonatlicheUpdates")]
    static class P_Monthly
    {
        static void Prefix()
        {
            if (!G.Ready || G.M.multiplayer) return;
            try { State.Ensure(); Sim.MonthPre(); } catch (Exception e) { Plugin.Err("MonthPre", e); }
        }
        static void Postfix()
        {
            if (!G.Ready || G.M.multiplayer) return;
            try { Sim.MonthPost(); } catch (Exception e) { Plugin.Err("MonthPost", e); }
        }
    }

    // ======================================================================= Speichern
    [HarmonyPatch(typeof(savegameScript), "Save")]
    static class P_Save
    {
        static void Postfix(int i) { State.Save(i); }
    }

    [HarmonyPatch(typeof(savegameScript), "Load")]
    static class P_Load
    {
        static void Postfix(int i)
        {
            G.TryFind();
            Feat.CancelPending();
            State.Load(i);
        }
    }

    [HarmonyPatch(typeof(mainScript), "InitNewGame")]
    static class P_NewGame
    {
        static void Postfix()
        {
            G.TryFind();
            if (G.Ready && !G.M.multiplayer) State.NewGame(true);
            Feat.CancelPending();
            try { UI.Windows.Features.Close(); } catch { }
        }
    }

    // ======================================================================= Tochterfirmen / NPC-Spiele
    [HarmonyPatch(typeof(publisherScript), "CreateNewGame2")]
    static class P_CreateNewGame
    {
        static bool Prefix(publisherScript __instance, bool forceContractGame, ref gameScript __result)
        {
            if (!State.Active) return true;
            try { return Subsidiaries.InterceptCreate(__instance, forceContractGame, ref __result); }
            catch (Exception e) { Plugin.Err("CreateNewGame2", e); return true; }
        }
        static void Postfix(publisherScript __instance, gameScript __result)
        {
            if (!State.Active || !__result) return;
            try { Ceos.OnNpcGameCreated(__instance, __result); } catch (Exception e) { Plugin.Err("NpcGameCreated", e); }
        }
    }

    [HarmonyPatch(typeof(publisherScript), "SetAsTochterfirma")]
    static class P_SetSub
    {
        static void Postfix(publisherScript __instance)
        {
            if (!State.Active) return;
            try { Market.OnOwnerChanged(__instance); } catch (Exception e) { Plugin.Err("SetAsTochterfirma", e); }
        }
    }

    [HarmonyPatch(typeof(publisherScript), "RemoveTochterfirma")]
    static class P_RemoveSub
    {
        static void Postfix(publisherScript __instance)
        {
            if (!State.Active) return;
            try { Market.OnOwnerChanged(__instance); } catch (Exception e) { Plugin.Err("RemoveTochterfirma", e); }
        }
    }

    [HarmonyPatch(typeof(Menu_W_FirmaKaufen), "BUTTON_Yes")]
    static class P_BuyCompany
    {
        static bool Prefix(Menu_W_FirmaKaufen __instance)
        {
            if (!State.Active || !Cfg.StockMarket.Value) return true;
            try
            {
                var pS = Traverse.Create(__instance).Field("pS_").GetValue<publisherScript>();
                if (pS && Market.Get(pS.myID) is Company c && c.Listed && !c.Delisted)
                {
                    // Börsennotierte Firmen werden über ein Übernahmeangebot gekauft.
                    __instance.gameObject.SetActive(false);
                    UI.Windows.Company.Show(pS.myID);
                    return false;
                }
            }
            catch (Exception e) { Plugin.Err("BuyCompany", e); }
            return true;
        }
    }

    // ======================================================================= Katalog
    [HarmonyPatch(typeof(gameScript), "SellGame")]
    static class P_SellGame
    {
        static void Prefix() { Catalog.InSellGame = true; }
        static void Finalizer() { Catalog.InSellGame = false; }
    }

    [HarmonyPatch(typeof(gameScript), "RemoveFromMarket")]
    static class P_RemoveFromMarket
    {
        static void Prefix(gameScript __instance)
        {
            if (!State.Active) return;
            try { Catalog.OnRemoveFromMarket(__instance); } catch (Exception e) { Plugin.Err("RemoveFromMarket", e); }
        }
    }

    // ======================================================================= Gamepass
    [HarmonyPatch(typeof(gameScript), "CanBeInGamePass")]
    static class P_CanBeInGamePass
    {
        static void Postfix(gameScript __instance, ref bool __result)
        {
            if (__result || !State.Active) return;
            try { if (PassDeals.HasActiveDeal(__instance.myID)) __result = true; } catch { }
        }
    }

    [HarmonyPatch(typeof(gamepassScript), "VerteileAbosAufServer")]
    static class P_PassSubs
    {
        static void Prefix()
        {
            if (!State.Active) return;
            try { PassDeals.WeeklySubscriberEffect(); } catch (Exception e) { Plugin.Err("PassSubs", e); }
        }
    }

    // ======================================================================= Personal
    [HarmonyPatch(typeof(characterScript), "CalcGehalt")]
    static class P_CalcGehalt
    {
        static void Postfix(characterScript __instance, ref int __result)
        {
            if (__result <= 0 || !G.Ready || G.M.multiplayer) return;
            try { if (__instance.perks != null && __instance.perks.Length > 0 && __instance.perks[0]) return; } catch { }
            bool done = false;
            if (Cfg.MarketWages.Value)
            {
                // Marktgehalt nach Beruf und Jahr statt Summe der Fähigkeiten × 10 (seit 1.12.7)
                try { __result = Econ.MarketSalary(__instance.beruf, __instance.perks, __instance.legend, __instance.myName, G.YearF); done = true; }
                catch (Exception e) { Plugin.Err("MarketSalary", e); }
            }
            if (!done) __result = Mathf.Max(300, Mathf.RoundToInt((float)(__result * Econ.WageIndex())));
            try { __result = Staff.ApplyCap(__result, __instance.legend, __instance.perks); } catch { }
        }
    }

    [HarmonyPatch(typeof(charArbeitsmarkt), "GetGehalt")]
    static class P_MarketGehalt
    {
        static void Postfix(charArbeitsmarkt __instance, ref int __result)
        {
            if (__result <= 0 || !G.Ready || G.M.multiplayer) return;
            if (Cfg.MarketWages.Value)
            {
                try
                {
                    int v = Econ.MarketSalary(__instance.beruf, __instance.perks, __instance.legend, __instance.myName, G.YearF);
                    if (G.M.settings_sandbox && G.M.sandbox_mitarbeiterGehalt > 0f) v = G.M.sandbox_mitarbeiterGehalt > 99f ? 0 : Mathf.RoundToInt(v * G.M.sandbox_mitarbeiterGehalt);
                    __result = Math.Max(1, Staff.ApplyCap(v, __instance.legend, __instance.perks));
                    return;
                }
                catch (Exception e) { Plugin.Err("MarketSalary", e); }
            }
            __result = Mathf.Max(300, Mathf.RoundToInt((float)(__result * Econ.WageIndex())));
            try { __result = Staff.ApplyCap(__result, __instance.legend, __instance.perks); } catch { }
        }
    }

    [HarmonyPatch(typeof(characterScript), "GetGehalt")]
    static class P_GetGehalt
    {
        static void Postfix(characterScript __instance, ref int __result)
        {
            if (__result <= 0 || !State.Active) return;
            if (Cfg.Personnel.Value) { try { __result = Staff.ModifySalary(__instance, __result); } catch { } }
            try { __result = Staff.ApplyCap(__result, __instance.legend, __instance.perks); } catch { }
        }
    }

    [HarmonyPatch(typeof(characterScript), "GetWorkSpeed")]
    static class P_WorkSpeed
    {
        static void Postfix(ref float __result)
        {
            if (!State.Active) return;
            if (Cfg.Personnel.Value) __result *= Staff.WorkFactor;
            __result *= Workforce.SpeedFactor;
        }
    }

    // ======================================================================= Bilanzanzeige
    /// <summary>
    /// Die Finanzfenster des Spiels zeigen feste Zeilen. Mod-Buchungen (Indizes 40-49 / 90-99) werden für die Anzeige
    /// in die passende Spielzeile einsortiert (siehe <see cref="FinDetail"/>) und danach zurückgelegt.
    /// </summary>
    static class FinanceFold
    {
        static long[][] _saved;
        public static void Fold()
        {
            if (!G.Ready || !State.Active) return;
            var arrays = new[] { G.M.finanzenMonat, G.M.finanzenMonatLast, G.M.finanzenJahr, G.M.finanzenJahrLast };
            _saved = new long[arrays.Length][];
            for (int a = 0; a < arrays.Length; a++)
            {
                var arr = arrays[a];
                if (arr == null || arr.Length < 100) continue;
                _saved[a] = (long[])arr.Clone();
                try { FinDetail.FoldInto(arr, a); }
                catch (Exception e) { Plugin.Err("FinanceFold", e); Array.Copy(_saved[a], arr, arr.Length); }
            }
        }
        public static void Restore()
        {
            if (_saved == null || !G.Ready) return;
            var arrays = new[] { G.M.finanzenMonat, G.M.finanzenMonatLast, G.M.finanzenJahr, G.M.finanzenJahrLast };
            for (int a = 0; a < arrays.Length; a++)
                if (_saved[a] != null && arrays[a] != null) Array.Copy(_saved[a], arrays[a], Math.Min(_saved[a].Length, arrays[a].Length));
            _saved = null;
        }
    }

    [HarmonyPatch(typeof(Menu_Stats_FinanzJahr), "SetData")]
    static class P_FinJahr
    {
        static void Prefix() { FinanceFold.Fold(); }
        static void Finalizer(Menu_Stats_FinanzJahr __instance)
        {
            FinanceFold.Restore();
            try { if (State.Active) UI.FinancePanel.Attach(__instance, __instance.uiObjects, UI.FinancePanel.Mode.Year); } catch (Exception e) { Plugin.Err("FinancePanel", e); }
        }
    }

    [HarmonyPatch(typeof(Menu_Stats_FinanzMonat), "SetData")]
    static class P_FinMonat
    {
        static void Prefix() { FinanceFold.Fold(); }
        static void Finalizer(Menu_Stats_FinanzMonat __instance)
        {
            FinanceFold.Restore();
            try { if (State.Active) UI.FinancePanel.Attach(__instance, __instance.uiObjects, UI.FinancePanel.Mode.Month); } catch (Exception e) { Plugin.Err("FinancePanel", e); }
        }
    }

    [HarmonyPatch(typeof(Menu_Jahresabschluss), "SetData")]
    static class P_Jahresabschluss
    {
        static void Prefix() { FinanceFold.Fold(); }
        static void Finalizer(Menu_Jahresabschluss __instance)
        {
            FinanceFold.Restore();
            try { if (State.Active) UI.FinancePanel.Attach(__instance, __instance.uiObjects, UI.FinancePanel.Mode.Closing); } catch (Exception e) { Plugin.Err("FinancePanel", e); }
        }
    }

    /// <summary>Unterposten rollen im selben Moment wie die Spielbilanz.</summary>
    [HarmonyPatch(typeof(mainScript), "ResetMonatsbilanz")]
    static class P_ResetMonth
    {
        static void Prefix() { try { if (State.Active) FinDetail.RollMonth(); } catch (Exception e) { Plugin.Err("RollMonth", e); } }
    }

    [HarmonyPatch(typeof(mainScript), "ResetJahresbilanz")]
    static class P_ResetYear
    {
        static void Prefix()
        {
            try { if (State.Active) Reports.SnapshotYear(); } catch (Exception e) { Plugin.Err("YearArchive", e); }
            try { if (State.Active) FinDetail.RollYear(); } catch (Exception e) { Plugin.Err("RollYear", e); }
        }
    }

    // ======================================================================= UI
    [HarmonyPatch(typeof(GUI_MainButtons), "CloseAllDropdowns")]
    static class P_CloseDropdowns
    {
        static void Postfix() { try { UI.MainBar.CloseDropdowns(); } catch { } }
    }
}
