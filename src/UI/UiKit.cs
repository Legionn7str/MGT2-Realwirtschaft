using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>
    /// Baukasten aus Originalteilen des Spiels: Die Vorlagen werden einmal geklont, von Spiellogik befreit
    /// und dann für alle Mod-Fenster wiederverwendet – so sieht alles aus wie im Spiel.
    /// </summary>
    public static class UiKit
    {
        public static bool Ready;
        public static Transform Canvas;
        static GameObject _lib;

        public static GameObject TplWindow, TplTab, TplBigButton, TplButton, TplDropdown, TplInput, TplSlider, TplToggle, TplRow, TplScroll, TplFill, TplBox, TplNoEntry;
        public static Font Font;
        public static Color TextColor = new Color(0.16f, 0.16f, 0.16f);
        public static Color TabActive = new Color(0.55f, 0.8f, 1f);
        public static Color RowNeutral = new Color(0.93f, 0.94f, 0.96f);
        public static Color RowMine = new Color(0.55f, 0.85f, 0.45f);
        public static Color Green = new Color(0.12f, 0.55f, 0.12f), Red = new Color(0.68f, 0.05f, 0.05f), Blue = new Color(0.1f, 0.35f, 0.75f);
        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        static Sprite _btnSprite;
        static Image.Type _btnType = Image.Type.Sliced;

        public static void Reset()
        {
            if (!Ready) return;
            Ready = false; Canvas = null; _lib = null; _sprites.Clear();
            MainBar.Reset(); Windows.Reset(); FilmBar.Reset();
        }

        public static void EnsureInit()
        {
            if (Ready && Canvas && _lib) return;
            if (!G.Gui) return;
            try { Init(); }
            catch (Exception e) { Plugin.Err("UiKit.Init", e); }
        }

        static Transform Find(string path)
        {
            var t = Canvas.Find(path);
            if (!t) Plugin.Log.LogWarning("UI-Vorlage nicht gefunden: " + path);
            return t;
        }

        static T FindDeep<T>(string name) where T : Component
        {
            foreach (var c in Canvas.GetComponentsInChildren<T>(true)) if (c.name == name) return c;
            return Canvas.GetComponentsInChildren<T>(true).FirstOrDefault();
        }

        static GameObject Lib(GameObject src, string name)
        {
            if (!src) return null;
            var go = UnityEngine.Object.Instantiate(src, _lib.transform, false);
            go.name = name;
            Strip(go);
            return go;
        }

        /// <summary>Eigene Vorlage aus einem Spielteil: Kopie ohne Spiellogik, inaktiv in der Ablage.</summary>
        public static GameObject Template(GameObject src, string name) => _lib ? Lib(src, name) : null;

        /// <summary>Entfernt Spiel-Skripte, die Texte oder Logik überschreiben würden.</summary>
        public static void Strip(GameObject go)
        {
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!mb) continue;
                var t = mb.GetType();
                if (t.Namespace != null && (t.Namespace.StartsWith("UnityEngine") || t.Namespace.StartsWith("TMPro"))) continue;
                if (mb is setFont || mb is Fill_Window) continue;
                if (mb is tooltip tt) { tt.textID = -1; tt.c = ""; continue; }
                UnityEngine.Object.DestroyImmediate(mb);
            }
        }

        static void Init()
        {
            Canvas = G.Gui.transform;
            _lib = new GameObject("RW_Library", typeof(RectTransform));
            _lib.SetActive(false);
            _lib.transform.SetParent(Canvas, false);

            foreach (var s in Resources.FindObjectsOfTypeAll<Sprite>())
                if (s && !_sprites.ContainsKey(s.name)) _sprites[s.name] = s;

            var winSrc = Find("Menu_Stats_Tochterfirmen");
            TplWindow = Lib(winSrc ? winSrc.gameObject : null, "RW_Window");
            if (TplWindow)
            {
                var main = TplWindow.transform.Find("WindowMain");
                foreach (Transform ch in main.Cast<Transform>().ToList())
                    if (ch.name != "Fill_Window" && ch.name != "Fill_Titleleiste" && ch.name != "Titelleiste") UnityEngine.Object.DestroyImmediate(ch.gameObject);
            }
            var tab = Find("Menu_Charts_AllTime/WindowMain/Tabs/Tab0"); TplTab = Lib(tab ? tab.gameObject : null, "RW_Tab");
            var big = Find("Menu_Charts_Main/Menue/PanelButtons/Button_BestGames"); TplBigButton = Lib(big ? big.gameObject : null, "RW_BigButton");
            var btn = Find("Menu_Stats_Tochterfirmen/WindowMain/Button_Search"); TplButton = Lib(btn ? btn.gameObject : null, "RW_Button");
            var dd = Find("Menu_Stats_Tochterfirmen/WindowMain/Dropdown_S_113"); TplDropdown = Lib(dd ? dd.gameObject : null, "RW_Dropdown");
            var inp = Find("Menu_Stats_Tochterfirmen/WindowMain/InputSearch"); TplInput = Lib(inp ? inp.gameObject : null, "RW_Input");
            var scr = Find("Menu_Charts_AllTime/WindowMain/Scroll View "); if (!scr) scr = Find("Menu_Charts_AllTime/WindowMain/Scroll View");
            TplScroll = Lib(scr ? scr.gameObject : null, "RW_Scroll");
            if (TplScroll) { var content = TplScroll.GetComponent<ScrollRect>().content; foreach (Transform ch in content.Cast<Transform>().ToList()) UnityEngine.Object.DestroyImmediate(ch.gameObject); }
            var box = Find("Menu_Stats_Tochterfirmen/WindowMain/BGGesamtkosten"); TplBox = Lib(box ? box.gameObject : null, "RW_Box");
            if (TplBox) foreach (Transform ch in TplBox.transform.Cast<Transform>().ToList()) UnityEngine.Object.DestroyImmediate(ch.gameObject);
            var ne = Find("Menu_Charts_AllTime/WindowMain/KeinEintrag"); TplNoEntry = Lib(ne ? ne.gameObject : null, "RW_NoEntry");

            var slider = FindDeep<Slider>("SliderPreis"); TplSlider = Lib(slider ? slider.gameObject : null, "RW_Slider");
            var toggle = FindDeep<Toggle>("ToggleAuto"); TplToggle = Lib(toggle ? toggle.gameObject : null, "RW_Toggle");

            try
            {
                var at = Canvas.Find("Menu_Charts_AllTime")?.GetComponent<Menu_Statistics_AllTimeCharts>();
                if (at && at.uiPrefabs != null && at.uiPrefabs.Length > 0)
                {
                    TplRow = Lib(at.uiPrefabs[0], "RW_Row");
                    if (TplRow) foreach (Transform ch in TplRow.transform.Cast<Transform>().ToList()) UnityEngine.Object.DestroyImmediate(ch.gameObject);
                    var img = TplRow ? TplRow.GetComponent<Image>() : null; if (img) RowMine = img.color;
                }
                var tf = Canvas.Find("Menu_Stats_Tochterfirmen")?.GetComponent<Menu_Statistics_Tochterfirmen>();
                if (tf && tf.uiPrefabs != null && tf.uiPrefabs.Length > 0)
                {
                    var fill = tf.uiPrefabs[0].transform.Find("BGFill");
                    TplFill = Lib(fill ? fill.gameObject : null, "RW_Fill");
                }
            }
            catch (Exception e) { Plugin.Err("UiKit.Prefabs", e); }

            var bimg = TplButton ? TplButton.GetComponent<Image>() : null;
            if (bimg) { _btnSprite = bimg.sprite; _btnType = bimg.type; }
            var anyText = TplButton ? TplButton.GetComponentInChildren<Text>(true) : null;
            if (anyText) { Font = anyText.font; TextColor = anyText.color; }
            if (!Font) Font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            try { if (G.Gui.colors != null && G.Gui.colors.Length > 1) TabActive = G.Gui.colors[1]; } catch { }
            Ready = true;
            Plugin.Log.LogInfo("UI-Baukasten bereit (Fenster: " + (TplWindow != null) + ", Tabs: " + (TplTab != null) + ", Buttons: " + (TplButton != null) + ", Slider: " + (TplSlider != null) + ", Zeilen: " + (TplRow != null) + ")");
        }

        public static Sprite Sprite(string name) => name != null && _sprites.TryGetValue(name, out var s) ? s : null;

        // ================================================================== Grundbausteine
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
        }

        public static LayoutElement LE(Component c, float pw = -1, float ph = -1, float fw = -1, float fh = -1)
        {
            var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = pw; le.preferredHeight = ph; le.flexibleWidth = fw; le.flexibleHeight = fh;
            if (pw >= 0) le.minWidth = Math.Min(pw, 20); if (ph >= 0) le.minHeight = ph;
            return le;
        }

        public static RectTransform HBox(Transform parent, float height, float spacing = 6, TextAnchor align = TextAnchor.MiddleLeft, int pad = 0)
        {
            var rt = Rect("HBox", parent);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childAlignment = align;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            h.padding = new RectOffset(pad, pad, 0, 0);
            LE(rt, -1, height, 1, 0);
            return rt;
        }

        public static RectTransform VBox(Transform parent, float spacing = 4, int pad = 0, float width = -1, float flexW = 1)
        {
            var rt = Rect("VBox", parent);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            v.padding = new RectOffset(pad, pad, pad, pad);
            var le = LE(rt, width, -1, flexW, 1);
            if (width > 0) le.minWidth = width;   // feste Spaltenbreite nicht zusammenquetschen
            return rt;
        }

        public static void Space(Transform parent, float w = -1, float h = -1, float fw = -1)
        {
            var rt = Rect("Space", parent);
            LE(rt, w, h, fw, -1);
        }

        public static Text Label(Transform parent, string text, int size = 14, float width = -1, TextAnchor align = TextAnchor.MiddleLeft, Color? color = null, bool bold = false, float flex = -1)
        {
            var rt = Rect("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.fontSize = size; t.color = color ?? TextColor; t.alignment = align;
            t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.text = text ?? "";
            float fx = width < 0 ? (flex >= 0 ? flex : 1) : flex;
            var le = LE(rt, width, -1, fx, -1);
            // Umbrechender Text darf die Spalten nicht über seine ungebrochene Zeilenlänge auseinanderdrücken:
            // Er nimmt nur den freien Platz und bricht dort um.
            if (width < 0 && fx > 0) le.preferredWidth = 0;
            return t;
        }

        /// <summary>Mehrzeiliger Text, dessen Höhe sich nach dem Inhalt richtet.</summary>
        public static Text Para(Transform parent, string text, int size = 14, Color? color = null)
        {
            // Höhe ergibt sich aus der Vertikal-Layoutgruppe des Elternelements (bevorzugte Texthöhe).
            return Label(parent, text, size, -1, TextAnchor.UpperLeft, color);
        }

        public static Image Icon(Transform parent, Sprite s, float size)
        {
            var rt = Rect("Icon", parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s; img.preserveAspect = true; img.raycastTarget = false;
            if (!s) img.color = new Color(0, 0, 0, 0);
            LE(rt, size, size, 0, 0);
            return img;
        }

        public static Image Box(Transform parent, Color? color = null)
        {
            GameObject go;
            if (TplBox) { go = UnityEngine.Object.Instantiate(TplBox, parent, false); go.name = "Box"; }
            else { go = Rect("Box", parent).gameObject; go.AddComponent<Image>(); }
            var img = go.GetComponent<Image>();
            if (color.HasValue) img.color = color.Value;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Farbige Fläche mit senkrechtem Layout (seit 1.8, ohne Spielvorlage).</summary>
        public static RectTransform Panel(Transform parent, Color color, int pad = 10, float width = -1, float height = -1)
        {
            var rt = Rect("Panel", parent);
            var img = rt.gameObject.AddComponent<Image>(); img.color = color; img.raycastTarget = false;
            if (_btnSprite != null) { img.sprite = _btnSprite; img.type = _btnType; }
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(pad, pad, pad / 2 + 2, pad / 2 + 2); v.spacing = 2;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            LE(rt, width, height, width < 0 ? 1 : 0, 0);
            return rt;
        }

        public static void Tooltip(GameObject go, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            var tt = go.GetComponent<tooltip>() ?? go.AddComponent<tooltip>();
            tt.textID = -1; tt.textArray = ""; tt.c = text;
            var g = go.GetComponent<Graphic>();
            // Reine Layout-Zeilen haben keine Fläche, die die Maus treffen kann – ohne diese unsichtbare erschien ihr Hinweis nie (bis 1.18.2)
            if (!g) { var img = go.AddComponent<Image>(); img.color = new Color(1, 1, 1, 0.01f); g = img; }
            g.raycastTarget = true;
        }

        static void SetText(GameObject go, string text)
        {
            var t = go.GetComponentInChildren<Text>(true);
            if (t) { t.text = text; t.supportRichText = true; }
        }

        public static Button Button(Transform parent, string text, Action onClick, float width = 150, float height = 30, string tip = null)
        {
            GameObject go;
            if (TplButton) go = UnityEngine.Object.Instantiate(TplButton, parent, false);
            else { go = Rect("Button", parent).gameObject; go.AddComponent<Image>().color = new Color(0.85f, 0.87f, 0.9f); go.AddComponent<Button>(); Label(go.transform, "", 14, -1, TextAnchor.MiddleCenter); }
            go.name = "Btn_" + text;
            SetText(go, text);
            var t = go.GetComponentInChildren<Text>(true); if (t) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 9; t.resizeTextMaxSize = 15; }
            var b = go.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();
            if (onClick != null) b.onClick.AddListener(() => { G.Sound(3); try { onClick(); } catch (Exception e) { Plugin.Err("Button " + text, e); } });
            LE(go.transform, width, height, 0, 0);
            if (tip != null) Tooltip(go, tip);
            return b;
        }

        public static Button BigButton(Transform parent, string text, string icon, Action onClick, float width = 300, float height = 40, string tip = null)
        {
            GameObject go = TplBigButton ? UnityEngine.Object.Instantiate(TplBigButton, parent, false) : Button(parent, text, onClick, width, height).gameObject;
            go.name = "Big_" + text;
            var txt = go.transform.Find("Text")?.GetComponent<Text>(); if (txt) txt.text = text;
            var ic = go.transform.Find("Icon")?.GetComponent<Image>(); if (ic && Sprite(icon)) ic.sprite = Sprite(icon);
            var b = go.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();
            if (onClick != null) b.onClick.AddListener(() => { G.Sound(3); try { onClick(); } catch (Exception e) { Plugin.Err("BigButton " + text, e); } });
            LE(go.transform, width, height, 0, 0);
            if (tip != null) Tooltip(go, tip);
            return b;
        }

        public static void SetInteractable(Button b, bool on)
        {
            if (!b) return;
            b.interactable = on;
            var t = b.GetComponentInChildren<Text>(true); if (t) t.color = on ? TextColor : new Color(TextColor.r, TextColor.g, TextColor.b, 0.4f);
        }

        public static Dropdown Dropdown(Transform parent, IList<string> options, int value, Action<int> onChange, float width = 200, float height = 30)
        {
            GameObject go;
            if (TplDropdown) go = UnityEngine.Object.Instantiate(TplDropdown, parent, false);
            else { go = Rect("Dropdown", parent).gameObject; go.AddComponent<Image>(); go.AddComponent<Dropdown>(); }
            var d = go.GetComponent<Dropdown>();
            d.onValueChanged = new Dropdown.DropdownEvent();
            d.ClearOptions();
            d.AddOptions(options.ToList());
            d.value = Mathf.Clamp(value, 0, Math.Max(0, options.Count - 1));
            d.RefreshShownValue();
            if (onChange != null) d.onValueChanged.AddListener(i => { try { onChange(i); } catch (Exception e) { Plugin.Err("Dropdown", e); } });
            LE(go.transform, width, height, 0, 0);
            return d;
        }

        public static InputField Input(Transform parent, string text, Action<string> onEnd, float width = 200, float height = 30, string placeholder = "", InputField.ContentType type = InputField.ContentType.Standard)
        {
            GameObject go;
            if (TplInput) go = UnityEngine.Object.Instantiate(TplInput, parent, false);
            else { go = Rect("Input", parent).gameObject; go.AddComponent<Image>(); var tx = Label(go.transform, "", 14); go.AddComponent<InputField>().textComponent = tx; }
            var f = go.GetComponent<InputField>();
            f.onEndEdit = new InputField.EndEditEvent();
            f.onValueChanged = new InputField.OnChangeEvent();
            f.contentType = type;
            f.text = text ?? "";
            if (f.placeholder is Text ph) ph.text = placeholder;
            if (onEnd != null) f.onEndEdit.AddListener(s => { try { onEnd(s); } catch (Exception e) { Plugin.Err("Input", e); } });
            LE(go.transform, width, height, 0, 0);
            return f;
        }

        public static Slider Slider(Transform parent, float min, float max, float value, bool whole, Action<float> onChange, float width = 220, float height = 22)
        {
            GameObject go;
            if (TplSlider) go = UnityEngine.Object.Instantiate(TplSlider, parent, false);
            else { go = Rect("Slider", parent).gameObject; go.AddComponent<Slider>(); }
            var s = go.GetComponent<Slider>();
            s.onValueChanged = new Slider.SliderEvent();
            s.minValue = min; s.maxValue = max; s.wholeNumbers = whole; s.value = value;
            if (onChange != null) s.onValueChanged.AddListener(v => { try { onChange(v); } catch (Exception e) { Plugin.Err("Slider", e); } });
            LE(go.transform, width, height, 0, 0);
            return s;
        }

        public static Toggle Toggle(Transform parent, string label, bool value, Action<bool> onChange, float width = 220, float height = 24)
        {
            GameObject go;
            if (TplToggle) go = UnityEngine.Object.Instantiate(TplToggle, parent, false);
            else { go = Rect("Toggle", parent).gameObject; go.AddComponent<Toggle>(); }
            var tg = go.GetComponent<Toggle>();
            tg.onValueChanged = new Toggle.ToggleEvent();
            tg.isOn = value;
            var lbl = go.GetComponentsInChildren<Text>(true).FirstOrDefault();
            if (lbl) { lbl.text = label; lbl.gameObject.SetActive(true); lbl.horizontalOverflow = HorizontalWrapMode.Overflow; }
            if (onChange != null) tg.onValueChanged.AddListener(v => { try { onChange(v); } catch (Exception e) { Plugin.Err("Toggle", e); } });
            LE(go.transform, width, height, 0, 0);
            return tg;
        }

        /// <summary>Fortschritts-/Wertebalken im Spielstil.</summary>
        public static void Bar(Transform parent, float value01, Color color, string text, float width = 160, float height = 18)
        {
            value01 = Mathf.Clamp01(value01);
            if (TplFill)
            {
                var go = UnityEngine.Object.Instantiate(TplFill, parent, false);
                go.name = "Bar";
                var fill = go.transform.Find("Fill")?.GetComponent<Image>();
                if (fill)
                {
                    fill.color = color;
                    if (fill.type == Image.Type.Filled) fill.fillAmount = value01;
                    else { var rt = fill.rectTransform; rt.anchorMax = new Vector2(value01, rt.anchorMax.y); }
                }
                var vt = go.transform.Find("Value")?.GetComponent<Text>();
                if (vt) vt.text = text ?? "";
                LE(go.transform, width, height, 0, 0);
                return;
            }
            var bg = Rect("Bar", parent);
            bg.gameObject.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
            var f = Rect("Fill", bg); f.anchorMin = Vector2.zero; f.anchorMax = new Vector2(value01, 1); f.offsetMin = f.offsetMax = Vector2.zero;
            f.gameObject.AddComponent<Image>().color = color;
            var t = Label(bg, text ?? "", 12, -1, TextAnchor.MiddleCenter, Color.white); Stretch(t.rectTransform);
            LE(bg, width, height, 0, 0);
        }

        public static Color ValueColor(double v01)
        {
            if (v01 >= 0.66) return new Color(0.2f, 0.75f, 0.2f);
            if (v01 >= 0.4) return new Color(0.95f, 0.65f, 0.1f);
            return new Color(0.85f, 0.15f, 0.1f);
        }

        /// <summary>Eine Listenzeile im Stil der Spiel-Charts (optional anklickbar).</summary>
        public static RectTransform Row(Transform parent, float height = 30, Action onClick = null, bool highlight = false, string tip = null, Color? tint = null)
        {
            GameObject go;
            if (TplRow) go = UnityEngine.Object.Instantiate(TplRow, parent, false);
            else { go = Rect("Row", parent).gameObject; go.AddComponent<Image>(); go.AddComponent<Button>(); }
            go.name = "Row";
            var img = go.GetComponent<Image>();
            if (img)
            {
                if (!highlight && _btnSprite != null) { img.sprite = _btnSprite; img.type = _btnType; img.color = tint ?? Color.white; }
                else img.color = tint ?? (highlight ? RowMine : RowNeutral);
            }
            var b = go.GetComponent<Button>();
            if (b)
            {
                b.onClick = new Button.ButtonClickedEvent();
                if (onClick != null) b.onClick.AddListener(() => { G.Sound(3); try { onClick(); } catch (Exception e) { Plugin.Err("Row", e); } });
                b.interactable = onClick != null || tip != null;
            }
            var h = go.GetComponent<HorizontalLayoutGroup>() ?? go.AddComponent<HorizontalLayoutGroup>();
            // Seit 1.8 etwas luftiger: niedrige Zeilen +4 px, Inhalt behält seine Höhe
            int pad = 2;
            if (height > 0 && height < 32) { height += 4; pad = 4; }
            h.spacing = 8; h.childAlignment = TextAnchor.MiddleLeft; h.padding = new RectOffset(8, 8, pad, pad);
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            var le = LE(go.transform, -1, height, 1, 0);
            if (tip != null) Tooltip(go, tip);
            return (RectTransform)go.transform;
        }

        /// <summary>Scrollbereich; liefert den Inhaltscontainer (vertikale Liste).</summary>
        public static RectTransform Scroll(Transform parent, out RectTransform content, float spacing = 3)
        {
            GameObject go;
            if (TplScroll) go = UnityEngine.Object.Instantiate(TplScroll, parent, false);
            else
            {
                go = Rect("Scroll", parent).gameObject;
                var sr0 = go.AddComponent<ScrollRect>();
                var vp = Rect("Viewport", go.transform); Stretch(vp); vp.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.01f); vp.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var ct = Rect("Content", vp); sr0.viewport = vp; sr0.content = ct; sr0.horizontal = false;
            }
            go.name = "Scroll";
            var sr = go.GetComponent<ScrollRect>();
            content = sr.content;
            foreach (Transform ch in content.Cast<Transform>().ToList()) UnityEngine.Object.Destroy(ch.gameObject);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0, 0);
            var grid = content.GetComponent<GridLayoutGroup>(); if (grid) UnityEngine.Object.DestroyImmediate(grid);
            var v = content.GetComponent<VerticalLayoutGroup>() ?? content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = new RectOffset(2, 4, 2, 2); v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            var fit = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize; fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            sr.horizontal = false; sr.vertical = true; sr.scrollSensitivity = 25;
            LE(go.transform, -1, -1, 1, 1);
            return (RectTransform)go.transform;
        }

        /// <summary>Spalte, die als Ganzes scrollt (für Formulare und Listen, die über das Fenster hinauswachsen können).
        /// Darin keine weiteren Scrollbereiche verwenden.</summary>
        public static RectTransform ScrollCol(Transform parent, float width = -1, float flexW = 1, float spacing = 4)
        {
            var sc = Scroll(parent, out var content, spacing);
            LE(sc, width, -1, flexW, 1);
            if (width > 0) { var le = sc.GetComponent<LayoutElement>(); le.minWidth = width; }
            return content;
        }

        public static void NoEntry(Transform parent, string text)
        {
            var row = HBox(parent, 50, 8, TextAnchor.MiddleCenter);
            Icon(row, Sprite("iconInfo"), 32);
            Label(row, text, 15, -1, TextAnchor.MiddleLeft);
        }

        public static void Header(Transform parent, string text, string icon = null)
        {
            var row = HBox(parent, 28, 6);
            if (icon != null) Icon(row, Sprite(icon), 24);
            Label(row, "<b>" + text + "</b>", 16);
        }

        public static void Separator(Transform parent)
        {
            var rt = Rect("Sep", parent);
            var img = rt.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0.15f); img.raycastTarget = false;
            LE(rt, -1, 2, 1, 0);
        }

        /// <summary>Zeile "Bezeichnung: Wert" mit fester Labelbreite.</summary>
        public static Text KV(Transform parent, string key, string value, float keyWidth = 220, int size = 14, string tip = null)
        {
            var row = HBox(parent, size + 8, 6);
            var k = Label(row, key, size, keyWidth);
            var v = Label(row, value, size, -1);
            if (tip != null) Tooltip(row.gameObject, tip);
            return v;
        }

        // ================================================================== Diagramme
        /// <summary>Liniendiagramm aus UI-Elementen (feste Größe, damit es ohne Layoutdurchlauf gezeichnet werden kann).</summary>
        public static RectTransform LineChart(Transform parent, IList<float> values, float width, float height, Color color, string title = null, IList<float> second = null, Color? secondColor = null, string startLabel = null, string endLabel = null, Func<float, string> fmt = null)
        {
            var holder = Rect("Chart", parent);
            LE(holder, width, height, 0, 0);
            var bg = Box(holder, new Color(1, 1, 1, 0.9f));
            var bgrt = (RectTransform)bg.transform; bgrt.anchorMin = Vector2.zero; bgrt.anchorMax = Vector2.zero; bgrt.pivot = Vector2.zero; bgrt.anchoredPosition = Vector2.zero; bgrt.sizeDelta = new Vector2(width, height);
            var lgr = bg.GetComponent<LayoutGroup>(); if (lgr) UnityEngine.Object.Destroy(lgr);
            float padL = 70, padR = 10, padT = title != null ? 24 : 10, padB = 22;
            float pw = width - padL - padR, ph = height - padT - padB;
            fmt = fmt ?? (x => G.Price(x));
            if (title != null) Abs(Label(holder, "<b>" + title + "</b>", 13), padL, height - 20, pw, 18);
            if (values == null || values.Count < 2)
            {
                Abs(Label(holder, Loc.T("Noch keine Daten", "No data yet"), 13, -1, TextAnchor.MiddleCenter), padL, padB, pw, ph);
                return holder;
            }
            float min = values.Min(), max = values.Max();
            if (second != null && second.Count > 1) { min = Math.Min(min, second.Min()); max = Math.Max(max, second.Max()); }
            if (max - min < 1e-6f) { max += Math.Abs(max) * 0.05f + 0.01f; min -= Math.Abs(min) * 0.05f + 0.01f; }
            float range = max - min;
            // Gitterlinien
            for (int i = 0; i <= 4; i++)
            {
                float y = padB + ph * i / 4f;
                var line = Rect("Grid", holder); var li = line.gameObject.AddComponent<Image>(); li.color = new Color(0, 0, 0, 0.08f); li.raycastTarget = false;
                line.anchorMin = line.anchorMax = Vector2.zero; line.pivot = new Vector2(0, 0.5f); line.anchoredPosition = new Vector2(padL, y); line.sizeDelta = new Vector2(pw, 1);
                var lab = Label(holder, fmt(min + range * i / 4f), 11, -1, TextAnchor.MiddleRight, new Color(0.3f, 0.3f, 0.3f));
                Abs(lab, 0, y - 8, padL - 6, 16);
            }
            if (startLabel != null) Abs(Label(holder, startLabel, 11, -1, TextAnchor.UpperLeft, new Color(0.3f, 0.3f, 0.3f)), padL, 2, 150, 16);
            if (endLabel != null) Abs(Label(holder, endLabel, 11, -1, TextAnchor.UpperRight, new Color(0.3f, 0.3f, 0.3f)), padL + pw - 150, 2, 150, 16);
            Polyline(holder, values, padL, padB, pw, ph, min, range, color, 2.2f);
            if (second != null && second.Count > 1) Polyline(holder, second, padL, padB, pw, ph, min, range, secondColor ?? new Color(0.5f, 0.5f, 0.5f), 1.6f);
            return holder;
        }

        static void Polyline(RectTransform holder, IList<float> v, float x0, float y0, float w, float h, float min, float range, Color c, float thick)
        {
            int n = v.Count;
            int step = Math.Max(1, n / 300);
            Vector2? prev = null;
            for (int i = 0; i < n; i += step)
            {
                var p = new Vector2(x0 + w * i / (float)(n - 1), y0 + h * (v[i] - min) / range);
                if (prev.HasValue) Segment(holder, prev.Value, p, c, thick);
                prev = p;
            }
            if (prev.HasValue && (n - 1) % step != 0) Segment(holder, prev.Value, new Vector2(x0 + w, y0 + h * (v[n - 1] - min) / range), c, thick);
        }

        static void Segment(RectTransform holder, Vector2 a, Vector2 b, Color c, float thick)
        {
            var rt = Rect("Seg", holder);
            var img = rt.gameObject.AddComponent<Image>(); img.color = c; img.raycastTarget = false;
            Vector2 d = b - a;
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = a; rt.sizeDelta = new Vector2(d.magnitude + 0.5f, thick);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        static void Abs(Graphic g, float x, float y, float w, float h)
        {
            var rt = g.rectTransform;
            var le = g.GetComponent<LayoutElement>(); if (le) le.ignoreLayout = true;
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>Balken pro Anteilseigner o. Ä. (horizontal gestapelt).</summary>
        public static void StackBar(Transform parent, IList<KeyValuePair<string, double>> parts, float width, float height)
        {
            var holder = Rect("Stack", parent);
            LE(holder, width, height, 0, 0);
            Color[] pal = { new Color(0.2f, 0.6f, 0.95f), new Color(0.95f, 0.6f, 0.15f), new Color(0.45f, 0.75f, 0.3f), new Color(0.75f, 0.35f, 0.75f), new Color(0.9f, 0.3f, 0.3f), new Color(0.5f, 0.5f, 0.5f), new Color(0.3f, 0.75f, 0.75f) };
            double total = parts.Sum(p => p.Value); if (total <= 0) return;
            float x = 0; int i = 0;
            foreach (var p in parts)
            {
                float w = (float)(p.Value / total * width);
                if (w < 0.5f) { i++; continue; }
                var rt = Rect("Part", holder);
                var img = rt.gameObject.AddComponent<Image>(); img.color = pal[i % pal.Length];
                rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = new Vector2(x, 0); rt.sizeDelta = new Vector2(w, height);
                Tooltip(rt.gameObject, p.Key + ": " + G.Pct(p.Value / total));
                x += w; i++;
            }
        }

        public static Color StackColor(int i)
        {
            Color[] pal = { new Color(0.2f, 0.6f, 0.95f), new Color(0.95f, 0.6f, 0.15f), new Color(0.45f, 0.75f, 0.3f), new Color(0.75f, 0.35f, 0.75f), new Color(0.9f, 0.3f, 0.3f), new Color(0.5f, 0.5f, 0.5f), new Color(0.3f, 0.75f, 0.75f) };
            return pal[i % pal.Length];
        }

        public static void Clear(Transform t)
        {
            foreach (Transform ch in t.Cast<Transform>().ToList()) { ch.gameObject.SetActive(false); UnityEngine.Object.Destroy(ch.gameObject); }
        }
    }
}
