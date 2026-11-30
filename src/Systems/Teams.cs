using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Entwicklerteams (seit 1.9): Räume (Entwicklung, Grafik, Sound, Motion Capture, QA) gehören fest zu einem Team.
    /// Startet ein Entwicklungsraum des Teams ein Spiel, legen die übrigen Räume selbst los:
    /// alle offenen Pakete kaufen (wie „Alles aktivieren“ im Raummenü), danach Polishing –
    /// die QA zuerst Bugfixing. Weitere Räume gleichen Typs unterstützen den ersten.
    /// Die Mod greift nur ein, wenn ein Raum frei ist oder poliert/Bugs fixt/unterstützt –
    /// laufende Paketaufträge, Forschung, Aufträge usw. bleiben unangetastet.
    /// </summary>
    public static class Teams
    {
        public const int Dev = 1, Qa = 3, Gfx = 4, Sfx = 5, Mocap = 10;
        public static readonly int[] Types = { Dev, Gfx, Sfx, Mocap, Qa };

        public static bool On { get { try { return Cfg.DevTeams.Value && G.M && !G.M.multiplayer; } catch { return false; } } }
        static TeamState T => State.S.X.Teams;
        public static List<DevTeam> All => State.S?.X?.Teams?.Teams ?? new List<DevTeam>();

        public static readonly Color[] Colors =
        {
            new Color(0.20f, 0.45f, 0.85f), new Color(0.85f, 0.35f, 0.20f), new Color(0.25f, 0.65f, 0.30f), new Color(0.60f, 0.35f, 0.75f),
            new Color(0.90f, 0.65f, 0.10f), new Color(0.15f, 0.65f, 0.70f), new Color(0.80f, 0.25f, 0.50f), new Color(0.45f, 0.45f, 0.45f),
        };

        public static bool IsTeamType(int typ) => typ == Dev || typ == Qa || typ == Gfx || typ == Sfx || typ == Mocap;

        public static string TypeName(int typ)
        {
            switch (typ)
            {
                case Dev: return Loc.T("Entwicklung", "Development");
                case Qa: return Loc.T("Qualitätssicherung", "Quality assurance");
                case Gfx: return Loc.T("Grafikstudio", "Graphics studio");
                case Sfx: return Loc.T("Soundstudio", "Sound studio");
                case Mocap: return "Motion Capture";
                default: return "?";
            }
        }
        public static string TypeShort(int typ) => typ == Dev ? Loc.T("Entw.", "Dev") : typ == Qa ? "QA" : typ == Gfx ? Loc.T("Grafik", "Art") : typ == Sfx ? "Sound" : "MoCap";
        public static string TypeIcon(int typ) => typ == Dev ? "iconDevelopment" : typ == Qa ? "iconQA" : typ == Gfx ? "iconGrafikstudio" : typ == Sfx ? "iconSoundstudio" : "iconMoCap1";

        /// <summary>Bereich der Auslagerung zum Raumtyp (für Paketkosten und offene Pakete).</summary>
        static int OutKind(int typ) => typ == Gfx ? Outsource.KGfx : typ == Sfx ? Outsource.KSfx : typ == Mocap ? Outsource.KMocap : Outsource.KQa;

        // ================================================================== Räume
        public static IEnumerable<roomScript> AllRooms()
        {
            if (!G.M || G.M.arrayRoomScripts == null) yield break;
            foreach (var r in G.M.arrayRoomScripts) if (r && IsTeamType(r.typ)) yield return r;
        }

        public static roomScript Room(int id)
        {
            if (!G.M || G.M.arrayRoomScripts == null) return null;
            foreach (var r in G.M.arrayRoomScripts) if (r && r.myID == id) return r;
            return null;
        }

        public static string RoomName(roomScript r)
        {
            if (!r) return "?";
            if (!string.IsNullOrEmpty(r.myName)) return r.myName;
            int n = 1;
            foreach (var o in AllRooms().Where(x => x.typ == r.typ).OrderBy(x => x.myID)) { if (o == r) break; n++; }
            return TypeName(r.typ) + " " + n;
        }

        public static DevTeam Get(int id) => All.FirstOrDefault(t => t.Id == id);
        public static DevTeam TeamOf(roomScript r) => r && T.RoomTeam.TryGetValue(r.myID, out int id) ? Get(id) : null;

        public static List<roomScript> RoomsOf(DevTeam t)
        {
            var res = new List<roomScript>();
            if (t == null) return res;
            foreach (var kv in T.RoomTeam.Where(k => k.Value == t.Id))
            {
                var r = Room(kv.Key);
                if (r) res.Add(r);
            }
            return res.OrderBy(r => Array.IndexOf(Types, r.typ)).ThenBy(r => T.RoomOrder.TryGetValue(r.myID, out int o) ? o : int.MaxValue).ToList();
        }

        public static DevTeam Create(string name = null)
        {
            var t = new DevTeam { Id = T.NextId++, CreatedWeek = G.Now };
            t.Name = string.IsNullOrWhiteSpace(name) ? "Team " + t.Id : name.Trim();
            var used = new HashSet<int>(All.Select(x => x.Color));
            t.Color = Enumerable.Range(0, Colors.Length).FirstOrDefault(i => !used.Contains(i));
            T.Teams.Add(t);
            return t;
        }

        public static void Delete(DevTeam t)
        {
            if (t == null) return;
            foreach (var k in T.RoomTeam.Where(x => x.Value == t.Id).Select(x => x.Key).ToList()) { T.RoomTeam.Remove(k); T.RoomOrder.Remove(k); }
            T.Teams.Remove(t);
        }

        public static void Assign(roomScript r, DevTeam t)
        {
            if (!r) return;
            if (t == null) { T.RoomTeam.Remove(r.myID); T.RoomOrder.Remove(r.myID); return; }
            if (T.RoomTeam.TryGetValue(r.myID, out int old) && old == t.Id) return;
            T.RoomTeam[r.myID] = t.Id;
            T.RoomOrder[r.myID] = T.NextOrder++;
            _next = 0;   // gleich prüfen
        }

        // ================================================================== Kennzahlen
        public static int Members(roomScript r) => r ? Math.Max(0, r.mitarbeiterZugeteilt) : 0;

        public static long Salaries(roomScript r)
        {
            long s = 0;
            if (!r) return 0;
            foreach (var c in G.Employees) { try { if (c && c.roomID == r.myID) s += c.GetGehalt(); } catch { } }
            return s;
        }

        public static long RoomCosts(roomScript r)
        {
            long s = 0;
            if (!r || !G.M || G.M.arrayObjectScripts == null) return 0;
            double f = 1; try { f = Workforce.OfficeCostFactor(); } catch { }
            foreach (var o in G.M.arrayObjectScripts) { try { if (o && o.myRoomID == r.myID && o.monatsKosten > 0) s += (long)Math.Round(o.monatsKosten * f); } catch { } }
            return s;
        }

        public static long MonthlyCost(DevTeam t) => RoomsOf(t).Sum(r => Salaries(r) + RoomCosts(r));
        public static int MemberCount(DevTeam t) => RoomsOf(t).Sum(Members);

        public static gameScript CurrentGame(DevTeam t) => t != null && t.CurrentGame >= 0 ? G.Game(t.CurrentGame) : null;

        // ================================================================== Was macht ein Raum?
        public static string Activity(roomScript r)
        {
            if (!r) return "–";
            if (r.pause) return Loc.T("pausiert", "paused");
            var go = TaskObject(r);
            if (!go) return UI.Tbl.Gray(Loc.T("frei", "idle"));
            try
            {
                var tg = go.GetComponent<taskGame>();
                if (tg) { var g = G.Game(tg.gameID); return g ? Loc.T($"entwickelt „{g.GetNameSimple()}“ ({g.GetProzentGesamt():0} %)", $"developing \"{g.GetNameSimple()}\" ({g.GetProzentGesamt():0}%)") : Loc.T("entwickelt", "developing"); }
                var pg = PackageTarget(go, out int open);
                if (pg >= 0) { var g = G.Game(pg); return Loc.T($"Pakete für „{Name(g)}“ ({open} offen)", $"packages for \"{Name(g)}\" ({open} left)"); }
                var po = go.GetComponent<taskPolishing>();
                if (po) return Loc.T($"Polishing „{Name(G.Game(po.targetID))}“", $"polishing \"{Name(G.Game(po.targetID))}\"");
                var bf = go.GetComponent<taskBugfixing>();
                if (bf) { var g = G.Game(bf.targetID); return Loc.T($"Bugfixing „{Name(g)}“ ({(g ? g.points_bugs : 0):0} Bugs)", $"bugfixing \"{Name(g)}\" ({(g ? g.points_bugs : 0):0} bugs)"); }
                var un = go.GetComponent<taskUnterstuetzen>();
                if (un) return Loc.T("unterstützt ", "supports ") + RoomName(Room(un.roomID));
                if (go.GetComponent<taskWait>()) return UI.Tbl.Gray(Loc.T("wartet", "waiting"));
            }
            catch { }
            return Loc.T("andere Aufgabe", "other task");
        }

        static string Name(gameScript g) => g ? g.GetNameSimple() : "?";

        /// <summary>Aufgabenobjekt des Raums (oder null, wenn der Raum frei ist).</summary>
        static GameObject TaskObject(roomScript r)
        {
            if (!r || r.taskID == -1) return null;
            if (r.taskGameObject) return r.taskGameObject;
            var go = GameObject.Find("Task_" + r.taskID);
            if (go) r.taskGameObject = go;
            return go;
        }

        /// <summary>Ziel-Spiel eines Paketauftrags (Grafik/Sound/MoCap/QA) oder −1.</summary>
        static int PackageTarget(GameObject go, out int open)
        {
            open = 0;
            var a = go.GetComponent<taskGrafikVerbessern>(); if (a) { open = a.adds.Count(x => x) + (a.aktuellerAdd >= 0 ? 1 : 0); return a.targetID; }
            var b = go.GetComponent<taskSoundVerbessern>(); if (b) { open = b.adds.Count(x => x) + (b.aktuellerAdd >= 0 ? 1 : 0); return b.targetID; }
            var c = go.GetComponent<taskAnimationVerbessern>(); if (c) { open = c.adds.Count(x => x) + (c.aktuellerAdd >= 0 ? 1 : 0); return c.targetID; }
            var d = go.GetComponent<taskGameplayVerbessern>(); if (d) { open = d.adds.Count(x => x) + (d.aktuellerAdd >= 0 ? 1 : 0); return d.targetID; }
            return -1;
        }

        // ================================================================== Automatik
        static float _next;

        /// <summary>Aus Runtime.Update: alle 1,5 s die Teams prüfen.</summary>
        public static void Tick()
        {
            if (!On || State.S == null) return;
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1.5f;
            foreach (var t in All.ToList())
            {
                try { TickTeam(t); }
                catch (Exception e) { Plugin.Err("Team " + t.Name, e); }
            }
        }

        static void TickTeam(DevTeam t)
        {
            var rooms = RoomsOf(t);
            if (rooms.Count == 0) return;
            // Spiel des Teams: erster Entwicklungsraum, der gerade ein eigenes Spiel entwickelt
            gameScript game = null; roomScript lead = null;
            foreach (var r in rooms.Where(x => x.typ == Dev))
            {
                var go = TaskObject(r); if (!go) continue;
                var tg = go.GetComponent<taskGame>(); if (!tg) continue;
                var g = G.Game(tg.gameID);
                if (g && g.inDevelopment && g.developerID == G.PlayerId) { game = g; lead = r; break; }
            }
            if (!game) { FinishCurrent(t); OfferNextGame(t, rooms); return; }
            if (t.CurrentGame != game.myID)
            {
                FinishCurrent(t);
                t.CurrentGame = game.myID; t.CurrentSince = G.Now;
                if (!t.Games.Any(x => x.GameId == game.myID)) t.Games.Add(new TeamGame { GameId = game.myID, Name = game.GetNameSimple(), StartWeek = G.Now, Genre = game.maingenre });
                if (t.Auto) G.Ticker(Loc.T($"{t.Name} startet „{game.GetNameSimple()}“ – die Räume des Teams legen los.", $"{t.Name} starts \"{game.GetNameSimple()}\" – the team's rooms get to work."));
            }
            if (!t.Auto) return;

            // weitere Entwicklungsräume unterstützen den führenden
            if (t.SupportRooms)
                foreach (var r in rooms.Where(x => x.typ == Dev && x != lead))
                    if (Free(r, game, lead)) Support(r, lead);

            foreach (int typ in new[] { Gfx, Sfx, Mocap, Qa })
            {
                var list = rooms.Where(x => x.typ == typ && !x.pause).ToList();
                if (list.Count == 0) continue;
                var first = list[0];
                HandleLead(t, first, typ, game);
                if (!t.SupportRooms) continue;
                foreach (var r in list.Skip(1))
                    if (TaskObject(first) && Free(r, game, first)) Support(r, first);
            }
        }

        // ================================================================== Seit 1.10: Kennzahlen, Erfahrung, nächstes Spiel

        /// <summary>Ergebnis eines Team-Spiels: Umsatz minus alle Kosten (wie in den Spiel-Details).</summary>
        public static long Result(TeamGame rec)
        {
            var g = G.Game(rec.GameId);
            try { return g ? g.umsatzTotal - (g.costs_entwicklung + g.costs_mitarbeiter + g.costs_marketing + g.costs_enginegebuehren + g.costs_server + g.costs_production + g.costs_updates) : 0; } catch { return 0; }
        }

        static IEnumerable<TeamGame> Finished(DevTeam t) => t.Games.Where(x => x.Review > 0);
        public static double AvgReview(DevTeam t) { var l = Finished(t).ToList(); return l.Count == 0 ? 0 : l.Average(x => x.Review); }
        public static double AvgResult(DevTeam t) { var l = Finished(t).ToList(); return l.Count == 0 ? 0 : l.Average(x => (double)Result(x)); }

        /// <summary>Genre-Erfahrung: fertige Team-Spiele je Hauptgenre.</summary>
        public static Dictionary<int, int> GenreXp(DevTeam t)
        {
            var d = new Dictionary<int, int>();
            foreach (var rec in Finished(t))
            {
                int gen = rec.Genre;
                if (gen < 0) { var g = G.Game(rec.GameId); if (g) gen = rec.Genre = g.maingenre; }
                if (gen >= 0) d[gen] = (d.TryGetValue(gen, out var n) ? n : 0) + 1;
            }
            return d;
        }

        /// <summary>Erfahrungsbonus auf die Punkte: +1 % je früherem Team-Spiel im selben Hauptgenre, höchstens +5 %.</summary>
        public const double XpPerGame = 0.01, XpMax = 0.05;
        public static double XpBonus(DevTeam t, int genre, int exceptGame)
            => Math.Min(XpMax, Finished(t).Count(x => x.GameId != exceptGame && (x.Genre >= 0 ? x.Genre : (G.Game(x.GameId) ? G.Game(x.GameId).maingenre : -1)) == genre) * XpPerGame);

        /// <summary>Aus dem Prefix von gameScript.CalcReview: Erfahrungsbonus einmalig auf die Punkte des Spiels.</summary>
        public static void ApplyXp(gameScript g)
        {
            if (!On || State.S == null || !g || g.developerID != G.PlayerId) return;
            foreach (var t in All)
            {
                var rec = t.Games.FirstOrDefault(x => x.GameId == g.myID);
                if (rec == null || rec.BonusApplied) continue;
                rec.BonusApplied = true;
                if (rec.Genre < 0) rec.Genre = g.maingenre;
                double b = XpBonus(t, g.maingenre, g.myID);
                rec.Bonus = b;
                if (b <= 0) return;
                float f = (float)(1 + b);
                g.points_gameplay *= f; g.points_grafik *= f; g.points_sound *= f; g.points_technik *= f;
                G.Ticker(Loc.T($"{t.Name}: Genre-Erfahrung bringt „{g.GetNameSimple()}“ +{b * 100:0} % Punkte.", $"{t.Name}: genre experience gives \"{g.GetNameSimple()}\" +{b * 100:0}% points."));
                return;
            }
        }

        /// <summary>
        /// Nach dem Release des letzten Team-Spiels einmalig das Fenster „Neues Spiel“ für einen freien
        /// Entwicklungsraum des Teams öffnen (Option „Nächstes Spiel anbieten“).
        /// </summary>
        static void OfferNextGame(DevTeam t, List<roomScript> rooms)
        {
            if (!t.NextGamePrompt || !G.Gui) return;
            var last = t.Games.OrderByDescending(x => x.StartWeek).FirstOrDefault();
            if (last == null || last.GameId == t.PromptedAfter) return;
            var lg = G.Game(last.GameId);
            if (lg && lg.inDevelopment) return;
            var room = rooms.FirstOrDefault(r => r.typ == Dev && !r.pause && !TaskObject(r));
            if (!room) return;
            if (G.Gui.menuOpen || UI.Windows.AnyOpen) return;
            t.PromptedAfter = last.GameId;
            try
            {
                var go = G.Gui.uiObjects[56];
                G.Gui.OpenMenu(false);
                G.Gui.ActivateMenu(go);
                var dg = go.GetComponent<Menu_DevGame>();
                dg.InitNewGame(room, 0);
                try { dg.uiObjects[14].GetComponent<UnityEngine.UI.Text>().text = G.Txt.GetText(318); } catch { }
                G.Ticker(Loc.T($"{t.Name} ist frei – plane das nächste Spiel (Tipp: „Konzept automatisch“).", $"{t.Name} is free – plan the next game (tip: \"auto concept\")."));
            }
            catch (Exception e) { Plugin.Err("Team.NextGame", e); }
        }

        static void FinishCurrent(DevTeam t)
        {
            if (t.CurrentGame < 0) return;
            var rec = t.Games.FirstOrDefault(x => x.GameId == t.CurrentGame);
            if (rec != null && rec.EndWeek < 0) rec.EndWeek = G.Now;
            t.CurrentGame = -1;
        }

        /// <summary>
        /// Darf die Mod dem Raum eine neue Aufgabe geben? Ja, wenn er frei ist, wartet oder poliert/Bugs fixt
        /// bzw. unterstützt, aber nicht schon für dieses Spiel bzw. diesen Raum.
        /// </summary>
        static bool Free(roomScript r, gameScript game, roomScript supportTarget = null)
        {
            if (!r || r.pause) return false;
            var go = TaskObject(r);
            if (!go) return true;
            if (go.GetComponent<taskWait>()) return true;
            var po = go.GetComponent<taskPolishing>();
            if (po) return supportTarget != null || po.targetID != game.myID;
            var bf = go.GetComponent<taskBugfixing>();
            if (bf) return supportTarget != null || bf.targetID != game.myID;
            var un = go.GetComponent<taskUnterstuetzen>();
            if (un)
            {
                if (supportTarget != null && un.roomID == supportTarget.myID) return false;
                // nur eigene (Team-)Unterstützungen umhängen, keine von Hand gesetzten nach außen
                var target = Room(un.roomID);
                return !target || TeamOf(target) == TeamOf(r);
            }
            return false;
        }

        static void HandleLead(DevTeam t, roomScript r, int typ, gameScript game)
        {
            var go = TaskObject(r);
            if (go)
            {
                int pt = PackageTarget(go, out _);
                if (pt >= 0) return;   // Paketauftrag läuft (für dieses oder ein anderes Spiel) – nicht stören
                var po = go.GetComponent<taskPolishing>();
                var bf = go.GetComponent<taskBugfixing>();
                if ((po && po.targetID == game.myID) || (bf && bf.targetID == game.myID))
                {
                    // neue Pakete (z. B. Team erst während der Entwicklung gebildet) haben Vorrang
                    if (t.BuyPackages && StartPackages(t, r, typ, game)) return;
                    if (po && typ == Qa && game.points_bugs >= 5) { Replace(r); StartBugfix(r, game); }
                    else if (bf && t.QaPolish && game.points_bugs <= 0) { Replace(r); StartPolishing(r, game); }
                    return;
                }
                if (!Free(r, game)) return;
            }
            // freie Pakete kaufen
            if (t.BuyPackages && StartPackages(t, r, typ, game)) return;
            if (TaskObject(r) && Free(r, game) == false) return;
            Replace(r);
            if (typ == Qa && (game.points_bugs > 0 || !t.QaPolish)) StartBugfix(r, game);
            else StartPolishing(r, game);
        }

        /// <summary>Pleite-Bremse greift, wenn höchstens so viele Monate bis zur Pleite bleiben.</summary>
        public const int BrakeMonths = 6;

        static bool StartPackages(DevTeam t, roomScript r, int typ, gameScript game)
        {
            int kind = OutKind(typ);
            if (kind == Outsource.KMocap && !Outsource.MocapUnlocked) return false;
            var slots = Outsource.OpenSlots(game, kind, out _);
            if (slots.Count == 0) return false;
            var buy = new List<int>(); long total = 0;
            long money = G.UnlimitedMoney ? long.MaxValue / 4 : G.Money;
            // Pleite-Bremse: kurz vor der Übernahme durch die Bank keine neuen Pakete mehr (seit 1.10)
            int broke = G.MonthsToBankruptcy;
            if (t.BankruptcyBrake && broke >= 0 && broke <= BrakeMonths)
            {
                Note(t, Loc.T($"Pleite-Bremse: nur noch {broke} Monat(e) bis zur Pleite – keine neuen Pakete.", $"Bankruptcy brake: only {broke} month(s) until bankruptcy – no new packages."));
                return false;
            }
            // Ohne Rücklage („auch im Minus“) wird immer gekauft, auch wenn das Konto dadurch ins Minus rutscht.
            bool reserve = t.MinCash > 0;
            foreach (int s in slots)
            {
                if (!Outsource.MenuData(kind, s, game, out int cost, out _)) continue;
                if (reserve && money - total - cost < t.MinCash) continue;
                buy.Add(s); total += cost;
            }
            if (buy.Count == 0)
            {
                if (reserve) Note(t, Loc.T($"Pakete für „{game.GetNameSimple()}“ warten auf Geld über der Rücklage ({TypeName(typ)}).", $"Packages for \"{game.GetNameSimple()}\" are waiting for money above the reserve ({TypeName(typ)})."));
                return false;
            }
            Replace(r);
            G.M.Pay(total, 10);
            t.PackageSpend += total;
            var rec = t.Games.FirstOrDefault(x => x.GameId == game.myID); if (rec != null) rec.Packages += total;
            int id; GameObject tgo;
            switch (typ)
            {
                case Gfx:
                    {
                        var k = G.Gui.AddTask_GrafikVerbessern(); k.Init(false); k.targetID = game.myID;
                        foreach (int s in buy) k.adds[s] = true;
                        id = k.myID; tgo = k.gameObject; k.FindNewAdd(); break;
                    }
                case Sfx:
                    {
                        var k = G.Gui.AddTask_SoundVerbessern(); k.Init(false); k.targetID = game.myID;
                        foreach (int s in buy) k.adds[s] = true;
                        id = k.myID; tgo = k.gameObject; k.FindNewAdd(); break;
                    }
                case Mocap:
                    {
                        var k = G.Gui.AddTask_AnimationVerbessern(); k.Init(false); k.targetID = game.myID;
                        foreach (int s in buy) k.adds[s] = true;
                        id = k.myID; tgo = k.gameObject; k.FindNewAdd(); break;
                    }
                default:
                    {
                        var k = G.Gui.AddTask_GameplayVerbessern(); k.Init(false); k.targetID = game.myID;
                        foreach (int s in buy) k.adds[s] = true;
                        k.autoBugfix = true;
                        id = k.myID; tgo = k.gameObject; k.FindNewAdd(); break;
                    }
            }
            r.taskID = id; r.taskGameObject = tgo;
            if (buy.Count < slots.Count) Note(t, Loc.T($"{buy.Count} von {slots.Count} Paketen gekauft – Rest wartet auf Geld ({TypeName(typ)}).", $"Bought {buy.Count} of {slots.Count} packages – the rest waits for money ({TypeName(typ)})."));
            return true;
        }

        static void Note(DevTeam t, string text)
        {
            if (t.LastNote == text && G.Now - t.LastNoteWeek < 4) return;
            t.LastNote = text; t.LastNoteWeek = G.Now;
        }

        /// <summary>Bisherige (ersetzbare) Aufgabe des Raums beenden.</summary>
        static void Replace(roomScript r)
        {
            var go = TaskObject(r);
            if (go)
            {
                try
                {
                    var po = go.GetComponent<taskPolishing>(); if (po) po.Abbrechen();
                    var bf = go.GetComponent<taskBugfixing>(); if (bf) bf.Abbrechen();
                    var un = go.GetComponent<taskUnterstuetzen>(); if (un) un.Abbrechen();
                    var w = go.GetComponent<taskWait>(); if (w) UnityEngine.Object.Destroy(go);
                }
                catch (Exception e) { Plugin.Err("Team.Replace", e); }
            }
            r.taskID = -1; r.taskGameObject = null;
        }

        static void StartPolishing(roomScript r, gameScript g)
        {
            var k = G.Gui.AddTask_Polishing(); k.Init(false);
            k.targetID = g.myID; k.points = 200f; k.pointsLeft = k.points;
            r.taskGameObject = k.gameObject; r.taskID = k.myID;
        }

        static void StartBugfix(roomScript r, gameScript g)
        {
            var k = G.Gui.AddTask_Bugfixing(); k.Init(false);
            k.targetID = g.myID; k.points = 5f; k.pointsLeft = k.points;
            r.taskGameObject = k.gameObject; r.taskID = k.myID;
        }

        static void Support(roomScript r, roomScript target)
        {
            if (!r || !target || r == target || r.typ != target.typ) return;
            Replace(r);
            var k = G.Gui.AddTask_Unterstuetzen(); k.Init(false);
            k.roomID = target.myID;
            r.taskID = k.myID; r.taskGameObject = k.gameObject;
        }

        // ================================================================== Wöchentlich
        public static void Weekly()
        {
            if (!On || State.S == null) return;
            // Räume, die es nicht mehr gibt (abgerissen), aus den Teams nehmen – nur wenn die Raumliste geladen ist
            if (G.M && G.M.arrayRoomScripts != null && G.M.arrayRoomScripts.Any(r => r))
            {
                foreach (var id in T.RoomTeam.Keys.ToList())
                {
                    var r = Room(id);
                    if (!r || !IsTeamType(r.typ)) { T.RoomTeam.Remove(id); T.RoomOrder.Remove(id); }
                }
            }
            // Wertungen der fertigen Spiele nachtragen
            foreach (var t in All)
                foreach (var rec in t.Games.Where(x => x.Review <= 0))
                {
                    var g = G.Game(rec.GameId);
                    if (g && !g.inDevelopment && g.reviewTotal > 0) { rec.Review = g.reviewTotal; rec.Name = g.GetNameSimple(); if (rec.EndWeek < 0) rec.EndWeek = G.Now; }
                }
        }

        public static long Revenue(TeamGame rec)
        {
            var g = G.Game(rec.GameId);
            try { return g ? g.umsatzTotal : 0; } catch { return 0; }
        }
    }
}
