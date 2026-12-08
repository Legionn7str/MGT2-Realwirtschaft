using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Free-to-Play-Umbau (seit 1.16). Eigene F2P-Spiele bekommen wie die MMOs Inhalt und Zustand. Von den Downloads einer
    /// Woche bleibt nur ein Teil hängen (erste Woche), danach ein treuer Kern mit geringer Abwanderung. Statt der festen
    /// In-App-Häkchen (bei denen rechnerisch jeder Spieler jede Woche zahlt) gibt es sechs Geschäftsmodelle mit je drei
    /// Stufen: Zahlerquote, Ausgaben je Zahler, Anteil der großen Zahler („Wale“), Ärger, Wertung und Rechtslage – jeweils
    /// erst ab dem Jahr, in dem es sie gab, und je Region verschieden (Gacha in Japan, Pay-to-Win in Asien toleriert …).
    /// Dazu Spielerkauf mit Kosten pro Installation, Store-Featuring, Banner und Kollaborationen mit Müdigkeit,
    /// Gesetze (Japan 2012, China 2017–2021, Apple 2017, Belgien 2018), Server-Regionen und China-Partner, ein
    /// firmenweiter Ruf als Monetarisierer, die MMO-Umstellung auf F2P, Abschalten und Creator-Codes.
    /// </summary>
    public static class F2p
    {
        static F2pState S => State.S?.X?.F2p;
        public static bool On { get { try { return Cfg.F2pOpt.Value && State.Active && S != null; } catch { return false; } } }

        public static bool Applies(gameScript g)
        {
            try { return On && g && g.gameTyp == 2 && g.IsMyGame() && !g.typ_bundle && !g.typ_bundleAddon; } catch { return false; }
        }

        public static F2pInfo Find(int id) => S != null && S.Games.TryGetValue(id, out var i) ? i : null;

        public static F2pInfo Info(gameScript g)
        {
            if (S.Games.TryGetValue(g.myID, out var i)) { if (!i.Init) DefaultMon(g, i); return i; }
            i = new F2pInfo { GameId = g.myID, Content = 75, Tech = g.reviewTotal > 0 ? G.Clamp(40 + g.reviewTotal * 0.5, 40, 92) : 72 };
            S.Games[g.myID] = i;
            DefaultMon(g, i);
            return i;
        }

        static void DefaultMon(gameScript g, F2pInfo i)
        {
            i.Init = true;
            int ticks = 0;
            try { if (g.inAppPurchase != null) ticks = g.inAppPurchase.Count(x => x); } catch { }
            i.Mon[0] = Avail(0, g) ? 2 : 0;
            i.Mon[1] = Avail(1, g) ? (ticks >= 4 ? 2 : 1) : 0;
            i.Mon[2] = Avail(2, g) ? (ticks >= 4 ? 2 : 1) : 0;
            i.Mon[3] = Avail(3, g) && ticks >= 6 ? 1 : 0;
            i.Mon[4] = Avail(4, g) && KindOf(g) == Magazines.MOB ? 1 : 0;
            i.Mon[5] = Avail(5, g) ? 1 : 0;
        }

        public static IEnumerable<gameScript> MyF2ps() => G.AllGames.Where(g => Applies(g) && (g.isOnMarket || g.inDevelopment));
        public static double Sat(F2pInfo i) => 0.55 * i.Content + 0.45 * i.Tech;

        static void Log(F2pInfo i, string s)
        {
            i.Log.Add(G.DateOf(G.Now) + ": " + s);
            if (i.Log.Count > 40) i.Log.RemoveAt(0);
        }
        static void LogFirm(string s)
        {
            S.Log.Add(G.DateOf(G.Now) + ": " + s);
            if (S.Log.Count > 60) S.Log.RemoveAt(0);
        }
        public static void AddRuf(double d) { if (S != null) S.Ruf = G.Clamp(S.Ruf + d, -100, 100); }
        public static double Ruf => S?.Ruf ?? 0;

        static double Pw(double x, double[] xs, double[] ys)
        {
            if (x <= xs[0]) return ys[0];
            for (int k = 1; k < xs.Length; k++)
                if (x <= xs[k]) return ys[k - 1] + (ys[k] - ys[k - 1]) * (x - xs[k - 1]) / (xs[k] - xs[k - 1]);
            return ys[ys.Length - 1];
        }

        // ===================================================================== Plattform
        public static int KindOf(gameScript g)
        {
            try
            {
                if (g.handy) return Magazines.MOB;
                var ps = Magazines.Plats(g);
                if (ps.Count == 0) return Magazines.PC;
                var kinds = ps.Select(p => Magazines.KindOf(p)).ToList();
                if (kinds.Contains(Magazines.MOB)) return Magazines.MOB;
                if (kinds.Contains(Magazines.PC) || kinds.Contains(Magazines.HC)) return Magazines.PC;
                if (kinds.Contains(Magazines.CON)) return Magazines.CON;
                return kinds[0];
            }
            catch { return Magazines.PC; }
        }
        public static string KindName(int k) => k == Magazines.MOB ? Loc.T("Handy", "Mobile") : k == Magazines.CON ? Loc.T("Konsole", "Console") : k == Magazines.HH ? "Handheld" : k == Magazines.ARC ? Loc.T("Automat", "Arcade") : "PC";

        // ===================================================================== Geschäftsmodelle
        public class ModelDef
        {
            public string Name, NameEn, Desc, DescEn;
            public int From;
            public double[] Conv, Spend, Anger, Whale, Rating;
        }

        public const int COS = 0, LOOT = 1, BOOST = 2, P2W = 3, ADS = 4, VIP = 5;
        public static readonly ModelDef[] Models =
        {
            new ModelDef { Name = "Kosmetik", NameEn = "Cosmetics", From = 1999,
                Conv = new[] { 0, .012, .02, .028 }, Spend = new[] { 0, 6.0, 8, 10 }, Anger = new[] { 0, 0, 2.0, 6 }, Whale = new[] { 0, .25, .3, .35 }, Rating = new[] { 0, 0, 0, -1.0 },
                Desc = "Skins, Outfits, Emotes – kein spielerischer Vorteil. Im Westen am beliebtesten, besonders bei Shootern.", DescEn = "Skins, outfits, emotes – no gameplay advantage. Most popular in the West, especially for shooters." },
            new ModelDef { Name = "Lootboxen & Gacha", NameEn = "Loot boxes & gacha", From = 2004,
                Conv = new[] { 0, .01, .018, .026 }, Spend = new[] { 0, 10.0, 16, 26 }, Anger = new[] { 0, 4.0, 10, 20 }, Whale = new[] { 0, .45, .55, .7 }, Rating = new[] { 0, -.5, -1.5, -3 },
                Desc = "Zufallsbelohnungen gegen Geld. Riesig in Japan, Korea und China, im Westen ab 2009. Viele Wale, viel Ärger, viel Regulierung.", DescEn = "Paid random rewards. Huge in Japan, Korea and China, in the West from 2009. Many whales, lots of anger, lots of regulation." },
            new ModelDef { Name = "Booster & Zeitsparer", NameEn = "Boosters & time savers", From = 1999,
                Conv = new[] { 0, .015, .025, .035 }, Spend = new[] { 0, 3.0, 4, 5 }, Anger = new[] { 0, 2.0, 5, 10 }, Whale = new[] { 0, .2, .25, .3 }, Rating = new[] { 0, 0, -1.0, -2 },
                Desc = "Schneller vorankommen, Energie auffüllen, Wartezeiten überspringen. Aggressiv heißt: künstliche Wartezeiten.", DescEn = "Progress faster, refill energy, skip timers. Aggressive means: artificial waiting." },
            new ModelDef { Name = "Pay-to-Win", NameEn = "Pay-to-win", From = 1999,
                Conv = new[] { 0, .01, .018, .025 }, Spend = new[] { 0, 12.0, 20, 35 }, Anger = new[] { 0, 8.0, 18, 32 }, Whale = new[] { 0, .55, .65, .8 }, Rating = new[] { 0, -1.0, -3, -6 },
                Desc = "Käufliche Stärke. In China und Korea toleriert, im Westen verhasst; in kompetitiven Spielen besonders schädlich.", DescEn = "Purchasable power. Tolerated in China and Korea, hated in the West; especially harmful in competitive games." },
            new ModelDef { Name = "Werbung", NameEn = "Advertising", From = 1998,
                Conv = new[] { 0, 1.0, 1, 1 }, Spend = new[] { 0, .01, .025, .045 }, Anger = new[] { 0, 2.0, 6, 12 }, Whale = new[] { 0, 0, 0, 0.0 }, Rating = new[] { 0, 0, -.5, -1.5 },
                Desc = "Banner und Werbevideos (mit Belohnung ab 2014). Vor allem auf dem Handy, am PC schwach, auf Konsolen nicht möglich.", DescEn = "Banners and video ads (rewarded from 2014). Mainly on mobile, weak on PC, not possible on consoles." },
            new ModelDef { Name = "VIP-Abo", NameEn = "VIP subscription", From = 1997,
                Conv = new[] { 0, .02, .03, .04 }, Spend = new[] { 0, 1.5, 2, 2.5 }, Anger = new[] { 0, 0, 2.0, 5 }, Whale = new[] { 0, .05, .1, .15 }, Rating = new[] { 0, 0, 0, -1.0 },
                Desc = "Monatliches Premium: Bonus-Erfahrung, Komfort, Prestige. Aggressiv heißt: echte Vorteile nur für Zahler.", DescEn = "Monthly premium: bonus XP, comfort, prestige. Aggressive means: real advantages for payers only." },
        };
        public static string ModelName(int m) => Loc.De ? Models[m].Name : Models[m].NameEn;
        public static string LevelName(int k) => k <= 0 ? Loc.T("Aus", "Off") : k == 1 ? Loc.T("Fair", "Fair") : k == 2 ? Loc.T("Normal", "Normal") : Loc.T("Aggressiv", "Aggressive");

        public static int FromYear(int m, gameScript g)
        {
            int k = g ? KindOf(g) : Magazines.PC;
            if (m == ADS) return k == Magazines.MOB ? 2008 : k == Magazines.CON || k == Magazines.HH ? 9999 : 1998;
            if (m == LOOT && k == Magazines.MOB) return 2009;
            return Models[m].From;
        }
        public static bool Avail(int m, gameScript g) => G.Year >= FromYear(m, g);

        static readonly int[] Casual = { 0, 1, 7, 9, 11 };
        static readonly int[] Shooter = { 14, 16, 18 };
        static readonly int[] Competitive = { 10, 13, 14, 16 };
        static bool In(int[] a, int v) => Array.IndexOf(a, v) >= 0;

        public static double GenreFit(int m, int ge)
        {
            switch (m)
            {
                case COS: return In(Shooter, ge) || ge == 10 || ge == 8 || ge == 17 ? 1.3 : ge == 3 || ge == 5 ? 1.1 : ge == 0 || ge == 1 ? 0.8 : 1.0;
                case LOOT: return ge == 3 || ge == 15 ? 1.5 : ge == 5 || ge == 4 || ge == 13 ? 1.2 : ge == 8 ? 1.1 : In(Shooter, ge) ? 0.8 : 1.0;
                case BOOST: return In(Casual, ge) ? 1.3 : ge == 4 || ge == 13 ? 1.2 : 1.0;
                case P2W: return ge == 4 || ge == 13 ? 1.4 : ge == 3 ? 1.2 : In(Competitive, ge) ? 0.7 : 1.0;
                case ADS: return ge == 0 || ge == 1 || ge == 6 ? 1.4 : 0.8;
                case VIP: return ge == 3 || ge == 4 || ge == 13 ? 1.2 : 1.0;
            }
            return 1;
        }

        static double PlatFit(int m, int kind)
        {
            if (m == ADS) return kind == Magazines.MOB ? (G.YearF >= 2014 ? 1.0 : 0.7) : kind == Magazines.PC || kind == Magazines.HC ? 0.35 : 0;
            if (m == COS && kind == Magazines.CON) return 1.2;
            return 1;
        }

        // ===================================================================== Regionen
        // Kaufkraft je Sprachmarkt (Ausgaben je Spieler)
        static double Power(int l, double y)
        {
            switch (l)
            {
                case Localization.EN: return 1.3;
                case Localization.DE: return 1.1;
                case Localization.FR: return 1.0;
                case Localization.IT: return 0.8;
                case Localization.ES: return 0.7;
                case Localization.PL: return 0.5;
                case Localization.SV: return 1.1;
                case Localization.RU: return 0.4;
                case Localization.ZH: return Pw(y, new[] { 2005.0, 2012, 2020 }, new[] { 0.35, 0.6, 0.9 });
                case Localization.KO: return 1.2;
                case Localization.JA: return 1.6;
            }
            return 1;
        }
        static bool Asia(int l) => l == Localization.ZH || l == Localization.KO || l == Localization.JA;
        static bool EuLang(int l) => !Asia(l) && l != Localization.EN;

        static double RegionMult(int m, int l, double y)
        {
            switch (m)
            {
                case LOOT:
                    if (l == Localization.JA) return y >= 2012 ? 1.6 : 1.2;
                    if (l == Localization.KO || l == Localization.ZH) return 1.4;
                    return y < 2009 ? 0.3 : 0.8;
                case P2W: return l == Localization.ZH ? 1.3 : l == Localization.KO ? 1.2 : 0.9;
                case COS: return Asia(l) ? 0.9 : y >= 2017 ? 1.35 : 1.15;
                case VIP: return l == Localization.KO || l == Localization.ZH ? 1.3 : 1.0;
            }
            return 1;
        }

        static double AngerRegion(int m, int l)
        {
            if (m == P2W) return Asia(l) ? (l == Localization.JA ? 1.0 : 0.6) : 1.3;
            if (m == LOOT) return Asia(l) ? 0.8 : 1.1;
            return 1;
        }

        /// <summary>Server-Abdeckung je Sprachmarkt (ohne regionale Server und ohne China-Partner spielen dort kaum welche).</summary>
        public static double SrvCov(F2pInfo i, int l)
        {
            if (l == Localization.ZH) return i.ChinaPartner && ChinaActive(i) ? 1 : 0.08;
            if (Asia(l)) return i.SrvAsia ? 1 : 0.5;
            if (l == Localization.EN) return i.SrvEU ? 1 : 0.89;
            return i.SrvEU ? 1 : 0.55;
        }
        public static bool ChinaActive(F2pInfo i) => i.ChinaPartner && i.ChinaStart >= 0 && G.Now >= i.ChinaStart;

        /// <summary>Verteilung der Spieler auf die Sprachmärkte (normiert) und Server-Abdeckung (Anteil, der bleibt).</summary>
        public static double[] PlayerDist(gameScript g, F2pInfo i, out double srvCov)
        {
            var sh = Localization.SharesFor(g, G.YearF);
            bool loc = Localization.Applies(g);
            var d = new double[Localization.N];
            double tot = 0, tot0 = 0;
            for (int l = 0; l < Localization.N; l++)
            {
                double lc = !loc || Localization.Has(g, l) ? 1 : Localization.UptakeOf(l, g, G.YearF);
                double b = sh[l] * lc;
                tot0 += b;
                d[l] = b * SrvCov(i, l);
                tot += d[l];
            }
            srvCov = tot0 > 0 ? tot / tot0 : 1;
            if (tot > 0) for (int l = 0; l < Localization.N; l++) d[l] /= tot;
            return d;
        }

        // ===================================================================== Gesetze und Regeln
        public class LawDef { public string Key, Name, NameEn, Text, TextEn; public double Year; }
        public static readonly LawDef[] Laws =
        {
            new LawDef { Key = "jp2012", Year = 2012.4, Name = "Japan: Kompu-Gacha verboten", NameEn = "Japan: kompu gacha banned",
                Text = "Die Verbraucherschutzbehörde verbietet „Complete Gacha“ (Sets aus Zufallsziehungen). Aggressives Gacha bringt in Japan deutlich weniger.", TextEn = "The consumer agency bans \"complete gacha\" (sets from random draws). Aggressive gacha earns much less in Japan." },
            new LawDef { Key = "cn2017", Year = 2017.4, Name = "China: Wahrscheinlichkeiten offenlegen", NameEn = "China: disclose drop rates",
                Text = "Lootboxen und Gacha müssen ihre Gewinnchancen veröffentlichen – etwas weniger Umsatz, etwas weniger Ärger.", TextEn = "Loot boxes and gacha must publish their odds – slightly less revenue, slightly less anger." },
            new LawDef { Key = "apple2017", Year = 2017.95, Name = "Apple: Chancen im App Store offenlegen", NameEn = "Apple: odds disclosure on the App Store",
                Text = "Handyspiele mit Lootboxen müssen die Gewinnchancen angeben.", TextEn = "Mobile games with loot boxes must state the odds." },
            new LawDef { Key = "benl2018", Year = 2018.3, Name = "Belgien und Niederlande: bezahlte Lootboxen verboten", NameEn = "Belgium and Netherlands: paid loot boxes banned",
                Text = "Spiele mit bezahlten Lootboxen verlieren diese Märkte weitgehend.", TextEn = "Games with paid loot boxes largely lose these markets." },
            new LawDef { Key = "cn2018", Year = 2018.2, Name = "China: Lizenzstopp", NameEn = "China: license freeze",
                Text = "Neun Monate lang genehmigt China keine neuen Spiele – neue China-Partnerschaften sind bis Ende 2018 nicht möglich.", TextEn = "For nine months China approves no new games – new China partnerships are impossible until the end of 2018." },
            new LawDef { Key = "cn2019", Year = 2019.85, Name = "China: Ausgabenlimits für Minderjährige", NameEn = "China: spending limits for minors",
                Text = "Minderjährige dürfen nur noch begrenzt in Spielen bezahlen – weniger Umsatz in China.", TextEn = "Minors may only spend limited amounts in games – less revenue in China." },
            new LawDef { Key = "cn2021", Year = 2021.6, Name = "China: drei Stunden pro Woche für Minderjährige", NameEn = "China: three hours a week for minors",
                Text = "Minderjährige dürfen nur noch freitags bis sonntags je eine Stunde spielen.", TextEn = "Minors may only play one hour each on Fridays to Sundays." },
            new LawDef { Key = "us2022", Year = 2022.95, Name = "USA: Strafen für „Dark Patterns“", NameEn = "USA: fines for \"dark patterns\"",
                Text = "Die Handelsaufsicht verhängt hohe Strafen für Kaufknöpfe, die zu Fehlkäufen verleiten, und für Käufe von Kindern. Aggressive Modelle sind riskanter.", TextEn = "The trade regulator imposes large fines for purchase buttons that trick players and for purchases by children. Aggressive models are riskier." },
        };
        public static bool LawIn(string key) { var l = Laws.FirstOrDefault(x => x.Key == key); return l != null && G.YearF >= l.Year; }

        static double Law(int m, int k, int l, int kind)
        {
            double f = 1, y = G.YearF;
            if (m == LOOT)
            {
                if (l == Localization.JA && k >= 3 && y >= 2012.4) f *= 0.6;
                if (l == Localization.ZH && y >= 2017.4) f *= 0.9;
                if (kind == Magazines.MOB && y >= 2017.95) f *= 0.95;
                if (y >= 2018.3) f *= 0.98;
            }
            if (l == Localization.ZH)
            {
                if (y >= 2019.85) f *= 0.88;
                if (y >= 2021.6) f *= 0.93;
            }
            return f;
        }

        // ===================================================================== Ärger, Wertung
        public static double Anger(gameScript g, F2pInfo i)
        {
            var d = PlayerDist(g, i, out _);
            double a = 0;
            for (int m = 0; m < Models.Length; m++)
            {
                int k = i.Mon[m]; if (k <= 0 || !Avail(m, g)) continue;
                double reg = 0; for (int l = 0; l < Localization.N; l++) reg += d[l] * AngerRegion(m, l);
                double v = Models[m].Anger[k] * reg;
                if (m == LOOT && i.Pity) v *= 0.7;
                if (m == LOOT && (LawIn("cn2017") || LawIn("apple2017"))) v *= 0.92;
                if (m == P2W && In(Competitive, g.maingenre)) v *= 1.3;
                if (m == ADS && In(Casual, g.maingenre)) v *= 0.7;
                a += v;
            }
            if (i.BannerStreak >= 3) a += 6 * (i.BannerStreak - 2);
            return G.Clamp(a, 0, 100);
        }

        public static bool UsesLootbox(gameScript g) { var i = Applies(g) ? Info(g) : null; return i == null || i.Mon[LOOT] > 0; }

        /// <summary>Magazine: Monetarisierung und Ruf als Wertungseinfluss.</summary>
        public static double ReviewDelta(gameScript g, List<string> why)
        {
            if (!Applies(g)) return 0;
            var i = Info(g);
            double d = 0;
            for (int m = 0; m < Models.Length; m++) { int k = i.Mon[m]; if (k > 0 && Avail(m, g)) d += Models[m].Rating[k] * (m == LOOT && i.Pity ? 0.6 : 1); }
            bool fair = i.Mon.Any(x => x > 0) && i.Mon[LOOT] <= 1 && i.Mon[P2W] == 0 && i.Mon[BOOST] <= 1 && i.Mon[ADS] <= 1 && i.Mon.All(x => x <= 2);
            if (fair) { d += 1; why?.Add(Loc.T("faire Monetarisierung", "fair monetization")); }
            if (i.Mon[P2W] > 0) why?.Add(Loc.T("Pay-to-Win", "pay-to-win"));
            else if (i.Mon[LOOT] >= 2) why?.Add(Loc.T("Lootboxen", "loot boxes"));
            else if (!fair && d <= -2) why?.Add(Loc.T("aggressive Monetarisierung", "aggressive monetization"));
            if (Ruf < -40) { d -= 1; why?.Add(Loc.T("Ruf als Abzocker", "reputation as a rip-off")); }
            return G.Clamp(d, -8, 1);
        }

        /// <summary>Spielerwertung (Reviews): Abzug nach Ärger.</summary>
        public static double UserPenalty(gameScript g, List<string> notes)
        {
            var i = Info(g);
            double a = Anger(g, i);
            if (a >= 25) notes?.Add(i.Mon[P2W] > 0 ? Loc.T("Pay-to-Win", "pay-to-win") : Loc.T("aggressive Monetarisierung", "aggressive monetization"));
            return a / 6.0 - (a < 8 ? 2 : 0);
        }

        // ===================================================================== Markt je Epoche
        /// <summary>Größe des F2P-Markts je Epoche, Plattform und Genre (wirkt auf die Downloads aller F2P-Spiele).</summary>
        public static double EraFactor(gameScript g, out string why)
        {
            double y = G.YearF;
            int kind = KindOf(g), ge = g.maingenre;
            why = "";
            if (kind == Magazines.MOB)
            {
                double f = Pw(y, new[] { 2002.0, 2008, 2012, 2016 }, new[] { 0.05, 0.25, 1.0, 1.15 });
                if (y < 2009) { double ja = 0; try { ja = Localization.SharesFor(g, y)[Localization.JA]; } catch { } f *= 1 + 3 * ja; why = Loc.T("Handyspiele vor dem Smartphone: vor allem Japan", "mobile games before smartphones: mainly Japan"); }
                else why = y < 2012 ? Loc.T("Smartphone-Aufstieg", "smartphone rise") : Loc.T("Mobile-Ära", "mobile era");
                return f;
            }
            if (kind == Magazines.CON)
            {
                why = y < 2012 ? Loc.T("F2P auf Konsolen noch selten", "F2P still rare on consoles") : y < 2017 ? Loc.T("erste F2P-Hits auf Konsolen", "first F2P hits on consoles") : Loc.T("F2P auf Konsolen etabliert", "F2P established on consoles");
                double f = Pw(y, new[] { 2005.0, 2012, 2016, 2018 }, new[] { 0.1, 0.2, 0.6, 1.0 });
                if (y >= 2017 && In(Shooter, ge)) f *= 1.2;
                return f;
            }
            if (kind == Magazines.HH || kind == Magazines.ARC) { why = Loc.T("F2P kaum verbreitet", "F2P hardly common"); return 0.3; }
            // PC
            double asia = 0; try { var sh = Localization.SharesFor(g, y); asia = sh[Localization.ZH] + sh[Localization.KO] + sh[Localization.JA]; } catch { }
            double pc = Pw(y, new[] { 1996.0, 2000, 2006, 2009, 2012 }, new[] { 0.05, 0.3, 0.6, 0.85, 1.0 });
            why = y < 2007 ? Loc.T("PC-F2P vor allem in Korea und China", "PC F2P mainly in Korea and China") : y < 2012 ? Loc.T("Browserspiele-Boom", "browser game boom") : Loc.T("PC-F2P etabliert", "PC F2P established");
            if (y < 2007) pc *= G.Clamp(0.6 + asia * 2.5, 0.6, 1.5);
            if (In(Casual, ge))
            {
                if (y >= 2009 && y < 2013) { pc *= 1.6; why = Loc.T("Facebook-Spiele-Boom", "Facebook games boom"); }
                else if (y >= 2013 && y < 2015) { pc *= 0.6; why = Loc.T("Facebook-Spiele brechen ein", "Facebook games collapse"); }
                else if (y >= 2015) pc *= 0.8;
            }
            if (y >= 2017 && In(Shooter, ge)) { pc *= 1.3; why = Loc.T("Battle-Royale-Welle", "battle royale wave"); }
            return pc;
        }

        // ===================================================================== Woche (aus SellGame)
        public class Pre { public long A, Sells; public int Wom, Review; public bool Npc; }

        static int _f2pWeek = -1, _f2pCount;
        static int OtherF2ps()
        {
            if (_f2pWeek != G.Now) { _f2pWeek = G.Now; _f2pCount = G.AllGames.Count(g => g.gameTyp == 2 && g.isOnMarket && g.releaseDate <= 0); }
            return Math.Max(0, _f2pCount - 1);
        }

        /// <summary>Fremde F2P-Spiele bekommen dieselbe Spielerkurve (ohne Entscheidungen), damit die Charts vergleichbar bleiben.</summary>
        public static bool NpcApplies(gameScript g)
        {
            try { return On && g && g.gameTyp == 2 && !g.typ_bundle && !g.typ_bundleAddon && !Applies(g); } catch { return false; }
        }

        static F2pInfo NpcInfo(gameScript g)
        {
            var i = new F2pInfo { GameId = g.myID, Init = true, SrvEU = true, SrvAsia = true };
            int ticks = 0;
            try { if (g.inAppPurchase != null) ticks = g.inAppPurchase.Count(x => x); } catch { }
            i.Mon[COS] = Avail(COS, g) ? 2 : 0;
            i.Mon[LOOT] = Avail(LOOT, g) ? (ticks >= 3 ? 2 : 1) : 0;
            i.Mon[BOOST] = Avail(BOOST, g) ? (ticks >= 2 ? 2 : 1) : 0;
            i.Mon[P2W] = Avail(P2W, g) && ticks >= 5 ? 1 : 0;
            i.Mon[ADS] = Avail(ADS, g) && KindOf(g) == Magazines.MOB ? 1 : 0;
            i.Mon[VIP] = Avail(VIP, g) ? 1 : 0;
            return i;
        }

        public static Pre Before(gameScript g)
        {
            if (!g || !g.isOnMarket || g.releaseDate > 0) return null;
            bool npc = NpcApplies(g);
            if (!npc && !Applies(g)) return null;
            if (!npc && Info(g).ShutDone) return null;
            var p = new Pre { A = g.abonnements, Sells = g.sellsTotal, Wom = g.weeksOnMarket + 1, Review = g.reviewTotal, Npc = npc };
            // Die feste Abwanderung des Spiels ((A − A/102 × Wertung) × 0,25 + Wochen im Handel) vorab ausgleichen, damit es
            // kleine, alte Spiele nicht vom Markt nimmt, bevor die Mod rechnet. Danach steht dort A + neue Spieler.
            double keep = 1 - 0.25 * (1 - g.reviewTotal / 102.0);
            if (keep > 0.05 && p.A > 0) g.abonnements = (long)Math.Round((p.A + p.Wom) / keep);
            return p;
        }

        public static bool Shutting(F2pInfo i) => i.ShutdownWeek >= 0 && !i.ShutDone;
        public static bool BannerLiveNow(F2pInfo i) => i.BannerKind >= 0 && G.Now >= i.BannerLive && G.Now <= i.BannerEnd;

        public static double FirstWeek(gameScript g, F2pInfo i, double anger, double s01, double srvCov, int review, bool npc = false)
        {
            double q = G.Clamp((review - 30) / 60.0, 0, 1);
            double r1 = (0.15 + 0.25 * q) * (1 - 0.3 * anger / 100) * (0.7 + 0.3 * s01) * srvCov * (npc ? 1 : 1 + Ruf / 500);
            if (Seasons.Running(g.myID) != null) r1 *= 1.05;
            return G.Clamp(r1, 0.02, 0.6);
        }

        public static double ChurnRate(gameScript g, F2pInfo i, double anger, double s01, int review)
        {
            double years = g.weeksOnMarket / 48.0;
            double rate = 0.010 + 0.035 * (1 - s01) + 0.015 * anger / 100 + (i.BacklashUntil >= G.Now ? 0.015 : 0) + 0.0008 * Math.Min(10, years);
            if (Shutting(i)) rate += 0.04;
            rate *= G.Clamp(1.25 - review / 200.0, 0.7, 1.25);
            rate *= 1 + Math.Min(0.3, 0.02 * OtherF2ps());
            if (Seasons.Running(g.myID) != null) rate *= 0.9;
            if (!i.SrvEU || !i.SrvAsia) rate *= 1.03;
            return rate;
        }

        public static void After(gameScript g, Pre st)
        {
            if (st == null || !g || !g.isOnMarket) return;
            if (st.Npc) { AfterNpc(g, st); return; }
            var i = Info(g);
            if (i.Hist.Count == 0 && i.PatchCount == 0 && st.Review > 0) i.Tech = G.Clamp(40 + st.Review * 0.5, 40, 92);   // Startzustand nach der Wertung
            double cd = 0.40 * (g.gameSize <= 1 ? 1.3 : g.gameSize >= 4 ? 0.85 : 1.0);
            i.Content = Math.Max(0, i.Content - cd);
            i.Tech = Math.Max(0, i.Tech - 0.18);

            double a0 = st.A;
            double downloads = Math.Max(0, g.sellsTotal - st.Sells);
            bool shut = Shutting(i);
            // Spieler kaufen
            double ua = 0;
            if (i.UaBudget > 0 && !shut)
            {
                if (G.CanPay(i.UaBudget))
                {
                    ua = UaInstalls(g, i, i.UaBudget, a0, downloads);
                    G.PayGame(i.UaBudget, 12, "f2p.ua");
                    i.UaSpent += i.UaBudget;
                }
            }
            double feat = i.FeaturedUntil >= G.Now && !shut ? Math.Max(downloads, a0 * 0.03) * 2 : 0;
            if (shut) downloads = 0;
            double installs = downloads + ua + feat;
            if (ua + feat > 0) g.sellsTotal += (long)Math.Round(ua + feat);

            double anger = Anger(g, i);
            double s01 = Sat(i) / 100.0;
            PlayerDist(g, i, out double srvCov);
            double r1 = shut ? 0 : FirstWeek(g, i, anger, s01, srvCov, st.Review);
            double rate = ChurnRate(g, i, anger, s01, st.Review);
            double churn = a0 * rate;
            double lapsed = Math.Max(0, g.sellsTotal - a0);
            double inflow = shut ? 0 : lapsed * 0.0006 * s01 * s01 + (i.EventUntil >= G.Now ? a0 * 0.01 : 0) + (BannerLiveNow(i) && i.BannerKind == 1 ? lapsed * 0.003 : 0);
            inflow = Math.Min(inflow, lapsed);

            // Wert der Spielerschaft (gekaufte Spieler aus teuren oder günstigen Märkten)
            double newOrg = (downloads + feat) * r1, newUa = ua * r1;
            double baseA = Math.Max(1, a0 - churn);
            if (newUa > 0) i.PlayerValue = (baseA * i.PlayerValue + newOrg + newUa * UaValue(i.UaTarget)) / (baseA + newOrg + newUa);
            i.PlayerValue = i.PlayerValue + (1 - i.PlayerValue) * 0.002;

            double target = Math.Max(0, a0 - churn + newOrg + newUa + inflow);
            long before = g.abonnements;
            long want = (long)Math.Round(target);
            if (want > before)
            {
                long over = want - before;
                try
                {
                    foreach (var r in G.M.arrayRoomScripts)
                    {
                        if (!r || r.typ != 15 || (r.serverReservieren != 0 && r.serverReservieren != 2)) continue;
                        over = r.SetAbos(over);
                        if (over <= 0) break;
                    }
                }
                catch { over = 0; }
                if (over > 0) { want -= over; if (over > a0 * 0.01) i.Tech = Math.Max(0, i.Tech - 0.8); }
            }
            g.abonnements = Math.Max(0, Math.Min(g.sellsTotal, want));
            g.abonnementsWoche = g.abonnements - (long)a0;
            if (g.bestAbonnements < g.abonnements) g.bestAbonnements = g.abonnements;
            i.VipLegacy *= 1 - rate;

            i.LastInstalls = installs; i.LastUa = ua; i.LastR1 = r1; i.LastChurn = churn; i.LastInflow = inflow; i.LastNet = g.abonnements - a0; i.LastAnger = anger;
            i.Hist.Add(g.abonnements); if (i.Hist.Count > 156) i.Hist.RemoveAt(0);

            Revenue(g, i, s01);
            if (i.JobKind >= 0 && G.Now >= i.JobDue) FinishJob(g, i);
        }

        /// <summary>Fremdes F2P-Spiel: gleiche Kurve, Zufriedenheit sinkt mit dem Alter (keine Pflege), Umsatz nach dem Modell der Mod.</summary>
        static void AfterNpc(gameScript g, Pre st)
        {
            var i = NpcInfo(g);
            double a0 = st.A;
            double downloads = Math.Max(0, g.sellsTotal - st.Sells);
            double years = g.weeksOnMarket / 48.0;
            double s01 = G.Clamp(0.85 - 0.07 * years + (st.Review - 70) / 200.0, 0.2, 0.95);
            double anger = Anger(g, i);
            PlayerDist(g, i, out double srvCov);
            double r1 = FirstWeek(g, i, anger, s01, srvCov, st.Review, true);
            double rate = ChurnRate(g, i, anger, s01, st.Review);
            double lapsed = Math.Max(0, g.sellsTotal - a0);
            double inflow = Math.Min(lapsed, lapsed * 0.0006 * s01 * s01);
            double target = Math.Max(0, a0 - a0 * rate + downloads * r1 + inflow);
            g.abonnements = Math.Max(0, Math.Min(g.sellsTotal, (long)Math.Round(target)));
            g.abonnementsWoche = g.abonnements - (long)a0;
            if (g.bestAbonnements < g.abonnements) g.bestAbonnements = g.abonnements;
            var rb = Calc(g, i, g.abonnements, s01);
            long rev = (long)Math.Round(rb.Total + rb.Ads);
            if (rev <= 0) return;
            g.umsatzTotal += rev; g.umsatzInApp += rev;
            try { g.inAppPurchaseWeek = (int)Math.Min(int.MaxValue, rb.Payers); } catch { }
            try { g.AddTochterfirmaUmsatz(rev); } catch { }
        }

        // ===================================================================== Umsatz
        public class RevBreak { public double[] Model = new double[6]; public double Total, Ads, Payers, Whale, China, Codes, Vip; public double[] Region = new double[4]; }

        /// <summary>Umsatz einer Woche bei den aktuellen Einstellungen (ohne Buchung).</summary>
        public static RevBreak Calc(gameScript g, F2pInfo i, double players, double s01)
        {
            var rb = new RevBreak();
            if (players <= 0) return rb;
            var d = PlayerDist(g, i, out _);
            int kind = KindOf(g);
            double cpi = Econ.Cpi() / Econ.Cpi(2015);
            double sat = 0.6 + 0.6 * s01;
            double y = G.YearF;
            for (int m = 0; m < Models.Length; m++)
            {
                int k = i.Mon[m]; if (k <= 0 || !Avail(m, g)) continue;
                double fit = GenreFit(m, g.maingenre) * PlatFit(m, kind);
                if (fit <= 0) continue;
                var md = Models[m];
                double baseR = players * md.Conv[k] * md.Spend[k] * fit * sat * i.PlayerValue * cpi;
                if (m == LOOT && i.Pity) baseR *= 0.9;
                if (i.KidSafe && m != ADS) baseR *= 0.98;
                double sum = 0;
                for (int l = 0; l < Localization.N; l++)
                {
                    double r = baseR * d[l] * Power(l, y) * RegionMult(m, l, y) * Law(m, k, l, kind);
                    sum += r;
                    int reg = l == Localization.EN ? 0 : EuLang(l) ? 1 : l == Localization.ZH ? 3 : 2;
                    rb.Region[reg] += r;
                    if (l == Localization.ZH && i.ChinaPartner) rb.China += r * 0.5;
                }
                double w = md.Whale[k];
                if (i.WhaleExodusUntil >= G.Now && w > 0) { double kept = sum * (1 - w) + sum * w * 0.35; w = sum * w * 0.35 / Math.Max(1e-9, kept); sum = kept; }
                if (BannerLiveNow(i))
                {
                    if (i.BannerKind == 0 && (m == COS || m == LOOT)) sum *= i.BannerBoost;
                    else if (i.BannerKind == 1 && m != ADS) sum *= 1 + (i.BannerBoost - 1) * 0.6;
                }
                if (Shutting(i)) sum *= 0.15;
                rb.Model[m] = sum;
                if (m == ADS) rb.Ads += sum; else { rb.Total += sum; rb.Whale += sum * w; rb.Payers += players * md.Conv[k]; }
            }
            if (i.Mon[VIP] > 0 && i.VipLegacy > 0)
            {
                rb.Vip = i.VipLegacy * 0.3 * Models[VIP].Spend[i.Mon[VIP]] * cpi * (Shutting(i) ? 0.15 : 1);
                rb.Total += rb.Vip; rb.Model[VIP] += rb.Vip; rb.Payers += i.VipLegacy * 0.3;
            }
            rb.Payers = Math.Min(rb.Payers, players * 0.2);
            if (i.CreatorCodes && G.Year >= 2018) rb.Codes = rb.Total * CodeUse(g) * 0.05;
            return rb;
        }

        static void Revenue(gameScript g, F2pInfo i, double s01)
        {
            var rb = Calc(g, i, g.abonnements, s01);
            double gross = rb.Total + rb.Ads;
            if (gross <= 0) { i.LastRev = i.LastAds = i.LastPayers = i.LastWhaleShare = 0; i.RevHist.Add(0); if (i.RevHist.Count > 156) i.RevHist.RemoveAt(0); return; }
            double cz = gross > 0 ? rb.China / gross : 0;
            double iap = rb.Total * (1 - cz), ads = rb.Ads * (1 - cz);
            G.EarnGame(iap, 8, "f2p.iap");
            G.EarnGame(ads, 8, "f2p.ads");
            long net = (long)Math.Round(iap + ads);
            g.umsatzTotal += net; g.umsatzInApp += net;
            try { g.inAppPurchaseWeek = (int)Math.Min(int.MaxValue, rb.Payers); } catch { }
            try { g.PayGewinnbeteiligung(net); } catch { }
            if (rb.Codes > 0) { G.PayGame(rb.Codes, 12, "f2p.codes"); i.CodePaid += rb.Codes; }
            i.LastRev = iap; i.LastAds = ads; i.LastPayers = rb.Payers; i.LastWhaleShare = rb.Total > 0 ? rb.Whale / rb.Total : 0; i.LastCodes = rb.Codes; i.LastChina = rb.China;
            i.RevTotal += iap; i.AdsTotal += ads;
            i.RevHist.Add((float)(iap + ads)); if (i.RevHist.Count > 156) i.RevHist.RemoveAt(0);
        }

        // ===================================================================== Pflege (Live-Team, Updates)
        static readonly double[] JobRevShare = { 0.12, 0.2, 0.18, 0.12 };
        /// <summary>Live-Team-Kosten: wie beim MMO nach den Entwicklungskosten, bei großen Spielen nach dem Umsatz (größeres Team).</summary>
        public static double JobCost(gameScript g, int k)
        {
            var i = Find(g.myID);
            double byRev = i != null ? (i.LastRev + i.LastAds) * MmoCare.JobWeeks(g, k) * JobRevShare[k] : 0;
            return Math.Round(Math.Max(MmoCare.JobCost(g, k), byRev) / 100) * 100;
        }

        public static string StartJob(gameScript g, int k)
        {
            if (!Applies(g) || !g.isOnMarket) return Loc.T("Nur für eigene F2P-Spiele im Handel.", "Only for own F2P games on sale.");
            var i = Info(g);
            if (Shutting(i)) return Loc.T("Das Spiel wird abgeschaltet.", "The game is being shut down.");
            if (i.JobKind >= 0) return Loc.T("Das Live-Team arbeitet schon an etwas.", "The live team is already working on something.");
            double c = JobCost(g, k);
            if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.Pay(c, Book.UpdateProjects, "f2p.patch");
            try { g.costs_updates += (long)c; } catch { }
            i.JobKind = k; i.JobStart = G.Now; i.JobDue = G.Now + MmoCare.JobWeeks(g, k); i.JobCost = c;
            Log(i, Loc.T($"{MmoCare.JobName(k)} begonnen ({G.MoneyShort(c)})", $"{MmoCare.JobName(k)} started ({G.MoneyShort(c)})"));
            return null;
        }

        static void FinishJob(gameScript g, F2pInfo i)
        {
            var j = MmoCare.Jobs[i.JobKind];
            i.Content = Math.Min(100, i.Content + j.Content);
            i.Tech = Math.Min(100, i.Tech + j.Tech);
            float interest = i.JobKind == 1 ? 12 : i.JobKind == 3 ? 5 : i.JobKind == 2 ? 6 : 3;
            try { g.AddF2PInteresse(interest); } catch { }
            if (j.Content > 0) i.BannerStreak = 0;
            if (i.JobKind == 3) i.EventUntil = G.Now + 6;
            else { i.PatchCount++; i.LastPatchWeek = G.Now; }
            if (i.JobKind == 1) try { g.AddHype(6); } catch { }
            Log(i, Loc.T($"{MmoCare.JobName(i.JobKind)} ist live", $"{MmoCare.JobName(i.JobKind)} is live"));
            News.Add(Loc.T($"„{g.GetNameSimple()}“: {MmoCare.JobName(i.JobKind)} ist live.", $"\"{g.GetNameSimple()}\": {MmoCare.JobName(i.JobKind)} is live."), News.Own, G.PlayerId);
            i.JobKind = -1; i.JobDue = -1;
        }

        /// <summary>F2P-Update des Spiels (taskF2PUpdate.Complete): neuer Inhalt.</summary>
        public static void OnF2pUpdate(gameScript g, int devCosts, float quality)
        {
            if (!Applies(g)) return;
            var i = Info(g);
            double rel = devCosts / MmoCare.DevBase(g);
            double content = G.Clamp(quality * 0.6, 3, 14);
            double tech = G.Clamp(rel * 200, 3, 15);
            i.Content = Math.Min(100, i.Content + content);
            i.Tech = Math.Min(100, i.Tech + tech);
            i.BannerStreak = 0;
            i.PatchCount++; i.LastPatchWeek = G.Now;
            Log(i, Loc.T($"F2P-Update fertig: Inhalt +{content:0}, Zustand +{tech:0}", $"F2P update done: content +{content:0}, state +{tech:0}"));
        }

        /// <summary>Normales Update (taskUpdate.Complete) eines F2P-Spiels: vor allem Fehler und Technik.</summary>
        public static void OnUpdate(gameScript g, int devCosts, int gameplay, int other, int bugs)
        {
            if (!Applies(g)) return;
            var i = Info(g);
            double rel = devCosts / MmoCare.DevBase(g);
            double tech = G.Clamp(rel * 300, 4, 30) + Math.Min(6, bugs / 20.0);
            double gpShare = gameplay / Math.Max(1.0, gameplay + other);
            double content = G.Clamp(rel * 80 * gpShare, 0, 10);
            i.Tech = Math.Min(100, i.Tech + tech);
            i.Content = Math.Min(100, i.Content + content);
            if (content >= 3) i.BannerStreak = 0;
            i.PatchCount++; i.LastPatchWeek = G.Now;
            Log(i, Loc.T($"Update fertig: Zustand +{tech:0}, Inhalt +{content:0}", $"Update done: state +{tech:0}, content +{content:0}"));
        }

        // ===================================================================== Monetarisierung ändern
        public static string SetLevel(gameScript g, int m, int k)
        {
            if (!Applies(g)) return Loc.T("Nicht verfügbar.", "Not available.");
            var i = Info(g);
            k = G.Clamp(k, 0, 3);
            if (k > 0 && !Avail(m, g)) return Loc.T($"Gibt es erst ab {FromYear(m, g)}.", $"Only available from {FromYear(m, g)}.");
            int old = i.Mon[m];
            if (old == k) return null;
            i.Mon[m] = k;
            if (g.isOnMarket && g.weeksOnMarket > 2)
            {
                string n = g.GetNameSimple();
                if ((m == LOOT || m == P2W) && k <= old - 2 && i.LastWhaleShare > 0.4)
                {
                    i.WhaleExodusUntil = Math.Max(i.WhaleExodusUntil, G.Now + 8);
                    AddRuf(1);
                    News.Add(Loc.T($"„{n}“ entschärft die Monetarisierung – die Community feiert, große Zahler fühlen sich um ihre Käufe betrogen.", $"\"{n}\" tones down its monetization – the community cheers, big spenders feel their purchases were devalued."), News.Own, G.PlayerId);
                    Log(i, Loc.T($"{ModelName(m)} auf {LevelName(k)} gesenkt – große Zahler verärgert", $"{ModelName(m)} lowered to {LevelName(k)} – big spenders upset"));
                }
                else if ((m == LOOT || m == P2W || m == BOOST) && k >= old + 2 || (m == P2W && old == 0 && k > 0))
                {
                    i.BacklashUntil = Math.Max(i.BacklashUntil, G.Now + 6);
                    AddRuf(-2);
                    try { Reviews.Bomb(g, 10, 6, Loc.T("nachträglicher Monetarisierung", "added monetization")); } catch { }
                    Log(i, Loc.T($"{ModelName(m)} nachträglich auf {LevelName(k)} – Aufschrei", $"{ModelName(m)} raised to {LevelName(k)} after launch – outcry"));
                }
                else Log(i, Loc.T($"{ModelName(m)}: {LevelName(k)}", $"{ModelName(m)}: {LevelName(k)}"));
            }
            return null;
        }

        public static string SetKidSafe(gameScript g, bool on)
        {
            var i = Info(g);
            if (on == i.KidSafe) return null;
            if (on)
            {
                if (G.Year < 2011) return Loc.T("Kinderschutz für Käufe gibt es ab 2011.", "Purchase controls for children exist from 2011.");
                double c = Math.Round(40000 * Econ.Cpi() / Econ.Cpi(2015) / 100) * 100;
                if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
                G.Pay(c, Book.UpdateProjects, "f2p.kidsafe");
                Log(i, Loc.T($"Kinderschutz eingebaut ({G.MoneyShort(c)})", $"Child purchase controls added ({G.MoneyShort(c)})"));
            }
            i.KidSafe = on;
            return null;
        }

        public static string SetPity(gameScript g, bool on)
        {
            var i = Info(g);
            if (on && G.Year < 2014) return Loc.T("Eine Garantie nach x Ziehungen („Pity“) gibt es ab 2014.", "A guarantee after x pulls (\"pity\") exists from 2014.");
            i.Pity = on;
            return null;
        }

        // ===================================================================== Spieler kaufen
        /// <summary>Kosten pro Installation (nominal).</summary>
        public static double CostPerInstall(gameScript g, F2pInfo i)
        {
            double y = G.YearF;
            int kind = KindOf(g);
            double c;
            if (kind == Magazines.MOB)
            {
                c = y < 2008 ? 2.0 : Pw(y, new[] { 2008.0, 2010, 2012, 2014, 2016, 2018, 2021.3, 2021.7, 2025 }, new[] { 0.35, 0.6, 1.0, 1.6, 2.0, 2.4, 2.6, 3.4, 3.8 });
                if (y > 2025) c *= Econ.Cpi() / Econ.Cpi(2025);
            }
            else
            {
                c = Pw(y, new[] { 1998.0, 2005, 2010, 2015, 2020, 2025 }, new[] { 2.5, 1.5, 1.6, 2.5, 3.0, 3.5 });
                if (y > 2025) c *= Econ.Cpi() / Econ.Cpi(2025);
                if (kind == Magazines.CON) c *= 1.4;
            }
            c *= i.UaTarget == 1 ? 1.7 : i.UaTarget == 2 ? 0.45 : 1.0;
            c /= G.Clamp(g.reviewTotal / 75.0, 0.6, 1.2);
            return c;
        }
        public static double UaValue(int target) => target == 1 ? 1.45 : target == 2 ? 0.45 : 1.0;
        public static bool UaPossible(gameScript g) => G.Year >= (KindOf(g) == Magazines.MOB ? 2008 : 1998);

        public static double UaInstalls(gameScript g, F2pInfo i, double budget, double a0, double downloads)
        {
            if (budget <= 0 || !UaPossible(g)) return 0;
            double raw = budget / CostPerInstall(g, i);
            double k = Math.Max(15000, a0 * 0.08 + downloads);
            return raw / (1 + raw / k);
        }

        /// <summary>Spielerwert (Umsatz je gekauftem Spieler über seine Lebenszeit), Schätzung.</summary>
        public static double Ltv(gameScript g, F2pInfo i)
        {
            double a = Math.Max(1, g.abonnements);
            double arpu = (i.LastRev + i.LastAds) / a / Math.Max(0.3, i.PlayerValue);
            double rate = i.LastChurn > 0 ? i.LastChurn / a : 0.02;
            double r1 = i.LastR1 > 0 ? i.LastR1 : 0.25;
            return arpu * UaValue(i.UaTarget) * r1 / Math.Max(0.006, rate);
        }

        // ===================================================================== Server-Regionen, China
        public static bool ChinaPossible(gameScript g, out string why)
        {
            why = null;
            if (G.Year < 2001) { why = Loc.T("Ausländische Onlinespiele gibt es in China erst ab etwa 2001 über lokale Betreiber.", "Foreign online games only reach China from about 2001 via local operators."); return false; }
            if (G.YearF >= 2018.2 && G.Year == 2018) { why = Loc.T("China genehmigt 2018 keine neuen Spiele (Lizenzstopp).", "China approves no new games in 2018 (license freeze)."); return false; }
            if (g.usk >= 4) { why = Loc.T("Die Inhalte würden in China nicht genehmigt (Altersfreigabe zu hoch).", "The content would not be approved in China (age rating too high)."); return false; }
            return true;
        }

        public static string SetChina(gameScript g, bool on)
        {
            var i = Info(g);
            if (on == i.ChinaPartner) return null;
            if (on)
            {
                if (!ChinaPossible(g, out string why)) return why;
                double c = Math.Round(MmoCare.DevBase(g) * 0.02 / 100) * 100;
                if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
                G.Pay(c, Book.Fees, "f2p.china");
                i.ChinaPartner = true; i.ChinaStart = G.Now + 12;
                Log(i, Loc.T($"China-Partner gefunden – Genehmigung läuft bis {G.MonthYear(i.ChinaStart)}", $"China partner found – approval until {G.MonthYear(i.ChinaStart)}"));
            }
            else { i.ChinaPartner = false; i.ChinaStart = -1; Log(i, Loc.T("China-Partnerschaft beendet", "China partnership ended")); }
            return null;
        }

        public static double ServerCostMonth(gameScript g, F2pInfo i, out double eu, out double asia)
        {
            var d = PlayerDist(g, i, out _);
            double a = g.abonnements, cpi = Econ.Cpi() / Econ.Cpi(2015);
            double euSh = 0.25 * d[Localization.EN]; for (int l = 0; l < Localization.N; l++) if (EuLang(l)) euSh += d[l];
            double asSh = d[Localization.JA] + d[Localization.KO];
            eu = i.SrvEU ? (6000 + a * euSh * 0.015) * cpi : 0;
            asia = i.SrvAsia ? (9000 + a * asSh * 0.015) * cpi : 0;
            return eu + asia;
        }

        // ===================================================================== Creator-Codes
        public static double StreamHours(gameScript g) { try { return Streamers.HoursOf(g.myID); } catch { return 0; } }
        public static double CodeUse(gameScript g) => G.Clamp(0.05 + 0.25 * Math.Log10(1 + StreamHours(g) / 20000.0), 0.05, 0.35);
        public static bool CodesOn(gameScript g) { var i = Applies(g) ? Find(g.myID) : null; return i != null && i.CreatorCodes && G.Year >= 2018; }
        public static double CreatorAttraction(gameScript g) => CodesOn(g) ? 1.5 : 1.0;

        // ===================================================================== Banner und Kollaborationen
        public class Partner { public int Kind; public string Name; public double Fee, Boost; public int Id = -1; }

        public static List<Partner> CollabPartners(gameScript g)
        {
            var l = new List<Partner>();
            double db = MmoCare.DevBase(g);
            try
            {
                foreach (var ip in Adaptations.MyIps().Where(x => x.mainIP != g.mainIP).OrderByDescending(x => x.reviewTotal).Take(6))
                    l.Add(new Partner { Kind = 0, Id = ip.myID, Name = Loc.T("Eigene Marke: ", "Own brand: ") + ip.GetNameSimple(), Fee = 0, Boost = 1.45 + G.Clamp((ip.reviewTotal - 70) / 100.0, 0, 0.2) });
            }
            catch { }
            try
            {
                foreach (var a in Adaptations.All.Where(x => x.Status == 2).OrderByDescending(x => x.ReleaseWeek).Take(4))
                    l.Add(new Partner { Kind = 1, Id = a.Id, Name = Loc.T("Film/Serie: ", "Film/series: ") + a.Title, Fee = 0, Boost = 1.55 });
            }
            catch { }
            try
            {
                foreach (var lg in RealLeagues.All.Where(x => !x.IsUnion && SportLicenses.MineIn(x) != null).Take(4))
                    l.Add(new Partner { Kind = 2, Name = Loc.T("Sportlizenz: ", "Sports license: ") + lg.NameIn(G.Year), Fee = 0, Boost = 1.4 + lg.Prestige / 50.0 });
            }
            catch { }
            l.Add(new Partner { Kind = 3, Name = Loc.T("Fremde Marke (Lizenz)", "Third-party brand (license)"), Fee = Math.Round(db * 0.04 / 100) * 100, Boost = 1.8 });
            return l;
        }

        public static double BannerCost(gameScript g, int kind) => Math.Round(MmoCare.DevBase(g) * (kind == 0 ? 0.01 : 0.03) / 100) * 100;
        public static double BannerFatigue(F2pInfo i) => G.Clamp(i.BannerStreak / 3.0, 0, 1);

        public static bool CanBanner(gameScript g, int kind, out string why)
        {
            why = null;
            var i = Info(g);
            if (!g.isOnMarket) { why = Loc.T("Erst nach dem Release.", "Only after release."); return false; }
            if (Shutting(i)) { why = Loc.T("Das Spiel wird abgeschaltet.", "The game is being shut down."); return false; }
            if (i.BannerKind >= 0) { why = Loc.T("Es läuft schon ein Banner.", "A banner is already running."); return false; }
            if (kind == 0 && i.Mon[LOOT] == 0 && i.Mon[COS] == 0) { why = Loc.T("Braucht Lootboxen/Gacha oder Kosmetik.", "Needs loot boxes/gacha or cosmetics."); return false; }
            if (kind == 1 && G.Year < 2005) { why = Loc.T("Kollaborationen gibt es ab 2005.", "Collaborations exist from 2005."); return false; }
            return true;
        }

        public static string StartBanner(gameScript g, int kind, Partner p)
        {
            if (!Applies(g)) return Loc.T("Nicht verfügbar.", "Not available.");
            if (!CanBanner(g, kind, out string why)) return why;
            var i = Info(g);
            double c = BannerCost(g, kind) + (kind == 1 && p != null ? p.Fee : 0);
            if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.Pay(c, Book.UpdateProjects, kind == 0 ? "f2p.banner" : "f2p.collab");
            double f = BannerFatigue(i);
            double baseBoost = kind == 0 ? (i.Mon[LOOT] > 0 ? 1.45 : 1.3) : p?.Boost ?? 1.5;
            i.BannerKind = kind; i.BannerPartner = p?.Kind ?? -1;
            i.BannerStart = G.Now; i.BannerLive = G.Now + (kind == 0 ? 2 : 6); i.BannerEnd = i.BannerLive + (kind == 0 ? 3 : 4) - 1;
            i.BannerBoost = 1 + (baseBoost - 1) * (1 - 0.6 * f);
            i.BannerName = kind == 0 ? (i.Mon[LOOT] > 0 ? Loc.T("Limitiertes Gacha-Banner", "Limited gacha banner") : Loc.T("Limitierter Shop", "Limited shop")) : p?.Name ?? "";
            i.BannerStreak++;
            if (kind == 0) i.BannerCount++; else i.CollabCount++;
            Log(i, Loc.T($"{i.BannerName} geplant: live {G.MonthYear(i.BannerLive)} ({G.MoneyShort(c)}, Müdigkeit {f * 100:0} %)", $"{i.BannerName} planned: live {G.MonthYear(i.BannerLive)} ({G.MoneyShort(c)}, fatigue {f * 100:0}%)"));
            return null;
        }

        // ===================================================================== Abschalten
        public static string Announce(gameScript g, int weeks, bool refund, bool offline)
        {
            if (!Applies(g) || !g.isOnMarket) return Loc.T("Nicht verfügbar.", "Not available.");
            var i = Info(g);
            if (Shutting(i)) return Loc.T("Das Abschalten ist schon angekündigt.", "The shutdown is already announced.");
            if (offline)
            {
                double c = Math.Round(MmoCare.DevBase(g) * 0.05 / 100) * 100;
                if (!G.CanPay(c)) return Loc.T("Nicht genug Geld für die Offline-Version.", "Not enough money for the offline version.");
                G.Pay(c, Book.UpdateProjects, "f2p.offline");
            }
            i.ShutdownWeek = G.Now + Math.Max(0, weeks);
            i.Refund = refund; i.Offline = offline; i.Silent = weeks == 0;
            i.UaBudget = 0;
            string n = g.GetNameSimple();
            if (weeks == 0) { Finish(g, i); return null; }
            if (weeks >= 12) AddRuf(1);
            News.Add(Loc.T($"„{n}“ wird am {G.DateOf(i.ShutdownWeek)} abgeschaltet. Der Shop schließt ab sofort.", $"\"{n}\" will shut down on {G.DateOf(i.ShutdownWeek)}. The shop closes now."), News.Own, G.PlayerId, true);
            Log(i, Loc.T($"Abschaltung angekündigt für {G.DateOf(i.ShutdownWeek)}", $"Shutdown announced for {G.DateOf(i.ShutdownWeek)}"));
            return null;
        }

        static void Finish(gameScript g, F2pInfo i)
        {
            string n = g.GetNameSimple();
            double recent = i.RevHist.Count > 0 ? i.RevHist.Skip(Math.Max(0, i.RevHist.Count - 16)).Take(8).Sum() : 0;
            var d = PlayerDist(g, i, out _);
            if (i.Refund)
            {
                double c = recent * 0.3;
                if (c > 0) G.Pay(c, Book.MiscExpense, "f2p.refund");
                AddRuf(3);
            }
            else if (d[Localization.JA] > 0.03 && G.Year >= 2010)
            {
                double fine = recent * d[Localization.JA] * 0.5 + 20000 * Econ.Cpi() / Econ.Cpi(2015);
                G.Pay(fine, Book.Legal, "f2p.jpfine");
                AddRuf(-4);
                News.Add(Loc.T($"Japan: Für „{n}“ muss nicht verbrauchte Spielwährung erstattet werden – dazu kommt ein Bußgeld ({G.MoneyShort(fine)}).", $"Japan: unused currency in \"{n}\" must be refunded – plus a fine ({G.MoneyShort(fine)})."), News.Own, G.PlayerId);
            }
            if (i.Offline)
            {
                AddRuf(5);
                try { G.M.AddFans((int)Math.Min(200000, g.abonnements / 20), g.maingenre); } catch { }
                News.Add(Loc.T($"„{n}“ lebt als Offline-Version weiter – die Fans danken es dir.", $"\"{n}\" lives on as an offline version – the fans thank you."), News.Own, G.PlayerId, true);
            }
            if (i.Silent)
            {
                AddRuf(-8);
                News.Add(Loc.T($"„{n}“ wurde über Nacht abgeschaltet – Spieler beklagen verlorene Käufe.", $"\"{n}\" was shut down overnight – players lament lost purchases."), News.Own, G.PlayerId, true);
            }
            else News.Add(Loc.T($"„{n}“ ist abgeschaltet.", $"\"{n}\" has been shut down."), News.Own, G.PlayerId);
            Log(i, Loc.T("Abgeschaltet", "Shut down"));
            LogFirm(Loc.T($"„{n}“ abgeschaltet{(i.Refund ? ", Spielwährung erstattet" : "")}{(i.Offline ? ", Offline-Version" : "")}", $"\"{n}\" shut down{(i.Refund ? ", currency refunded" : "")}{(i.Offline ? ", offline version" : "")}"));
            i.ShutDone = true;
            try { g.abonnements = 0; g.RemoveFromMarket(); } catch (Exception e) { Plugin.Err("F2p.Shutdown", e); }
        }

        // ===================================================================== MMO → F2P
        public static string ConvertVerdict(gameScript mmo, out int grade)
        {
            grade = 1;
            if (!mmo || mmo.bestAbonnements <= 0) return "";
            double q = mmo.abonnements / (double)Math.Max(1, mmo.bestAbonnements);
            if (G.Year < 2005) { grade = 0; return Loc.T("F2P ist noch Nische – eine Umstellung brächte wenig.", "F2P is still niche – converting would bring little."); }
            if (q > 0.6) { grade = 0; return Loc.T($"Zu früh: Das MMO hat noch {q * 100:0} % seines Rekords. Du verschenkst Abo-Geld und verärgerst treue Abonnenten.", $"Too early: the MMO still has {q * 100:0}% of its peak. You'd give away subscription money and upset loyal subscribers."); }
            if (q >= 0.2) { grade = 2; return Loc.T($"Guter Zeitpunkt: {q * 100:0} % des Rekords – viele frühere Spieler würden zurückkommen.", $"Good timing: {q * 100:0}% of the peak – many former players would return."); }
            grade = 1; return Loc.T($"Spät: nur noch {q * 100:0} % des Rekords – die meisten früheren Spieler sind weitergezogen.", $"Late: only {q * 100:0}% of the peak left – most former players have moved on.");
        }

        public static void OnConverted(gameScript old, long oldAbos, long oldBest, long oldSells, gameScript neu)
        {
            if (!On || !neu || !old) return;
            var mi = MmoCare.Find(old.myID);
            double sat = mi != null ? MmoCare.Sat(mi) / 100.0 : 0.6;
            double q = oldAbos / (double)Math.Max(1, oldBest);
            double lapsed = Math.Max(0, oldSells - oldAbos);
            double share; string verdict;
            if (q > 0.6) { share = 0.10; verdict = Loc.T("zu früh", "too early"); AddRuf(-2); }
            else if (q >= 0.2) { share = 0.28; verdict = Loc.T("guter Zeitpunkt", "good timing"); }
            else { share = 0.08 + 0.2 * q; verdict = Loc.T("spät", "late"); }
            if (G.Year < 2008) share *= 0.5;
            double surge = lapsed * share * (0.5 + sat);
            neu.sellsTotal = Math.Max(neu.sellsTotal, oldSells);
            neu.abonnements = Math.Min(neu.sellsTotal, neu.abonnements + (long)surge);
            if (neu.bestAbonnements < neu.abonnements) neu.bestAbonnements = neu.abonnements;
            var ni = Info(neu);
            if (mi != null) { ni.Content = Math.Max(40, mi.Content); ni.Tech = mi.Tech; }
            ni.FromMmo = old.myID;
            ni.VipLegacy = oldAbos;
            if (Avail(VIP, neu)) ni.Mon[VIP] = Math.Max(ni.Mon[VIP], 2);
            if (Avail(COS, neu)) ni.Mon[COS] = Math.Max(ni.Mon[COS], 2);
            Log(ni, Loc.T($"Aus dem MMO umgestellt ({verdict}): {G.Num(surge)} frühere Spieler kommen zurück, {G.Num(oldAbos)} Abonnenten werden VIPs", $"Converted from the MMO ({verdict}): {G.Num(surge)} former players return, {G.Num(oldAbos)} subscribers become VIPs"));
            News.Add(Loc.T($"„{neu.GetNameSimple()}“ ist jetzt Free-to-Play ({verdict}): {G.Num(surge)} frühere Spieler kehren zurück.", $"\"{neu.GetNameSimple()}\" is now free-to-play ({verdict}): {G.Num(surge)} former players return."), News.Own, G.PlayerId, true);
            LogFirm(Loc.T($"„{neu.GetNameSimple()}“ auf F2P umgestellt ({verdict})", $"\"{neu.GetNameSimple()}\" converted to F2P ({verdict})"));
        }

        // ===================================================================== Nachfrage
        public static void ContributeDemand()
        {
            if (!On) return;
            foreach (var g in G.AllGames)
            {
                if (g.gameTyp != 2 || !g.isOnMarket) continue;
                double era = EraFactor(g, out _);
                if (Math.Abs(era - 1) > 0.005) Macro.Mul(g.myID, era, Loc.T("F2P-Markt", "F2P market"));
                if (!Applies(g)) continue;
                var i = Info(g);
                if (Shutting(i)) { Macro.Mul(g.myID, 0.05, Loc.T("Abschaltung", "shutdown")); continue; }
                double anger = Anger(g, i);
                double f = (1 - 0.25 * anger / 100) * (1 + Ruf / 600);
                if (Math.Abs(f - 1) > 0.005) Macro.Mul(g.myID, f, Loc.T("Monetarisierung & Ruf", "monetization & reputation"));
                if (BannerLiveNow(i) && i.BannerKind == 1) Macro.Mul(g.myID, 1.4, Loc.T("Kollaboration", "collaboration"));
                if (CodesOn(g)) { double h = StreamHours(g); if (h > 0) Macro.Mul(g.myID, 1 + 0.08 * Math.Log10(1 + h / 50000.0), Loc.T("Creator-Codes", "creator codes")); }
            }
            if (Ruf < -40)
                foreach (var g in G.AllGames)
                {
                    if (!g.isOnMarket || g.gameTyp == 2 || !g.IsMyGame()) continue;
                    bool iap = false; try { iap = g.inAppPurchase != null && g.inAppPurchase.Any(x => x); } catch { }
                    if (iap) Macro.Mul(g.myID, 0.97, Loc.T("Ruf als Abzocker", "rip-off reputation"));
                }
        }

        // ===================================================================== Wöchentlich, monatlich
        public static void Weekly()
        {
            if (!On) return;
            foreach (var g in MyF2ps().ToList())
            {
                var i = Info(g);
                if (i.ShutDone) continue;
                if (Shutting(i) && G.Now >= i.ShutdownWeek && g.isOnMarket) { Finish(g, i); continue; }
                if (i.BannerKind >= 0)
                {
                    string n = g.GetNameSimple();
                    if (G.Now == i.BannerLive)
                    {
                        News.Add(Loc.T($"„{n}“: {i.BannerName} ist live.", $"\"{n}\": {i.BannerName} is live."), News.Own, G.PlayerId);
                        if (i.BannerKind == 1) try { g.AddHype(10); } catch { }
                        if (i.BannerStreak >= 4)
                        {
                            i.BacklashUntil = Math.Max(i.BacklashUntil, G.Now + 8);
                            AddRuf(-3);
                            try { Reviews.Bomb(g, 8, 6, Loc.T("Banner ohne neue Inhalte", "banners without new content")); } catch { }
                            News.Add(Loc.T($"„{n}“ als Melkkuh beschimpft: Banner auf Banner, aber keine kostenlosen Inhalte.", $"\"{n}\" called a cash cow: banner after banner but no free content."), News.Own, G.PlayerId, true);
                            Log(i, Loc.T("Melkkuh-Vorwurf", "cash-cow backlash"));
                        }
                    }
                    if (G.Now > i.BannerEnd) { i.BannerKind = -1; i.BannerPartner = -1; }
                }
            }
        }

        public static void Monthly()
        {
            if (!On) return;
            // Ruf: Ärger der eigenen F2P-Spiele, gewichtet nach Spielern
            var live = MyF2ps().Where(g => g.isOnMarket && !Info(g).ShutDone).ToList();
            double wa = 0, wp = 0;
            foreach (var g in live) { double a = Math.Max(1, g.abonnements); wa += Anger(g, Info(g)) * a; wp += a; }
            double target = wp > 0 ? 40 - 1.1 * (wa / wp) : 20;
            S.Ruf = G.Clamp(S.Ruf + (target - S.Ruf) * (wp > 0 ? 0.08 : 0.03), -100, 100);
            S.RufHist.Add((float)S.Ruf); if (S.RufHist.Count > 240) S.RufHist.RemoveAt(0);

            // Gesetze
            foreach (var law in Laws)
            {
                if (G.YearF < law.Year || S.Seen.Contains(law.Key)) continue;
                S.Seen.Add(law.Key);
                bool affected = live.Any(g => { var i = Info(g); return law.Key.StartsWith("cn") ? i.ChinaPartner : law.Key == "jp2012" ? i.Mon[LOOT] >= 2 : i.Mon[LOOT] > 0 || law.Key == "us2022"; });
                LogFirm(Loc.De ? law.Name : law.NameEn);
                if (affected) News.Add((Loc.De ? law.Name : law.NameEn) + ": " + (Loc.De ? law.Text : law.TextEn), News.Own, G.PlayerId, true);
            }

            foreach (var g in live)
            {
                var i = Info(g);
                string n = g.GetNameSimple();
                // Wale: Power-Creep-Streit
                if (i.LastWhaleShare > 0.45 && G.Now - i.LastWhaleEvent > 48 && i.WhaleExodusUntil < G.Now && G.Chance(0.004 + 0.06 * (i.LastWhaleShare - 0.45)))
                {
                    i.LastWhaleEvent = G.Now; i.WhaleExodusUntil = G.Now + 16;
                    double comp = Math.Round((i.LastRev + i.LastAds) * 2 / 1000) * 1000;
                    var dc = Decisions.Push("f2p_whale", Loc.T($"Große Zahler verärgert: {n}", $"Big spenders upset: {n}"),
                        Loc.T($"Neue Inhalte in „{n}“ haben teure Käufe entwertet. Die großen Zahler – sie bringen {i.LastWhaleShare * 100:0} % deines Umsatzes – drohen zu gehen. Du kannst sie mit Spielwährung entschädigen ({G.MoneyShort(comp)} entgangener Umsatz) oder es aussitzen.",
                              $"New content in \"{n}\" devalued expensive purchases. The big spenders – {i.LastWhaleShare * 100:0}% of your revenue – threaten to leave. You can compensate them with currency ({G.MoneyShort(comp)} lost revenue) or sit it out."),
                        Loc.T("Entschädigen", "Compensate"), Loc.T("Aussitzen", "Sit it out"));
                    if (dc != null) { dc.A = g.myID; dc.X = comp; dc.ExpireWeek = G.Now + 3; }
                    Log(i, Loc.T("Power-Creep-Streit mit großen Zahlern", "power creep dispute with big spenders"));
                }
                // Käufe von Kindern
                if (G.Year >= 2011 && G.Now - i.LastKidEvent > 48)
                {
                    double agg = (i.Mon[LOOT] + i.Mon[BOOST] + i.Mon[P2W]) / 9.0;
                    double youth = g.gameZielgruppe == 0 ? 2 : g.gameZielgruppe == 1 || g.gameZielgruppe == 4 ? 1.3 : 0.6;
                    double p = 0.008 * agg * youth * (i.KidSafe ? 0.4 : 1) * (LawIn("us2022") ? 1.5 : 1);
                    if (agg > 0 && G.Chance(p))
                    {
                        i.LastKidEvent = G.Now;
                        double cost = (i.LastRev + i.LastAds) * G.Rand(4, 10) * (LawIn("us2022") ? 1.5 : 1);
                        G.Pay(cost, Book.Legal, "f2p.kids");
                        AddRuf(-4);
                        string who = LawIn("us2022") ? Loc.T("Die Handelsaufsicht", "The trade regulator") : Loc.T("Eltern", "Parents");
                        News.Add(Loc.T($"{who} gehen gegen „{n}“ vor: Kinder haben ohne Erlaubnis eingekauft. Erstattungen und Vergleich kosten {G.MoneyShort(cost)}.", $"{who} take action against \"{n}\": children made purchases without permission. Refunds and settlement cost {G.MoneyShort(cost)}."), News.Own, G.PlayerId, true);
                        Log(i, Loc.T($"Kinderkäufe: {G.MoneyShort(cost)} Erstattungen", $"children's purchases: {G.MoneyShort(cost)} refunds"));
                    }
                }
                // Store-Featuring
                if (G.Now - i.FeaturedLast > 24 && !Shutting(i))
                {
                    int kind = KindOf(g);
                    bool store = kind == Magazines.MOB ? G.Year >= 2008 : kind == Magazines.PC ? G.Year >= 2011 : G.Year >= 2013;
                    double p = 0.02 + 0.08 * G.Clamp((g.reviewTotal - 70) / 25.0, 0, 1) + (i.LastPatchWeek >= G.Now - 8 ? 0.04 : 0) + (BannerLiveNow(i) ? 0.03 : 0);
                    if (store && G.Chance(p))
                    {
                        i.FeaturedLast = G.Now; i.FeaturedUntil = G.Now + 1;
                        try { g.AddHype(10); } catch { }
                        string where = kind == Magazines.MOB ? (G.Year < 2012 ? "App Store" : Loc.T("App Store und Google Play", "App Store and Google Play")) : kind == Magazines.PC ? "Steam" : Loc.T("den Konsolen-Stores", "the console stores");
                        News.Add(Loc.T($"„{n}“ ist „Spiel der Woche“ in {where}!", $"\"{n}\" is \"Game of the Week\" on {where}!"), News.Own, G.PlayerId, true);
                        Log(i, Loc.T($"Featuring in {where}", $"featured on {where}"));
                    }
                }
                // Server-Regionen
                double sc = ServerCostMonth(g, i, out _, out _);
                if (sc > 0) { G.Pay(sc, Book.Hosting, "f2p.servers"); i.ServerPaid += sc; }
            }
        }

        static void OnWhale(Decision dc, int opt)
        {
            var g = G.Game(dc.A); if (!g || S == null) return;
            var i = Info(g);
            if (opt == 0)
            {
                if (dc.X > 0) G.Pay(dc.X, Book.MiscExpense, "f2p.whale");
                i.WhaleExodusUntil = G.Now + 6;
                AddRuf(2);
                Log(i, Loc.T("Große Zahler entschädigt", "big spenders compensated"));
            }
            else { AddRuf(-1); Log(i, Loc.T("Streit mit großen Zahlern ausgesessen", "sat out the dispute with big spenders")); }
        }

        public static void RegisterHandlers() { Decisions.Register("f2p_whale", OnWhale); }

        // ===================================================================== Meldungen
        public static IEnumerable<Reports.Alert> Alerts()
        {
            var l = new List<Reports.Alert>();
            if (!On) return l;
            foreach (var g in MyF2ps().Where(x => x.isOnMarket))
            {
                var i = Info(g); if (i.ShutDone) continue;
                string n = g.GetNameSimple();
                if (Shutting(i)) { l.Add(new Reports.Alert { Level = 0, Bar = "games", Link = "w:F2P:2", Text = Loc.T($"„{n}“ wird am {G.DateOf(i.ShutdownWeek)} abgeschaltet", $"\"{n}\" shuts down on {G.DateOf(i.ShutdownWeek)}") }); continue; }
                if (i.Content < 30 || i.Tech < 35)
                    l.Add(new Reports.Alert { Level = 2, Bar = "games", Link = "w:F2P:2", Text = Loc.T($"F2P „{n}“: {(i.Content < 30 ? "kaum noch Inhalt" : "schlechter Zustand")} – Spieler wandern ab", $"F2P \"{n}\": {(i.Content < 30 ? "running out of content" : "in bad shape")} – players are leaving") });
                if (i.WhaleExodusUntil >= G.Now)
                    l.Add(new Reports.Alert { Level = 1, Bar = "games", Link = "w:F2P:1", Text = Loc.T($"„{n}“: große Zahler halten sich zurück (bis {G.MonthYear(i.WhaleExodusUntil)})", $"\"{n}\": big spenders hold back (until {G.MonthYear(i.WhaleExodusUntil)})") });
                if (i.UaBudget > 0 && g.abonnements > 1000 && Ltv(g, i) < CostPerInstall(g, i) * 0.8)
                    l.Add(new Reports.Alert { Level = 1, Bar = "games", Link = "w:F2P:3", Text = Loc.T($"„{n}“: gekaufte Spieler bringen weniger ein, als sie kosten", $"\"{n}\": bought players earn less than they cost") });
                if (i.BannerStreak >= 3 && i.BannerKind < 0)
                    l.Add(new Reports.Alert { Level = 1, Bar = "games", Link = "w:F2P:2", Text = Loc.T($"„{n}“: erst kostenlose Inhalte, sonst gibt es beim nächsten Banner den Melkkuh-Vorwurf", $"\"{n}\": free content first, or the next banner triggers a cash-cow backlash") });
            }
            return l;
        }
    }
}
