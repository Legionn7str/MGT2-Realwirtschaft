using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Fremdentwickler entwickeln Spiele deiner IPs.
    /// Modell 0 „Publisher“: Du zahlst das Budget in Raten (Vertrag, Vertical Slice, Alpha, Gold), veröffentlichst selbst und
    /// zahlst dem Studio Tantiemen erst, wenn der Vorschuss eingespielt ist (wie in der Branche üblich).
    /// Modell 1 „Lizenz“: Das Studio finanziert und veröffentlicht selbst; du erhältst eine Einmalzahlung und eine Umsatzbeteiligung.
    /// Das Spielobjekt liegt beim Fremdstudio in Entwicklung; ein Hook verhindert, dass das Studio es selbst herausbringt.
    /// </summary>
    public static class Commissions
    {
        static ModState S => State.S;
        static OutState O => State.S.X.Out;

        public static void RegisterHandlers()
        {
            Decisions.Register("ip_milestone", OnMilestone);
            Decisions.Register("ip_done", OnDone);
            Decisions.Register("ip_event", OnEvent);
            Decisions.Register("ip_insolvent", OnInsolvent);
            Decisions.Register("ip_minfail", OnMinFail);
        }

        /// <summary>Auftragsarten: 1 Fortsetzung, 2 Spin-off, 3 Remaster, 5 Port (PC/Konsole), 9 Handy-Port.</summary>
        public static readonly int[] Kinds = { 1, 2, 3, 5, 9 };
        public static string KindName(int k) => k == 9 ? Loc.T("Handy-Port", "Mobile port") : k == 5 ? Loc.T("Port (PC/Konsolen)", "Port (PC/consoles)") : Subsidiaries.KindName(k);

        public static IEnumerable<IpCommission> Active => S?.X?.Out == null ? Enumerable.Empty<IpCommission>() : O.Commissions.Where(c => c.Status <= 1);

        public static bool IsCommissioned(int gameId)
        {
            if (S?.X?.Out == null) return false;
            foreach (var c in O.Commissions) if (c.GameId == gameId && c.Status <= 2) return true;
            return false;
        }

        /// <summary>Eigenes (nicht beauftragtes) Spiel eines Studios in Entwicklung.</summary>
        public static gameScript OwnGameInDevelopment(int devId)
        {
            foreach (var g in G.AllGames)
                if (g.inDevelopment && !g.isOnMarket && g.developerID == devId && !IsCommissioned(g.myID) && !Publishing.IsPitched(g.myID)) return g;
            return null;
        }

        /// <summary>Für den Hook: beauftragte Spiele vor dem Release-Durchlauf des Studios verstecken.</summary>
        public static List<gameScript> HideFor(int devId)
        {
            if (S?.X?.Out == null) return null;
            List<gameScript> res = null;
            foreach (var c in O.Commissions)
            {
                if (c.DevId != devId || c.Status > 2) continue;
                var g = G.Game(c.GameId);
                if (g && g.inDevelopment && !g.isOnMarket) { g.isOnMarket = true; (res ?? (res = new List<gameScript>())).Add(g); }
            }
            return res;
        }

        // ===================================================================== Auswahl
        public static IEnumerable<gameScript> Bases(int kind)
        {
            foreach (var g in G.AllGames)
            {
                if (g.ownerID != G.PlayerId || g.inDevelopment || g.sellsTotal <= 0 || g.gameTyp != 0) continue;
                if (g.typ_addon || g.typ_bundle || g.typ_budget || g.typ_goty || g.typ_bundleAddon || g.typ_addonStandalone || g.typ_contractGame || g.auftragsspiel) continue;
                if (!(g.typ_standard || g.typ_nachfolger || g.typ_spinoff || g.typ_remaster)) continue;
                if (Active.Any(c => c.Spec.BaseGameId == g.myID && KindOf(c) == kind)) continue;
                switch (kind)
                {
                    case 1: if (g.nachfolger_created || g.portID >= 0 || g.typ_remaster) continue; break;
                    case 2: if (g.portID >= 0) continue; break;
                    case 3: if (g.remaster_created || g.typ_remaster || g.portID >= 0 || g.isOnMarket || G.Year - g.date_year < 5) continue; break;
                    case 5: if (g.portID >= 0 || g.handy || g.arcade) continue; break;
                    case 9: if (G.Year < 2008 || g.handy || g.arcade || g.portID >= 0 || (g.portExist != null && g.portExist.Length > 1 && g.portExist[1])) continue; break;
                }
                yield return g;
            }
        }

        public static int KindOf(IpCommission c) => c.Spec.Kind == 5 && c.Spec.PortPlatform == 1 ? 9 : c.Spec.Kind;

        static Company Co(publisherScript p) => Market.Get(p.myID);
        public static bool Bankrupt(publisherScript p)
        {
            var c = Co(p);
            return c != null && (c.Closed || c.DelistReason == "bankrupt");
        }

        public static IEnumerable<publisherScript> Studios(bool mobile)
        {
            foreach (var p in G.Publishers)
            {
                if (p.myID == G.PlayerId || p.isPlayer || !p.developer || !p.isUnlocked || G.IsClosed(p)) continue;
                bool sub = false; try { sub = p.IsTochterfirma(); } catch { }
                if (sub) continue;
                if (!mobile && p.onlyMobile) continue;
                if (Bankrupt(p)) continue;
                if (Active.Any(c => c.DevId == p.myID)) continue;
                yield return p;
            }
        }

        // ===================================================================== Angebot und Qualität
        public class Offer
        {
            public double Stars, PriceF, AskBudget, Royalty, Upfront, OwnBudget, IpStrength, Score, Lo, Hi;
            public int AskWeeks, OwnWeeks, Xp;
            public bool Familiar, Refuses;
            public string Why;
            public List<string> Notes = new List<string>();
        }

        public static double IpStrength(gameScript b)
        {
            if (!b) return 0;
            double rev = G.Clamp(b.reviewTotal / 100.0, 0, 1);
            double sales = G.Clamp(Math.Log10(1 + Math.Max(0, b.sellsTotal)) / 7.0, 0, 1);
            return G.Clamp(0.55 * rev + 0.45 * sales, 0, 1);
        }

        /// <summary>Spezifikation aus Basisspiel und Art (Genre, Thema, Größe wie das Original).</summary>
        public static Order SpecFor(gameScript b, int kind, int size)
        {
            var o = new Order { Kind = kind == 9 ? 5 : kind, PortPlatform = kind == 9 ? 1 : 0, BaseGameId = b ? b.myID : -1, Vision = 0, Platform = 0 };
            if (b)
            {
                o.Genre = b.maingenre; o.SubGenre = b.subgenre; o.Theme = b.gameMainTheme; o.SubTheme = b.gameSubTheme; o.Target = b.gameZielgruppe;
                o.Size = (kind == 1 || kind == 2) ? G.Clamp(size, 0, Econ.MaxSize(G.Year)) : b.gameSize;
            }
            Subsidiaries.Reference(o, out double rb, out int rw, out double rm);
            o.Budget = rb; o.Weeks = rw; o.Marketing = 0;
            return o;
        }

        public static Offer Quote(publisherScript p, Order o, int model)
        {
            var r = new Offer();
            var b = G.Game(o.BaseGameId);
            r.Stars = p ? p.stars : 40;
            r.PriceF = 0.8 + r.Stars / 250.0;
            Subsidiaries.Reference(o, out double rb, out int rw, out _);
            r.AskBudget = Cfg.CostCap.Value ? Math.Min(Econ.MaxDevBudget, rb * r.PriceF) : rb * r.PriceF;
            r.AskWeeks = Math.Max(4, (int)Math.Round(rw * (1.15 - r.Stars / 400.0)));
            r.Xp = G.AllGames.Count(g => g.developerID == p.myID && !g.inDevelopment && g.maingenre == o.Genre);
            r.Familiar = b && G.AllGames.Any(g => g.developerID == p.myID && g.mainIP == b.mainIP && !g.inDevelopment);
            r.IpStrength = IpStrength(b);
            r.Royalty = model == 0 ? G.Clamp(0.10 + r.Stars * 0.0015, 0.1, 0.25) : G.Clamp(0.05 + r.IpStrength * 0.08, 0.05, 0.13);
            r.OwnBudget = rb * (0.75 + r.Stars / 300.0) * r.PriceF;
            r.OwnWeeks = Math.Max(4, rw);
            r.Upfront = model == 1 ? Econ.RefBudget(Math.Max(0, o.Size)) * (0.03 + r.IpStrength * 0.15) * (o.Kind == 5 ? 0.3 : o.Kind == 3 ? 0.5 : 1) : 0;
            if (model == 1 && r.IpStrength < 0.35) { r.Refuses = true; r.Why = Loc.T("Die IP ist für ein Lizenzgeschäft zu schwach (Wertung und Verkäufe zu niedrig).", "The IP is too weak for a licensing deal (rating and sales too low)."); }
            if (p.onlyMobile && o.PortPlatform != 1) { r.Refuses = true; r.Why = Loc.T("Dieses Studio entwickelt nur für Handys.", "This studio only develops for mobile."); }
            return r;
        }

        /// <summary>Erwartete Qualität (0–100) für Budget und Zeit.</summary>
        public static double Score(publisherScript p, Order o, double budget, int weeks, Offer q, List<string> notes)
        {
            double stars = q.Stars;
            var ceo = Ceos.Of(Market.Get(p.myID));
            double vision = ceo != null ? ceo.Vision : 50, mgmt = ceo != null ? ceo.Mgmt : 50;
            double cap = 28 + stars * 0.48 + (vision - 50) * 0.12 + (mgmt - 50) * 0.06 + Math.Min(8, q.Xp * 2) + (q.Familiar ? 5 : 0);
            if (o.Kind == 3) cap += 6; else if (o.Kind == 1) cap += 2; else if (o.Kind == 5) cap += 3;
            Subsidiaries.Reference(o, out double rb, out int rw, out _);
            double bb = budget / Math.Max(0.1, q.PriceF) / Math.Max(1, rb);
            double t = weeks / Math.Max(1.0, rw);
            double bf = Math.Min(1.2, (1 - Math.Exp(-1.7 * bb)) / 0.817);
            double tf = t < 1 ? 0.55 + 0.45 * Math.Pow(t, 0.7) : t <= 1.4 ? 1 + (t - 1) * 0.1 : Math.Max(0.5, 1.04 - (t - 1.4) * 0.25);
            double bal = Math.Max(0.75, 1 - Math.Max(0, bb / Math.Max(0.1, t) - 2.5) * 0.04);
            double ceiling = Math.Min(98, stars + 30 - Math.Max(0, o.Size - Subsidiaries.CapSize(stars)) * 10);
            double score = G.Clamp(cap * Math.Pow(bf, 0.8) * tf * bal, 5, Math.Max(20, ceiling));
            var b = G.Game(o.BaseGameId);
            if (o.Kind == 5 && b) score = Math.Max(20, b.reviewTotal) * G.Clamp(0.8 + (bf * tf - 0.6) * 0.45, 0.7, 1.0);
            if (notes != null)
            {
                if (bb < 0.6) notes.Add(Loc.T("Budget deutlich zu knapp.", "Budget far too low."));
                else if (bb < 0.9) notes.Add(Loc.T("Budget etwas knapp.", "Budget a bit tight."));
                else if (bb > 2.2) notes.Add(Loc.T("Mehr Geld bringt kaum noch Qualität.", "More money barely adds quality."));
                if (t < 0.7) notes.Add(Loc.T("Zeitplan sehr eng.", "Very tight schedule."));
                if (o.Size > Subsidiaries.CapSize(stars)) notes.Add(Loc.T("Das Studio ist für diese Spielgröße eigentlich zu klein.", "The studio is actually too small for this game size."));
                if (q.Familiar) notes.Add(Loc.T("Kennt die IP aus früheren Teilen.", "Knows the IP from earlier entries."));
                if (q.Xp >= 3) notes.Add(Loc.T("Viel Erfahrung im Genre.", "Lots of genre experience."));
                notes.Add(Loc.T("Weniger Kontrolle als bei eigenen Studios: größere Streuung.", "Less control than with own studios: wider spread."));
            }
            return score;
        }

        /// <summary>Ein versprochener Wertungsbonus spornt das Studio an (je höher der Bonus, desto mehr).</summary>
        public static double BonusMotivation(IpCommission c) => BonusMotivation(c.BonusTarget, c.BonusPct, c.ForecastMid);

        /// <summary>Anreiz durch den Bonus: höherer Bonus spornt mehr an, ein unerreichbares Ziel kaum.</summary>
        public static double BonusMotivation(int target, double pct, double forecastMid)
        {
            if (target <= 0 || pct <= 0) return 0;
            double reach = forecastMid > 0 ? G.Clamp(1 - (target - forecastMid - 5) / 20.0, 0.2, 1) : 1;
            return Math.Min(6, 1.5 + pct * 25) * reach;
        }

        /// <summary>Wie das Studio auf eine Mindestwertung reagiert: Risikoaufschlag oder Ablehnung.</summary>
        public static string MinRatingTerms(int minRating, double forecastMid, out double premium)
        {
            premium = 0;
            if (minRating <= 0) return null;
            if (minRating > forecastMid + 12) return Loc.T($"Das Studio lehnt eine Mindestwertung von {minRating} % ab – die Prognose liegt bei etwa {forecastMid:0} %.", $"The studio refuses a minimum rating of {minRating}% – the forecast is about {forecastMid:0}%.");
            premium = G.Clamp((minRating - (forecastMid - 6)) * 0.02, 0, 0.3);
            return null;
        }

        public static double Sigma(IpCommission c) => (c.Model == 1 ? 15 : 13) * (1 - c.Spec.Progress * 0.7);

        // ===================================================================== Vertrag
        public static string Validate(publisherScript p, Order o, int model, Offer q)
        {
            if (!Outsource.On) return Loc.T("Auslagerung ist deaktiviert.", "Outsourcing is disabled.");
            var b = G.Game(o.BaseGameId);
            if (!b || b.ownerID != G.PlayerId) return Loc.T("Bitte eine eigene IP wählen.", "Please choose an own IP.");
            if (!p || G.IsClosed(p) || !Studios(o.PortPlatform == 1).Contains(p)) return Loc.T("Dieses Studio steht nicht zur Verfügung.", "This studio isn't available.");
            if (q.Refuses) return q.Why;
            if (o.Weeks < 4) return Loc.T("Mindestens 4 Wochen.", "At least 4 weeks.");
            if (model == 0 && !G.CanSpend(o.Budget * 0.25)) return Loc.T($"Die erste Rate ({G.MoneyShort(o.Budget * 0.25)}) ist nicht gedeckt.", $"The first instalment ({G.MoneyShort(o.Budget * 0.25)}) isn't covered.");
            return null;
        }

        public static string Start(publisherScript p, Order spec, int model, int bonusTarget = 0, double bonusPct = 0, int bonusDouble = 0, int minRating = 0)
        {
            var q = Quote(p, spec, model);
            var o = spec;
            if (model == 1) { o.Budget = q.OwnBudget; o.Weeks = q.OwnWeeks; }
            double premium = 0;
            if (minRating > 0)
            {
                double mid0 = Score(p, o, o.Budget, o.Weeks, q, null);
                string refuse = MinRatingTerms(minRating, mid0, out premium);
                if (refuse != null) return refuse;
                if (model == 0) o.Budget *= 1 + premium;
            }
            string err = Validate(p, spec, model, q);
            if (err != null) return err;
            o.Id = -1; o.PubId = p.myID; o.Status = 1; o.StartWeek = G.Now; o.WeeksDone = 0;
            o.QualitySeed = G.Gauss() * 6.5;
            gameScript g;
            try { g = Subsidiaries.BuildGame(o, p, false, G.PlayerId); }
            catch (Exception e) { Plugin.Err("Commission.BuildGame", e); return Loc.T("Das Spiel konnte nicht angelegt werden.", "The game could not be created."); }
            var c = new IpCommission
            {
                Id = O.NextCommissionId++, DevId = p.myID, DevName = p.GetName(), Spec = o, Model = model,
                Royalty = q.Royalty, Upfront = q.Upfront, StartWeek = G.Now, GameId = g.myID, Stars = q.Stars,
            };
            c.MinRating = G.Clamp(minRating, 0, 99);
            if (model == 0 && bonusTarget > 0 && bonusPct > 0 && ReviewBonus.On)
            {
                c.BonusTarget = bonusTarget; c.BonusPct = bonusPct;
                ReviewBonus.Add(g.myID, p.myID, p.GetName(), 1, bonusTarget, o.TotalBudget * bonusPct, bonusDouble > bonusTarget ? Math.Min(99, bonusDouble) : 0, "ip");
            }
            if (model == 0)
            {
                PayAdvance(c, g, o.Budget * 0.25);
            }
            else if (q.Upfront > 0)
            {
                G.Earn(q.Upfront, Book.IpIncome, "ip.upfront");
                c.RoyaltyPaid += q.Upfront;
            }
            O.Commissions.Add(c);
            UpdateForecast(c);
            Plugin.Log.LogInfo($"[Auslagerung] IP-Auftrag {Title(c)} bei {c.DevName} ({q.Stars:0} Sterne, Modell {model}): Budget {o.TotalBudget:N0}, {o.TotalWeeks} Wo., Forderung {q.AskBudget:N0}/{q.AskWeeks} Wo., Tantiemen {c.Royalty:P0}, Einmalzahlung {c.Upfront:N0}, Prognose {c.ForecastLo:0}-{c.ForecastHi:0}");
            var b = G.Game(o.BaseGameId);
            News.Add(model == 0
                ? Loc.T($"{c.DevName} entwickelt „{Title(c)}“ in deinem Auftrag ({G.Weeks(o.TotalWeeks)}, Budget {G.MoneyShort(o.TotalBudget)}, Tantiemen {G.Pct(c.Royalty, 0)} nach Recoup).",
                        $"{c.DevName} develops \"{Title(c)}\" on your behalf ({G.Weeks(o.TotalWeeks)}, budget {G.MoneyShort(o.TotalBudget)}, {G.Pct(c.Royalty, 0)} royalties after recoup).")
                : Loc.T($"{c.DevName} lizenziert {(b ? b.GetNameSimple() : "deine IP")} für „{Title(c)}“: {G.MoneyShort(c.Upfront)} sofort, {G.Pct(c.Royalty, 0)} vom Umsatz.",
                        $"{c.DevName} licenses {(b ? b.GetNameSimple() : "your IP")} for \"{Title(c)}\": {G.MoneyShort(c.Upfront)} upfront, {G.Pct(c.Royalty, 0)} of revenue."), News.Own, p.myID, true);
            return null;
        }

        public static string Title(IpCommission c)
        {
            var g = G.Game(c.GameId); if (g) return g.GetNameSimple();
            return Subsidiaries.OrderTitle(c.Spec);
        }

        static void PayAdvance(IpCommission c, gameScript g, double amount)
        {
            if (amount <= 0) return;
            G.Pay(amount, Book.OutsourceDev, "ip.advance");
            c.Paid += amount;
            Outsource.Spend("ip", amount);
            if (g) g.costs_entwicklung = (long)Math.Round(c.Paid);
        }

        public static void UpdateForecast(IpCommission c)
        {
            var p = G.Pub(c.DevId); var g = G.Game(c.GameId);
            if (!p) return;
            var q = Quote(p, c.Spec, c.Model); q.Stars = c.Stars;
            double score = Score(p, c.Spec, c.Spec.TotalBudget, c.Spec.TotalWeeks, q, null) + c.Spec.EventBonus;
            double mid = score;
            var b = G.Game(c.Spec.BaseGameId);
            if (g && c.Status == 0 && c.Spec.Kind != 5) { try { mid = Subsidiaries.ProbeReview(c.Spec, g, score + c.Spec.QualitySeed * c.Spec.Progress); } catch { } }
            double s = Sigma(c);
            c.ForecastMid = mid; c.ForecastLo = G.Clamp(mid - s, 1, 100); c.ForecastHi = G.Clamp(mid + s, 1, 100);
        }

        // ===================================================================== Wochenablauf
        public static void Weekly()
        {
            foreach (var c in O.Commissions.Where(x => x.Status == 0).ToList())
            {
                var p = G.Pub(c.DevId); var g = G.Game(c.GameId);
                var o = c.Spec;
                if (!g) { Cancel(c, Loc.T("Spielobjekt fehlt", "game object missing"), false); continue; }
                if (c.InHouse)
                {
                    // Eigenes Studio stellt fertig: Kosten wie das eigene Team, keine Raten
                    if (!G.CanSpend(c.InHouseWeekly)) { if (G.Now % 4 == 0) News.Add(Loc.T($"Kein Geld für die Fertigstellung von „{Title(c)}“ – die Arbeit ruht.", $"No money to finish \"{Title(c)}\" – work paused."), News.Own, G.PlayerId, true); continue; }
                    G.Pay(c.InHouseWeekly, Book.OutsourceDev, "ip.inhouse");
                    c.Paid += c.InHouseWeekly; Outsource.Spend("ip", c.InHouseWeekly);
                    o.WeeksDone++;
                    g.costs_entwicklung = (long)Math.Round(c.Paid);
                    if (o.WeeksDone >= o.TotalWeeks) Complete(c, p, g);
                    continue;
                }
                if (!p || G.IsClosed(p) || Bankrupt(p))
                {
                    if (!S.Decisions.Any(d => d.Type == "ip_insolvent" && d.A == c.Id))
                    {
                        var d = Decisions.Push("ip_insolvent", Loc.T($"Studio insolvent: {c.DevName}", $"Studio bankrupt: {c.DevName}"),
                            Loc.T($"{c.DevName} ist zahlungsunfähig. Die Arbeit an „{Title(c)}“ steht still ({G.Pct(o.Progress, 0)} fertig).\n\nEin anderes Studio kann übernehmen, muss sich aber einarbeiten: Etwa 40 % des Fortschritts gehen verloren{(c.Model == 0 ? ", das Budget steigt um 20 %" : "")}.",
                                  $"{c.DevName} is insolvent. Work on \"{Title(c)}\" has stopped ({G.Pct(o.Progress, 0)} done).\n\nAnother studio can take over but must get up to speed: about 40% of the progress is lost{(c.Model == 0 ? ", the budget rises by 20%" : "")}."),
                            Loc.T("An ein anderes Studio übergeben", "Hand over to another studio"),
                            Loc.T("Projekt einstellen", "Shelve the project"));
                        d.A = c.Id; d.ExpireWeek = G.Now + 4;
                    }
                    continue;
                }
                // Rate fällig?
                double due = DueNow(c);
                if (due > 0)
                {
                    if (!G.CanSpend(due))
                    {
                        if (G.Now % 4 == 0) News.Add(Loc.T($"{c.DevName}: Rate für „{Title(c)}“ ({G.MoneyShort(due)}) offen – die Arbeit ruht.", $"{c.DevName}: instalment for \"{Title(c)}\" ({G.MoneyShort(due)}) outstanding – work paused."), News.Own, c.DevId, true);
                        continue;
                    }
                    PayAdvance(c, g, due);
                }
                o.WeeksDone++;
                g.costs_entwicklung = c.Model == 0 ? (long)Math.Round(c.Paid) : (long)Math.Round(o.TotalBudget * o.Progress);
                float prog = o.Progress;
                if (c.Milestone == 0 && prog >= 0.33) { c.Milestone = 1; Milestone(c, Loc.T("Vertical Slice", "Vertical slice")); }
                else if (c.Milestone == 1 && prog >= 0.66) { c.Milestone = 2; Milestone(c, "Alpha"); }
                else if (prog > 0.15 && prog < 0.85 && c.EventsSeen.Count == 0 && G.Chance(0.03)) RandomEvent(c, p);
                if (o.WeeksDone % 4 == 0) UpdateForecast(c);
                if (o.WeeksDone >= o.TotalWeeks) Complete(c, p, g);
            }
            // Begonnene, aber nicht abgeschlossene Veröffentlichung (z. B. Spiel ohne Speichern beendet)
            foreach (var c in O.Commissions.Where(x => x.Status == 2 && x.Model == 0 && x.ReleaseWeek >= 0 && G.Now - x.ReleaseWeek >= 2))
            {
                var g = G.Game(c.GameId);
                if (g && g.inDevelopment && !g.isOnMarket) { c.Status = 1; c.ReleaseWeek = -1; }
            }
        }

        /// <summary>Raten im Publisher-Modell: 25 % bei Vertrag, Vertical Slice, Alpha und Gold.</summary>
        static double DueNow(IpCommission c)
        {
            if (c.Model != 0) return 0;
            var o = c.Spec;
            double target = o.TotalBudget * (c.Milestone >= 2 ? 0.75 : c.Milestone >= 1 ? 0.5 : 0.25);
            if (o.WeeksDone >= o.TotalWeeks) target = o.TotalBudget;
            return Math.Max(0, target - c.Paid);
        }

        static void Milestone(IpCommission c, string name)
        {
            UpdateForecast(c);
            var o = c.Spec;
            if (c.Model == 1)
            {
                News.Add(Loc.T($"„{Title(c)}“ ({c.DevName}) erreicht {name}. Prognose {c.ForecastLo:0}–{c.ForecastHi:0} %.", $"\"{Title(c)}\" ({c.DevName}) reaches {name}. Forecast {c.ForecastLo:0}–{c.ForecastHi:0}%."), News.Own, c.DevId);
                return;
            }
            int w = Math.Max(4, o.TotalWeeks / 6);
            string warn = c.MinRating > 0 && c.ForecastMid < c.MinRating
                ? Loc.T($"\n\n<color=#A01010>Achtung: Die Prognose liegt unter der vereinbarten Mindestwertung von {c.MinRating} %.</color>", $"\n\n<color=#A01010>Warning: the forecast is below the agreed minimum rating of {c.MinRating}%.</color>") : "";
            var d = Decisions.Push("ip_milestone", Loc.T($"Meilenstein „{name}“: {Title(c)}", $"Milestone \"{name}\": {Title(c)}"),
                Loc.T($"{c.DevName} hat den Meilenstein „{name}“ erreicht. Die nächste Rate ({G.MoneyShort(o.TotalBudget * 0.25)}) wird fällig.\n\nPrognose: <b>{c.ForecastLo:0} – {c.ForecastHi:0} %</b> (wahrscheinlich {c.ForecastMid:0} %)\nGezahlt: {G.MoneyShort(c.Paid)} von {G.MoneyShort(o.TotalBudget)}\nRestzeit: {G.Weeks(o.TotalWeeks - o.WeeksDone)}" + warn,
                      $"{c.DevName} reached the \"{name}\" milestone. The next instalment ({G.MoneyShort(o.TotalBudget * 0.25)}) is due.\n\nForecast: <b>{c.ForecastLo:0} – {c.ForecastHi:0}%</b> (likely {c.ForecastMid:0}%)\nPaid: {G.MoneyShort(c.Paid)} of {G.MoneyShort(o.TotalBudget)}\nTime left: {G.Weeks(o.TotalWeeks - o.WeeksDone)}" + warn),
                Loc.T("Weiter wie geplant", "Continue as planned"),
                Loc.T($"Politur: +{w} Wochen (+{G.MoneyShort(o.TotalBudget * 0.12)})", $"Polish: +{w} weeks (+{G.MoneyShort(o.TotalBudget * 0.12)})"),
                Loc.T($"Budget +25 % (+{G.MoneyShort(o.TotalBudget * 0.25)})", $"Budget +25% (+{G.MoneyShort(o.TotalBudget * 0.25)})"),
                Loc.T($"Projekt abbrechen (Ausfallhonorar {G.MoneyShort(KillFee(c))})", $"Cancel project (kill fee {G.MoneyShort(KillFee(c))})"));
            d.A = c.Id;
        }

        static void OnMilestone(Decision d, int opt)
        {
            var c = O.Commissions.FirstOrDefault(x => x.Id == d.A); if (c == null || c.Status != 0) return;
            var o = c.Spec;
            switch (opt)
            {
                case 1: int w = Math.Max(4, o.TotalWeeks / 6); o.ExtraWeeks += w; o.ExtraBudget += o.TotalBudget * 0.12; o.EventBonus += 2.5; c.Log.Add(Loc.T($"Politur +{w} Wochen", $"Polish +{w} weeks")); break;
                case 2: o.ExtraBudget += o.TotalBudget * 0.25; c.Log.Add(Loc.T("Budget +25 %", "Budget +25%")); break;
                case 3: Cancel(c, Loc.T("vom Spieler abgebrochen", "cancelled by player"), true); return;
            }
            UpdateForecast(c);
        }

        public static double KillFee(IpCommission c)
        {
            if (c.Model == 1) return c.Upfront * 0.5;
            return Math.Max(0, c.Spec.TotalBudget - c.Paid) * 0.1;
        }

        static void RandomEvent(IpCommission c, publisherScript p)
        {
            var o = c.Spec;
            int e = c.Model == 0 ? UnityEngine.Random.Range(0, 3) : 2;
            c.EventsSeen.Add(e);
            Decision d = null;
            switch (e)
            {
                case 0:
                    d = Decisions.Push("ip_event", Loc.T($"{c.DevName} will nachverhandeln", $"{c.DevName} wants to renegotiate"),
                        Loc.T($"Das Studio meldet, dass „{Title(c)}“ mit dem vereinbarten Budget nicht in der geplanten Qualität fertig wird.", $"The studio reports that \"{Title(c)}\" can't be finished at the planned quality with the agreed budget."),
                        Loc.T($"Nachschießen (+{G.MoneyShort(o.TotalBudget * 0.15)})", $"Top up (+{G.MoneyShort(o.TotalBudget * 0.15)})"),
                        Loc.T("Ablehnen (Qualität −4)", "Refuse (quality −4)"));
                    break;
                case 1:
                    d = Decisions.Push("ip_event", Loc.T($"Verzug bei {c.DevName}", $"Delay at {c.DevName}"),
                        Loc.T($"„{Title(c)}“ wird nicht rechtzeitig fertig. Das Studio bittet um {Math.Max(4, o.TotalWeeks / 8)} zusätzliche Wochen.", $"\"{Title(c)}\" won't be ready in time. The studio asks for {Math.Max(4, o.TotalWeeks / 8)} extra weeks."),
                        Loc.T("Mehr Zeit geben", "Give more time"),
                        Loc.T("Auf dem Termin bestehen (Qualität −3, Crunch)", "Insist on the date (quality −3, crunch)"));
                    break;
                default:
                    News.Add(Loc.T($"{c.DevName} zeigt erste Szenen aus „{Title(c)}“ – die Fans der IP reagieren positiv.", $"{c.DevName} shows first footage of \"{Title(c)}\" – the IP's fans react positively."), News.Own, c.DevId);
                    var g = G.Game(c.GameId); if (g) g.hype = Mathf.Clamp(g.hype + 6, 0, 100);
                    break;
            }
            if (d != null) { d.A = c.Id; d.B = e; d.ExpireWeek = G.Now + 4; }
        }

        static void OnEvent(Decision d, int opt)
        {
            var c = O.Commissions.FirstOrDefault(x => x.Id == d.A); if (c == null || c.Status != 0) return;
            var o = c.Spec;
            if (d.B == 0) { if (opt == 0) o.ExtraBudget += o.TotalBudget * 0.15; else o.EventBonus -= 4; }
            else if (d.B == 1) { if (opt == 0) o.ExtraWeeks += Math.Max(4, o.TotalWeeks / 8); else o.EventBonus -= 3; }
            UpdateForecast(c);
        }

        static void OnInsolvent(Decision d, int opt)
        {
            var c = O.Commissions.FirstOrDefault(x => x.Id == d.A); if (c == null || c.Status != 0) return;
            if (opt != 0) { Cancel(c, Loc.T("Studio insolvent", "studio bankrupt"), false); return; }
            var mobile = c.Spec.PortPlatform == 1;
            var next = Studios(mobile).Where(p => p.myID != c.DevId).OrderByDescending(p => p.stars).FirstOrDefault();
            var g = G.Game(c.GameId);
            if (!next || !g) { Cancel(c, Loc.T("kein Studio für die Übernahme", "no studio to take over"), false); return; }
            string old = c.DevName;
            g.developerID = next.myID;
            c.DevId = next.myID; c.DevName = next.GetName(); c.Stars = next.stars;
            c.Spec.PubId = next.myID;
            c.Spec.WeeksDone = (int)(c.Spec.WeeksDone * 0.6);
            if (c.Model == 0) c.Spec.ExtraBudget += c.Spec.TotalBudget * 0.2;
            c.Milestone = c.Spec.Progress >= 0.66 ? 2 : c.Spec.Progress >= 0.33 ? 1 : 0;
            c.Log.Add(Loc.T($"Übernahme von {old} durch {c.DevName}", $"Taken over from {old} by {c.DevName}"));
            UpdateForecast(c);
            News.Add(Loc.T($"{c.DevName} übernimmt „{Title(c)}“ von {old}.", $"{c.DevName} takes over \"{Title(c)}\" from {old}."), News.Own, c.DevId, true);
        }

        // ===================================================================== Abschluss
        static void Complete(IpCommission c, publisherScript p, gameScript g)
        {
            var o = c.Spec;
            if (c.Model == 0)
            {
                // Letzte Rate (Gold) zuerst: ohne Zahlung liefert das Studio nicht aus
                double rest = Math.Max(0, o.TotalBudget - c.Paid);
                if (rest > 0) { if (G.CanSpend(rest)) PayAdvance(c, g, rest); else { o.WeeksDone = o.TotalWeeks - 1; return; } }
            }
            var b = G.Game(o.BaseGameId);
            bool again = c.FinalScore >= 0;
            if (c.InHouse)
            {
                c.FinalScore = G.Clamp(c.FinalScore + c.InHouseBonus, 3, 99);
                c.InHouseBonus = 0;
            }
            else
            {
                var q = Quote(p, o, c.Model); q.Stars = c.Stars;
                double final = Score(p, o, o.TotalBudget, o.TotalWeeks, q, null) + o.EventBonus + o.QualitySeed + BonusMotivation(c);
                if (o.Kind == 5 && b) final = Score(p, o, o.TotalBudget, o.TotalWeeks, q, null) + o.QualitySeed * 0.4 + o.EventBonus * 0.5;
                c.FinalScore = G.Clamp(final, 3, 99);
            }
            Subsidiaries.ApplyPoints(o, g, c.FinalScore);
            g.ClearReview();
            if (!again)
            {
                if (b && (o.Kind == 1 || o.Kind == 2)) g.hype = Mathf.Clamp(g.hype + 10 + b.reviewTotal * 0.3f, 0, 70);
                else g.hype = Mathf.Clamp(g.hype + 8, 0, 50);
            }
            c.DoneWeek = G.Now;
            // Mindestwertung: Testwertung wie bei der Veröffentlichung
            if (c.MinRating > 0)
            {
                int test = (int)c.FinalScore;
                try { test = Subsidiaries.ProbeReview(o, g, c.FinalScore); } catch { }
                c.TestScore = test;
                Subsidiaries.ApplyPoints(o, g, c.FinalScore);
                if (test < c.MinRating) { c.Status = 1; MinFail(c, test); return; }
                News.Add(Loc.T($"„{Title(c)}“ besteht die Mindestwertung: Testwertung {test} % (verlangt {c.MinRating} %).", $"\"{Title(c)}\" passes the minimum rating: test score {test}% (required {c.MinRating}%)."), News.Own, c.DevId);
            }
            if (c.Model == 0)
            {
                c.Status = 1;
                var d = Decisions.Push("ip_done", Loc.T($"Fertig: {Title(c)}", $"Finished: {Title(c)}"),
                    Loc.T($"{c.DevName} hat „{Title(c)}“ fertiggestellt. Du bist Publisher: Du legst Preis, Editionen und Termin fest wie bei einem eigenen Spiel.\n\nKosten bisher: {G.MoneyShort(c.Paid)}\nTantiemen für das Studio: {G.Pct(c.Royalty, 0)} vom Umsatz, sobald dein Vorschuss eingespielt ist.",
                          $"{c.DevName} has finished \"{Title(c)}\". You are the publisher: you set price, editions and date as for an own game.\n\nCost so far: {G.MoneyShort(c.Paid)}\nRoyalties for the studio: {G.Pct(c.Royalty, 0)} of revenue once your advance has been recouped."),
                    Loc.T("Jetzt veröffentlichen", "Publish now"),
                    Loc.T("Später (Auslagerung → IP-Aufträge)", "Later (Outsourcing → IP deals)"));
                d.A = c.Id;
            }
            else
            {
                try { ReleaseLicensed(c, p, g); }
                catch (Exception e) { Plugin.Err("ReleaseLicensed", e); }
            }
        }

        static void OnDone(Decision d, int opt)
        {
            var c = O.Commissions.FirstOrDefault(x => x.Id == d.A); if (c == null || c.Status != 1) return;
            if (opt == 0)
            {
                string err = Publish(c);
                if (err != null) News.Add(err, News.Own, -1, true);
            }
        }

        // ===================================================================== Mindestwertung verfehlt
        static double ExtendCost(IpCommission c) => c.Spec.TotalBudget * 0.2 * (1 + 0.25 * c.Extensions);
        static int ExtendWeeks(IpCommission c) => Math.Max(6, c.Spec.TotalWeeks / 5);
        static double ExtendGain(IpCommission c) => Math.Max(1, 4.5 - c.Extensions * 1.2);
        static double RestartCost(IpCommission c) => c.Spec.Budget * 0.5;
        static int RestartWeeks(IpCommission c) => Math.Max(12, (int)(c.Spec.Weeks * 0.6));
        static double HandoverCost(IpCommission c) => c.Spec.TotalBudget * 0.35;
        static int HandoverWeeks(IpCommission c) => Math.Max(10, (int)(c.Spec.TotalWeeks * 0.35));
        static int InHouseWeeks(IpCommission c) => Math.Max(6, (int)(c.Spec.TotalWeeks * 0.3));
        static double InHouseWeeklyCost(IpCommission c) => c.Spec.TotalBudget / Math.Max(1, c.Spec.TotalWeeks) * 0.8;
        static double InHouseSeverance(IpCommission c) => c.Model == 0 ? c.Spec.TotalBudget * 0.05 : 0;

        /// <summary>Qualitätsgewinn, wenn dein Studio übernimmt: orientiert sich an den Wertungen deiner letzten Spiele.</summary>
        static double InHouseGain()
        {
            var mine = G.AllGames.Where(x => x.developerID == G.PlayerId && !x.inDevelopment && x.reviewTotal > 0).OrderByDescending(x => x.date_year * 12 + x.date_month).Take(5).ToList();
            double avg = mine.Count > 0 ? mine.Average(x => x.reviewTotal) : 60;
            return G.Clamp((avg - 55) / 4.0, 2, 9);
        }

        static publisherScript HandoverCandidate(IpCommission c) =>
            Studios(c.Spec.PortPlatform == 1).Where(p => p.myID != c.DevId && p.stars > c.Stars - 5).OrderByDescending(p => p.stars).FirstOrDefault();

        static void MinFail(IpCommission c, int test)
        {
            var o = c.Spec;
            string head = Loc.T($"{c.DevName} hat „{Title(c)}“ fertiggestellt, aber die <b>Testwertung liegt bei {test} %</b> – vereinbart sind mindestens <b>{c.MinRating} %</b>.\n\nGezahlt bisher: {G.MoneyShort(c.Paid)}",
                                $"{c.DevName} has finished \"{Title(c)}\", but the <b>test score is {test}%</b> – the contract requires at least <b>{c.MinRating}%</b>.\n\nPaid so far: {G.MoneyShort(c.Paid)}");
            Decision d;
            if (c.Model == 0)
            {
                var next = HandoverCandidate(c);
                d = Decisions.Push("ip_minfail", Loc.T($"Mindestwertung verfehlt: {Title(c)}", $"Minimum rating missed: {Title(c)}"), head,
                    Loc.T($"Verlängern: +{ExtendWeeks(c)} Wochen, +{G.MoneyShort(ExtendCost(c))} (etwa +{ExtendGain(c):0.#} Punkte)", $"Extend: +{ExtendWeeks(c)} weeks, +{G.MoneyShort(ExtendCost(c))} (about +{ExtendGain(c):0.#} points)"),
                    Loc.T($"Mit {c.DevName} neu ansetzen: +{RestartWeeks(c)} Wochen, +{G.MoneyShort(RestartCost(c))}", $"Restart with {c.DevName}: +{RestartWeeks(c)} weeks, +{G.MoneyShort(RestartCost(c))}"),
                    next ? Loc.T($"An {next.GetName()} ({next.stars:0}★) übergeben: +{HandoverWeeks(c)} Wochen, +{G.MoneyShort(HandoverCost(c))}", $"Hand over to {next.GetName()} ({next.stars:0}★): +{HandoverWeeks(c)} weeks, +{G.MoneyShort(HandoverCost(c))}")
                         : Loc.T("An ein anderes Studio übergeben (gerade keins frei)", "Hand over to another studio (none free right now)"),
                    Loc.T($"Selbst übernehmen: {InHouseWeeks(c)} Wochen, etwa {G.MoneyShort(InHouseWeeks(c) * InHouseWeeklyCost(c) + InHouseSeverance(c))} (etwa +{InHouseGain():0.#} Punkte)", $"Take over yourself: {InHouseWeeks(c)} weeks, about {G.MoneyShort(InHouseWeeks(c) * InHouseWeeklyCost(c) + InHouseSeverance(c))} (about +{InHouseGain():0.#} points)"),
                    Loc.T("Projekt einstellen (Gezahltes ist verloren)", "Shelve the project (money paid is lost)"),
                    Loc.T("Trotzdem veröffentlichen", "Publish anyway"));
                d.B = next ? next.myID : -1;
            }
            else
            {
                d = Decisions.Push("ip_minfail", Loc.T($"Freigabe verweigern? {Title(c)}", $"Refuse approval? {Title(c)}"), head + Loc.T("\n\nIm Lizenzmodell finanziert das Studio. Du kannst Nachbesserung verlangen, die Freigabe verweigern (der Vertrag endet, die Einmalzahlung behältst du) oder freigeben.", "\n\nIn the licence model the studio pays. You can demand rework, refuse approval (the contract ends, you keep the upfront fee) or approve."),
                    Loc.T($"Nachbessern lassen: +{ExtendWeeks(c)} Wochen auf Kosten des Studios", $"Demand rework: +{ExtendWeeks(c)} weeks at the studio's expense"),
                    Loc.T("Freigabe verweigern", "Refuse approval"),
                    Loc.T("Trotzdem freigeben", "Approve anyway"));
            }
            d.A = c.Id;
        }

        static void OnMinFail(Decision d, int opt)
        {
            var c = O.Commissions.FirstOrDefault(x => x.Id == d.A); if (c == null || c.Status != 1) return;
            var o = c.Spec;
            var g = G.Game(c.GameId);
            if (!g) { Cancel(c, Loc.T("Spielobjekt fehlt", "game object missing"), false); return; }
            if (c.Model == 1)
            {
                if (opt == 0 && c.Extensions < 2) { c.Extensions++; o.ExtraWeeks += ExtendWeeks(c); o.EventBonus += ExtendGain(c); Resume(c, Loc.T("Nachbesserung", "rework")); }
                else if (opt == 0 || opt == 2) { c.MinWaived = true; var p = G.Pub(c.DevId); if (p) { try { ReleaseLicensed(c, p, g); } catch (Exception e) { Plugin.Err("ReleaseLicensed", e); } } }
                else { Cancel(c, Loc.T("Freigabe verweigert", "approval refused"), false); }
                return;
            }
            switch (opt)
            {
                case 0:
                    c.Extensions++;
                    o.ExtraWeeks += ExtendWeeks(c); o.ExtraBudget += ExtendCost(c); o.EventBonus += ExtendGain(c);
                    Resume(c, Loc.T("Verlängerung", "extension"));
                    break;
                case 1:
                    c.Restarts++;
                    o.ExtraWeeks += RestartWeeks(c); o.ExtraBudget += RestartCost(c);
                    o.QualitySeed = G.Gauss() * 6.5 + 2; o.EventBonus = Math.Max(0, o.EventBonus) + 2;
                    Resume(c, Loc.T("Neuansatz", "restart"));
                    break;
                case 2:
                    var next = G.Pub(d.B);
                    if (!next || G.IsClosed(next) || !Studios(o.PortPlatform == 1).Contains(next)) { News.Add(Loc.T("Gerade ist kein passendes Studio frei – entscheide neu.", "No suitable studio is free right now – decide again."), News.Own, G.PlayerId, true); MinFail(c, c.TestScore); return; }
                    string old = c.DevName;
                    g.developerID = next.myID;
                    c.DevId = next.myID; c.DevName = next.GetName(); c.Stars = next.stars; o.PubId = next.myID;
                    c.Handovers++;
                    o.ExtraWeeks += HandoverWeeks(c); o.ExtraBudget += HandoverCost(c); o.EventBonus += 1.5;
                    o.QualitySeed = o.QualitySeed * 0.5 + G.Gauss() * 4;
                    Resume(c, Loc.T($"Übergabe von {old} an {c.DevName}", $"handover from {old} to {c.DevName}"));
                    break;
                case 3:
                    double sev = InHouseSeverance(c);
                    if (sev > 0) { G.Pay(sev, Book.PartnerShare, "ip.break"); Outsource.Spend("ip", sev); c.Paid += sev; }
                    c.InHouse = true; c.Royalty = 0;
                    c.InHouseWeekly = InHouseWeeklyCost(c); c.InHouseBonus = InHouseGain();
                    o.ExtraWeeks += InHouseWeeks(c);
                    g.developerID = G.PlayerId;
                    Resume(c, Loc.T("vom eigenen Studio übernommen", "taken over by your studio"));
                    break;
                case 4:
                    Cancel(c, Loc.T("Mindestwertung verfehlt, eingestellt", "minimum rating missed, shelved"), false);
                    break;
                default:
                    c.MinWaived = true;
                    var dd = Decisions.Push("ip_done", Loc.T($"Fertig: {Title(c)}", $"Finished: {Title(c)}"),
                        Loc.T($"„{Title(c)}“ geht mit einer Testwertung von {c.TestScore} % in den Verkauf.", $"\"{Title(c)}\" goes on sale with a test score of {c.TestScore}%."),
                        Loc.T("Jetzt veröffentlichen", "Publish now"), Loc.T("Später (Auslagerung → IP-Aufträge)", "Later (Outsourcing → IP deals)"));
                    dd.A = c.Id;
                    break;
            }
        }

        public static bool MinPending(IpCommission c) => c.MinRating > 0 && c.TestScore >= 0 && c.TestScore < c.MinRating && !c.MinWaived && c.Status == 1;

        static void Resume(IpCommission c, string what)
        {
            c.Status = 0; c.TestScore = -1; c.Milestone = Math.Max(c.Milestone, 2);
            c.Log.Add(what);
            UpdateForecast(c);
            News.Add(Loc.T($"„{Title(c)}“: {what} – neuer Termin in {G.Weeks(c.Spec.TotalWeeks - c.Spec.WeeksDone)}.", $"\"{Title(c)}\": {what} – new date in {G.Weeks(c.Spec.TotalWeeks - c.Spec.WeeksDone)}."), News.Own, c.DevId, true);
        }

        /// <summary>Öffnet den Verpackungs- und Release-Dialog des Spiels (wie bei Tochterfirmen-Spielen).</summary>
        public static string Publish(IpCommission c)
        {
            if (c == null || c.Status != 1 || c.Model != 0) return Loc.T("Nichts zu veröffentlichen.", "Nothing to publish.");
            var g = G.Game(c.GameId);
            if (!g || !g.inDevelopment) return Loc.T("Das Spiel ist nicht mehr vorhanden.", "The game no longer exists.");
            if (DueNow(c) > 0) return Loc.T("Die letzte Rate ist noch offen.", "The final instalment is still outstanding.");
            if (MinPending(c))
            {
                if (!S.Decisions.Any(x => x.Type == "ip_minfail" && x.A == c.Id)) MinFail(c, c.TestScore);
                return Loc.T("Erst entscheiden: Die Mindestwertung ist verfehlt.", "Decide first: the minimum rating was missed.");
            }
            try
            {
                UI.Windows.CloseAll();
                g.pubOffer = true; g.pubAngebot = false;
                g.pubAngebot_Retail = true; g.pubAngebot_Digital = true;
                g.pubAngebot_Garantiesumme = (int)Math.Min(int.MaxValue, Math.Round(c.Paid));
                g.pubAngebot_VerhandlungProzent = 100f;
                g.pubAngebot_Gewinnbeteiligung = 0f;   // Tantiemen zahlt der Mod nach Recoup
                g.costs_marketing = 0; g.costs_mitarbeiter = 0; g.costs_server = 0;
                if (g.date_start_year <= 0) { g.date_start_year = Math.Max(1976, c.StartWeek / 48); g.date_start_month = Math.Max(1, (c.StartWeek % 48) / 4 + 1); }
                if (g.reviewTotal <= 0) { g.CalcReview(false); G.M.reviewText_.GetReviewText(g); }
                else { g.date_year = G.Year; g.date_month = G.Month; G.M.reviewText_.GetReviewText(g); }
                var menu = G.Gui.uiObjects[218];
                G.Gui.OpenMenu(false);
                G.Gui.ActivateMenu(menu);
                menu.GetComponent<Menu_Packung>().Init(g, null, true, true);
                c.Status = 2; c.ReleaseWeek = G.Now; c.LastUmsatz = g.umsatzTotal;
                return null;
            }
            catch (Exception e)
            {
                Plugin.Err("Commission.Publish", e);
                return Loc.T("Der Veröffentlichungsdialog konnte nicht geöffnet werden.", "The release dialog could not be opened.");
            }
        }

        /// <summary>Lizenzmodell: Das Studio (oder ein NPC-Publisher) bringt das Spiel heraus; die IP bleibt bei dir.</summary>
        static void ReleaseLicensed(IpCommission c, publisherScript p, gameScript g)
        {
            g.publisherID = -1;
            if (p.publisher) { g.publisherID = p.myID; g.pS_ = p; }
            else { try { g.FindPublisherForGame(); } catch { } }
            if (g.publisherID < 0 || g.publisherID == G.PlayerId) { g.publisherID = p.myID; g.pS_ = p; }
            try { g.SetVerkaufspreisNPC(); } catch { }
            if (g.reviewTotal <= 0) { g.CalcReview(false); G.M.reviewText_.GetReviewText(g); }
            else { g.date_year = G.Year; g.date_month = G.Month; G.M.reviewText_.GetReviewText(g); }
            try { p.RemoveUnreleasedKonsolen(g); } catch { }
            p.SetGameOnMarket(g);
            c.Status = 2; c.ReleaseWeek = G.Now; c.LastUmsatz = g.umsatzTotal;
            c.Review = g.reviewTotal;
            News.Add(Loc.T($"„{g.GetNameSimple()}“ ({c.DevName}, Lizenz deiner IP) ist erschienen: {g.reviewTotal} %.", $"\"{g.GetNameSimple()}\" ({c.DevName}, licence of your IP) released: {g.reviewTotal}%."), News.Own, c.DevId, true);
        }

        public static void Cancel(IpCommission c, string reason, bool byPlayer)
        {
            if (c.Status > 1) return;
            var g = G.Game(c.GameId);
            var b = G.Game(c.Spec.BaseGameId);
            if (byPlayer)
            {
                double fee = KillFee(c);
                if (fee > 0) { G.Pay(fee, Book.PartnerShare, "ip.break"); Outsource.Spend("ip", fee); }
            }
            if (g && g.inDevelopment)
            {
                try { g.gameObject.tag = "GameRemoved"; UnityEngine.Object.Destroy(g.gameObject); G.Games.FindGames(); } catch { }
            }
            if (b)
            {
                if (c.Spec.Kind == 1) b.nachfolger_created = false;
                if (c.Spec.Kind == 3) b.remaster_created = false;
                if (c.Spec.Kind == 5 && c.Spec.PortPlatform == 1 && b.portExist != null && b.portExist.Length > 1) b.portExist[1] = false;
            }
            c.Status = 3; c.DoneWeek = G.Now;
            c.Log.Add(reason);
            G.InvalidateCaches();
            News.Add(Loc.T($"IP-Auftrag „{Title(c)}“ bei {c.DevName} beendet ({reason}). Gezahlt: {G.MoneyShort(c.Paid)}.", $"IP deal \"{Title(c)}\" with {c.DevName} ended ({reason}). Paid: {G.MoneyShort(c.Paid)}."), News.Own, c.DevId, true);
        }

        // ===================================================================== Tantiemen
        public static void Monthly()
        {
            foreach (var c in O.Commissions.Where(x => x.Status == 2))
            {
                var g = G.Game(c.GameId);
                if (!g || g.inDevelopment) continue;
                if (c.Review < 0 && g.reviewTotal > 0) c.Review = g.reviewTotal;
                long u = g.umsatzTotal;
                double delta = Math.Max(0, u - c.LastUmsatz);
                c.LastUmsatz = u;
                // Tantiemen vom Erlös nach Store- und Plattformgebühren (du veröffentlichst)
                if (c.Model == 0) delta = Math.Max(0, delta - Stores.TakeUnclaimed(g.myID));
                if (delta <= 0) continue;
                c.RevenueTotal += delta;
                if (c.Model == 0)
                {
                    double account = c.Royalty * c.RevenueTotal - c.Paid;     // Tantiemen werden mit dem Vorschuss verrechnet
                    double pay = Math.Max(0, account) - c.RoyaltyPaid;
                    if (pay > 0)
                    {
                        G.Pay(pay, Book.PartnerShare, "ip.royalty");
                        c.RoyaltyPaid += pay;
                        Outsource.Spend("ip", pay);
                    }
                }
                else
                {
                    double mine = c.Royalty * delta;
                    G.Earn(mine, Book.IpIncome, "ip.license");
                    c.RoyaltyPaid += mine;
                }
            }
            foreach (var c in O.Commissions.Where(x => x.Status == 0)) UpdateForecast(c);
        }

        /// <summary>Recoup-Stand im Publisher-Modell (0–1).</summary>
        public static double Recoup(IpCommission c) => c.Paid <= 0 ? 1 : G.Clamp(c.Royalty * c.RevenueTotal / c.Paid, 0, 1);
    }
}
