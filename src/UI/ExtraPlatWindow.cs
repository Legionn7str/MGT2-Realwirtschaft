using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Plätze 5–16 eines Spiels (seit 1.7.3): belegte Zusatzplätze oben, alle Plattformen mit Devkit als Scrollliste darunter.</summary>
    public class ExtraPlatWindow : ModWindow
    {
        protected override string Title => Loc.T("Plattformen 5–16", "Platforms 5–16");
        protected override string IconName => "iconPlatforms";
        protected override Vector2 Size => new Vector2(1260, 800);
        public override bool PausesGame => false;   // liegt über einem Spielmenü, das das Spiel schon angehalten hat

        Menu_DevGame _menu; Menu_Dev_ChangePlatform _change; GameObject _src;

        static readonly Color SlotBg = new Color(0.90f, 0.94f, 1.00f), FreeBg = new Color(0.95f, 0.95f, 0.95f);

        public void OpenFor(Menu_DevGame m) { _menu = m; _change = null; _src = m ? m.gameObject : null; Open(); }
        public void OpenFor(Menu_Dev_ChangePlatform m) { _change = m; _menu = null; _src = m ? m.gameObject : null; Open(); }

        ExtraPlatforms.Target Target()
        {
            if (_change && _change.gS_) return ExtraPlatforms.FromGame(_change.gS_);
            if (_menu) return ExtraPlatforms.FromMenu(_menu);
            return null;
        }

        public override void Tick()
        {
            base.Tick();
            if (IsOpen && (!_src || !_src.activeInHierarchy)) Close();
        }

        protected override void OnClosed() { PlatButton.RefreshAll(); }

        protected override void Build(RectTransform body)
        {
            var t = Target();
            if (t == null) { UiKit.Label(body, Loc.T("Öffne das Fenster aus dem Entwicklungsmenü oder über „Plattform ändern“.", "Open this window from the development menu or via \"change platform\"."), 14); return; }

            // ---------------------------------------------------------------- Kopf
            var head = UiKit.HBox(body, 30, 10);
            UiKit.Label(head, "<b>" + t.Name + "</b>", 18);
            string main = string.Join(", ", t.Main.Where(id => id != -1).Select(ExtraPlatforms.P).Where(p => p).Select(p => p.GetName()));
            UiKit.Label(body, Tbl.Gray(Loc.T("Plätze 1–4: ", "Slots 1–4: ") + (main.Length > 0 ? main : "–")), 14);

            string blocked = ExtraPlatforms.Blocked(t);
            if (blocked != null)
            {
                UiKit.Separator(body);
                UiKit.Para(body, Tbl.Red(blocked), 15);
                UiKit.Para(body, Tbl.Gray(Loc.T("Plätze 1–4 lassen sich während der Entwicklung trotzdem jederzeit über „Plattform ändern“ tauschen.", "Slots 1–4 can still be swapped at any time during development via \"change platform\".")), 13);
                return;
            }

            // ---------------------------------------------------------------- Zwei Spalten: belegte Zusatzplätze | verfügbare Plattformen
            var ex = t.Extras;
            float add = ex.Select(ExtraPlatforms.P).Sum(ExtraPlatforms.Complex);
            double sales = Ratio(t, ex);
            var sum = UiKit.HBox(body, 26, 16);
            UiKit.Label(sum, Loc.T("Mehraufwand: ", "Extra work: ") + "<b>+" + Math.Round(add * 100) + " %</b>" + Tbl.Gray(Loc.T(" der Grundpunkte", " of the base points")), 14);
            UiKit.Label(sum, Loc.T("Verkäufe: ", "Sales: ") + "<b>+" + Math.Round((sales - 1) * 100) + " %</b>" + Tbl.Gray(Loc.T($" (nach heutigem Marktanteil, höchstens +{Math.Round((ExtraPlatforms.MaxSalesFactor - 1) * 100)} %)", $" (at today's market share, at most +{Math.Round((ExtraPlatforms.MaxSalesFactor - 1) * 100)}%)")), 14);
            if (t.IsNew && ex.Count > 0)
                UiKit.Label(body, Loc.T("Devkit-Entgelt beim Entwicklungsstart: ", "Devkit fee at development start: ") + "<b>" + G.Money0(ExtraPlatforms.PendingCost()) + "</b>", 14);
            else if (!t.IsNew)
                UiKit.Label(body, Tbl.Gray(Loc.T("Neue Plattformen kosten das Devkit-Entgelt sofort; der Restaufwand wächst mit der Komplexität.", "New platforms charge the devkit fee immediately; the remaining work grows with the complexity.")), 13);

            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 560, 0);
            var right = UiKit.ScrollCol(cols, -1, 1);

            UiKit.Header(left, Loc.T($"Zusatzplätze 5–16 ({ex.Count}/{ExtraPlatforms.Max})", $"Extra slots 5–16 ({ex.Count}/{ExtraPlatforms.Max})"), "iconPlatforms");
            for (int i = 0; i < ex.Count; i++)
            {
                var p = ExtraPlatforms.P(ex[i]);
                if (!p) continue;
                int id = p.myID;
                var r = PlatRow(left, p, t, SlotBg, null, Loc.T($"Platz {i + 5}: ", $"Slot {i + 5}: "));
                UiKit.Button(r, Loc.T("Entfernen", "Remove"), () => { ExtraPlatforms.Remove(Target(), id); Result(null, Loc.T(p.GetName() + " entfernt.", p.GetName() + " removed.")); }, 120, 34,
                    t.IsNew ? null : Loc.T("Das Devkit-Entgelt wird nicht erstattet. Der Mehraufwand fällt weg.", "The devkit fee isn't refunded. The extra work is removed."));
            }
            int free = ExtraPlatforms.Max - ex.Count;
            if (free > 0) { var r0 = UiKit.Row(left, 36, null, true, null, FreeBg); UiKit.Label(r0, Tbl.Gray(Loc.T($"{free} Platz/Plätze frei (Platz {ex.Count + 5}–16)", $"{free} slot(s) free (slot {ex.Count + 5}–16)")), 14); }

            var cand = ExtraPlatforms.Candidates(t);
            UiKit.Header(right, Loc.T($"Plattformen mit Devkit ({cand.Count})", $"Platforms with devkit ({cand.Count})"), "iconKonsolenEntwicklung");
            if (cand.Count == 0)
                UiKit.NoEntry(right, Loc.T("Keine weitere Plattform mit Devkit. Devkits kaufst du über „Plattform kaufen“ im Entwicklungsmenü.", "No further platform with a devkit. Buy devkits via \"buy platform\" in the development menu."));
            bool full = ex.Count >= ExtraPlatforms.Max;
            foreach (var p in cand)
            {
                string why = ExtraPlatforms.Why(t, p);
                var r = PlatRow(right, p, t, null, why);
                var pp = p;
                var b = UiKit.Button(r, Loc.T("Hinzufügen", "Add"), () => { string err = ExtraPlatforms.Add(Target(), pp); Result(err, Loc.T(pp.GetName() + " hinzugefügt.", pp.GetName() + " added.")); }, 120, 34,
                    t.IsNew ? Loc.T("Das Devkit-Entgelt wird beim Entwicklungsstart fällig.", "The devkit fee is due at development start.") : Loc.T("Kostet sofort ", "Costs now ") + G.Money0(ExtraPlatforms.Cost(p)) + ".");
                UiKit.SetInteractable(b, why == null && !full);
            }
            UiKit.Label(right, Tbl.Gray(Loc.T("Sortiert nach Eignung und Marktanteil. Devkits kaufst du über „Plattform kaufen“.", "Sorted by suitability and market share. Buy devkits via \"buy platform\".")), 12);
        }

        static double Ratio(ExtraPlatforms.Target t, List<int> ex)
        {
            if (t.Game) return ExtraPlatforms.SalesFactor(t.Game, ex);
            try
            {
                int genre = Windows.ExtraPlat._menu ? Windows.ExtraPlat._menu.g_GameMainGenre : -1;
                if (genre < 0 || ex.Count == 0) return 1.0;
                float b = t.Exklusiv ? 25f : 10f, x = 0f;
                foreach (int id in t.Main) { var p = ExtraPlatforms.P(id); if (p) b += p.GetMarktanteil() * G.Genres.GetFloatPlatformSells(genre, p.typ); }
                foreach (int id in ex) { var p = ExtraPlatforms.P(id); if (p) x += p.GetMarktanteil() * G.Genres.GetFloatPlatformSells(genre, p.typ); }
                return Math.Min(ExtraPlatforms.MaxSalesFactor, (b + x) / b);
            }
            catch { return 1.0; }
        }

        /// <summary>Zeile mit Bild, Name, Typ, Technik, Marktanteil, Komplexität und Devkit-Entgelt.</summary>
        static RectTransform PlatRow(Transform parent, platformScript p, ExtraPlatforms.Target t, Color? tint, string why, string prefix = "")
        {
            var r = UiKit.Row(parent, 56, null, tint.HasValue, null, tint);
            var ic = UiKit.Icon(r, null, 46);
            try { ic.color = Color.white; p.SetPic(ic.gameObject); } catch { }
            var col = UiKit.VBox(r, 1, 0, -1, 1);
            UiKit.Label(col, prefix + "<b>" + p.GetName() + "</b>" + Tbl.Gray("  " + SafeTyp(p)), 15);
            string det = Loc.T("Technik ", "Tech ") + p.tech + "   " + Loc.T("Aufwand +", "Work +") + Math.Round(ExtraPlatforms.Complex(p) * 100) + " %   " + Loc.T("Devkit ", "Devkit ") + G.Money0(ExtraPlatforms.Cost(p));
            if (p.ownerID == G.PlayerId) det += "   " + Loc.T("eigene Konsole", "own console");
            UiKit.Label(col, why == null ? Tbl.Gray(det) : Tbl.Gray(det) + "   " + Tbl.Red(why), 13);
            UiKit.Label(r, "<b>" + p.GetMarktanteil().ToString("0.0") + " %</b>\n" + Tbl.Gray(Loc.T("Marktanteil", "market share")), 14, 110, TextAnchor.MiddleRight);
            return r;
        }

        static string SafeTyp(platformScript p) { try { return p.GetTypString(); } catch { return ""; } }
    }

    /// <summary>Knopf „Plattformen 5–16“ neben „Plattform kaufen“ in den Entwicklungsmenüs.</summary>
    public static class PlatButton
    {
        const string Name = "RW_MorePlatforms";
        static readonly Dictionary<Text, Func<int>> _count = new Dictionary<Text, Func<int>>();

        public static void Inject(Component menu, Func<int> count, Action open)
        {
            if (!menu) return;
            var orig = menu.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Button_PlatformKaufen") as RectTransform;
            if (!orig) { Plugin.Log.LogWarning("Plattformen 5–16: Knopf „Plattform kaufen“ nicht gefunden in " + menu.name); return; }
            var parent = (RectTransform)orig.parent;
            var ex = parent.Find(Name);
            if (!ExtraPlatforms.On) { if (ex) ex.gameObject.SetActive(false); return; }
            GameObject go;
            if (ex) go = ex.gameObject;
            else
            {
                go = UnityEngine.Object.Instantiate(orig.gameObject, parent, false);
                go.name = Name;
                UiKit.Strip(go);
                UiKit.Tooltip(go, Loc.T("Plätze 5–16: weitere Plattformen für dieses Spiel (Devkit-Entgelt, mehr Aufwand, mehr Verkäufe).", "Slots 5–16: more platforms for this game (devkit fee, more work, more sales)."));
                var lbl = go.GetComponentInChildren<Text>(true);
                if (lbl) lbl.supportRichText = true;
                Place(orig, (RectTransform)go.transform, parent, lbl, Text(9));
            }
            go.SetActive(true);
            var b = go.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();
            b.onClick.AddListener(() => { G.Sound(3); try { open(); } catch (Exception e) { Plugin.Err("Plattformen 5–16", e); } });
            b.interactable = true;
            var t = go.GetComponentInChildren<Text>(true);
            if (t) { _count[t] = count; t.text = Text(count()); }
        }

        static string Text(int n) => Loc.T("Plattformen 5–16", "Platforms 5–16") + (n > 0 ? $" ({n})" : "");

        public static void RefreshAll()
        {
            foreach (var kv in _count.ToList())
            {
                if (!kv.Key) { _count.Remove(kv.Key); continue; }
                try { kv.Key.text = Text(kv.Value()); } catch { }
            }
        }

        /// <summary>Freien Platz neben dem Original suchen (rechts, links, darunter, darüber), ohne andere Elemente zu verdecken.</summary>
        internal static void Place(RectTransform o, RectTransform c, RectTransform parent, Text lbl, string text, string what = null)
        {
            Rect R(RectTransform rt)
            {
                var w = new Vector3[4]; rt.GetWorldCorners(w);
                Vector3 a = parent.InverseTransformPoint(w[0]), b = parent.InverseTransformPoint(w[2]);
                return Rect.MinMaxRect(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Max(a.x, b.x), Math.Max(a.y, b.y));
            }
            var ro = R(o);
            float w0 = ro.width, h = ro.height;
            // Breite so wählen, dass der Text nicht verkleinert werden muss
            float wNeed = w0;
            try
            {
                if (lbl)
                {
                    var set = lbl.GetGenerationSettings(new Vector2(4000, 200));
                    set.resizeTextForBestFit = false; set.fontSize = lbl.resizeTextForBestFit ? Math.Max(lbl.fontSize, lbl.resizeTextMaxSize) : lbl.fontSize;
                    set.horizontalOverflow = HorizontalWrapMode.Overflow; set.scaleFactor = 1;
                    float ppu = lbl.pixelsPerUnit > 0 ? lbl.pixelsPerUnit : 1;
                    float tw = new TextGenerator().GetPreferredWidth(text, set) / ppu;
                    var trt = lbl.rectTransform;
                    float margin = trt.anchorMin.x == 0 && trt.anchorMax.x == 1 ? Math.Max(20, -trt.sizeDelta.x + 16) : 30;
                    wNeed = Math.Max(w0, Math.Min(w0 * 2f, tw + margin));
                }
            }
            catch { }
            var pr = parent.rect;
            var others = new List<Rect>();
            foreach (Transform ch in parent)
            {
                if (ch == o || ch == c || !ch.gameObject.activeSelf || !(ch is RectTransform crt)) continue;
                var rr = R(crt);
                if (rr.width < 2 || rr.height < 2) continue;
                if (rr.xMin <= ro.xMin + 2 && rr.xMax >= ro.xMax - 2 && rr.yMin <= ro.yMin + 2 && rr.yMax >= ro.yMax - 2) continue;   // Hintergrund
                others.Add(rr);
            }
            const float gap = 6;
            var cands = new List<Rect>();
            foreach (float w in new[] { wNeed, w0 })
            {
                cands.Add(new Rect(ro.xMax + gap, ro.yMin, w, h));
                cands.Add(new Rect(ro.xMin - gap - w, ro.yMin, w, h));
                cands.Add(new Rect(ro.xMin, ro.yMin - gap - h, w, h));
                cands.Add(new Rect(ro.xMax - w, ro.yMin - gap - h, w, h));
                cands.Add(new Rect(ro.xMin, ro.yMax + gap, w, h));
                cands.Add(new Rect(ro.xMax - w, ro.yMax + gap, w, h));
            }
            Rect pick = cands[2]; bool found = false;
            foreach (var r in cands)
            {
                if (r.xMin < pr.xMin + 2 || r.xMax > pr.xMax - 2 || r.yMin < pr.yMin + 2 || r.yMax > pr.yMax - 2) continue;
                var inner = new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2);
                if (others.Any(x => x.Overlaps(inner))) continue;
                pick = r; found = true; break;
            }
            if (!found) Plugin.Log.LogWarning($"{what ?? "Plattformen 5–16"}: kein freier Platz neben dem Originalknopf ({ro}) – Knopf darunter gesetzt.");
            bool fixedW = Math.Abs(o.anchorMin.x - o.anchorMax.x) < 1e-4f;
            var size = new Vector2(fixedW ? pick.width : o.sizeDelta.x, o.sizeDelta.y);
            if (fixedW) c.sizeDelta = size;
            float cw = fixedW ? pick.width : ro.width;
            var pivotNew = pick.min + new Vector2(c.pivot.x * cw, c.pivot.y * h);
            var pivotOld = ro.min + new Vector2(o.pivot.x * ro.width, o.pivot.y * ro.height);
            c.anchoredPosition = o.anchoredPosition + (pivotNew - pivotOld);
        }
    }
}
