using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Basisklasse: Fenster im Spielstil (geklonter Rahmen mit Titelleiste und Schließen-Knopf).</summary>
    public abstract class ModWindow
    {
        public GameObject Root;
        public RectTransform Main, Body;
        Text _title; Image _icon;
        protected int Tab;
        bool _tabForced, _showHelp;
        public void SetTab(int t) { Tab = t; _tabForced = true; SetPref("tab", t); }

        // ------------------------------------------------------------ Einstellungen je Fenster (seit 1.8, im Spielstand)
        string PrefKey(string k) => GetType().Name + "." + k;
        protected int Pref(string k, int def)
        {
            var a = Reports.Archive; return a != null && a.Prefs.TryGetValue(PrefKey(k), out int v) ? v : def;
        }
        protected void SetPref(string k, int v) { var a = Reports.Archive; if (a != null) a.Prefs[PrefKey(k)] = v; }

        /// <summary>Kurze Erklärung für den „?“-Knopf (Texte in <c>Help</c>).</summary>
        protected virtual string HelpText => Help.For(GetType().Name);
        protected virtual Vector2 Size => new Vector2(1080, 760);
        protected abstract string Title { get; }
        protected virtual string IconName => "iconStatistics2";
        public virtual bool AutoRefresh => true;
        /// <summary>Spiel beim Öffnen anhalten und Spielmenü-Zustand setzen (nicht im Menü „Neues Spiel“).</summary>
        public virtual bool PausesGame => true;
        public bool IsOpen => Root && Root.activeSelf;

        public void Open()
        {
            if (!UiKit.Ready || !UiKit.TplWindow) return;
            if (!Root) Create();
            bool was = IsOpen;
            if (!was && !_tabForced) Tab = Pref("tab", Tab);
            _tabForced = false;
            Root.SetActive(true);
            Root.transform.SetAsLastSibling();
            if (!was) Windows.OnOpen(this);
            Rebuild();
        }

        public void Close()
        {
            if (!IsOpen) return;
            Root.SetActive(false);
            Windows.OnClose(this);
            OnClosed();
        }

        protected virtual void OnClosed() { }

        void Create()
        {
            Root = UnityEngine.Object.Instantiate(UiKit.TplWindow, UiKit.Canvas, false);
            Root.name = "RW_" + GetType().Name;
            Main = (RectTransform)Root.transform.Find("WindowMain");
            var canvasRt = (RectTransform)UiKit.Canvas;
            float maxW = Math.Max(600, canvasRt.rect.width - 40), maxH = Math.Max(400, canvasRt.rect.height - 110);
            Main.sizeDelta = new Vector2(Math.Min(Size.x, maxW), Math.Min(Size.y, maxH));
            Main.anchoredPosition = new Vector2(0, 20);
            Pin(Main.Find("Fill_Titleleiste"), 75.19f, -37.6f, 0);
            Pin(Main.Find("Titelleiste"), 53.1f, -37.1f, -21.1f);
            _title = Main.Find("Titelleiste/Title")?.GetComponent<Text>();
            if (_title) { var trt = _title.rectTransform; trt.sizeDelta = new Vector2(Math.Max(300, Main.sizeDelta.x - 160), trt.sizeDelta.y); trt.anchoredPosition = new Vector2(trt.sizeDelta.x / 2 + 64, trt.anchoredPosition.y); }
            _icon = Main.Find("Titelleiste/Icon")?.GetComponent<Image>();
            var close = Main.Find("Titelleiste/Button_Close")?.GetComponent<Button>();
            if (close) { close.onClick = new Button.ButtonClickedEvent(); close.onClick.AddListener(() => { G.Sound(3); Close(); }); }
            if (close && HelpText != null)
            {
                // „?“ neben dem Schließen-Knopf
                var hb = UnityEngine.Object.Instantiate(close.gameObject, close.transform.parent, false);
                hb.name = "Button_Help";
                UiKit.Strip(hb);
                var hrt = (RectTransform)hb.transform; var crt = (RectTransform)close.transform;
                hrt.anchoredPosition = crt.anchoredPosition - new Vector2(crt.rect.width + 10, 0);
                var himg = hb.GetComponent<Image>(); var hs = UiKit.Sprite("iconHelpTooltip") ?? UiKit.Sprite("iconInfo");
                if (himg && hs) { himg.sprite = hs; himg.preserveAspect = true; }
                UiKit.Tooltip(hb, Loc.T("Erklärung zu diesem Fenster ein- oder ausblenden", "Show or hide an explanation of this window"));
                var hbtn = hb.GetComponent<Button>();
                hbtn.onClick = new Button.ButtonClickedEvent();
                hbtn.onClick.AddListener(() => { G.Sound(3); _showHelp = !_showHelp; Rebuild(); });
            }
            Body = UiKit.Rect("Body", Main);
            UiKit.Stretch(Body, 16, 82, 16, 16);
            var v = Body.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 6; v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        }

        static void Pin(Transform t, float height, float y, float widthDelta)
        {
            if (!t) return;
            var rt = (RectTransform)t;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, y); rt.sizeDelta = new Vector2(widthDelta, height);
        }

        public void Rebuild()
        {
            if (!IsOpen) return;
            if (_title) _title.text = Title;
            var sp = UiKit.Sprite(IconName); if (_icon && sp) _icon.sprite = sp;
            float scroll = -1;
            var sr = Body.GetComponentInChildren<ScrollRect>();
            if (sr) scroll = sr.verticalNormalizedPosition;
            UiKit.Clear(Body);
            if (_showHelp && HelpText != null)
            {
                var box = UiKit.Panel(Body, new Color(1f, 0.97f, 0.82f, 1f), 12);
                UiKit.Para(box, "<b>" + Loc.T("So funktioniert's", "How it works") + "</b>\n" + HelpText, 14);
            }
            try { Build(Body); }
            catch (Exception e) { Plugin.Err(GetType().Name + ".Build", e); UiKit.Label(Body, Loc.T("Fehler beim Aufbau: ", "Build error: ") + e.Message, 14); }
            if (scroll >= 0) Windows.RestoreScroll(this, scroll);
        }

        protected abstract void Build(RectTransform body);
        public virtual void Tick() { TickNotify(); }

        // Kurze Rückmeldung unten im Fenster
        Text _notify; float _notifyUntil;
        public void Notify(string msg, bool good = false)
        {
            if (string.IsNullOrEmpty(msg) || !IsOpen) return;
            if (!_notify)
            {
                var bg = UiKit.Box(Main, new Color(1f, 0.97f, 0.85f, 0.97f));
                var brt = (RectTransform)bg.transform;
                brt.anchorMin = new Vector2(0, 0); brt.anchorMax = new Vector2(1, 0); brt.pivot = new Vector2(0.5f, 0);
                brt.anchoredPosition = new Vector2(0, 14); brt.sizeDelta = new Vector2(-40, 34);
                _notify = UiKit.Label(bg.transform, "", 15, -1, TextAnchor.MiddleCenter);
                UiKit.Stretch(_notify.rectTransform, 8, 2, 8, 2);
            }
            _notify.transform.parent.gameObject.SetActive(true);
            _notify.transform.parent.SetAsLastSibling();
            _notify.text = (good ? "<color=#1E7B1E>" : "<color=#7A2E00>") + msg + "</color>";
            _notifyUntil = Time.unscaledTime + 5f;
        }
        void TickNotify()
        {
            if (_notify && _notify.transform.parent.gameObject.activeSelf && Time.unscaledTime > _notifyUntil) _notify.transform.parent.gameObject.SetActive(false);
        }
        /// <summary>Fehlertext (oder null = Erfolg) anzeigen und neu aufbauen.</summary>
        protected void Result(string err, string okMsg = null)
        {
            Rebuild();
            if (!string.IsNullOrEmpty(err)) Notify(err);
            else if (!string.IsNullOrEmpty(okMsg)) Notify(okMsg, true);
        }

        protected void TabBar(Transform parent, string[] names, Action<int> onSelect = null)
        {
            var row = UiKit.HBox(parent, 36, 4);
            float w = Math.Min(190, (Main.sizeDelta.x - 40) / Math.Max(1, names.Count(n => n != null)) - 4);
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i] == null) continue;      // Reiter in diesem Spielstand nicht vorhanden (seit 1.18.1)
                int idx = i;
                GameObject go;
                if (UiKit.TplTab) go = UnityEngine.Object.Instantiate(UiKit.TplTab, row, false);
                else go = UiKit.Button(row, names[i], null, w, 34).gameObject;
                go.name = "Tab" + i;
                var t = go.GetComponentInChildren<Text>(true); if (t) t.text = names[i];
                var img = go.GetComponent<Image>(); if (img) img.color = i == Tab ? UiKit.TabActive : Color.white;
                var b = go.GetComponent<Button>();
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(() => { G.Sound(3); Tab = idx; SetPref("tab", idx); onSelect?.Invoke(idx); Rebuild(); });
                UiKit.LE(go.transform, w, 34, 0, 0);
            }
        }

        // Hilfen für Formulare
        protected Text SliderRow(Transform parent, string label, float min, float max, float value, bool whole, Func<float, string> fmt, Action<float> onChange, float labelWidth = 230, float sliderWidth = 280)
        {
            var row = UiKit.HBox(parent, 28, 8);
            UiKit.Label(row, label, 14, labelWidth);
            Text val = null;
            UiKit.Slider(row, min, max, value, whole, v => { if (val) val.text = fmt(v); onChange?.Invoke(v); }, sliderWidth);
            val = UiKit.Label(row, fmt(value), 14, -1);
            return val;
        }

        /// <summary>Anklickbarer Spaltenkopf: Klick sortiert nach dieser Spalte, erneuter Klick dreht die Richtung (seit 1.8).</summary>
        protected void SortHead(Transform row, string text, float width, string table, int key, TextAnchor align = TextAnchor.MiddleLeft)
        {
            int cur = Pref("sort." + table, 0), dir = Pref("dir." + table, 0);
            bool on = Math.Abs(cur) == key;
            var cell = UiKit.Rect("Head", row);
            UiKit.LE(cell, width, 24, width < 0 ? 1 : 0, 0);
            var img = cell.gameObject.AddComponent<Image>(); img.color = on ? new Color(0.55f, 0.8f, 1f, 0.45f) : new Color(1, 1, 1, 0.01f);
            var b = cell.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => { G.Sound(3); if (on) SetPref("dir." + table, 1 - dir); else { SetPref("sort." + table, key); SetPref("dir." + table, 0); } Rebuild(); });
            var t = UiKit.Label(cell, "<b>" + text + "</b>" + (on ? (dir == 0 ? " ▼" : " ▲") : ""), 13, -1, align);
            UiKit.Stretch(t.rectTransform, 2, 0, 2, 0);
            UiKit.Tooltip(cell.gameObject, Loc.T("Klicken zum Sortieren", "Click to sort"));
        }

        /// <summary>Gewählte Sortierspalte und Richtung (true = absteigend).</summary>
        protected int SortKey(string table, int def, out bool desc) { int k = Pref("sort." + table, def); desc = Pref("dir." + table, 0) == 0; return k == 0 ? def : k; }

        protected static IEnumerable<T> Order<T, K>(IEnumerable<T> src, Func<T, K> key, bool desc) => desc ? src.OrderByDescending(key) : src.OrderBy(key);

        protected Dropdown DropRow(Transform parent, string label, IList<string> opts, int value, Action<int> onChange, float labelWidth = 230, float width = 280)
        {
            var row = UiKit.HBox(parent, 30, 8);
            UiKit.Label(row, label, 14, labelWidth);
            return UiKit.Dropdown(row, opts, value, onChange, width);
        }
    }

    /// <summary>Verwaltung aller Mod-Fenster.</summary>
    public static class Windows
    {
        static readonly List<ModWindow> _open = new List<ModWindow>();
        public static readonly StockWindow Stock = new StockWindow();
        public static readonly CompanyDetail Company = new CompanyDetail();
        public static readonly SubsWindow Subs = new SubsWindow();
        public static readonly OrderWindow Order = new OrderWindow();
        public static readonly FundingWindow Funding = new FundingWindow();
        public static readonly PassWindow Pass = new PassWindow();
        public static readonly CatalogWindow Catalog = new CatalogWindow();
        public static readonly TaxWindow Tax = new TaxWindow();
        public static readonly StaffWindow Staff = new StaffWindow();
        public static readonly EventDialog Dialog = new EventDialog();
        public static readonly CapitalWindow Capital = new CapitalWindow();
        public static readonly ProjectFinanceWindow ProjectFinance = new ProjectFinanceWindow();
        public static readonly RankingWindow Ranking = new RankingWindow();
        public static readonly BoardWindow Board = new BoardWindow();
        public static readonly StudiosWindow Studios = new StudiosWindow();
        public static readonly CalendarWindow Calendar = new CalendarWindow();
        public static readonly PlatformWindow Platforms = new PlatformWindow();
        public static readonly SeasonsWindow Seasons = new SeasonsWindow();
        public static readonly WorkforceWindow Workforce = new WorkforceWindow();
        public static readonly LegalWindow Legal = new LegalWindow();
        public static readonly ChipWindow Semi = new ChipWindow();
        public static readonly OutsourceWindow Out = new OutsourceWindow();
        public static readonly IndustryWindow Industry = new IndustryWindow();
        public static readonly FeatureWindow Features = new FeatureWindow();
        public static readonly DeptWindow Dept = new DeptWindow();
        public static readonly EsportWindow Esport = new EsportWindow();
        public static readonly MediaWindow Media = new MediaWindow();
        public static readonly CompassWindow Compass = new CompassWindow();
        public static readonly ExtraPlatWindow ExtraPlat = new ExtraPlatWindow();
        public static readonly OverviewWindow Overview = new OverviewWindow();
        public static readonly GameInfoWindow GameInfo = new GameInfoWindow();
        public static readonly SalesWindow Sales = new SalesWindow();
        public static readonly SubIpoWindow SubIpo = new SubIpoWindow();
        public static readonly TeamWindow DevTeams = new TeamWindow();
        public static readonly DiagnoseWindow Diagnose = new DiagnoseWindow();
        public static readonly BankWindow BankWin = new BankWindow();
        public static readonly ControllerWindow CtrlWin = new ControllerWindow();
        public static readonly FilmWindow FilmWin = new FilmWindow();
        public static readonly CineWindow CineWin = new CineWindow();
        public static readonly PublishingWindow Publishing = new PublishingWindow();
        public static readonly MagazineWindow Mags = new MagazineWindow();
        public static readonly SportWindow Sport = new SportWindow();
        public static readonly LocWindow Lang = new LocWindow();
        public static readonly MmoWindow Mmo = new MmoWindow();
        public static readonly F2pWindow F2P = new F2pWindow();

        static ModWindow _scrollWin; static float _scrollPos = -1; static int _scrollFrames;
        static float _tickTimer;

        public static bool AnyOpen => _open.Count > 0;

        public static void OnOpen(ModWindow w)
        {
            if (_open.Count == 0 && w.PausesGame) { try { G.Gui.OpenMenu(false); } catch { } }
            if (!_open.Contains(w)) _open.Add(w);
            MainBar.CloseDropdowns();
        }

        public static void OnClose(ModWindow w)
        {
            _open.Remove(w);
            if (_open.Count == 0 && w.PausesGame) { try { G.Gui.CloseMenu(); } catch { } }
        }

        public static void CloseAll() { foreach (var w in _open.ToList()) w.Close(); }

        public static void RestoreScroll(ModWindow w, float pos) { _scrollWin = w; _scrollPos = pos; _scrollFrames = 2; }

        public static void Reset() { _open.Clear(); }

        public static void Update()
        {
            if (_scrollFrames > 0 && _scrollWin != null && _scrollWin.IsOpen)
            {
                _scrollFrames--;
                if (_scrollFrames == 0) { var sr = _scrollWin.Body.GetComponentInChildren<ScrollRect>(); if (sr) sr.verticalNormalizedPosition = _scrollPos; }
            }
            // Entscheidungen anzeigen, sobald kein Menü offen ist
            if (!Dialog.IsOpen && G.Gui && !G.Gui.menuOpen && State.S != null && State.S.Decisions.Count > 0)
            {
                var d = Decisions.Next();
                if (d != null) Dialog.Show(d);
            }
            _tickTimer += Time.unscaledDeltaTime;
            if (_tickTimer > 0.5f)
            {
                _tickTimer = 0;
                foreach (var w in _open.ToList()) { try { w.Tick(); } catch (Exception e) { Plugin.Err("Tick", e); } }
            }
        }

        public static void RefreshOpen()
        {
            foreach (var w in _open.ToList()) if (w.AutoRefresh) w.Rebuild();
        }
    }

    /// <summary>Ereignisfenster für Entscheidungen.</summary>
    public class EventDialog : ModWindow
    {
        Decision _d;
        protected override Vector2 Size => new Vector2(720, 520);
        protected override string Title => _d != null ? _d.Title : "";
        protected override string IconName => "iconAchtung";
        public override bool AutoRefresh => false;

        public void Show(Decision d) { _d = d; Open(); G.Sound(27); }

        protected override void Build(RectTransform body)
        {
            if (_d == null) return;
            var scroll = UiKit.Scroll(body, out var content, 6);
            UiKit.Para(content, _d.Text, 16);
            UiKit.Space(content, -1, 10);
            for (int i = 0; i < _d.Options.Count; i++)
            {
                int idx = i;
                var row = UiKit.HBox(content, 36, 6, TextAnchor.MiddleCenter);
                UiKit.Button(row, _d.Options[i], () => { var d = _d; _d = null; Close(); Decisions.Resolve(d, idx); }, 560, 34);
            }
        }

        protected override void OnClosed()
        {
            // Schließen ohne Wahl: Entscheidung bleibt bestehen und erscheint später erneut.
        }
    }
}
