using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft
{
    /// <summary>Markiert einen Eintrag der Komponentenliste als eigenen Chip.</summary>
    public class OwnChipTag : MonoBehaviour
    {
        public int Design = -1, HwTyp = -1;
    }

    /// <summary>
    /// Eigene Chips direkt in der Konsolenentwicklung (seit 1.17.1): Fertige Chips der Halbleitersparte erscheinen in der
    /// Komponentenliste (CPU, Grafik, Sound; ein SoC belegt CPU und Grafik). Technisch sitzt im Platz die beste erforschte
    /// Komponente als Träger (sie bestimmt die Technikstufe), Leistung und Kosten kommen vom eigenen Chip:
    /// <list type="bullet">
    /// <item>Komponentenwertung = beste Komponente am Markt × Leistung des Chips gegenüber der Marktspitze.</item>
    /// <item>Einbaukosten 25 % der Trägerkomponente – den Chip hast du schon entwickelt.</item>
    /// <item>Leistungsvorsprung: Vor dem Start eingebaute Chips steigern die Konsolenverkäufe (CPU 35 %, Grafik 45 %,
    /// Sound 10 %, SoC 80 % Gewicht; je 10 % Vorsprung vor der Marktspitze zum Start +5 % × Gewicht, höchstens +40 %).</item>
    /// </list>
    /// </summary>
    public static class ConsoleChips
    {
        static ChipState C => State.S.X.Chip;
        public static bool On { get { try { return Chips.Founded; } catch { return false; } } }

        /// <summary>Gewählte eigene Chips im offenen Entwicklungsmenü: Komponententyp (0 CPU, 1 Grafik, 4 Sound) → Chip-Id.</summary>
        public static readonly Dictionary<int, int> Pending = new Dictionary<int, int>();
        static bool _settingOwn;
        public static bool SettingOwn => _settingOwn;

        static hardware HW => G.Main ? G.Main.GetComponent<hardware>() : null;

        public static IEnumerable<int> HwTypes(int chipType) => chipType == 3 ? new[] { 0, 1 } : chipType == 0 ? new[] { 0 } : chipType == 1 ? new[] { 1 } : chipType == 2 ? new[] { 4 } : new int[0];
        static double Weight(int chipType) => chipType == 0 ? 0.35 : chipType == 1 ? 0.45 : chipType == 2 ? 0.10 : 0.80;

        public static ChipDesign Design(int id) { try { return C.Designs.FirstOrDefault(d => d.Id == id); } catch { return null; } }

        /// <summary>Fertige eigene Chips für diesen Komponententyp.</summary>
        public static List<ChipDesign> ChipsFor(int hwTyp)
        {
            if (!On) return new List<ChipDesign>();
            return C.Designs.Where(d => d.Status == 2 && HwTypes(d.Type).Contains(hwTyp)).OrderByDescending(d => d.Score).ToList();
        }

        static bool Fits(hardware h, int i, int platTyp) =>
            !((platTyp != 1 || h.hardware_ONLYHANDHELD[i]) && (platTyp != 2 || h.hardware_ONLYSTATIONARY[i]));

        /// <summary>Beste Komponente dieses Typs am Markt (Bezug für „100 % der Marktspitze“).</summary>
        public static int RefPerf(int hwTyp, int platTyp)
        {
            var h = HW; if (!h) return 0;
            int best = 0;
            for (int i = 0; i < h.hardware_TYP.Length; i++)
                if (h.hardware_TYP[i] == hwTyp && h.hardware_UNLOCK[i] && Fits(h, i, platTyp)) best = Math.Max(best, h.GetPerformance(i));
            return best;
        }

        /// <summary>Trägerkomponente: die leistungsstärkste erforschte Komponente dieses Typs (−1 = keine).</summary>
        public static int Carrier(int hwTyp, int platTyp)
        {
            var h = HW; if (!h) return -1;
            int best = -1;
            for (int i = 0; i < h.hardware_TYP.Length; i++)
            {
                if (h.hardware_TYP[i] != hwTyp || !h.hardware_UNLOCK[i] || !(h.hardware_RES_POINTS_LEFT[i] <= 0f) || !Fits(h, i, platTyp)) continue;
                if (best < 0 || h.GetPerformance(i) > h.GetPerformance(best)) best = i;
            }
            return best;
        }

        public static double Rel(ChipDesign d) { try { return G.Clamp(ChipTech.Rel(d, G.YearF), 0.3, 2.5); } catch { return 1; } }
        /// <summary>Stromsparende Chips laufen im Handheld schneller, weil Akku und Kühlung weniger bremsen (seit 1.19).</summary>
        public static double PlatFactor(ChipDesign d, int platTyp) => platTyp == 2 && d.Focus == 2 ? 1.1 : 1;
        public static int OwnPerf(ChipDesign d, int hwTyp, int platTyp) => (int)Math.Round(Math.Max(1, RefPerf(hwTyp, platTyp)) * Rel(d) * PlatFactor(d, platTyp));
        public static int FitCost(int carrier) { var h = HW; return h && carrier >= 0 ? (int)Math.Round(h.GetDevCosts(carrier) * 0.25) : 0; }

        static int CompOf(Menu_Dev_Konsole m, int hwTyp) => hwTyp == 0 ? m.component_cpu : hwTyp == 1 ? m.component_gfx : hwTyp == 4 ? m.component_sfx : -1;

        // ------------------------------------------------------------------ Menü „Konsole entwickeln“
        public static void ClearPending() { Pending.Clear(); }

        /// <summary>Postfix <c>GetPerformance</c>: Leistung des eigenen Chips statt der Trägerkomponente.</summary>
        public static int AdjustPerformance(Menu_Dev_Konsole m, int v)
        {
            if (Pending.Count == 0 || !m) return v;
            var h = HW; if (!h) return v;
            foreach (var kv in Pending)
            {
                int comp = CompOf(m, kv.Key); var d = Design(kv.Value);
                if (comp < 0 || d == null) continue;
                v += OwnPerf(d, kv.Key, m.platformTyp) - h.GetPerformance(comp);
            }
            return v;
        }

        /// <summary>Postfix <c>GetDevCosts</c>: statt der Lizenz der Trägerkomponente nur 25 % Einbaukosten.</summary>
        public static int AdjustDevCosts(Menu_Dev_Konsole m, int v)
        {
            if (Pending.Count == 0 || !m) return v;
            var h = HW; if (!h) return v;
            foreach (var kv in Pending)
            {
                int comp = CompOf(m, kv.Key);
                if (comp >= 0) v -= h.GetDevCosts(comp) - FitCost(comp);
            }
            return Math.Max(0, v);
        }

        /// <summary>Postfix <c>SetComponent</c>: Wer eine gekaufte Komponente wählt, gibt den eigenen Chip dieses Platzes ab.</summary>
        public static void OnSetComponent(int hwTyp)
        {
            if (_settingOwn || !Pending.TryGetValue(hwTyp, out int id)) return;
            var d = Design(id);
            foreach (int t in d != null ? HwTypes(d.Type) : new[] { hwTyp }) Pending.Remove(t);
        }

        public static void Pick(OwnChipTag tag)
        {
            var gui = G.Gui; if (!gui) return;
            var m = gui.uiObjects[318].GetComponent<Menu_Dev_Konsole>();
            var d = Design(tag.Design);
            if (!m || d == null) return;
            // Ein SoC verdrängt eigene CPU/Grafik-Chips, ein CPU- oder Grafikchip einen SoC
            foreach (var kv in Pending.ToList()) { var o = Design(kv.Value); if (o != null && (o.Type == 3) != (d.Type == 3) && HwTypes(o.Type).Intersect(HwTypes(d.Type)).Any()) foreach (int t in HwTypes(o.Type)) Pending.Remove(t); }
            foreach (int t in HwTypes(d.Type))
            {
                int carrier = Carrier(t, m.platformTyp);
                if (carrier < 0) continue;
                Pending[t] = d.Id;
                _settingOwn = true;
                try { m.SetComponent(t, carrier); } finally { _settingOwn = false; }
            }
        }

        // ------------------------------------------------------------------ Komponentenliste
        public static void Inject(Menu_Dev_KonsoleComponent menu)
        {
            if (!On || !menu || menu.uiPrefabs == null || menu.uiPrefabs.Length == 0) return;
            int t = menu.typ;
            if (t != 0 && t != 1 && t != 4) return;
            var list = ChipsFor(t);
            if (list.Count == 0) return;
            string search = "";
            try { search = menu.uiObjects[4].GetComponent<InputField>().text.ToLower(); } catch { }
            int carrier = Carrier(t, menu.platformTyp);
            var parent = menu.uiObjects[0].transform;
            int idx = 0;
            foreach (var d in list)
            {
                if (search.Length > 0 && !d.Name.ToLower().Contains(search)) continue;
                if (carrier < 0) continue;
                var go = UnityEngine.Object.Instantiate(menu.uiPrefabs[0], Vector3.zero, Quaternion.identity, parent);
                var item = go.GetComponent<Item_DevKonsole_Componente>();
                item.myID = carrier;
                item.mS_ = G.M; item.tS_ = G.Txt; item.sfx_ = G.Sfx; item.guiMain_ = G.Gui; item.hardware_ = HW;
                var tag = go.AddComponent<OwnChipTag>();
                tag.Design = d.Id; tag.HwTyp = t;
                go.name = "RW_OwnChip_" + d.Id;
                go.transform.SetSiblingIndex(idx++);
            }
        }

        /// <summary>Postfix <c>Item_DevKonsole_Componente.SetData</c>.</summary>
        public static void Decorate(Item_DevKonsole_Componente it, Color baseColor)
        {
            if (!it) return;
            var img = it.GetComponent<Image>();
            var m = G.Gui ? G.Gui.uiObjects[318].GetComponent<Menu_Dev_Konsole>() : null;
            var tag = it.GetComponent<OwnChipTag>();
            if (!tag)
            {
                // Gekaufte Komponente, die nur als Träger eines eigenen Chips dient, nicht als gewählt markieren
                var h = it.hardware_;
                if (m && h && img && it.myID >= 0 && Pending.ContainsKey(h.hardware_TYP[it.myID]) && CompOf(m, h.hardware_TYP[it.myID]) == it.myID) img.color = baseColor;
                return;
            }
            var d = Design(tag.Design);
            if (d == null) return;
            int plat = m ? m.platformTyp : 1;
            int perf = OwnPerf(d, tag.HwTyp, plat);
            double rel = Rel(d);
            try
            {
                it.uiObjects[0].GetComponent<Text>().text = "<color=#1a7f37>" + d.Name + "</color>" + Loc.T(" (eigener Chip)", " (own chip)");
                it.uiObjects[2].GetComponent<Text>().text = G.MoneyShort(FitCost(it.myID));
                it.uiObjects[4].GetComponent<Text>().text = (G.Txt ? G.Txt.GetText(1604) : Loc.T("Komponentenwertung", "Component rating")) + ": <color=blue>" + perf + "</color>  " + Loc.T($"({G.Pct(rel, 0)} der Marktspitze)", $"({G.Pct(rel, 0)} of the market leader)");
                if (it.tooltip_)
                    it.tooltip_.c = Loc.T($"<b>{d.Name}</b> – eigener {ChipTech.TypeShort(d.Type)}-Chip aus deiner Halbleitersparte, {G.Pct(rel, 0)} der Marktspitze.\n\nIm Platz sitzt technisch „{it.hardware_.GetName(it.myID)}“ (Technikstufe), Leistung und Kosten kommen von deinem Chip: Einbau {G.MoneyShort(FitCost(it.myID))} statt {G.MoneyShort(it.hardware_.GetDevCosts(it.myID))}.\n\nVor dem Start eingebaut, steigert ein Leistungsvorsprung die Konsolenverkäufe. Gefertigt wird der Chip mit jeder verkauften Konsole; das senkt die Stückkosten.",
                                          $"<b>{d.Name}</b> – your own {ChipTech.TypeShort(d.Type)} chip from your semiconductor division, {G.Pct(rel, 0)} of the market leader.\n\nTechnically the slot holds \"{it.hardware_.GetName(it.myID)}\" (tech level); performance and cost come from your chip: fitting {G.MoneyShort(FitCost(it.myID))} instead of {G.MoneyShort(it.hardware_.GetDevCosts(it.myID))}.\n\nFitted before launch, a performance lead boosts console sales. The chip is made with every console sold, lowering unit costs.");
            }
            catch (Exception e) { Plugin.Err("ConsoleChips.Decorate", e); }
            if (img) img.color = Pending.TryGetValue(tag.HwTyp, out int sel) && sel == d.Id && G.Gui ? G.Gui.colors[7] : baseColor;
        }

        // ------------------------------------------------------------------ Entwicklungsstart
        static bool _starting; static platformScript _created;
        public static void BeginStart() { _starting = true; _created = null; }
        public static void Created(platformScript p) { if (_starting) _created = p; }
        public static void EndStart()
        {
            try
            {
                if (_created && _created.ownerID == G.PlayerId && Pending.Count > 0)
                {
                    foreach (int id in Pending.Values.Distinct().ToList())
                    {
                        var d = Design(id); if (d == null) continue;
                        int delta = 0;
                        var h = HW;
                        foreach (int t in HwTypes(d.Type))
                        {
                            int comp = t == 0 ? _created.component_cpu : t == 1 ? _created.component_gfx : _created.component_sfx;
                            if (h && comp >= 0) delta += OwnPerf(d, t, _created.typ) - h.GetPerformance(comp);
                        }
                        string err = Chips.AssignOwnConsole(_created, d, delta);
                        if (err != null) Plugin.Log.LogWarning("Eigener Chip „" + d.Name + "“: " + err);
                    }
                    Pending.Clear();
                }
            }
            catch (Exception e) { Plugin.Err("ConsoleChips.EndStart", e); }
            finally { _starting = false; _created = null; }
        }

        // ------------------------------------------------------------------ Verkäufe
        [ThreadStatic] static platformScript _selling;
        public static void BeginSell(platformScript p) { _selling = p; }
        public static void EndSell() { _selling = null; }

        static readonly Dictionary<int, double> _factor = new Dictionary<int, double>();
        static int _factorWeek = int.MinValue;

        /// <summary>Postfix <c>platforms.GetSellsCurve</c> (nur aus <c>platformScript.SellPlayer</c> aufgerufen).</summary>
        public static float AdjustSellsCurve(float v) { var p = _selling; return p ? (float)(v * SalesFactor(p)) : v; }

        public static double SalesFactor(platformScript p)
        {
            try
            {
                if (!On || !p || p.ownerID != G.PlayerId) return 1;
                if (_factorWeek != G.Now) { _factor.Clear(); _factorWeek = G.Now; }
                if (_factor.TryGetValue(p.myID, out double f)) return f;
                double launch = p.isUnlocked ? p.date_year + (Math.Max(1, p.date_month) - 1) / 12.0 : G.YearF;
                double sum = 0;
                foreach (var oc in C.OwnConsoles.Where(o => o.PlatformId == p.myID && o.BeforeLaunch))
                {
                    var d = Design(oc.DesignId); if (d == null) continue;
                    double rel = ChipTech.Rel(d, launch) * PlatFactor(d, p.typ);
                    sum += Weight(d.Type) * G.Clamp(rel - 1, -0.5, 1.0) * 0.5;
                }
                f = G.Clamp(1 + sum, 0.8, 1.4);
                _factor[p.myID] = f;
                return f;
            }
            catch { return 1; }
        }
    }
}
