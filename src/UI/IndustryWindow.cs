using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Branche: PC-Stores, eigene Spiele in den Stores, eigener Store, Messen, Awards, Streamer, Insolvenzen, Wertungsboni.</summary>
    public class IndustryWindow : ModWindow
    {
        protected override string Title => Loc.T("Branche: Stores, Messen & Medien", "Industry: stores, fairs & media");
        protected override string IconName => "iconOnlineVertrieb";
        protected override Vector2 Size => new Vector2(1180, 800);
        static IndustryState I => State.S.X.Ind;

        int _game = -1, _streamer = -1, _streamFilter = 0, _awardIdx = -1, _auction = -1, _lot = -1;
        string _storeName = "", _bid = "";

        protected override void Build(RectTransform body)
        {
            if (State.S?.X?.Ind == null) { UiKit.Label(body, Tbl.Gray(Loc.T("Kein Spielstand geladen.", "No save loaded.")), 14); return; }
            TabBar(body, new[] { Loc.T("PC-Stores", "PC stores"), Loc.T("Meine Spiele", "My games"), Loc.T("Eigener Store", "Own store"), Loc.T("Messen", "Fairs"), "Awards", Loc.T("Streamer", "Streamers"), Loc.T("Insolvenzen", "Insolvencies"), Loc.T("Wertungsboni", "Rating bonuses") });
            switch (Tab)
            {
                case 0: StoresTab(body); break;
                case 1: MyGamesTab(body); break;
                case 2: OwnStoreTab(body); break;
                case 3: FairsTab(body); break;
                case 4: AwardsTab(body); break;
                case 5: StreamersTab(body); break;
                case 6: AuctionsTab(body); break;
                default: ClausesTab(body); break;
            }
        }

        static void Off(Transform body, string what) => UiKit.Label(body, Tbl.Red(Loc.T($"In der Konfiguration deaktiviert (Systeme/{what}).", $"Disabled in config (Systeme/{what}).")), 14);

        // ================================================================== PC-Stores
        void StoresTab(RectTransform body)
        {
            if (!Stores.On) { Off(body, "PCStores"); return; }
            if (I.Stores.Count == 0) Stores.UpdateStores();
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 3, 0, 700, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Digitale PC-Stores", "Digital PC stores"), "iconOnlineVertrieb");
            Tbl.Head(left, "Store", 210, Loc.T("Betreiber", "Owner"), 150, Loc.T("Seit", "Since"), 55, Loc.T("Anteil", "Share"), 70, Loc.T("Gebühr", "Fee"), 60, Loc.T("Konten", "Accounts"), 80);
            UiKit.Scroll(left, out var c, 2);
            foreach (var d in Stores.Defs)
            {
                var s = Stores.Info(d.Key);
                bool act = s != null && s.Active;
                var r = UiKit.Row(c, 26, null, false, d.Note);
                Tbl.Cell(r, act ? "<b>" + d.Name + "</b>" : Tbl.Gray(d.Name), 210);
                Tbl.Cell(r, s != null && s.OwnerId >= 0 ? G.PubName(s.OwnerId) : Tbl.Gray(string.IsNullOrEmpty(d.Owner) ? Loc.T("unabhängig", "independent") : d.Owner), 150);
                Tbl.Cell(r, ((int)d.From).ToString() + (d.To < 9999 ? "–" + (int)d.To : ""), 55);
                Tbl.Cell(r, act ? G.Pct(s.Share, 1) : Tbl.Gray(G.YearF < d.From ? Loc.T("kommt", "soon") : Loc.T("zu", "closed")), 70, true);
                Tbl.Cell(r, G.Pct(Stores.BaseCut(d.Key), 0), 60, true);
                Tbl.Cell(r, act ? G.Num(s.Users) : "–", 80, true);
            }
            if (I.Own.Active)
            {
                var r = UiKit.Row(c, 26, null, true);
                Tbl.Cell(r, "<b>" + Stores.Name(Stores.Own) + "</b>", 210); Tbl.Cell(r, G.CompanyName, 150); Tbl.Cell(r, G.Year.ToString(), 55);
                Tbl.Cell(r, G.Pct(I.Own.Share, 1), 70, true); Tbl.Cell(r, G.Pct(I.Own.Cut, 0), 60, true); Tbl.Cell(r, G.Num(I.Own.Users), 80, true);
            }
            var rd = UiKit.Row(c, 26);
            Tbl.Cell(rd, Stores.Name(Stores.Direct), 210); Tbl.Cell(rd, "–", 150); Tbl.Cell(rd, "2003", 55);
            Tbl.Cell(rd, G.Pct(Stores.DirectShare, 1), 70, true); Tbl.Cell(rd, G.Pct(Stores.BaseCut(Stores.Direct), 0), 60, true); Tbl.Cell(rd, "–", 80, true);

            UiKit.Header(right, Loc.T("So funktioniert es", "How it works"), "iconHelpTooltip");
            UiKit.Para(right, Loc.T("Veröffentlichst du selbst, behält jeder Store seinen Anteil an deinen PC-Digitalverkäufen. Fehlt dein Spiel in einem Store, kauft nur ein Teil dieser Kundschaft woanders – ein Exklusivdeal kostet also Reichweite, bringt aber eine Garantie.",
                                    "If you self-publish, each store keeps its share of your PC digital sales. If your game is missing from a store, only part of that audience buys elsewhere – an exclusive deal costs reach but brings a guarantee."), 13);
            UiKit.Para(right, Loc.T("Konsolen-Stores (PlayStation, Xbox, Nintendo) behalten 30 %, App Store und Google Play 30 % (ab 2021 15 % unter 1 Mio. $ im Jahr). Physische Verkäufe sind nicht betroffen.",
                                    "Console stores (PlayStation, Xbox, Nintendo) keep 30%, App Store and Google Play 30% (from 2021 15% below $1M a year). Physical sales are unaffected."), 13);
            UiKit.Para(right, Tbl.Gray(Loc.T("Gebühren stehen in der Bilanz unter Produktionskosten (aufklappbar). Steuerlich mindern sie den Gewinn genauso wie im echten Leben die Nettoerlöse.", "Fees appear under production costs in the statement (expandable). For taxes they reduce profit just like net revenue does in real life.")), 12);
            if (I.ValveMerged || I.ValveId >= 0) UiKit.Para(right, Tbl.Gray(Loc.T("Steam gehört zu Valve – der Realism-Eintrag „Steam“ wird nicht als eigene Firma geführt.", "Steam belongs to Valve – the Realism entry \"Steam\" isn't run as a separate company.")), 12);
            var steam = Stores.Info("steam");
            if (steam != null && steam.ShareHist.Count > 1) UiKit.LineChart(right, steam.ShareHist, 400, 150, UiKit.Blue, Loc.T("Steam-Marktanteil je Jahr", "Steam market share per year"));
        }

        // ================================================================== Meine Spiele
        void MyGamesTab(RectTransform body)
        {
            if (!Stores.On) { Off(body, "PCStores"); return; }
            var games = G.AllGames.Where(g => (g.isOnMarket && g.publisherID == G.PlayerId) || (g.inDevelopment && g.developerID == G.PlayerId)).OrderByDescending(g => g.isOnMarket).ThenBy(g => g.GetNameSimple()).ToList();
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 3, 0, 600, 0);
            var right = UiKit.VBox(cols, 4);
            UiKit.Header(left, Loc.T("Eigene Spiele", "Own games"), "iconP_PC");
            Tbl.Head(left, Loc.T("Spiel", "Game"), 220, Loc.T("Stores", "Stores"), 170, Loc.T("Erlös Wo.", "Rev wk"), 85, Loc.T("Gebühr Wo.", "Fee wk"), 85);
            UiKit.Scroll(left, out var c, 2);
            if (games.Count == 0) UiKit.NoEntry(c, Loc.T("Keine selbst veröffentlichten Spiele im Handel.", "No self-published games on the market."));
            foreach (var g in games)
            {
                var gg = g;
                var gs = Stores.Get(g.myID);
                string st = Stores.ExclusiveNow(gs) ? Loc.T("exklusiv: ", "exclusive: ") + Stores.Name(gs.Exclusive) : g.isOnMarket ? Stores.ListedKeys(g).Count + " " + Loc.T("Stores", "stores") : Tbl.Gray(Loc.T("in Entwicklung", "in development"));
                var r = UiKit.Row(c, 26, () => { _game = gg.myID; Rebuild(); }, g.myID == _game);
                Tbl.Cell(r, (g.myID == _game ? "<b>" : "") + g.GetNameSimple() + (g.myID == _game ? "</b>" : ""), 220);
                Tbl.Cell(r, st, 170);
                Tbl.Cell(r, G.MoneyShort(gs.LastWeekRevenue), 85, true);
                Tbl.Cell(r, G.MoneyShort(gs.LastWeekCut), 85, true);
            }
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Gebühren", "Fees"), "iconFinanzJahr");
            var keys = new List<string>(Stores.Defs.Select(d => d.Key)) { Stores.Direct, "console", "mobile" };
            Tbl.Head(left, "", 260, Loc.T("Dieses Jahr", "This year"), 100, Loc.T("Vorjahr", "Last year"), 100, Loc.T("Gesamt", "Total"), 100);
            foreach (var k in keys)
            {
                double a = Stores.FeeOf(I.FeesYear, k), b = Stores.FeeOf(I.FeesLastYear, k), t = Stores.FeeOf(I.FeesTotal, k);
                if (t <= 0) continue;
                var r = Tbl.Row(left);
                Tbl.Cell(r, k == "console" ? Loc.T("Konsolen-Stores", "Console stores") : k == "mobile" ? "App Store / Google Play" : Stores.Name(k), 260);
                Tbl.Cell(r, G.MoneyShort(a), 100, true); Tbl.Cell(r, G.MoneyShort(b), 100, true); Tbl.Cell(r, G.MoneyShort(t), 100, true);
            }

            var sel = G.Game(_game);
            if (!sel) { UiKit.Para(right, Tbl.Gray(Loc.T("Links ein Spiel anklicken.", "Click a game on the left.")), 13); return; }
            var gsel = Stores.Get(sel.myID);
            UiKit.Header(right, sel.GetNameSimple(), "iconP_PC");
            if (Stores.ExclusiveNow(gsel))
            {
                UiKit.KV(right, Loc.T("Exklusiv bei", "Exclusive on"), "<b>" + Stores.Name(gsel.Exclusive) + "</b>", 170);
                UiKit.KV(right, Loc.T("Bis", "Until"), gsel.ExclusiveUntil < 0 ? Loc.T($"{gsel.ExclusiveMonths} Monate ab Release", $"{gsel.ExclusiveMonths} months from release") : G.DateOf(gsel.ExclusiveUntil), 170);
            }
            if (gsel.Guarantee > 0)
            {
                UiKit.KV(right, Loc.T("Garantie", "Guarantee"), G.MoneyShort(gsel.Guarantee), 170);
                UiKit.Bar(right, (float)G.Clamp(gsel.Recouped / Math.Max(1, gsel.Guarantee), 0, 1), UiKit.Green, Loc.T("eingespielt ", "earned out ") + G.Pct(gsel.Recouped / Math.Max(1, gsel.Guarantee), 0), 360, 18);
            }
            Stores.PlatformSplit(sel, out double pc, out double con, out double mob, out _);
            UiKit.KV(right, Loc.T("Anteil PC / Konsole / Mobile", "Share PC / console / mobile"), G.Pct(pc, 0) + " / " + G.Pct(con, 0) + " / " + G.Pct(mob, 0), 220);
            if (pc <= 0) { UiKit.Para(right, Tbl.Gray(Loc.T("Das Spiel erscheint nicht auf dem PC.", "The game isn't on PC.")), 13); return; }
            var listed = Stores.ListedKeys(sel);
            UiKit.KV(right, Loc.T("Reichweite PC-Digital", "PC digital reach"), G.Pct(Stores.Reach(listed), 0), 220);
            if (Stores.ExclusiveNow(gsel)) return;
            UiKit.Toggle(right, Loc.T("Automatisch in allen erreichbaren Stores", "Automatically on all reachable stores"), gsel.Auto, on => { gsel.Auto = on; if (!on) { gsel.Listed = Stores.ListedKeys(sel).ToList(); } Rebuild(); }, 420, 24);
            UiKit.Scroll(right, out var sc, 2);
            foreach (var k in Stores.AllKeys())
            {
                if (k == Stores.Direct) continue;
                string kk = k;
                bool can = Stores.CanList(k, sel, out string why);
                bool on = gsel.Auto ? can : gsel.Listed.Contains(k);
                var row = UiKit.HBox(sc, 26, 6);
                var t = UiKit.Toggle(row, Stores.Name(k) + " (" + G.Pct(Stores.BaseCut(k), 0) + ")", on && can, v => { if (gsel.Auto) return; if (v) { if (!gsel.Listed.Contains(kk)) gsel.Listed.Add(kk); } else gsel.Listed.Remove(kk); Rebuild(); }, 300, 24);
                t.interactable = can && !gsel.Auto;
                UiKit.Label(row, can ? Tbl.Gray(G.Pct(Stores.ShareOf(k), 1)) : Tbl.Red(why ?? ""), 11, 260);
            }
        }

        // ================================================================== Eigener Store
        void OwnStoreTab(RectTransform body)
        {
            if (!Stores.On) { Off(body, "PCStores"); return; }
            var o = I.Own;
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 560, 0);
            var right = UiKit.ScrollCol(cols);
            if (!o.Active && o.DevWeeksLeft < 0)
            {
                UiKit.Header(left, Loc.T("Eigenen PC-Store gründen", "Found your own PC store"), "iconOnlineVertrieb");
                bool av = Stores.OwnStoreAvailable(out string why);
                UiKit.Para(left, Loc.T("Ein eigener Store wie Steam oder Epic: Deine Spiele verkaufst du ohne Fremdgebühr, an Fremdspielen verdienst du deinen Anteil. Dafür zahlst du Server, Zahlungsabwicklung, Support, ein Team und Marketing. Konten bekommst du über eigene Hits (vor allem Exklusivtitel), Gratisspiele, niedrige Gebühren und gute Funktionen.",
                                       "Your own store like Steam or Epic: you sell your games without third-party fees and earn your share on other games. You pay for servers, payment processing, support, a team and marketing. Accounts come from your own hits (especially exclusives), free games, low fees and good features."), 13);
                UiKit.KV(left, Loc.T("Aufbaukosten", "Setup cost"), G.MoneyShort(Stores.SetupCost()), 200);
                UiKit.KV(left, Loc.T("Entwicklungszeit", "Development time"), G.Weeks(26), 200);
                var row = UiKit.HBox(left, 30, 8);
                UiKit.Label(row, Loc.T("Name", "Name"), 14, 120);
                UiKit.Input(row, _storeName, s => _storeName = s, 280, 28, G.CompanyName + " Store");
                var b = UiKit.Button(left, Loc.T("Store entwickeln", "Build store"), () => Result(Stores.LaunchOwn(_storeName), Loc.T("Die Entwicklung läuft.", "Development started.")), 220, 32, av ? null : why);
                UiKit.SetInteractable(b, av);
                return;
            }
            UiKit.Header(left, o.Name, "iconOnlineVertrieb");
            if (o.DevWeeksLeft >= 0) UiKit.KV(left, Loc.T("Status", "Status"), Loc.T($"in Entwicklung, Start in {G.Weeks(o.DevWeeksLeft + 1)}", $"in development, launch in {G.Weeks(o.DevWeeksLeft + 1)}"), 200);
            else
            {
                UiKit.KV(left, Loc.T("Konten", "Accounts"), G.Num(o.Users), 220);
                UiKit.KV(left, Loc.T("Marktanteil PC-Digital", "PC digital share"), G.Pct(o.Share, 1), 220);
                UiKit.KV(left, Loc.T("Fremdspiele im Katalog", "Third-party catalogue"), G.Pct(o.CatalogShare, 0), 220, 14, Loc.T("Anteil der PC-Spiele anderer Firmen, die auch bei dir erscheinen.", "Share of other companies' PC games that also release with you."));
                UiKit.KV(left, Loc.T("Ruf bei Entwicklern", "Developer reputation"), o.Reputation.ToString("0"), 220);
                UiKit.KV(left, Loc.T("Qualität (Funktionen)", "Quality (features)"), Stores.Quality().ToString("0"), 220);
            }

            // ---------------------------------------------------- Gebühren
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Gebühren für Entwickler", "Fees for developers"), "iconDollar");
            SliderRow(left, Loc.T("Grundgebühr", "Base fee"), 0, 50, (float)(o.Cut * 100), true, v => v.ToString("0") + " %", v => Stores.SetCut(v / 100.0), 200, 220);
            UiKit.Toggle(left, Loc.T("Gebührenstaffel: große Spiele zahlen weniger (−3,5 Punkte im Schnitt)", "Tiered fee: big games pay less (−3.5 points on average)"), o.Tiered, on => { o.Tiered = on; Rebuild(); }, 520, 24);
            UiKit.Toggle(left, Loc.T("Startbonus: neue Spiele 6 Monate ohne Gebühr", "Launch bonus: new games fee-free for 6 months"), o.FirstRun, on => { o.FirstRun = on; Rebuild(); }, 520, 24);
            DropRow(left, Loc.T("Einstellgebühr je Spiel", "Listing fee per game"), Stores.ListingFees.Select(f => f == 0 ? Loc.T("keine", "none") : G.MoneyShort(f)).ToList(), o.ListingFee, i => { o.ListingFee = i; Rebuild(); }, 200, 200);
            DropRow(left, Loc.T("Kuratierung", "Curation"), new List<string> { Loc.T("offen (alles erscheint)", "open (everything goes)"), Loc.T("Standard (Grundprüfung)", "standard (basic review)"), Loc.T("streng (nur gute Spiele)", "strict (quality only)") }, o.Curation, i => { o.Curation = i; Rebuild(); }, 200, 280);
            UiKit.KV(left, Loc.T("Effektive Gebühr", "Effective fee"), "<b>" + G.Pct(Stores.EffectiveCut(), 1) + "</b>", 220, 13);

            // ---------------------------------------------------- Kunden
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Kunden & Preise", "Customers & prices"), "iconPlayer");
            bool salesOk = o.Features[4] > 0;
            var sd = DropRow(left, Loc.T("Sales", "Sales"), new List<string> { Loc.T("keine", "none"), Loc.T("Sommer & Winter", "summer & winter"), Loc.T("vierteljährlich", "quarterly"), Loc.T("ständig Flash-Sales", "constant flash sales") }, o.SaleFreq, i => { o.SaleFreq = i; Rebuild(); }, 200, 220);
            sd.interactable = salesOk;
            if (salesOk) SliderRow(left, Loc.T("Rabatt im Schnitt", "Average discount"), 10, 75, o.SaleDepth, true, v => v.ToString("0") + " %", v => o.SaleDepth = (int)v, 200, 200);
            else UiKit.Label(left, Tbl.Gray(Loc.T("• Sales brauchen die Funktion „Sale-Aktionen“.", "• Sales need the \"Sale events\" feature.")), 11);
            var rd = DropRow(left, Loc.T("Rückerstattungen", "Refunds"), new List<string> { Loc.T("keine", "none"), Loc.T("nur bei Defekt", "only if broken"), Loc.T("kulant (14 Tage, 2 Stunden)", "generous (14 days, 2 hours)") }, o.Refunds, i => { o.Refunds = i; Rebuild(); }, 200, 280);
            if (o.Refunds == 2 && o.Features[6] == 0) UiKit.Label(left, Tbl.Red(Loc.T("• Ohne die Funktion „Rückerstattungen“ klappt die Abwicklung nicht – Kunden ärgern sich.", "• Without the \"Refunds\" feature processing fails – customers get annoyed.")), 11);
            var rp = UiKit.Toggle(left, Loc.T("Regionalpreise (mehr Kunden in Schwellenländern)", "Regional pricing (more customers in emerging markets)"), o.RegionalPricing, on => { o.RegionalPricing = on; Rebuild(); }, 520, 24);
            rp.interactable = o.Features[5] > 0;
            UiKit.Toggle(left, Loc.T("DRM-frei wie GOG (Kunden mögen es, manche Publisher nicht)", "DRM-free like GOG (customers like it, some publishers don't)"), o.DrmFree, on => { o.DrmFree = on; Rebuild(); }, 520, 24);
            var fq = DropRow(left, Loc.T("Gratisspiele", "Free games"), new List<string> { Loc.T("keine", "none"), Loc.T("monatlich", "monthly"), Loc.T("alle zwei Wochen", "every two weeks"), Loc.T("wöchentlich", "weekly") }, Stores.FreeGameFreq(), i => { o.FreeGameFreq = i; o.FreeGames = i > 0; Rebuild(); }, 200, 220);
            fq.interactable = G.YearF >= 2015;
            if (Stores.FreeGameFreq() > 0) DropRow(left, Loc.T("Art der Gratisspiele", "Kind of free games"), new List<string> { Loc.T("Indies (günstig)", "indies (cheap)"), Loc.T("AA-Spiele", "AA games"), Loc.T("große Hits (teuer, viele Konten)", "big hits (expensive, many accounts)") }, o.FreeGameTier, i => { o.FreeGameTier = i; Rebuild(); }, 200, 280);

            // ---------------------------------------------------- Marketing & Erlöse
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Marketing & Zusatzerlöse", "Marketing & extra income"), "iconMarketing");
            SliderRow(left, Loc.T("Marketing im Monat", "Marketing per month"), 0, 20, (float)(o.MarketingMonthly / Math.Max(1, 100000 * Econ.Cpi())), true, v => G.MoneyShort(v * 100000 * Econ.Cpi()), v => o.MarketingMonthly = v * 100000 * Econ.Cpi(), 200, 200);
            SliderRow(left, Loc.T("Partnerprogramm für Creator", "Creator affiliate programme"), 0, 10, (float)(o.Affiliate * 100), true, v => v.ToString("0") + Loc.T(" % vom Umsatz", "% of revenue"), v => o.Affiliate = v / 100.0, 200, 200);
            UiKit.Toggle(left, Loc.T("Bezahlte Startseiten-Plätze (+2 % Erlös, Entwickler murren)", "Paid front page slots (+2% income, developers grumble)"), o.PaidPlacement, on => { o.PaidPlacement = on; Rebuild(); }, 520, 24);
            var pm = UiKit.Toggle(left, Loc.T("Kostenpflichtige Mods im Workshop", "Paid mods in the workshop"), o.PaidMods, on => Result(Stores.SetPaidMods(on)), 520, 24);
            pm.interactable = o.Features[3] > 0;

            // ---------------------------------------------------- Funktionen
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Funktionen", "Features"), "iconNewAufgaben");
            for (int i = 0; i < o.Features.Length; i++)
            {
                int ii = i;
                var r = UiKit.HBox(left, 26, 6);
                UiKit.Label(r, Stores.FeatureName(i), 13, 220);
                UiKit.Label(r, new string('●', Math.Min(3, o.Features[i])) + Tbl.Gray(new string('○', 3 - Math.Min(3, o.Features[i]))), 13, 60);
                if (o.Features[i] < 3)
                {
                    bool can = G.YearF >= Stores.FeatureFrom[i];
                    var b = UiKit.Button(r, "+ " + G.MoneyShort(Stores.FeatureCost(i, o.Features[i])), () => Result(Stores.Upgrade(ii)), 140, 24, can ? null : Loc.T($"ab {(int)Stores.FeatureFrom[i]}", $"from {(int)Stores.FeatureFrom[i]}"));
                    UiKit.SetInteractable(b, can);
                }
            }

            // ---------------------------------------------------- rechts: Zahlen, Wirkung, Exklusivtitel
            UiKit.Header(right, Loc.T("Zahlen", "Figures"), "iconFinanzJahr");
            UiKit.KV(right, Loc.T("Umsatz über den Store (Jahr)", "Store GMV (year)"), G.MoneyShort(o.GmvYear), 260);
            UiKit.KV(right, Loc.T("Provisionen & Zusatzerlöse (Jahr)", "Commissions & extra income (year)"), Tbl.Green(G.MoneyShort(o.CommissionYear)) + (o.ExtraIncomeYear > 0 ? Tbl.Gray(Loc.T($" (davon Zusatz {G.MoneyShort(o.ExtraIncomeYear)})", $" (extra {G.MoneyShort(o.ExtraIncomeYear)})")) : ""), 260);
            UiKit.KV(right, Loc.T("Kosten (Jahr)", "Costs (year)"), Tbl.Red(G.MoneyShort(o.CostYear)), 260);
            if (o.RefundYear > 0) UiKit.KV(right, Loc.T("Erstattete Käufe (Jahr)", "Refunded purchases (year)"), G.MoneyShort(o.RefundYear), 260);
            UiKit.KV(right, Loc.T("Team & Prüfung im Monat", "Team & review per month"), G.MoneyShort(Stores.TeamCostMonthly() + Stores.CurationCostMonthly()), 260);
            UiKit.KV(right, Loc.T("Gesamt: Erlöse / Kosten", "Total: income / costs"), G.MoneyShort(o.CommissionTotal) + " / " + G.MoneyShort(o.CostTotal), 260);
            Stores.Policy(out double catAdd, out double repAdd, out double churnAdd, out double growthAdd);
            UiKit.Header(right, Loc.T("Wirkung deiner Bedingungen", "Effect of your terms"), "iconMarketAnalyse");
            UiKit.KV(right, Loc.T("Anziehung auf Entwickler", "Pull on developers"), G.Colored((catAdd >= 0 ? "+" : "") + (catAdd * 100).ToString("0", Loc.Culture) + Loc.T(" Punkte Katalog", " points catalogue"), catAdd), 260, 13);
            UiKit.KV(right, Loc.T("Ruf bei Entwicklern je Monat", "Developer reputation per month"), G.Colored((repAdd >= 0 ? "+" : "") + repAdd.ToString("0.0", Loc.Culture), repAdd), 260, 13);
            UiKit.KV(right, Loc.T("Kundenwachstum je Monat", "Customer growth per month"), G.Colored((growthAdd >= 0 ? "+" : "") + (growthAdd * 100).ToString("0.00", Loc.Culture) + " %", growthAdd), 260, 13);
            UiKit.KV(right, Loc.T("Abwanderung je Monat", "Churn per month"), G.Colored((churnAdd > 0 ? "+" : "") + (churnAdd * 100).ToString("0.00", Loc.Culture) + " %", -churnAdd), 260, 13);
            if (Stores.SaleFactor() != 1) UiKit.KV(right, Loc.T("Umsatz diese Woche durch Sales", "Revenue this week from sales"), "×" + Stores.SaleFactor().ToString("0.00", Loc.Culture), 260, 13);
            if (o.UserHist.Count > 1) UiKit.LineChart(right, o.UserHist, 480, 120, UiKit.Blue, Loc.T("Konten je Monat", "Accounts per month"));
            if (o.ProfitHist.Count > 1) UiKit.LineChart(right, o.ProfitHist, 480, 120, UiKit.Green, Loc.T("Ergebnis je Monat", "Result per month"));
            if (!o.Active) return;
            UiKit.Header(right, Loc.T("Exklusivtitel einkaufen", "Buy exclusive titles"), "iconIP_Buy");
            var cands = Stores.NpcExclusiveCandidates().OrderByDescending(g => g.hype).Take(8).ToList();
            if (cands.Count == 0) UiKit.Para(right, Tbl.Gray(Loc.T("Gerade keine passenden Fremdspiele in Entwicklung.", "No suitable third-party games in development right now.")), 12);
            foreach (var g in cands)
            {
                var gg = g;
                var r = UiKit.HBox(right, 26, 6);
                UiKit.Label(r, g.GetNameSimple() + Tbl.Gray(" · " + G.PubName(g.developerID) + " · Hype " + g.hype.ToString("0")), 12, -1);
                UiKit.Button(r, G.MoneyShort(Stores.NpcExclusivePrice(g)), () => Result(Stores.BuyNpcExclusive(gg), Loc.T("Deal abgeschlossen.", "Deal signed.")), 130, 24);
            }
            if (o.Exclusives.Count > 0) UiKit.Para(right, Loc.T("Exklusiv bei dir: ", "Exclusive with you: ") + string.Join(", ", o.Exclusives.Select(id => G.Game(id)).Where(x => x).Select(x => x.GetNameSimple())), 12);
            UiKit.Button(right, Loc.T("Store einstellen", "Shut down store"), () => Result(Stores.CloseOwn()), 180, 26);
        }

        // ================================================================== Messen & Ankündigungen
        void FairsTab(RectTransform body)
        {
            if (!Fairs.On) { Off(body, "Messen"); return; }
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 3, 0, 520, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Kalender", "Calendar"), "iconFanEvent_Messe");
            foreach (int y in new[] { G.Year, G.Year + 1 })
                foreach (var e in Fairs.Events(y))
                {
                    int w = y * 48 + (e.Month - 1) * 4 + (e.Week - 1);
                    if (w < G.Now) continue;
                    var r = Tbl.Row(left);
                    Tbl.Cell(r, G.MonthName(e.Month) + " " + y, 120);
                    Tbl.Cell(r, "<b>" + e.Name + "</b> · " + e.City, 260);
                    Tbl.Cell(r, e.Kind == 0 ? Loc.T("Messe mit Ständen", "Fair with booths") : e.Kind == 1 ? "Showcase" : Loc.T("Premieren", "Premieres"), 130);
                }
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Zuletzt", "Recently"), "iconPress");
            UiKit.Scroll(left, out var hc, 2);
            foreach (var f in I.Fairs.AsEnumerable().Reverse().Take(12))
            {
                UiKit.Label(hc, $"<b>{f.Name} {f.Year}</b>: " + (f.NpcAnnounced > 0 ? Loc.T($"{f.NpcAnnounced} Ankündigungen", $"{f.NpcAnnounced} announcements") : Loc.T("keine Ankündigungen", "no announcements")) + (f.Mine.Count > 0 ? " · " + Loc.T("Du: ", "You: ") + string.Join(", ", f.Mine) : ""), 12);
                if (f.Highlights.Count > 0) UiKit.Label(hc, Tbl.Gray("   " + string.Join(", ", f.Highlights.Take(4))), 11);
            }

            UiKit.Header(right, Loc.T("Eigene Spiele in Entwicklung", "Own games in development"), "iconPress");
            UiKit.Para(right, Tbl.Gray(Loc.T("Erst angekündigte Spiele bauen richtig Hype auf. Ankündigen kannst du per Pressemeldung, auf der Sommermesse (Spiel am Stand zeigen) oder mit einer Weltpremiere beim nächsten Showcase. Wer zu früh ankündigt, riskiert Ankündigungsmüdigkeit.",
                                             "Only announced games build hype properly. Announce via press release, at the summer fair (show the game at your booth) or with a world premiere at the next showcase. Announcing too early risks announcement fatigue.")), 12);
            var next = Fairs.NextShowcase(out int nw);
            if (next != null) UiKit.KV(right, Loc.T("Nächster Showcase", "Next showcase"), "<b>" + next.Name + "</b> · " + G.MonthYear(nw), 180);
            var dev = G.AllGames.Where(g => g.inDevelopment && g.developerID == G.PlayerId && !g.schublade && !g.auftragsspiel && !g.pubAngebot).ToList();
            if (dev.Count == 0) UiKit.Para(right, Tbl.Gray(Loc.T("Kein eigenes Spiel in Entwicklung.", "No own game in development.")), 12);
            foreach (var g in dev)
            {
                var gg = g;
                var r = UiKit.HBox(right, 28, 6);
                bool ann = Fairs.IsAnnounced(g);
                UiKit.Label(r, g.GetNameSimple() + Tbl.Gray(" · Hype " + g.hype.ToString("0")), 12, 240);
                if (ann)
                {
                    I.Announced.TryGetValue(g.myID, out var a);
                    UiKit.Label(r, Tbl.Green(Loc.T("angekündigt", "announced")) + (a != null ? Tbl.Gray(" " + G.MonthYear(a.Week) + (a.Where.Length > 0 ? " · " + a.Where : "")) : ""), 12, 330);
                    continue;
                }
                bool reg = I.ShowcaseGames.Contains(g.myID);
                UiKit.Button(r, Loc.T("Pressemeldung ", "Press release ") + G.MoneyShort(Fairs.PressCost(g)), () => Result(Fairs.AnnounceByPress(gg), Loc.T("Angekündigt.", "Announced.")), 175, 26);
                if (reg) UiKit.Label(r, Tbl.Green(Loc.T("Weltpremiere gebucht", "World premiere booked")), 12, 160);
                else if (next != null) UiKit.Button(r, Loc.T("Premiere ", "Premiere ") + G.MoneyShort(Fairs.ShowcaseCost(g)), () => Result(Fairs.RegisterShowcase(gg), Loc.T("Für den Showcase angemeldet.", "Registered for the showcase.")), 160, 26, next.Name);
            }
        }

        // ================================================================== Awards
        bool _awardMine;
        static readonly Color Gold = new Color(1f, 0.90f, 0.55f), CardBg = new Color(1f, 1f, 1f, 0.55f), MineGreen = new Color(0.12f, 0.48f, 0.12f);

        void AwardsTab(RectTransform body)
        {
            if (!Awards.On) { Off(body, "GameAwards"); return; }
            var shows = I.Awards;
            if (shows.Count == 0)
            {
                UiKit.Header(body, Awards.ShowName(G.Year), "iconMadGamesAwards");
                UiKit.Para(body, Loc.T($"Die nächste Verleihung findet im Dezember {G.Year} statt. Nominiert werden Spiele, die seit der letzten Verleihung erschienen sind; Live-Service- und E-Sport-Preise gehen an Spiele im Handel, „Am meisten erwartet“ an angekündigte Spiele.",
                                       $"The next ceremony takes place in December {G.Year}. Nominees are games released since the last ceremony; live service and esports awards go to games on the market, \"Most anticipated\" to announced games."), 14);
                return;
            }
            if (_awardIdx < 0 || _awardIdx >= shows.Count) _awardIdx = shows.Count - 1;
            var show = shows[_awardIdx];

            // ---- Kopfzeile: Verleihung wählen
            var top = UiKit.HBox(body, 38, 8);
            var prev = UiKit.Button(top, "◀", () => { _awardIdx = Math.Max(0, _awardIdx - 1); Rebuild(); }, 44, 32);
            UiKit.SetInteractable(prev, _awardIdx > 0);
            UiKit.Icon(top, UiKit.Sprite("iconMadGamesAwards"), 30);
            UiKit.Label(top, $"<b>{show.Name} {show.Year}</b>", 22, 380);
            var next = UiKit.Button(top, "▶", () => { _awardIdx = Math.Min(shows.Count - 1, _awardIdx + 1); Rebuild(); }, 44, 32);
            UiKit.SetInteractable(next, _awardIdx < shows.Count - 1);
            UiKit.Space(top, -1, -1, 1);
            UiKit.Toggle(top, Loc.T("nur Kategorien mit meinen Spielen", "only categories with my games"), _awardMine, on => { _awardMine = on; Rebuild(); }, 300, 26);

            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 300, 0, 4);
            var right = UiKit.ScrollCol(cols, -1, 1, 10);

            // ---- Links: deine Bilanz
            UiKit.Header(left, Loc.T("Deine Bilanz", "Your record"), "iconBestGames");
            UiKit.KV(left, Loc.T("Preise", "Awards"), $"<b>{show.MyWins}</b>", 170, 15);
            UiKit.KV(left, Loc.T("Nominierungen", "Nominations"), show.MyNoms.ToString(), 170, 15);
            UiKit.KV(left, Loc.T("Kategorien", "Categories"), show.Cats.Count.ToString(), 170, 15);
            UiKit.KV(left, Loc.T("Preise insgesamt", "Awards in total"), I.MyWinsTotal.ToString(), 170, 15);
            UiKit.Space(left, -1, 6);
            var mine = show.Cats.SelectMany(c => c.Noms.Select((n, i) => new { Cat = c, Nom = n, Won = i == c.Winner })).Where(x => x.Nom.Mine).OrderByDescending(x => x.Won).ToList();
            if (mine.Count == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Diesmal keine Nominierung für dich.", "No nominations for you this time.")), 13);
            foreach (var x in mine)
            {
                var r = UiKit.Row(left, 44, null, false, null, x.Won ? Gold : CardBg);
                var v = UiKit.VBox(r, 0);
                UiKit.Label(v, (x.Won ? "★ " : "") + "<b>" + x.Nom.Name + "</b>", 14);
                UiKit.Label(v, Tbl.Gray(x.Cat.Name + (x.Won ? Loc.T(" · gewonnen", " · won") : Loc.T(" · nominiert", " · nominated"))), 12);
            }
            UiKit.Space(left, -1, 8);
            UiKit.Header(left, Loc.T("Alle Verleihungen", "All ceremonies"), "iconArchiv");
            for (int k = shows.Count - 1; k >= 0; k--)
            {
                int idx = k; var sh = shows[k];
                var r = UiKit.Row(left, 28, () => { _awardIdx = idx; Rebuild(); }, k == _awardIdx);
                UiKit.Label(r, $"{sh.Year} · {sh.Name}", 13);
                UiKit.Label(r, sh.MyWins > 0 ? $"★ {sh.MyWins} / {sh.MyNoms}" : Tbl.Gray($"{sh.MyWins} / {sh.MyNoms}"), 13, 70, TextAnchor.MiddleRight);
            }

            // ---- Rechts: Kategorien als Karten, zwei je Zeile
            var cats = show.Cats.Where(c => !_awardMine || c.Noms.Any(n => n.Mine)).ToList();
            if (cats.Count == 0) UiKit.Para(right, Tbl.Gray(Loc.T("In keiner Kategorie ist ein Spiel von dir nominiert.", "None of your games is nominated in any category.")), 14);
            for (int k = 0; k < cats.Count; k += 2)
            {
                var row = UiKit.HBox(right, -1, 10, TextAnchor.UpperLeft);
                AwardCard(row, cats[k]);
                if (k + 1 < cats.Count) AwardCard(row, cats[k + 1]); else UiKit.VBox(row, 0, 0, -1, 1);
            }
        }

        static void AwardCard(Transform parent, AwardCat cat)
        {
            var card = UiKit.VBox(parent, 3, 8, -1, 1);
            var bg = card.gameObject.AddComponent<Image>(); bg.color = CardBg; bg.raycastTarget = false;
            UiKit.Label(card, "<b>" + cat.Name + "</b>", 16);
            if (cat.Winner >= 0 && cat.Winner < cat.Noms.Count)
            {
                var w = cat.Noms[cat.Winner];
                var r = UiKit.Row(card, 32, null, false, null, Gold);
                UiKit.Label(r, "★", 18, 22);
                UiKit.Label(r, "<b>" + w.Name + "</b>" + (w.Studio.Length > 0 ? "  " + Tbl.Gray(w.Studio) : ""), 15, -1, TextAnchor.MiddleLeft, w.Mine ? MineGreen : (Color?)null);
            }
            for (int i = 0; i < cat.Noms.Count; i++)
            {
                if (i == cat.Winner) continue;
                var n = cat.Noms[i];
                var r = UiKit.HBox(card, 22, 6);
                UiKit.Space(r, 22, -1, 0);
                UiKit.Label(r, (n.Mine ? "<b>" + n.Name + "</b>" : n.Name) + (n.Studio.Length > 0 ? "  " + Tbl.Gray(n.Studio) : ""), 14, -1, TextAnchor.MiddleLeft, n.Mine ? MineGreen : (Color?)null);
            }
        }

        // ================================================================== Streamer
        void StreamersTab(RectTransform body)
        {
            if (!Cfg.Streamers.Value) { Off(body, "Streamer"); return; }
            if (!Streamers.On)
            {
                UiKit.Para(body, Streamers.Always
                    ? Loc.T("Streamer und Let's Plays spielen ab 2010 eine Rolle (Let's Plays auf YouTube, ab Mitte 2011 Twitch). Danach kommen die echten Creator nach und nach ab ihrem Startjahr dazu und bleiben. Bis dahin gibt es im Marketing schon die Kampagne „Top-Streamer“.", "Streamers and let's plays matter from 2010 (let's plays on YouTube, Twitch from mid-2011). Real creators then join one by one from their starting year and stay. Until then marketing already offers the \"Top streamer\" campaign.")
                    : Loc.T("Streamer und Let's Plays spielen ab Mitte 2011 (Start von Twitch) eine Rolle. Bis dahin gibt es im Marketing schon die Kampagne „Top-Streamer“.", "Streamers and let's plays matter from mid-2011 (launch of Twitch). Until then marketing already offers the \"Top streamer\" campaign."), 13);
                return;
            }
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 3, 0, 620, 0);
            var right = UiKit.ScrollCol(cols);
            var hr = UiKit.HBox(left, 30, 8);
            UiKit.Header(hr, Loc.T("Szene", "Scene"), "iconMAR_Streamer");
            UiKit.Dropdown(hr, new[] { Loc.T("Alle", "All"), Loc.T("Deutschsprachig", "German-speaking"), Loc.T("International", "International"), Loc.T("Twitch", "Twitch"), Loc.T("YouTube", "YouTube"), Loc.T("Nachwuchs (fiktiv)", "Newcomers (fictional)") },
                _streamFilter, v => { _streamFilter = v; Rebuild(); }, 190, 26);
            var all = Streamers.Ranked.ToList();
            IEnumerable<Streamer> list = all;
            switch (_streamFilter)
            {
                case 1: list = all.Where(x => x.German); break;
                case 2: list = all.Where(x => !x.German); break;
                case 3: list = all.Where(x => Streamers.IsReal(x) && x.Platform == "Twitch"); break;
                case 4: list = all.Where(x => Streamers.IsReal(x) && x.Platform == "YouTube"); break;
                case 5: list = all.Where(x => !Streamers.IsReal(x)); break;
            }
            var shown = list.ToList();
            UiKit.Label(left, Tbl.Gray(Loc.T($"{shown.Count} von {all.Count} aktiven Creatorn · {all.Count(Streamers.IsReal)} echte, {all.Count(x => !Streamers.IsReal(x))} fiktiver Nachwuchs", $"{shown.Count} of {all.Count} active creators · {all.Count(Streamers.IsReal)} real, {all.Count(x => !Streamers.IsReal(x))} fictional newcomers")), 11, -1);
            Tbl.Head(left, Loc.T("Name", "Name"), 150, Loc.T("Land", "Country"), 60, Loc.T("Stil", "Style"), 110, Loc.T("Follower", "Followers"), 75, Loc.T("Zuschauer", "Viewers"), 65, Loc.T("Spielt", "Playing"), 140);
            UiKit.Scroll(left, out var c, 2);
            foreach (var s in shown.Take(160))
            {
                var ss = s;
                var cur = G.Game(s.CurrentGame);
                bool mine = cur && (cur.developerID == G.PlayerId || cur.publisherID == G.PlayerId);
                var r = UiKit.Row(c, 24, () => { _streamer = ss.Id; Rebuild(); }, s.Id == _streamer);
                string plat = Streamers.IsReal(s) ? Tbl.Gray(s.Platform == "YouTube" ? " YT" : " TTV") : Tbl.Gray(Loc.T(" neu", " new"));
                Tbl.Cell(r, (s.Id == _streamer ? "<b>" : "") + s.Name + (s.Id == _streamer ? "</b>" : "") + plat, 150);
                Tbl.Cell(r, Streamers.CountryOf(s), 60);
                Tbl.Cell(r, Streamers.StyleName(s.Style), 110);
                Tbl.Cell(r, G.Num(s.Followers), 75, true);
                Tbl.Cell(r, G.Num(s.AvgViewers), 65, true);
                Tbl.Cell(r, cur ? (mine ? Tbl.Green(cur.GetNameSimple()) : cur.GetNameSimple()) : "–", 140);
            }

            UiKit.Header(right, Loc.T("Deine Spiele bei Streamern", "Your games on stream"), "iconMAR_Streamer");
            var mineGames = G.AllGames.Where(g => (g.developerID == G.PlayerId || g.publisherID == G.PlayerId) && (g.isOnMarket || g.inDevelopment) && !g.schublade).OrderByDescending(g => I.Streams.TryGetValue(g.myID, out var st) ? st.HoursWeek : 0).Take(8).ToList();
            foreach (var g in mineGames)
            {
                var gg = g;
                I.Streams.TryGetValue(g.myID, out var st);
                var r = UiKit.HBox(right, 26, 6);
                UiKit.Label(r, g.GetNameSimple() + Tbl.Gray(st != null && st.HoursWeek > 0 ? $" · {G.Num(st.HoursWeek)} h · {st.Streamers} Streams" : ""), 12, 290);
                bool keys = I.Promos.Any(p => p.Active && p.Kind == 0 && p.GameId == g.myID);
                var kb = UiKit.Button(r, keys ? Loc.T("Keys verteilt", "Keys sent") : Loc.T("Keys ", "Keys ") + G.MoneyShort(Streamers.KeyCost(g)), () => Result(Streamers.SendKeys(gg)), 120, 24);
                UiKit.SetInteractable(kb, !keys);
                var sel = Streamers.ById(_streamer);
                if (sel != null && g.isOnMarket) UiKit.Button(r, Loc.T("Sponsern ", "Sponsor ") + G.MoneyShort(Streamers.SponsorCost(sel)), () => Result(Streamers.Sponsor(sel, gg), Loc.T("Stream gebucht.", "Stream booked.")), 150, 24, sel.Name);
            }
            var selS = Streamers.ById(_streamer);
            if (selS == null) UiKit.Para(right, Tbl.Gray(Loc.T("Links einen Streamer anklicken, um einen gesponserten Stream zu buchen.", "Click a streamer on the left to book a sponsored stream.")), 11);
            else
            {
                UiKit.Separator(right);
                UiKit.Header(right, selS.Name, "iconPlayer");
                UiKit.KV(right, Loc.T("Herkunft · Plattform", "Origin · platform"), Streamers.CountryName(Streamers.CountryOf(selS)) + " · " + (Streamers.IsReal(selS) ? selS.Platform : Loc.T("fiktiver Nachwuchs", "fictional newcomer")), 240);
                UiKit.KV(right, Loc.T("Stil · aktiv seit", "Style · active since"), Streamers.StyleName(selS.Style) + " · " + selS.StartYear, 240);
                UiKit.KV(right, Loc.T("Verhältnis zu dir", "Relationship"), $"{selS.Mood:0}/100" + (selS.Sponsored > 0 ? Loc.T($" · {selS.Sponsored} gesponserte Streams", $" · {selS.Sponsored} sponsored streams") : ""), 240);
                UiKit.KV(right, Loc.T("Preis gesponserter Stream", "Sponsored stream price"), G.MoneyShort(Streamers.SponsorCost(selS)), 240);
            }
            UiKit.Separator(right);
            bool prog = Streamers.ProgramActive;
            UiKit.Toggle(right, Loc.T($"Creator-Programm ({G.MoneyShort(Streamers.ProgramCostMonthly())} im Monat)", $"Creator programme ({G.MoneyShort(Streamers.ProgramCostMonthly())} per month)"), prog, on => Result(Streamers.ToggleProgram()), 460, 24);
            UiKit.KV(right, Loc.T("Ausgaben dieses Jahr / gesamt", "Spend this year / total"), G.MoneyShort(I.StreamSpendYear) + " / " + G.MoneyShort(I.StreamSpendTotal), 240);
            UiKit.Para(right, Tbl.Gray(Loc.T("Multiplayer-, Survival- und Horrorspiele profitieren am stärksten. Bei Story-Spielen schauen viele lieber zu, statt zu kaufen.", "Multiplayer, survival and horror games benefit most. With story games many prefer watching to buying.")), 11);
        }

        // ================================================================== Insolvenzen
        void AuctionsTab(RectTransform body)
        {
            if (!Auctions.On) { Off(body, "Insolvenzauktionen"); return; }
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 3, 0, 440, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Laufende Verfahren", "Open proceedings"), "iconIP_Buy");
            var open = Auctions.Open.ToList();
            if (open.Count == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Gerade keine Insolvenzauktion.", "No insolvency auction right now.")), 13);
            foreach (var a in open)
            {
                var aa = a;
                var r = UiKit.Row(left, 28, () => { _auction = aa.Id; _lot = -1; Rebuild(); }, a.Id == _auction);
                Tbl.Cell(r, "<b>" + a.Name + "</b>" + (a.Rescue ? Tbl.Gray(Loc.T(" (Sanierung)", " (restructuring)")) : ""), 260);
                Tbl.Cell(r, Loc.T("Ende ", "Ends ") + G.DateOf(a.EndWeek), 150);
            }
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Abgeschlossen", "Completed"), "iconPress");
            UiKit.Scroll(left, out var hc, 2);
            foreach (var a in I.Auctions.Where(x => x.Status != 0).Reverse().Take(20))
                UiKit.Para(hc, $"<b>{a.Name}</b> ({G.MonthYear(a.EndWeek)}): " + (a.Status == 2 ? Loc.T("saniert – ", "restructured – ") : "") + a.Outcome, 11);

            var auc = open.FirstOrDefault(x => x.Id == _auction) ?? open.FirstOrDefault();
            if (auc == null) { UiKit.Para(right, Tbl.Gray(Loc.T("Firmen mit erreichtem Enddatum schließen nicht mehr einfach: Gesunde Firmen machen weiter, angeschlagene sanieren sich oder werden versteigert.", "Companies reaching their end date no longer just close: healthy ones carry on, troubled ones restructure or get auctioned.")), 13); return; }
            _auction = auc.Id;
            UiKit.Header(right, auc.Name, "iconIP_Buy");
            Tbl.Head(right, Loc.T("Los", "Lot"), 250, Loc.T("Schätzwert", "Estimate"), 90, Loc.T("Gebot", "Bid"), 90, Loc.T("Führt", "Leading"), 140, Loc.T("Dein Max.", "Your max"), 90);
            for (int i = 0; i < auc.Lots.Count; i++)
            {
                int ii = i;
                var l = auc.Lots[i];
                var r = UiKit.Row(right, 26, () => { _lot = ii; _bid = ""; Rebuild(); }, i == _lot);
                Tbl.Cell(r, (l.Kind == 0 ? "🏢 " : "") + l.Name, 250);
                Tbl.Cell(r, G.MoneyShort(l.Value), 90, true);
                Tbl.Cell(r, G.MoneyShort(l.Bid), 90, true);
                Tbl.Cell(r, l.BidderId < 0 ? Tbl.Gray(Loc.T("niemand", "nobody")) : l.BidderId == G.PlayerId ? Tbl.Green(Loc.T("du", "you")) : G.PubName(l.BidderId), 140);
                Tbl.Cell(r, l.PlayerMax > 0 ? G.MoneyShort(l.PlayerMax) : "–", 90, true);
            }
            if (_lot < 0 || _lot >= auc.Lots.Count) { UiKit.Para(right, Tbl.Gray(Loc.T("Ein Los anklicken, um mitzubieten.", "Click a lot to bid.")), 12); return; }
            var lot = auc.Lots[_lot];
            UiKit.Separator(right);
            UiKit.KV(right, Loc.T("Mindestgebot", "Minimum bid"), G.MoneyShort(Auctions.MinNext(lot)), 200);
            UiKit.KV(right, Loc.T("Mitbietende Firmen", "Rival bidders"), lot.Bidders.Count == 0 ? Tbl.Gray(Loc.T("keine", "none")) : string.Join(", ", lot.Bidders.Select(G.PubName)), 200);
            var row = UiKit.HBox(right, 30, 6);
            UiKit.Label(row, Loc.T("Höchstgebot", "Maximum bid"), 14, 120);
            UiKit.Input(row, _bid, s => _bid = s, 160, 28, G.MoneyShort(Auctions.MinNext(lot)), InputField.ContentType.IntegerNumber);
            UiKit.Button(row, Loc.T("Setzen", "Set"), () => { double v; if (!double.TryParse(_bid, out v)) v = Auctions.MinNext(lot); Result(Auctions.SetMax(auc, lot, v), Loc.T("Gebot hinterlegt.", "Bid placed.")); }, 100, 28);
            var row2 = UiKit.HBox(right, 30, 6);
            foreach (double f in new[] { 1.0, 1.25, 1.5, 2.0 })
            {
                double ff = f;
                UiKit.Button(row2, f == 1.0 ? Loc.T("Mindestgebot", "Minimum") : "×" + f.ToString("0.##", Loc.Culture) + Loc.T(" Schätzwert", " estimate"), () => Result(Auctions.SetMax(auc, lot, ff == 1.0 ? Auctions.MinNext(lot) : lot.Value * ff), Loc.T("Gebot hinterlegt.", "Bid placed.")), 150, 26);
            }
            UiKit.Para(right, Tbl.Gray(Loc.T("Du bietest automatisch nur so weit wie nötig mit. Bezahlt wird erst beim Zuschlag; IPs kosten wie im IP-Handel, Firmen wie beim Firmenkauf (beides steuerlich als Ausgabe).", "You automatically bid only as far as needed. You pay on winning; IPs are booked like IP trades, companies like company purchases (both as expenses for tax).")), 11);
        }

        // ================================================================== Wertungsboni
        void ClausesTab(RectTransform body)
        {
            if (!ReviewBonus.On) { Off(body, "Wertungsboni"); return; }
            UiKit.Header(body, Loc.T("Wertungsboni in Verträgen", "Rating bonuses in contracts"), "iconMarketAnalyse");
            UiKit.Para(body, Tbl.Gray(Loc.T("Publisher zahlen dir einen Bonus, wenn dein Spiel eine Zielwertung erreicht (Publishing-Vorschüsse, Publisher-Verträge). Bei IP-Aufträgen kannst du Fremdentwicklern selbst einen Bonus versprechen – das spornt sie an. Auftragsspiele haben ihren Bonus schon im Spiel.",
                                            "Publishers pay you a bonus if your game reaches a target rating (publishing advances, publisher contracts). For IP deals you can promise external developers a bonus yourself – it motivates them. Contract games already have their bonus in the base game.")), 12);
            Tbl.Head(body, Loc.T("Spiel", "Game"), 240, Loc.T("Vertrag", "Contract"), 470, Loc.T("Wertung", "Rating"), 70, Loc.T("Status", "Status"), 140);
            UiKit.Scroll(body, out var c, 2);
            var list = I.Clauses.AsEnumerable().Reverse().Take(60).ToList();
            if (list.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Verträge mit Wertungsbonus.", "No contracts with a rating bonus yet."));
            foreach (var cl in list)
            {
                var g = G.Game(cl.GameId);
                var r = UiKit.Row(c, 26);
                Tbl.Cell(r, g ? g.GetNameSimple() : "?", 240);
                Tbl.Cell(r, ReviewBonus.Describe(cl), 470);
                Tbl.Cell(r, cl.Score >= 0 ? cl.Score + " %" : "–", 70, true);
                Tbl.Cell(r, cl.Status == 0 ? Tbl.Gray(Loc.T("offen", "open")) : cl.Status == 1 ? Tbl.Green(Loc.T("ausgezahlt", "paid")) : Tbl.Red(Loc.T("verfehlt", "missed")), 140);
            }
        }
    }
}
