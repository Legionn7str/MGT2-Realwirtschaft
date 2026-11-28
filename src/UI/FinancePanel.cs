using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>
    /// Aufklappbare Aufschlüsselung in den Bilanzfenstern des Spiels (Monatsbilanz, Jahresbilanz, Jahresabschluss).
    /// Ein Klick auf „Sonstiges [+]“ öffnet neben dem Fenster eine Liste aller Unterposten. Jede Zeile der Liste lässt
    /// sich einzeln auf- und zuklappen.
    /// </summary>
    public static class FinancePanel
    {
        public enum Mode { Month, Year, Closing }

        const string MarkClosed = "  <color=#1f5fbf><b>[+]</b></color>";
        const string MarkOpen = "  <color=#1f5fbf><b>[-]</b></color>";
        const float Width = 450;

        static bool _open;
        static readonly HashSet<int> Expanded = new HashSet<int> { 9, 56 };
        static readonly Dictionary<int, Mode> _modes = new Dictionary<int, Mode>();
        static readonly List<Hotspot> _spots = new List<Hotspot>();

        public static void Attach(MonoBehaviour win, GameObject[] ui, Mode mode)
        {
            if (!win || ui == null || !G.Ready) return;
            UiKit.EnsureInit();
            if (!UiKit.Ready) return;
            var main = win.transform.Find("WindowMain") as RectTransform;
            if (!main) return;
            _modes[main.GetInstanceID()] = mode;

            string label = "";
            try { label = G.Txt.GetText(163).Trim(); } catch { }
            if (string.IsNullOrEmpty(label)) return;

            var texts = new List<Text>();
            foreach (int i in mode == Mode.Closing ? new[] { 0, 1 } : new[] { 0 })
                if (i < ui.Length && ui[i]) { var t = ui[i].GetComponent<Text>(); if (t) texts.Add(t); }

            // alte Klickflächen dieses Fensters entfernen, neue setzen
            foreach (var t in texts)
            {
                foreach (var old in t.GetComponentsInChildren<Hotspot>(true)) { _spots.Remove(old); UnityEngine.Object.Destroy(old.gameObject); }
                var lines = t.text.Split('\n');
                for (int li = 0; li < lines.Length; li++)
                {
                    if (Strip(lines[li]) != label) continue;
                    lines[li] = lines[li] + (_open ? MarkOpen : MarkClosed);
                    AddHotspot(t, li);
                }
                t.text = string.Join("\n", lines);
                t.supportRichText = true;
            }
            BuildPanel(main, mode);
        }

        static string Strip(string s) => Regex.Replace(s ?? "", "<.*?>", "").Replace("[+]", "").Replace("[-]", "").Trim();

        static void AddHotspot(Text t, int line)
        {
            var rt = UiKit.Rect("RW_Hotspot", t.transform);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.white; img.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = new Color(1, 1, 1, 0); cb.highlightedColor = new Color(0.35f, 0.6f, 1f, 0.22f);
            cb.pressedColor = new Color(0.35f, 0.6f, 1f, 0.35f); cb.selectedColor = new Color(1, 1, 1, 0);
            b.colors = cb;
            b.onClick.AddListener(() => { G.Sound(3); Toggle(); });
            UiKit.Tooltip(rt.gameObject, Loc.T("Aufschlüsselung auf- und zuklappen", "Expand or collapse the breakdown"));
            var h = rt.gameObject.AddComponent<Hotspot>();
            h.Txt = t; h.Line = line;
            _spots.Add(h);
        }

        static void Toggle()
        {
            _open = !_open;
            foreach (var h in _spots.ToList())
            {
                if (!h || !h.Txt) { _spots.Remove(h); continue; }
                var lines = h.Txt.text.Split('\n');
                if (h.Line >= lines.Length) continue;
                lines[h.Line] = lines[h.Line].Replace(MarkOpen, "").Replace(MarkClosed, "") + (_open ? MarkOpen : MarkClosed);
                h.Txt.text = string.Join("\n", lines);
                var main = h.Txt.transform.parent as RectTransform;
                if (main && _modes.TryGetValue(main.GetInstanceID(), out var m)) BuildPanel(main, m);
            }
        }

        // ------------------------------------------------------------------ Seitenfenster
        static void BuildPanel(RectTransform main, Mode mode)
        {
            var existing = main.Find("RW_FinPanel");
            if (!_open) { if (existing) existing.gameObject.SetActive(false); return; }
            RectTransform panel;
            if (existing) { panel = (RectTransform)existing; panel.gameObject.SetActive(true); UiKit.Clear(panel); }
            else
            {
                panel = UiKit.Rect("RW_FinPanel", main);
                var bg = panel.gameObject.AddComponent<Image>();
                var src = main.GetComponent<Image>();
                if (src) { bg.sprite = src.sprite; bg.type = src.type; bg.color = src.color; bg.pixelsPerUnitMultiplier = src.pixelsPerUnitMultiplier; }
                else bg.color = new Color(0.96f, 0.96f, 0.97f);
                bg.raycastTarget = true;
                var sh = main.GetComponent<Shadow>();
                if (sh) { var s2 = panel.gameObject.AddComponent<Shadow>(); s2.effectColor = sh.effectColor; s2.effectDistance = sh.effectDistance; }
                var v = panel.gameObject.AddComponent<VerticalLayoutGroup>();
                v.padding = new RectOffset(12, 12, 10, 12); v.spacing = 4;
                v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
                panel.gameObject.AddComponent<PanelPos>();
            }
            panel.anchorMin = panel.anchorMax = new Vector2(1, 1);
            panel.pivot = new Vector2(0, 1);
            panel.sizeDelta = new Vector2(Width, Math.Max(360, main.rect.height));
            panel.anchoredPosition = new Vector2(8, 0);

            int[] periods = mode == Mode.Month ? new[] { 0, 1 } : mode == Mode.Year ? new[] { 2, 3 } : new[] { 3 };
            string[] heads = mode == Mode.Month ? new[] { Loc.T("Akt. Monat", "This month"), Loc.T("Vormonat", "Last month") }
                           : mode == Mode.Year ? new[] { Loc.T("Akt. Jahr", "This year"), Loc.T("Vorjahr", "Last year") }
                           : new[] { Loc.T("Vorjahr", "Last year") };

            var top = UiKit.HBox(panel, 28, 6);
            UiKit.Label(top, "<b>" + Loc.T("Aufschlüsselung", "Breakdown") + "</b>", 17);
            UiKit.Button(top, "X", Toggle, 30, 26, Loc.T("Schließen", "Close"));
            UiKit.Label(panel, Loc.T("Klick auf eine Zeile klappt ihre Unterposten auf. Mod-Buchungen sind in die passenden Spielzeilen einsortiert.",
                                     "Click a row to show its items. Mod bookings are sorted into the matching game rows."), 12, -1, TextAnchor.UpperLeft, new Color(0.35f, 0.35f, 0.38f));
            var hr = UiKit.HBox(panel, 20, 4);
            UiKit.Label(hr, "", 12);
            foreach (var h in heads) UiKit.Label(hr, "<b>" + h + "</b>", 12, 104, TextAnchor.MiddleRight);
            UiKit.Separator(panel);

            UiKit.Scroll(panel, out var content, 2);
            var rows = new List<int> { 9, 56 };
            foreach (int p in periods) foreach (int r in FinDetail.RowsWithModParts(p)) if (!rows.Contains(r)) rows.Add(r);
            rows = rows.OrderBy(r => r == 9 ? -2 : r == 56 ? -1 : r < 50 ? Array.IndexOf(FinDetail.ExpenseRows, r) : 100 + Array.IndexOf(FinDetail.IncomeRows, r)).ToList();

            bool otherHeader = false;
            foreach (int row in rows)
            {
                if (row != 9 && row != 56 && !otherHeader)
                {
                    otherHeader = true;
                    UiKit.Space(content, -1, 6);
                    UiKit.Label(content, "<b>" + Loc.T("Mod-Anteile in anderen Zeilen", "Mod shares in other rows") + "</b>", 13, -1, TextAnchor.MiddleLeft, new Color(0.3f, 0.3f, 0.34f));
                }
                Section(content, row, periods);
            }
            if (mode != Mode.Closing && State.S != null && State.S.X.Fin.MonthLast.Count == 0 && State.S.X.Fin.Month.Count == 0)
                UiKit.Label(content, Loc.T("Hinweis: Unterposten werden ab dieser Version erfasst. Ältere Buchungen stehen als „ohne Unterposten“.",
                                           "Note: items are recorded from this version on. Older bookings appear as \"no detail\"."), 12, -1, TextAnchor.UpperLeft, new Color(0.4f, 0.4f, 0.4f));
        }

        static void Section(Transform content, int row, int[] periods)
        {
            bool income = row >= 50;
            var parts = periods.Select(p => FinDetail.Parts(row, p)).ToList();
            bool open = Expanded.Contains(row);
            string title = FinDetail.RowName(row) + (row == 9 ? Loc.T(" (Ausgaben)", " (expenses)") : row == 56 ? Loc.T(" (Einnahmen)", " (income)") : "");
            var r = UiKit.Row(content, 26, () =>
            {
                if (!Expanded.Remove(row)) Expanded.Add(row);
                // Panel liegt unter WindowMain: neu aufbauen
                var panel = content as RectTransform; while (panel && panel.name != "RW_FinPanel") panel = panel.parent as RectTransform;
                var wm = panel ? panel.parent as RectTransform : null;
                if (wm && _modes.TryGetValue(wm.GetInstanceID(), out var m)) BuildPanel(wm, m);
            });
            UiKit.Label(r, "<b>" + (open ? "[-] " : "[+] ") + title + "</b>", 13);
            for (int i = 0; i < periods.Length; i++) UiKit.Label(r, Money(parts[i].Sum(x => x.Value), income, true), 13, 104, TextAnchor.MiddleRight);
            if (!open) return;
            var names = new List<string>();
            foreach (var pl in parts) foreach (var p in pl) if (!names.Contains(p.Name)) names.Add(p.Name);
            if (names.Count == 0)
            {
                var e = UiKit.HBox(content, 20, 4); UiKit.Space(e, 18); UiKit.Label(e, Loc.T("keine Buchungen", "no bookings"), 12, -1, TextAnchor.MiddleLeft, new Color(0.45f, 0.45f, 0.45f));
                return;
            }
            foreach (var n in names)
            {
                var h = UiKit.HBox(content, 20, 4);
                UiKit.Space(h, 18);
                var first = parts.SelectMany(x => x).FirstOrDefault(x => x.Name == n);
                var col = first != null && first.Game ? new Color(0.38f, 0.38f, 0.42f) : first != null && first.Unknown ? new Color(0.5f, 0.45f, 0.3f) : UiKit.TextColor;
                UiKit.Label(h, n, 12, -1, TextAnchor.MiddleLeft, col);
                for (int i = 0; i < periods.Length; i++)
                {
                    var p = parts[i].FirstOrDefault(x => x.Name == n);
                    UiKit.Label(h, p != null ? Money(p.Value, income, false) : "<color=#999999>–</color>", 12, 104, TextAnchor.MiddleRight);
                }
            }
        }

        static string Money(double v, bool income, bool bold)
        {
            long l = (long)Math.Round(v);
            string s;
            try { s = G.M.GetMoney(l, showDollar: true); } catch { s = G.MoneyShort(l); }
            string c = l == 0 ? "#888888" : income ? "#1e7d1e" : "#a40000";
            return $"<color={c}>{(bold ? "<b>" + s + "</b>" : s)}</color>";
        }

        // ------------------------------------------------------------------ Komponenten
        /// <summary>Unsichtbare Klickfläche über einer Textzeile des Spielfensters.</summary>
        public class Hotspot : MonoBehaviour
        {
            public Text Txt; public int Line;
            RectTransform _rt;
            void LateUpdate()
            {
                if (!Txt) return;
                if (!_rt) _rt = (RectTransform)transform;
                var gen = Txt.cachedTextGenerator;
                var prt = Txt.rectTransform;
                _rt.anchorMin = _rt.anchorMax = prt.pivot;
                _rt.pivot = new Vector2(0, 1);
                if (gen != null && gen.lineCount > Line && Txt.pixelsPerUnit > 0)
                {
                    var li = gen.lines[Line];
                    float ppu = Txt.pixelsPerUnit;
                    _rt.anchoredPosition = new Vector2(prt.rect.xMin, li.topY / ppu);
                    _rt.sizeDelta = new Vector2(prt.rect.width, Math.Max(12, li.height / ppu));
                }
                else
                {
                    // Schätzung, bis der Text aufgebaut ist
                    float lh = Txt.fontSize * Txt.lineSpacing * 1.15f;
                    _rt.anchoredPosition = new Vector2(prt.rect.xMin, prt.rect.yMax - lh * Line);
                    _rt.sizeDelta = new Vector2(prt.rect.width, lh);
                }
            }
        }

        /// <summary>Hält das Seitenfenster auf dem Bildschirm: rechts neben dem Fenster, sonst links.</summary>
        public class PanelPos : MonoBehaviour
        {
            float _next;
            void LateUpdate()
            {
                if (Time.unscaledTime < _next) return;
                _next = Time.unscaledTime + 0.4f;
                var rt = (RectTransform)transform;
                var main = rt.parent as RectTransform;
                var canvas = main ? main.GetComponentInParent<Canvas>() : null;
                if (!main || !canvas) return;
                var crt = canvas.rootCanvas.transform as RectTransform;
                Vector3 right = crt.InverseTransformPoint(main.TransformPoint(new Vector3(main.rect.xMax, 0, 0)));
                Vector3 left = crt.InverseTransformPoint(main.TransformPoint(new Vector3(main.rect.xMin, 0, 0)));
                float scale = Math.Max(0.01f, main.lossyScale.x / Math.Max(0.0001f, crt.lossyScale.x));
                bool fitsRight = right.x + (Width + 12) * scale <= crt.rect.xMax;
                bool fitsLeft = left.x - (Width + 12) * scale >= crt.rect.xMin;
                if (fitsRight || !fitsLeft)
                {
                    rt.anchorMin = rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(8, 0);
                }
                else
                {
                    rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(1, 1); rt.anchoredPosition = new Vector2(-8, 0);
                }
            }
        }
    }
}
