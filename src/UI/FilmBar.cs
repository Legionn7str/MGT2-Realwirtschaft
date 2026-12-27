using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>
    /// Filmleiste am linken Rand (seit 1.19.3), das Gegenstück zu den Spielkarten rechts: eine Karte je Film und Serie, die gerade
    /// gedreht wird oder läuft. Die Karten sind Kopien der Spielkarte des Spiels (gameTab) ohne deren Logik; Größen und Abstände
    /// stammen aus der Szene des Spiels. Die Leiste liegt unter den Menüs, damit Bau- und Personalmenüs links bedienbar bleiben.
    /// </summary>
    public static class FilmBar
    {
        const float ColW = 244, CardW = 220, Gap = 15, PadTop = 12, TopY = 26, BottomY = 165, SideX = 259;
        const float SmallH = 34, TinyH = 21;      // eingeklappt, mit und ohne Zahlenzeile – wie bei den Spielkarten
        static readonly int[] LeftMenus = { 0, 15, 19, 20, 428, 429 };      // Umstellen, Personal, Raum bauen, Einrichten, Raum kopieren/verschieben

        class Card
        {
            public int Id; public string Sig = ""; public float H;
            public RectTransform Rt; public Button Btn; public GameObject Full, Infos, Work, Charts; public Image Toggle, Icon, Fill;
            public Text Name, Phase, L1, V1, L2, V2, W1, W2, WV, M1, MV1, M2, MV2, Rank, Weeks, Critics, Audience;
            public GameObject RankGo; public Image[] Bars;
        }

        static RectTransform _root, _view, _content;
        static GameObject _tpl, _all, _partner, _hide, _show;
        static Sprite _open, _closed;
        static readonly List<Card> _cards = new List<Card>();
        static object _state; static float _timer; static bool _has, _failed, _dirty; static float _sizeH;
        static bool _allOpen;                     // nächster Klick auf „alle“: aufklappen

        static FilmState F => Film.F;
        static CultureInfo Ci => Loc.De ? CultureInfo.GetCultureInfo("de-DE") : CultureInfo.GetCultureInfo("en-US");

        public static void Reset()
        {
            _root = _view = _content = null; _tpl = _all = _partner = _hide = _show = null; _cards.Clear();
            _state = null; _has = _failed = false; _timer = 99;
        }

        public static void Hide() { if (_root && _root.gameObject.activeSelf) { _root.gameObject.SetActive(false); ShiftNews(0); } }

        // ================================================================== Takt
        public static void Tick()
        {
            if (_failed || !UiKit.Ready || !UiKit.Canvas) return;
            if (!Cfg.Adaptations.Value || F == null || Adaptations.M == null) { Hide(); return; }
            _timer += Time.unscaledDeltaTime;
            if (_timer > 0.5f || _dirty) { _timer = 0; _dirty = false; Refresh(); }
            if (!_root) return;
            bool on = _has && GameBarOn() && !LeftMenuOpen();
            if (_root.gameObject.activeSelf != on) _root.gameObject.SetActive(on);
            ShiftNews(!_has ? 0 : F.BarOff ? 38 : SideX + 18);
            if (on) foreach (var c in _cards) { bool free = !G.Gui.menuOpen; if (c.Btn.interactable != free) c.Btn.interactable = free; }
        }

        static GameObject GuiObj(int i) { var u = G.Gui.uiObjects; return u != null && i < u.Length ? u[i] : null; }
        /// <summary>Blendet das Spiel seine eigene Leiste aus (Foto, Hauptmenü), verschwindet auch diese.</summary>
        static bool GameBarOn() { var g = GuiObj(167); return !g || g.activeSelf; }
        static bool LeftMenuOpen() { foreach (int i in LeftMenus) { var g = GuiObj(i); if (g && g.activeSelf) return true; } return false; }

        /// <summary>Raum-Meldungen und Top 10 des Spiels sitzen oben links; sie rücken neben die Leiste.</summary>
        static void ShiftNews(float x)
        {
            var g = G.Gui ? GuiObj(166) : null; if (!g || !(g.transform is RectTransform t)) return;
            if (Mathf.Abs(t.anchoredPosition.x - x) > 0.5f) t.anchoredPosition = new Vector2(x, t.anchoredPosition.y);
        }

        static bool Shown(Adaptation a) => a.Status == 1 || a.Status == 2 && a.InRun;

        static void Refresh()
        {
            if (!ReferenceEquals(_state, F)) { foreach (var c in _cards) if (c.Rt) UnityEngine.Object.Destroy(c.Rt.gameObject); _cards.Clear(); _state = F; }
            // Was läuft, steht oben; danach die Produktionen nach Starttermin. Eigene vor Partnerfilmen.
            var all = Adaptations.All.Where(Shown).ToList();
            bool partners = all.Any(a => !a.Own);
            var list = all.Where(a => a.Own || !F.BarOwnOnly).OrderBy(a => a.InRun ? 0 : 1).ThenBy(a => a.Own ? 0 : 1).ThenBy(a => a.InRun ? -a.ReleaseWeek : a.ReleaseWeek).ThenBy(a => a.Id).ToList();
            _has = all.Count > 0;
            if (!_has && !_root) return;
            if (!_root && !Build()) { _failed = true; return; }

            bool off = F.BarOff, moved = false;
            Set(_view.gameObject, !off); Set(_all, !off && list.Count > 0); Set(_hide, !off); Set(_partner, !off && partners && (F.BarOwnOnly || all.Any(a => a.Own))); Set(_show, off);
            if (off) { UiKit.Tooltip(_show, Loc.T($"Filmleiste einblenden ({list.Count})", $"Show the film bar ({list.Count})")); return; }
            _partner.transform.Find("Icon").GetComponent<Image>().color = new Color(1, 1, 1, F.BarOwnOnly ? 0.35f : 1);

            foreach (var c in _cards.Where(c => list.All(a => a.Id != c.Id)).ToList()) { if (c.Rt) UnityEngine.Object.Destroy(c.Rt.gameObject); _cards.Remove(c); moved = true; }
            for (int i = 0; i < list.Count; i++)
            {
                int at = _cards.FindIndex(c => c.Id == list[i].Id);
                Card card = at >= 0 ? _cards[at] : Make(list[i].Id);
                if (at != i) { if (at >= 0) _cards.RemoveAt(at); _cards.Insert(i, card); moved = true; }
                float h = card.H; string sig = Sig(list[i]);
                if (sig != card.Sig)
                {
                    card.Sig = sig;      // auch nach einem Fehler: nächster Versuch erst, wenn sich etwas ändert
                    try { Fill(card, list[i]); } catch (Exception e) { Plugin.Err("Filmkarte " + list[i].Id, e); if (card.H <= 0) card.H = SmallH; }
                }
                moved |= h != card.H;
            }
            float full = ((RectTransform)UiKit.Canvas).rect.height;
            if (moved || full != _sizeH) { _sizeH = full; Arrange(); }
        }

        static void Set(GameObject g, bool on) { if (g && g.activeSelf != on) g.SetActive(on); }

        static void Arrange()
        {
            float y = PadTop;
            foreach (var c in _cards) { c.Rt.anchoredPosition = new Vector2((ColW - CardW) / 2, -y); c.Rt.sizeDelta = new Vector2(CardW, c.H); y += c.H + Gap; }
            y = Math.Max(0, y - Gap + 6);
            _content.sizeDelta = new Vector2(0, y);
            // Nur so hoch wie nötig: Der freie Platz darunter gehört weiter dem Spielfeld (Klicken, Zoomen)
            _view.sizeDelta = new Vector2(ColW, Math.Min(y, Math.Max(120, _sizeH - TopY - BottomY)));
        }

        // ================================================================== Aufbau
        static bool Build()
        {
            _tpl = MakeTemplate();
            if (!_tpl) { Plugin.Log.LogWarning("Filmleiste: Spielkarte nicht gefunden, Leiste bleibt aus."); return false; }
            _root = UiKit.Rect("RW_FilmBar", UiKit.Canvas); UiKit.Stretch(_root);
            var news = GuiObj(166);
            _root.SetSiblingIndex(news && news.transform.parent == UiKit.Canvas ? news.transform.GetSiblingIndex() + 1 : 0);

            _view = UiKit.Rect("View", _root);
            _view.anchorMin = _view.anchorMax = _view.pivot = new Vector2(0, 1); _view.anchoredPosition = new Vector2(0, -TopY); _view.sizeDelta = new Vector2(ColW, 200);
            _view.gameObject.AddComponent<RectMask2D>();
            _content = UiKit.Rect("Content", _view);
            _content.anchorMin = new Vector2(0, 1); _content.anchorMax = new Vector2(1, 1); _content.pivot = new Vector2(0, 1); _content.anchoredPosition = Vector2.zero;
            var sr = _view.gameObject.AddComponent<ScrollRect>();
            sr.viewport = _view; sr.content = _content; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40;

            _all = Side("RW_FilmBarAll", null, new Vector2(SideX, -TopY - 16), Loc.T("Alle Karten ein- oder ausklappen", "Fold or unfold all cards"), ToggleAll);
            _hide = Side("RW_FilmBarHide", _open, new Vector2(SideX, -TopY - 50), Loc.T("Filmleiste ausblenden", "Hide the film bar"), () => F.BarOff = true);
            _partner = Side("RW_FilmBarPartner", UiKit.Sprite("iconPublisher"), new Vector2(SideX, -TopY - 84), Loc.T("Filme deiner Partner zeigen oder ausblenden (Verfilmungen in Lizenz)", "Show or hide your partners' films (licensed adaptations)"), () => F.BarOwnOnly = !F.BarOwnOnly);
            _show = Side("RW_FilmBarShow", UiKit.Sprite("iconLizenzMovie") ?? UiKit.Sprite("iconMoCap1"), new Vector2(19, -TopY - 16), " ", () => F.BarOff = false);
            _sizeH = 0;
            Plugin.Log.LogInfo("Filmleiste am linken Rand eingefügt.");
            return true;
        }

        /// <summary>Runder Knopf wie rechts neben den Spielkarten.</summary>
        static GameObject Side(string name, Sprite icon, Vector2 pos, string tip, Action click)
        {
            var src = UiKit.Canvas.Find("GUI_GamesGroup/ButtonOpenCloseAll");
            GameObject go;
            if (src) { go = UnityEngine.Object.Instantiate(src.gameObject, _root, false); UiKit.Strip(go); }
            else go = UiKit.Button(_root, "", null, 30, 30).gameObject;
            go.name = name; go.SetActive(true);
            foreach (var tt in go.GetComponentsInChildren<tooltip>(true)) tt.shortcut = KeyCode.None;
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(30, 30);
            var ic = go.transform.Find("Icon")?.GetComponent<Image>();
            if (!ic) { ic = UiKit.Icon(go.transform, icon, 22); var irt = ic.rectTransform; irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f); irt.anchoredPosition = Vector2.zero; irt.sizeDelta = new Vector2(22, 22); }
            else if (icon) { ic.sprite = icon; ic.preserveAspect = true; ic.color = Color.white; }      // die Pfeile der Vorlage sind dunkel eingefärbt
            var b = go.GetComponent<Button>(); b.onClick = new Button.ButtonClickedEvent(); b.interactable = true;
            b.onClick.AddListener(() => { G.Sound(3); try { click(); } catch (Exception e) { Plugin.Err("Filmleiste", e); } _dirty = true; });
            UiKit.Tooltip(go, tip);
            return go;
        }

        static void ToggleAll()
        {
            var l = Adaptations.All.Where(Shown).ToList();
            // Ist noch etwas offen, klappt der Knopf alles zu, sonst alles auf
            bool close = l.Any(a => !a.TabMin); foreach (var a in l) a.TabMin = close;
        }

        /// <summary>Spielkarte des Spiels einmal umbauen: nicht gebrauchte Blöcke weg, Zeilen neu aufteilen.</summary>
        static GameObject MakeTemplate()
        {
            var pre = G.Gui.uiPrefabs; var src = pre != null && pre.Length > 11 ? pre[11] : null;
            var gt = src ? src.GetComponent<gameTab>() : null;
            if (!gt || gt.uiSprites == null || gt.uiSprites.Length < 2) return null;
            _open = gt.uiSprites[0]; _closed = gt.uiSprites[1];
            var go = UiKit.Template(src, "RW_FilmCard"); if (!go) return null;
            var t = go.transform; var full = t.Find("PanelFull"); if (!full) return null;
            foreach (string n in new[] { "BGProduction", "BGAktiveSpielerF2P", "BGInAppPurchase", "BGReleaseDate", "Umsatz", "BGData/IconLicence", "BGData/IconGenre", "BGData/IconGameSize", "BGData/Schublade", "BGCharts/PanelChartsOnline", "BGAbos/MMOAbnutzungFill" }) Kill(full.Find(n));
            var ip = full.Find("BGData/IconPanel"); if (ip) foreach (Transform ch in ip.Cast<Transform>().ToList()) if (ch.name != "IconGameTyp") Kill(ch);
            string[] need = { "BGData/IconPanel/IconGameTyp", "BGData/TextGesamt", "BGData/NumGesamt", "BGData/TextWoche", "BGData/NumWoche", "BGInfos/IconWeekCharts/NumWeekCharts", "BGInfos/IconTime/NumTime", "BGInfos/IconHype/NumHype", "BGInfos/IconIP/NumIP",
                "BGAbos/TextInteresse", "BGAbos/MMOInteresseBG", "BGAbos/MMOInteresseFill", "BGAbos/TextAbos", "BGAbos/NumAbos", "BGCharts/PanelCharts", "BGAutomat/TexArcadeBestellungen", "BGAutomat/NumArcadeBestellungen", "BGAutomat/TexArcadeStornierungen", "BGAutomat/NumArcadeStornierungen" };
            foreach (string n in need) if (!full.Find(n)) { Plugin.Log.LogWarning("Filmleiste: „" + n + "“ fehlt in der Spielkarte."); return null; }
            if (!t.Find("TextName") || !t.Find("ButtonOpenClose")) return null;

            // Oberste Zeile: Symbol und Stand („Im Kino, Woche 3“)
            var ph = UnityEngine.Object.Instantiate(full.Find("BGData/TextGesamt").gameObject, full.Find("BGData"), false); ph.name = "TextPhase";
            var prt = (RectTransform)ph.transform; prt.anchoredPosition = new Vector2(114.6f, -12.6f); prt.sizeDelta = new Vector2(171.2f, 20);
            var pt = ph.GetComponent<Text>(); pt.alignment = TextAnchor.MiddleLeft; pt.fontStyle = FontStyle.Bold;
            Cols(full, "BGData/TextGesamt", "BGData/NumGesamt", 82); Cols(full, "BGData/TextWoche", "BGData/NumWoche", 82);
            Cols(full, "BGAutomat/TexArcadeBestellungen", "BGAutomat/NumArcadeBestellungen", 94); Cols(full, "BGAutomat/TexArcadeStornierungen", "BGAutomat/NumArcadeStornierungen", 94);
            Cols(full, "BGAbos/TextAbos", "BGAbos/NumAbos", 82);
            // Kritik und Publikum statt Hype und Markenpunkte: Das Herz wandert zum Publikum
            var heart = full.Find("BGInfos/IconHype").GetComponent<Image>(); var last = full.Find("BGInfos/IconIP").GetComponent<Image>(); var rev = UiKit.Sprite("iconReview");
            last.sprite = heart.sprite; if (rev) heart.sprite = rev;
            UiKit.Tooltip(full.Find("BGInfos/IconWeekCharts").gameObject, Loc.T("Platz in den Kinocharts", "Rank at the box office"));
            UiKit.Tooltip(full.Find("BGInfos/IconTime").gameObject, Loc.T("Wochen seit dem Start", "Weeks since release"));
            UiKit.Tooltip(heart.gameObject, Loc.T("Kritik in Prozent", "Critics in percent"));
            UiKit.Tooltip(last.gameObject, Loc.T("Publikum in Prozent", "Audience in percent"));
            foreach (string n in new[] { "BGAutomat", "BGAbos", "BGAbos/MMOInteresseBG" }) { var tt = full.Find(n).GetComponent<tooltip>(); if (tt) UnityEngine.Object.DestroyImmediate(tt); }
            // Reihenfolge: Stand, Werte, Fortschritt, Wochenverlauf, Geld
            int k = 0; foreach (string n in new[] { "BGData", "BGInfos", "BGAbos", "BGCharts", "BGAutomat" }) { var b = full.Find(n); b.SetSiblingIndex(k++); b.gameObject.SetActive(true); }
            foreach (var x in go.GetComponentsInChildren<Text>(true)) x.supportRichText = true;
            foreach (var b in go.GetComponentsInChildren<Button>(true)) b.onClick = new Button.ButtonClickedEvent();
            var rt = (RectTransform)t; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            return go;
        }

        static void Kill(Transform t) { if (t) UnityEngine.Object.DestroyImmediate(t.gameObject); }

        /// <summary>Zeile neu aufteilen: Beschriftung bis zur Marke, der Wert bekommt den Rest.</summary>
        static void Cols(Transform full, string label, string value, float split)
        {
            const float l = 5.2f, r = 200.2f;
            var a = (RectTransform)full.Find(label); var b = (RectTransform)full.Find(value);
            a.anchoredPosition = new Vector2((l + split) / 2, a.anchoredPosition.y); a.sizeDelta = new Vector2(split - l, a.sizeDelta.y);
            b.anchoredPosition = new Vector2((split + r) / 2, b.anchoredPosition.y); b.sizeDelta = new Vector2(r - split, b.sizeDelta.y);
        }

        static Card Make(int id)
        {
            var go = UnityEngine.Object.Instantiate(_tpl, _content, false); go.name = "RW_Film_" + id; go.SetActive(true);
            var t = go.transform; var full = t.Find("PanelFull");
            Text T(string p) => full.Find(p).GetComponent<Text>();
            var c = new Card
            {
                Id = id, Rt = (RectTransform)t, Btn = go.GetComponent<Button>(), Full = full.gameObject, Toggle = t.Find("ButtonOpenClose").GetComponent<Image>(), Name = t.Find("TextName").GetComponent<Text>(),
                Infos = full.Find("BGInfos").gameObject, Work = full.Find("BGAbos").gameObject, Charts = full.Find("BGCharts").gameObject, Icon = full.Find("BGData/IconPanel/IconGameTyp").GetComponent<Image>(),
                Phase = T("BGData/TextPhase"), L1 = T("BGData/TextGesamt"), V1 = T("BGData/NumGesamt"), L2 = T("BGData/TextWoche"), V2 = T("BGData/NumWoche"),
                RankGo = full.Find("BGInfos/IconWeekCharts").gameObject, Rank = T("BGInfos/IconWeekCharts/NumWeekCharts"), Weeks = T("BGInfos/IconTime/NumTime"), Critics = T("BGInfos/IconHype/NumHype"), Audience = T("BGInfos/IconIP/NumIP"),
                W1 = T("BGAbos/TextInteresse"), Fill = full.Find("BGAbos/MMOInteresseFill").GetComponent<Image>(), W2 = T("BGAbos/TextAbos"), WV = T("BGAbos/NumAbos"),
                M1 = T("BGAutomat/TexArcadeBestellungen"), MV1 = T("BGAutomat/NumArcadeBestellungen"), M2 = T("BGAutomat/TexArcadeStornierungen"), MV2 = T("BGAutomat/NumArcadeStornierungen"),
                Bars = full.Find("BGCharts/PanelCharts").Cast<Transform>().Select(x => x.GetComponent<Image>()).Where(x => x).ToArray(),
            };
            c.MV2.color = c.MV1.color;      // die Vorlage färbt Stornierungen rot
            c.Btn.onClick.AddListener(() => { G.Sound(3); try { Click(id); } catch (Exception e) { Plugin.Err("Filmleiste", e); } });
            t.Find("ButtonOpenClose").GetComponent<Button>().onClick.AddListener(() => { G.Sound(3); var a = Adaptations.Get(id); if (a != null) a.TabMin = !a.TabMin; _dirty = true; });
            return c;
        }

        static void Click(int id)
        {
            var a = Adaptations.Get(id); if (a == null) return;
            if (a.Own && Cinema.Ext) Windows.CineWin.ShowFilm(id);
            else { Windows.FilmWin.SetTab(0); Windows.FilmWin.Open(); }
        }

        // ================================================================== Inhalt
        /// <summary>Ändert sich hier nichts, bleibt die Karte, wie sie ist.</summary>
        static string Sig(Adaptation a) => string.Join("|", G.Now, a.Status, a.InRun, a.Title, a.ReleaseWeek, (long)a.Income, (long)a.Spent, a.TabMin, a.Screens.Count, a.Tweaks.Count, a.Fixes.Count, a.Campaign, a.Own && CineWindow.Waiting(a), G.Settings && G.Settings.gameTabData);

        static string Col(string hex, string s) => "<color=" + hex + ">" + s + "</color>";
        static string Money(double v) => G.Colored(G.MoneyShort(v), v);
        static string Views(double v) => G.Num(v) + Loc.T(" Std.", " h");

        /// <summary>Kurze Spanne in einer Einheit: „-3,2 bis 25 Mio.“</summary>
        static string Span(double lo, double hi)
        {
            double m = Math.Max(Math.Abs(lo), Math.Abs(hi)); bool bn = m >= 1e9; double u = bn ? 1e9 : 1e6;
            string N(double v) => G.Colored((v / u).ToString(Math.Abs(v / u) >= 10 ? "0" : "0.#", Ci), v);
            return N(lo) + Loc.T(" bis ", " to ") + N(hi) + (bn ? Loc.T(" Mrd.", "B") : Loc.T(" Mio.", "M"));
        }

        static void Fill(Card c, Adaptation a)
        {
            bool film = Adaptations.IsFilm(a), run = a.InRun, tiny = G.Settings && G.Settings.gameTabData;
            string title = Cinema.ShortTitle(a) + (a.Season > 1 ? Loc.T($" (St. {a.Season})", $" (S{a.Season})") : "");
            c.Toggle.sprite = a.TabMin ? _closed : _open;
            Set(c.Full, !a.TabMin);
            var nrt = c.Name.rectTransform; float nh = a.TabMin && !tiny ? 34 : 20;
            nrt.sizeDelta = new Vector2(nrt.sizeDelta.x, nh); nrt.anchoredPosition = new Vector2(nrt.anchoredPosition.x, 0.4f - nh / 2);
            double p = Cinema.Progress(a), now = CineWindow.Profit(a), end = now;
            var due = run && a.Own ? Adaptations.Pending(a) : null; if (due != null) end += due.Sum(d => d.Mine);
            var f = !run && a.Own && Cinema.Ext ? Cinema.PredictRun(a) : null;
            bool wait = a.Own && !run && CineWindow.Waiting(a);
            int left = Math.Max(0, a.ReleaseWeek - G.Now), rank = run && film ? Film.Rank(a.Id) : -1;
            string phase = Cinema.PhaseName(a);
            UiKit.Tooltip(c.Rt.gameObject, TipFor(a, f, run ? null : $"{phase} {p * 100:0} %"));

            if (a.TabMin)
            {
                c.H = tiny ? TinyH : SmallH;
                string bar = Col("black", "|"), l2;
                if (run) l2 = Col("#2980B9", film ? G.MoneyShort(a.WeekGross) : Views(a.WeekViews)) + bar + (rank > 0 ? Col("magenta", "#" + rank) + bar : "") + Money(end);
                else l2 = Col("#2980B9", $"{p * 100:0} %") + bar + (wait ? Tbl.Red(Loc.T("Entscheidung!", "decide!")) : G.MonthYear(a.ReleaseWeek)) + (f != null ? bar + Money(f.PMid) : "");
                c.Name.text = tiny ? title : title + "\n" + l2;
                return;
            }

            c.Name.text = title;
            var icon = UiKit.Sprite(film ? "iconLizenzMovie" : "iconMAR_TV"); if (icon) { c.Icon.sprite = icon; c.Icon.preserveAspect = true; }
            Set(c.Infos, run); Set(c.Charts, run); Set(c.Work, !run);
            if (run)
            {
                int ep = Math.Min(a.Episodes, a.RunWeek + 1);
                c.Phase.text = film ? Loc.T($"Im Kino, Woche {a.RunWeek + 1}", $"In cinemas, week {a.RunWeek + 1}") : a.Binge ? Loc.T($"Läuft, Woche {a.RunWeek + 1}", $"Running, week {a.RunWeek + 1}") : Loc.T($"Folge {ep} von {a.Episodes}", $"Episode {ep} of {a.Episodes}");
                c.L1.text = film ? Loc.T("Einspiel", "Gross") : Loc.T("Gesehen", "Watched"); c.V1.text = film ? G.MoneyShort(a.Gross) : Views(a.Viewers);
                c.L2.text = Loc.T("Woche", "Week"); c.V2.text = film ? G.MoneyShort(a.WeekGross) : Views(a.WeekViews);
                Set(c.RankGo, rank > 0); c.Rank.text = rank.ToString(); c.Weeks.text = (a.RunWeek + 1).ToString();
                c.Critics.text = a.Quality >= 0 ? a.Quality.ToString("0") : "–"; c.Audience.text = a.Audience >= 0 ? a.Audience.ToString("0") : "–";
                // Wie bei den Spielen: die neueste Woche steht rechts
                var h = Adaptations.WeekHistory(a); double max = Math.Max(1, h.Count > 0 ? h.Skip(Math.Max(0, h.Count - c.Bars.Length)).Max() : 1);
                for (int i = 0; i < c.Bars.Length; i++) { int w = h.Count - c.Bars.Length + i; c.Bars[i].fillAmount = w >= 0 ? (float)(h[w] / max) : 0; }
                if (a.Own) { c.M1.text = Loc.T("Ergebnis jetzt", "Result now"); c.MV1.text = Money(now); c.M2.text = Loc.T("Am Ende etwa", "In the end"); c.MV2.text = Money(end); }
                else { c.M1.text = Loc.T("Partner", "Partner"); c.MV1.text = a.Partner; c.M2.text = Loc.T("Für dich", "For you"); c.MV2.text = Money(now); }
                c.H = Height(55, 25, 73, 32);
            }
            else
            {
                c.Phase.text = wait ? Tbl.Red(Loc.T("Entscheidung wartet", "Decision pending")) : phase;
                c.L1.text = film ? Loc.T("Kinostart", "Release") : Loc.T("Sendestart", "Premiere"); c.V1.text = G.MonthYear(a.ReleaseWeek);
                c.L2.text = Loc.T("Noch", "Left"); c.V2.text = left == 1 ? Loc.T("1 Woche", "1 week") : Loc.T($"{left} Wochen", $"{left} weeks");
                c.W1.text = Loc.T("Fortschritt", "Progress"); c.Fill.fillAmount = (float)p;
                if (f != null)
                {
                    c.W2.text = Loc.T("Bezahlt", "Paid"); c.WV.text = G.MoneyShort(a.Spent);
                    c.M1.text = Loc.T("Kritik etwa", "Critics"); c.MV1.text = $"{f.QLow:0}–{f.QHigh:0} %"; c.M2.text = Loc.T("Ergebnis etwa", "Result"); c.MV2.text = Span(f.PLow, f.PHigh);
                }
                else
                {
                    c.W2.text = Loc.T("Budget", "Budget"); c.WV.text = G.MoneyShort(a.Budget);
                    c.M1.text = a.Own ? "Studio" : Loc.T("Partner", "Partner"); c.MV1.text = a.Partner; c.M2.text = Loc.T("Für dich", "For you"); c.MV2.text = Money(now);
                }
                c.H = Height(55, 32, 32);
            }
        }

        /// <summary>Kartenhöhe wie im Spiel: 22 für den Titel, 5 Abstand nach jedem Block.</summary>
        static float Height(params float[] blocks) => 22 + blocks.Sum(b => b + 5) + 1;

        static string TipFor(Adaptation a, Cinema.Forecast f, string stand)
        {
            var l = new List<string> { "<b>" + a.Title + "</b>", (a.Genre >= 0 ? Cinema.GenreName(a.Genre) + " · " : "") + Adaptations.FormatName(a.Format) + " · Budget " + G.MoneyShort(a.Budget) + (a.Own ? a.SoldTo != "" ? " · " + a.SoldTo : "" : " · " + a.Partner) };
            if (stand != null) l.Add(Loc.T("Stand: ", "Status: ") + stand);
            if (Film.Tal(a.Director) != null) l.Add(Film.RoleName(0, a.Format >= 2) + ": " + Film.TalName(a.Director));
            var leads = Cinema.CastOf(a).Where(x => x.Kind == 0 && Film.Tal(x.Id) != null).Select(x => Film.TalName(x.Id)).Take(4).ToList();
            if (leads.Count > 0) l.Add(Loc.T("Hauptrollen: ", "Leads: ") + string.Join(", ", leads));
            if (f != null) l.Add(Loc.T($"Kritik etwa {f.QMid:0} %, Ergebnis etwa ", $"Critics about {f.QMid:0}%, result about ") + G.MoneyShort(f.PMid) + Loc.T(" (mit Kino, Heimkino und TV)", " (cinemas, home video and TV)"));
            if (a.InRun && a.Own) l.Add("\n" + CineWindow.DueTip(a));
            l.Add("\n<i>" + (a.Own ? a.InRun ? Loc.T("Klicken: Film ansehen", "Click: view the film") : Loc.T("Klicken: Projekt öffnen", "Click: open the project") : Loc.T("Klicken: Verfilmungen durch Partner", "Click: adaptations by partners")) + "</i>");
            return string.Join("\n", l);
        }
    }
}
