using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>
    /// Zwei neue Reiter in der unteren Leiste (rechts neben „Statistik“), geklont vom Statistik-Knopf
    /// inklusive Dropdown – öffnen die Mod-Fenster wie die Originalmenüs.
    /// </summary>
    public static class MainBar
    {
        class BarButton
        {
            public GameObject Go, Dropdown, Pressed;
        }

        static readonly List<BarButton> _buttons = new List<BarButton>();
        static Transform _bar;
        static bool _injected;

        public static void Reset() { _buttons.Clear(); _bar = null; _injected = false; }

        // Ursprüngliche Größe der Leiste (damit ein erneutes Einfügen sie nicht immer breiter macht)
        static Transform _baseBar; static Vector2 _baseSize, _basePos;

        /// <summary>Nach Laden/Neues Spiel: Reiter passend zu den Features des Spielstands neu aufbauen.</summary>
        public static void Rebuild() { _injected = false; }

        public static void SetVisible(bool v)
        {
            foreach (var b in _buttons) if (b.Go) b.Go.SetActive(v);
        }

        public static void EnsureInjected()
        {
            if (_injected && _bar && _buttons.All(b => b.Go)) { UpdatePressed(); return; }
            if (!G.Gui || !G.Gui.guiMainButtons_) return;
            _bar = G.Gui.guiMainButtons_.transform;
            var stat = _bar.Find("ButtonStatistics");
            if (!stat) { Plugin.Log.LogWarning("ButtonStatistics nicht gefunden – keine Leisten-Reiter."); _injected = true; return; }
            foreach (Transform ch in _bar.Cast<Transform>().ToList()) if (ch.name.StartsWith("RW_")) UnityEngine.Object.Destroy(ch.gameObject);
            _buttons.Clear();

            _buttons.Add(Create(stat, "RW_ButtonFinance", "iconAktien", Loc.T("Börse & Finanzen", "Stock market & finance"), new List<KeyValuePair<string, Action>>
            {
                new KeyValuePair<string, Action>(Loc.T("Aktienmarkt", "Stock market"), () => { Windows.Stock.SetTab(0); Windows.Stock.Open(); }),
                new KeyValuePair<string, Action>(Loc.T("Mein Depot", "My portfolio"), () => { Windows.Stock.SetTab(1); Windows.Stock.Open(); }),
                new KeyValuePair<string, Action>(Loc.T("Meine Firma an der Börse", "My company on the market"), () => { Windows.Stock.SetTab(2); Windows.Stock.Open(); }),
                new KeyValuePair<string, Action>(Loc.T("CEOs & Vorstände", "CEOs & boards"), () => { Windows.Stock.SetTab(3); Windows.Stock.Open(); }),
                new KeyValuePair<string, Action>(Loc.T("Prognose, Rating & Anleihen", "Guidance, rating & bonds"), () => Windows.Capital.Open()),
                new KeyValuePair<string, Action>(Loc.T("Finanzierungsrunden", "Funding rounds"), () => Windows.Funding.Open()),
                new KeyValuePair<string, Action>(Loc.T("Crowdfunding & Publishing", "Crowdfunding & publishing"), () => Windows.ProjectFinance.Open()),
                new KeyValuePair<string, Action>(Loc.T("Steuern", "Taxes"), () => Windows.Tax.Open()),
                new KeyValuePair<string, Action>(Loc.T("Branchenranking & Konjunktur", "Industry ranking & economy"), () => Windows.Ranking.Open()),
                new KeyValuePair<string, Action>(Loc.T("Wirtschaftsnachrichten", "Business news"), () => { Windows.Stock.SetTab(4); Windows.Stock.Open(); }),
            }));
            _buttons.Add(Create(stat, "RW_ButtonGroup", "iconTochterfirma", Loc.T("Konzern", "Group"), new List<KeyValuePair<string, Action>>
            {
                new KeyValuePair<string, Action>(Loc.T("Tochterfirmen-Aufträge", "Subsidiary orders"), () => Windows.Subs.Open()),
                new KeyValuePair<string, Action>(Loc.T("Studios gründen", "Found studios"), () => Windows.Studios.Open()),
                new KeyValuePair<string, Action>(Loc.T("Releasekalender", "Release calendar"), () => Windows.Calendar.Open()),
                new KeyValuePair<string, Action>(Loc.T("Vorstand & Führungskräfte", "Board & executives"), () => Windows.Board.Open()),
                new KeyValuePair<string, Action>(Loc.T("Gamepass-Lizenzen", "Game pass licensing"), () => Windows.Pass.Open()),
                new KeyValuePair<string, Action>(Loc.T("Plattform-Deals & Abodienste", "Platform deals & subscriptions"), () => Windows.Platforms.Open()),
                new KeyValuePair<string, Action>(Loc.T("Katalog & Updates", "Back catalogue & updates"), () => Windows.Catalog.Open()),
                new KeyValuePair<string, Action>(Loc.T("Live-Service & Seasons", "Live service & seasons"), () => Windows.Seasons.Open()),
                new KeyValuePair<string, Action>(Loc.T("Personal & Tarif", "Staff & wages"), () => Windows.Staff.Open()),
                new KeyValuePair<string, Action>(Loc.T("Belegschaft: Entlassungen, Remote, Beteiligung", "Workforce: layoffs, remote, equity"), () => Windows.Workforce.Open()),
                new KeyValuePair<string, Action>(Loc.T("Recht & Jugendschutz", "Legal & age ratings"), () => Windows.Legal.Open()),
                new KeyValuePair<string, Action>(Loc.T("Konzernabteilungen: Marketing & Recht", "Corporate departments: marketing & legal"), () => Windows.Dept.Open()),
                new KeyValuePair<string, Action>(Loc.T("Features dieses Spielstands", "Features of this save"), () => Windows.Features.Open()),
            }));
            if (Cfg.Chips.Value)
                _buttons.Add(Create(stat, "RW_ButtonChips", "iconHardwareCPU", Loc.T("Halbleiter", "Semiconductors"), new List<KeyValuePair<string, Action>>
                {
                    new KeyValuePair<string, Action>(Loc.T("Übersicht der Chipsparte", "Chip division overview"), () => { Windows.Semi.SetTab(0); Windows.Semi.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Meine Chips", "My chips"), () => { Windows.Semi.SetTab(1); Windows.Semi.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Neuer Chip-Entwurf", "New chip design"), () => { Windows.Semi.SetTab(2); Windows.Semi.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Fertigung & Fabriken", "Manufacturing & fabs"), () => { Windows.Semi.SetTab(3); Windows.Semi.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Absatz, Konsolen & Verträge", "Sales, consoles & contracts"), () => { Windows.Semi.SetTab(4); Windows.Semi.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Lizenzen", "Licensing"), () => { Windows.Semi.SetTab(5); Windows.Semi.Open(); }),
                }));

            if (Cfg.Outsourcing.Value)
                _buttons.Add(Create(stat, "RW_ButtonOutsource", "iconGrafikstudio", Loc.T("Auslagerung", "Outsourcing"), new List<KeyValuePair<string, Action>>
                {
                    new KeyValuePair<string, Action>(Loc.T("Übersicht & Kosten", "Overview & costs"), () => { Windows.Out.SetTab(0); Windows.Out.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Dienstleister-Markt", "Vendor market"), () => { Windows.Out.SetTab(1); Windows.Out.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Laufende Aufträge", "Running jobs"), () => { Windows.Out.SetTab(2); Windows.Out.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Server mieten & Live-Betrieb", "Rent servers & live ops"), () => { Windows.Out.SetTab(3); Windows.Out.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Tochterstudios helfen mit", "Subsidiaries help out"), () => { Windows.Out.SetTab(4); Windows.Out.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("IP-Aufträge an Fremdstudios", "IP deals with external studios"), () => { Windows.Out.SetTab(5); Windows.Out.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Support & Fanshop auslagern", "Outsource support & fan shop"), () => { Windows.Out.SetTab(6); Windows.Out.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Werbeagenturen", "Ad agencies"), () => { Windows.Out.SetTab(7); Windows.Out.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Alle Verträge steuern", "Manage all contracts"), () => { Windows.Out.SetTab(8); Windows.Out.Open(); }),
                }));

            if (Cfg.Stores.Value || Cfg.Fairs.Value || Cfg.Awards.Value || Cfg.Streamers.Value || Cfg.Auctions.Value || Cfg.ReviewBonus.Value || Cfg.SandboxKnowledge.Value)
                _buttons.Add(Create(stat, "RW_ButtonIndustry", "iconOnlineVertrieb", Loc.T("Branche", "Industry"), new List<KeyValuePair<string, Action>>
                {
                    new KeyValuePair<string, Action>(Loc.T("PC-Stores & Marktanteile", "PC stores & market shares"), () => { Windows.Industry.SetTab(0); Windows.Industry.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Meine Spiele in den Stores", "My games in the stores"), () => { Windows.Industry.SetTab(1); Windows.Industry.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Eigener Store", "Own store"), () => { Windows.Industry.SetTab(2); Windows.Industry.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Messen & Ankündigungen", "Fairs & announcements"), () => { Windows.Industry.SetTab(3); Windows.Industry.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Game Awards", "Game awards"), () => { Windows.Industry.SetTab(4); Windows.Industry.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Streamer & Let's Plays", "Streamers & let's plays"), () => { Windows.Industry.SetTab(5); Windows.Industry.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Insolvenzauktionen", "Insolvency auctions"), () => { Windows.Industry.SetTab(6); Windows.Industry.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Wertungsboni", "Rating bonuses"), () => { Windows.Industry.SetTab(7); Windows.Industry.Open(); }),
                }.Concat(Cfg.SandboxKnowledge.Value
                    ? new[] { new KeyValuePair<string, Action>(Loc.T("Genre-Kompass (Sandbox-Wissen)", "Genre compass (sandbox knowledge)"), () => Windows.Compass.Open()) }
                    : new KeyValuePair<string, Action>[0]).ToList()));

            if (Cfg.Esports.Value)
                _buttons.Add(Create(stat, "RW_ButtonEsport", "iconFanEvent_Meisterschaft", Loc.T("E-Sport", "Esports"), new List<KeyValuePair<string, Action>>
                {
                    new KeyValuePair<string, Action>(Loc.T("Übersicht & Weltmarkt", "Overview & world market"), () => { Windows.Esport.SetTab(0); Windows.Esport.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Turniere ausrichten", "Host tournaments"), () => { Windows.Esport.SetTab(1); Windows.Esport.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Ligen", "Leagues"), () => { Windows.Esport.SetTab(2); Windows.Esport.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Szene & Lizenzen", "Scene & licences"), () => { Windows.Esport.SetTab(3); Windows.Esport.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Eigenes Team", "Own team"), () => { Windows.Esport.SetTab(4); Windows.Esport.Open(); }),
                }));

            if (Cfg.Adaptations.Value || Cfg.ReviewsEA.Value || Cfg.AiTools.Value || Cfg.Conventions.Value)
                _buttons.Add(Create(stat, "RW_ButtonMedia", "iconFanEvent_Messe", Loc.T("Medien & Fans", "Media & fans"), new List<KeyValuePair<string, Action>>
                {
                    new KeyValuePair<string, Action>(Loc.T("Verfilmungen & Serien", "Film & TV adaptations"), () => { Windows.Media.SetTab(0); Windows.Media.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Reviews & Early Access", "Reviews & early access"), () => { Windows.Media.SetTab(1); Windows.Media.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("KI-Werkzeuge", "AI tools"), () => { Windows.Media.SetTab(2); Windows.Media.Open(); }),
                    new KeyValuePair<string, Action>(Loc.T("Fan-Convention", "Fan convention"), () => { Windows.Media.SetTab(3); Windows.Media.Open(); }),
                }));

            // Leiste verbreitern, linke Kante bleibt stehen
            var rt = (RectTransform)_bar;
            if (_baseBar != _bar) { _baseBar = _bar; _baseSize = rt.sizeDelta; _basePos = rt.anchoredPosition; }
            else { rt.sizeDelta = _baseSize; rt.anchoredPosition = _basePos; }
            float spacing = 0;
            var hl = _bar.GetComponent<HorizontalLayoutGroup>(); if (hl) spacing = hl.spacing;
            float add = _buttons.Count * (((RectTransform)stat).sizeDelta.x + spacing);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x + add, rt.sizeDelta.y);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x + add * rt.pivot.x, rt.anchoredPosition.y);
            // Trennlinie rechts nur am letzten Knopf
            var lineR = stat.Find("LineR");
            foreach (var b in _buttons) { var lr = b.Go.transform.Find("LineR"); if (lr) lr.gameObject.SetActive(false); }
            if (lineR) { lineR.gameObject.SetActive(false); var last = _buttons.Last().Go.transform.Find("LineR"); if (last) last.gameObject.SetActive(true); }
            _injected = true;
            Plugin.Log.LogInfo("Neue Reiter in der unteren Leiste eingefügt.");
        }

        static BarButton Create(Transform stat, string name, string icon, string tip, List<KeyValuePair<string, Action>> options)
        {
            var go = UnityEngine.Object.Instantiate(stat.gameObject, _bar, false);
            go.name = name;
            UiKit.Strip(go);
            // Die Vorlage (Statistik) hat das Kürzel F6 – sonst würden alle Kopien darauf reagieren.
            foreach (var tt in go.GetComponentsInChildren<tooltip>(true)) tt.shortcut = KeyCode.None;
            var bb = new BarButton { Go = go };
            var iconImg = go.transform.Find("IconStatictics")?.GetComponent<Image>();
            var sp = UiKit.Sprite(icon);
            if (iconImg && sp) iconImg.sprite = sp;
            bb.Pressed = go.transform.Find("PressedStatistics")?.gameObject;
            if (bb.Pressed) { bb.Pressed.SetActive(false); var pi = bb.Pressed.transform.Find("Icon")?.GetComponent<Image>(); if (pi && sp) pi.sprite = sp; }
            UiKit.Tooltip(go, tip);
            bb.Dropdown = go.transform.Find("DropdownStatistics")?.gameObject;
            if (bb.Dropdown)
            {
                bb.Dropdown.name = name + "_Dropdown";
                bb.Dropdown.SetActive(false);
                var title = bb.Dropdown.transform.Find("Title/TextTitle")?.GetComponent<Text>();
                if (title) title.text = tip;
                var ddBtn = bb.Dropdown.GetComponent<Button>(); if (ddBtn) ddBtn.onClick = new Button.ButtonClickedEvent();
                // Die Vorlage hat neun Einträge – weitere werden als Klon des letzten angehängt.
                int existing = 0;
                for (int i = 1; i <= 40; i++) { if (bb.Dropdown.transform.Find("Option" + i)) existing = i; else break; }
                if (existing > 0 && options.Count > existing)
                {
                    var last = bb.Dropdown.transform.Find("Option" + existing);
                    for (int i = existing + 1; i <= options.Count; i++)
                    {
                        var cl = UnityEngine.Object.Instantiate(last.gameObject, last.parent, false);
                        cl.name = "Option" + i;
                        cl.transform.SetSiblingIndex(last.GetSiblingIndex() + 1);
                        last = cl.transform;
                    }
                }
                for (int i = 1; i <= Math.Max(20, options.Count); i++)
                {
                    var opt = bb.Dropdown.transform.Find("Option" + i);
                    if (!opt) continue;
                    var lockT = opt.Find("Lock"); if (lockT) lockT.gameObject.SetActive(false);
                    if (i > options.Count) { opt.gameObject.SetActive(false); continue; }
                    opt.gameObject.SetActive(true);
                    var txt = opt.Find("Text")?.GetComponent<Text>(); if (txt) txt.text = options[i - 1].Key;
                    var ob = opt.GetComponent<Button>();
                    var action = options[i - 1].Value;
                    if (ob)
                    {
                        ob.onClick = new Button.ButtonClickedEvent();
                        ob.interactable = true;
                        ob.onClick.AddListener(() => { G.Sound(3); CloseDropdowns(); try { action(); } catch (Exception e) { Plugin.Err("Menü", e); } });
                    }
                }
            }
            if (bb.Dropdown) { try { FitWidth(bb.Dropdown, options.Select(o => o.Key).Concat(new[] { tip })); } catch (Exception e) { Plugin.Err("Menübreite", e); } }
            var btn = go.GetComponent<Button>();
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener(() => Toggle(bb));
            return bb;
        }

        /// <summary>Menü so breit machen, dass kein Eintrag verkleinert werden muss (Best Fit des Spiels).</summary>
        static void FitWidth(GameObject dd, IEnumerable<string> texts)
        {
            var rt = (RectTransform)dd.transform;
            var t = dd.transform.Find("Option1/Text")?.GetComponent<Text>();
            if (!t) return;
            var set = t.GetGenerationSettings(new Vector2(4000, 200));
            set.resizeTextForBestFit = false;
            set.fontSize = t.resizeTextForBestFit ? Math.Max(t.fontSize, t.resizeTextMaxSize) : t.fontSize;
            set.horizontalOverflow = HorizontalWrapMode.Overflow;
            set.scaleFactor = 1;
            var gen = new TextGenerator();
            float ppu = t.pixelsPerUnit > 0 ? t.pixelsPerUnit : 1;
            float max = texts.Where(s => !string.IsNullOrEmpty(s)).Select(s => gen.GetPreferredWidth(s, set) / ppu).DefaultIfEmpty(0).Max();
            var trt = t.rectTransform;
            float margin = trt.anchorMin.x == 0 && trt.anchorMax.x == 1 ? Math.Max(24, -trt.sizeDelta.x + 18) : 36;
            float need = Mathf.Min(560, max + margin);
            if (need <= rt.sizeDelta.x) return;
            rt.sizeDelta = new Vector2(need, rt.sizeDelta.y);
            foreach (Transform ch in dd.transform)
            {
                var crt = ch as RectTransform; if (!crt) continue;
                if (crt.anchorMin.x == crt.anchorMax.x) crt.sizeDelta = new Vector2(need, crt.sizeDelta.y);
                var le = ch.GetComponent<LayoutElement>();
                if (le) { if (le.preferredWidth > 0) le.preferredWidth = need; if (le.minWidth > 0) le.minWidth = need; }
            }
        }

        /// <summary>Breitere Menüs am Bildschirmrand nach innen schieben.</summary>
        static void KeepOnScreen(GameObject dd)
        {
            var rt = dd.transform as RectTransform; var canvas = UiKit.Canvas as RectTransform;
            if (!rt || !canvas) return;
            Canvas.ForceUpdateCanvases();
            var c = new Vector3[4]; var s = new Vector3[4];
            rt.GetWorldCorners(c); canvas.GetWorldCorners(s);
            float right = c[2].x - s[2].x, left = s[0].x - c[0].x;
            if (right > 0) rt.position -= new Vector3(right + 4, 0, 0);
            else if (left > 0) rt.position += new Vector3(left + 4, 0, 0);
        }

        static void Toggle(BarButton bb)
        {
            if (!bb.Dropdown) return;
            G.Sound(5);
            bool wasOpen = bb.Dropdown.activeSelf;
            try { G.Gui.guiMainButtons_.CloseAllDropdowns(); G.Gui.CloseAllRoomButtons(); } catch { }
            CloseDropdowns();
            bb.Dropdown.SetActive(!wasOpen);
            if (!wasOpen) { try { KeepOnScreen(bb.Dropdown); } catch { } }
            try
            {
                if (!wasOpen) G.M.PauseGame(G.Settings.pauseUI);
                else G.M.PauseGame(false);
            }
            catch { }
            UpdatePressed();
        }

        public static void CloseDropdowns()
        {
            foreach (var b in _buttons) if (b.Dropdown && b.Dropdown.activeSelf) b.Dropdown.SetActive(false);
            UpdatePressed();
        }

        static void UpdatePressed()
        {
            bool any = false;
            foreach (var b in _buttons)
            {
                if (!b.Go) continue;
                bool open = b.Dropdown && b.Dropdown.activeSelf;
                any |= open;
                if (b.Pressed && b.Pressed.activeSelf != open) b.Pressed.SetActive(open);
            }
            // Klick ins Leere schließt das Dropdown (wie im Spiel)
            if (any && Input.GetMouseButtonDown(0))
            {
                try
                {
                    if (!G.Gui.IsMouseOverGUI()) { CloseDropdowns(); G.M.PauseGame(false); }
                }
                catch { }
            }
        }
    }
}
