using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>Free-to-Play (seit 1.16): Zentrale, Monetarisierung, Live-Betrieb & Banner, Spieler gewinnen & Regionen, Markt & Ruf.</summary>
    public class F2pWindow : ModWindow
    {
        protected override string Title => Loc.T("Free-to-Play", "Free-to-play");
        protected override string IconName => "iconOnlineVertrieb";
        protected override Vector2 Size => new Vector2(1280, 840);

        int _sel = -1;
        int _shutWeeks = 12, _partner;
        bool _refund = true, _offline;

        public void ShowGame(int id) { _sel = id; Open(); }

        static Color Col(double v) => UiKit.ValueColor(v / 100.0);

        protected override void Build(RectTransform body)
        {
            TabBar(body, new[] { Loc.T("Zentrale", "Hub"), Loc.T("Monetarisierung", "Monetization"), Loc.T("Live-Betrieb & Banner", "Live ops & banners"), Loc.T("Spieler gewinnen & Regionen", "Acquisition & regions"), Loc.T("Markt, Regeln & Ruf", "Market, rules & reputation") });
            if (!State.Active || !F2p.On) { UiKit.NoEntry(body, Loc.T("Der F2P-Umbau ist für diesen Spielstand ausgeschaltet (Features).", "The F2P overhaul is switched off for this save (features).")); return; }
            if (Tab == 4) { Market(body); return; }
            var list = F2p.MyF2ps().Where(g => !F2p.Info(g).ShutDone).OrderByDescending(g => g.isOnMarket).ThenByDescending(g => g.abonnements).ToList();
            if (list.Count == 0)
            {
                UiKit.NoEntry(body, Loc.T("Du hast kein eigenes Free-to-Play-Spiel. Sobald eins in Entwicklung ist, stellst du hier die Monetarisierung ein.", "You don't have an own free-to-play game. Once one is in development, you set up its monetization here."));
                Explain(body);
                return;
            }
            var g = list.FirstOrDefault(x => x.myID == _sel) ?? list[0];
            _sel = g.myID;
            if (Tab == 0) { Hub(body, list, g); return; }
            var top = UiKit.HBox(body, 34, 8);
            UiKit.Label(top, Loc.T("Spiel", "Game"), 14, 50);
            UiKit.Dropdown(top, list.Select(x => x.GetNameSimple() + (x.inDevelopment ? Loc.T("  ·  in Entwicklung", "  ·  in development") : "  ·  " + F2p.KindName(F2p.KindOf(x)))).ToList(), list.IndexOf(g), i => { _sel = list[i].myID; Rebuild(); }, 460);
            if (Tab == 1) Monetization(body, g);
            else if (Tab == 2) LiveOps(body, g);
            else Acquisition(body, g);
        }

        // ================================================================= Zentrale
        void Hub(RectTransform body, List<gameScript> list, gameScript g)
        {
            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 360, 0);
            var right = UiKit.ScrollCol(cols, -1, 1);
            UiKit.Header(left, Loc.T("Deine F2P-Spiele", "Your F2P games"), "iconOnlineVertrieb");
            foreach (var x in list)
            {
                var xx = x; var xi = F2p.Info(x);
                var row = UiKit.Row(left, 46, () => { _sel = xx.myID; Rebuild(); }, x.myID == _sel);
                string sub = x.isOnMarket ? Loc.T($"{G.Num(x.abonnements)} Spieler · {G.MoneyShort(xi.LastRev + xi.LastAds)}/Woche", $"{G.Num(x.abonnements)} players · {G.MoneyShort(xi.LastRev + xi.LastAds)}/week") : Loc.T("in Entwicklung", "in development");
                UiKit.Label(row, "<b>" + x.GetNameSimple() + "</b>\n" + Tbl.Gray(sub), 13, 220);
                if (x.isOnMarket) { double s = F2p.Sat(xi); UiKit.Bar(row, (float)(s / 100), Col(s), s.ToString("0"), 100, 16); }
            }
            Explain(left);

            var i = F2p.Info(g);
            UiKit.Header(right, g.GetNameWithTag(), "iconOnlineVertrieb");
            if (!g.isOnMarket)
            {
                UiKit.Para(right, Loc.T("Noch in Entwicklung. Stell schon jetzt die Monetarisierung ein – nach dem Release kostet jede Verschärfung Ruf und Wertung.", "Still in development. Set up the monetization now – after release, every tightening costs reputation and rating."), 13);
                UiKit.Button(right, Loc.T("Monetarisierung einstellen", "Set up monetization"), () => SetTab(1), 260, 30);
                return;
            }
            double a = Math.Max(1, g.abonnements);
            string net = i.LastNet >= 0 ? Tbl.Green("+" + G.Num(i.LastNet)) : Tbl.Red(G.Num(i.LastNet));
            UiKit.KV(right, Loc.T("Aktive Spieler", "Active players"), $"<b>{G.Num(g.abonnements)}</b>" + Tbl.Gray(Loc.T($"  · Rekord {G.Num(g.bestAbonnements)} · Downloads {G.Num(g.sellsTotal)}", $"  · peak {G.Num(g.bestAbonnements)} · downloads {G.Num(g.sellsTotal)}")), 230);
            UiKit.KV(right, Loc.T("Letzte Woche", "Last week"), net + Tbl.Gray(Loc.T($"  ({G.Num(i.LastInstalls)} Downloads, davon bleiben {i.LastR1 * 100:0} % · Abwanderung −{G.Num(i.LastChurn)} · Rückkehrer +{G.Num(i.LastInflow)})", $"  ({G.Num(i.LastInstalls)} downloads, {i.LastR1 * 100:0}% stay · churn −{G.Num(i.LastChurn)} · returning +{G.Num(i.LastInflow)})")), 230);
            UiKit.KV(right, Loc.T("Umsatz pro Woche", "Revenue per week"), $"<b>{G.MoneyShort(i.LastRev + i.LastAds)}</b>" + Tbl.Gray(Loc.T($"  · Käufe {G.MoneyShort(i.LastRev)}, Werbung {G.MoneyShort(i.LastAds)}", $"  · purchases {G.MoneyShort(i.LastRev)}, ads {G.MoneyShort(i.LastAds)}")), 230);
            double arpu = (i.LastRev + i.LastAds) / a, arppu = i.LastPayers > 0 ? i.LastRev / i.LastPayers : 0;
            UiKit.KV(right, Loc.T("Zahler", "Payers"), $"{i.LastPayers / a * 100:0.0} %" + Tbl.Gray(Loc.T($"  · {G.MoneyShort(arpu)} je Spieler, {G.MoneyShort(arppu)} je Zahler und Woche", $"  · {G.MoneyShort(arpu)} per player, {G.MoneyShort(arppu)} per payer and week")), 230);
            var wr = UiKit.HBox(right, 24, 8);
            UiKit.Label(wr, Loc.T("Anteil großer Zahler („Wale“)", "Share of big spenders (\"whales\")"), 14, 230);
            UiKit.Bar(wr, (float)i.LastWhaleShare, i.LastWhaleShare > 0.55 ? new Color(0.8f, 0.3f, 0.2f) : new Color(0.3f, 0.55f, 0.9f), $"{i.LastWhaleShare * 100:0} %", 260, 18);
            UiKit.Label(wr, Tbl.Gray(Loc.T("über 50 %: riskant", "above 50%: risky")), 11, -1);
            Meter(right, Loc.T("Inhalt", "Content"), i.Content, Loc.T("Verbraucht sich; Updates, Inhaltsupdates und Events füllen ihn auf.", "Gets used up; updates, content updates and events refill it."));
            Meter(right, Loc.T("Zustand", "State"), i.Tech, Loc.T("Bugs, Balance, Server. Patches halten ihn hoch.", "Bugs, balance, servers. Patches keep it high."));
            Meter(right, Loc.T("Ärger über die Monetarisierung", "Anger about monetization"), i.LastAnger, Loc.T("Kostet Downloads, Bindung und Ruf.", "Costs downloads, retention and reputation."), true);
            if (i.BacklashUntil >= G.Now) UiKit.Para(right, Tbl.Red(Loc.T($"Shitstorm bis {G.MonthYear(i.BacklashUntil)}: mehr Abwanderung.", $"Backlash until {G.MonthYear(i.BacklashUntil)}: more churn.")), 13);
            if (i.WhaleExodusUntil >= G.Now) UiKit.Para(right, Tbl.Red(Loc.T($"Große Zahler halten sich bis {G.MonthYear(i.WhaleExodusUntil)} zurück.", $"Big spenders hold back until {G.MonthYear(i.WhaleExodusUntil)}.")), 13);
            if (F2p.BannerLiveNow(i)) UiKit.Para(right, Tbl.Green(Loc.T($"{i.BannerName} läuft bis {G.MonthYear(i.BannerEnd)}.", $"{i.BannerName} runs until {G.MonthYear(i.BannerEnd)}.")), 13);
            if (i.FeaturedUntil >= G.Now) UiKit.Para(right, Tbl.Green(Loc.T("Im Store als „Spiel der Woche“ hervorgehoben.", "Featured as \"Game of the Week\" in the store.")), 13);
            if (F2p.Shutting(i)) UiKit.Para(right, Tbl.Red(Loc.T($"Wird am {G.DateOf(i.ShutdownWeek)} abgeschaltet – der Shop ist geschlossen.", $"Shuts down on {G.DateOf(i.ShutdownWeek)} – the shop is closed.")), 13);
            if (i.FromMmo >= 0) UiKit.Para(right, Tbl.Gray(Loc.T($"Aus einem MMO umgestellt; {G.Num(i.VipLegacy)} frühere Abonnenten sind noch als VIPs dabei.", $"Converted from an MMO; {G.Num(i.VipLegacy)} former subscribers are still around as VIPs.")), 12);
            if (i.Hist.Count > 2)
            {
                UiKit.Header(right, Loc.T("Spieler und Umsatz (letzte Jahre)", "Players and revenue (recent years)"), "iconStatistics2");
                UiKit.LineChart(right, i.Hist, 780, 130, new Color(0.3f, 0.55f, 0.9f), Loc.T("Aktive Spieler", "Active players"));
                if (i.RevHist.Count > 2) UiKit.LineChart(right, i.RevHist, 780, 110, new Color(0.25f, 0.65f, 0.3f), Loc.T("Umsatz pro Woche", "Revenue per week"), null, null, null, null, v => G.MoneyShort(v));
            }
            UiKit.KV(right, Loc.T("Bisher", "So far"), Loc.T($"Käufe {G.MoneyShort(i.RevTotal)}, Werbung {G.MoneyShort(i.AdsTotal)} · Spielerkauf {G.MoneyShort(i.UaSpent)} · Server {G.MoneyShort(i.ServerPaid)} · Creator {G.MoneyShort(i.CodePaid)}", $"purchases {G.MoneyShort(i.RevTotal)}, ads {G.MoneyShort(i.AdsTotal)} · acquisition {G.MoneyShort(i.UaSpent)} · servers {G.MoneyShort(i.ServerPaid)} · creators {G.MoneyShort(i.CodePaid)}"), 230);
            if (i.Log.Count > 0)
            {
                UiKit.Header(right, Loc.T("Verlauf", "History"), "iconInfo");
                foreach (var l in Enumerable.Reverse(i.Log).Take(14)) UiKit.Label(right, Tbl.Gray(l), 12);
            }
        }

        static void Meter(Transform p, string name, double v, string tip, bool inverse = false)
        {
            var r = UiKit.HBox(p, 24, 8);
            UiKit.Label(r, name, 14, 230);
            UiKit.Bar(r, (float)(v / 100), inverse ? Col(100 - v) : Col(v), v.ToString("0"), 260, 18);
            UiKit.Label(r, Tbl.Gray(tip), 11, -1);
        }

        static void Explain(Transform p)
        {
            UiKit.Header(p, Loc.T("So funktioniert's", "How it works"), "iconInfo");
            UiKit.Para(p, Tbl.Gray(Loc.T(
                "Von den Downloads bleibt nur ein Teil länger als eine Woche – danach ein treuer Kern. Nur 2–5 % zahlen, und wenige große Zahler bringen oft die Hälfte. Aggressive Modelle holen mehr heraus, kosten aber Downloads, Bindung, Wertung und Ruf. Inhalt und Zustand verfallen wie bei MMOs; Updates, Events und Patches halten das Spiel am Leben.",
                "Only part of the downloads stays longer than a week – then a loyal core remains. Only 2–5% pay, and a few big spenders often bring half the revenue. Aggressive models earn more but cost downloads, retention, rating and reputation. Content and state decay as with MMOs; updates, events and patches keep the game alive.")), 12);
        }

        // ================================================================= Monetarisierung
        void Monetization(RectTransform body, gameScript g)
        {
            var i = F2p.Info(g);
            double players = g.isOnMarket ? Math.Max(1, g.abonnements) : 100000;
            double s01 = F2p.Sat(i) / 100.0;
            var rb = F2p.Calc(g, i, players, s01);
            UiKit.Para(body, g.isOnMarket
                ? Loc.T($"Schätzung für die nächste Woche bei {G.Num(players)} aktiven Spielern.", $"Estimate for next week at {G.Num(players)} active players.")
                : Loc.T("Schätzung je 100.000 aktive Spieler. Vor dem Release kannst du alles frei ändern.", "Estimate per 100,000 active players. Before release you can change everything freely."), 13);
            var h = UiKit.HBox(body, 24, 6, TextAnchor.MiddleLeft, 8);
            string[] heads = { Loc.T("Modell", "Model"), Loc.T("Stufe", "Level"), Loc.T("Umsatz/Woche", "Revenue/week"), Loc.T("Ärger", "Anger"), Loc.T("Wale", "Whales"), Loc.T("Wertung", "Rating"), Loc.T("Hinweis", "Note") };
            float[] w = { 220, 160, 130, 80, 80, 80, 420 };
            for (int k = 0; k < heads.Length; k++) UiKit.Label(h, Tbl.Gray(heads[k]), 12, w[k]);
            UiKit.Scroll(body, out var c, 3);
            for (int m = 0; m < F2p.Models.Length; m++)
            {
                int mm = m;
                var md = F2p.Models[m];
                bool avail = F2p.Avail(m, g);
                var row = UiKit.Row(c, 40, null, false, Loc.De ? md.Desc : md.DescEn);
                UiKit.Label(row, "<b>" + F2p.ModelName(m) + "</b>" + (avail ? "" : "\n" + Tbl.Gray(Loc.T($"ab {F2p.FromYear(m, g)}", $"from {F2p.FromYear(m, g)}"))), 13, 220);
                if (avail)
                    UiKit.Dropdown(row, new[] { F2p.LevelName(0), F2p.LevelName(1), F2p.LevelName(2), F2p.LevelName(3) }, i.Mon[m], v => { Result(F2p.SetLevel(g, mm, v)); Rebuild(); }, 150, 28);
                else UiKit.Label(row, Tbl.Gray("–"), 12, 150);
                UiKit.Space(row, 10);
                int k2 = i.Mon[m];
                UiKit.Label(row, k2 > 0 && avail ? G.MoneyShort(rb.Model[m]) : Tbl.Gray("–"), 12, 130);
                UiKit.Label(row, k2 > 0 && avail ? md.Anger[k2].ToString("0") : Tbl.Gray("–"), 12, 80);
                UiKit.Label(row, k2 > 0 && avail && m != F2p.ADS ? $"{md.Whale[k2] * 100:0} %" : Tbl.Gray("–"), 12, 80);
                double rt = k2 > 0 && avail ? md.Rating[k2] : 0;
                UiKit.Label(row, rt < 0 ? Tbl.Red(rt.ToString("0.#")) : Tbl.Gray("±0"), 12, 80);
                UiKit.Label(row, Tbl.Gray(Note(g, m)), 11, -1);
            }
            UiKit.Header(c, Loc.T("Zusammen", "Total"), null);
            double a = F2p.Anger(g, i);
            UiKit.KV(c, Loc.T("Umsatz pro Woche", "Revenue per week"), $"<b>{G.MoneyShort(rb.Total + rb.Ads)}</b>" + Tbl.Gray(Loc.T($"  · Zahlerquote {rb.Payers / players * 100:0.0} % · Wale {(rb.Total > 0 ? rb.Whale / rb.Total * 100 : 0):0} %", $"  · payer rate {rb.Payers / players * 100:0.0}% · whales {(rb.Total > 0 ? rb.Whale / rb.Total * 100 : 0):0}%")), 230);
            UiKit.KV(c, Loc.T("Ärger", "Anger"), $"{a:0}/100" + Tbl.Gray(Loc.T($"  · kostet etwa {a * 0.25:0} % Downloads und {a * 0.3:0} % Bindung in der ersten Woche", $"  · costs about {a * 0.25:0}% downloads and {a * 0.3:0}% first-week retention")), 230);
            var why = new List<string>();
            double rd = F2p.ReviewDelta(g, why);
            UiKit.KV(c, Loc.T("Magazine", "Magazines"), (rd >= 0 ? Tbl.Green((rd > 0 ? "+" : "±") + rd.ToString("0.#")) : Tbl.Red(rd.ToString("0.#"))) + Tbl.Gray(why.Count > 0 ? "  · " + string.Join(", ", why) : ""), 230);
            double tot = rb.Region.Sum();
            if (tot > 0)
                UiKit.KV(c, Loc.T("Nach Regionen", "By region"), Loc.T($"Nordamerika/UK {rb.Region[0] / tot * 100:0} % · Europa {rb.Region[1] / tot * 100:0} % · Japan/Korea {rb.Region[2] / tot * 100:0} % · China {rb.Region[3] / tot * 100:0} %", $"North America/UK {rb.Region[0] / tot * 100:0}% · Europe {rb.Region[1] / tot * 100:0}% · Japan/Korea {rb.Region[2] / tot * 100:0}% · China {rb.Region[3] / tot * 100:0}%")
                    + (rb.China > 0 ? Tbl.Gray(Loc.T($"  · China-Partner erhält {G.MoneyShort(rb.China)}", $"  · China partner gets {G.MoneyShort(rb.China)}")) : ""), 230);

            UiKit.Header(c, Loc.T("Schutz und Fairness", "Protection and fairness"), null);
            var t1 = UiKit.HBox(c, 28, 8);
            UiKit.Toggle(t1, Loc.T("Garantie nach x Ziehungen („Pity“, ab 2014)", "Guarantee after x pulls (\"pity\", from 2014)"), i.Pity, v => { Result(F2p.SetPity(g, v)); Rebuild(); }, 420, 26);
            UiKit.Label(t1, Tbl.Gray(Loc.T("Gacha: 30 % weniger Ärger, 10 % weniger Umsatz", "gacha: 30% less anger, 10% less revenue")), 12, -1);
            var t2 = UiKit.HBox(c, 28, 8);
            UiKit.Toggle(t2, Loc.T("Kinderschutz bei Käufen (ab 2011, einmalig)", "Child purchase controls (from 2011, one-off)"), i.KidSafe, v => { Result(F2p.SetKidSafe(g, v)); Rebuild(); }, 420, 26);
            UiKit.Label(t2, Tbl.Gray(Loc.T("senkt das Risiko teurer Erstattungen deutlich, 2 % weniger Umsatz", "greatly lowers the risk of costly refunds, 2% less revenue")), 12, -1);
            var sea = Seasons.Running(g.myID);
            UiKit.Para(c, Tbl.Gray(Loc.T($"Battle Pass und Seasons laufen über „Live-Service & Seasons“{(sea != null ? " – gerade läuft eine Season: weniger Abwanderung, mehr Bindung" : "")}. Die Häkchen für In-App-Käufe im Entwicklungsmenü ersetzt dieses Modell.",
                $"Battle pass and seasons run via \"Live service & seasons\"{(sea != null ? " – a season is running: less churn, better retention" : "")}. This model replaces the in-app purchase checkboxes in the development menu.")), 12);
        }

        static string Note(gameScript g, int m)
        {
            double y = G.YearF;
            switch (m)
            {
                case F2p.COS: return y >= 2017 ? Loc.T("im Westen stark (Battle-Royale-Zeit)", "strong in the West (battle royale era)") : Loc.T("im Westen beliebter als in Asien", "more popular in the West than in Asia");
                case F2p.LOOT:
                    if (y < 2009) return Loc.T("nur in Asien verbreitet", "common only in Asia");
                    return Loc.T("Japan, Korea, China ×1,4–1,6", "Japan, Korea, China ×1.4–1.6") + (y >= 2012.4 ? Loc.T(" · Japan: Kompu-Gacha verboten", " · Japan: kompu gacha banned") : "") + (y >= 2018.3 ? Loc.T(" · BE/NL verboten", " · banned in BE/NL") : "");
                case F2p.BOOST: return Loc.T("passt zu Gelegenheitsspielen und Strategie", "fits casual and strategy games");
                case F2p.P2W: return Loc.T("China/Korea toleriert, Westen verhasst", "tolerated in China/Korea, hated in the West");
                case F2p.ADS: { int k = F2p.KindOf(g); return k == Magazines.MOB ? (y >= 2014 ? Loc.T("mit Belohnungsvideos", "with rewarded videos") : Loc.T("Banner auf dem Handy", "mobile banners")) : k == Magazines.CON ? Loc.T("auf Konsolen nicht erlaubt", "not allowed on consoles") : Loc.T("am PC wenig lohnend", "barely worth it on PC"); }
                case F2p.VIP: return Loc.T("in Korea und China beliebt", "popular in Korea and China");
            }
            return "";
        }

        // ================================================================= Live-Betrieb, Banner, Abschalten
        void LiveOps(RectTransform body, gameScript g)
        {
            var i = F2p.Info(g);
            if (!g.isOnMarket) { UiKit.NoEntry(body, Loc.T("Der Live-Betrieb beginnt mit dem Release.", "Live operations start with the release.")); return; }
            UiKit.Scroll(body, out var c, 4);
            Meter(c, Loc.T("Inhalt", "Content"), i.Content, Loc.T("Kostenlose Inhalte setzen auch die Banner-Müdigkeit zurück.", "Free content also resets banner fatigue."));
            Meter(c, Loc.T("Zustand", "State"), i.Tech, Loc.T("Fehler, Balance, Server.", "Bugs, balance, servers."));

            UiKit.Header(c, Loc.T("Live-Team: Patches und Inhalte ohne Entwicklungsraum", "Live team: patches and content without a dev room"), "iconGameUpdate");
            if (i.JobKind >= 0)
            {
                var jr = UiKit.HBox(c, 26, 8);
                UiKit.Label(jr, "<b>" + MmoCare.JobName(i.JobKind) + "</b>", 14, 300);
                float p = i.JobDue > i.JobStart ? Mathf.Clamp01((G.Now - i.JobStart) / (float)(i.JobDue - i.JobStart)) : 0;
                UiKit.Bar(jr, p, new Color(0.3f, 0.6f, 0.95f), Loc.T($"live {G.MonthYear(i.JobDue)}", $"live {G.MonthYear(i.JobDue)}"), 220, 18);
            }
            else
                for (int k = 0; k < MmoCare.Jobs.Length; k++)
                {
                    var j = MmoCare.Jobs[k]; int kk = k;
                    var row = UiKit.HBox(c, 34, 8);
                    string eff = (j.Content > 0 ? Loc.T($"Inhalt +{j.Content:0} ", $"content +{j.Content:0} ") : "") + (j.Tech > 0 ? Loc.T($"Zustand +{j.Tech:0} ", $"state +{j.Tech:0} ") : "") + Loc.T("· mehr Interesse", "· more interest");
                    UiKit.Button(row, MmoCare.JobName(k), () => Result(F2p.StartJob(g, kk), Loc.T("Das Live-Team legt los.", "The live team gets going.")), 260, 30, Loc.De ? j.Desc : j.DescEn);
                    UiKit.Label(row, $"{G.MoneyShort(F2p.JobCost(g, k))} · " + Loc.T($"{MmoCare.JobWeeks(g, k)} Wochen", $"{MmoCare.JobWeeks(g, k)} weeks") + "\n" + Tbl.Gray(eff), 12, -1);
                }
            UiKit.Para(c, Tbl.Gray(Loc.T("F2P-Updates und normale Updates aus dem Entwicklungsraum zählen genauso. Bei erfolgreichen Spielen wächst das Live-Team mit dem Umsatz – und damit die Kosten.", "F2P updates and regular updates from the dev room count as well. For successful games the live team grows with revenue – and so do the costs.")), 12);

            UiKit.Header(c, Loc.T("Banner und Kollaborationen", "Banners and collaborations"), "iconMarketing");
            double f = F2p.BannerFatigue(i);
            UiKit.KV(c, Loc.T("Banner-Müdigkeit", "Banner fatigue"), (i.BannerStreak == 0 ? Tbl.Green(Loc.T("keine", "none")) : i.BannerStreak >= 3 ? Tbl.Red($"{f * 100:0} %") : $"<color=#A46000>{f * 100:0} %</color>")
                + Tbl.Gray(Loc.T($"  · {i.BannerStreak} bezahlte Aktion(en) seit dem letzten kostenlosen Inhalt; ab der vierten gibt es den Melkkuh-Vorwurf", $"  · {i.BannerStreak} paid event(s) since the last free content; from the fourth there's a cash-cow backlash")), 230);
            if (i.BannerKind >= 0)
                UiKit.Para(c, (F2p.BannerLiveNow(i) ? Tbl.Green(Loc.T($"{i.BannerName} läuft bis {G.MonthYear(i.BannerEnd)} (×{i.BannerBoost:0.00} Umsatz).", $"{i.BannerName} runs until {G.MonthYear(i.BannerEnd)} (×{i.BannerBoost:0.00} revenue)."))
                    : Loc.T($"{i.BannerName} in Vorbereitung, live {G.MonthYear(i.BannerLive)}.", $"{i.BannerName} in preparation, live {G.MonthYear(i.BannerLive)}.")), 13);
            else
            {
                var r0 = UiKit.HBox(c, 34, 8);
                bool ok0 = F2p.CanBanner(g, 0, out string why0);
                var b0 = UiKit.Button(r0, Loc.T($"Limitiertes Banner {G.MoneyShort(F2p.BannerCost(g, 0))}", $"Limited banner {G.MoneyShort(F2p.BannerCost(g, 0))}"), () => Result(F2p.StartBanner(g, 0, null), Loc.T("Banner geplant.", "Banner planned.")), 300, 30,
                    Loc.T("Zeitlich begrenzte Figuren oder Skins: 2 Wochen Vorbereitung, 3 Wochen live, mehr Umsatz mit Kosmetik und Gacha.", "Time-limited characters or skins: 2 weeks prep, 3 weeks live, more cosmetics and gacha revenue."));
                UiKit.SetInteractable(b0, ok0);
                UiKit.Label(r0, ok0 ? Tbl.Gray(Loc.T($"Wirkung jetzt ×{1 + ((i.Mon[F2p.LOOT] > 0 ? 1.45 : 1.3) - 1) * (1 - 0.6 * f):0.00}", $"effect now ×{1 + ((i.Mon[F2p.LOOT] > 0 ? 1.45 : 1.3) - 1) * (1 - 0.6 * f):0.00}")) : Tbl.Gray(why0), 12, -1);
                var partners = F2p.CollabPartners(g);
                if (_partner >= partners.Count) _partner = 0;
                var r1 = UiKit.HBox(c, 34, 8);
                UiKit.Dropdown(r1, partners.Select(p => p.Name + (p.Fee > 0 ? $" ({G.MoneyShort(p.Fee)})" : "")).ToList(), _partner, v => { _partner = v; Rebuild(); }, 420);
                bool ok1 = F2p.CanBanner(g, 1, out string why1);
                var pp = partners[_partner];
                var b1 = UiKit.Button(r1, Loc.T($"Kollaboration {G.MoneyShort(F2p.BannerCost(g, 1) + pp.Fee)}", $"Collaboration {G.MoneyShort(F2p.BannerCost(g, 1) + pp.Fee)}"), () => Result(F2p.StartBanner(g, 1, pp), Loc.T("Kollaboration geplant.", "Collaboration planned.")), 260, 30,
                    Loc.T("6 Wochen Vorbereitung, 4 Wochen live: mehr Umsatz, mehr Downloads, frühere Spieler kommen zurück, Hype.", "6 weeks prep, 4 weeks live: more revenue, more downloads, former players return, hype."));
                UiKit.SetInteractable(b1, ok1);
                UiKit.Label(r1, ok1 ? Tbl.Gray(Loc.T($"Wirkung ×{1 + (pp.Boost - 1) * (1 - 0.6 * f):0.00}", $"effect ×{1 + (pp.Boost - 1) * (1 - 0.6 * f):0.00}")) : Tbl.Gray(why1), 12, -1);
            }

            UiKit.Header(c, Loc.T("Abschalten", "Shutdown"), "iconAchtung");
            if (F2p.Shutting(i)) { UiKit.Para(c, Tbl.Red(Loc.T($"Abschaltung am {G.DateOf(i.ShutdownWeek)}{(i.Refund ? ", Spielwährung wird erstattet" : "")}{(i.Offline ? ", Offline-Version kommt" : "")}.", $"Shutdown on {G.DateOf(i.ShutdownWeek)}{(i.Refund ? ", currency will be refunded" : "")}{(i.Offline ? ", offline version coming" : "")}.")), 13); return; }
            UiKit.Para(c, Tbl.Gray(Loc.T("Mit Ankündigung, Erstattung der Spielwährung (in Japan Pflicht) und einer Offline-Version als Abschiedsgeschenk gewinnst du Ruf. Still abschalten kostet viel Ruf.", "With notice, a refund of in-game currency (mandatory in Japan) and an offline version as a farewell gift you gain reputation. Shutting down silently costs a lot of reputation.")), 12);
            DropRow(c, Loc.T("Ankündigungsfrist", "Notice period"), new[] { Loc.T("Sofort (still abschalten)", "Immediately (silent)"), Loc.T("4 Wochen", "4 weeks"), Loc.T("12 Wochen", "12 weeks"), Loc.T("26 Wochen", "26 weeks") }, _shutWeeks == 0 ? 0 : _shutWeeks == 4 ? 1 : _shutWeeks == 12 ? 2 : 3, v => { _shutWeeks = v == 0 ? 0 : v == 1 ? 4 : v == 2 ? 12 : 26; Rebuild(); }, 230, 280);
            double recent = i.RevHist.Count > 0 ? i.RevHist.Skip(Math.Max(0, i.RevHist.Count - 8)).Sum() : 0;
            UiKit.Toggle(c, Loc.T($"Spielwährung erstatten (≈ {G.MoneyShort(recent * 0.3)})", $"Refund in-game currency (≈ {G.MoneyShort(recent * 0.3)})"), _refund, v => { _refund = v; Rebuild(); }, 480, 26);
            UiKit.Toggle(c, Loc.T($"Offline-Version als Abschiedsgeschenk ({G.MoneyShort(Math.Round(MmoCare.DevBase(g) * 0.05 / 100) * 100)})", $"Offline version as a farewell gift ({G.MoneyShort(Math.Round(MmoCare.DevBase(g) * 0.05 / 100) * 100)})"), _offline, v => { _offline = v; Rebuild(); }, 480, 26);
            var sr = UiKit.HBox(c, 34, 8);
            UiKit.Button(sr, _shutWeeks == 0 ? Loc.T("Jetzt abschalten", "Shut down now") : Loc.T("Abschalten ankündigen", "Announce shutdown"), () => Result(F2p.Announce(g, _shutWeeks, _refund, _offline), Loc.T("Erledigt.", "Done.")), 240, 30);
        }

        // ================================================================= Spieler gewinnen & Regionen
        void Acquisition(RectTransform body, gameScript g)
        {
            var i = F2p.Info(g);
            UiKit.Scroll(body, out var c, 4);
            UiKit.Header(c, Loc.T("Spieler kaufen (Werbekampagnen)", "Buy players (ad campaigns)"), "iconMarketing");
            if (!F2p.UaPossible(g)) UiKit.Para(c, Tbl.Gray(Loc.T("Installationskampagnen gibt es für Handyspiele ab 2008, am PC ab 1998.", "Install campaigns exist for mobile games from 2008, on PC from 1998.")), 13);
            else
            {
                double cpi = F2p.CostPerInstall(g, i);
                DropRow(c, Loc.T("Zielmärkte", "Target markets"), new[] { Loc.T("wie das Spiel verteilt", "as the game is distributed"), Loc.T("kaufkräftig (USA, Japan, Westeuropa)", "high-spending (USA, Japan, Western Europe)"), Loc.T("günstig (Schwellenländer)", "cheap (emerging markets)") }, i.UaTarget, v => { i.UaTarget = v; Rebuild(); }, 230, 360);
                float max = (float)Math.Max(50000 * Econ.Cpi() / Econ.Cpi(2015), Math.Max(1, g.abonnements) * 0.5);
                SliderRow(c, Loc.T("Budget pro Woche", "Budget per week"), 0, max, (float)Math.Min(max, i.UaBudget), false, v => v < 1 ? Loc.T("aus", "off") : G.MoneyShort(v), v => i.UaBudget = v < max * 0.01 ? 0 : Math.Round(v / 100) * 100, 230, 340);
                double inst = F2p.UaInstalls(g, i, i.UaBudget, g.abonnements, i.LastInstalls - i.LastUa);
                double ltv = F2p.Ltv(g, i);
                UiKit.KV(c, Loc.T("Kosten pro Installation", "Cost per install"), G.MoneyShort(cpi) + Tbl.Gray(Loc.T($"  · {F2p.KindName(F2p.KindOf(g))}, {G.Year}{(G.YearF >= 2021.3 && F2p.KindOf(g) == Magazines.MOB ? " · teurer seit Apples Tracking-Sperre" : "")}", $"  · {F2p.KindName(F2p.KindOf(g))}, {G.Year}{(G.YearF >= 2021.3 && F2p.KindOf(g) == Magazines.MOB ? " · pricier since Apple's tracking block" : "")}")), 230);
                UiKit.KV(c, Loc.T("Wert eines gekauften Spielers", "Value of a bought player"), g.isOnMarket && g.abonnements > 0 ? (ltv >= cpi ? Tbl.Green(G.MoneyShort(ltv)) : Tbl.Red(G.MoneyShort(ltv))) + Tbl.Gray(Loc.T($"  · Umsatz über seine Lebenszeit, Schätzung ({(ltv >= cpi ? "lohnt sich" : "lohnt sich nicht")})", $"  · revenue over his lifetime, estimate ({(ltv >= cpi ? "worth it" : "not worth it")})")) : Tbl.Gray(Loc.T("erst nach dem Release", "only after release")), 230);
                if (i.UaBudget > 0) UiKit.KV(c, Loc.T("Installationen pro Woche", "Installs per week"), Loc.T($"≈ {G.Num(inst)} (abnehmender Ertrag bei hohem Budget)", $"≈ {G.Num(inst)} (diminishing returns at high budgets)"), 230);
                UiKit.Para(c, Tbl.Gray(Loc.T("Gekaufte Spieler aus kaufkräftigen Märkten sind teurer, zahlen aber mehr; günstige Märkte bringen viele Spieler, die wenig ausgeben. Die Kampagne läuft wöchentlich weiter, bis du das Budget auf null stellst.", "Players bought in high-spending markets cost more but pay more; cheap markets bring many players who spend little. The campaign runs weekly until you set the budget to zero.")), 12);
            }
            if (i.FeaturedLast >= 0) UiKit.KV(c, Loc.T("Store-Featuring", "Store featuring"), Loc.T($"zuletzt {G.MonthYear(i.FeaturedLast)}", $"last {G.MonthYear(i.FeaturedLast)}") + Tbl.Gray(Loc.T(" · Chance steigt mit Wertung, frischen Updates und laufenden Bannern", " · chance rises with rating, fresh updates and running banners")), 230);
            else UiKit.Para(c, Tbl.Gray(Loc.T("Store-Featuring („Spiel der Woche“): Die Chance steigt mit Wertung, frischen Updates und laufenden Bannern.", "Store featuring (\"Game of the Week\"): the chance rises with rating, fresh updates and running banners.")), 12);

            UiKit.Header(c, Loc.T("Server-Regionen", "Server regions"), "iconServerraum");
            double sc = F2p.ServerCostMonth(g, i, out double eu, out double asia);
            UiKit.Para(c, Tbl.Gray(Loc.T("Deine eigenen Serverräume versorgen Nordamerika. Ohne regionale Rechenzentren haben Spieler in Europa und Asien hohe Pings – viele hören auf.", "Your own server rooms serve North America. Without regional data centres, players in Europe and Asia have high pings – many quit.")), 12);
            var e1 = UiKit.HBox(c, 28, 8);
            UiKit.Toggle(e1, Loc.T("Rechenzentrum Europa", "Data centre Europe"), i.SrvEU, v => { i.SrvEU = v; Rebuild(); }, 320, 26);
            UiKit.Label(e1, Tbl.Gray(Loc.T($"≈ {G.MoneyShort(i.SrvEU ? eu : (6000 * Econ.Cpi() / Econ.Cpi(2015)))} im Monat", $"≈ {G.MoneyShort(i.SrvEU ? eu : (6000 * Econ.Cpi() / Econ.Cpi(2015)))} per month")), 12, -1);
            var e2 = UiKit.HBox(c, 28, 8);
            UiKit.Toggle(e2, Loc.T("Rechenzentrum Asien (Japan, Korea)", "Data centre Asia (Japan, Korea)"), i.SrvAsia, v => { i.SrvAsia = v; Rebuild(); }, 320, 26);
            UiKit.Label(e2, Tbl.Gray(Loc.T($"≈ {G.MoneyShort(i.SrvAsia ? asia : (9000 * Econ.Cpi() / Econ.Cpi(2015)))} im Monat", $"≈ {G.MoneyShort(i.SrvAsia ? asia : (9000 * Econ.Cpi() / Econ.Cpi(2015)))} per month")), 12, -1);
            var e3 = UiKit.HBox(c, 28, 8);
            bool chinaOk = F2p.ChinaPossible(g, out string cwhy);
            var ct = UiKit.Toggle(e3, Loc.T("China über einen lokalen Partner", "China via a local partner"), i.ChinaPartner, v => { Result(F2p.SetChina(g, v)); Rebuild(); }, 320, 26);
            UiKit.Label(e3, Tbl.Gray(i.ChinaPartner ? (F2p.ChinaActive(i) ? Loc.T("aktiv · der Partner betreibt die Server und erhält die Hälfte des China-Umsatzes", "active · the partner runs the servers and gets half the China revenue") : Loc.T($"Genehmigung läuft bis {G.MonthYear(i.ChinaStart)}", $"approval until {G.MonthYear(i.ChinaStart)}"))
                : chinaOk ? Loc.T($"einmalig {G.MoneyShort(Math.Round(MmoCare.DevBase(g) * 0.02 / 100) * 100)}, 12 Wochen Genehmigung, Hälfte des China-Umsatzes an den Partner", $"one-off {G.MoneyShort(Math.Round(MmoCare.DevBase(g) * 0.02 / 100) * 100)}, 12 weeks approval, half the China revenue to the partner") : cwhy), 12, -1);
            if (g.isOnMarket) { F2p.PlayerDist(g, i, out double cov); UiKit.Para(c, Tbl.Gray(Loc.T($"Server-Abdeckung: {cov * 100:0} % der Spieler, die das Spiel haben wollen, können gut spielen.", $"Server coverage: {cov * 100:0}% of the players who want the game can play well.")), 12); }

            UiKit.Header(c, Loc.T("Creator-Codes", "Creator codes"), "iconPlayer");
            if (G.Year < 2018) UiKit.Para(c, Tbl.Gray(Loc.T("Creator-Codes („Support a Creator“) gibt es ab 2018.", "Creator codes (\"support a creator\") exist from 2018.")), 13);
            else
            {
                var cr = UiKit.HBox(c, 28, 8);
                UiKit.Toggle(cr, Loc.T("Creator-Codes: 5 % der Käufe über Codes an Streamer", "Creator codes: 5% of purchases via codes to streamers"), i.CreatorCodes, v => { i.CreatorCodes = v; Rebuild(); }, 480, 26);
                double hrs = F2p.StreamHours(g);
                UiKit.Label(cr, Tbl.Gray(Loc.T($"{G.Num(hrs)} Zuschauerstunden letzte Woche · {F2p.CodeUse(g) * 100:0} % der Käufe mit Code", $"{G.Num(hrs)} watch hours last week · {F2p.CodeUse(g) * 100:0}% of purchases with a code")), 12, -1);
                UiKit.Para(c, Tbl.Gray(Loc.T("Streamer spielen das Spiel deutlich häufiger, Zuschauerstunden bringen mehr Downloads.", "Streamers pick the game much more often, watch hours bring more downloads.")), 12);
            }
        }

        // ================================================================= Markt, Regeln, Ruf
        void Market(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 4);
            UiKit.Header(c, Loc.T("Dein Ruf als Monetarisierer", "Your reputation as a monetizer"), "iconFirmaAufwerten");
            double ruf = F2p.Ruf;
            var rr = UiKit.HBox(c, 26, 8);
            UiKit.Label(rr, Loc.T("gierig", "greedy"), 13, 60, TextAnchor.MiddleRight);
            UiKit.Bar(rr, (float)((ruf + 100) / 200), UiKit.ValueColor((ruf + 100) / 200), ruf.ToString("+0;−0;0"), 420, 18);
            UiKit.Label(rr, Loc.T("fair", "fair"), 13, 60);
            UiKit.Para(c, Tbl.Gray(Loc.T("Der Ruf folgt dem Ärger über deine F2P-Spiele (gewichtet nach Spielern) und Ereignissen: faires Abschalten, Entschädigungen, Skandale. Er wirkt auf Downloads und Bindung aller deiner F2P-Spiele; unter −40 werten Magazine ab, und auch Kaufspiele mit In-App-Käufen verkaufen sich schlechter.", "Reputation follows the anger about your F2P games (weighted by players) and events: fair shutdowns, compensation, scandals. It affects downloads and retention of all your F2P games; below −40 magazines mark you down, and paid games with in-app purchases sell worse too.")), 12);
            var hist = State.S.X.F2p.RufHist;
            if (hist.Count > 2) UiKit.LineChart(c, hist.Select(x => x + 100f).ToList(), 760, 110, new Color(0.3f, 0.55f, 0.9f), Loc.T("Ruf (monatlich, 100 = neutral)", "Reputation (monthly, 100 = neutral)"));

            UiKit.Header(c, Loc.T($"F2P-Markt {G.Year}", $"F2P market {G.Year}"), "iconMarketAnalyse");
            UiKit.Para(c, Tbl.Gray(Loc.T("Wie groß der F2P-Markt je Plattform gerade ist (1,0 = voll entwickelt). Er wirkt auf die Downloads aller F2P-Spiele.", "How big the F2P market currently is per platform (1.0 = fully developed). It affects the downloads of all F2P games.")), 12);
            foreach (var g in F2p.MyF2ps().Where(x => x.isOnMarket))
            {
                double f = F2p.EraFactor(g, out string why);
                UiKit.KV(c, g.GetNameSimple(), $"×{f:0.00}" + Tbl.Gray("  · " + F2p.KindName(F2p.KindOf(g)) + " · " + why), 300);
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Die Epochen: um 2000 PC-F2P in Korea und China · ab Mitte der 2000er Browserspiele · 2009–2012 Facebook-Boom, danach Absturz · ab 2012 Smartphones und Gacha · ab 2017 Battle Royale mit Kosmetik, F2P auch auf Konsolen.", "The eras: around 2000 PC F2P in Korea and China · from the mid-2000s browser games · 2009–2012 Facebook boom, then collapse · from 2012 smartphones and gacha · from 2017 battle royale with cosmetics, F2P on consoles too.")), 12);

            UiKit.Header(c, Loc.T("Gesetze und Regeln", "Laws and rules"), "iconPress");
            foreach (var l in F2p.Laws)
            {
                bool inForce = G.YearF >= l.Year;
                var row = UiKit.Row(c, 40, null, false, Loc.De ? l.Text : l.TextEn);
                int yr = (int)l.Year;
                UiKit.Label(row, (inForce ? Tbl.Green("✔ ") : Tbl.Gray("◷ ")) + $"<b>{yr}</b>", 13, 80);
                UiKit.Label(row, (Loc.De ? l.Name : l.NameEn) + "\n" + Tbl.Gray(Loc.De ? l.Text : l.TextEn), 12, -1);
            }

            var mmos = MmoCare.On ? MmoCare.MyMmos().Where(x => x.isOnMarket).ToList() : new List<gameScript>();
            if (mmos.Count > 0)
            {
                UiKit.Header(c, Loc.T("Deine MMOs: Umstellung auf Free-to-Play?", "Your MMOs: switch to free-to-play?"), "iconMMOWorld");
                foreach (var m in mmos)
                {
                    string v = F2p.ConvertVerdict(m, out int grade);
                    UiKit.KV(c, m.GetNameSimple(), grade == 2 ? Tbl.Green(v) : grade == 0 ? Tbl.Red(v) : "<color=#A46000>" + v + "</color>", 300);
                }
            }
            var log = State.S.X.F2p.Log;
            if (log.Count > 0)
            {
                UiKit.Header(c, Loc.T("Verlauf", "History"), "iconInfo");
                foreach (var s in Enumerable.Reverse(log).Take(20)) UiKit.Para(c, Tbl.Gray(s), 12);
            }
        }
    }
}
