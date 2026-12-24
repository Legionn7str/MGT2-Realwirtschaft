using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>Lokalisierung: T("Deutsch", "English").</summary>
    public static class Loc
    {
        public static bool De = true;
        public static string T(string de, string en) => De ? de : en;
        public static System.Globalization.CultureInfo Culture => System.Globalization.CultureInfo.GetCultureInfo(De ? "de-DE" : "en-US");

        public static void Detect()
        {
            string l = Cfg.Language.Value;
            if (l == "Deutsch") De = true;
            else if (l == "English") De = false;
            else De = G.Settings != null && G.Settings.language == 1;
        }
    }

    /// <summary>Buchungskategorien. 40-49 Ausgaben / 90-99 Einnahmen sind vom Spiel ungenutzt.</summary>
    public enum Book
    {
        // Halbleiter (Indizes, die das Spiel nicht nutzt)
        ChipCosts = 30,         // Wafer, Verpackung, Test, Spotmarkt
        ChipRnD = 31,           // Chip-Entwürfe
        FabOps = 32,            // Fixkosten eigener Fabriken
        FabDepreciation = 33,   // Abschreibung (nicht zahlungswirksam)
        ChipStaff = 34,         // Grundteam der Sparte
        ChipRoyalty = 35,       // x86-Lizenzgebühren
        ChipPenalty = 36,       // Lieferausfälle, Patentvergleiche
        ChipSales = 80,
        ChipLicenseIncome = 81,
        FoundryIncome = 82,
        ChipDeals = 83,         // Ausgliederung, Dividenden der Fabrik
        // Auslagerung (seit 1.4)
        OutsourceDev = 37,      // Grafik, Sound, Mocap, QA extern; Tochter-Hilfe; Vorschüsse an Fremdentwickler
        Hosting = 38,           // gemietete Server
        PartnerShare = 39,      // Tantiemen an Fremdentwickler, Live-Betrieb durch Partner
        IpIncome = 84,          // Lizenzgebühren und Tantiemen aus lizenzierten IPs
        OutsourceRefund = 85,   // Gutschriften (SLA, Rückerstattungen)
        StoreIncome = 86,       // Provisionen des eigenen PC-Stores (seit 1.5)
        Esports = 87,           // E-Sport: Sponsoren, Übertragungsrechte, Tickets, Lizenzen, Preisgelder (seit 1.6)
        Events = 88,            // Eigene Fan-Convention: Tickets, Merch, Sponsoren (seit 1.7)
        Taxes = 40,
        Fees = 41,
        PassLicenses = 42,
        RevenueSharePaid = 43,
        FundingCosts = 44,
        UpdateProjects = 45,
        MiscExpense = 46,
        Interest = 47,          // Anleihezinsen
        Severance = 48,         // Abfindungen
        Legal = 49,             // Anwälte, Vergleiche, Strafen
        DividendIncome = 91,
        RevenueShareIncome = 92,
        TaxRefund = 93,
        MiscIncome = 94,
        InterestIncome = 95,
        Subsidy = 96,           // Standortförderung
        Crowdfunding = 97,
        DealIncome = 98,        // Plattform-/Abo-Deals, Publishing-Vorschüsse, Firmenverkäufe
        LiveService = 99,       // Seasons, Battle Pass
    }

    /// <summary>Zugriff auf die Spielobjekte und Hilfsfunktionen.</summary>
    public static class G
    {
        public static mainScript M;
        public static GUI_Main Gui;
        public static games Games;
        public static textScript Txt;
        public static settingsScript Settings;
        public static genres Genres;
        public static themes Themes;
        public static gamepassScript Pass;
        public static sfxScript Sfx;
        public static GameObject Main;
        static float _nextFind;

        public static bool Ready => M && Gui && Games && Txt;

        public static bool InGame
        {
            get
            {
                if (!Ready) return false;
                try { return !Gui.IsStartMenuActive(); } catch { return false; }
            }
        }

        public static bool TryFind()
        {
            if (Ready) return true;
            if (Time.unscaledTime < _nextFind) return false;
            _nextFind = Time.unscaledTime + 1f;
            try
            {
                Main = GameObject.FindGameObjectWithTag("Main");
                if (!Main) return false;
                M = Main.GetComponent<mainScript>();
                Txt = Main.GetComponent<textScript>();
                Settings = Main.GetComponent<settingsScript>();
                Games = Main.GetComponent<games>();
                Genres = Main.GetComponent<genres>();
                Themes = Main.GetComponent<themes>();
                Pass = Main.GetComponent<gamepassScript>();
                var canvas = GameObject.Find("CanvasInGameMenu");
                if (canvas) Gui = canvas.GetComponent<GUI_Main>();
                var sfx = GameObject.Find("SFX");
                if (sfx) Sfx = sfx.GetComponent<sfxScript>();
                if (Ready) Loc.Detect();
                return Ready;
            }
            catch { return false; }
        }

        // ------------------------------------------------------------ Zeit
        public const int WeeksPerYear = 48;
        public static int Year => M ? M.year : 1976;
        public static int Month => M ? M.month : 1;
        /// <summary>Woche im Monat (1–4). Das Spiel zählt nach jedem Wochenwechsel 2–5 und setzt beim Monatswechsel auf 1.</summary>
        public static int Week => M ? Mathf.Clamp(M.week - 1, 1, 4) : 1;
        /// <summary>Absoluter Wochenindex (eindeutig pro Spielwoche).</summary>
        public static int Now => Year * 48 + (Month - 1) * 4 + (Week - 1);
        public static float YearF => Year + (Month - 1) / 12f + (Week - 1) / 48f;

        public static string DateOf(int absWeek)
        {
            int y = absWeek / 48; int r = absWeek % 48; int m = r / 4 + 1; int w = r % 4 + 1;
            return Loc.T($"{w}. Wo {MonthName(m)} {y}", $"Wk {w} {MonthName(m)} {y}");
        }
        public static string MonthYear(int absWeek)
        {
            int y = absWeek / 48; int m = (absWeek % 48) / 4 + 1;
            return MonthName(m) + " " + y;
        }
        public static string MonthName(int m)
        {
            string[] de = { "Jan", "Feb", "Mär", "Apr", "Mai", "Jun", "Jul", "Aug", "Sep", "Okt", "Nov", "Dez" };
            string[] en = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
            m = Mathf.Clamp(m, 1, 12) - 1;
            return Loc.De ? de[m] : en[m];
        }
        public static string Weeks(int w)
        {
            if (w >= 96) return Loc.T($"{w / 48f:0.0} Jahre", $"{w / 48f:0.0} years");
            return Loc.T($"{w} Wochen", $"{w} weeks");
        }

        // ------------------------------------------------------------ Spieler
        public static int PlayerId => M ? M.myID : 100000;
        public static long Money => M ? M.money : 0;

        /// <summary>
        /// Monate bis zur Pleite (wie die Anzeige des Spiels: nach 18 Monatsenden im Minus übernimmt die Bank);
        /// −1, wenn das Konto nicht im Minus ist. Seit 1.10.
        /// </summary>
        public static int MonthsToBankruptcy { get { try { return M && M.money < 0 && !UnlimitedMoney ? Math.Max(0, 18 - M.bankWarning) : -1; } catch { return -1; } } }
        public static bool Sandbox => M && M.settings_sandbox;
        public static bool UnlimitedMoney => M && M.settings_sandbox && M.sandbox_unlimitedMoney;
        public static string CompanyName { get { try { return M.GetCompanyName(); } catch { return "Player"; } } }
        public static int CountryId { get { try { return M.GetCountryID(); } catch { return 0; } } }

        /// <summary>Liegt das Geld wirklich auf dem Konto? Nur noch für Börse, Beteiligungen, Anleihen, Tilgungen und Auktionen.</summary>
        public static bool CanPay(double amount) => UnlimitedMoney || Money >= amount;

        /// <summary>Geld plus Kreditrahmen: so viel lässt sich noch ausgeben, auch mit Konto im Minus.</summary>
        public static double Room => UnlimitedMoney ? 1e15 : Money + Math.Max(0, Bank.CurrentLimit());
        /// <summary>
        /// Projekte, Budgets und laufende Raten (seit 1.19.1): wie bei Käufen im Spiel zählt der Kreditrahmen mit.
        /// <paramref name="reserve"/>: für Budgets, die jeden Monat von selbst abgehen. Sie lassen 15 % des Rahmens frei, damit Gehälter und Raten gedeckt bleiben.
        /// </summary>
        public static bool CanSpend(double amount, bool reserve = false) => UnlimitedMoney || amount <= 0 || Money >= amount || Money + Math.Max(0, Bank.CurrentLimit()) * (reserve ? 0.85 : 1) >= amount;
        public static string NoMoney(double amount) => Loc.T($"Dein Kreditrahmen reicht dafür nicht: Du brauchst {MoneyShort(amount)}, frei sind noch {MoneyShort(Math.Max(0, Room))}.", $"Your credit line isn't enough: you need {MoneyShort(amount)}, {MoneyShort(Math.Max(0, Room))} is still available.");

        /// <summary>Bucht eine Ausgabe in die Spielbilanz.</summary>
        /// <summary>Bucht eine Ausgabe in die Spielbilanz. <paramref name="detail"/> ist der Unterposten für die Aufschlüsselung.</summary>
        public static void Pay(double amount, Book cat, string detail = null)
        {
            long a = (long)Math.Round(amount);
            if (a <= 0 || !M) return;
            M.money -= a;
            M.finanzenMonat[(int)cat] += a;
            M.finanzenJahr[(int)cat] += a;
            State.S?.Ledger.Add(cat.ToString(), -a);
            FinDetail.Record((int)cat, detail ?? cat.ToString(), a);
            if (UnlimitedMoney) M.money = 100000000000L;
        }

        /// <summary>Bucht eine Ausgabe über die Spielfunktion (Kategorie-Code des Spiels).</summary>
        public static void PayGame(double amount, int what, string detail = null)
        {
            long a = (long)Math.Round(amount);
            if (a <= 0 || !M) return;
            M.Pay(a, what);
            if (detail != null) FinDetail.Record(FinDetail.PayRow(what), detail, a);
        }

        public static void Earn(double amount, Book cat, string detail = null)
        {
            long a = (long)Math.Round(amount);
            if (a <= 0 || !M) return;
            M.money += a;
            M.finanzenMonat[(int)cat] += a;
            M.finanzenJahr[(int)cat] += a;
            State.S?.Ledger.Add(cat.ToString(), a);
            FinDetail.Record((int)cat, detail ?? cat.ToString(), a);
            if (UnlimitedMoney) M.money = 100000000000L;
        }

        public static void EarnGame(double amount, int what, string detail = null)
        {
            long a = (long)Math.Round(amount);
            if (a <= 0 || !M) return;
            M.Earn(a, what);
            if (detail != null) FinDetail.Record(FinDetail.EarnRow(what), detail, a);
        }

        /// <summary>Nicht zahlungswirksame Buchung (z. B. Abschreibung): erscheint in der Bilanz, ändert das Geld nicht.</summary>
        public static void BookNonCash(double amount, Book cat, string detail = null)
        {
            long a = (long)Math.Round(amount);
            if (a <= 0 || !M) return;
            M.finanzenMonat[(int)cat] += a;
            M.finanzenJahr[(int)cat] += a;
            State.S?.Ledger.Add(cat.ToString(), (int)cat >= 50 ? a : -a);
            FinDetail.Record((int)cat, detail ?? cat.ToString(), a);
        }

        public static IEnumerable<platformScript> Platforms
        {
            get
            {
                if (!M || M.arrayPlatformsScripts == null) yield break;
                foreach (var p in M.arrayPlatformsScripts) if (p) yield return p;
            }
        }

        /// <summary>Kapitalbewegung ohne Gewinn/Verlust (Aktienkauf, Kapitalerhöhung, Kredite).</summary>
        public static void CapitalFlow(double amount, string reason)
        {
            long a = (long)Math.Round(amount);
            if (a == 0 || !M) return;
            M.money += a;
            State.S?.Ledger.Add("Capital:" + reason, a);
            if (UnlimitedMoney) M.money = 100000000000L;
        }

        // ------------------------------------------------------------ Objekte
        public static IEnumerable<publisherScript> Publishers
        {
            get
            {
                if (!M || M.arrayPublisherScripts == null) yield break;
                foreach (var p in M.arrayPublisherScripts) if (p) yield return p;
            }
        }

        public static IEnumerable<gameScript> AllGames
        {
            get
            {
                if (!Games || Games.arrayGamesScripts == null) yield break;
                foreach (var g in Games.arrayGamesScripts) if (g) yield return g;
            }
        }

        public static IEnumerable<characterScript> Employees
        {
            get
            {
                if (!M || M.arrayCharactersScripts == null) yield break;
                foreach (var c in M.arrayCharactersScripts) if (c) yield return c;
            }
        }

        static Dictionary<int, publisherScript> _pubCache = new Dictionary<int, publisherScript>();
        static float _pubCacheTime = -10;
        public static publisherScript Pub(int id)
        {
            if (Time.unscaledTime - _pubCacheTime > 1f || _pubCache.Count == 0)
            {
                _pubCache.Clear();
                foreach (var p in Publishers) _pubCache[p.myID] = p;
                _pubCacheTime = Time.unscaledTime;
            }
            _pubCache.TryGetValue(id, out var r);
            if (r == null) { foreach (var p in Publishers) if (p.myID == id) { _pubCache[id] = p; return p; } }
            return r;
        }

        static Dictionary<int, gameScript> _gameCache = new Dictionary<int, gameScript>();
        static float _gameCacheTime = -10;
        public static gameScript Game(int id)
        {
            if (Time.unscaledTime - _gameCacheTime > 0.5f)
            {
                _gameCache.Clear();
                foreach (var g in AllGames) _gameCache[g.myID] = g;
                _gameCacheTime = Time.unscaledTime;
            }
            if (_gameCache.TryGetValue(id, out var r) && r) return r;
            foreach (var g in AllGames) if (g.myID == id) { _gameCache[id] = g; return g; }
            return null;
        }
        public static void InvalidateCaches() { _gameCacheTime = -10; _pubCacheTime = -10; }

        public static string PubName(int id)
        {
            if (id == PlayerId) return CompanyName;
            var p = Pub(id);
            if (p) { try { return p.GetName(); } catch { } }
            if (State.S != null && State.S.Investors.TryGetValue(id, out var inv)) return inv.Name;
            return HolderName(id);
        }

        public static string HolderName(int id)
        {
            switch (id)
            {
                case Holders.FreeFloat: return Loc.T("Streubesitz", "Free float");
                case Holders.Insiders: return Loc.T("Gründer & Management", "Founders & management");
                case Holders.Institutions: return Loc.T("Institutionelle Anleger", "Institutional investors");
                case Holders.Treasury: return Loc.T("Eigene Aktien", "Treasury shares");
            }
            if (id == PlayerId) return CompanyName;
            if (State.S != null && State.S.Investors.TryGetValue(id, out var inv)) return inv.Name;
            var p = Pub(id);
            if (p) { try { return p.GetName(); } catch { } }
            return "#" + id;
        }

        public static Sprite PubLogo(int id)
        {
            try
            {
                if (id == PlayerId) return Gui.GetCompanyLogo(M.GetCompanyLogoID());
                var p = Pub(id); if (p) return p.GetLogo();
            }
            catch { }
            return null;
        }

        public static bool IsMySub(publisherScript p) { try { return p && p.IsMyTochterfirma(); } catch { return false; } }
        public static bool IsClosed(publisherScript p)
        {
            try { return !p || p.Geschlossen() || (p.IsTochterfirma() && p.tf_geschlossen); } catch { return true; }
        }

        // ------------------------------------------------------------ Formatierung
        public static string Money0(double v) => M ? M.GetMoney((long)Math.Round(v), true) : "$" + v.ToString("N0");

        /// <summary>Kurze Geldangabe: $1,2 Mio. / $3,4 Mrd.</summary>
        public static string MoneyShort(double v)
        {
            double a = Math.Abs(v); string s = v < 0 ? "-" : "";
            var ci = Loc.De ? CultureInfo.GetCultureInfo("de-DE") : CultureInfo.GetCultureInfo("en-US");
            if (a >= 1e12) return s + "$" + (a / 1e12).ToString("0.##", ci) + Loc.T(" Bio.", "T");
            if (a >= 1e9) return s + "$" + (a / 1e9).ToString("0.##", ci) + Loc.T(" Mrd.", "B");
            if (a >= 1e6) return s + "$" + (a / 1e6).ToString("0.##", ci) + Loc.T(" Mio.", "M");
            if (a >= 1e4) return s + "$" + (a / 1e3).ToString("0.#", ci) + Loc.T(" Tsd.", "K");
            return s + "$" + a.ToString("N0", ci);
        }

        public static string Price(double v)
        {
            var ci = Loc.De ? CultureInfo.GetCultureInfo("de-DE") : CultureInfo.GetCultureInfo("en-US");
            return "$" + v.ToString(v < 10 ? "N2" : "N2", ci);
        }

        public static string Num(double v)
        {
            var ci = Loc.De ? CultureInfo.GetCultureInfo("de-DE") : CultureInfo.GetCultureInfo("en-US");
            double a = Math.Abs(v);
            if (a >= 1e9) return (v / 1e9).ToString("0.##", ci) + Loc.T(" Mrd.", "B");
            if (a >= 1e6) return (v / 1e6).ToString("0.##", ci) + Loc.T(" Mio.", "M");
            return v.ToString("N0", ci);
        }

        public static string Pct(double v, int dec = 1, bool sign = false)
        {
            var ci = Loc.De ? CultureInfo.GetCultureInfo("de-DE") : CultureInfo.GetCultureInfo("en-US");
            string f = dec == 0 ? "0" : dec == 1 ? "0.0" : "0.00";
            string s = (v * 100).ToString(f, ci) + " %";
            if (sign && v > 0) s = "+" + s;
            return s;
        }

        public static string Colored(string s, double v) => v > 0.00001 ? "<color=#1E7B1E>" + s + "</color>" : v < -0.00001 ? "<color=#A40000>" + s + "</color>" : s;

        public static string GenreName(int i) { try { return i < 0 ? "–" : Genres.GetName(i); } catch { return "#" + i; } }
        public static string ThemeName(int i) { try { return i < 0 ? "–" : Txt.GetThemes(i); } catch { return "#" + i; } }
        public static string ZielgruppeName(int i)
        {
            try { return Txt.GetText(new[] { 337, 338, 339, 340, 341 }[Mathf.Clamp(i, 0, 4)]); }
            catch { return new[] { "Kinder", "Teens", "Erwachsene", "Senioren", "Alle" }[Mathf.Clamp(i, 0, 4)]; }
        }

        public static string SizeName(int s)
        {
            string[] n = { "B", "B+", "A", "AA", "AAA", "AAAA", "AAAA+" };
            return n[Mathf.Clamp(s, 0, n.Length - 1)];
        }

        // ------------------------------------------------------------ Nachrichten
        public static void Ticker(string text)
        {
            if (Reports.Collect(text)) return;   // seit 1.8: gebündelt im Wochenbericht
            TickerNow(text);
        }

        public static void TickerNow(string text)
        {
            try { if (Gui && InGame) Gui.CreateTopNewsInfo(text); } catch (Exception e) { Plugin.Err("Ticker", e); }
        }

        public static void Sound(int id) { try { if (Sfx) Sfx.PlaySound(id, true); } catch { } }

        // ------------------------------------------------------------ Reflection
        public static T Call<T>(object obj, string method, params object[] args)
        {
            var mi = AccessTools.Method(obj.GetType(), method);
            if (mi == null) throw new MissingMethodException(obj.GetType().Name, method);
            return (T)mi.Invoke(obj, args);
        }
        public static void Call(object obj, string method, params object[] args)
        {
            var mi = AccessTools.Method(obj.GetType(), method);
            if (mi == null) throw new MissingMethodException(obj.GetType().Name, method);
            mi.Invoke(obj, args);
        }

        public static float Clamp01(double v) => (float)Math.Max(0, Math.Min(1, v));
        public static double Clamp(double v, double lo, double hi) => Math.Max(lo, Math.Min(hi, v));
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        public static double Lerp(double a, double b, double t) => a + (b - a) * Clamp(t, 0, 1);
        public static double Gauss()
        {
            double u1 = 1.0 - UnityEngine.Random.value; double u2 = UnityEngine.Random.value;
            return Math.Sqrt(-2.0 * Math.Log(Math.Max(1e-9, u1))) * Math.Sin(2.0 * Math.PI * u2);
        }
        public static double Rand(double a, double b) => a + (b - a) * UnityEngine.Random.value;
        public static bool Chance(double p) => UnityEngine.Random.value < p;
    }
}
