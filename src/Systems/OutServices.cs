using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Auslagerung II (seit 1.5): Support-Callcenter arbeiten die Anrufwarteschlange ab, Marketing-Agenturen fahren
    /// Kampagnen (gleiche Kampagnentypen, Preise und Hype-Grenzen wie die eigene Marketingabteilung), Merchandising-Partner
    /// übernehmen die Fanshop-Bestellungen deiner IPs – als Logistiker (du behältst die Marge) oder als Lizenznehmer
    /// (größere Reichweite, du bekommst nur Lizenzgebühren).
    /// </summary>
    public static class OutServices
    {
        static OutState O => Outsource.O;
        static bool On => Outsource.On;
        public const int KSupport = Outsource.KSupport, KMarketing = Outsource.KMarketing, KMerch = Outsource.KMerch;

        public static IEnumerable<ServiceContract> Active(int kind = -1) => On ? O.Services.Where(s => s.Active && (kind < 0 || s.Kind == kind)) : Enumerable.Empty<ServiceContract>();

        /// <summary>Ältere Spielstände: Dienstleister der neuen Bereiche sofort anlegen, nicht erst zum Jahreswechsel.</summary>
        public static void EnsureVendors()
        {
            if (!On) return;
            for (int k = KSupport; k <= KMerch; k++)
            {
                if (!Outsource.KindAvailable(k, out _)) continue;
                if (O.Vendors.Any(v => v.Kind == k && !v.Closed)) continue;
                int n = Outsource.TargetCount(k);
                for (int i = 0; i < n; i++) O.Vendors.Add(Outsource.Create(k, G.YearF));
            }
        }

        static Outsource.VCity City(Vendor v) => Outsource.Cities[G.Clamp(v.City, 0, Outsource.Cities.Length - 1)];
        static double Wage(Vendor v) => Math.Max(0.12, Outsource.CityWage(City(v), G.YearF));

        // ===================================================================== Support
        public static readonly int[] SupportPackages = { 250, 1000, 2500, 10000, 50000 };

        /// <summary>Vollkosten einer Callcenter-Stunde in den USA (nominal).</summary>
        static double UsAgentHour(double y) => y <= 1986 ? 9 : y >= 2025 ? 28 * Math.Pow(1.025, y - 2025) : G.Lerp(9, 28, (y - 1986) / 39.0);

        /// <summary>Preis je Anruf: etwa 8–9 Minuten Gesprächszeit plus Overhead, nach Lohnniveau des Standorts.</summary>
        public static double CostPerCall(Vendor v, int model) => Wage(v) * UsAgentHour(G.YearF) * 0.14 * 1.45 * (0.8 + v.Quality / 250.0) * (model == 1 ? 1.35 : 1.0);

        public static double Efficiency(Vendor v, int model) => G.Clamp(0.62 + v.Quality * 0.0035 + (model == 1 ? 0.08 : 0), 0.5, 0.99);

        /// <summary>Wöchentliche Grundgebühr für die reservierte Kapazität (60 %); der Rest wird je erledigtem Anruf berechnet.</summary>
        public static double SupportBaseWeekly(ServiceContract s) => s.Capacity * s.Price * 0.6;

        public static string StartSupport(Vendor v, int capacity, int model)
        {
            if (!On) return Loc.T("Auslagerung ist deaktiviert.", "Outsourcing is disabled.");
            if (v == null || v.Closed || v.Kind != KSupport) return Loc.T("Kein Callcenter gewählt.", "No call centre selected.");
            if (!Outsource.HasCapacity(v)) return Loc.T("Das Callcenter ist ausgelastet.", "The call centre is fully booked.");
            double cpc = CostPerCall(v, model);
            double first = capacity * cpc * 0.6 * 4;
            if (!G.CanSpend(first)) return Loc.T("Nicht genug Geld für den ersten Monat.", "Not enough money for the first month.");
            var s = new ServiceContract
            {
                Id = O.NextServiceId++, VendorId = v.Id, Kind = KSupport, Model = model, Capacity = capacity, Price = cpc,
                Rate = Efficiency(v, model), StartWeek = G.Now, MinUntilWeek = G.Now + 12,
            };
            O.Services.Add(s);
            News.Add(Loc.T($"{v.Name} ({Outsource.CityName(v)}) übernimmt deinen Kundensupport: bis zu {G.Num(capacity)} Anrufe pro Woche.", $"{v.Name} ({Outsource.CityName(v)}) takes over your customer support: up to {G.Num(capacity)} calls per week."), News.Own, G.PlayerId);
            return null;
        }

        static void WeeklySupport(ServiceContract s, Vendor v)
        {
            if (s.Paused)
            {
                // Pausiert: Das Callcenter hält die Plätze bereit und berechnet eine Bereitschaftsgebühr.
                double standby = SupportBaseWeekly(s) * 0.5;
                G.PayGame(standby, 12, "out.support");
                Outsource.Spend("support", standby);
                s.PaidTotal += standby; s.LastWeekCost = standby; s.LastWeekRevenue = 0;
                return;
            }
            // Preis folgt jährlich Lohnniveau und Qualität
            s.Price = CostPerCall(v, s.Model);
            s.Rate = Efficiency(v, s.Model);
            long calls = 0; try { calls = Math.Max(0, G.M.anrufe); } catch { }
            long handled = Math.Min(calls, (long)Math.Floor(s.Capacity * s.Rate));
            if (handled > 0) { try { G.M.anrufe = (int)Math.Max(0, G.M.anrufe - handled); } catch { } }
            double cost = SupportBaseWeekly(s) + handled * s.Price * 0.4;
            G.PayGame(cost, 12, "out.support");
            Outsource.Spend("support", cost);
            s.PaidTotal += cost; s.Handled += handled; s.LastWeekCost = cost;
            s.LastWeekRevenue = 0;
            bool paid = false; try { paid = G.M.support_kostenpflichtig; } catch { }
            if (paid && handled > 0)
            {
                // Kostenpflichtige Hotline wie beim eigenen Support: 2 $ je Anruf
                G.EarnGame(handled * 2, 14, "out.support.fee");
                s.RevenueTotal += handled * 2; s.LastWeekRevenue = handled * 2;
            }
            // Qualität spüren die Fans
            if (handled > 50)
            {
                int fans = 0;
                if (v.Quality < 40) fans = -(int)Math.Round(handled * 0.02 * (40 - v.Quality) / 40.0 * G.Rand(0.5, 1.5));
                else if (v.Quality >= 80 || s.Model == 1) fans = (int)Math.Round(handled * 0.004 * G.Rand(0.5, 1.5));
                if (fans != 0) { try { G.M.AddFans(fans, -1); } catch { } }
            }
            if (G.Chance(0.004 * (1.2 - v.Reliability) * 10) && !O.EventsShown.Contains("sup" + s.Id + "_" + G.Year))
            {
                O.EventsShown.Add("sup" + s.Id + "_" + G.Year);
                int lost = (int)Math.Round(handled * 0.05);
                try { G.M.anrufe += (int)handled / 2; } catch { }
                News.Add(Loc.T($"Störung bei {v.Name}: Die Hotline war tagelang kaum erreichbar, viele Anfragen sind liegen geblieben.", $"Outage at {v.Name}: the hotline was barely reachable for days, many requests piled up."), News.Own, G.PlayerId, true);
                if (lost > 0) { try { G.M.AddFans(-lost, -1); } catch { } }
            }
        }

        // ===================================================================== Marketing
        static Menu_Marketing_GameKampagne Menu { get { try { return G.Gui.uiObjects[89].GetComponent<Menu_Marketing_GameKampagne>(); } catch { return null; } } }

        public static int CampaignCount { get { var m = Menu; return m != null && m.preise != null ? m.preise.Length : 0; } }
        public static string CampaignName(int k) { try { return G.Txt.GetText(518 + k); } catch { return "#" + k; } }
        public static bool CampaignUnlocked(int k)
        {
            try
            {
                if (k == 3) return G.M.unlock_.Get(56);
                if (k == 4) return G.M.unlock_.Get(57);
            }
            catch { }
            return true;
        }
        public static int CampaignPrice(int k) { var m = Menu; return m != null && k >= 0 && k < m.preise.Length ? m.preise[k] : 0; }
        public static int CampaignHype(int k) { var m = Menu; return m != null && k >= 0 && k < m.hypeProKampagne.Length ? m.hypeProKampagne[k] : 0; }
        public static int CampaignMax(int k) { var m = Menu; return m != null && k >= 0 && k < m.maxHype.Length ? m.maxHype[k] : 0; }
        public static int CampaignWeeks(int k) => 2 + Math.Max(0, Math.Min(5, k)) / 2;

        public static double AgencyFee(Vendor v) => G.Clamp(0.12 + (v.PriceF - 0.5) * 0.15, 0.1, 0.45) * (1 - Departments.AgencyDiscount());
        public static double HypeFactor(Vendor v) => G.Clamp(0.8 + v.Quality * 0.005, 0.8, 1.3) * (1 + Departments.CampaignBoost());
        public static int MaxBonus(Vendor v) => v.Quality >= 75 ? 5 : 0;
        public static double CampaignQuote(Vendor v, int k) => CampaignPrice(k) * (1 + AgencyFee(v));

        public static IEnumerable<gameScript> MarketingTargets()
        {
            foreach (var g in G.AllGames)
            {
                bool mine = false; try { mine = g.IsMyGame(); } catch { }
                if (!mine || g.schublade || g.pubAngebot || g.auftragsspiel) continue;
                if (!g.inDevelopment && !g.isOnMarket) continue;
                yield return g;
            }
        }

        public static string StartMarketing(Vendor v, gameScript g, int k, bool retainer)
        {
            if (!On) return Loc.T("Auslagerung ist deaktiviert.", "Outsourcing is disabled.");
            if (v == null || v.Closed || v.Kind != KMarketing) return Loc.T("Keine Agentur gewählt.", "No agency selected.");
            if (!g) return Loc.T("Kein Spiel gewählt.", "No game selected.");
            if (k < 0 || k >= CampaignCount || !CampaignUnlocked(k)) return Loc.T("Diese Kampagne ist noch nicht verfügbar.", "This campaign isn't available yet.");
            if (!Outsource.HasCapacity(v)) return Loc.T("Die Agentur ist ausgelastet.", "The agency is fully booked.");
            if (Active(KMarketing).Any(x => x.GameId == g.myID)) return Loc.T("Für dieses Spiel arbeitet schon eine Agentur.", "An agency is already working on this game.");
            if (g.hype >= CampaignMax(k) + MaxBonus(v)) return Loc.T("Das Spiel hat den Höchst-Hype dieser Kampagne schon erreicht.", "The game has already reached this campaign's hype cap.");
            double price = CampaignQuote(v, k);
            if (!G.CanSpend(price * 0.5)) return Loc.T("Nicht genug Geld für die Anzahlung.", "Not enough money for the down payment.");
            var s = new ServiceContract
            {
                Id = O.NextServiceId++, VendorId = v.Id, Kind = KMarketing, Model = retainer ? 1 : 0, GameId = g.myID, Campaign = k,
                Price = price, Rate = HypeFactor(v), StartWeek = G.Now,
            };
            s.WeeksTotal = CampaignWeeks(k) + (G.Chance(1 - v.Reliability) ? 1 : 0);
            s.WeeksLeft = s.WeeksTotal;
            O.Services.Add(s);
            PayMarketing(s, g, price * 0.5);
            News.Add(Loc.T($"{v.Name} startet „{CampaignName(k)}“ für „{g.GetNameSimple()}“ ({G.MoneyShort(price)}).", $"{v.Name} starts \"{CampaignName(k)}\" for \"{g.GetNameSimple()}\" ({G.MoneyShort(price)})."), News.Own, G.PlayerId);
            return null;
        }

        static void PayMarketing(ServiceContract s, gameScript g, double amount)
        {
            if (amount <= 0) return;
            G.PayGame(amount, 12, "out.marketing");
            Outsource.Spend("marketing", amount);
            s.PaidTotal += amount; s.LastWeekCost += amount;
        }

        static void WeeklyMarketing(ServiceContract s, Vendor v)
        {
            s.LastWeekCost = 0;
            var g = G.Game(s.GameId);
            if (!g || (!g.inDevelopment && !g.isOnMarket)) { End(s, Loc.T("Spiel nicht mehr verfügbar", "Game no longer available")); return; }
            if (s.Paused) return;
            int k = s.Campaign;
            int cap = CampaignMax(k) + MaxBonus(v);
            bool goOn = s.Model == 1 && (g.inDevelopment || g.weeksOnMarket < 12);
            if (s.WeeksLeft < 0)
            {
                // Dauerbetreuung wartet, bis der Hype wieder Luft nach oben hat
                s.WeeksLeft++;
                if (s.WeeksLeft < 0) return;
                if (!goOn) { End(s, Loc.T("Dauerbetreuung beendet", "Retainer finished")); return; }
                double q = CampaignQuote(v, k);
                if (g.hype >= cap - CampaignHype(k) * 0.5 || !G.CanSpend(q * 0.5, true)) { s.WeeksLeft = -4; return; }
                s.Price = q;
                s.WeeksTotal = CampaignWeeks(k) + (G.Chance(1 - v.Reliability) ? 1 : 0);
                s.WeeksLeft = s.WeeksTotal;
                PayMarketing(s, g, s.Price * 0.5);
                return;
            }
            if (s.WeeksLeft > 0) { s.WeeksLeft--; if (s.WeeksLeft > 0) return; }
            // Kampagne fertig
            PayMarketing(s, g, s.Price * 0.5);
            double before = g.hype;
            if (g.inDevelopment && g.developerID == G.PlayerId) Fairs.EnsureAnnounced(g, 4, v.Name);
            if (g.hype < cap)
            {
                g.AddHype((float)(CampaignHype(k) * s.Rate));
                if (g.hype > cap) g.hype = cap;
            }
            g.costs_marketing += (long)Math.Round(s.Price);
            s.HypeAdded += Math.Max(0, g.hype - before);
            s.Handled++;
            v.JobsDone++;
            v.Rep = G.Clamp(v.Rep + (s.Rate - 1) * 0.2, -1, 1);
            News.Add(Loc.T($"„{CampaignName(k)}“ für „{g.GetNameSimple()}“ abgeschlossen: Hype {before:0} → {g.hype:0}.", $"\"{CampaignName(k)}\" for \"{g.GetNameSimple()}\" done: hype {before:0} → {g.hype:0}."), News.Own, G.PlayerId);
            if (goOn) { s.WeeksLeft = -1; return; }
            End(s, Loc.T("Kampagne abgeschlossen", "Campaign completed"));
        }

        // ===================================================================== Merchandising
        public static readonly int[] MerchPackages = { 500, 2000, 10000, 50000 };
        static Menu_Fanshop Shop { get { try { return G.Gui.uiObjects[367].GetComponent<Menu_Fanshop>(); } catch { return null; } } }

        /// <summary>Kommissionieren und Versand je Artikel (Logistiker).</summary>
        public static double HandlingCost(Vendor v) => Wage(v) * G.Lerp(1.2, 3.5, (G.YearF - 1982) / 43.0) * (0.8 + v.Quality / 250.0);
        public static double Royalty(Vendor v) => G.Clamp(0.08 + v.Quality * 0.0012, 0.08, 0.2);
        public static double LicenceReach(Vendor v) => G.Clamp(1.25 + v.Quality * 0.008, 1.2, 2.0);
        public static double FulfillmentReach(Vendor v) => v.Quality >= 70 ? 1.05 : 1.0;

        public static IEnumerable<gameScript> MyIps()
        {
            List<gameScript> l = null;
            try { l = G.Games.arrayMyIpScripts; } catch { }
            if (l == null) yield break;
            foreach (var g in l) if (g && g.mainIP == g.myID && g.ownerID == G.PlayerId) yield return g;
        }

        public static ServiceContract MerchFor(int ipId) => Active(KMerch).FirstOrDefault(s => s.Ips.Contains(ipId));

        public static string StartMerch(Vendor v, int model, int capacity, List<int> ips)
        {
            if (!On) return Loc.T("Auslagerung ist deaktiviert.", "Outsourcing is disabled.");
            if (v == null || v.Closed || v.Kind != KMerch) return Loc.T("Kein Partner gewählt.", "No partner selected.");
            if (Shop == null) return Loc.T("Fanshop-Daten des Spiels nicht gefunden.", "Game's fan shop data not found.");
            if (ips == null || ips.Count == 0) return Loc.T("Mindestens eine IP auswählen.", "Select at least one IP.");
            if (!Outsource.HasCapacity(v)) return Loc.T("Der Partner ist ausgelastet.", "The partner is fully booked.");
            var taken = ips.Where(i => MerchFor(i) != null).ToList();
            if (taken.Count > 0) return Loc.T("Eine der IPs ist schon an einen Partner vergeben.", "One of the IPs is already assigned to a partner.");
            var s = new ServiceContract
            {
                Id = O.NextServiceId++, VendorId = v.Id, Kind = KMerch, Model = model, Capacity = model == 0 ? capacity : 0,
                Price = model == 0 ? HandlingCost(v) : Royalty(v), Rate = model == 0 ? FulfillmentReach(v) : LicenceReach(v),
                StartWeek = G.Now, MinUntilWeek = G.Now + (model == 1 ? 48 : 12),
            };
            s.Ips.AddRange(ips.Distinct());
            O.Services.Add(s);
            string names = string.Join(", ", ips.Select(i => G.Game(i)).Where(g => g).Select(g => g.GetNameSimple()).Take(4));
            News.Add(model == 1
                ? Loc.T($"Lizenzvertrag mit {v.Name}: Merchandising zu {names} für {G.Pct(s.Price, 0)} Lizenzgebühr.", $"Licence deal with {v.Name}: merchandise for {names} at {G.Pct(s.Price, 0)} royalty.")
                : Loc.T($"{v.Name} übernimmt Lager und Versand deines Fanshops ({names}).", $"{v.Name} takes over warehousing and shipping of your fan shop ({names})."), News.Own, G.PlayerId);
            return null;
        }

        static readonly Dictionary<int, long> _usedWeek = new Dictionary<int, long>();
        static int _usedWeekNo = -1;

        /// <summary>Aus dem Hook nach <c>gameScript.SellMerchandise</c>: Bestellungen sofort über den Partner abwickeln.</summary>
        public static void OnSellMerchandise(gameScript g)
        {
            if (!On || !g || g.merchBestellungen == null || g.mainIP != g.myID || g.ownerID != G.PlayerId || g.merchKeinVerkauf) return;
            var s = MerchFor(g.myID);
            if (s == null || s.Paused) return;
            var v = Outsource.VendorById(s.VendorId);
            var shop = Shop;
            if (v == null || shop == null) return;
            if (_usedWeekNo != G.Now) { _usedWeek.Clear(); _usedWeekNo = G.Now; }
            long used = _usedWeek.TryGetValue(s.Id, out var u) ? u : 0;
            double fans = 0; try { fans = G.Genres.GetAmountFans(); } catch { }
            double margin = 0, fee = 0, roy = 0; long units = 0;
            for (int j = 0; j < g.merchBestellungen.Length; j++)
            {
                int want = g.merchBestellungen[j];
                if (want <= 0) continue;
                int n = (int)Math.Round(want * s.Rate);
                if (fans > 0) n = (int)Math.Min(n, Math.Max(0, fans - g.merchGesamtSells[j]));
                if (s.Model == 0) n = (int)Math.Min(n, Math.Max(0, s.Capacity - used));
                if (n <= 0) continue;
                if (g.merchVerkaufspreis[j] <= 0f) g.merchVerkaufspreis[j] = shop.GetMindestVerkaufspreis(j);
                double price = g.merchVerkaufspreis[j];
                double ek = j < shop.einkaufspreis.Length ? shop.einkaufspreis[j] : price * 0.5;
                // Bestellungen dieser Woche verbraucht (beim Lizenzmodell auch die eigene Nachfrage)
                g.merchBestellungen[j] = s.Model == 1 ? 0 : Math.Max(0, want - (int)Math.Round(n / Math.Max(0.01, s.Rate)));
                g.merchDiesenMonat[j] += n;
                g.merchGesamtSells[j] += n;
                used += n; units += n;
                if (s.Model == 0) { margin += n * (price - ek); fee += n * s.Price; }
                else roy += n * price * s.Price;
            }
            _usedWeek[s.Id] = used;
            if (units <= 0) return;
            double net;
            if (s.Model == 0)
            {
                G.EarnGame(Math.Max(0, margin), 11, "out.merch.margin");
                G.PayGame(fee, 27, "out.merch");
                Outsource.Spend("merch", fee);
                s.PaidTotal += fee;
                net = margin - fee;
                s.RevenueTotal += margin;
            }
            else
            {
                G.EarnGame(roy, 11, "out.merch.royalty");
                net = roy;
                s.RevenueTotal += roy;
            }
            s.Handled += units;
            s.LastWeekRevenue += s.Model == 0 ? margin : roy;
            s.LastWeekCost += fee;
            long lnet = (long)Math.Round(net);
            g.merchGesamtGewinn += lnet;
            g.merchGewinnDiesenMonat += lnet;
            try { G.M.AddFanshopverlauf(lnet); } catch { }
        }

        static void WeeklyMerch(ServiceContract s, Vendor v)
        {
            s.LastWeekCost = 0; s.LastWeekRevenue = 0;
            s.Ips.RemoveAll(i => { var g = G.Game(i); return !g || g.ownerID != G.PlayerId; });
            if (s.Ips.Count == 0) { End(s, Loc.T("Keine IP mehr im Vertrag", "No IP left in the contract")); return; }
            if (s.Model == 0)
            {
                // reservierte Lagerfläche (auch während einer Pause)
                double baseFee = s.Capacity * s.Price * 0.25;
                G.PayGame(baseFee, 27, "out.merch");
                Outsource.Spend("merch", baseFee);
                s.PaidTotal += baseFee; s.LastWeekCost += baseFee;
                s.Price = HandlingCost(v);
            }
            if (s.Paused) return;
        }

        // ===================================================================== Verwaltung
        public static double EndPenalty(ServiceContract s) => EndPenaltyRaw(s) * Departments.PenaltyFactor();

        static double EndPenaltyRaw(ServiceContract s)
        {
            if (s.MinUntilWeek <= G.Now) return 0;
            int left = s.MinUntilWeek - G.Now;
            if (s.Kind == KSupport) return SupportBaseWeekly(s) * left * 0.5;
            if (s.Kind == KMerch && s.Model == 0) return s.Capacity * s.Price * 0.25 * left * 0.5;
            if (s.Kind == KMerch && s.Model == 1) return Math.Max(0, s.RevenueTotal / Math.Max(1, G.Now - s.StartWeek)) * left * 0.25;
            return 0;
        }

        /// <summary>Vertrag beenden (vom Spieler). Marketing: Anzahlung ist verloren.</summary>
        public static string Cancel(ServiceContract s)
        {
            if (s == null || !s.Active) return Loc.T("Vertrag läuft nicht.", "Contract isn't running.");
            double pen = EndPenalty(s);
            if (pen > 0)
            {
                if (s.Kind == KMerch && s.Model == 1) G.Pay(pen, Book.Legal, "out.break");
                else G.PayGame(pen, s.Kind == KMerch ? 27 : 12, s.Kind == KMerch ? "out.merch" : "out.support");
                s.PaidTotal += pen;
                Outsource.Spend(Outsource.StatKey(s.Kind), pen);
            }
            End(s, Loc.T("Von dir gekündigt", "Terminated by you") + (pen > 0 ? " (" + G.MoneyShort(pen) + ")" : ""));
            return null;
        }

        public static void End(ServiceContract s, string reason)
        {
            if (!s.Active) return;
            s.Active = false; s.EndReason = reason ?? "";
            var v = Outsource.VendorById(s.VendorId);
            if (v != null && s.Kind != KMarketing) v.JobsDone++;
        }

        public static bool CanPause(ServiceContract s, out string why)
        {
            why = null;
            if (s == null || !s.Active) { why = Loc.T("Vertrag läuft nicht.", "Contract isn't running."); return false; }
            if (s.Kind == KMerch && s.Model == 1) { why = Loc.T("Der Lizenznehmer verkauft auf eigene Rechnung – pausieren geht nicht.", "The licensee sells on its own account – it can't be paused."); return false; }
            return true;
        }

        /// <summary>Pause: Support zahlt die halbe Grundgebühr als Bereitschaft, Logistik die Lagerfläche, Marketing ruht kostenlos.</summary>
        public static string SetPaused(ServiceContract s, bool paused)
        {
            if (!CanPause(s, out string why)) return why;
            s.Paused = paused;
            return null;
        }

        public static string PauseNote(ServiceContract s) =>
            s.Kind == KSupport ? Loc.T("Pausiert: Anrufe bleiben liegen, das Callcenter berechnet die halbe Grundgebühr als Bereitschaft.", "Paused: calls pile up, the call centre charges half the base fee for standby.")
            : s.Kind == KMerch ? Loc.T("Pausiert: Bestellungen laufen wieder über den eigenen Fanshop, die Lagerfläche wird weiter berechnet.", "Paused: orders go through your own fan shop again, the storage is still charged.")
            : Loc.T("Pausiert: Die Kampagne ruht, es fallen keine Kosten an.", "Paused: the campaign rests, no costs.");

        /// <summary>Laufende Kosten je Monat (Schätzung aus der letzten Woche bzw. dem Vertrag).</summary>
        public static double MonthlyCost(ServiceContract s)
        {
            if (!s.Active) return 0;
            if (s.Kind == KSupport) return s.Paused ? SupportBaseWeekly(s) * 0.5 * 4 : Math.Max(SupportBaseWeekly(s), s.LastWeekCost) * 4;
            if (s.Kind == KMerch && s.Model == 0) return Math.Max(s.Capacity * s.Price * 0.25, s.LastWeekCost) * 4;
            return 0;   // Marketing: Preis je Kampagne, Lizenz: keine laufenden Kosten
        }

        public static void SetCapacity(ServiceContract s, int cap)
        {
            if (s == null || !s.Active) return;
            if (s.Kind == KSupport || (s.Kind == KMerch && s.Model == 0)) s.Capacity = Math.Max(1, cap);
        }

        public static string Describe(ServiceContract s)
        {
            var g = G.Game(s.GameId);
            switch (s.Kind)
            {
                case KSupport: return Loc.T($"{G.Num(s.Capacity)} Anrufe/Woche{(s.Model == 1 ? ", Premium" : "")} · {G.Price(s.Price)} je Anruf", $"{G.Num(s.Capacity)} calls/week{(s.Model == 1 ? ", premium" : "")} · {G.Price(s.Price)} per call");
                case KMarketing: return (g ? "„" + g.GetNameSimple() + "“: " : "") + CampaignName(s.Campaign) + (s.Model == 1 ? Loc.T(" (Dauerbetreuung)", " (retainer)") : "") + (s.WeeksLeft > 0 ? Loc.T($" · noch {s.WeeksLeft} Wo.", $" · {s.WeeksLeft} wk left") : s.WeeksLeft < 0 ? Loc.T(" · wartet auf Hype-Abbau", " · waiting for hype to drop") : "");
                default:
                    string ips = string.Join(", ", s.Ips.Select(i => G.Game(i)).Where(x => x).Select(x => x.GetNameSimple()).Take(3)) + (s.Ips.Count > 3 ? " …" : "");
                    return (s.Model == 1 ? Loc.T($"Lizenz {G.Pct(s.Price, 0)}", $"Licence {G.Pct(s.Price, 0)}") : Loc.T($"Logistik {G.Num(s.Capacity)}/Woche", $"Logistics {G.Num(s.Capacity)}/week")) + " · " + ips;
            }
        }

        // ===================================================================== Takt
        public static void Weekly()
        {
            if (!On) return;
            EnsureVendors();
            foreach (var s in O.Services.Where(x => x.Active).ToList())
            {
                var v = Outsource.VendorById(s.VendorId);
                if (v == null) { End(s, Loc.T("Dienstleister verschwunden", "Vendor gone")); continue; }
                if (v.Closed)
                {
                    End(s, Loc.T("Dienstleister hat geschlossen", "Vendor closed"));
                    News.Add(Loc.T($"{v.Name} hat den Betrieb eingestellt – der Vertrag endet.", $"{v.Name} has shut down – the contract ends."), News.Own, G.PlayerId, true);
                    continue;
                }
                try
                {
                    if (s.Kind == KSupport) WeeklySupport(s, v);
                    else if (s.Kind == KMarketing) WeeklyMarketing(s, v);
                    else if (s.Kind == KMerch) WeeklyMerch(s, v);
                }
                catch (Exception e) { Plugin.Err("OutServices." + s.Kind, e); }
            }
        }

        public static void Monthly()
        {
            if (!On) return;
            // Alte, beendete Verträge nicht ewig mitschleppen
            O.Services.RemoveAll(s => !s.Active && G.Now - s.StartWeek > 48 * 6);
        }
    }
}
