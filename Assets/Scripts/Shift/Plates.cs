using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>A licence plate is a face. You choose one before every night, and it changes the rules of that night.</summary>
    public class Plate
    {
        public string id, name, effect, cost, lore, col; public float heat = 1, sight = 1, pay = 1, vmax = 1, boost = 1;
        public int needNights, needDawns;
        public bool Unlocked => Save.D.nights >= needNights && Save.D.dawns >= needDawns;
        public string LockText => needDawns > 0 ? $"See {needDawns} dawn{(needDawns > 1 ? "s" : "")}" : $"Drive {needNights} night{(needNights > 1 ? "s" : "")}";
    }

    public static class Plates
    {
        public static readonly List<Plate> All = new()
        {
            new Plate { id = "medallion", name = "TAXI MEDALLION", col = "#F2A65A", effect = "Passengers trust you: fares +10%, CHARM +1. Wardens wave you through checkpoints.", cost = "Wanted passengers draw 50% more heat.", lore = "Stamped 1998. The last year the city still issued them by hand." },
            new Plate { id = "yours", name = "YOUR OWN", col = "#efe6d8", effect = "No bonus.", cost = "The only plate the Night Riders recognise.", lore = "The registration doesn't match the car. It never did." },
            new Plate { id = "learner", name = "LEARNER", col = "#2BB3A6", effect = "They underestimate you: NERVE +2 on every check.", cost = "Top speed -6%.", lore = "A red L on a white square. Nobody has ever pulled one over.", vmax = .94f },
            new Plate { id = "hearse", name = "HEARSE", col = "#9b7bff", effect = "Nobody tails a hearse: heat gain halved.", cost = "Passengers who aren't there start finding you.", lore = "Moss swears he took it off a hearse. Moss swears a lot of things.", heat = .5f, needNights = 1 },
            new Plate { id = "racer", name = "RACER", col = "#E8467C", effect = "Top speed +8%, boost charges 30% faster.", cost = "Heat gain doubled. Wardens take it personally.", lore = "Number 77. Somebody else's number.", heat = 2, vmax = 1.08f, boost = 1.3f, needNights = 1 },
            new Plate { id = "blank", name = "BLANK", col = "#bfc7cf", effect = "Invisible to cameras: drones see 40% less far.", cost = "Every passenger is suspicious: fares -20%.", lore = "Not a plate so much as the absence of one.", sight = .6f, pay = .8f, needNights = 2 },
            new Plate { id = "ambulance", name = "AMBULANCE", col = "#ff6957", effect = "Traffic collisions draw no heat. Rescue fares pay ×1.5 and come more often.", cost = "The meter runs at 85% on everyone else.", lore = "Salvaged. The siren still works if you hit the dash where Moss did.", pay = .85f, needNights = 2 },
            new Plate { id = "diplomatic", name = "DIPLOMATIC", col = "#FFC857", effect = "Immune to checkpoints: Red Light Warden threats are cancelled for you.", cost = "Gangs and drones both want a word. Heat never drops below 1.", lore = "Embassy of a country that dissolved in '61.", needDawns = 1 },
            new Plate { id = "press", name = "PRESS", col = "#abe7d5", effect = "STREET +1, and your passive checks see more of every passenger.", cost = "You're watched: every Red Light adds a WATCHED threat.", lore = "VESPER EVENING STANDARD. The paper folded. The plate didn't.", needDawns = 1 },
            new Plate { id = "corporate", name = "CORPORATE", col = "#c6b5df", effect = "Rich fares: pay +30%, CHARM +1.", cost = "The Unplugged hate you. Every district starts at heat 1.", lore = "A subsidiary of a subsidiary of Halcyon itself.", pay = 1.3f, needNights = 4 },
            new Plate { id = "lantern", name = "LANTERN", col = "#FFB347", effect = "The Lantern towns trust you: story fares pay ×1.5.", cost = "City officials don't: CHARM -1.", lore = "Hand-painted. The paint is still a little wet, somehow.", needNights = 4 },
            new Plate { id = "fleet", name = "FLEET", col = "#4FE38A", effect = "Sit still for three seconds and the drones take you for a sleeping autonomous car. +30 s before the Dawn Wave claims you.", cost = "Nobody tips a robot: fares -25%.", lore = "FLEET-00000. The number every self-driving car uses when it's asleep.", needDawns = 2 },
        };
        public static Plate ById(string id) => All.Find(p => p.id == id);
    }

    /// <summary>
    /// The plate press: before every night, in Moss's garage, pick tonight's face. Arrows or mouse to choose, Enter to
    /// bolt it on. Locked plates show what earns them.
    /// </summary>
    public class PlatePress : MonoBehaviour
    {
        Action<Plate> done; readonly List<(Btn b, Plate p)> cards = new(); int sel; Text detail, lore; float openT;
        const int Cols = 4;

        public static void Open(Action<Plate> onDone)
        {
            var layer = ShiftUI.Layer("PlatePress", new Color(.012f, .02f, .03f, .9f));
            var pp = layer.gameObject.AddComponent<PlatePress>(); pp.done = onDone; pp.Build(layer);
        }

        void Build(RectTransform layer)
        {
            var panel = Screens.Console(layer, "Plate press", new Vector2(.5f, .5f), Vector2.zero, new Vector2(1720, 900), UI.Amber, new Vector2(.5f, .5f));
            UI.Slashes(panel, new Vector2(29, -29), UI.Amber, .85f);
            UI.Lbl(panel, "Moss & Daughters  //  plate press", new Vector2(0, 1), new Vector2(76, -21), new Vector2(700, 22), UI.Amber, size: 14, track: .21f);
            UI.Txt(panel, "TONIGHT'S PLATE", UI.Disp, 68, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(25, -48), new Vector2(1000, 80));
            UI.Txt(panel, "A plate is a face. Each one changes the rules of the night, and every one of them costs something.", UI.Body, 19, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(28, -129), new Vector2(1200, 30));
            var code = Shift.I != null ? Shift.I.code : NightCode.Code(NightCode.Daily);
            UI.Lbl(panel, $"Night code  {code}", new Vector2(1, 1), new Vector2(-30, -28), new Vector2(420, 20), UI.Dim, TextAnchor.UpperRight, 13, new Vector2(1, 1), .18f);
            var grid = UI.Node(panel, "Plates", new Vector2(0, 1), new Vector2(28, -180), new Vector2(1664, 560));
            var current = Plates.ById(Save.D.plate);
            for (int i = 0; i < Plates.All.Count; i++)
            {
                var p = Plates.All[i]; int cx = i % Cols, cy = i / Cols;
                var col = UI.Hex(p.col.TrimStart('#'));
                var b = UI.Button(grid, p.name, new Vector2(0, 1), new Vector2(cx * 418, -cy * 186), new Vector2(404, 172), null, false, null, 18, p.Unlocked ? p.effect : $"LOCKED · {p.LockText} to unlock.");
                b.accent = col;
                if (b.sub) { b.sub.alignment = TextAnchor.UpperLeft; var srt = b.sub.rectTransform; srt.anchorMin = srt.anchorMax = new Vector2(0, 1); srt.pivot = new Vector2(0, 1); srt.anchoredPosition = new Vector2(22, -46); srt.sizeDelta = new Vector2(360, 82); b.sub.fontSize = 15; }
                // the plate itself: a little stamped rectangle in the plate's colour
                var plateImg = UI.Img(b.transform, col, new Vector2(1, 1), new Vector2(-18, -16), new Vector2(54, 20), new Vector2(1, 1));
                plateImg.sprite = UI.Rounded("plate", Color.white, new Color(1, 1, 1, 0), 3, 0); plateImg.type = Image.Type.Sliced;
                if (!p.Unlocked) { plateImg.color = new Color(col.r, col.g, col.b, .18f); b.disabled = true; b.label.color = UI.Faint; }
                if (p.Unlocked) UI.Txt(b.transform, "COST  " + p.cost, UI.Body, 14, UI.Hex("E8467C"), TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(22, 10), new Vector2(370, 38), new Vector2(0, 0));
                int idx = i; b.onClick = () => Pick(idx);
                cards.Add((b, p));
                if (p == current) sel = i;
            }
            detail = UI.Txt(panel, "", UI.Body, 20, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(30, 92), new Vector2(1300, 60), new Vector2(0, 0));
            lore = UI.Txt(panel, "", UI.Mono, 14, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(30, 48), new Vector2(1300, 30), new Vector2(0, 0), .04f);
            UI.Lbl(panel, "Arrows  choose     Enter  bolt it on", new Vector2(1, 0), new Vector2(-30, 40), new Vector2(520, 20), UI.Dim, TextAnchor.LowerRight, 12, new Vector2(1, 0), .1f);
            if (!cards[sel].p.Unlocked) sel = 0;
            Select(sel);
            Sfx.Play("chime", .5f, .8f);
        }

        void Select(int i)
        {
            sel = (i + cards.Count) % cards.Count;
            for (int k = 0; k < cards.Count; k++) { cards[k].b.selected = k == sel; cards[k].b.Refresh(); }
            var p = cards[sel].p;
            detail.text = p.Unlocked ? $"<color={p.col}>{p.name}</color>   {p.effect}" : $"<color=#8a9a98>LOCKED</color>   {p.LockText} to unlock {p.name}.";
            lore.text = p.Unlocked ? p.lore : "";
        }

        void Pick(int i)
        {
            var p = cards[i].p; if (!p.Unlocked) { Sfx.Play("hit", .3f, 1.6f); return; }
            Save.D.plate = p.id; Save.Write();
            Sfx.Play("boom", .5f, 1.6f); Sfx.Play("confirm", .6f);
            var cb = done; done = null; Destroy(gameObject); cb?.Invoke(p);
        }

        void Update()
        {
            openT += Time.unscaledDeltaTime; if (openT < .25f) return;
            for (int k = 0; k < cards.Count; k++) if (cards[k].b.hot && k != sel) Select(k);
            int d = 0;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) d = 1;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) d = -1;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) d = Cols;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) d = -Cols;
            var nav = Controls.Nav; if (d == 0) d = nav.x != 0 ? nav.x : nav.y != 0 ? -nav.y * Cols : 0;
            if (d != 0) { Select(sel + d); Sfx.Play("tick", .25f, 1.4f); }
            if (Controls.Confirm) Pick(sel);
        }
    }
}
