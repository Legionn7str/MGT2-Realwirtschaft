using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Auslagerung: Übersicht, Dienstleister, Aufträge, Server & Live-Betrieb, Tochterstudios, IP-Aufträge.</summary>
    public class OutsourceWindow : ModWindow
    {
        protected override string Title => Loc.T("Auslagerung", "Outsourcing");
        protected override string IconName => "iconGrafikstudio";
        protected override Vector2 Size => new Vector2(1140, 790);
        static OutState O => Outsource.O;

        // Dienstleister-Formular
        int _kind, _gameId = -1, _vendorId = -1; bool _bug;
        readonly HashSet<int> _slots = new HashSet<int>();
        // Server / Live-Betrieb
        int _hostModel = -1, _hostPkg = 1, _liveGame = -1, _liveVendor = -1, _liveModel;
        // Tochterstudios
        int _helpSub = -1, _helpGame = -1; float _helpShare = 1f;
        // IP-Aufträge
        int _ipKind = 1, _ipBase = -1, _ipDev = -1, _ipModel, _ipSize = -1; float _ipBudgetF = 1f, _ipWeeksF = 1f; string _ipName = "";
        string _bonTarget = "", _bonAmount = "", _bonDouble = "", _minRating = "";
        // Support, Fanshop, Marketing
        int _supVendor = -1, _supModel, _supPkg = 1, _merVendor = -1, _merModel, _merPkg = 1, _mktVendor = -1, _mktGame = -1, _mktCamp = -1;
        bool _mktRetainer;
        readonly HashSet<int> _merIps = new HashSet<int>();
        int _filter = -1;

        protected override void Build(RectTransform body)
        {
            if (!Cfg.Outsourcing.Value || State.S?.X?.Out == null) { UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert (Systeme/Auslagerung).", "Disabled in config (Systeme/Auslagerung).")), 14); return; }
            if (O.VendorYear < 0) Outsource.RefreshMarket();
            OutServices.EnsureVendors();
            TabBar(body, new[] { Loc.T("Übersicht", "Overview"), Loc.T("Dienstleister", "Vendors"), Loc.T("Aufträge", "Jobs"), Loc.T("Server & Live", "Servers & live"), Loc.T("Tochterstudios", "Subsidiaries"), Loc.T("IP-Aufträge", "IP deals"), Loc.T("Support & Shop", "Support & shop"), "Marketing", Loc.T("Alle Verträge", "All contracts") });
            switch (Tab)
            {
                case 0: Overview(body); break;
                case 1: Vendors(body); break;
                case 2: Jobs(body); break;
                case 3: Servers(body); break;
                case 4: Helps(body); break;
                case 5: IpDeals(body); break;
                case 6: SupportShop(body); break;
                case 7: MarketingTab(body); break;
                default: AllContracts(body); break;
            }
        }

        // ================================================================== Übersicht
        void Overview(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 540, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Ausgaben für Auslagerung", "Outsourcing spend"), "iconFinanzJahr");
            Tbl.Head(left, Loc.T("Bereich", "Area"), 230, Loc.T("Dieses Jahr", "This year"), 95, Loc.T("Vorjahr", "Last year"), 95, Loc.T("Gesamt", "Total"), 95);
            double ty = 0, ly = 0, tt = 0;
            foreach (var k in Outsource.StatKeys)
            {
                double a = Outsource.SpendOf(O.SpendYear, k), b = Outsource.SpendOf(O.SpendLastYear, k), c = Outsource.SpendOf(O.SpendTotal, k);
                ty += a; ly += b; tt += c;
                var r = Tbl.Row(left);
                Tbl.Cell(r, Outsource.StatName(k), 230); Tbl.Cell(r, G.MoneyShort(a), 95, true); Tbl.Cell(r, G.MoneyShort(b), 95, true); Tbl.Cell(r, G.MoneyShort(c), 95, true);
            }
            var sr = Tbl.Row(left, true);
            Tbl.Cell(sr, "<b>" + Loc.T("Summe", "Total") + "</b>", 230); Tbl.Cell(sr, "<b>" + G.MoneyShort(ty) + "</b>", 95, true); Tbl.Cell(sr, "<b>" + G.MoneyShort(ly) + "</b>", 95, true); Tbl.Cell(sr, "<b>" + G.MoneyShort(tt) + "</b>", 95, true);
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Extern gegenüber eigenem Raum", "External vs. own room"), "iconMarketAnalyse");
            UiKit.KV(left, Loc.T("Dienstleister (Arbeitspakete, gesamt)", "Vendors (packages, total)"), G.MoneyShort(O.OutTotal), 300);
            UiKit.KV(left, Loc.T("Sachkosten im eigenen Raum dafür", "Material cost in own room"), G.MoneyShort(O.InHouseTotal), 300);
            if (O.InHouseTotal > 0) UiKit.KV(left, Loc.T("Aufschlag", "Premium"), G.Pct(O.OutTotal / O.InHouseTotal - 1, 0, true), 300);
            UiKit.Para(left, Tbl.Gray(Loc.T("Der eigene Raum braucht zusätzlich Gehälter, Fläche und Zeit deiner Leute. Extern zahlst du nur das Paket, trägst aber Termin- und Qualitätsrisiken.", "The own room additionally needs salaries, space and your people's time. Externally you only pay for the package but carry schedule and quality risks.")), 12);

            UiKit.Header(right, Loc.T("Laufend", "Running"), "iconNewAufgaben");
            UiKit.KV(right, Loc.T("Arbeitspakete bei Dienstleistern", "Packages at vendors"), O.Jobs.Count(j => j.Status == 0).ToString(), 280);
            UiKit.KV(right, Loc.T("Gemietete Serverplätze", "Rented server slots"), G.Num(Outsource.HostCapacity) + (O.OutageUntil >= G.Now ? Tbl.Red(Loc.T(" (Störung)", " (outage)")) : ""), 280);
            UiKit.KV(right, Loc.T("Spiele im Partnerbetrieb", "Games run by partners"), O.LiveOps.Count(l => l.Active).ToString(), 280);
            UiKit.KV(right, Loc.T("Tochterstudios helfen", "Subsidiaries helping"), O.Helps.Count(h => h.Active).ToString(), 280);
            UiKit.KV(right, Loc.T("IP-Aufträge in Arbeit", "IP deals in progress"), O.Commissions.Count(c => c.Status <= 1).ToString(), 280);
            UiKit.KV(right, Loc.T("Ausgelagerter Support", "Outsourced support"), G.Num(OutServices.Active(OutServices.KSupport).Where(x => !x.Paused).Sum(x => (long)x.Capacity)) + Loc.T(" Anrufe/Woche", " calls/week"), 280);
            UiKit.KV(right, Loc.T("Agentur-Kampagnen", "Agency campaigns"), OutServices.Active(OutServices.KMarketing).Count().ToString(), 280);
            UiKit.KV(right, Loc.T("Merchandising-Partner", "Merchandise partners"), OutServices.Active(OutServices.KMerch).Count().ToString(), 280);
            UiKit.KV(right, Loc.T("Tantiemen gezahlt / Lizenzerlöse", "Royalties paid / licence income"),
                G.MoneyShort(O.Commissions.Where(c => c.Model == 0).Sum(c => c.RoyaltyPaid)) + " / " + G.MoneyShort(O.Commissions.Where(c => c.Model == 1).Sum(c => c.RoyaltyPaid)), 280);
            if (O.SpendHist.Count > 1) UiKit.LineChart(right, O.SpendHist, 500, 190, UiKit.Red, Loc.T("Ausgaben je Monat", "Spend per month"));
            UiKit.Para(right, Tbl.Gray(Loc.T("Alle Ausgaben stehen in der Bilanz in den passenden Zeilen (Entwicklung, Serverkosten, ThirdParty-Produkte, Tochterfirmen) und lassen sich dort aufklappen. Arbeitspakete, Server und Live-Betrieb fließen außerdem in die Kosten des jeweiligen Spiels. Support und Agenturen stehen unter Marketing & Support, Logistik unter Merchandise. Alles mindert als Betriebsausgabe den zu versteuernden Gewinn; Hotline-Gebühren, Fanshop-Margen und Lizenzgebühren sind steuerpflichtige Erlöse.",
                                                "All spend appears in the financial statement in the fitting rows (development, server costs, third-party products, subsidiaries) and can be expanded there. Packages, servers and live ops also count towards each game's costs. Support and agencies appear under marketing & support, logistics under merchandise. Everything reduces taxable profit as an operating expense; hotline fees, fan shop margins and licence fees are taxable income.")), 12);
        }

        // ================================================================== Dienstleister
        void Vendors(RectTransform body)
        {
            var kr = UiKit.HBox(body, 32, 6);
            for (int k = 0; k < Outsource.KindCount; k++)
            {
                int kk = k;
                bool av = Outsource.KindAvailable(k, out string why);
                var b = UiKit.Button(kr, (k == _kind ? "<b>" : "") + Outsource.KindName(k) + (k == _kind ? "</b>" : ""), () => { _kind = kk; _vendorId = -1; _slots.Clear(); Rebuild(); }, 132, 30, av ? null : why);
                var img = b.GetComponent<Image>(); if (img) img.color = k == _kind ? UiKit.TabActive : Color.white;
            }
            bool avail = Outsource.KindAvailable(_kind, out string why2);
            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 3, 0, 640, 0);
            var right = UiKit.ScrollCol(cols);
            Tbl.Head(left, Loc.T("Firma", "Company"), 175, Loc.T("Standort", "Location"), 105, Loc.T("Qualität", "Quality"), 60, Loc.T("Preis", "Price"), 55, Loc.T("Termintreue", "Reliability"), 75, Loc.T("Belegt", "Load"), 50, Loc.T("Erfahrung", "Experience"), 70);
            UiKit.Scroll(left, out var c, 2);
            if (!avail) UiKit.NoEntry(c, why2);
            foreach (var v in Outsource.Market(_kind))
            {
                var vv = v;
                var r = UiKit.Row(c, 26, () => { _vendorId = vv.Id; Rebuild(); }, v.Id == _vendorId);
                Tbl.Cell(r, (v.Id == _vendorId ? "<b>" : "") + v.Name + (v.Id == _vendorId ? "</b>" : ""), 175);
                Tbl.Cell(r, Outsource.CityName(v), 105);
                Tbl.Cell(r, v.Quality.ToString("0"), 60, true);
                Tbl.Cell(r, "×" + v.PriceF.ToString("0.00", Loc.Culture), 55, true);
                Tbl.Cell(r, G.Pct(v.Reliability, 0), 75, true);
                Tbl.Cell(r, Outsource.Load(v) + "/" + v.Slots, 50, true);
                Tbl.Cell(r, v.JobsDone == 0 ? Tbl.Gray("–") : G.Colored((v.Rep >= 0 ? "+" : "") + v.Rep.ToString("0.00", Loc.Culture), v.Rep) + " (" + v.JobsDone + ")", 70, true);
            }
            UiKit.Para(left, Tbl.Gray(Loc.T("Preis = Aufschlag auf die Sachkosten, die dein eigener Raum für dasselbe Paket bezahlen würde. Niedriglohnstandorte sind günstig, holen bei der Qualität aber erst über die Jahre auf und arbeiten in anderen Zeitzonen.",
                                            "Price = premium on the material cost your own room would pay for the same package. Low-wage locations are cheap but only catch up in quality over the years and work in other time zones.")), 11);

            if (_kind == Outsource.KLive) { UiKit.Header(right, Loc.T("Live-Betrieb", "Live operations"), "iconMMOWorld"); UiKit.Para(right, Loc.T("Betreiber übernehmen MMOs und F2P-Spiele nach dem Release. Den Vertrag schließt du im Reiter „Server & Live“.", "Operators take over MMOs and F2P games after release. You sign the contract in the \"Servers & live\" tab."), 13); return; }
            if (_kind >= Outsource.KSupport)
            {
                UiKit.Header(right, Outsource.KindName(_kind), Outsource.KindIcon(_kind));
                UiKit.Para(right, _kind == Outsource.KSupport ? Loc.T("Callcenter beantworten Anrufe deiner Kunden. Preis je Anruf nach Lohnniveau, Erledigungsquote nach Qualität.", "Call centres answer your customers' calls. Price per call by wage level, completion rate by quality.")
                    : _kind == Outsource.KMarketing ? Loc.T("Werbeagenturen führen die Kampagnen deines Spiels aus – parallel zu deiner eigenen Marketingabteilung, gegen einen Aufschlag.", "Ad agencies run your game's campaigns – in parallel to your own marketing department, for a premium.")
                    : Loc.T("Logistiker übernehmen Lager und Versand deines Fanshops; Lizenznehmer produzieren und verkaufen selbst und zahlen dir Lizenzgebühren.", "Logistics firms take over warehousing and shipping of your fan shop; licensees produce and sell themselves and pay you royalties."), 13);
                UiKit.Button(right, Loc.T("Zum Vertrag", "Go to contract"), () => { Tab = _kind == Outsource.KMarketing ? 7 : 6; Rebuild(); }, 200, 30);
                return;
            }
            UiKit.Header(right, Loc.T("Neuer Auftrag", "New job"), Outsource.KindIcon(_kind));
            var games = Outsource.GamesInDevelopment.ToList();
            if (games.Count == 0) { UiKit.Para(right, Loc.T("Kein eigenes Spiel in Entwicklung.", "No own game in development."), 13); return; }
            if (!games.Any(g => g.myID == _gameId)) { _gameId = games[0].myID; _slots.Clear(); }
            var game = G.Game(_gameId);
            DropRow(right, Loc.T("Spiel", "Game"), games.Select(g => g.GetNameSimple() + " (" + G.SizeName(g.gameSize) + ")").ToList(), games.FindIndex(g => g.myID == _gameId), i => { _gameId = games[i].myID; _slots.Clear(); Rebuild(); }, 120, 300);
            var v0 = Outsource.VendorById(_vendorId);
            if (v0 == null || v0.Kind != _kind || v0.Closed) { UiKit.Para(right, Tbl.Gray(Loc.T("Links einen Dienstleister anklicken.", "Click a vendor on the left.")), 13); return; }
            UiKit.KV(right, Loc.T("Dienstleister", "Vendor"), "<b>" + v0.Name + "</b> · " + Outsource.CityName(v0), 120, 13);
            var open = Outsource.OpenSlots(game, _kind, out string note);
            _slots.RemoveWhere(s => !open.Contains(s));
            if (open.Count == 0) UiKit.Label(right, Tbl.Gray(Loc.T("Alle Arbeitspakete dieses Bereichs sind erledigt oder vergeben.", "All packages of this area are done or assigned.")), 13);
            var grid = UiKit.HBox(right, 28, 4);
            int n = 0;
            foreach (int s in open)
            {
                int ss = s;
                if (n++ == 3) grid = UiKit.HBox(right, 28, 4);
                Outsource.MenuData(_kind, s, game, out int cost, out _);
                UiKit.Toggle(grid, Loc.T("Paket ", "Package ") + (s + 1) + " (" + G.MoneyShort(cost) + ")", _slots.Contains(s), on => { if (on) _slots.Add(ss); else _slots.Remove(ss); Rebuild(); }, 160, 24);
            }
            if (note != null) UiKit.Label(right, Tbl.Gray(note), 11);
            if (open.Count > 0) UiKit.Button(right, Loc.T("Alle offenen Pakete", "All open packages"), () => { foreach (int s in open) _slots.Add(s); Rebuild(); }, 200, 26);
            if (_kind == Outsource.KQa) UiKit.Toggle(right, Loc.T("Zusätzlich Bugs suchen und beheben", "Also find and fix bugs"), _bug, on => { _bug = on; Rebuild(); }, 360, 24);
            var sel = _slots.OrderBy(x => x).ToList();
            bool bug = _kind == Outsource.KQa && _bug;
            if (sel.Count > 0 || bug)
            {
                var q = Outsource.GetQuote(v0, game, sel, bug);
                UiKit.Separator(right);
                UiKit.KV(right, Loc.T("Preis", "Price"), "<b>" + G.MoneyShort(q.Price) + "</b>" + (q.BugPrice > 0 ? Tbl.Gray(Loc.T($" (davon Bugtest {G.MoneyShort(q.BugPrice)})", $" (bug test {G.MoneyShort(q.BugPrice)})")) : ""), 200, 13);
                UiKit.KV(right, Loc.T("Dauer", "Duration"), G.Weeks(q.Weeks), 200, 13);
                UiKit.KV(right, Loc.T("Erwartete Punkte", "Expected points"), "~" + q.ExpPoints.ToString("0") + Tbl.Gray(" (±" + (15 + (1 - v0.Reliability) * 35).ToString("0") + " %)"), 200, 13);
                UiKit.KV(right, Loc.T("Zahlung", "Payment"), Loc.T("25 % sofort, Rest wöchentlich", "25% now, rest weekly"), 200, 13);
                foreach (var t in q.Notes) UiKit.Label(right, Tbl.Gray("• " + t), 11);
                UiKit.BigButton(right, Loc.T("Beauftragen", "Commission"), Outsource.KindIcon(_kind), () => { Result(Outsource.StartJob(v0, game, sel, bug), Loc.T("Auftrag erteilt.", "Job placed.")); _slots.Clear(); }, 300, 38);
            }
        }

        // ================================================================== Aufträge
        void Jobs(RectTransform body)
        {
            Tbl.Head(body, Loc.T("Spiel", "Game"), 180, Loc.T("Bereich", "Area"), 120, Loc.T("Dienstleister", "Vendor"), 170, Loc.T("Pakete", "Pkgs"), 50, Loc.T("Fortschritt", "Progress"), 170, Loc.T("Gezahlt", "Paid"), 90, Loc.T("Preis", "Price"), 90, Loc.T("Punkte", "Points"), 70, "", 110);
            UiKit.Scroll(body, out var c, 2);
            var list = O.Jobs.OrderBy(j => j.Status == 0 ? 0 : 1).ThenByDescending(j => j.Id).Take(80).ToList();
            if (list.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Aufträge. Wähle im Reiter „Dienstleister“ ein Spiel und eine Firma.", "No jobs yet. Pick a game and a company in the \"Vendors\" tab."));
            foreach (var j in list)
            {
                var r = Tbl.Row(c, j.Status == 0);
                Tbl.Cell(r, j.GameName, 180); Tbl.Cell(r, Outsource.KindName(j.Kind), 120); Tbl.Cell(r, Outsource.VendorName(j.VendorId), 170);
                Tbl.Cell(r, j.Adds.Count + (j.Bugfix ? "+B" : ""), 50, true);
                if (j.Status == 0) UiKit.Bar(r, j.TotalWeeks > 0 ? (float)j.WeeksDone / j.TotalWeeks : 0, UiKit.Blue, $"{j.WeeksDone}/{j.TotalWeeks}" + (j.DelayWeeks > 0 ? Loc.T($" (+{j.DelayWeeks} Verzug)", $" (+{j.DelayWeeks} delay)") : ""), 170, 18);
                else Tbl.Cell(r, j.Status == 1 ? Tbl.Green(Loc.T("geliefert", "delivered")) : Tbl.Gray(Loc.T("beendet", "ended")), 170);
                Tbl.Cell(r, G.MoneyShort(j.Paid), 90, true); Tbl.Cell(r, G.MoneyShort(j.Price), 90, true); Tbl.Cell(r, j.PointsAdded.ToString("0"), 70, true);
                var jj = j;
                if (j.Status == 0) UiKit.Button(r, Loc.T("Abbrechen", "Cancel"), () => { Outsource.CancelJob(jj); Rebuild(); }, 100, 22, Loc.T("Geliefertes bleibt, der Rest wird nicht bezahlt.", "Deliveries stay, the rest isn't paid."));
            }
        }

        // ================================================================== Server & Live-Betrieb
        void Servers(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 540, 0);
            var right = UiKit.ScrollCol(cols);
            // ------------------------------------------------ Server
            UiKit.Header(left, Loc.T("Server mieten", "Rent servers"), "iconServerraum");
            long own = 0, used = 0; int rooms = 0;
            try { foreach (var r in G.M.arrayRoomScripts) if (r && r.typ == 15) { rooms++; own += r.GetServerplatz(); used += r.serverplatzUsed; } } catch { }
            long rented = O.HostApplied;
            UiKit.KV(left, Loc.T("Serverräume", "Server rooms"), rooms.ToString(), 250, 13);
            UiKit.KV(left, Loc.T("Kapazität eigene Server", "Own server capacity"), G.Num(Math.Max(0, own - rented)), 250, 13);
            UiKit.KV(left, Loc.T("Gemietet (eingerechnet)", "Rented (included)"), G.Num(rented), 250, 13);
            UiKit.KV(left, Loc.T("Belegt diese Woche", "Used this week"), G.Num(used) + " / " + G.Num(own), 250, 13);
            if (own > 0 && used >= own) UiKit.Label(left, Tbl.Red(Loc.T("Server voll: Neue Abonnenten bleiben aus, überzählige springen ab.", "Servers full: new subscribers stay away, excess ones leave.")), 12);
            var models = new List<int>();
            for (int m = 0; m < 2; m++) if (Outsource.HostingAvailable(m, out _)) models.Add(m);
            if (models.Count == 0) { Outsource.HostingAvailable(0, out string w); UiKit.Label(left, Tbl.Gray(w), 12); }
            else
            {
                if (!models.Contains(_hostModel)) _hostModel = models.Last();
                DropRow(left, Loc.T("Modell", "Model"), models.Select(m => m == 0 ? Loc.T("Rechenzentrum (12 Monate fest)", "Data centre (12 months fixed)") : Loc.T("Cloud (monatlich kündbar)", "Cloud (monthly)")).ToList(), models.IndexOf(_hostModel), i => { _hostModel = models[i]; Rebuild(); }, 160, 300);
                DropRow(left, Loc.T("Paket", "Package"), Outsource.Packages.Select(p => G.Num(p) + Loc.T(" Plätze", " slots")).ToList(), _hostPkg, i => { _hostPkg = i; Rebuild(); }, 160, 300);
                double monthly = Outsource.Packages[_hostPkg] / 1000.0 * Outsource.PricePer1000(_hostModel, G.YearF);
                UiKit.KV(left, Loc.T("Kosten pro Monat", "Cost per month"), "<b>" + G.MoneyShort(monthly) + "</b>" + Tbl.Gray(Loc.T($" · Einrichtung {G.MoneyShort(_hostModel == 0 ? monthly : monthly * 0.1)}", $" · setup {G.MoneyShort(_hostModel == 0 ? monthly : monthly * 0.1)}")), 160, 13);
                UiKit.Para(left, Tbl.Gray(Loc.T("1 Serverplatz trägt einen Abonnenten oder aktiven Spieler. Die Miete kostet je Platz mehr als eigene Server, braucht aber keine Investition und keinen Raum. Ein eigener Serverraum dient als Anbindung.", "1 server slot carries one subscriber or active player. Rent costs more per slot than own servers but needs no investment and no room. One own server room serves as uplink.")), 11);
                UiKit.BigButton(left, Loc.T("Server mieten", "Rent servers"), "iconServerraum", () => Result(Outsource.RentServers(_hostModel, _hostPkg), Loc.T("Server gemietet.", "Servers rented.")), 280, 36);
            }
            foreach (var h in O.Hosting.Where(x => x.Active))
            {
                var hh = h;
                var r = UiKit.HBox(left, 26, 6);
                UiKit.Label(r, $"<b>{h.Provider}</b> · {G.Num(h.Capacity)} · {G.MoneyShort(h.MonthlyCost)}/{Loc.T("Monat", "month")}" + (h.Model == 0 && G.Now < h.MinUntilWeek ? Tbl.Gray(Loc.T($" · fest bis {G.MonthYear(h.MinUntilWeek)}", $" · fixed until {G.MonthYear(h.MinUntilWeek)}")) : ""), 12, 380);
                double pen = Outsource.EndPenalty(h);
                UiKit.Button(r, pen > 0 ? Loc.T("Kündigen", "Terminate") + " (" + G.MoneyShort(pen) + ")" : Loc.T("Kündigen", "Terminate"), () => Result(Outsource.EndHosting(hh), Loc.T("Gekündigt.", "Terminated.")), 140, 24, Loc.T("Achtung: Überzählige Abonnenten springen ab, wenn die Kapazität fehlt.", "Careful: excess subscribers leave when capacity is missing."));
            }

            // ------------------------------------------------ Live-Betrieb
            UiKit.Header(right, Loc.T("Live-Betrieb abgeben", "Hand over live operations"), "iconMMOWorld");
            if (!Outsource.KindAvailable(Outsource.KLive, out string lw)) UiKit.Label(right, Tbl.Gray(lw), 12);
            else
            {
                var games = Outsource.LiveCandidates.ToList();
                var ops = Outsource.Market(Outsource.KLive).Where(Outsource.HasCapacity).ToList();
                if (games.Count == 0) UiKit.Label(right, Tbl.Gray(Loc.T("Kein eigenes MMO oder F2P-Spiel im Handel.", "No own MMO or F2P game on the market.")), 12);
                else if (ops.Count == 0) UiKit.Label(right, Tbl.Gray(Loc.T("Kein Betreiber mit freier Kapazität.", "No operator with free capacity.")), 12);
                else
                {
                    if (!games.Any(g => g.myID == _liveGame)) _liveGame = games[0].myID;
                    if (!ops.Any(v => v.Id == _liveVendor)) _liveVendor = ops[0].Id;
                    var g0 = G.Game(_liveGame); var v0 = Outsource.VendorById(_liveVendor);
                    DropRow(right, Loc.T("Spiel", "Game"), games.Select(g => g.GetNameSimple() + (g.gameTyp == 1 ? " (MMO)" : " (F2P)")).ToList(), games.FindIndex(g => g.myID == _liveGame), i => { _liveGame = games[i].myID; Rebuild(); }, 130, 320);
                    DropRow(right, Loc.T("Betreiber", "Operator"), ops.Select(v => $"{v.Name} ({v.Quality:0}, {Outsource.CityName(v)})").ToList(), ops.FindIndex(v => v.Id == _liveVendor), i => { _liveVendor = ops[i].Id; Rebuild(); }, 130, 320);
                    DropRow(right, Loc.T("Vergütung", "Payment"), new List<string> { Loc.T("Umsatzbeteiligung", "Revenue share"), Loc.T("Feste Monatsgebühr", "Fixed monthly fee") }, _liveModel, i => { _liveModel = i; Rebuild(); }, 130, 320);
                    UiKit.KV(right, Loc.T("Konditionen", "Terms"), _liveModel == 0 ? G.Pct(Outsource.LiveShare(v0), 0) + Loc.T(" von Abo- und In-App-Umsatz", " of subscription and in-app revenue") : G.MoneyShort(Outsource.LiveFee(v0, g0)) + Loc.T(" im Monat", " per month"), 130, 13);
                    UiKit.KV(right, Loc.T("Pflege", "Upkeep"), Loc.T($"+{Outsource.LiveInterest(v0):0.0} Interesse/Monat, Content-Updates alle 3–5 Monate", $"+{Outsource.LiveInterest(v0):0.0} interest/month, content updates every 3–5 months"), 130, 13);
                    UiKit.Para(right, Tbl.Gray(Loc.T("Ohne Pflege verliert ein eigenes Online-Spiel etwa 1,2–2 Interessepunkte im Monat. Deine Räume werden frei; eigene Updates bleiben möglich.", "Without upkeep an own online game loses about 1.2–2 interest points a month. Your rooms become free; own updates remain possible.")), 11);
                    UiKit.BigButton(right, Loc.T("Betrieb übergeben", "Hand over operation"), "iconMMOWorld", () => Result(Outsource.StartLiveOps(v0, g0, _liveModel), Loc.T("Vertrag geschlossen.", "Contract signed.")), 280, 36);
                }
            }
            foreach (var l in O.LiveOps.Where(x => x.Active))
            {
                var ll = l;
                var r = UiKit.HBox(right, 26, 6);
                UiKit.Label(r, $"<b>{l.GameName}</b> · {Outsource.VendorName(l.VendorId)} · {Loc.T("gezahlt", "paid")} {G.MoneyShort(l.PaidTotal)} · +{l.InterestAdded:0} {Loc.T("Interesse", "interest")}", 12, 390);
                UiKit.Button(r, Loc.T("Zurückholen", "Take back") + " (" + G.MoneyShort(Outsource.Buyout(l)) + ")", () => Result(Outsource.EndLiveOps(ll), Loc.T("Betrieb zurückgeholt.", "Operation taken back.")), 170, 24);
            }
        }

        // ================================================================== Tochterstudios
        void Helps(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 540, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Tochterstudio hilft bei deinem Spiel", "Subsidiary helps with your game"), "iconTochterfirma");
            UiKit.Para(left, Tbl.Gray(Loc.T("Ein freies Tochterstudio arbeitet an einem deiner Spiele mit: Es verkürzt die Entwicklung und bringt Punkte in Gameplay, Grafik, Sound und Technik. Du zahlst die Gehälter des Studios, die in die Kosten des Spiels eingehen. Jedes weitere Studio bringt durch Abstimmung weniger (2. Studio 80 %, 3. Studio 60 %). Mehrere Töchter an einem Tochter-Auftrag geht über „Co-Development“ im Fenster Tochterfirmen-Aufträge.",
                                                "A free subsidiary works on one of your games: it shortens development and adds points to gameplay, graphics, sound and tech. You pay the studio's salaries, which count towards the game's costs. Each additional studio adds less due to coordination (2nd 80%, 3rd 60%). Several subsidiaries on one subsidiary order works via \"co-development\" in the subsidiary orders window.")), 12);
            var subs = Outsource.HelpCandidates.ToList();
            var games = Outsource.GamesInDevelopment.ToList();
            if (subs.Count == 0) UiKit.Label(left, Tbl.Gray(Loc.T("Kein freies Tochterstudio (alle haben einen Auftrag oder helfen schon).", "No free subsidiary (all have an order or already help).")), 12);
            else if (games.Count == 0) UiKit.Label(left, Tbl.Gray(Loc.T("Kein eigenes Spiel in Entwicklung.", "No own game in development.")), 12);
            else
            {
                if (!subs.Any(p => p.myID == _helpSub)) _helpSub = subs[0].myID;
                if (!games.Any(g => g.myID == _helpGame)) _helpGame = games[0].myID;
                var p0 = G.Pub(_helpSub); var g0 = G.Game(_helpGame);
                DropRow(left, Loc.T("Studio", "Studio"), subs.Select(p => $"{p.GetName()} ({p.stars:0}★, {Outsource.Headcount(p)} {Loc.T("Leute", "people")})").ToList(), subs.FindIndex(p => p.myID == _helpSub), i => { _helpSub = subs[i].myID; Rebuild(); }, 120, 360);
                DropRow(left, Loc.T("Spiel", "Game"), games.Select(g => g.GetNameSimple()).ToList(), games.FindIndex(g => g.myID == _helpGame), i => { _helpGame = games[i].myID; Rebuild(); }, 120, 360);
                Text cost = null;
                SliderRow(left, Loc.T("Kapazität", "Capacity"), 0.25f, 1f, _helpShare, false, v => G.Pct(v, 0), v => { _helpShare = (float)Math.Round(v * 4) / 4f; if (cost) cost.text = G.MoneyShort(Outsource.HelpWeeklyCost(p0, _helpShare) * 4) + Loc.T(" im Monat", " per month"); }, 120, 260);
                var cr = UiKit.HBox(left, 26, 8);
                UiKit.Label(cr, Loc.T("Kosten", "Cost"), 13, 120);
                cost = UiKit.Label(cr, G.MoneyShort(Outsource.HelpWeeklyCost(p0, _helpShare) * 4) + Loc.T(" im Monat", " per month"), 13, -1);
                int already = Outsource.O.Helps.Count(h => h.Active && h.GameId == _helpGame);
                if (already > 0) UiKit.Label(left, Tbl.Gray(Loc.T($"Schon {already} Studio(s) an diesem Spiel: Wirkung dieses Studios {G.Pct(Outsource.Coordination(already), 0)}.", $"Already {already} studio(s) on this game: this studio's effect {G.Pct(Outsource.Coordination(already), 0)}.")), 12);
                UiKit.BigButton(left, Loc.T("Unterstützung starten", "Start support"), "iconTochterfirma", () => Result(Outsource.StartHelp(p0, g0, _helpShare), Loc.T("Studio unterstützt jetzt das Spiel.", "Studio now supports the game.")), 300, 36);
            }

            UiKit.Header(right, Loc.T("Laufende Unterstützung", "Active support"), "iconNewAufgaben");
            var act = O.Helps.Where(h => h.Active).ToList();
            if (act.Count == 0) UiKit.Label(right, Tbl.Gray(Loc.T("Keine.", "None.")), 12);
            foreach (var h in act)
            {
                var hh = h; var p = G.Pub(h.PubId);
                var r = UiKit.HBox(right, 26, 6);
                UiKit.Label(r, $"<b>{(p ? p.GetName() : "?")}</b> → {h.GameName} · {G.Pct(h.Share, 0)} · {G.MoneyShort(h.CostTotal)} · +{h.PointsAdded:0} {Loc.T("Punkte", "points")}", 12, 420);
                UiKit.Button(r, Loc.T("Beenden", "End"), () => { Outsource.EndHelp(hh, Loc.T("vom Spieler beendet", "ended by player")); Rebuild(); }, 90, 24);
            }
            var done = O.Helps.Where(h => !h.Active).Reverse().Take(12).ToList();
            if (done.Count > 0)
            {
                UiKit.Separator(right);
                foreach (var h in done) { var p = G.Pub(h.PubId); UiKit.Label(right, Tbl.Gray($"{(p ? p.GetName() : "?")} → {h.GameName}: {G.MoneyShort(h.CostTotal)}, +{h.PointsAdded:0}"), 11); }
            }
        }

        // ================================================================== IP-Aufträge
        void IpDeals(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 560, 0);
            var right = UiKit.VBox(cols, 4);
            UiKit.Header(left, Loc.T("Fremdstudio beauftragen", "Commission an external studio"), "iconIP");
            var kinds = Commissions.Kinds.Where(k => k != 9 || G.Year >= 2008).ToList();
            if (!kinds.Contains(_ipKind)) _ipKind = kinds[0];
            DropRow(left, Loc.T("Art", "Type"), kinds.Select(Commissions.KindName).ToList(), kinds.IndexOf(_ipKind), i => { _ipKind = kinds[i]; _ipBase = -1; Rebuild(); }, 150, 330);
            var bases = Commissions.Bases(_ipKind).OrderByDescending(g => g.date_year * 12 + g.date_month).Take(150).ToList();
            if (bases.Count == 0) { UiKit.Label(left, Tbl.Gray(Loc.T("Keine passende eigene IP (erschienen, in deinem Besitz, für diese Art geeignet).", "No suitable own IP (released, owned by you, fit for this type).")), 12); RightList(right); return; }
            if (!bases.Any(g => g.myID == _ipBase)) { _ipBase = bases[0].myID; _ipSize = -1; }
            var b = G.Game(_ipBase);
            DropRow(left, Loc.T("IP / Basisspiel", "IP / base game"), bases.Select(g => $"{g.GetNameSimple()} ({g.date_year}, {g.reviewTotal} %)").ToList(), bases.FindIndex(g => g.myID == _ipBase), i => { _ipBase = bases[i].myID; _ipSize = -1; Rebuild(); }, 150, 330);
            if (_ipKind == 1 || _ipKind == 2)
            {
                int max = Econ.MaxSize(G.Year);
                if (_ipSize < 0) _ipSize = Math.Min(b.gameSize, max);
                var sizes = Enumerable.Range(0, max + 1).ToList();
                DropRow(left, Loc.T("Größe", "Size"), sizes.Select(G.SizeName).ToList(), Math.Min(_ipSize, max), i => { _ipSize = sizes[i]; Rebuild(); }, 150, 330);
            }
            DropRow(left, Loc.T("Modell", "Model"), new List<string> { Loc.T("Publisher: du finanzierst und veröffentlichst", "Publisher: you fund and publish"), Loc.T("Lizenz: Studio finanziert und veröffentlicht", "Licence: studio funds and publishes") }, _ipModel, i => { _ipModel = i; Rebuild(); }, 150, 330);
            bool mobile = _ipKind == 9;
            var devs = Commissions.Studios(mobile).OrderByDescending(p => p.stars).Take(60).ToList();
            if (devs.Count == 0) { UiKit.Label(left, Tbl.Gray(Loc.T("Kein freies Fremdstudio.", "No free external studio.")), 12); RightList(right); return; }
            if (!devs.Any(p => p.myID == _ipDev)) _ipDev = devs[0].myID;
            var dev = G.Pub(_ipDev);
            DropRow(left, Loc.T("Studio", "Studio"), devs.Select(p => $"{p.GetName()} ({p.stars:0}★{(p.publisher ? ", Publisher" : "")})").ToList(), devs.FindIndex(p => p.myID == _ipDev), i => { _ipDev = devs[i].myID; Rebuild(); }, 150, 330);
            var nr = UiKit.HBox(left, 28, 8);
            UiKit.Label(nr, Loc.T("Titel (optional)", "Title (optional)"), 14, 150);
            UiKit.Input(nr, _ipName, s => _ipName = s ?? "", 330, 28, Loc.T("wird automatisch vergeben", "assigned automatically"));

            var spec = Commissions.SpecFor(b, _ipKind, _ipSize < 0 ? b.gameSize : _ipSize);
            spec.Name = _ipName ?? "";
            var q = Commissions.Quote(dev, spec, _ipModel);
            double budget; int weeks;
            if (_ipModel == 0)
            {
                Text fc = null;
                SliderRow(left, Loc.T("Budget", "Budget"), 0.6f, 2f, _ipBudgetF, false, v => G.MoneyShort(q.AskBudget * v) + Tbl.Gray(" (" + G.Pct(v, 0) + ")"), v => { _ipBudgetF = v; if (fc) fc.text = Forecast(dev, spec, q); }, 150, 250);
                SliderRow(left, Loc.T("Zeit", "Time"), 0.7f, 1.6f, _ipWeeksF, false, v => G.Weeks(Math.Max(4, (int)Math.Round(q.AskWeeks * v))) + Tbl.Gray(" (" + G.Pct(v, 0) + ")"), v => { _ipWeeksF = v; if (fc) fc.text = Forecast(dev, spec, q); }, 150, 250);
                budget = q.AskBudget * _ipBudgetF; weeks = Math.Max(4, (int)Math.Round(q.AskWeeks * _ipWeeksF));
                UiKit.KV(left, Loc.T("Forderung des Studios", "Studio's ask"), G.MoneyShort(q.AskBudget) + " · " + G.Weeks(q.AskWeeks), 220, 13);
                UiKit.KV(left, Loc.T("Tantiemen nach Recoup", "Royalties after recoup"), G.Pct(q.Royalty, 0) + Tbl.Gray(Loc.T(" vom Umsatz, erst wenn dein Vorschuss eingespielt ist", " of revenue, only once your advance is recouped")), 220, 13);
                UiKit.KV(left, Loc.T("Zahlung", "Payment"), Loc.T("je 25 % bei Vertrag, Vertical Slice, Alpha, Gold", "25% each at contract, vertical slice, alpha, gold"), 220, 13);
                var fr = UiKit.HBox(left, 26, 8);
                UiKit.Label(fr, Loc.T("Prognose", "Forecast"), 13, 220);
                fc = UiKit.Label(fr, Forecast(dev, spec, q), 13, -1);
            }
            else
            {
                budget = q.OwnBudget; weeks = q.OwnWeeks;
                UiKit.KV(left, Loc.T("Einmalzahlung an dich", "Upfront fee to you"), "<b>" + G.MoneyShort(q.Upfront) + "</b>", 220, 13);
                UiKit.KV(left, Loc.T("Deine Umsatzbeteiligung", "Your revenue share"), G.Pct(q.Royalty, 0), 220, 13);
                UiKit.KV(left, Loc.T("Budget / Zeit des Studios", "Studio's budget / time"), G.MoneyShort(budget) + " · " + G.Weeks(weeks), 220, 13);
                UiKit.KV(left, Loc.T("IP-Stärke", "IP strength"), G.Pct(q.IpStrength, 0), 220, 13);
                spec.Budget = budget; spec.Weeks = weeks;
                double s = Commissions.Score(dev, spec, budget, weeks, q, null);
                UiKit.KV(left, Loc.T("Prognose", "Forecast"), $"{G.Clamp(s - 15, 1, 100):0} – {G.Clamp(s + 15, 1, 100):0} %", 220, 13);
                UiKit.Label(left, Tbl.Gray(Loc.T("Ein schwaches Lizenzspiel schadet dem Ruf der IP; die Kontrolle liegt beim Studio.", "A weak licensed game hurts the IP's reputation; control lies with the studio.")), 11);
            }
            // ---- Vertragsklauseln: Wertungsbonus (frei eingebbar) und Mindestwertung
            double fc0 = Commissions.Score(dev, spec, budget, weeks, q, null);
            int bonusTarget = 0, bonusDouble = 0, minRating = 0; double bonusPct = 0;
            UiKit.Separator(left);
            UiKit.Label(left, "<b>" + Loc.T("Vertragsklauseln", "Contract clauses") + "</b>" + Tbl.Gray(Loc.T($"  (Prognose etwa {fc0:0} %)", $"  (forecast about {fc0:0}%)")), 13);
            if (_ipModel == 0 && ReviewBonus.On)
            {
                var br = UiKit.HBox(left, 30, 6);
                UiKit.Label(br, Loc.T("Bonus ab Wertung", "Bonus from rating"), 13, 150);
                UiKit.Input(br, _bonTarget, v => { _bonTarget = v ?? ""; Rebuild(); }, 60, 28, "–", InputField.ContentType.IntegerNumber);
                UiKit.Label(br, Loc.T("%  Betrag", "%  amount"), 13, 80);
                UiKit.Input(br, _bonAmount, v => { _bonAmount = v ?? ""; Rebuild(); }, 130, 28, G.MoneyShort(budget * 0.1), InputField.ContentType.IntegerNumber);
                UiKit.Label(br, Loc.T("doppelt ab", "double from"), 13, 80);
                UiKit.Input(br, _bonDouble, v => { _bonDouble = v ?? ""; Rebuild(); }, 60, 28, "–", InputField.ContentType.IntegerNumber);
                if (int.TryParse(_bonTarget, out int bt) && bt > 0)
                {
                    bonusTarget = G.Clamp(bt, 1, 99);
                    double amt = double.TryParse(_bonAmount, out double a) && a > 0 ? a : budget * 0.1;
                    bonusPct = amt / Math.Max(1, budget);
                    if (int.TryParse(_bonDouble, out int dbl) && dbl > bonusTarget) bonusDouble = Math.Min(99, dbl);
                    double mot = Commissions.BonusMotivation(bonusTarget, bonusPct, fc0);
                    UiKit.Label(left, Tbl.Gray(Loc.T($"• Du zahlst {G.MoneyShort(amt)} ab {bonusTarget} %{(bonusDouble > 0 ? $", das Doppelte ab {bonusDouble} %" : "")}. Das Studio strengt sich dafür an: etwa +{mot:0.#} Punkte.", $"• You pay {G.MoneyShort(amt)} from {bonusTarget}%{(bonusDouble > 0 ? $", double from {bonusDouble}%" : "")}. The studio tries harder: about +{mot:0.#} points.")), 11);
                }
            }
            var mr = UiKit.HBox(left, 30, 6);
            UiKit.Label(mr, Loc.T("Mindestwertung für die Veröffentlichung", "Minimum rating for release"), 13, 280);
            UiKit.Input(mr, _minRating, v => { _minRating = v ?? ""; Rebuild(); }, 60, 28, "–", InputField.ContentType.IntegerNumber);
            UiKit.Label(mr, "%", 13, 20);
            if (int.TryParse(_minRating, out int mrv) && mrv > 0)
            {
                minRating = G.Clamp(mrv, 1, 99);
                string refuse = Commissions.MinRatingTerms(minRating, fc0, out double prem);
                if (refuse != null) UiKit.Label(left, Tbl.Red("• " + refuse), 11);
                else UiKit.Label(left, Tbl.Gray(_ipModel == 0
                    ? Loc.T($"• Verfehlt das Spiel {minRating} %, entscheidest du: verlängern, neu ansetzen, an ein anderes Studio geben, selbst übernehmen, einstellen oder trotzdem veröffentlichen.{(prem > 0 ? $" Risikoaufschlag des Studios: +{G.Pct(prem, 0)} Budget." : "")}", $"• If the game misses {minRating}%, you decide: extend, restart, hand over to another studio, take it over yourself, shelve or publish anyway.{(prem > 0 ? $" Studio's risk premium: +{G.Pct(prem, 0)} budget." : "")}")
                    : Loc.T($"• Verfehlt das Spiel {minRating} %, kannst du Nachbesserung verlangen oder die Freigabe verweigern.", $"• If the game misses {minRating}%, you can demand rework or refuse approval.")), 11);
            }
            if (q.Refuses) UiKit.Label(left, Tbl.Red(q.Why), 12);
            var notes = new List<string>();
            spec.Budget = budget; spec.Weeks = weeks;
            Commissions.Score(dev, spec, budget, weeks, q, notes);
            foreach (var t in notes) UiKit.Label(left, Tbl.Gray("• " + t), 11);
            UiKit.BigButton(left, Loc.T("Vertrag schließen", "Sign contract"), "iconIP", () =>
            {
                var sp = Commissions.SpecFor(G.Game(_ipBase), _ipKind, _ipSize < 0 ? b.gameSize : _ipSize);
                sp.Name = _ipName ?? "";
                var qq = Commissions.Quote(dev, sp, _ipModel);
                if (_ipModel == 0) { sp.Budget = qq.AskBudget * _ipBudgetF; sp.Weeks = Math.Max(4, (int)Math.Round(qq.AskWeeks * _ipWeeksF)); }
                string err = Commissions.Start(dev, sp, _ipModel, bonusTarget, bonusPct, bonusDouble, minRating);
                if (err == null) { _ipName = ""; _ipBase = -1; _bonTarget = ""; _bonAmount = ""; _bonDouble = ""; _minRating = ""; }
                Result(err, Loc.T("Vertrag geschlossen.", "Contract signed."));
            }, 300, 38);
            RightList(right);
        }

        // ================================================================== Support & Fanshop
        static string VendorLabel(Vendor v) => $"{v.Name} ({v.Quality:0}, {Outsource.CityName(v)})";

        void SupportShop(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 545, 0);
            var right = UiKit.ScrollCol(cols);
            // ------------------------------------------------ Support
            UiKit.Header(left, Loc.T("Kundensupport auslagern", "Outsource customer support"), "iconSupport");
            long calls = 0; bool paidHot = false;
            try { calls = G.M.anrufe; paidHot = G.M.support_kostenpflichtig; } catch { }
            UiKit.KV(left, Loc.T("Offene Anfragen", "Open requests"), G.Num(calls), 200, 13);
            UiKit.KV(left, Loc.T("Hotline", "Hotline"), paidHot ? Loc.T("kostenpflichtig (2 $ je Anruf an dich)", "paid ($2 per call to you)") : Loc.T("kostenlos", "free"), 200, 13);
            if (!Outsource.KindAvailable(OutServices.KSupport, out string sw)) UiKit.Label(left, Tbl.Gray(sw), 12);
            else
            {
                var vs = Outsource.Market(OutServices.KSupport).Where(Outsource.HasCapacity).ToList();
                if (vs.Count == 0) UiKit.Label(left, Tbl.Gray(Loc.T("Kein Callcenter mit freier Kapazität.", "No call centre with free capacity.")), 12);
                else
                {
                    if (!vs.Any(v => v.Id == _supVendor)) _supVendor = vs[0].Id;
                    var v0 = Outsource.VendorById(_supVendor);
                    DropRow(left, Loc.T("Callcenter", "Call centre"), vs.Select(VendorLabel).ToList(), vs.FindIndex(v => v.Id == _supVendor), i => { _supVendor = vs[i].Id; Rebuild(); }, 130, 340);
                    DropRow(left, Loc.T("Leistung", "Service"), new List<string> { Loc.T("Standard", "Standard"), Loc.T("Premium (geschulte Agents, +35 % Preis)", "Premium (trained agents, +35% price)") }, _supModel, i => { _supModel = i; Rebuild(); }, 130, 340);
                    _supPkg = G.Clamp(_supPkg, 0, OutServices.SupportPackages.Length - 1);
                    DropRow(left, Loc.T("Kapazität", "Capacity"), OutServices.SupportPackages.Select(p => G.Num(p) + Loc.T(" Anrufe/Woche", " calls/week")).ToList(), _supPkg, i => { _supPkg = i; Rebuild(); }, 130, 340);
                    int cap = OutServices.SupportPackages[_supPkg];
                    double cpc = OutServices.CostPerCall(v0, _supModel);
                    UiKit.KV(left, Loc.T("Preis je Anruf", "Price per call"), G.Price(cpc), 200, 13);
                    UiKit.KV(left, Loc.T("Erledigungsquote", "Completion rate"), G.Pct(OutServices.Efficiency(v0, _supModel), 0), 200, 13);
                    UiKit.KV(left, Loc.T("Grundgebühr", "Base fee"), G.MoneyShort(cap * cpc * 0.6 * 4) + Loc.T(" im Monat", " per month") + Tbl.Gray(Loc.T(" (60 % der Kapazität, Rest je Anruf)", " (60% of capacity, rest per call)")), 200, 13);
                    UiKit.KV(left, Loc.T("Höchstens im Monat", "At most per month"), G.MoneyShort(cap * cpc * 4), 200, 13);
                    UiKit.KV(left, Loc.T("Mindestlaufzeit", "Minimum term"), G.Weeks(12), 200, 13);
                    UiKit.Label(left, Tbl.Gray(v0.Quality < 40 ? Loc.T("• Schwaches Callcenter: Ein Teil der Anrufer ist hinterher verärgert (Fans).", "• Weak call centre: some callers end up annoyed (fans).")
                                              : v0.Quality >= 80 || _supModel == 1 ? Loc.T("• Guter Support bringt zufriedene Kunden und ein paar Fans.", "• Good support brings happy customers and a few fans.")
                                              : Loc.T("• Solider Support ohne Folgen für die Fans.", "• Solid support without effect on fans.")), 11);
                    UiKit.BigButton(left, Loc.T("Support auslagern", "Outsource support"), "iconSupport", () => Result(OutServices.StartSupport(v0, cap, _supModel), Loc.T("Vertrag geschlossen.", "Contract signed.")), 280, 36);
                }
            }
            ServiceList(left, OutServices.KSupport);

            // ------------------------------------------------ Fanshop
            UiKit.Header(right, Loc.T("Fanshop & Merchandising", "Fan shop & merchandise"), "iconFanshop");
            if (!Outsource.KindAvailable(OutServices.KMerch, out string mw)) { UiKit.Label(right, Tbl.Gray(mw), 12); ServiceList(right, OutServices.KMerch); return; }
            var ms = Outsource.Market(OutServices.KMerch).Where(Outsource.HasCapacity).ToList();
            var ips = OutServices.MyIps().Where(g => OutServices.MerchFor(g.myID) == null).OrderByDescending(g => g.merchGesamtSells != null ? g.merchGesamtSells.Sum() : 0).ToList();
            _merIps.RemoveWhere(id => !ips.Any(g => g.myID == id));
            if (ms.Count == 0) UiKit.Label(right, Tbl.Gray(Loc.T("Kein Partner mit freier Kapazität.", "No partner with free capacity.")), 12);
            else if (ips.Count == 0) UiKit.Label(right, Tbl.Gray(Loc.T("Keine eigene IP ohne Partner.", "No own IP without a partner.")), 12);
            else
            {
                if (!ms.Any(v => v.Id == _merVendor)) _merVendor = ms[0].Id;
                var v0 = Outsource.VendorById(_merVendor);
                DropRow(right, Loc.T("Partner", "Partner"), ms.Select(VendorLabel).ToList(), ms.FindIndex(v => v.Id == _merVendor), i => { _merVendor = ms[i].Id; Rebuild(); }, 120, 360);
                DropRow(right, Loc.T("Modell", "Model"), new List<string> { Loc.T("Logistik: Partner lagert und versendet", "Logistics: partner stores and ships"), Loc.T("Lizenz: Partner produziert und verkauft", "Licence: partner produces and sells") }, _merModel, i => { _merModel = i; Rebuild(); }, 120, 360);
                int cap = 0;
                if (_merModel == 0)
                {
                    _merPkg = G.Clamp(_merPkg, 0, OutServices.MerchPackages.Length - 1);
                    DropRow(right, Loc.T("Kapazität", "Capacity"), OutServices.MerchPackages.Select(p => G.Num(p) + Loc.T(" Artikel/Woche", " items/week")).ToList(), _merPkg, i => { _merPkg = i; Rebuild(); }, 120, 360);
                    cap = OutServices.MerchPackages[_merPkg];
                    double hc = OutServices.HandlingCost(v0);
                    UiKit.KV(right, Loc.T("Versand je Artikel", "Handling per item"), G.Price(hc), 200, 13);
                    UiKit.KV(right, Loc.T("Lagerfläche", "Storage"), G.MoneyShort(cap * hc * 0.25 * 4) + Loc.T(" im Monat", " per month"), 200, 13);
                    UiKit.KV(right, Loc.T("Reichweite", "Reach"), G.Pct(OutServices.FulfillmentReach(v0), 0), 200, 13);
                    UiKit.KV(right, Loc.T("Mindestlaufzeit", "Minimum term"), G.Weeks(12), 200, 13);
                    UiKit.Label(right, Tbl.Gray(Loc.T("Du behältst die Marge (Verkaufspreis − Einkauf) und zahlst Versand und Lager. Dein Fanshop-Raum wird für diese IPs entlastet.", "You keep the margin (sale price − purchase) and pay shipping and storage. Your fan shop room is relieved for these IPs.")), 11);
                }
                else
                {
                    UiKit.KV(right, Loc.T("Lizenzgebühr an dich", "Royalty to you"), G.Pct(OutServices.Royalty(v0), 0) + Loc.T(" vom Verkaufspreis", " of sale price"), 200, 13);
                    UiKit.KV(right, Loc.T("Reichweite", "Reach"), "×" + OutServices.LicenceReach(v0).ToString("0.00", Loc.Culture), 200, 13);
                    UiKit.KV(right, Loc.T("Mindestlaufzeit", "Minimum term"), G.Weeks(48), 200, 13);
                    UiKit.Label(right, Tbl.Gray(Loc.T("Der Lizenznehmer trägt Einkauf, Lager und Risiko und verkauft über den Handel – mehr Stückzahlen, aber nur die Lizenzgebühr für dich.", "The licensee carries purchasing, storage and risk and sells through retail – more units, but only the royalty for you.")), 11);
                }
                UiKit.Label(right, Loc.T("IPs", "IPs"), 13);
                var grid = UiKit.HBox(right, 26, 4); int n = 0;
                foreach (var g in ips.Take(12))
                {
                    int id = g.myID;
                    if (n++ % 2 == 0 && n > 1) grid = UiKit.HBox(right, 26, 4);
                    UiKit.Toggle(grid, g.GetNameSimple(), _merIps.Contains(id), on => { if (on) _merIps.Add(id); else _merIps.Remove(id); Rebuild(); }, 260, 24);
                }
                UiKit.BigButton(right, Loc.T("Vertrag schließen", "Sign contract"), "iconFanshop", () => { string err = OutServices.StartMerch(v0, _merModel, cap, _merIps.ToList()); if (err == null) _merIps.Clear(); Result(err, Loc.T("Vertrag geschlossen.", "Contract signed.")); }, 280, 36);
            }
            ServiceList(right, OutServices.KMerch);
        }

        // ================================================================== Marketing
        void MarketingTab(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 560, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Werbeagentur beauftragen", "Hire an ad agency"), "iconMarketing");
            var vs = Outsource.Market(OutServices.KMarketing).Where(Outsource.HasCapacity).ToList();
            var games = OutServices.MarketingTargets().Where(g => !OutServices.Active(OutServices.KMarketing).Any(x => x.GameId == g.myID)).ToList();
            if (OutServices.CampaignCount == 0) UiKit.Label(left, Tbl.Gray(Loc.T("Marketing-Daten des Spiels nicht gefunden.", "Game's marketing data not found.")), 12);
            else if (vs.Count == 0) UiKit.Label(left, Tbl.Gray(Loc.T("Keine Agentur mit freier Kapazität.", "No agency with free capacity.")), 12);
            else if (games.Count == 0) UiKit.Label(left, Tbl.Gray(Loc.T("Kein eigenes Spiel ohne laufende Agentur-Kampagne (in Entwicklung oder im Handel).", "No own game without a running agency campaign (in development or on the market).")), 12);
            else
            {
                if (!vs.Any(v => v.Id == _mktVendor)) _mktVendor = vs[0].Id;
                if (!games.Any(g => g.myID == _mktGame)) _mktGame = games[0].myID;
                var v0 = Outsource.VendorById(_mktVendor); var g0 = G.Game(_mktGame);
                DropRow(left, Loc.T("Agentur", "Agency"), vs.Select(v => VendorLabel(v) + " · +" + G.Pct(OutServices.AgencyFee(v), 0)).ToList(), vs.FindIndex(v => v.Id == _mktVendor), i => { _mktVendor = vs[i].Id; Rebuild(); }, 120, 380);
                DropRow(left, Loc.T("Spiel", "Game"), games.Select(g => g.GetNameSimple() + " · Hype " + g.hype.ToString("0") + (g.inDevelopment ? Loc.T(" · in Entwicklung", " · in development") : "")).ToList(), games.FindIndex(g => g.myID == _mktGame), i => { _mktGame = games[i].myID; Rebuild(); }, 120, 380);
                var camps = Enumerable.Range(0, OutServices.CampaignCount).Where(OutServices.CampaignUnlocked).ToList();
                if (!camps.Contains(_mktCamp)) _mktCamp = camps.Last();
                DropRow(left, Loc.T("Kampagne", "Campaign"), camps.Select(k => OutServices.CampaignName(k) + " (" + G.MoneyShort(OutServices.CampaignQuote(v0, k)) + ")").ToList(), camps.IndexOf(_mktCamp), i => { _mktCamp = camps[i]; Rebuild(); }, 120, 380);
                UiKit.Toggle(left, Loc.T("Dauerbetreuung: wiederholen bis 12 Wochen nach Release", "Retainer: repeat until 12 weeks after release"), _mktRetainer, on => { _mktRetainer = on; Rebuild(); }, 500, 24);
                int k0 = _mktCamp, cap = OutServices.CampaignMax(k0) + OutServices.MaxBonus(v0);
                UiKit.KV(left, Loc.T("Preis", "Price"), "<b>" + G.MoneyShort(OutServices.CampaignQuote(v0, k0)) + "</b>" + Tbl.Gray(Loc.T($" (Kampagne {G.MoneyShort(OutServices.CampaignPrice(k0))} + {G.Pct(OutServices.AgencyFee(v0), 0)} Agentur)", $" (campaign {G.MoneyShort(OutServices.CampaignPrice(k0))} + {G.Pct(OutServices.AgencyFee(v0), 0)} agency)")), 200, 13);
                UiKit.KV(left, Loc.T("Zahlung", "Payment"), Loc.T("50 % sofort, 50 % bei Abschluss", "50% now, 50% on completion"), 200, 13);
                UiKit.KV(left, Loc.T("Dauer", "Duration"), G.Weeks(OutServices.CampaignWeeks(k0)) + Tbl.Gray(Loc.T($" (Termintreue {G.Pct(v0.Reliability, 0)})", $" (reliability {G.Pct(v0.Reliability, 0)})")), 200, 13);
                UiKit.KV(left, Loc.T("Hype", "Hype"), "+" + (OutServices.CampaignHype(k0) * OutServices.HypeFactor(v0)).ToString("0") + Loc.T($", höchstens {cap}", $", at most {cap}"), 200, 13);
                if (g0.hype >= cap) UiKit.Label(left, Tbl.Red(Loc.T("Das Spiel hat den Höchst-Hype dieser Kampagne schon erreicht.", "The game has already reached this campaign's hype cap.")), 12);
                if (Fairs.On && g0.inDevelopment && !Fairs.IsAnnounced(g0)) UiKit.Label(left, Tbl.Gray(Loc.T("• Noch nicht angekündigt: Die Agentur kündigt das Spiel mit der Kampagne offiziell an.", "• Not announced yet: the agency officially announces the game with the campaign.")), 11);
                UiKit.BigButton(left, Loc.T("Kampagne buchen", "Book campaign"), "iconMarketing", () => Result(OutServices.StartMarketing(v0, g0, _mktCamp, _mktRetainer), Loc.T("Kampagne gebucht.", "Campaign booked.")), 280, 36);
            }
            UiKit.Para(left, Tbl.Gray(Loc.T("Agenturen arbeiten zusätzlich zu deiner eigenen Marketingabteilung. Die Kosten stehen in der Bilanz unter Marketing & Support und zählen zu den Marketingkosten des Spiels.", "Agencies work in addition to your own marketing department. The costs appear under marketing & support and count towards the game's marketing costs.")), 11);
            UiKit.Header(right, Loc.T("Kampagnen", "Campaigns"), "iconNewAufgaben");
            ServiceList(right, OutServices.KMarketing, false);
        }

        // ================================================================== Verträge einer Sparte
        void ServiceList(Transform parent, int kind, bool header = true)
        {
            var act = O.Services.Where(s => s.Active && s.Kind == kind).ToList();
            var done = O.Services.Where(s => !s.Active && s.Kind == kind).Reverse().Take(6).ToList();
            if (act.Count == 0 && done.Count == 0) { if (!header) UiKit.Label(parent, Tbl.Gray(Loc.T("Noch keine.", "None yet.")), 12); return; }
            if (header) UiKit.Separator(parent);
            foreach (var s in act)
            {
                var box = UiKit.VBox(parent, 2, 2);
                UiKit.Label(box, $"<b>{Outsource.VendorName(s.VendorId)}</b> · {OutServices.Describe(s)}" + (s.Paused ? Tbl.Red(Loc.T(" · pausiert", " · paused")) : ""), 12);
                string stat = Loc.T("gezahlt ", "paid ") + G.MoneyShort(s.PaidTotal);
                if (s.Kind == OutServices.KSupport) stat += " · " + G.Num(s.Handled) + Loc.T(" Anrufe", " calls") + (s.RevenueTotal > 0 ? " · " + Loc.T("Gebühren ", "fees ") + G.MoneyShort(s.RevenueTotal) : "");
                else if (s.Kind == OutServices.KMarketing) stat += " · +" + s.HypeAdded.ToString("0") + " Hype · " + s.Handled + Loc.T(" Kampagnen", " campaigns");
                else stat += " · " + G.Num(s.Handled) + Loc.T(" Artikel · Erlös ", " items · income ") + G.MoneyShort(s.RevenueTotal);
                if (s.MinUntilWeek > G.Now) stat += Tbl.Gray(Loc.T(" · fest bis ", " · fixed until ") + G.MonthYear(s.MinUntilWeek));
                UiKit.Label(box, Tbl.Gray(stat), 11);
                ServiceControls(box, s);
            }
            foreach (var s in done) UiKit.Label(parent, Tbl.Gray($"{Outsource.VendorName(s.VendorId)} · {OutServices.Describe(s)} · {G.MoneyShort(s.PaidTotal)}" + (s.EndReason.Length > 0 ? " · " + s.EndReason : "")), 11);
        }

        void ServiceControls(Transform parent, ServiceContract s, float h = 24)
        {
            var r = UiKit.HBox(parent, h + 2, 6);
            if (OutServices.CanPause(s, out _))
                UiKit.Button(r, s.Paused ? Loc.T("Fortsetzen", "Resume") : Loc.T("Pausieren", "Pause"), () => Result(OutServices.SetPaused(s, !s.Paused)), 110, h, OutServices.PauseNote(s));
            if (s.Kind == OutServices.KSupport || (s.Kind == OutServices.KMerch && s.Model == 0))
            {
                var pk = s.Kind == OutServices.KSupport ? OutServices.SupportPackages : OutServices.MerchPackages;
                int idx = 0; for (int i = 0; i < pk.Length; i++) if (Math.Abs(pk[i] - s.Capacity) < Math.Abs(pk[idx] - s.Capacity)) idx = i;
                UiKit.Dropdown(r, pk.Select(p => G.Num(p) + (s.Kind == OutServices.KSupport ? Loc.T(" Anrufe", " calls") : Loc.T(" Artikel", " items"))).ToList(), idx, i => { OutServices.SetCapacity(s, pk[i]); Rebuild(); }, 150, h);
            }
            double pen = OutServices.EndPenalty(s);
            UiKit.Button(r, pen > 0 ? Loc.T("Kündigen", "Terminate") + " (" + G.MoneyShort(pen) + ")" : Loc.T("Kündigen", "Terminate"), () => Result(OutServices.Cancel(s), Loc.T("Gekündigt.", "Terminated.")), 150, h, s.Kind == OutServices.KMarketing ? Loc.T("Die Anzahlung ist verloren.", "The down payment is lost.") : null);
        }

        // ================================================================== Alle Verträge
        class Line { public int Cat; public string Area, Partner, Subject, Status; public double Monthly, Paid; public Action<Transform> Controls; }

        static readonly string[] CatNames = { "Entwicklung", "Server", "Live-Betrieb", "Tochterstudios", "IP-Aufträge", "Support", "Marketing", "Fanshop" };
        static readonly string[] CatNamesEn = { "Development", "Servers", "Live ops", "Subsidiaries", "IP deals", "Support", "Marketing", "Fan shop" };

        List<Line> AllLines()
        {
            var l = new List<Line>();
            foreach (var j in O.Jobs.Where(x => x.Status == 0))
            {
                var jj = j; int left = Math.Max(1, j.TotalWeeks - j.WeeksDone);
                l.Add(new Line { Cat = 0, Area = Outsource.KindName(j.Kind), Partner = Outsource.VendorName(j.VendorId), Subject = j.GameName + " · " + j.Adds.Count + Loc.T(" Pakete", " pkgs") + (j.Bugfix ? " + Bugs" : ""), Monthly = Math.Max(0, j.Price - j.Paid) / left * 4, Paid = j.Paid,
                    Status = $"{j.WeeksDone}/{j.TotalWeeks} " + Loc.T("Wo.", "wk"), Controls = r => UiKit.Button(r, Loc.T("Abbrechen", "Cancel"), () => { Outsource.CancelJob(jj); Rebuild(); }, 110, 22, Loc.T("Geliefertes bleibt, der Rest wird nicht bezahlt.", "Deliveries stay, the rest isn't paid.")) });
            }
            foreach (var h in O.Hosting.Where(x => x.Active))
            {
                var hh = h; double pen = Outsource.EndPenalty(h);
                l.Add(new Line { Cat = 1, Area = h.Model == 0 ? Loc.T("Rechenzentrum", "Data centre") : "Cloud", Partner = h.Provider, Subject = G.Num(h.Capacity) + Loc.T(" Serverplätze", " server slots"), Monthly = h.MonthlyCost, Paid = h.PaidTotal,
                    Status = h.Model == 0 && G.Now < h.MinUntilWeek ? Loc.T("fest bis ", "fixed to ") + G.MonthYear(h.MinUntilWeek) : Loc.T("monatlich", "monthly"),
                    Controls = r => UiKit.Button(r, pen > 0 ? Loc.T("Kündigen ", "End ") + G.MoneyShort(pen) : Loc.T("Kündigen", "End"), () => Result(Outsource.EndHosting(hh), Loc.T("Gekündigt.", "Terminated.")), 150, 22) });
            }
            foreach (var x in O.LiveOps.Where(y => y.Active))
            {
                var xx = x;
                l.Add(new Line { Cat = 2, Area = Loc.T("Live-Betrieb", "Live ops"), Partner = Outsource.VendorName(x.VendorId), Subject = x.GameName + " · " + (x.Model == 0 ? G.Pct(x.Share, 0) + Loc.T(" vom Umsatz", " of revenue") : Loc.T("Festgebühr", "fixed fee")), Monthly = x.Model == 1 ? x.Fee : 0, Paid = x.PaidTotal,
                    Status = "+" + x.InterestAdded.ToString("0") + Loc.T(" Interesse", " interest"), Controls = r => UiKit.Button(r, Loc.T("Zurückholen ", "Take back ") + G.MoneyShort(Outsource.Buyout(xx)), () => Result(Outsource.EndLiveOps(xx), Loc.T("Betrieb zurückgeholt.", "Operation taken back.")), 170, 22) });
            }
            foreach (var h in O.Helps.Where(x => x.Active))
            {
                var hh = h; var p = G.Pub(h.PubId);
                l.Add(new Line { Cat = 3, Area = Loc.T("Tochterstudio", "Subsidiary"), Partner = p ? p.GetName() : "?", Subject = h.GameName + " · " + G.Pct(h.Share, 0), Monthly = p ? Outsource.HelpWeeklyCost(p, h.Share) * 4 : 0, Paid = h.CostTotal,
                    Status = "+" + h.PointsAdded.ToString("0") + Loc.T(" Punkte", " points"), Controls = r =>
                    {
                        var shares = new[] { 0.25, 0.5, 0.75, 1.0 };
                        int idx = Array.FindIndex(shares, s => Math.Abs(s - hh.Share) < 0.01); if (idx < 0) idx = 3;
                        UiKit.Dropdown(r, shares.Select(s => G.Pct(s, 0)).ToList(), idx, i => { hh.Share = shares[i]; Rebuild(); }, 80, 22);
                        UiKit.Button(r, Loc.T("Beenden", "End"), () => { Outsource.EndHelp(hh, Loc.T("vom Spieler beendet", "ended by player")); Rebuild(); }, 90, 22);
                    } });
            }
            foreach (var c in O.Commissions.Where(x => x.Status <= 1))
            {
                var cc = c;
                l.Add(new Line { Cat = 4, Area = Loc.T("IP-Auftrag", "IP deal"), Partner = c.DevName, Subject = Commissions.Title(c) + " · " + (c.Model == 0 ? "Publisher" : Loc.T("Lizenz", "Licence")) + (c.BonusTarget > 0 ? Loc.T($" · Bonus ab {c.BonusTarget} %", $" · bonus from {c.BonusTarget}%") : ""), Monthly = 0, Paid = c.Paid,
                    Status = c.Status == 1 ? Loc.T("fertig", "finished") : $"{c.Spec.WeeksDone}/{c.Spec.TotalWeeks} " + Loc.T("Wo.", "wk"),
                    Controls = r =>
                    {
                        if (cc.Status == 1) UiKit.Button(r, Loc.T("Veröffentlichen", "Publish"), () => { string err = Commissions.Publish(cc); Result(err); }, 150, 22);
                        else UiKit.Button(r, Loc.T("Abbrechen ", "Cancel ") + G.MoneyShort(Commissions.KillFee(cc)), () => { Commissions.Cancel(cc, Loc.T("vom Spieler abgebrochen", "cancelled by player"), true); Rebuild(); }, 170, 22);
                    } });
            }
            foreach (var s in O.Services.Where(x => x.Active))
            {
                var ss = s;
                int cat = s.Kind == OutServices.KSupport ? 5 : s.Kind == OutServices.KMarketing ? 6 : 7;
                string st = s.Paused ? Tbl.Red(Loc.T("pausiert", "paused")) : s.MinUntilWeek > G.Now ? Loc.T("fest bis ", "fixed to ") + G.MonthYear(s.MinUntilWeek) : Loc.T("aktiv", "active");
                l.Add(new Line { Cat = cat, Area = Outsource.KindName(s.Kind), Partner = Outsource.VendorName(s.VendorId), Subject = OutServices.Describe(s), Monthly = OutServices.MonthlyCost(s), Paid = s.PaidTotal, Status = st,
                    Controls = r =>
                    {
                        if (OutServices.CanPause(ss, out _)) UiKit.Button(r, ss.Paused ? Loc.T("Fortsetzen", "Resume") : Loc.T("Pausieren", "Pause"), () => Result(OutServices.SetPaused(ss, !ss.Paused)), 100, 22, OutServices.PauseNote(ss));
                        double pen = OutServices.EndPenalty(ss);
                        UiKit.Button(r, pen > 0 ? Loc.T("Kündigen ", "End ") + G.MoneyShort(pen) : Loc.T("Kündigen", "End"), () => Result(OutServices.Cancel(ss), Loc.T("Gekündigt.", "Terminated.")), 130, 22);
                    } });
            }
            return l;
        }

        void AllContracts(RectTransform body)
        {
            var lines = AllLines();
            var top = UiKit.HBox(body, 30, 6);
            UiKit.Button(top, (_filter < 0 ? "<b>" : "") + Loc.T("Alle", "All") + $" ({lines.Count})" + (_filter < 0 ? "</b>" : ""), () => { _filter = -1; Rebuild(); }, 90, 28);
            for (int i = 0; i < CatNames.Length; i++)
            {
                int ii = i; int n = lines.Count(x => x.Cat == i);
                if (n == 0 && _filter != i) continue;
                UiKit.Button(top, (_filter == i ? "<b>" : "") + (Loc.De ? CatNames[i] : CatNamesEn[i]) + $" ({n})" + (_filter == i ? "</b>" : ""), () => { _filter = ii; Rebuild(); }, 125, 28);
            }
            var shown = lines.Where(x => _filter < 0 || x.Cat == _filter).ToList();
            double monthly = lines.Sum(x => x.Monthly);
            double year = Outsource.StatKeys.Sum(k => Outsource.SpendOf(O.SpendYear, k));
            UiKit.Label(body, Loc.T($"Laufende Kosten etwa <b>{G.MoneyShort(monthly)}</b> im Monat (ohne Umsatzbeteiligungen und Meilensteine) · Ausgaben dieses Jahr <b>{G.MoneyShort(year)}</b>", $"Running costs about <b>{G.MoneyShort(monthly)}</b> per month (excluding revenue shares and milestones) · spend this year <b>{G.MoneyShort(year)}</b>"), 13);
            Tbl.Head(body, Loc.T("Bereich", "Area"), 120, Loc.T("Partner", "Partner"), 140, Loc.T("Gegenstand", "Subject"), 250, Loc.T("Pro Monat", "Per month"), 85, Loc.T("Gezahlt", "Paid"), 85, Loc.T("Status", "Status"), 110, "", 240);
            UiKit.Scroll(body, out var c, 2);
            if (shown.Count == 0) UiKit.NoEntry(c, Loc.T("Keine laufenden Verträge.", "No running contracts."));
            foreach (var x in shown.OrderBy(y => y.Cat))
            {
                var r = Tbl.Row(c);
                Tbl.Cell(r, x.Area, 120); Tbl.Cell(r, x.Partner, 140); Tbl.Cell(r, x.Subject, 250);
                Tbl.Cell(r, x.Monthly > 0 ? G.MoneyShort(x.Monthly) : Tbl.Gray("–"), 85, true); Tbl.Cell(r, G.MoneyShort(x.Paid), 85, true); Tbl.Cell(r, x.Status, 110);
                try { x.Controls?.Invoke(r); } catch (Exception e) { Plugin.Err("AllContracts", e); }
            }
            UiKit.Para(body, Tbl.Gray(Loc.T("Alle Zahlungen laufen über die passenden Bilanzzeilen und sind als Betriebsausgaben steuerlich absetzbar; Erlöse aus Hotline, Fanshop-Partnern und Lizenzen sind steuerpflichtig.", "All payments run through the fitting statement rows and are tax-deductible operating expenses; income from hotline, fan shop partners and licences is taxable.")), 11);
        }

        string Forecast(publisherScript dev, Order spec, Commissions.Offer q)
        {
            double budget = q.AskBudget * _ipBudgetF; int weeks = Math.Max(4, (int)Math.Round(q.AskWeeks * _ipWeeksF));
            double s = Commissions.Score(dev, spec, budget, weeks, q, null);
            return $"<b>{G.Clamp(s - 13, 1, 100):0} – {G.Clamp(s + 13, 1, 100):0} %</b>" + Tbl.Gray(Loc.T($" (wahrscheinlich {s:0} %)", $" (likely {s:0}%)"));
        }

        void RightList(RectTransform right)
        {
            UiKit.Header(right, Loc.T("Verträge", "Contracts"), "iconNewAufgaben");
            UiKit.Scroll(right, out var c, 4);
            var list = O.Commissions.OrderBy(x => x.Status <= 1 ? 0 : x.Status == 2 ? 1 : 2).ThenByDescending(x => x.Id).Take(40).ToList();
            if (list.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine IP-Aufträge.", "No IP deals yet."));
            foreach (var x in list)
            {
                var cc = x;
                var box = UiKit.VBox(c, 2, 4);
                string model = x.Model == 0 ? Loc.T("Publisher", "Publisher") : Loc.T("Lizenz", "Licence");
                UiKit.Label(box, $"<b>{Commissions.Title(x)}</b> · {Commissions.KindName(Commissions.KindOf(x))} · {x.DevName} · {model}" + (x.InHouse ? Loc.T(" · eigenes Studio", " · own studio") : "")
                    + (x.MinRating > 0 ? Tbl.Gray(Loc.T($" · mind. {x.MinRating} %", $" · min. {x.MinRating}%")) : "") + (x.BonusTarget > 0 ? Tbl.Gray(Loc.T($" · Bonus ab {x.BonusTarget} %", $" · bonus from {x.BonusTarget}%")) : ""), 13);
                if (Commissions.MinPending(x)) UiKit.Label(box, Tbl.Red(Loc.T($"Testwertung {x.TestScore} % unter der Mindestwertung – Entscheidung offen.", $"Test score {x.TestScore}% below the minimum – decision pending.")), 12);
                if (x.Status == 0)
                {
                    var r = UiKit.HBox(box, 22, 6);
                    UiKit.Bar(r, x.Spec.Progress, UiKit.Blue, $"{x.Spec.WeeksDone}/{x.Spec.TotalWeeks} " + Loc.T("Wochen", "weeks"), 200, 18);
                    UiKit.Label(r, Loc.T($"Prognose {x.ForecastLo:0}–{x.ForecastHi:0} %", $"Forecast {x.ForecastLo:0}–{x.ForecastHi:0}%") + (x.Model == 0 ? " · " + Loc.T("gezahlt ", "paid ") + G.MoneyShort(x.Paid) + "/" + G.MoneyShort(x.Spec.TotalBudget) : ""), 12, -1);
                    UiKit.Button(r, Loc.T("Abbrechen", "Cancel"), () => { Commissions.Cancel(cc, Loc.T("vom Spieler abgebrochen", "cancelled by player"), true); Rebuild(); }, 100, 22, Loc.T($"Ausfallhonorar: {G.MoneyShort(Commissions.KillFee(x))}", $"Kill fee: {G.MoneyShort(Commissions.KillFee(x))}"));
                }
                else if (x.Status == 1)
                {
                    var r = UiKit.HBox(box, 26, 6);
                    UiKit.Label(r, Tbl.Green(Loc.T("Fertig – wartet auf Veröffentlichung", "Finished – awaiting release")) + " · " + G.MoneyShort(x.Paid), 12, 300);
                    UiKit.Button(r, Loc.T("Veröffentlichen", "Publish"), () => { string err = Commissions.Publish(cc); if (err != null) Result(err); }, 150, 24);
                }
                else if (x.Status == 2)
                {
                    string res = (x.Review >= 0 ? x.Review + " %" : "–") + " · " + Loc.T("Umsatz ", "revenue ") + G.MoneyShort(x.RevenueTotal);
                    if (x.Model == 0) res += " · " + Loc.T("Recoup ", "recoup ") + G.Pct(Commissions.Recoup(x), 0) + " · " + Loc.T("Tantiemen ", "royalties ") + G.MoneyShort(x.RoyaltyPaid);
                    else res += " · " + Loc.T("deine Einnahmen ", "your income ") + G.MoneyShort(x.RoyaltyPaid);
                    UiKit.Label(box, res, 12);
                }
                else UiKit.Label(box, Tbl.Gray(Loc.T("beendet", "ended") + (x.Log.Count > 0 ? ": " + x.Log.Last() : "") + " · " + G.MoneyShort(x.Paid)), 12);
            }
        }
    }
}
