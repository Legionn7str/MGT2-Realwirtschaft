using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Externe Fertigung (seit 1.13): Ein Presswerk hält den Box-Bestand deiner Spiele passend zur Nachfrage – ohne Produktionsraum
    /// und ohne Lager. Kosten: Herstellkosten des Spiels je Stück plus Aufschlag (Module bis Mitte der 90er teurer und nur in Losen).
    /// Läuft direkt nach dem Wochenverkauf jedes Spiels; ein eigener Produktionsraum darf weiterarbeiten, das Presswerk füllt nur die Lücke.
    /// </summary>
    public static class Press
    {
        static PubState P => State.S?.X?.Pub;
        public static bool On { get { try { return Cfg.ExtPress.Value && State.Active && P != null; } catch { return false; } } }

        public static double Surcharge(double y) => y < 1995 ? 0.35 : y < 2006 ? 0.20 : 0.12;
        public static long MinBatch(double y) => y < 1995 ? 5000 : 1000;
        public static string EraText(double y) => y < 1995
            ? Loc.T("Module: +35 % Aufschlag, Lose ab 5.000 Stück", "Cartridges: +35% surcharge, batches from 5,000 units")
            : y < 2006 ? Loc.T("CD/DVD: +20 % Aufschlag, Lose ab 1.000 Stück", "CD/DVD: +20% surcharge, batches from 1,000 units")
            : Loc.T("Disc: +12 % Aufschlag, Lose ab 1.000 Stück", "Disc: +12% surcharge, batches from 1,000 units");

        public static bool Enabled(gameScript g) => g && P != null && !P.PressOff.Contains(g.myID);

        public static void SetEnabled(gameScript g, bool on)
        {
            if (!g || P == null) return;
            if (on) P.PressOff.Remove(g.myID); else if (!P.PressOff.Contains(g.myID)) P.PressOff.Add(g.myID);
        }

        public static bool Applies(gameScript g)
        {
            try
            {
                return g && g.isOnMarket && !g.inDevelopment && g.retailVersion && g.publisherID == G.PlayerId
                       && g.gameTyp != 2 && !g.handy && !g.arcade && !g.typ_bundleAddon;
            }
            catch { return false; }
        }

        public static IEnumerable<gameScript> Games() => G.AllGames.Where(Applies);

        public static PressInfo Info(gameScript g)
        {
            if (!P.Press.TryGetValue(g.myID, out var i)) P.Press[g.myID] = i = new PressInfo();
            return i;
        }

        /// <summary>Nach <c>gameScript.SellGame</c>: Bestand für die nächsten Wochen auffüllen.</summary>
        public static void AfterSell(gameScript g)
        {
            if (!On || !Applies(g) || !Enabled(g)) return;
            if (P.PressYear != G.Year)
            {
                P.PressCostLastYear = P.PressCostYear; P.PressUnitsLastYear = P.PressUnitsYear;
                P.PressCostYear = 0; P.PressUnitsYear = 0; P.PressYear = G.Year;
            }
            var info = Info(g);
            // Verkäufe der letzten Woche je Edition
            if (info.LastStd >= 0)
            {
                info.WeekStd = Math.Max(0, g.sellsTotalStandard - info.LastStd);
                info.WeekDeluxe = Math.Max(0, g.sellsTotalDeluxe - info.LastDeluxe);
                info.WeekColl = Math.Max(0, g.sellsTotalCollectors - info.LastColl);
            }
            info.LastStd = g.sellsTotalStandard; info.LastDeluxe = g.sellsTotalDeluxe; info.LastColl = g.sellsTotalCollectors;

            int cover = Math.Max(1, Math.Min(6, P.PressCover));
            double y = G.YearF;
            long back = Math.Max(0, g.vorbestellungen);
            long proj = Math.Max(g.sellsStandard_forProduction, info.WeekStd);
            if (g.releaseDate > 0) proj = Math.Max(proj, back / 2);
            long target0 = back + (long)Math.Ceiling(proj * cover * 1.1);
            long need0 = target0 - g.lagerbestand[0];
            long batch = MinBatch(y);
            if (need0 > 0) need0 = Math.Max(need0, Math.Min(batch, proj * 8 + back));

            long need1 = 0, need2 = 0;
            if (P.PressEditions)
            {
                bool dlx = g.verkaufspreis != null && g.verkaufspreis.Length > 1 && g.verkaufspreis[1] > 0;
                bool col = g.verkaufspreis != null && g.verkaufspreis.Length > 2 && g.verkaufspreis[2] > 0;
                if (dlx)
                {
                    long pd = info.WeekDeluxe > 0 ? info.WeekDeluxe : (long)(proj * 0.12);
                    need1 = (long)Math.Ceiling(pd * cover * 1.1) - g.lagerbestand[1];
                }
                if (col)
                {
                    long pc = info.WeekColl > 0 ? info.WeekColl : (long)(proj * 0.04);
                    need2 = (long)Math.Ceiling(pc * cover * 1.1) - g.lagerbestand[2];
                }
            }
            need0 = Math.Max(0, need0); need1 = Math.Max(0, need1); need2 = Math.Max(0, need2);
            if (need0 + need1 + need2 <= 0) { info.LastUnits = 0; info.LastCost = 0; return; }

            double s = 1 + Surcharge(y);
            double c0 = UnitCost(g, 0) * s, c1 = UnitCost(g, 1) * s, c2 = UnitCost(g, 2) * s;
            double cost = need0 * c0 + need1 * c1 + need2 * c2;
            if (cost > 0 && !G.CanSpend(cost, true))
            {
                double f = G.Clamp(G.Room / cost, 0, 1);
                need0 = (long)(need0 * f); need1 = (long)(need1 * f); need2 = (long)(need2 * f);
                cost = need0 * c0 + need1 * c1 + need2 * c2;
                if (need0 + need1 + need2 <= 0) return;
            }
            g.lagerbestand[0] += need0; g.lagerbestand[1] += need1; g.lagerbestand[2] += need2;
            if (cost > 0)
            {
                G.PayGame(cost, 21, "pubx.press");
                g.costs_production += (long)Math.Round(cost);
            }
            long units = need0 + need1 + need2;
            info.Units += units; info.Cost += cost; info.LastUnits = units; info.LastCost = cost; info.LastWeek = G.Now;
            P.PressUnitsYear += units; P.PressCostYear += cost;
        }

        public static double UnitCost(gameScript g, int edition)
        {
            try { return Math.Max(0, g.GetProduktionskosten(edition)); } catch { return Econ.RetailPrice(G.YearF) * 0.08; }
        }
    }
}
