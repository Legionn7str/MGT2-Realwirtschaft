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
            public GameObject Go, Dropdown, Pressed, Badge;
            public Text BadgeText;
            public string Key;
            public int Shown = -1;
            /// <summary>Menüeinträge mit Link und rotem Punkt (seit 1.9).</summary>
            public List<EntryDot> Dots = new List<EntryDot>();
        }

        class EntryDot { public string Key; public GameObject Dot; public Text Text; public int Shown = -1; }

        class BarDef { public string Key, Name, Icon, Title; public List<KeyValuePair<string, Action>> Items; }

        static KeyValuePair<string, Action> E(string de, string en, Action a) => new KeyValuePair<string, Action>(Loc.T(de, en), a);
        static KeyValuePair<string, Action> H(string de, string en) => new KeyValuePair<string, Action>(Loc.T(de, en), null);
        /// <summary>Link je Menüeintrag (für die roten Punkte in den Untermenüs, seit 1.9).</summary>
        static readonly Dictionary<Action, string> _keys = new Dictionary<Action, string>();
        static Action W(ModWindow w, int tab = -1)
        {
            Action a = () => { if (tab >= 0) w.SetTab(tab); w.Open(); };
            try { var k = Nav.KeyOf(w); if (k != null) _keys[a] = "w:" + k + (tab >= 0 ? ":" + tab : ""); } catch { }
            return a;
        }
        static Action K(string key, Action a) { _keys[a] = key; return a; }

        /// <summary>Überschriften ohne Einträge darunter weglassen.</summary>
        static List<KeyValuePair<string, Action>> Clean(List<KeyValuePair<string, Action>> l)
        {
            var r = new List<KeyValuePair<string, Action>>();
            for (int i = 0; i < l.Count; i++)
            {
                if (l[i].Value == null && (i + 1 >= l.Count || l[i + 1].Value == null)) continue;
                r.Add(l[i]);
            }
            return r;
        }

        static List<BarDef> Layout()
        {
            _keys.Clear();
            bool ind = Cfg.Stores.Value || Cfg.Fairs.Value || Cfg.Awards.Value || Cfg.Streamers.Value || Cfg.Auctions.Value || Cfg.ReviewBonus.Value;
            var l = new List<BarDef>();
            var ov = new List<KeyValuePair<string, Action>>
            {
                E("Cockpit: was ansteht", "Cockpit: what's next", W(Windows.Overview, 0)),
                E("Wochenberichte", "Weekly reports", W(Windows.Overview, 1)),
                E("Jahresbilanzen (Archiv)", "Annual reports (archive)", W(Windows.Overview, 2)),
                E("Läuft die Firma gut? Bereiche & alle Jahre", "Is the company doing well? Divisions & years", W(Windows.Overview, 3)),
                E("Spiel-Details", "Game details", K("w:GameInfo", () => Windows.GameInfo.Show(-1))),
                E("Features dieses Spielstands", "Features of this save", W(Windows.Features)),
                E("Mod-Diagnose", "Mod diagnostics", W(Windows.Diagnose)),
            };
            l.Add(new BarDef { Key = "ov", Name = "RW_ButtonOverview", Icon = "iconStatistics2", Title = Loc.T("Übersicht", "Overview"), Items = ov });

            var fin = new List<KeyValuePair<string, Action>> { H("Börse", "Stock market") };
            if (Cfg.StockMarket.Value)
            {
                fin.Add(E("Aktienmarkt", "Stock market", W(Windows.Stock, 0)));
                fin.Add(E("Mein Depot & Leerverkäufe", "My portfolio & short sales", W(Windows.Stock, 1)));
                fin.Add(E("CEOs & Vorstände", "CEOs & boards", W(Windows.Stock, 3)));
                fin.Add(E("Wirtschaftsnachrichten", "Business news", W(Windows.Stock, 4)));
            }
            fin.Add(H("Kapital", "Capital"));
            fin.Add(E("Meine Firma an der Börse", "My company on the market", W(Windows.Stock, 2)));
            fin.Add(E("Finanzierungsrunden", "Funding rounds", W(Windows.Funding)));
            if (Cfg.BankPlus.Value) fin.Add(E("Bank & Kredite", "Bank & loans", W(Windows.BankWin)));
            fin.Add(E("Prognose, Rating & Anleihen", "Guidance, rating & bonds", W(Windows.Capital)));
            fin.Add(E("Crowdfunding & Publishing", "Crowdfunding & publishing", W(Windows.ProjectFinance)));
            fin.Add(H("Staat & Markt", "State & market"));
            fin.Add(E("Steuern", "Taxes", W(Windows.Tax)));
            fin.Add(E("Branchenranking & Konjunktur", "Industry ranking & economy", W(Windows.Ranking)));
            l.Add(new BarDef { Key = "fin", Name = "RW_ButtonFinance", Icon = "iconAktien", Title = Loc.T("Finanzen", "Finance"), Items = fin });

            var grp = new List<KeyValuePair<string, Action>>
            {
                H("Firmen", "Companies"),
                E("Tochterfirmen-Aufträge", "Subsidiary orders", W(Windows.Subs)),
                E("Studios gründen", "Found studios", W(Windows.Studios)),
            };
            if (Cfg.SubIpo.Value && Cfg.StockMarket.Value) grp.Add(E("Tochter an die Börse bringen", "Take a subsidiary public", W(Windows.SubIpo)));
            grp.Add(E("Vorstand & Führungskräfte", "Board & executives", W(Windows.Board)));
            grp.Add(E("Konzernabteilungen: Marketing & Recht", "Corporate departments: marketing & legal", W(Windows.Dept)));
            grp.Add(H("Personal", "Staff"));
            grp.Add(E("Personal & Tarif", "Staff & wages", W(Windows.Staff)));
            grp.Add(E("Belegschaft: Entlassungen, Remote, Beteiligung", "Workforce: layoffs, remote, equity", W(Windows.Workforce)));
            grp.Add(H("Recht", "Legal"));
            grp.Add(E("Recht & Jugendschutz", "Legal & age ratings", W(Windows.Legal)));
            l.Add(new BarDef { Key = "grp", Name = "RW_ButtonGroup", Icon = "iconTochterfirma", Title = Loc.T("Konzern", "Group"), Items = grp });

            var games = new List<KeyValuePair<string, Action>>
            {
                H("Planung", "Planning"),
                E("Releasekalender", "Release calendar", W(Windows.Calendar)),
                H("Vertrieb", "Distribution"),
            };
            if (Cfg.Stores.Value)
            {
                games.Add(E("PC-Stores & Marktanteile", "PC stores & market shares", W(Windows.Industry, 0)));
                games.Add(E("Meine Spiele in den Stores", "My games in the stores", W(Windows.Industry, 1)));
                games.Add(E("Eigener Store", "Own store", W(Windows.Industry, 2)));
            }
            if (Cfg.LocalizationOpt.Value) games.Add(E("Lokalisierung & Märkte", "Localization & markets", W(Windows.Lang, 0)));
            if (Cfg.PubExchange.Value || Cfg.ExtPress.Value) games.Add(H("Publishing", "Publishing"));
            if (Cfg.PubExchange.Value)
            {
                games.Add(E("Publishing-Börse", "Publishing exchange", W(Windows.Publishing, 0)));
                games.Add(E("Meine Publishing-Deals", "My publishing deals", W(Windows.Publishing, 2)));
            }
            if (Cfg.ExtPress.Value) games.Add(E("Externe Fertigung (Presswerk)", "External manufacturing (pressing plant)", W(Windows.Publishing, 4)));
            games.Add(H("Plattformen", "Platforms"));
            games.Add(E("Plattform-Deals & Abodienste", "Platform deals & subscriptions", W(Windows.Platforms)));
            games.Add(E("Gamepass-Lizenzen", "Game pass licensing", W(Windows.Pass)));
            if (Cfg.SportOpt.Value)
            {
                games.Add(H("Sportlizenzen", "Sports licenses"));
                games.Add(E("Lizenzmarkt & Ausschreibungen", "License market & tenders", W(Windows.Sport, 0)));
                games.Add(E("Meine Sportlizenzen", "My sports licenses", W(Windows.Sport, 2)));
            }
            games.Add(H("Nach dem Release", "After release"));
            games.Add(E("Katalog & Updates", "Back catalogue & updates", W(Windows.Catalog)));
            if (Cfg.MmoOpt.Value) games.Add(E("MMO-Pflege & Patches", "MMO care & patches", W(Windows.Mmo, 0)));
            if (Cfg.F2pOpt.Value)
            {
                games.Add(H("Free-to-Play", "Free-to-play"));
                games.Add(E("F2P-Zentrale", "F2P hub", W(Windows.F2P, 0)));
                games.Add(E("Monetarisierung", "Monetization", W(Windows.F2P, 1)));
                games.Add(E("Live-Betrieb, Banner & Abschalten", "Live ops, banners & shutdown", W(Windows.F2P, 2)));
                games.Add(E("Spieler gewinnen & Regionen", "User acquisition & regions", W(Windows.F2P, 3)));
                games.Add(E("Markt, Regeln & Ruf", "Market, rules & reputation", W(Windows.F2P, 4)));
            }
            games.Add(E("Live-Service & Seasons", "Live service & seasons", W(Windows.Seasons)));
            if (Cfg.SteamSalesOpt.Value) games.Add(E("Steam-Sales", "Steam sales", W(Windows.Sales, 0)));
            if (Cfg.ModSupportOpt.Value) games.Add(E("Mod-Support & Workshop", "Mod support & workshop", W(Windows.Sales, 1)));
            games.Add(E("IPs kaufen & verkaufen (Spielmenü)", "Buy & sell IPs (game menu)", () => Nav.OpenGameMenu("Menu_IpHandel_Sell")));
            l.Add(new BarDef { Key = "games", Name = "RW_ButtonGames", Icon = "iconGames", Title = Loc.T("Spiele & Vertrieb", "Games & distribution"), Items = games });

            var mk = new List<KeyValuePair<string, Action>>();
            if (Cfg.Fairs.Value) mk.Add(E("Messen & Ankündigungen", "Fairs & announcements", W(Windows.Industry, 3)));
            if (Cfg.Awards.Value) mk.Add(E("Game Awards", "Game awards", W(Windows.Industry, 4)));
            if (Cfg.Auctions.Value) mk.Add(E("Insolvenzauktionen", "Insolvency auctions", W(Windows.Industry, 6)));
            if (Cfg.ReviewBonus.Value) mk.Add(E("Wertungsboni", "Rating bonuses", W(Windows.Industry, 7)));
            if (Cfg.SandboxKnowledge.Value) mk.Add(E("Genre-Kompass (Sandbox-Wissen)", "Genre compass (sandbox knowledge)", W(Windows.Compass)));
            if (ind || Cfg.SandboxKnowledge.Value) l.Add(new BarDef { Key = "market", Name = "RW_ButtonIndustry", Icon = "iconOnlineVertrieb", Title = Loc.T("Markt & Branche", "Market & industry"), Items = mk });

            var fans = new List<KeyValuePair<string, Action>> { H("Medien", "Media") };
            if (Cfg.Streamers.Value) fans.Add(E("Streamer & Let's Plays", "Streamers & let's plays", W(Windows.Industry, 5)));
            if (Cfg.ReviewsEA.Value) fans.Add(E("Reviews & Early Access", "Reviews & early access", W(Windows.Media, 1)));
            if (Cfg.MagazinesOpt.Value)
            {
                fans.Add(H("Spielemagazine", "Game magazines"));
                fans.Add(E("Pressespiegel", "Press reviews", W(Windows.Mags, 0)));
                fans.Add(E("Neuerscheinungen & Bestenliste", "New releases & charts", W(Windows.Mags, 1)));
                fans.Add(E("Magazine & Testseiten", "Magazines & review sites", W(Windows.Mags, 2)));
                fans.Add(E("Vorschauen & Titelstorys", "Previews & cover stories", W(Windows.Mags, 3)));
            }
            if (Cfg.Conventions.Value) fans.Add(E("Fan-Convention", "Fan convention", W(Windows.Media, 3)));
            if (Cfg.Esports.Value)
            {
                fans.Add(H("E-Sport", "Esports"));
                fans.Add(E("Übersicht & Weltmarkt", "Overview & world market", W(Windows.Esport, 0)));
                fans.Add(E("Turniere ausrichten", "Host tournaments", W(Windows.Esport, 1)));
                fans.Add(E("Ligen", "Leagues", W(Windows.Esport, 2)));
                fans.Add(E("Szene & Lizenzen", "Scene & licences", W(Windows.Esport, 3)));
                fans.Add(E("Eigenes Team", "Own team", W(Windows.Esport, 4)));
            }
            l.Add(new BarDef { Key = "fans", Name = "RW_ButtonMedia", Icon = "iconFanEvent_Messe", Title = Loc.T("Fans & Medien", "Fans & media"), Items = fans });

            // Eigener Reiter für alles rund um Film (seit 1.18.1): oben das eigene Studio, darunter die übrige Branche
            if (Cfg.Adaptations.Value)
            {
                var film = new List<KeyValuePair<string, Action>>();
                if (Cinema.Ext)
                {
                    film.Add(H("Eigenes Filmstudio", "Own film studio"));
                    film.Add(E("Studio, Chef & Abteilungen", "Studio, head & departments", W(Windows.CineWin, 0)));
                    film.Add(E("Neuer Film", "New film", W(Windows.CineWin, 1)));
                    film.Add(E("Eigene Produktionen", "Own productions", W(Windows.CineWin, 2)));
                    film.Add(E("Filmrechte kaufen (Marvel & Co.)", "Buy film rights (Marvel & more)", W(Windows.CineWin, 3)));
                    film.Add(E("Drehbücher, Marken & Universen", "Scripts, brands & universes", W(Windows.CineWin, 4)));
                    film.Add(E("Talente & Verträge", "Talent & contracts", W(Windows.CineWin, 5)));
                    film.Add(E("Filmbibliothek", "Film library", W(Windows.CineWin, 6)));
                    film.Add(E("Eigener Sender & Streaming", "Own channel & streaming", W(Windows.CineWin, 7)));
                    film.Add(H("Filmbranche & Lizenzen", "Film industry & licences"));
                    film.Add(E("Verfilmungen durch Partner", "Adaptations by partners", W(Windows.FilmWin, 0)));
                    film.Add(E("Verfilmung in Lizenz vergeben", "Grant an adaptation licence", W(Windows.FilmWin, 1)));
                    film.Add(E("Spiele zu fremden Filmen", "Games for others' films", W(Windows.FilmWin, 7)));
                    film.Add(E("Kinocharts, Starttermine & Rekorde", "Box office, release dates & records", W(Windows.FilmWin, 2)));
                    film.Add(E("Freizeitparks & Merch", "Theme parks & merch", W(Windows.FilmWin, 5)));
                    film.Add(E("Filmpreise", "Film awards", W(Windows.FilmWin, 6)));
                }
                else
                {
                    film.Add(E("Verfilmungen & Serien", "Film & TV adaptations", W(Windows.FilmWin, 0)));
                    film.Add(E("Neue Verfilmung", "New adaptation", W(Windows.FilmWin, 1)));
                    film.Add(E("Kinocharts & Starttermine", "Box office & release dates", W(Windows.FilmWin, 2)));
                    film.Add(E("Talente", "Talent", W(Windows.FilmWin, 3)));
                    film.Add(E("Eigenes Filmstudio & Universen", "Own film studio & universes", W(Windows.FilmWin, 4)));
                    film.Add(E("Filmrechte, Parks & Merch", "Film rights, parks & merch", W(Windows.FilmWin, 5)));
                    film.Add(E("Filmpreise", "Film awards", W(Windows.FilmWin, 6)));
                }
                l.Add(new BarDef { Key = "film", Name = "RW_ButtonFilm", Icon = "iconMoCap1", Title = Loc.T("Film & Serien", "Film & TV"), Items = film });
            }

            var prod = new List<KeyValuePair<string, Action>>();
            if (Cfg.DevTeams.Value || Cfg.CopyProtectAuto.Value)
            {
                prod.Add(H("Studio", "Studio"));
                if (Cfg.DevTeams.Value)
                {
                    prod.Add(E("Entwicklerteams", "Development teams", W(Windows.DevTeams, 0)));
                    prod.Add(E("Räume den Teams zuordnen", "Assign rooms to teams", W(Windows.DevTeams, 1)));
                }
                if (Cfg.CopyProtectAuto.Value)
                {
                    prod.Add(E("Kopierschutz kaufen (Spielmenü)", "Buy copy protection (game menu)", K("act:copy", () => Nav.Open("act:copy"))));
                    prod.Add(E("Anti-Cheat kaufen (Spielmenü)", "Buy anti-cheat (game menu)", K("act:cheat", () => Nav.Open("act:cheat"))));
                }
            }
            if (Cfg.Outsourcing.Value)
            {
                prod.Add(H("Auslagerung", "Outsourcing"));
                prod.Add(E("Übersicht & Kosten", "Overview & costs", W(Windows.Out, 0)));
                prod.Add(E("Dienstleister-Markt", "Vendor market", W(Windows.Out, 1)));
                prod.Add(E("Laufende Aufträge", "Running jobs", W(Windows.Out, 2)));
                prod.Add(E("Server mieten & Live-Betrieb", "Rent servers & live ops", W(Windows.Out, 3)));
                prod.Add(E("Tochterstudios helfen mit", "Subsidiaries help out", W(Windows.Out, 4)));
                prod.Add(E("IP-Aufträge an Fremdstudios", "IP deals with external studios", W(Windows.Out, 5)));
                prod.Add(E("Support & Fanshop auslagern", "Outsource support & fan shop", W(Windows.Out, 6)));
                prod.Add(E("Werbeagenturen", "Ad agencies", W(Windows.Out, 7)));
                prod.Add(E("Alle Verträge steuern", "Manage all contracts", W(Windows.Out, 8)));
            }
            if (Cfg.CtrlDev.Value)
            {
                prod.Add(H("Hardware", "Hardware"));
                prod.Add(E("Eigene Controller", "Own controllers", W(Windows.CtrlWin, 0)));
                prod.Add(E("Neuen Controller entwickeln", "Develop a new controller", W(Windows.CtrlWin, 1)));
            }
            if (Cfg.AiTools.Value) { prod.Add(H("Technik", "Technology")); prod.Add(E("KI-Werkzeuge", "AI tools", W(Windows.Media, 2))); }
            l.Add(new BarDef { Key = "prod", Name = "RW_ButtonOutsource", Icon = "iconGrafikstudio", Title = Loc.T("Produktion", "Production"), Items = prod });

            if (Cfg.Chips.Value)
                l.Add(new BarDef { Key = "chips", Name = "RW_ButtonChips", Icon = "iconHardwareCPU", Title = Loc.T("Halbleiter", "Semiconductors"), Items = new List<KeyValuePair<string, Action>>
                {
                    E("Lohnt es sich? (Bilanz & Tipps)", "Does it pay? (results & tips)", W(Windows.Semi, 0)),
                    E("Meine Chips", "My chips", W(Windows.Semi, 1)),
                    E("Neuen Chip entwerfen", "Design a new chip", W(Windows.Semi, 2)),
                    E("Fertigung: Termine & Fabriken", "Manufacturing: dates & fabs", W(Windows.Semi, 3)),
                    E("Kunden & eigene Konsolen", "Customers & own consoles", W(Windows.Semi, 4)),
                    E("Lizenzen", "Licensing", W(Windows.Semi, 5)),
                    E("Team, Chefentwickler & Begriffe", "Team, chief architect & terms", W(Windows.Semi, 6)),
                } });
            return l;
        }

        static readonly List<BarButton> _buttons = new List<BarButton>();
        static Transform _bar;
        static bool _injected;

        public static void Reset() { _buttons.Clear(); _bar = null; _injected = false; }

        // Ursprüngliche Größe der Leiste (damit ein erneutes Einfügen sie nicht immer breiter macht)
        static Transform _baseBar; static Vector2 _baseSize, _basePos; static Vector3 _baseScale = Vector3.one;

        /// <summary>Nach Laden/Neues Spiel: Reiter passend zu den Features des Spielstands neu aufbauen.</summary>
        public static void Rebuild() { _injected = false; }

        public static void SetVisible(bool v)
        {
            foreach (var b in _buttons) if (b.Go) b.Go.SetActive(v);
        }

        public static void EnsureInjected()
        {
            if (_injected && _bar && _buttons.All(b => b.Go)) { UpdatePressed(); try { UpdateBadges(); } catch { } return; }
            if (!G.Gui || !G.Gui.guiMainButtons_) return;
            _bar = G.Gui.guiMainButtons_.transform;
            var stat = _bar.Find("ButtonStatistics");
            if (!stat) { Plugin.Log.LogWarning("ButtonStatistics nicht gefunden – keine Leisten-Reiter."); _injected = true; return; }
            foreach (Transform ch in _bar.Cast<Transform>().ToList()) if (ch.name.StartsWith("RW_")) UnityEngine.Object.Destroy(ch.gameObject);
            _buttons.Clear();

            // Seit 1.8 nach Fragen geordnet: Was steht an? Geld? Konzern? Meine Spiele? Markt? Fans? Film? Produktion?
            foreach (var def in Layout())
            {
                var opts = Clean(def.Items);
                if (opts.Count == 0) continue;
                var bb = Create(stat, def.Name, def.Icon, def.Title, opts);
                bb.Key = def.Key;
                _buttons.Add(bb);
            }

            // Leiste verbreitern, linke Kante bleibt stehen
            var rt = (RectTransform)_bar;
            if (_baseBar != _bar) { _baseBar = _bar; _baseSize = rt.sizeDelta; _basePos = rt.anchoredPosition; _baseScale = rt.localScale; }
            else { rt.sizeDelta = _baseSize; rt.anchoredPosition = _basePos; rt.localScale = _baseScale; }
            float spacing = 0;
            var hl = _bar.GetComponent<HorizontalLayoutGroup>(); if (hl) spacing = hl.spacing;
            float add = _buttons.Count * (((RectTransform)stat).sizeDelta.x + spacing);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x + add, rt.sizeDelta.y);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x + add * rt.pivot.x, rt.anchoredPosition.y);
            try { ShrinkToScreen(rt); } catch (Exception e) { Plugin.Err("Leistenbreite", e); }
            // Trennlinie rechts nur am letzten Knopf
            var lineR = stat.Find("LineR");
            foreach (var b in _buttons) { var lr = b.Go.transform.Find("LineR"); if (lr) lr.gameObject.SetActive(false); }
            if (lineR) { lineR.gameObject.SetActive(false); var last = _buttons.Last().Go.transform.Find("LineR"); if (last) last.gameObject.SetActive(true); }
            _injected = true;
            Plugin.Log.LogInfo("Neue Reiter in der unteren Leiste eingefügt.");
        }

        /// <summary>Reicht die Leiste mit allen Reitern über den rechten Bildschirmrand, wird sie etwas kleiner. Die linke untere Ecke bleibt stehen.</summary>
        static void ShrinkToScreen(RectTransform rt)
        {
            var canvas = UiKit.Canvas as RectTransform; if (!canvas) return;
            var a = new Vector3[4]; var s = new Vector3[4];
            rt.GetWorldCorners(a); canvas.GetWorldCorners(s);
            float width = a[2].x - a[0].x, over = a[2].x - s[2].x;
            if (over <= 0 || width <= 0) return;
            float k = Mathf.Clamp((width - over) / width * 0.99f, 0.6f, 1f);
            rt.localScale = _baseScale * k;
            var n = new Vector3[4]; rt.GetWorldCorners(n);
            rt.position += a[0] - n[0];
            Plugin.Log.LogInfo($"Untere Leiste auf {k * 100:0} % verkleinert, damit alle Reiter passen.");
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
                    if (action == null)
                    {
                        // Zwischenüberschrift: nicht anklickbar, fett und farbig
                        if (txt) { txt.supportRichText = true; txt.text = "<b><color=#2A5DA8>" + options[i - 1].Key.ToUpperInvariant() + "</color></b>"; }
                        if (ob) { ob.onClick = new Button.ButtonClickedEvent(); ob.interactable = false; var cb = ob.colors; cb.disabledColor = new Color(0.86f, 0.9f, 0.97f, 1f); ob.colors = cb; }
                        continue;
                    }
                    if (ob)
                    {
                        ob.onClick = new Button.ButtonClickedEvent();
                        ob.interactable = true;
                        ob.onClick.AddListener(() => { G.Sound(3); CloseDropdowns(); try { action(); } catch (Exception e) { Plugin.Err("Menü", e); } });
                    }
                    if (_keys.TryGetValue(action, out var ekey)) { try { bb.Dots.Add(MakeDot(opt, ekey)); } catch (Exception e) { Plugin.Err("Menüpunkt", e); } }
                }
            }
            if (bb.Dropdown) { try { FitWidth(bb.Dropdown, options.Select(o => o.Key).Concat(new[] { tip })); } catch (Exception e) { Plugin.Err("Menübreite", e); } }
            var btn = go.GetComponent<Button>();
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener(() => Toggle(bb));
            try { MakeBadge(bb); } catch (Exception e) { Plugin.Err("Badge", e); }
            return bb;
        }

        /// <summary>Kleiner roter Punkt rechts in einem Menüeintrag (seit 1.9).</summary>
        static EntryDot MakeDot(Transform opt, string key)
        {
            var old = opt.Find("RW_Dot"); if (old) UnityEngine.Object.Destroy(old.gameObject);
            var rt = UiKit.Rect("RW_Dot", opt);
            rt.anchorMin = rt.anchorMax = new Vector2(1, 0.5f); rt.pivot = new Vector2(1, 0.5f);
            rt.anchoredPosition = new Vector2(-8, 0); rt.sizeDelta = new Vector2(18, 18);
            var le = rt.gameObject.AddComponent<LayoutElement>(); le.ignoreLayout = true;
            var img = rt.gameObject.AddComponent<Image>();
            var sp = UiKit.Sprite("Ellipse 4") ?? UiKit.Sprite("Ellipse"); if (sp) img.sprite = sp;
            img.color = new Color(0.85f, 0.1f, 0.1f, 1f); img.raycastTarget = false;
            var t = UiKit.Label(rt, "", 11, -1, TextAnchor.MiddleCenter, Color.white, true);
            t.raycastTarget = false;
            UiKit.Stretch(t.rectTransform);
            rt.gameObject.SetActive(false);
            return new EntryDot { Key = key, Dot = rt.gameObject, Text = t };
        }

        /// <summary>Passt ein Hinweis-Link zu einem Menüeintrag? 2 = genau, 1 = gleiches Fenster, 0 = nein.</summary>
        static int Match(string entry, string alert)
        {
            if (entry == null || alert == null) return 0;
            if (entry == alert) return 2;
            if (alert.StartsWith(entry + ":")) return 1;          // Eintrag ohne Reiter, Hinweis mit Reiter
            if (entry.StartsWith(alert + ":")) return 1;          // Hinweis ohne Reiter
            return 0;
        }

        static void UpdateDots()
        {
            var counts = new Dictionary<EntryDot, int>();
            foreach (var a in Reports.AlertsCached())
            {
                string k = Reports.EntryKey(a); if (k == null) continue;
                EntryDot best = null; int bs = 0;
                foreach (var b in _buttons.OrderBy(b => b.Key == a.Bar ? 0 : 1))
                    foreach (var d in b.Dots) { int m = Match(d.Key, k); if (m > bs) { bs = m; best = d; if (m == 2) break; } }
                if (best != null) counts[best] = (counts.TryGetValue(best, out int n) ? n : 0) + 1;
            }
            int unread = Reports.Unread;
            foreach (var b in _buttons)
                foreach (var d in b.Dots)
                {
                    int n = counts.TryGetValue(d, out int v) ? v : 0;
                    if (d.Key == "w:Overview:1") n += unread > 0 ? 1 : 0;
                    if (n == d.Shown || !d.Dot) continue;
                    d.Shown = n;
                    d.Dot.SetActive(n > 0);
                    if (d.Text) d.Text.text = n > 9 ? "9+" : n.ToString();
                }
        }

        /// <summary>Roter Punkt mit Zahl oben rechts am Knopf (seit 1.8).</summary>
        static void MakeBadge(BarButton bb)
        {
            var rt = UiKit.Rect("RW_Badge", bb.Go.transform);
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = new Vector2(-2, -2); rt.sizeDelta = new Vector2(22, 22);
            var img = rt.gameObject.AddComponent<Image>();
            var sp = UiKit.Sprite("Ellipse 4") ?? UiKit.Sprite("Ellipse"); if (sp) img.sprite = sp;
            img.color = new Color(0.85f, 0.1f, 0.1f, 1f); img.raycastTarget = false;
            bb.BadgeText = UiKit.Label(rt, "", 13, -1, TextAnchor.MiddleCenter, Color.white, true);
            UiKit.Stretch(bb.BadgeText.rectTransform);
            bb.Badge = rt.gameObject;
            bb.Badge.SetActive(false);
        }

        static float _badgeTimer;
        static void UpdateBadges()
        {
            _badgeTimer += Time.unscaledDeltaTime;
            if (_badgeTimer < 1f) return;
            _badgeTimer = 0;
            foreach (var b in _buttons)
            {
                if (!b.Badge || b.Key == null) continue;
                int n = Reports.BadgeCount(b.Key);
                if (b.Key == "ov") n += Reports.Unread > 0 ? 1 : 0;
                if (n == b.Shown) continue;
                b.Shown = n;
                b.Badge.SetActive(n > 0);
                if (b.BadgeText) b.BadgeText.text = n > 9 ? "9+" : n.ToString();
            }
            try { UpdateDots(); } catch (Exception e) { Plugin.Err("Menüpunkte", e); }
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
            float need = Mathf.Min(600, max + margin + 34);   // Platz für den roten Punkt rechts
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
