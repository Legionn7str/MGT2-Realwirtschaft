using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>Eigene Controller (seit 1.11): Übersicht, neues Projekt, eingestellte Modelle.</summary>
    public class ControllerWindow : ModWindow
    {
        protected override string Title => Loc.T("Controller & Zubehör", "Controllers & accessories");
        protected override string IconName => "iconKonsolenEntwicklung";
        protected override Vector2 Size => new Vector2(1280, 800);

        // Formular „Neuer Controller“
        string _name = "";
        int _kind, _comp = -1, _plat = -1, _room = -1, _care = 1;
        readonly HashSet<int> _feats = new HashSet<int>();
        float _rel = 1f;   // Preis im Verhältnis zum marktüblichen Preis

        protected override void Build(RectTransform body)
        {
            if (!Cfg.CtrlDev.Value) UiKit.Label(body, Tbl.Red(Loc.T("Eigene Controller sind in der Konfiguration ausgeschaltet.", "Own controllers are disabled in the config.")), 14);
            TabBar(body, new[]
            {
                Loc.T($"Übersicht ({Controllers.InDev.Count() + Controllers.OnMarket.Count()})", $"Overview ({Controllers.InDev.Count() + Controllers.OnMarket.Count()})"),
                Loc.T("Neuer Controller", "New controller"),
                Loc.T($"Eingestellt ({Controllers.Ended.Count()})", $"Discontinued ({Controllers.Ended.Count()})"),
            });
            if (!Controllers.On) { UiKit.NoEntry(body, Loc.T("Kein Spielstand geladen oder Mehrspieler.", "No save loaded or multiplayer.")); return; }
            if (Tab == 0) Overview(body); else if (Tab == 1) New(body); else Archive(body);
        }

        static ControllerState C => State.S.X.Ctrl;

        // ------------------------------------------------------------------ Übersicht
        void Overview(RectTransform body)
        {
            var kpi = UiKit.HBox(body, 30, 18);
            UiKit.Label(kpi, Loc.T($"Marke: <b>{C.Brand:0}</b>/100", $"Brand: <b>{C.Brand:0}</b>/100"), 14, 170);
            UiKit.Label(kpi, Loc.T($"Umsatz {G.Year}: <b>{G.MoneyShort(C.RevenueYear)}</b>", $"Revenue {G.Year}: <b>{G.MoneyShort(C.RevenueYear)}</b>"), 14, 230);
            UiKit.Label(kpi, Loc.T("Gewinn: ", "Profit: ") + "<b>" + G.Colored(G.MoneyShort(C.ProfitYear), C.ProfitYear) + "</b>", 14, 190);
            UiKit.Label(kpi, Tbl.Gray(Loc.T($"Vorjahr {G.MoneyShort(C.RevenueLastYear)} / {G.MoneyShort(C.ProfitLastYear)}", $"last year {G.MoneyShort(C.RevenueLastYear)} / {G.MoneyShort(C.ProfitLastYear)}")), 13, 300);
            UiKit.Label(kpi, Loc.T($"Verkauft: <b>{G.Num(C.SoldTotal)}</b>", $"Sold: <b>{G.Num(C.SoldTotal)}</b>"), 14, -1);

            UiKit.Scroll(body, out var c, 3);
            var dev = Controllers.InDev.ToList();
            UiKit.Header(c, Loc.T($"In Entwicklung ({dev.Count})", $"In development ({dev.Count})"), "iconKonsolenEntwicklung");
            if (dev.Count == 0) UiKit.NoEntry(c, Loc.T("Kein Controller in Entwicklung. Neues Projekt im Reiter „Neuer Controller“ – du brauchst einen freien Hardwareraum.", "No controller in development. Start one in the \"New controller\" tab – you need a free hardware room."));
            var rooms = Controllers.HardwareRooms().OrderBy(r => r.myID).ToList();
            foreach (var p in dev)
            {
                var row = UiKit.Row(c, 40);
                UiKit.Label(row, "<b>" + p.Name + "</b>\n" + Tbl.Gray(Controllers.KindName(p.Kind) + " · " + Controllers.CompName(p.Comp)), 13, 250);
                UiKit.Label(row, Controllers.PlatName(p.Platform), 13, 150);
                double pct = p.WorkTotal > 0 ? p.Work / p.WorkTotal : 0;
                UiKit.Bar(row, (float)pct, new Color(0.3f, 0.6f, 0.95f), $"{pct * 100:0} %", 170, 20);
                string why = Controllers.Pause(p);
                double rate = Controllers.Rate(p);
                string st = why != null ? Tbl.Red(Loc.T("ruht: ", "on hold: ") + why)
                          : rate > 0 ? Loc.T($"≈ {Math.Ceiling((p.WorkTotal - p.Work) / rate):0} Wochen", $"≈ {Math.Ceiling((p.WorkTotal - p.Work) / rate):0} weeks") + Tbl.Gray($"  ({p.WorkLastWeek:0} " + Loc.T("Pkt./Woche", "pts/week") + ")")
                          : Tbl.Gray(Loc.T("startet …", "starting …"));
                UiKit.Label(row, st, 13, 300);
                var pp = p;
                int cur = rooms.FindIndex(r => r.myID == p.RoomId);
                var names = rooms.Select(r => Controllers.RoomName(r) + (r.taskID != -1 ? Loc.T(" (belegt)", " (busy)") : "")).ToList();
                if (cur < 0) { names.Insert(0, Loc.T("– Raum wählen –", "– pick a room –")); cur = 0; }
                bool offset = rooms.FindIndex(r => r.myID == p.RoomId) < 0;
                UiKit.Dropdown(row, names, cur, v => { int i = offset ? v - 1 : v; if (i >= 0 && i < rooms.Count) Result(Controllers.MoveRoom(pp, rooms[i]), Loc.T("Raum gewechselt.", "Room changed.")); }, 200);
                UiKit.Button(row, Loc.T("Abbrechen", "Cancel"), () => Result(Controllers.Cancel(pp), Loc.T("Projekt abgebrochen.", "Project cancelled.")), 110, 30,
                    Loc.T($"Bisherige Kosten ({G.MoneyShort(p.DevCost)}) sind verloren.", $"Costs so far ({G.MoneyShort(p.DevCost)}) are lost."));
            }

            var mk = Controllers.OnMarket.OrderByDescending(p => p.RevWeek).ToList();
            UiKit.Header(c, Loc.T($"Im Handel ({mk.Count})", $"On sale ({mk.Count})"), "iconKonsoleSells");
            if (mk.Count == 0) { UiKit.NoEntry(c, Loc.T("Noch kein Controller im Handel.", "No controller on sale yet.")); }
            else
            {
                var h = UiKit.HBox(c, 22, 6);
                string[] heads = { Loc.T("Controller", "Controller"), Loc.T("Plattform", "Platform"), Loc.T("Qualität", "Quality"), Loc.T("Preis", "Price"), Loc.T("Woche", "Week"), Loc.T("Gesamt", "Total"), Loc.T("Gewinn", "Profit") };
                float[] widths = { 250, 150, 70, 150, 120, 100, 110 };
                for (int i = 0; i < heads.Length; i++) UiKit.Label(h, Tbl.Gray(heads[i]), 12, widths[i]);
            }
            foreach (var p in mk)
            {
                var row = UiKit.Row(c, 40);
                UiKit.Label(row, "<b>" + p.Name + "</b>\n" + Tbl.Gray(Controllers.KindName(p.Kind) + " · " + Loc.T($"{Controllers.AgeWeeks(p) / 48.0:0.0} J.", $"{Controllers.AgeWeeks(p) / 48.0:0.0} y")), 13, 250);
                var plat = Controllers.Plat(p.Platform);
                UiKit.Label(row, Controllers.PlatName(p.Platform) + (Controllers.OwnPlatform(plat) ? Tbl.Gray(Loc.T("\neigene Konsole", "\nown console")) : Controllers.PaysLicense(plat) ? Tbl.Gray(Loc.T("\nLizenz 9 %", "\nlicence 9%")) : ""), 13, 150);
                UiKit.Label(row, $"{p.Quality:0}", 14, 70);
                UiKit.Label(row, G.Price(p.Price) + "\n" + Tbl.Gray(Loc.T($"üblich {G.Price(p.FairPrice)}", $"usual {G.Price(p.FairPrice)}")), 13, 150);
                UiKit.Label(row, G.Num(p.SoldWeek) + Loc.T(" Stk.", " units") + "\n" + G.Colored(G.MoneyShort(p.ProfitWeek), p.ProfitWeek), 13, 120);
                UiKit.Label(row, G.Num(p.Sold), 13, 100);
                UiKit.Label(row, G.Colored(G.MoneyShort(p.Profit), p.Profit), 13, 110);
                var pp = p;
                UiKit.Button(row, "−5 %", () => Result(Controllers.SetPrice(pp, pp.Price * 0.95)), 60, 30);
                UiKit.Button(row, "+5 %", () => Result(Controllers.SetPrice(pp, pp.Price * 1.05)), 60, 30);
                double ad = Controllers.AdCost(p);
                UiKit.Button(row, Loc.T("Werbung", "Advertise"), () => Result(Controllers.Advertise(pp), Loc.T("Werbekampagne gestartet.", "Ad campaign started.")), 90, 30,
                    Loc.T($"Kampagne für {G.MoneyShort(ad)}: mehr Absatz für einige Wochen (Hype {p.Hype:0}/100).", $"Campaign for {G.MoneyShort(ad)}: more sales for a few weeks (hype {p.Hype:0}/100)."));
                UiKit.Button(row, Loc.T("Einstellen", "Discontinue"), () => Result(Controllers.Discontinue(pp), Loc.T("Controller eingestellt.", "Controller discontinued.")), 100, 30);
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Der Absatz hängt an den aktiven Nutzern der Plattform, an Qualität, Preis, Marke, Werbung und Alter. Händler behalten 30 % des Ladenpreises, fremde Konsolen kosten 9 % Lizenz je Stück. November und Dezember verkaufen am meisten. Nach etwa einem Jahr mit sehr wenig Absatz wird ein Controller automatisch eingestellt.",
                "Sales depend on the platform's active users, quality, price, brand, advertising and age. Retailers keep 30% of the shelf price, third-party consoles cost a 9% licence per unit. November and December sell the most. After about a year with very low sales a controller is discontinued automatically.")), 12);
        }

        // ------------------------------------------------------------------ Neuer Controller
        void New(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 5);
            var kinds = Enumerable.Range(0, Controllers.Kinds.Length).Where(Controllers.KindAvailable).ToList();
            if (!kinds.Contains(_kind)) _kind = kinds.FirstOrDefault();
            var comps = Controllers.ResearchedComps();
            var plats = Controllers.TargetPlatforms();
            var rooms = Controllers.HardwareRooms().OrderBy(r => r.myID).ToList();
            var free = rooms.Where(r => Controllers.ProjectIn(r.myID) == null).ToList();

            if (comps.Count == 0)
            {
                UiKit.Para(c, Tbl.Red(Loc.T("Du hast noch keine Controller-Technik erforscht. Erforsche in der Hardware-Forschung (Forschungsraum → Hardware) mindestens „Controller I“.", "You haven't researched any controller technology yet. Research at least \"Controller I\" in hardware research (research room → hardware).")), 14);
                return;
            }
            if (rooms.Count == 0)
            {
                UiKit.Para(c, Tbl.Red(Loc.T("Du hast noch keinen Hardwareraum (Konsolenentwicklung). Baue einen Raum dieses Typs und stelle Techniker hinein.", "You don't have a hardware room (console development) yet. Build one and staff it with technicians.")), 14);
                return;
            }

            UiKit.Header(c, Loc.T("Produkt", "Product"), "iconKonsolenEntwicklung");
            var nrow = UiKit.HBox(c, 30, 8);
            UiKit.Label(nrow, Loc.T("Name", "Name"), 14, 220);
            UiKit.Input(nrow, _name, v => _name = v, 320, 30, Controllers.DefaultName(_kind));
            DropRow(c, Loc.T("Art", "Type"), kinds.Select(Controllers.KindName).ToList(), kinds.IndexOf(_kind), v => { _kind = kinds[v]; _feats.RemoveWhere(f => !Controllers.FeatFits(f, _kind)); Rebuild(); }, 220, 320);
            UiKit.Para(c, Tbl.Gray(Controllers.KindInfo(_kind)), 13);
            if (_comp < 0 || !comps.Contains(_comp)) _comp = comps[0];
            DropRow(c, Loc.T("Controller-Technik", "Controller technology"), comps.Select(i => Controllers.CompName(i) + Loc.T($" (Stufe {Controllers.CompTech(i)})", $" (level {Controllers.CompTech(i)})")).ToList(), comps.IndexOf(_comp), v => { _comp = comps[v]; Rebuild(); }, 220, 320);
            string nextInfo = Controllers.NextCompInfo();
            if (nextInfo != "") UiKit.Para(c, Tbl.Gray(nextInfo), 12);
            int best = Controllers.BestMarketTech();
            if (Controllers.CompTech(_comp) < best)
                UiKit.Para(c, "<color=#A46000>" + Loc.T($"Am Markt gibt es schon Technikstufe {best} – ältere Technik kostet Qualität und verkauft sich schlechter.", $"Level {best} technology is already on the market – older tech costs quality and sells worse.") + "</color>", 13);

            UiKit.Header(c, Loc.T("Ausstattung", "Features"), "iconOptions");
            var feats = Controllers.FeaturesFor(_kind).ToList();
            _feats.RemoveWhere(f => !feats.Contains(f));
            if (feats.Count == 0) UiKit.Para(c, Tbl.Gray(Loc.T("Für diese Art gibt es in diesem Jahr noch keine Zusatzausstattung.", "No extra features for this type this year.")), 13);
            for (int i = 0; i < feats.Count; i += 2)
            {
                var fr = UiKit.HBox(c, 28, 12);
                for (int j = i; j < Math.Min(i + 2, feats.Count); j++)
                {
                    int f = feats[j];
                    var d = Controllers.Features[f];
                    UiKit.Toggle(fr, Controllers.FeatName(f) + Tbl.Gray(Loc.T($"  Q +{d.Q:0} · Kosten +{d.Cost * 100:0} %", $"  Q +{d.Q:0} · cost +{d.Cost * 100:0}%")), _feats.Contains(f), v => { if (v) _feats.Add(f); else _feats.Remove(f); Rebuild(); }, 560, 26);
                }
            }
            DropRow(c, Loc.T("Sorgfalt", "Care"), new[] { 0, 1, 2 }.Select(Controllers.CareName).ToList(), _care, v => { _care = v; Rebuild(); }, 220, 420);

            UiKit.Header(c, Loc.T("Markt & Entwicklung", "Market & development"), "iconKonsoleSells");
            if (plats.Count == 0) { UiKit.Para(c, Tbl.Red(Loc.T("Keine passende Plattform im Handel (PC oder Konsole).", "No suitable platform on the market (PC or console).")), 14); return; }
            if (_plat < 0 || !plats.Any(p => p.myID == _plat)) _plat = plats[0].myID;
            DropRow(c, Loc.T("Zielplattform", "Target platform"), plats.Select(p => p.GetName() + Tbl.Gray($"  {G.Num(p.GetAktiveNutzer())} " + Loc.T("Nutzer", "users") + (Controllers.OwnPlatform(p) ? Loc.T(" · eigene", " · own") : Controllers.PaysLicense(p) ? Loc.T(" · Lizenz", " · licence") : ""))).ToList(),
                plats.FindIndex(p => p.myID == _plat), v => { _plat = plats[v].myID; Rebuild(); }, 220, 420);
            if (free.Count == 0) { UiKit.Para(c, Tbl.Red(Loc.T("Alle Hardwareräume haben schon ein Controller-Projekt.", "All hardware rooms already have a controller project.")), 14); return; }
            if (_room < 0 || !free.Any(r => r.myID == _room)) _room = (free.FirstOrDefault(r => r.taskID == -1) ?? free[0]).myID;
            DropRow(c, Loc.T("Hardwareraum", "Hardware room"), free.Select(r => Controllers.RoomName(r) + Tbl.Gray($"  {Controllers.Staff(r).Count} " + Loc.T("Mitarbeiter", "staff") + (r.taskID != -1 ? Loc.T(" · belegt", " · busy") : Loc.T(" · frei", " · free")))).ToList(),
                free.FindIndex(r => r.myID == _room), v => { _room = free[v].myID; Rebuild(); }, 220, 420);
            var room = free.FirstOrDefault(r => r.myID == _room);
            if (room && room.taskID != -1)
                UiKit.Para(c, "<color=#A46000>" + Loc.T("Der Raum arbeitet gerade an einer Aufgabe des Spiels – der Controller ruht, bis der Raum frei ist.", "The room is busy with a game task – the controller waits until the room is free.") + "</color>", 13);

            var plat = plats.First(p => p.myID == _plat);
            var fl = _feats.ToList();
            var basePlan = Controllers.PlanFor(_kind, _comp, fl, _care, plat, room, 1);
            double fair = Math.Max(1, basePlan.FairPrice);
            SliderRow(c, Loc.T("Ladenpreis", "Shelf price"), 0.6f, 1.6f, _rel, false, v => G.Price(fair * v) + Tbl.Gray($"  ({v * 100:0} % " + Loc.T("des üblichen Preises", "of the usual price") + ")"), v => _rel = v, 220, 320);
            UiKit.Button(c, Loc.T("Kalkulation aktualisieren", "Update calculation"), () => Rebuild(), 240, 28);
            double price = Math.Round(fair * _rel, 2);
            var pl = Controllers.PlanFor(_kind, _comp, fl, _care, plat, room, price);

            UiKit.Header(c, Loc.T("Kalkulation", "Calculation"), "iconInfo");
            UiKit.KV(c, Loc.T("Entwicklungsaufwand", "Development effort"), $"{pl.Work:N0} " + Loc.T("Punkte", "points") + (pl.Weeks > 0 ? Tbl.Gray(Loc.T($"  ≈ {pl.Weeks:0} Wochen mit diesem Raum", $"  ≈ {pl.Weeks:0} weeks with this room")) : Tbl.Gray(Loc.T("  (keine Mitarbeiter im Raum)", "  (no staff in the room)"))), 280);
            UiKit.KV(c, Loc.T("Erwartete Qualität", "Expected quality"), $"{pl.ExpectedQ:0} / 100" + Tbl.Gray(Loc.T("  (Technik, Ausstattung, Können der Techniker, Sorgfalt)", "  (technology, features, technicians' skill, care)")), 280);
            UiKit.KV(c, Loc.T("Prototypen & Zertifizierung", "Prototypes & certification"), G.MoneyShort(pl.DevCost) + Tbl.Gray(Loc.T("  sofort, dazu der Produktionsanlauf bei Fertigstellung", "  now, plus production ramp-up when done")), 280);
            UiKit.KV(c, Loc.T("Herstellkosten je Stück", "Unit cost"), G.Price(pl.UnitCost) + Tbl.Gray(Loc.T("  (sinken mit der Zeit)", "  (fall over time)")), 280);
            double margin = price * Controllers.RetailShare - pl.UnitCost - pl.License;
            UiKit.KV(c, Loc.T("Erlös je Stück", "Net per unit"), G.Colored(G.Price(margin), margin) + Tbl.Gray(Loc.T($"  = {G.Price(price)} − 30 % Handel − Herstellung" + (pl.License > 0 ? " − 9 % Lizenz" : ""), $"  = {G.Price(price)} − 30% retail − manufacturing" + (pl.License > 0 ? " − 9% licence" : ""))), 280);
            UiKit.KV(c, Loc.T("Absatz im ersten Jahr (Schätzung)", "First-year sales (estimate)"), G.Num(pl.Units) + Loc.T(" Stück", " units") + Tbl.Gray($"  · " + Loc.T("Gewinn", "profit") + $" ≈ {G.MoneyShort(pl.Units * margin)}"), 280, 14,
                Loc.T("Ohne Weihnachtsgeschäft, Werbung und Zufall. Die Plattform muss Nutzer haben: je mehr aktive Nutzer, desto mehr Käufer.", "Without holiday season, ads and chance. The platform needs users: the more active users, the more buyers."));
            if (pl.Error != null) UiKit.Para(c, Tbl.Red(pl.Error), 14);
            var b = UiKit.Button(c, Loc.T("Entwicklung starten", "Start development"), () =>
            {
                string e = Controllers.Start(_name, _kind, _comp, fl, _care, plat, room, price);
                if (e == null) { _name = ""; _feats.Clear(); Tab = 0; }
                Result(e, Loc.T("Controller-Entwicklung gestartet.", "Controller development started."));
            }, 260, 34);
            UiKit.SetInteractable(b, pl.Error == null);
            UiKit.Para(c, Tbl.Gray(Loc.T("Die Mitarbeiter des Raums entwickeln wie an einer Konsole (Technik) und lernen dabei. Der Raum muss frei sein: Startest du dort eine Konsole oder eine andere Aufgabe, ruht der Controller so lange.",
                "The room's staff develop as on a console (technology) and learn from it. The room must be free: if you start a console or another task there, the controller waits.")), 12);
        }

        // ------------------------------------------------------------------ Eingestellt
        void Archive(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 3);
            var l = Controllers.Ended.OrderByDescending(p => p.EndWeek).ToList();
            if (l.Count == 0) UiKit.NoEntry(c, Loc.T("Noch kein Controller eingestellt.", "No controller discontinued yet."));
            foreach (var p in l)
            {
                var row = UiKit.Row(c, 34);
                UiKit.Label(row, "<b>" + p.Name + "</b>" + Tbl.Gray(" · " + Controllers.KindName(p.Kind)), 13, 330);
                UiKit.Label(row, Controllers.PlatName(p.Platform), 13, 170);
                UiKit.Label(row, Loc.T($"Q {p.Quality:0}", $"Q {p.Quality:0}"), 13, 70);
                UiKit.Label(row, (p.ReleaseWeek >= 0 ? G.MonthYear(p.ReleaseWeek) : "–") + " – " + (p.EndWeek >= 0 ? G.MonthYear(p.EndWeek) : "–"), 13, 200);
                UiKit.Label(row, G.Num(p.Sold) + Loc.T(" Stk.", " units"), 13, 140);
                UiKit.Label(row, Loc.T("Gewinn ", "Profit ") + G.Colored(G.MoneyShort(p.Profit), p.Profit), 13, -1);
            }
        }
    }
}
