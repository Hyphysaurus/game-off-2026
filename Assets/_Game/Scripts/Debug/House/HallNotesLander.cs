#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0653: the flat hallway's instruction signs as notes a child wrote: a sheet of notebook paper, two bits of tape, few words (his note of
    /// 29 Dec: "a lot of old relics in here still such as these old instructions"). The sheet keeps the name "Tape", other makers look for it.
    /// Run again after a maker that lays one of the signs anew.
    /// </summary>
    public static class HallNotesLander
    {
        private const string Hall = "Environment/Zones/R2_FlatzoneHallway/", Data = "Assets/_Game/Data/";

        [MenuItem("Shift Jam/House/Hallway Notes, Lay Them Again (D-0653)")]
        public static void Land()
        {
            var l = new MiniGameLanding("HallNotes"); if (!l.Open("Hallway notes (D-0653)")) return;
            Material Mat(string n) { var m = AssetDatabase.LoadAssetAtPath<Material>(Data + n + ".mat"); l.Check(m != null, n); return m; }
            Material white = Mat("PaperSheet"), tape = Mat("PackingTape"), ink = Mat("MarkerInk");
            HallGrindLayout rails = AssetDatabase.LoadAssetAtPath<HallGrindLayout>(HallGrindLayout.Path); l.Check(rails != null, "the rails' layout");
            if (white == null || tape == null || ink == null || rails == null) { l.Finish(); return; }

            Note(l, "Sign2_Light", "E take it\nL on and off", new Vector2(5f, 3.4f), 2f, white, tape);
            Transform light = Objectives.Resolve(l.Scene, Hall + "Sign2_Light"); if (light != null) { light.position = new Vector3(light.position.x, 5f, light.position.z); EditorUtility.SetDirty(light); }   // over the chess knight's head
            Note(l, "Sign2_Soldier", rails.signWords, new Vector2(6.4f, 4.4f), -2.5f, white, tape);
            Note(l, "Sign3_Charge", "Cores fill\nyour shift.\nPress F!", new Vector2(5f, 4.4f), 3f, white, tape);
            Note(l, "Sign3_Grow", "Room to grow!\nPress F.", new Vector2(6f, 3.6f), -2f, white, tape);
            Note(l, "Sign3_GrowKid", "Little door\non the shelf.\nThe switch is\non its front.", new Vector2(18f, 17f), 2.5f, white, tape);
            foreach (string n in new[] { "Sign1_Move", "Sign1_Sprint" }) { Transform old = Objectives.Resolve(l.Scene, Hall + n); if (l.Check(old != null, n)) old.gameObject.SetActive(false); }

            Transform door = Objectives.Resolve(l.Scene, "Road Loop/Door in the wall");
            if (l.Check(door != null && door.GetComponent<RoadGate>() != null, "the gate at the tall end")) l.Set(door.GetComponent<RoadGate>(), ("unseenWords", RoadLoopLayout.ArchWords));
            l.Finish();
        }

        private static void Note(MiniGameLanding l, string name, string words, Vector2 size, float tilt, Material paper, Material tape)
        {
            Transform sign = Objectives.Resolve(l.Scene, Hall + name); if (!l.Check(sign != null, name)) return;
            Transform sheet = sign.Find("Tape"); Lettering says = sign.GetComponentInChildren<Lettering>(true); if (!l.Check(sheet != null && says != null, name + " has its sheet and words")) return;
            foreach (Transform old in sign.Cast<Transform>().Where(t => t.name == "Bits").ToList()) Object.DestroyImmediate(old.gameObject);
            float unit = size.y / 4f, thin = 0.04f * unit; Quaternion turn = Quaternion.Euler(0f, 0f, tilt);
            sheet.localPosition = new Vector3(0f, 0f, 0.05f * unit); sheet.localRotation = turn; sheet.localScale = new Vector3(size.x, size.y, thin); sheet.GetComponent<Renderer>().sharedMaterial = paper; EditorUtility.SetDirty(sheet);
            says.transform.localPosition = new Vector3(0f, -0.06f * size.y, -0.02f * unit); says.transform.localRotation = turn; l.Set(says, ("words", words), ("width", size.x * 0.82f), ("height", size.y * 0.68f)); EditorUtility.SetDirty(says.transform);

            var bits = new GameObject("Bits").transform; bits.SetParent(sign, false); bits.localPosition = Vector3.zero; bits.localRotation = turn;
            foreach (float side in new[] { -1f, 1f })
            {
                GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "Strip"; Object.DestroyImmediate(g.GetComponent<Collider>()); Transform t = g.transform; t.SetParent(bits, false);
                t.localPosition = new Vector3(side * (size.x * 0.5f - 0.2f * unit), size.y * 0.5f - 0.15f * unit, 0.015f * unit); t.localRotation = Quaternion.Euler(0f, 0f, side * -42f + tilt); t.localScale = new Vector3(1.5f * unit, 0.5f * unit, thin); g.GetComponent<Renderer>().sharedMaterial = tape;
            }
        }
    }
}
#endif
