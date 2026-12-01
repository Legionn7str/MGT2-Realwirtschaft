using System;
using System.Linq;
using HarmonyLib;
using Realwirtschaft.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft
{
    // ======================================================================= Erweiterte Bank (seit 1.11)

    /// <summary>Kontokorrent-Zins nach Leitzins und Rating statt pauschal.</summary>
    [HarmonyPatch(typeof(mainScript), "GetKreditZinsen")]
    static class P_BankRate
    {
        static void Postfix(mainScript __instance, ref int __result)
        {
            try
            {
                if (!Bank.On || __instance.kredit <= 0) return;
                __result = (int)Math.Round(__instance.kredit * Bank.OverdraftRate() / 12.0);
            }
            catch (Exception e) { Plugin.Err("Bank.Rate", e); }
        }
    }

    /// <summary>Bankenkrise: Zinsen ×1,5 statt ×3 (der Zins folgt ohnehin dem Leitzins).</summary>
    [HarmonyPatch(typeof(mainScript), "PayBankZinsen")]
    static class P_BankPay
    {
        static bool Prefix(mainScript __instance)
        {
            try
            {
                if (!Bank.On) return true;
                long z = __instance.GetKreditZinsen();
                if (__instance.globalEvent == 4) z = (long)Math.Round(z * 1.5);
                __instance.Pay(z, 20);
                return false;
            }
            catch (Exception e) { Plugin.Err("Bank.Pay", e); return true; }
        }
    }

    // Kein Patch auf mainScript.GetKreditlimit (seit 1.12.5): Die Funktion gibt eine 64-Bit-Zahl zurück, und HarmonyX/MonoMod
    // behandelt das unter Mono/Proton fälschlich als Rückgabe über einen Zeiger („ThiscallStructRetPtr“). Ein Postfix lieferte
    // so Datenmüll (1,26 Mrd. $ statt des Rahmens), ein Prefix brachte das Spiel zum Absturz. Der Rahmen der Mod gilt deshalb
    // über die Aufrufer: Kaufprüfung (NotEnoughMoney), Bank des Spiels (Init/Aufnehmen) und das Bankfenster der Mod.
    // Nicht wieder einbauen – auch keine anderen Patches auf Methoden mit long-/ulong-/struct-Rückgabe.

    /// <summary>Kaufprüfung des Spiels (Geld + Kreditrahmen) mit dem Rahmen der Mod (seit 1.12.4).</summary>
    [HarmonyPatch(typeof(mainScript), "NotEnoughMoney")]
    static class P_BankNotEnough
    {
        static bool Prefix(mainScript __instance, long wantToPay, ref bool __result)
        {
            try
            {
                if (!Bank.On) return true;
                __result = __instance.money + Bank.LimitParts().Limit < wantToPay;
                return false;
            }
            catch (Exception e) { Plugin.Err("Bank.NotEnough", e); return true; }
        }
    }

    /// <summary>
    /// Bankfenster des Spiels: Aufnehmen mit dem Rahmen der Mod. Liegt der Kontokorrent schon darüber, würde das Spiel
    /// eine negative Summe buchen, also stillschweigend vom Konto tilgen – dann passiert stattdessen nichts.
    /// </summary>
    [HarmonyPatch(typeof(Menu_Bank), "BUTTON_KreditAufnehmen")]
    static class P_BankDrawOverLimit
    {
        static bool Prefix(Menu_Bank __instance, int i, sfxScript ___sfx_)
        {
            try
            {
                if (!Bank.On || !G.M) return true;
                try { if (___sfx_) ___sfx_.PlaySound(3, true); } catch { }
                long room = Math.Max(0, Bank.LimitParts().Limit - G.M.kredit);
                long a = i == 0 ? room : Math.Min(i, room);
                if (a > 0) { G.M.kredit += a; G.M.money += a; }
                __instance.Init();
                return false;
            }
            catch (Exception e) { Plugin.Err("Bank.Draw", e); return true; }
        }
    }

    /// <summary>Bankfenster des Spiels zeigt den Rahmen der Mod.</summary>
    [HarmonyPatch(typeof(Menu_Bank), "Init")]
    static class P_BankMenuLimit
    {
        static void Postfix(Menu_Bank __instance)
        {
            try
            {
                if (!Bank.On || !G.M || __instance.uiObjects == null || __instance.uiObjects.Length == 0 || !__instance.uiObjects[0]) return;
                var t = __instance.uiObjects[0].GetComponent<Text>();
                if (t) t.text = G.M.GetMoney(Bank.LimitParts().Limit, true);
                Bank.Diagnose();
            }
            catch (Exception e) { Plugin.Err("Bank.MenuLimit", e); }
        }
    }

    /// <summary>Bankfenster des Spiels: Knopf „Kredite & Konditionen“ öffnet die erweiterte Bank.</summary>
    [HarmonyPatch(typeof(Menu_Bank), "Init")]
    static class P_BankMenu
    {
        const string Name = "RW_BankMore";

        static void Postfix(Menu_Bank __instance)
        {
            try
            {
                if (!Bank.On || !__instance) return;
                var ex = __instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == Name);
                GameObject go = ex ? ex.gameObject : null;
                if (!go)
                {
                    Button orig = null; float best = 0;
                    foreach (var b in __instance.GetComponentsInChildren<Button>(true))
                    {
                        if (!b.gameObject.activeInHierarchy) continue;
                        var tx = b.GetComponentInChildren<Text>(true);
                        if (!tx || string.IsNullOrEmpty(tx.text)) continue;
                        bool cancel = false;
                        for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++) if (b.onClick.GetPersistentMethodName(i) == "BUTTON_Abbrechen") cancel = true;
                        if (!cancel) continue;
                        var r = ((RectTransform)b.transform).rect; float area = r.width * r.height;
                        if (area > best) { best = area; orig = b; }
                    }
                    if (!orig) { Plugin.Log.LogWarning("Bank: kein beschrifteter Abbrechen-Knopf im Bankfenster – Kredite über Finanzen → Bank & Kredite."); return; }
                    var o = (RectTransform)orig.transform;
                    var parent = (RectTransform)o.parent;
                    go = UnityEngine.Object.Instantiate(orig.gameObject, parent, false);
                    go.name = Name;
                    UiKit.Strip(go);
                    var lbl = go.GetComponentInChildren<Text>(true);
                    string text = Loc.T("Kredite & Konditionen", "Loans & terms");
                    if (lbl) { lbl.supportRichText = true; lbl.text = text; }
                    UiKit.Tooltip(go, Loc.T("Erweiterte Bank (Realwirtschaft): Zins nach Leitzins und Rating, Investitions-, Förder- und Überbrückungskredite.", "Extended bank (Realwirtschaft): rate by base rate and rating, investment, development and bridge loans."));
                    PlatButton.Place(o, (RectTransform)go.transform, parent, lbl, text, "Bank");
                }
                go.SetActive(true);
                var btn = go.GetComponent<Button>();
                btn.onClick = new Button.ButtonClickedEvent();
                var m = __instance;
                btn.onClick.AddListener(() =>
                {
                    G.Sound(3);
                    try { m.BUTTON_Abbrechen(); Windows.BankWin.Open(); } catch (Exception e) { Plugin.Err("Bank.Open", e); }
                });
                btn.interactable = true;
            }
            catch (Exception e) { Plugin.Err("Bank.Menu", e); }
        }
    }
}
