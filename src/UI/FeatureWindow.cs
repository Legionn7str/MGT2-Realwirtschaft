using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Features des Mods: vor dem Spielstart wählbar (Menü „Neues Spiel“), im Spielstand nur zur Ansicht.</summary>
    public class FeatureWindow : ModWindow
    {
        protected override string Title => Loc.T("Realwirtschaft: Features", "Realwirtschaft: features");
        protected override string IconName => "iconOptions";
        protected override Vector2 Size => new Vector2(1100, 780);
        public override bool PausesGame => false;
        static bool Edit => Feat.PendingActive;

        protected override void Build(RectTransform body)
        {
            UiKit.Para(body, Edit
                ? Loc.T("Wähle vor dem Start, welche Systeme in diesem Spiel laufen. Mit dem neuen Spielstand werden sie festgeschrieben und lassen sich danach nicht mehr ändern – so passen alle Daten zusammen. Die Vorgaben kommen aus der Config.",
                        "Choose before starting which systems run in this game. They are locked in with the new save and can't be changed later – so all data stays consistent. Defaults come from the config.")
                : Loc.T("Diese Einstellungen sind in diesem Spielstand festgeschrieben. Für ein neues Spiel wählst du sie im Menü „Neues Spiel“ über den Knopf „Realwirtschaft-Features“.",
                        "These settings are locked in this save. For a new game choose them in the \"New game\" menu via the \"Realwirtschaft features\" button."), 13);
            if (Edit)
            {
                var top = UiKit.HBox(body, 32, 8);
                UiKit.Button(top, Loc.T("Alle Systeme an", "All systems on"), () => { foreach (var o in Feat.Bools) Feat.PendingB[o.Key] = true; Rebuild(); }, 180, 30);
                UiKit.Button(top, Loc.T("Alle Systeme aus", "All systems off"), () => { foreach (var o in Feat.Bools) Feat.PendingB[o.Key] = false; Rebuild(); }, 180, 30);
                UiKit.Button(top, Loc.T("Vorgaben der Config", "Config defaults"), () => { Feat.CancelPending(); Feat.BeginPending(); Rebuild(); }, 200, 30);
                UiKit.Label(top, Tbl.Gray(Loc.T($"{Feat.Bools.Count(o => Feat.PendingB.TryGetValue(o.Key, out var v) && v)} von {Feat.Bools.Count} Systemen an", $"{Feat.Bools.Count(o => Feat.PendingB.TryGetValue(o.Key, out var v) && v)} of {Feat.Bools.Count} systems on")), 13);
            }
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 520, 0);
            var right = UiKit.ScrollCol(cols);
            for (int gi = 0; gi < Feat.Groups.Length; gi++)
            {
                var g = Feat.Groups[gi];
                var col = gi < 2 ? left : right;
                UiKit.Header(col, Loc.De ? g[0] : g[1], gi == 4 ? "iconOptions" : "iconNewAufgaben");
                for (int i = 2; i < g.Length; i++)
                {
                    string key = g[i];
                    var b = Feat.BoolByKey(key);
                    if (b != null) { BoolRow(col, b); continue; }
                    var f = Feat.FloatByKey(key);
                    if (f != null) FloatRow(col, f);
                }
                UiKit.Space(col, -1, 6);
            }
        }

        void BoolRow(Transform col, BOpt o)
        {
            bool val = Edit ? (Feat.PendingB.TryGetValue(o.Key, out var v) ? v : o.Default) : o.Value;
            var row = UiKit.HBox(col, 26, 6);
            var t = UiKit.Toggle(row, Feat.Name(o.Key), val, on => { if (Edit) Feat.PendingB[o.Key] = on; }, 440, 24);
            t.interactable = Edit;
            UiKit.Tooltip(t.gameObject, o.Desc);
            if (!Edit) UiKit.Label(row, val ? Tbl.Green(Loc.T("an", "on")) : Tbl.Gray(Loc.T("aus", "off")), 12, 50);
        }

        void FloatRow(Transform col, FOpt o)
        {
            float val = Edit ? (Feat.PendingF.TryGetValue(o.Key, out var v) ? v : o.Default) : o.Value;
            var row = UiKit.HBox(col, 28, 6);
            UiKit.Label(row, Feat.Name(o.Key), 13, 240);
            if (Edit)
            {
                Text lbl = null;
                var s = UiKit.Slider(row, o.Min, o.Max, val, false, x => { float r = (float)Math.Round(x * 20) / 20f; Feat.PendingF[o.Key] = r; if (lbl) lbl.text = r.ToString("0.00", Loc.Culture); }, 180);
                UiKit.Tooltip(s.gameObject, o.Desc);
                lbl = UiKit.Label(row, val.ToString("0.00", Loc.Culture), 13, 60);
            }
            else UiKit.Label(row, val.ToString("0.00", Loc.Culture), 13, 60);
        }
    }
}
