using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Tochterfirmen entwickeln nur noch auf Auftrag. Der Spieler gibt Genre, Thema, Größe, Zeit, Budget und Marketing vor.
    /// Qualität = Studiofähigkeit × Budgeteffizienz × Zeitkurve − Crunch/Bugs + Ereignisse; das Spiel bewertet dann selbst.
    /// </summary>
    public static class Subsidiaries
    {
        static ModState S => State.S;

        public static readonly string[] KindNames = { "Neue IP|New IP", "Fortsetzung|Sequel", "Spin-off|Spin-off", "Remaster|Remaster", "Add-on|Add-on", "Port|Port", "GOTY-Edition|GOTY edition", "Live-Service-Season|Live-service season" };
        public static readonly string[] VisionNames =
        {
            "Genre-Standard (sicher)|Genre standard (safe)", "Story-getrieben|Story-driven", "Spieltiefe|Gameplay depth",
            "Zugänglich / Casual|Accessible / casual", "Innovativ (riskant)|Innovative (risky)", "Optik-Showcase|Visual showcase",
        };
        public static readonly string[] PlatformNames = { "Automatisch|Automatic", "Nur meine Konsolen|My consoles only", "Mobile|Mobile", "Retro|Retro" };
        public static string L(string pair) { var a = pair.Split('|'); return Loc.De ? a[0] : a[a.Length - 1]; }

        public static void RegisterHandlers()
        {
            Decisions.Register("sub_event", OnEventDecision);
            Decisions.Register("sub_milestone", OnMilestoneDecision);
        }

        public static SubState EnsureSub(int pubId)
        {
            if (!S.Subs.TryGetValue(pubId, out var s))
            {
                s = new SubState { PubId = pubId, Controlled = true };
                // Erfahrung aus bisherigen Spielen
                foreach (var g in G.AllGames)
                    if (g.developerID == pubId && !g.inDevelopment && g.maingenre >= 0)
                    { s.GenreXp.TryGetValue(g.maingenre, out int n); s.GenreXp[g.maingenre] = n + 1; }
                S.Subs[pubId] = s;
            }
            return s;
        }

        public static bool IsControlled(int pubId) =>
            Cfg.SubsidiaryControl.Value && S != null && S.Subs.TryGetValue(pubId, out var s) && s.Controlled;

        public static Order ActiveOrder(int pubId) => S.Orders.FirstOrDefault(o => o.PubId == pubId && o.Status == 1);
        public static IEnumerable<Order> Queued(int pubId) => S.Orders.Where(o => o.PubId == pubId && o.Status == 0);
        public static IEnumerable<Order> History(int pubId) => S.Orders.Where(o => o.PubId == pubId && o.Status >= 2).Reverse();
        public static Order OrderForGame(int gameId) => S?.Orders.FirstOrDefault(o => o.GameId == gameId);

        public static IEnumerable<publisherScript> MySubs => G.Publishers.Where(p => G.IsMySub(p));

        // ===================================================================== Hook
        /// <summary>Ersetzt die eigenständige Spielentwicklung kontrollierter Tochterfirmen.</summary>
        public static bool InterceptCreate(publisherScript p, bool forceContractGame, ref gameScript result)
        {
            if (!Cfg.SubsidiaryControl.Value || !G.IsMySub(p)) return true;
            EnsureSub(p.myID);
            if (!IsControlled(p.myID)) return true;
            result = null;
            if (forceContractGame) return false;
            if (ActiveOrder(p.myID) == null)
            {
                // Altes, vor der Kontrolle begonnenes Spiel noch fertigstellen – aber kein neues starten.
                var dev = p.FindGameInDevelopment();
                if (dev && OrderForGame(dev.myID) == null)
                {
                    p.newGameInWeeks--;
                    if (p.newGameInWeeks <= 0) { try { CallRelease(p); } catch (Exception e) { Plugin.Err("LegacyRelease", e); } }
                }
            }
            return false;
        }

        // ===================================================================== Aufträge
        public static Order NewOrderTemplate(publisherScript p)
        {
            int size = Mathf.Min(Econ.MaxSize(G.Year), p.stars >= 70 ? 4 : p.stars >= 45 ? 3 : 2);
            int genre = p.fanGenre;
            if (genre < 0 || !G.Genres.genres_UNLOCK[genre]) genre = Enumerable.Range(0, G.Genres.genres_UNLOCK.Length).FirstOrDefault(i => G.Genres.genres_UNLOCK[i]);
            int theme = 0;
            for (int i = 0; i < G.Themes.themes_LEVEL.Length; i++) if (G.Themes.IsThemesFitWithGenre(i, genre)) { theme = i; break; }
            var o = new Order { PubId = p.myID, Genre = genre, Theme = theme, Size = size, Target = 4 };
            o.Weeks = Econ.RefWeeks(size);
            o.Budget = Econ.RefBudget(size);
            o.Marketing = Econ.RefMarketing(size);
            return o;
        }

        public static string Validate(Order o)
        {
            var p = G.Pub(o.PubId);
            if (!p || !G.IsMySub(p)) return Loc.T("Diese Firma ist keine Tochterfirma mehr.", "This company is no longer a subsidiary.");
            if (o.Genre < 0 || !G.Genres.genres_UNLOCK[o.Genre]) return Loc.T("Das Genre ist noch nicht erforscht.", "This genre is not unlocked yet.");
            if (o.Size > Econ.MaxSize(G.Year)) return Loc.T("Diese Spielgröße gibt es noch nicht.", "This game size is not available yet.");
            if ((o.Kind >= 1 && o.Kind <= 7) && !G.Game(o.BaseGameId)) return Loc.T("Bitte ein Basisspiel (IP) wählen.", "Please choose a base game (IP).");
            if (o.Kind >= 4 && o.Kind <= 7)
            {
                var b = G.Game(o.BaseGameId);
                if (!OwnsIp(b)) return Loc.T("Das Basisspiel gehört nicht dir oder einer deiner Töchter.", "The base game doesn't belong to you or one of your subsidiaries.");
                if (b.inDevelopment) return Loc.T("Das Basisspiel ist noch nicht erschienen.", "The base game hasn't been released yet.");
                if (o.Kind == 4 && (b.typ_addon || b.typ_addonStandalone || b.typ_goty || b.typ_bundle)) return Loc.T("Für dieses Spiel ist kein Add-on möglich.", "No add-on possible for this game.");
                if (o.Kind == 5 && o.PortPlatform == 1 && (b.handy || G.Year < 2008)) return Loc.T("Handy-Ports gibt es ab 2008 (App Store) und nur für Spiele, die noch nicht auf dem Handy sind.", "Mobile ports exist from 2008 (App Store) and only for games not on mobile yet.");
                if (o.Kind == 5 && o.PortPlatform == 1 && b.portExist != null && b.portExist.Length > 1 && b.portExist[1]) return Loc.T("Diesen Port gibt es bereits.", "This port already exists.");
                if (o.Kind == 5 && o.PortPlatform == 0 && S.Orders.Any(x => x != o && x.Kind == 5 && x.PortPlatform == 0 && x.BaseGameId == b.myID && x.Status <= 2)) return Loc.T("Diesen Port gibt es bereits.", "This port already exists.");
                if (o.Kind == 5 && b.portID >= 0) return Loc.T("Ein Port lässt sich nicht noch einmal portieren.", "A port can't be ported again.");
                if (o.Kind == 6 && (b.goty_created || b.typ_goty || b.reviewTotal < 70)) return Loc.T("Eine GOTY-Edition lohnt sich nur einmal und ab einer Wertung von 70 %.", "A GOTY edition only works once and from a 70% review.");
                if (o.Kind == 6 && S.Tracks.TryGetValue(b.myID, out var tr) && tr.ReleaseWeek >= 0 && G.Now - tr.ReleaseWeek < 30) return Loc.T("Eine GOTY-Edition erscheint frühestens etwa 7 Monate nach dem Original.", "A GOTY edition comes at the earliest about 7 months after the original.");
                if (o.Kind == 7 && !Seasons.CanHaveSeason(b, out string why)) return why;
            }
            foreach (int sid in o.Support)
            {
                var sp = G.Pub(sid);
                if (!sp || !G.IsMySub(sp) || sid == o.PubId) return Loc.T("Ein Support-Studio ist keine Tochter mehr.", "A support studio is no longer a subsidiary.");
                if (Outsource.IsHelping(sid)) return Loc.T($"{sp.GetName()} hilft gerade bei einem eigenen Spiel.", $"{sp.GetName()} is currently helping with an own game.");
                if (ActiveOrder(sid) != null || sp.FindGameInDevelopment()) return Loc.T($"{sp.GetName()} ist beschäftigt und kann nicht unterstützen.", $"{sp.GetName()} is busy and can't support.");
            }
            if (o.Support.Count > 0 && o.Kind >= 4) return Loc.T("Co-Development gibt es nur für neue Spiele, Fortsetzungen, Spin-offs und Remaster.", "Co-development is only for new games, sequels, spin-offs and remasters.");
            if (o.Weeks < 4) return Loc.T("Mindestens 4 Wochen Entwicklungszeit.", "At least 4 weeks of development.");
            if (o.Budget <= 0) return Loc.T("Ein Budget ist nötig.", "A budget is required.");
            return null;
        }

        public static void Submit(Order o)
        {
            o.Id = S.NextOrderId++;
            o.Status = 0;
            o.RefBudget = Econ.RefBudget(o.Size);
            o.RefWeeks = Econ.RefWeeks(o.Size);
            S.Orders.Add(o);
            var p = G.Pub(o.PubId);
            if (ActiveOrder(o.PubId) == null && !Outsource.IsHelping(o.PubId)) Start(o, p);
            else News.Add(Loc.T($"Auftrag „{OrderTitle(o)}“ für {p.GetName()} in die Warteschlange gestellt.", $"Order \"{OrderTitle(o)}\" queued for {p.GetName()}."), News.Subs, o.PubId);
        }

        public static bool OwnsIp(gameScript b)
        {
            if (!b) return false;
            if (b.ownerID == G.PlayerId || b.publisherID == G.PlayerId || b.developerID == G.PlayerId) return true;
            var op = G.Pub(b.ownerID); if (op && G.IsMySub(op)) return true;
            var dp = G.Pub(b.developerID); return dp && G.IsMySub(dp) && (b.ownerID == b.developerID || b.ownerID < 0);
        }

        public static string KindName(int k)
        {
            switch (k)
            {
                case 1: return Loc.T("Fortsetzung", "Sequel");
                case 2: return "Spin-off";
                case 3: return "Remaster";
                case 4: return "Add-on";
                case 5: return "Port";
                case 6: return Loc.T("GOTY-Edition", "GOTY edition");
                case 7: return Loc.T("Live-Service-Season", "Live-service season");
                case 8: return Loc.T("Co-Development", "Co-development");
                default: return Loc.T("Neue IP", "New IP");
            }
        }

        public static string OrderTitle(Order o)
        {
            if (!string.IsNullOrEmpty(o.Name)) return o.Name;
            var g = G.Game(o.GameId); if (g) return g.GetNameSimple();
            var b = G.Game(o.BaseGameId);
            switch (o.Kind)
            {
                case 1: return b ? b.GetNameSimple() + " " + Loc.T("(Fortsetzung)", "(sequel)") : Loc.T("Fortsetzung", "Sequel");
                case 2: return b ? b.GetNameSimple() + " Spin-off" : "Spin-off";
                case 3: return b ? b.GetNameSimple() + " Remastered" : "Remaster";
                case 4: return b ? b.GetNameSimple() + " – Add-on" : "Add-on";
                case 5: return b ? b.GetNameSimple() + (o.PortPlatform == 1 ? Loc.T(" (Handy-Port)", " (mobile port)") : " (Port)") : "Port";
                case 6: return b ? b.GetNameSimple() + " GOTY" : Loc.T("GOTY-Edition", "GOTY edition");
                case 7: return b ? b.GetNameSimple() + " – Season " + (Seasons.NextNumber(b.myID)) : "Season";
                case 8: { var m = S.Orders.FirstOrDefault(x => x.Id == o.MainOrderId); return Loc.T("Unterstützung: ", "Support: ") + (m != null ? OrderTitle(m) : "?"); }
            }
            return Loc.T("Neues ", "New ") + G.GenreName(o.Genre) + Loc.T("-Spiel", " game");
        }

        static void Start(Order o, publisherScript p)
        {
            o.Status = 1;
            o.StartWeek = G.Now;
            o.WeeksDone = 0;
            double sd = o.Vision == 4 ? 9 : 5.5;
            o.QualitySeed = G.Gauss() * sd;
            if (o.Kind == 6) o.QualitySeed = 0;
            if (o.Kind != 7)
            {
                try { CreateGame(o, p); }
                catch (Exception e) { Plugin.Err("CreateGame", e); }
            }
            o.Support.RemoveAll(sid => { var sp0 = G.Pub(sid); return !sp0 || !G.IsMySub(sp0) || ActiveOrder(sid) != null || sp0.FindGameInDevelopment(); });
            foreach (int sid in o.Support)
            {
                var so = new Order { Id = S.NextOrderId++, PubId = sid, Kind = 8, MainOrderId = o.Id, Status = 1, StartWeek = G.Now, Genre = o.Genre, Size = o.Size, Weeks = o.TotalWeeks };
                S.Orders.Add(so);
                var sp = G.Pub(sid); if (sp) { sp.newGameInWeeksORG = o.TotalWeeks; sp.newGameInWeeks = o.TotalWeeks; }
            }
            UpdateForecast(o);
            News.Add(Loc.T($"{p.GetName()} beginnt mit „{OrderTitle(o)}“ ({G.SizeName(o.Size)}, {G.Weeks(o.TotalWeeks)}, Budget {G.MoneyShort(o.TotalBudget)}).",
                           $"{p.GetName()} starts \"{OrderTitle(o)}\" ({G.SizeName(o.Size)}, {G.Weeks(o.TotalWeeks)}, budget {G.MoneyShort(o.TotalBudget)})."), News.Subs, o.PubId, true);
        }

        // ------------------------------------------------------------------ Spielobjekt erzeugen
        static readonly Dictionary<string, MethodInfo> _m = new Dictionary<string, MethodInfo>();
        static object Inv(publisherScript p, string name, params object[] args)
        {
            if (!_m.TryGetValue(name, out var mi)) { mi = AccessTools.Method(typeof(publisherScript), name); _m[name] = mi; }
            if (mi == null) throw new MissingMethodException("publisherScript." + name);
            return mi.Invoke(p, args);
        }

        static void CallRelease(publisherScript p) => Inv(p, "ReleaseGameInDevelopment");

        static void CreateGame(Order o, publisherScript p) => BuildGame(o, p, true, p.myID);

        /// <summary>Legt das Spielobjekt für einen Auftrag an. <paramref name="schedule"/>: Releasetermin des Studios steuern (nur Töchter).</summary>
        internal static gameScript BuildGame(Order o, publisherScript p, bool schedule, int ownerId)
        {
            var g = G.Games.CreateNewGame(false, true);
            g.inDevelopment = false;
            g.developerID = p.myID;
            g.ownerID = ownerId;
            g.hype = 0;
            g.costs_marketing = 0;
            g.mainIP = g.myID;
            g.finanzierung_Grundkosten = 100; g.finanzierung_Technology = 100; g.finanzierung_Kontent = 100;
            g.gameAP_Gameplay = 5; g.gameAP_Grafik = 5; g.gameAP_Sound = 5; g.gameAP_Technik = 5;
            g.gameTyp = 0;
            g.gameLicence = -1;
            var b = G.Game(o.BaseGameId);
            switch (o.Kind)
            {
                case 1 when b:
                    g.teile = b.teile + 1; b.nachfolger_created = true;
                    g.mainIP = b.mainIP; g.originalGameID = b.myID; g.script_vorgaenger = b;
                    g.npcLateinNumbers = b.npcLateinNumbers; g.typ_nachfolger = true;
                    g.myNameTeil1 = g.teile <= 2 ? b.GetNameSimple() : b.myNameTeil1;
                    if (string.IsNullOrEmpty(g.myNameTeil1)) g.myNameTeil1 = b.GetNameSimple();
                    g.SetMyName(string.IsNullOrEmpty(o.Name) ? g.myNameTeil1 + " " + g.teile : o.Name);
                    break;
                case 2 when b:
                    g.teile = 1; g.mainIP = b.mainIP; g.originalGameID = b.myID; g.typ_spinoff = true;
                    string sn = "";
                    try { sn = G.Txt.GetRandomNpcSpinoffName(o.Genre).Replace("<NAME>", b.GetNameSimple()); } catch { sn = b.GetNameSimple() + " Tactics"; }
                    g.SetMyName(string.IsNullOrEmpty(o.Name) ? sn : o.Name);
                    break;
                case 3 when b:
                    g.teile = 1; g.mainIP = b.mainIP; g.originalGameID = b.myID; g.typ_remaster = true; b.remaster_created = true;
                    g.SetMyName(string.IsNullOrEmpty(o.Name) ? b.GetNameSimple() + " Remastered" : o.Name);
                    break;
                case 4 when b: // Add-on
                    CopyBase(o, g, b, true);
                    g.typ_standard = false; g.typ_addon = true; g.addonQuality = 0.4f;
                    g.originalGameID = b.myID; g.script_vorgaenger = b;
                    { string an = ""; try { an = G.Txt.GetRandomNPCAddonName(); } catch { } if (string.IsNullOrEmpty(an)) an = "Add-on";
                      g.SetMyName(string.IsNullOrEmpty(o.Name) ? b.GetNameSimple() + " - " + an : o.Name); }
                    break;
                case 5 when b: // Port
                    CopyBase(o, g, b, false);
                    g.typ_standard = b.typ_standard; g.typ_nachfolger = b.typ_nachfolger; g.typ_remaster = b.typ_remaster; g.typ_spinoff = b.typ_spinoff;
                    g.portID = b.myID; g.teile = b.teile;
                    if (o.PortPlatform == 1 && b.portExist != null && b.portExist.Length > 1) b.portExist[1] = true;
                    g.SetMyName(string.IsNullOrEmpty(o.Name) ? b.GetNameSimple() : o.Name);
                    break;
                case 6 when b: // GOTY
                    CopyBase(o, g, b, true);
                    b.goty_created = true;
                    g.typ_standard = false; g.typ_goty = true; g.originalGameID = b.myID;
                    { string gt = "GOTY"; try { gt = G.Txt.GetText(1361); } catch { }
                      g.SetMyName(string.IsNullOrEmpty(o.Name) ? b.GetNameSimple() + " " + gt : o.Name); }
                    break;
                default:
                    o.Kind = 0;
                    g.teile = 1; g.typ_standard = true;
                    if (!string.IsNullOrEmpty(o.Name)) g.SetMyName(o.Name);
                    else { try { G.Txt.GetRandomNpcGame(o.Genre, g); } catch { } if (g.GetNameSimple().Length == 0) g.SetMyName(G.Txt.GetRandomGameName()); }
                    break;
            }
            g.maingenre = o.Genre; g.subgenre = o.SubGenre == o.Genre ? -1 : o.SubGenre;
            g.gameMainTheme = o.Theme; g.gameSubTheme = o.SubTheme == o.Theme ? -1 : o.SubTheme;
            g.gameZielgruppe = o.Target;

            bool keepPlatforms = (o.Kind == 4 || o.Kind == 6) && b;
            bool oldOnly = p.tf_onlyPlayerConsole;
            p.tf_onlyPlayerConsole = o.Platform == 1 && o.Kind != 5;
            try
            {
                if (!keepPlatforms)
                {
                    Inv(p, "SetPlatformTyp", g, false);
                    g.handy = o.Kind == 5 ? o.PortPlatform == 1 : o.Platform == 2; g.retro = o.Kind != 5 && o.Platform == 3; g.arcade = false;
                    if (o.Platform != 1 || o.Kind == 5) g.exklusiv = false;
                }
                Inv(p, "SetCopyProtect", g);
                Inv(p, "SetAntiCheat", g);
                g.gameSize = o.Size;
                if (o.Kind == 6 && b)
                {
                    g.Designschwerpunkt = (int[])b.Designschwerpunkt.Clone(); g.Designausrichtung = (int[])b.Designausrichtung.Clone();
                    g.gameGameplayFeatures = (bool[])b.gameGameplayFeatures.Clone(); g.gameplayFeatures_DevDone = (bool[])b.gameplayFeatures_DevDone.Clone();
                }
                else { Inv(p, "SetDesignSlider", g); ApplyVision(o, g); }
                if (!b || o.Kind < 4) Inv(p, "SetLanguages", g);
                Inv(p, "SetStudioAufwertungen", g);
                if (o.Kind >= 4 && b) g.usk = b.usk;
                else { try { G.Gui.uiObjects[56].GetComponent<Menu_DevGame>().SetMGSR_Result(g, g.Designausrichtung[1]); } catch { } }
                if (!keepPlatforms) Inv(p, "FindPlatformsForGameNew", g, false);
                if (!(o.Kind >= 4 && b && b.engineS_)) Inv(p, "FindEngineForGameNew", g);
                if (o.Kind != 6) Inv(p, "SetGameplayFeatures", g);
                Inv(p, "SetPoints", g);
            }
            finally { p.tf_onlyPlayerConsole = oldOnly; }
            g.gameSize = o.Size;
            g.SetAsGameInDevelopmentNPC();
            o.GameId = g.myID;
            if (schedule)
            {
                p.newGameInWeeksORG = o.TotalWeeks;
                p.newGameInWeeks = o.TotalWeeks;
            }
            G.InvalidateCaches();
            return g;
        }

        /// <summary>Übernimmt Genre, Thema, Plattformen, Sprachen und Engine vom Basisspiel (Add-on, Port, GOTY).</summary>
        static void CopyBase(Order o, gameScript g, gameScript b, bool platforms)
        {
            o.Genre = b.maingenre; o.SubGenre = b.subgenre; o.Theme = b.gameMainTheme; o.SubTheme = b.gameSubTheme;
            o.Target = b.gameZielgruppe; o.Size = b.gameSize;
            g.mainIP = b.mainIP; g.teile = 1;
            g.npcLateinNumbers = b.npcLateinNumbers; g.usk = b.usk;
            g.sonderIP = b.sonderIP; g.sonderIPMindestreview = b.sonderIPMindestreview;
            g.gameLicence = b.gameLicence;
            if (platforms)
            {
                g.exklusiv = b.exklusiv; g.herstellerExklusiv = b.herstellerExklusiv;
                g.handy = b.handy; g.retro = b.retro; g.arcade = b.arcade;
                for (int i = 0; i < Math.Min(g.gamePlatform.Length, b.gamePlatform.Length); i++) { g.gamePlatform[i] = b.gamePlatform[i]; g.gamePlatformScript[i] = b.gamePlatformScript[i]; }
            }
            for (int i = 0; i < Math.Min(g.gameLanguage.Length, b.gameLanguage.Length); i++) g.gameLanguage[i] = b.gameLanguage[i];
            try
            {
                b.FindMyEngineNew();
                if (b.engineS_)
                {
                    g.engineID = b.engineID; g.engineS_ = b.engineS_;
                    for (int i = 0; i < Math.Min(4, g.engineFeature_DevDone.Length); i++) g.engineFeature_DevDone[i] = true;
                    for (int i = 0; i < Math.Min(g.gameEngineFeature.Length, b.gameEngineFeature.Length); i++) g.gameEngineFeature[i] = b.gameEngineFeature[i];
                }
            }
            catch { }
        }

        static void ApplyVision(Order o, gameScript g)
        {
            int n = g.Designschwerpunkt.Length;
            int[] f = new int[n];
            for (int i = 0; i < n; i++) { try { f[i] = G.Genres.GetFocus(i, g.maingenre, g.subgenre); } catch { f[i] = 5; } }
            // Reihenfolge: Gameplay, Optik, Story, Spiellänge, Atmosphäre, Content, Spieltiefe, Einsteigerfreundlich
            int[] d = new int[8];
            switch (o.Vision)
            {
                case 1: d = new[] { 0, 0, 2, 0, 1, -1, -1, -1 }; break;
                case 2: d = new[] { 1, -1, -1, 0, 0, 1, 2, -2 }; break;
                case 3: d = new[] { 1, 0, -1, -1, 0, 0, -2, 3 }; break;
                case 4: for (int i = 0; i < 8; i++) d[i] = UnityEngine.Random.Range(-2, 3); break;
                case 5: d = new[] { -1, 3, -1, -1, 1, 0, -1, 0 }; break;
            }
            for (int i = 0; i < Math.Min(n, 8); i++) f[i] = Mathf.Clamp(f[i] + d[i], 0, 10);
            g.Designschwerpunkt = f;
            for (int k = 0; k < g.Designausrichtung.Length; k++) { try { g.Designausrichtung[k] = G.Genres.GetAlign(k, g.maingenre, g.subgenre); } catch { } }
        }

        // ===================================================================== Qualitätsmodell
        public class Breakdown
        {
            public double Capability, BudgetF, TimeF, Balance, CrunchPenalty, BugPenalty, Ceiling, Score;
            public double BudgetRatio, TimeRatio;
            public List<string> Notes = new List<string>();
        }

        public static int CapSize(double stars) => stars < 30 ? 2 : stars < 50 ? 3 : stars < 70 ? 4 : 5;

        /// <summary>Richtwerte je Auftragsart relativ zu einem neuen Spiel gleicher Größe.</summary>
        public static void KindScale(Order o, ref double refB, ref double refW)
        {
            switch (o.Kind)
            {
                case 2: refB *= 0.8; refW *= 0.85; break;
                case 3: refB *= 0.4; refW *= 0.5; break;
                case 4: refB *= 0.3; refW *= 0.35; break;                                         // Add-on (z. B. Blood and Wine ≈ ein Drittel)
                case 5: refB *= o.PortPlatform == 1 ? 0.12 : 0.2; refW *= 0.3; break;             // Port
                case 6: refB *= 0.06; refW *= 0.15; break;                                        // GOTY: Paket + DLC-Bündel
                case 7: refB *= Seasons.RefCostShare(o.Size); refW *= 0.22; break;                // Season
            }
        }

        public static void Reference(Order o, out double budget, out int weeks, out double marketing)
        {
            double b = Econ.RefBudget(o.Size), w = Econ.RefWeeks(o.Size);
            KindScale(o, ref b, ref w);
            budget = b; weeks = Math.Max(4, (int)Math.Round(w));
            marketing = Econ.RefMarketing(o.Size) * (o.Kind == 0 || o.Kind == 1 ? 1 : o.Kind == 2 || o.Kind == 3 ? 0.6 : o.Kind == 4 ? 0.3 : o.Kind == 7 ? 0.12 : 0.15);
        }

        /// <summary>Zielwert (0–100) für die Kategoriepunkte des Spiels.</summary>
        public static Breakdown Model(Order o)
        {
            var r = new Breakdown();
            var p = G.Pub(o.PubId);
            double stars = p ? p.stars : 50;
            var sub = EnsureSub(o.PubId);
            var c = Market.Get(o.PubId); var ceo = Ceos.Of(c);
            double vision = ceo != null ? ceo.Vision : 50, mgmt = ceo != null ? ceo.Mgmt : 50, fin = ceo != null ? ceo.Finance : 50;
            sub.GenreXp.TryGetValue(o.Genre, out int xp);
            // Co-Development: Support-Studios heben die Leistungsgrenze und verkürzen die Zeit, kosten aber Abstimmung
            int nSup = o.Support.Count;
            double supStars = 0;
            foreach (int sid in o.Support) { var sp = G.Pub(sid); if (sp) supStars += sp.stars; }
            if (nSup > 0) stars = Math.Min(95, stars + supStars * 0.3);
            r.Capability = 30 + stars * 0.45 + (vision - 50) * 0.15 + (mgmt - 50) * 0.08 + Math.Min(8, xp * 2) + (sub.Morale - 60) * 0.08;
            r.Capability += Board.SubCapability();
            if (o.Kind == 3) r.Capability += 6;            // Remaster: bewährte Vorlage
            if (o.Kind == 1) r.Capability += 2;            // Fortsetzung: vorhandene Basis
            if (o.Kind == 4) r.Capability += 4;            // Add-on: Engine und Inhalte vorhanden
            if (o.Kind == 5) r.Capability += 3;

            double refB = o.RefBudget > 0 ? o.RefBudget : Econ.RefBudget(o.Size);
            double refW = o.RefWeeks > 0 ? o.RefWeeks : Econ.RefWeeks(o.Size);
            KindScale(o, ref refB, ref refW);
            if (nSup > 0) refW /= 1 + 0.25 * nSup;
            double effBudget = o.TotalBudget * (0.85 + fin * 0.003);
            effBudget *= Studios.BudgetEfficiency(o.PubId);
            if (nSup > 0) effBudget *= 1 - 0.06 * nSup;
            double b = effBudget / Math.Max(1, refB);
            double t = o.TotalWeeks / Math.Max(1.0, refW);
            r.BudgetRatio = b; r.TimeRatio = t;
            r.BudgetF = Math.Min(1.2, (1 - Math.Exp(-1.7 * b)) / 0.817);
            if (t < 1) r.TimeF = 0.55 + 0.45 * Math.Pow(t, 0.7);
            else if (t <= 1.4) r.TimeF = 1 + (t - 1) * 0.1;
            else r.TimeF = Math.Max(0.5, 1.04 - (t - 1.4) * 0.25);
            r.Balance = 1 - Math.Max(0, b / Math.Max(0.1, t) - 2.5) * 0.04;
            r.Balance = Math.Max(0.75, r.Balance) - 0.03 * nSup;
            r.CrunchPenalty = o.Crunch * 6;
            r.BugPenalty = o.Bugs * 10;

            int cap = CapSize(stars);
            r.Ceiling = Math.Min(98, stars + 30 - Math.Max(0, o.Size - cap) * 10);
            r.Score = r.Capability * Math.Pow(r.BudgetF, 0.8) * r.TimeF * r.Balance - r.CrunchPenalty - r.BugPenalty + o.EventBonus;
            r.Score = G.Clamp(r.Score, 5, Math.Max(20, r.Ceiling));

            if (b < 0.6) r.Notes.Add(Loc.T("Budget deutlich zu knapp für diese Größe.", "Budget far too low for this size."));
            else if (b < 0.9) r.Notes.Add(Loc.T("Budget etwas knapp.", "Budget a bit tight."));
            else if (b > 2.2) r.Notes.Add(Loc.T("Viel Geld bringt kaum noch Qualität – Gefahr von Feature-Creep.", "More money barely adds quality – risk of feature creep."));
            if (t < 0.7) r.Notes.Add(Loc.T("Zeitplan sehr eng: Crunch und Bugs wahrscheinlich.", "Very tight schedule: crunch and bugs likely."));
            else if (t > 1.6) r.Notes.Add(Loc.T("Sehr lange Entwicklung: Technik veraltet, Team verliert Fokus.", "Very long development: tech ages, team loses focus."));
            if (b / Math.Max(0.1, t) > 2.5) r.Notes.Add(Loc.T("Zu viel Budget für zu wenig Zeit – größere Teams werden ineffizient.", "Too much budget for too little time – bigger teams get inefficient."));
            if (o.Size > cap) r.Notes.Add(Loc.T("Das Studio ist für diese Spielgröße eigentlich zu klein." + (nSup == 0 ? " Support-Studios (Co-Development) können helfen." : ""), "The studio is actually too small for this game size." + (nSup == 0 ? " Support studios (co-development) can help." : "")));
            if (nSup > 0) r.Notes.Add(Loc.T($"Co-Development mit {nSup} Support-Studio(s): mehr Kapazität, aber {nSup * 6} % Abstimmungsaufwand.", $"Co-development with {nSup} support studio(s): more capacity but {nSup * 6}% coordination overhead."));
            double eff = Studios.BudgetEfficiency(o.PubId);
            if (eff > 1.05) r.Notes.Add(Loc.T($"Günstiger Standort: Das Budget reicht etwa {G.Pct(eff - 1, 0)} weiter.", $"Low-cost location: the budget goes about {G.Pct(eff - 1, 0)} further."));
            else if (eff < 0.95) r.Notes.Add(Loc.T($"Teurer Standort: Das Budget reicht etwa {G.Pct(1 - eff, 0)} weniger weit.", $"Expensive location: the budget goes about {G.Pct(1 - eff, 0)} less far."));
            if (xp >= 3) r.Notes.Add(Loc.T("Viel Erfahrung im Genre.", "Lots of experience in this genre."));
            if (!G.Themes.IsThemesFitWithGenre(o.Theme, o.Genre)) r.Notes.Add(Loc.T("Thema passt nicht gut zum Genre.", "Theme doesn't fit the genre well."));
            if (G.M.trendGenre == o.Genre) r.Notes.Add(Loc.T("Genre liegt im Trend.", "Genre is trending."));
            return r;
        }

        /// <summary>Setzt die Punktewerte des Spiels gemäß Modell und berechnet über das Spiel die erwartete Wertung.</summary>
        internal static int ProbeReview(Order o, gameScript g, double target)
        {
            ApplyPoints(o, g, target);
            int old = g.reviewTotal;
            try
            {
                g.ClearReview();
                g.CalcReview(true);
                int r = g.reviewTotal;
                g.ClearReview();
                return r;
            }
            catch { return (int)target; }
        }

        internal static void ApplyPoints(Order o, gameScript g, double target)
        {
            double num = 14000.0 * G.Games.GetReviewCurve();
            if (g.retro) num = 4000.0 * G.Games.GetReviewCurve();
            double pts = G.Clamp(target, 1, 99) / 100.0 * num;
            float gp = (float)pts, gr = (float)pts, so = (float)pts, te = (float)pts;
            switch (o.Vision)
            {
                case 1: so *= 1.04f; gp *= 1.02f; break;
                case 2: gp *= 1.06f; gr *= 0.97f; break;
                case 3: te *= 1.03f; break;
                case 5: gr *= 1.08f; te *= 1.04f; gp *= 0.97f; break;
            }
            g.points_gameplay = Mathf.Clamp(gp, 1, 99999); g.points_grafik = Mathf.Clamp(gr, 1, 99999);
            g.points_sound = Mathf.Clamp(so, 1, 99999); g.points_technik = Mathf.Clamp(te, 1, 99999);
            g.points_bugs = (float)(o.Bugs * 250);
        }

        public static void UpdateForecast(Order o)
        {
            var g = G.Game(o.GameId);
            var m = Model(o);
            double sigma = Uncertainty(o);
            double mid;
            var bg = G.Game(o.BaseGameId);
            if (o.Kind == 6 && bg) mid = bg.reviewTotal;
            else if (g) mid = ProbeReview(o, g, m.Score + o.QualitySeed * o.Progress);
            else mid = m.Score;
            o.ForecastMid = mid;
            o.ForecastLo = G.Clamp(mid - sigma, 1, 100);
            o.ForecastHi = G.Clamp(mid + sigma, 1, 100);
        }

        public static double Uncertainty(Order o)
        {
            var c = Market.Get(o.PubId); var ceo = Ceos.Of(c);
            double mgmt = ceo != null ? ceo.Mgmt : 50;
            double s = 12 * (1 - o.Progress * 0.75) * (1.15 - mgmt / 200.0);
            if (o.Vision == 4) s *= 1.5;
            return Math.Max(2, s);
        }

        /// <summary>Prognose für ein noch nicht gestartetes Auftragsformular (ohne Spielobjekt).</summary>
        public static void Preview(Order o, out double lo, out double mid, out double hi, out Breakdown br)
        {
            o.RefBudget = Econ.RefBudget(o.Size); o.RefWeeks = Econ.RefWeeks(o.Size);
            br = Model(o);
            // grobe Umrechnung Kategoriepunkte -> Wertung (Genre-/Themenpassung wie im Spiel)
            mid = br.Score;
            if (!G.Themes.IsThemesFitWithGenre(o.Theme, o.Genre)) mid -= 3;
            if (o.SubGenre >= 0 && !G.Genres.IsGenreCombination(o.Genre, o.SubGenre)) mid -= 3;
            mid = G.Clamp(mid, 1, 99);
            double s = 12 * (1.15 - 0.25) * (o.Vision == 4 ? 1.5 : 1);
            lo = G.Clamp(mid - s, 1, 100); hi = G.Clamp(mid + s, 1, 100);
            o.RefBudget = 0; o.RefWeeks = 0;
        }

        public static double ExpectedHype(Order o, double marketingSpent)
        {
            var c = Market.Get(o.PubId); var ceo = Ceos.Of(c);
            double cha = ceo != null ? ceo.Charisma : 50;
            double m = marketingSpent / Math.Max(1, Econ.RefMarketing(o.Size));
            double h = 100 * (1 - Math.Exp(-1.3 * m)) * (0.7 + cha / 300.0);
            if (G.M.trendGenre == o.Genre) h += 8;
            if (o.Kind == 1) { var b = G.Game(o.BaseGameId); if (b) h += Math.Min(25, b.reviewTotal * 0.2); }
            if (o.Vision == 3) h *= 1.1;
            return G.Clamp(h, 0, 100);
        }

        // ===================================================================== Wochenablauf
        public static void Weekly()
        {
            if (!Cfg.SubsidiaryControl.Value) return;
            foreach (var p in MySubs) EnsureSub(p.myID);
            foreach (var o in S.Orders.Where(x => x.Status == 1).ToList())
            {
                var p = G.Pub(o.PubId);
                if (!p || !G.IsMySub(p)) { Cancel(o, Loc.T("Tochterfirma verloren", "subsidiary lost")); continue; }
                if (o.Kind == 8)
                {
                    var main = S.Orders.FirstOrDefault(x => x.Id == o.MainOrderId);
                    if (main == null || main.Status >= 2) { o.Status = 2; o.DoneWeek = G.Now; p.newGameInWeeks = 1; continue; }
                    o.WeeksDone++; o.Weeks = main.TotalWeeks;
                    p.newGameInWeeksORG = main.TotalWeeks; p.newGameInWeeks = Math.Max(1, main.TotalWeeks - main.WeeksDone);
                    continue;
                }
                var g = G.Game(o.GameId);
                if (!g && o.Kind != 7) { try { CreateGame(o, p); g = G.Game(o.GameId); } catch (Exception e) { Plugin.Err("RecreateGame", e); continue; } }
                var sub = EnsureSub(o.PubId);
                int remaining = Math.Max(1, o.TotalWeeks - o.WeeksDone);
                double pay = Math.Max(0, (o.TotalBudget - o.Spent) / remaining);
                if (pay > 0 && !G.CanSpend(pay))
                {
                    sub.Morale = G.Clamp(sub.Morale - 3, 0, 100);
                    if (G.Now % 4 == 0) News.Add(Loc.T($"{p.GetName()}: Budgetzahlung ausgeblieben – die Entwicklung von „{OrderTitle(o)}“ steht still.", $"{p.GetName()}: budget payment missed – development of \"{OrderTitle(o)}\" is stalled."), News.Subs, o.PubId, true);
                    continue;
                }
                G.PayGame(pay, 29, "order.budget");
                o.Spent += pay;
                Studios.OnSpend(o.PubId, pay);
                if (g) g.costs_entwicklung = (long)o.Spent;
                // Marketing ab 60 % Fortschritt
                if (o.Progress >= 0.6 && o.Marketing > o.MarketingSpent)
                {
                    int mWeeks = Math.Max(1, (int)Math.Ceiling(o.TotalWeeks * 0.4) - Math.Max(0, o.WeeksDone - (int)(o.TotalWeeks * 0.6)));
                    double m = Math.Min(o.Marketing - o.MarketingSpent, Math.Max(o.Marketing / Math.Max(1, o.TotalWeeks * 0.4), (o.Marketing - o.MarketingSpent) / mWeeks));
                    if (G.CanSpend(m))
                    {
                        G.PayGame(m, 12, "order.marketing");
                        o.MarketingSpent += m;
                        if (g) { g.costs_marketing = (long)o.MarketingSpent; g.hype = (float)ExpectedHype(o, o.MarketingSpent); }
                    }
                }
                o.WeeksDone++;
                // Crunch / Bugs
                double t = o.TotalWeeks / Math.Max(1.0, o.RefWeeks);
                if (t < 0.85) { o.Crunch = G.Clamp(o.Crunch + (0.85 - t) * 0.02, 0, 1); sub.Morale = G.Clamp(sub.Morale - (0.85 - t) * 0.8, 0, 100); }
                double b = o.TotalBudget / Math.Max(1, o.RefBudget);
                var ceo = Ceos.Of(Market.Get(o.PubId));
                double mgmt = ceo != null ? ceo.Mgmt : 50;
                if (b > 2.2) o.Bugs = G.Clamp(o.Bugs + (b - 2.2) * 0.004 * (1 - mgmt / 120.0), 0, 1);
                if (o.Crunch > 0.3) o.Bugs = G.Clamp(o.Bugs + o.Crunch * 0.006, 0, 1);
                p.newGameInWeeksORG = o.TotalWeeks;
                p.newGameInWeeks = Math.Max(1, o.TotalWeeks - o.WeeksDone);

                // Meilensteine (nur bei größeren Projekten)
                float prog = o.Progress;
                bool bigProject = o.Kind <= 4 && o.TotalWeeks >= 12;
                if (!bigProject) { if (o.Milestone < 3 && prog >= 0.9) { o.Milestone = 3; UpdateForecast(o); } }
                else if (o.Milestone == 0 && prog >= 0.33) { o.Milestone = 1; Milestone(o, p, Loc.T("Vertical Slice", "Vertical slice")); }
                else if (o.Milestone == 1 && prog >= 0.66) { o.Milestone = 2; Milestone(o, p, Loc.T("Alpha", "Alpha")); }
                else if (o.Milestone == 2 && prog >= 0.9) { o.Milestone = 3; UpdateForecast(o); }
                // Ereignisse
                else if (prog > 0.12 && prog < 0.92 && o.EventsSeen.Count < 2 && G.Chance(0.035 + (1 - mgmt / 100.0) * 0.03)) RandomEvent(o, p);

                if (o.WeeksDone >= o.TotalWeeks) Complete(o, p);
            }
            // Warteschlangen starten
            foreach (var p in MySubs)
                if (IsControlled(p.myID) && ActiveOrder(p.myID) == null)
                {
                    var next = Queued(p.myID).FirstOrDefault();
                    if (next != null && !p.FindGameInDevelopment() && !Outsource.IsHelping(p.myID)) Start(next, p);
                }
            // Moral erholt sich langsam
            foreach (var sub in S.Subs.Values) sub.Morale = G.Clamp(sub.Morale + (65 - sub.Morale) * 0.02, 0, 100);
        }

        static void Milestone(Order o, publisherScript p, string name)
        {
            UpdateForecast(o);
            var d = Decisions.Push("sub_milestone", Loc.T($"Meilenstein „{name}“: {OrderTitle(o)}", $"Milestone \"{name}\": {OrderTitle(o)}"),
                Loc.T($"{p.GetName()} hat den Meilenstein „{name}“ erreicht.\n\nPrognose: <b>{o.ForecastLo:0} – {o.ForecastHi:0} %</b> (wahrscheinlich {o.ForecastMid:0} %)\nBudget verbraucht: {G.MoneyShort(o.Spent)} von {G.MoneyShort(o.TotalBudget)}\nRestzeit: {G.Weeks(o.TotalWeeks - o.WeeksDone)}\n\nWie möchtest du weitermachen?",
                      $"{p.GetName()} reached the \"{name}\" milestone.\n\nForecast: <b>{o.ForecastLo:0} – {o.ForecastHi:0}%</b> (likely {o.ForecastMid:0}%)\nBudget used: {G.MoneyShort(o.Spent)} of {G.MoneyShort(o.TotalBudget)}\nTime left: {G.Weeks(o.TotalWeeks - o.WeeksDone)}\n\nHow do you want to proceed?"),
                Loc.T("Weiter wie geplant", "Continue as planned"),
                Loc.T($"Politur: +{Math.Max(4, o.TotalWeeks / 6)} Wochen (+{G.MoneyShort(o.TotalBudget * 0.12)})", $"Polish: +{Math.Max(4, o.TotalWeeks / 6)} weeks (+{G.MoneyShort(o.TotalBudget * 0.12)})"),
                Loc.T($"Budget +25 % nachschießen (+{G.MoneyShort(o.TotalBudget * 0.25)})", $"Add 25% budget (+{G.MoneyShort(o.TotalBudget * 0.25)})"),
                Loc.T("Umfang kürzen (−15 % Restkosten, Qualität sinkt)", "Cut scope (−15% remaining cost, lower quality)"),
                Loc.T("Projekt abbrechen", "Cancel project"));
            d.A = o.Id;
        }

        static void OnMilestoneDecision(Decision d, int opt)
        {
            var o = S.Orders.FirstOrDefault(x => x.Id == d.A); if (o == null || o.Status != 1) return;
            switch (opt)
            {
                case 1: int w = Math.Max(4, o.TotalWeeks / 6); o.ExtraWeeks += w; o.ExtraBudget += o.TotalBudget * 0.12; o.EventBonus += 2.5; o.Bugs = Math.Max(0, o.Bugs - 0.15); o.Log.Add(Loc.T($"Politurphase: +{w} Wochen", $"Polish phase: +{w} weeks")); break;
                case 2: o.ExtraBudget += o.TotalBudget * 0.25; o.Log.Add(Loc.T("Budget +25 %", "Budget +25%")); break;
                case 3: double rest = o.TotalBudget - o.Spent; o.ExtraBudget -= rest * 0.15; o.EventBonus -= 4; o.Scope *= 0.9; o.Log.Add(Loc.T("Umfang gekürzt", "Scope cut")); break;
                case 4: Cancel(o, Loc.T("vom Spieler abgebrochen", "cancelled by player")); return;
            }
            UpdateForecast(o);
        }

        // ------------------------------------------------------------------ Ereignisse
        static void RandomEvent(Order o, publisherScript p)
        {
            var pool = new List<int> { 0, 1, 2, 4, 5, 6 };
            double t = o.TotalWeeks / Math.Max(1.0, o.RefWeeks);
            if (t < 0.95) pool.Add(3);
            pool.RemoveAll(x => o.EventsSeen.Contains(x));
            if (pool.Count == 0) return;
            int e = pool[UnityEngine.Random.Range(0, pool.Count)];
            o.EventsSeen.Add(e);
            string n = OrderTitle(o), studio = p.GetName();
            double B = o.TotalBudget;
            Decision d = null;
            switch (e)
            {
                case 0:
                    d = Decisions.Push("sub_event", Loc.T("Schlüsselentwickler will gehen", "Key developer wants to leave"),
                        Loc.T($"Bei {studio} will der leitende Designer von „{n}“ zur Konkurrenz wechseln.", $"At {studio}, the lead designer of \"{n}\" wants to join a competitor."),
                        Loc.T($"Halteprämie zahlen ({G.MoneyShort(B * 0.03)})", $"Pay retention bonus ({G.MoneyShort(B * 0.03)})"), Loc.T("Gehen lassen (Qualität −3)", "Let them go (quality −3)"));
                    break;
                case 1:
                    d = Decisions.Push("sub_event", Loc.T("Technische Probleme", "Technical problems"),
                        Loc.T($"Die Engine von „{n}“ macht Probleme. Ohne Gegenmaßnahmen leidet die Qualität.", $"The engine of \"{n}\" is causing problems. Without action, quality will suffer."),
                        Loc.T("6 Wochen Verzögerung in Kauf nehmen", "Accept a 6-week delay"), Loc.T($"Externe Experten holen ({G.MoneyShort(B * 0.06)})", $"Hire external experts ({G.MoneyShort(B * 0.06)})"), Loc.T("Features streichen (Qualität −4)", "Cut features (quality −4)"));
                    break;
                case 2:
                    d = Decisions.Push("sub_event", Loc.T("Neue Feature-Idee", "New feature idea"),
                        Loc.T($"Das Team von {studio} schlägt ein ambitioniertes Feature für „{n}“ vor. Das kostet Zeit und Geld, kann das Spiel aber deutlich verbessern.", $"The {studio} team proposes an ambitious feature for \"{n}\". It costs time and money but may improve the game noticeably."),
                        Loc.T($"Umsetzen (+4 Wochen, +{G.MoneyShort(B * 0.08)})", $"Implement (+4 weeks, +{G.MoneyShort(B * 0.08)})"), Loc.T("Ablehnen", "Decline"));
                    break;
                case 3:
                    d = Decisions.Push("sub_event", Loc.T("Crunch droht", "Crunch looming"),
                        Loc.T($"Der Zeitplan von „{n}“ ist zu eng. Das Team müsste Überstunden machen.", $"The schedule of \"{n}\" is too tight. The team would need to work overtime."),
                        Loc.T("Crunch anordnen (Moral −10, mehr Bugs)", "Order crunch (morale −10, more bugs)"), Loc.T("Release verschieben (+15 % Zeit)", "Delay release (+15% time)"), Loc.T("Umfang reduzieren (Qualität −5)", "Reduce scope (quality −5)"));
                    break;
                case 4:
                    d = Decisions.Push("sub_event", Loc.T("Ergebnisse aus Fokustests", "Focus test results"),
                        Loc.T($"Testspieler haben „{n}“ ausprobiert und viele Verbesserungsvorschläge gemacht.", $"Testers played \"{n}\" and made many suggestions."),
                        Loc.T("Feedback umsetzen (+3 Wochen)", "Implement feedback (+3 weeks)"), Loc.T("Ignorieren", "Ignore"));
                    break;
                case 5:
                    d = Decisions.Push("sub_event", Loc.T("Hype-Chance", "Hype opportunity"),
                        Loc.T($"Ein Leak zu „{n}“ sorgt für Gesprächsstoff. Ein offizieller Teaser könnte das ausnutzen.", $"A leak about \"{n}\" gets people talking. An official teaser could capitalise on it."),
                        Loc.T($"Teaser veröffentlichen ({G.MoneyShort(o.Marketing * 0.05 + B * 0.01)})", $"Release teaser ({G.MoneyShort(o.Marketing * 0.05 + B * 0.01)})"), Loc.T("Nichts tun", "Do nothing"));
                    break;
                case 6:
                    d = Decisions.Push("sub_event", Loc.T("Konkurrenz kündigt ähnliches Spiel an", "Competitor announces similar game"),
                        Loc.T($"Ein Konkurrent hat ein Spiel angekündigt, das „{n}“ sehr ähnelt.", $"A competitor announced a game very similar to \"{n}\"."),
                        Loc.T("Release vorziehen (−4 Wochen, Qualität −3)", "Release earlier (−4 weeks, quality −3)"), Loc.T($"Marketing verstärken (+{G.MoneyShort(o.Marketing * 0.15)})", $"Boost marketing (+{G.MoneyShort(o.Marketing * 0.15)})"), Loc.T("Abwarten", "Wait and see"));
                    break;
            }
            if (d != null) { d.A = o.Id; d.B = e; }
        }

        static void OnEventDecision(Decision d, int opt)
        {
            var o = S.Orders.FirstOrDefault(x => x.Id == d.A); if (o == null || o.Status != 1) return;
            var sub = EnsureSub(o.PubId);
            double B = o.TotalBudget;
            switch (d.B)
            {
                case 0: if (opt == 0) { G.PayGame(B * 0.03, 29, "order.extra"); o.Spent += B * 0.03; sub.Morale += 3; } else { o.EventBonus -= 3; sub.Morale -= 5; } break;
                case 1: if (opt == 0) o.ExtraWeeks += 6; else if (opt == 1) { G.PayGame(B * 0.06, 29, "order.extra"); o.Spent += B * 0.06; } else o.EventBonus -= 4; break;
                case 2: if (opt == 0) { o.ExtraWeeks += 4; o.ExtraBudget += B * 0.08; o.EventBonus += G.Rand(1, 8); sub.Morale += 4; } else sub.Morale -= 2; break;
                case 3: if (opt == 0) { o.Crunch = G.Clamp(o.Crunch + 0.3, 0, 1); sub.Morale -= 10; o.Bugs = G.Clamp(o.Bugs + 0.1, 0, 1); } else if (opt == 1) o.ExtraWeeks += Math.Max(2, (int)(o.TotalWeeks * 0.15)); else o.EventBonus -= 5; break;
                case 4: if (opt == 0) { o.ExtraWeeks += 3; o.EventBonus += 3; o.Bugs = Math.Max(0, o.Bugs - 0.05); } break;
                case 5: if (opt == 0) { double c = o.Marketing * 0.05 + B * 0.01; G.PayGame(c, 12, "order.marketing"); o.MarketingSpent += c; var g = G.Game(o.GameId); if (g) g.hype = Mathf.Clamp(g.hype + 10, 0, 100); } break;
                case 6: if (opt == 0) { o.ExtraWeeks -= Math.Min(4, Math.Max(0, o.TotalWeeks - o.WeeksDone - 1)); o.EventBonus -= 3; } else if (opt == 1) o.Marketing += o.Marketing * 0.15; break;
            }
            sub.Morale = G.Clamp(sub.Morale, 0, 100);
            UpdateForecast(o);
        }

        // ------------------------------------------------------------------ Abschluss
        static void Complete(Order o, publisherScript p)
        {
            var g = G.Game(o.GameId);
            var sub = EnsureSub(o.PubId);
            var m = Model(o);
            double final = m.Score + o.QualitySeed;
            if (o.Vision == 4 && G.Chance(0.15)) final += G.Rand(4, 10);
            var bg = G.Game(o.BaseGameId);
            if (o.Kind == 7)
            {
                o.Status = 2; o.DoneWeek = G.Now; p.newGameInWeeks = 1;
                sub.Delivered++; sub.LastDeliveredWeek = G.Now;
                try { Seasons.LaunchFromOrder(o, G.Clamp(final, 5, 99)); } catch (Exception e) { Plugin.Err("SeasonLaunch", e); }
                return;
            }
            if (!g) { o.Status = 3; o.Log.Add("Spielobjekt fehlt"); return; }
            if (o.Kind == 4 && bg) final = 0.45 * Math.Max(20, bg.reviewTotal) + 0.55 * final;
            if (o.Kind == 5 && bg) final = Math.Max(20, bg.reviewTotal) * G.Clamp(0.8 + (m.BudgetF * m.TimeF - 0.6) * 0.45, 0.7, 1.0) + o.QualitySeed * 0.4;
            ApplyPoints(o, g, G.Clamp(final, 3, 99));
            g.costs_entwicklung = (long)o.Spent;
            g.costs_marketing = (long)o.MarketingSpent;
            g.hype = (float)ExpectedHype(o, o.MarketingSpent);
            g.ClearReview();
            if (o.Kind == 6 && bg) CopyGotyReviews(g, bg);
            p.tf_autoRelease = o.AutoRelease;
            p.tf_autoReleaseVal = 0;
            p.newGameInWeeks = 0;
            o.Status = 2; o.DoneWeek = G.Now;
            sub.Delivered++; sub.LastDeliveredWeek = G.Now;
            sub.GenreXp.TryGetValue(o.Genre, out int xp); sub.GenreXp[o.Genre] = xp + 1;
            sub.Morale = G.Clamp(sub.Morale + (o.Crunch > 0.3 ? -5 : 5), 0, 100);
            try { CallRelease(p); } catch (Exception e) { Plugin.Err("ReleaseGameInDevelopment", e); }
            News.Add(Loc.T($"{p.GetName()} hat „{g.GetNameSimple()}“ fertiggestellt.", $"{p.GetName()} has finished \"{g.GetNameSimple()}\"."), News.Subs, o.PubId, true);
        }

        static void CopyGotyReviews(gameScript g, gameScript b)
        {
            g.points_gameplay = b.points_gameplay; g.points_grafik = b.points_grafik; g.points_sound = b.points_sound; g.points_technik = b.points_technik;
            g.userNegativ = b.userNegativ; g.userPositiv = b.userPositiv;
            g.reviewGameplay = b.reviewGameplay; g.reviewGrafik = b.reviewGrafik; g.reviewSound = b.reviewSound; g.reviewSteuerung = b.reviewSteuerung; g.reviewTotal = b.reviewTotal;
            g.reviewGameplayText = b.reviewGameplayText; g.reviewGrafikText = b.reviewGrafikText; g.reviewSoundText = b.reviewSoundText; g.reviewSteuerungText = b.reviewSteuerungText; g.reviewTotalText = b.reviewTotalText;
        }

        public static void Cancel(Order o, string reason)
        {
            if (o.Status >= 2) return;
            if (o.Kind == 8) { var mo = S.Orders.FirstOrDefault(x => x.Id == o.MainOrderId); if (mo != null) mo.Support.Remove(o.PubId); }
            foreach (var so in S.Orders.Where(x => x.Kind == 8 && x.MainOrderId == o.Id && x.Status == 1).ToList()) { so.Status = 3; so.DoneWeek = G.Now; var sp = G.Pub(so.PubId); if (sp) sp.newGameInWeeks = 1; }
            var g = G.Game(o.GameId);
            if (g && g.inDevelopment)
            {
                try { g.gameObject.tag = "GameRemoved"; UnityEngine.Object.Destroy(g.gameObject); G.Games.FindGames(); } catch { }
            }
            var p = G.Pub(o.PubId);
            if (p) { p.newGameInWeeks = 1; }
            o.Status = 3; o.DoneWeek = G.Now;
            o.Log.Add(reason);
            News.Add(Loc.T($"Auftrag „{OrderTitle(o)}“ abgebrochen ({reason}). Bereits gezahlt: {G.MoneyShort(o.Spent + o.MarketingSpent)}.", $"Order \"{OrderTitle(o)}\" cancelled ({reason}). Already paid: {G.MoneyShort(o.Spent + o.MarketingSpent)}."), News.Subs, o.PubId, true);
            G.InvalidateCaches();
        }

        /// <summary>Ergebnis nach dem Release festhalten (Wertung, Verkäufe).</summary>
        public static void OnRelease(gameScript g)
        {
            var o = OrderForGame(g.myID); if (o == null) return;
            o.ReviewResult = g.reviewTotal;
            if (S.Subs.TryGetValue(o.PubId, out var sub)) sub.ReviewSum += g.reviewTotal;
            if (o.DayOnePass) PassDeals.TryAddOwnGame(g);
        }

        public static void Monthly()
        {
            foreach (var o in S.Orders.Where(x => x.Status == 2 && x.GameId >= 0))
            {
                var g = G.Game(o.GameId); if (!g) continue;
                o.UnitsResult = g.sellsTotal;
                o.RevenueResult = g.sellsTotal * Econ.NetPerUnit(g, G.YearF);
            }
        }
    }
}
