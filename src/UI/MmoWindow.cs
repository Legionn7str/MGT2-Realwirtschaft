using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>MMO-Pflege (seit 1.15): Inhalt, Zustand, Zufriedenheit, Add-on-Müdigkeit, Live-Team-Patches.</summary>
    public class MmoWindow : ModWindow
    {
        protected override string Title => Loc.T("MMO-Pflege & Patches", "MMO care & patches");
        protected override string IconName => "iconMMOWorld";
        protected override Vector2 Size => new Vector2(1240, 820);

        int _sel = -1;

        public void ShowGame(int id) { _sel = id; Open(); }

        static Color Col(double v) => UiKit.ValueColor(v / 100.0);

        protected override void Build(RectTransform body)
        {
            if (!State.Active || !MmoCare.On) { UiKit.NoEntry(body, Loc.T("Die MMO-Pflege ist für diesen Spielstand ausgeschaltet (Features).", "MMO care is switched off for this save (features).")); return; }
            var list = MmoCare.MyMmos().OrderByDescending(g => g.isOnMarket).ThenByDescending(g => g.abonnements).ToList();
            if (list.Count == 0)
            {
                UiKit.NoEntry(body, Loc.T("Du hast kein eigenes MMO. Sobald eins erscheint, pflegst du es hier: Inhalt, Zustand, Patches und Add-ons.", "You don't have an own MMO. Once one is out, you care for it here: content, state, patches and add-ons."));
                Explain(body);
                return;
            }
            var g = list.FirstOrDefault(x => x.myID == _sel) ?? list[0];
            _sel = g.myID;

            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 360, 0);
            var right = UiKit.ScrollCol(cols, -1, 1);

            UiKit.Header(left, Loc.T("Deine MMOs", "Your MMOs"), "iconGames");
            foreach (var x in list)
            {
                var xx = x;
                var i = MmoCare.Find(x.myID);
                var row = UiKit.Row(left, 46, () => { _sel = xx.myID; Rebuild(); }, x.myID == _sel);
                double sat = i != null ? MmoCare.Sat(i) : 0;
                UiKit.Label(row, "<b>" + x.GetNameSimple() + "</b>\n" + Tbl.Gray(x.isOnMarket ? Loc.T($"{G.Num(x.abonnements)} Abonnenten", $"{G.Num(x.abonnements)} subscribers") : Loc.T("in Entwicklung", "in development")), 13, 210);
                if (i != null && x.isOnMarket) UiKit.Bar(row, (float)(sat / 100), Col(sat), sat.ToString("0"), 110, 16);
            }
            Explain(left);

            if (!g.isOnMarket) { UiKit.NoEntry(right, Loc.T("Dieses MMO ist noch in Entwicklung. Die Pflege beginnt mit dem Release.", "This MMO is still in development. Care starts with the release.")); return; }
            var inf = MmoCare.Info(g);
            UiKit.Header(right, g.GetNameWithTag(), "iconGames");
            string wk = inf.LastNet >= 0 ? Tbl.Green("+" + G.Num(inf.LastNet)) : Tbl.Red(G.Num(inf.LastNet));
            UiKit.KV(right, Loc.T("Abonnenten", "Subscribers"), $"<b>{G.Num(g.abonnements)}</b>" + Tbl.Gray(Loc.T($"  · Rekord {G.Num(g.bestAbonnements)}", $"  · record {G.Num(g.bestAbonnements)}")), 230);
            UiKit.KV(right, Loc.T("Letzte Woche", "Last week"), wk + Tbl.Gray(Loc.T($"  (Abwanderung −{G.Num(inf.LastChurn)}, Rückkehrer +{G.Num(inf.LastInflow)}, Verkäufe und Add-ons extra)", $"  (churn −{G.Num(inf.LastChurn)}, returning +{G.Num(inf.LastInflow)}, sales and add-ons extra)")), 230);
            double sat2 = MmoCare.Sat(inf);
            Meter(right, Loc.T("Inhalt", "Content"), inf.Content, Loc.T("Was es zu tun gibt. Die Spieler verbrauchen ihn jede Woche; Add-ons und Inhaltsupdates füllen ihn auf.", "What there is to do. Players use it up every week; add-ons and content updates refill it."));
            Meter(right, Loc.T("Zustand", "State"), inf.Tech, Loc.T("Bugs, Balance, Server, Vertrauen. Verschleißt langsam, jedes Add-on bringt neue Baustellen; Patches halten ihn hoch.", "Bugs, balance, servers, trust. Wears slowly, every add-on brings new problems; patches keep it high."));
            Meter(right, Loc.T("Zufriedenheit", "Satisfaction"), sat2, Loc.T("55 % Inhalt, 45 % Zustand. Bestimmt Abwanderung und Rückkehrer.", "55% content, 45% state. Drives churn and returning players."));
            double rate = 0.010 + 0.040 * (1 - sat2 / 100) + (inf.BacklashUntil >= G.Now ? 0.012 : 0);
            UiKit.Para(right, Tbl.Gray(Loc.T($"Abwanderung bei dieser Zufriedenheit: etwa {rate * 100:0.0} % pro Woche (vor Wertung und Konkurrenz). Gut gepflegt hält ein MMO Jahrzehnte.", $"Churn at this satisfaction: about {rate * 100:0.0}% per week (before rating and competition). Well cared for, an MMO lasts decades.")), 12);
            if (inf.BacklashUntil >= G.Now) UiKit.Para(right, Tbl.Red(Loc.T($"Abzocke-Vorwurf bis {G.MonthYear(inf.BacklashUntil)}: mehr Abwanderung.", $"Cash-grab backlash until {G.MonthYear(inf.BacklashUntil)}: more churn.")), 13);
            if (inf.EventUntil >= G.Now) UiKit.Para(right, Tbl.Green(Loc.T($"Saison-Event läuft bis {G.MonthYear(inf.EventUntil)}: mehr Rückkehrer.", $"Seasonal event until {G.MonthYear(inf.EventUntil)}: more returning players.")), 13);

            UiKit.Header(right, Loc.T("Add-ons", "Add-ons"), "iconMMOWorld");
            var pw = UiKit.HBox(right, 24, 8);
            UiKit.Label(pw, Loc.T("Patch-Arbeit seit dem letzten Add-on", "Patch work since the last add-on"), 14, 300);
            UiKit.Bar(pw, (float)Math.Min(1, inf.PatchWork), inf.PatchWork >= 1 ? new Color(0.25f, 0.65f, 0.25f) : new Color(0.95f, 0.65f, 0.15f), $"{inf.PatchWork * 100:0} %", 200, 18);
            double f = MmoCare.Fatigue(g, inf);
            UiKit.Para(right, (f < 0.05 ? Tbl.Green(MmoCare.Readiness(g, inf)) : f < 0.5 ? "<color=#A46000>" + MmoCare.Readiness(g, inf) + "</color>" : Tbl.Red(MmoCare.Readiness(g, inf))), 13);
            var dev = MmoCare.AddonsInDev(g);
            if (dev.Count > 0 && f >= 0.05) UiKit.Para(right, Tbl.Red(Loc.T($"In Entwicklung: {string.Join(", ", dev.Select(x => "„" + x.GetNameSimple() + "“"))} – bring vorher noch einen großen Patch!", $"In development: {string.Join(", ", dev.Select(x => "\"" + x.GetNameSimple() + "\""))} – ship a big patch before it!")), 13);
            UiKit.KV(right, Loc.T("Bisher", "So far"), Loc.T($"{inf.AddonCount} Add-ons, {inf.PatchCount} Patches", $"{inf.AddonCount} add-ons, {inf.PatchCount} patches")
                + (inf.LastPatchWeek >= 0 ? Tbl.Gray(Loc.T($" · letzter Patch {G.MonthYear(inf.LastPatchWeek)}", $" · last patch {G.MonthYear(inf.LastPatchWeek)}")) : "")
                + (inf.LastAddonWeek >= 0 ? Tbl.Gray(Loc.T($" · letztes Add-on {G.MonthYear(inf.LastAddonWeek)}", $" · last add-on {G.MonthYear(inf.LastAddonWeek)}")) : ""), 230);

            if (F2p.On)
            {
                string v = F2p.ConvertVerdict(g, out int grade);
                if (v != "")
                {
                    UiKit.Header(right, Loc.T("Umstellung auf Free-to-Play", "Switch to free-to-play"), "iconMMOWorld");
                    UiKit.Para(right, (grade == 2 ? Tbl.Green(v) : grade == 0 ? Tbl.Red(v) : "<color=#A46000>" + v + "</color>")
                        + "\n" + Tbl.Gray(Loc.T("Umstellen kannst du im Spielmenü des MMOs. Frühere Spieler kehren zurück, Abonnenten werden VIPs, Inhalt und Zustand bleiben.", "You can switch in the MMO's game menu. Former players return, subscribers become VIPs, content and state carry over.")), 13);
                }
            }
            UiKit.Header(right, Loc.T("Live-Team: Patches ohne Entwicklungsraum", "Live team: patches without a dev room"), "iconGameUpdate");
            if (inf.JobKind >= 0)
            {
                var jr = UiKit.HBox(right, 26, 8);
                UiKit.Label(jr, "<b>" + MmoCare.JobName(inf.JobKind) + "</b>", 14, 300);
                float p = inf.JobDue > inf.JobStart ? Mathf.Clamp01((G.Now - inf.JobStart) / (float)(inf.JobDue - inf.JobStart)) : 0;
                UiKit.Bar(jr, p, new Color(0.3f, 0.6f, 0.95f), Loc.T($"live {G.MonthYear(inf.JobDue)}", $"live {G.MonthYear(inf.JobDue)}"), 220, 18);
            }
            else
            {
                for (int k = 0; k < MmoCare.Jobs.Length; k++)
                {
                    var j = MmoCare.Jobs[k]; int kk = k;
                    var row = UiKit.HBox(right, 34, 8);
                    string eff = (j.Content > 0 ? Loc.T($"Inhalt +{j.Content:0} ", $"content +{j.Content:0} ") : "") + (j.Tech > 0 ? Loc.T($"Zustand +{j.Tech:0} ", $"state +{j.Tech:0} ") : "") + Loc.T($"Patch-Arbeit +{j.Work * 100:0} %", $"patch work +{j.Work * 100:0}%");
                    UiKit.Button(row, MmoCare.JobName(k), () => Result(MmoCare.StartJob(g, kk), Loc.T("Das Live-Team legt los.", "The live team gets going.")), 260, 30, Loc.De ? j.Desc : j.DescEn);
                    UiKit.Label(row, $"{G.MoneyShort(MmoCare.JobCost(g, k))} · " + Loc.T($"{MmoCare.JobWeeks(g, k)} Wochen", $"{MmoCare.JobWeeks(g, k)} weeks") + "\n" + Tbl.Gray(eff), 12, -1);
                }
            }
            UiKit.Para(right, Tbl.Gray(Loc.T("Auch normale Updates aus dem Entwicklungsraum zählen als Patch – je größer im Verhältnis zur ursprünglichen Entwicklung, desto mehr (ein Update für etwa 6 % der Entwicklungskosten ist ein großer Patch). Patches bringen kein direktes Geld, aber sie halten die Abonnenten.",
                "Regular updates from the dev room count as patches too – the bigger relative to the original development, the more (an update costing about 6% of the development budget is a big patch). Patches bring no direct money, but they keep the subscribers.")), 12);

            if (inf.Hist.Count > 2)
            {
                UiKit.Header(right, Loc.T("Abonnenten (letzte Jahre)", "Subscribers (recent years)"), "iconStatistics2");
                UiKit.LineChart(right, inf.Hist, 760, 140, new Color(0.3f, 0.55f, 0.9f));
            }
            if (inf.Log.Count > 0)
            {
                UiKit.Header(right, Loc.T("Verlauf", "History"), "iconInfo");
                foreach (var l in Enumerable.Reverse(inf.Log).Take(14)) UiKit.Label(right, Tbl.Gray(l), 12);
            }
        }

        static void Meter(Transform p, string name, double v, string tip)
        {
            var r = UiKit.HBox(p, 24, 8);
            UiKit.Label(r, name, 14, 230);
            UiKit.Bar(r, (float)(v / 100), Col(v), v.ToString("0"), 260, 18);
            UiKit.Label(r, Tbl.Gray(tip), 11, -1);
        }

        static void Explain(Transform p)
        {
            UiKit.Header(p, Loc.T("So funktioniert's", "How it works"), "iconInfo");
            UiKit.Para(p, Tbl.Gray(Loc.T(
                "Ein MMO lebt von zwei Dingen: genug zu tun (Inhalt) und einem gepflegten Spiel (Zustand). Add-ons bringen viel Inhalt, aber auch neue Fehler. Wer Add-on an Add-on reiht, ohne dazwischen große Patches zu bringen, erntet Add-on-Müdigkeit: schlechtere Wertung, weniger Wirkung und einen Abzocke-Vorwurf. Zu schnell hintereinander (unter 30 Wochen) ist ebenfalls schlecht.",
                "An MMO lives on two things: enough to do (content) and a well-kept game (state). Add-ons bring lots of content but also new bugs. Releasing add-on after add-on without big patches in between causes add-on fatigue: lower rating, less effect and a cash-grab backlash. Too fast in a row (under 30 weeks) is bad too.")), 12);
        }
    }
}
