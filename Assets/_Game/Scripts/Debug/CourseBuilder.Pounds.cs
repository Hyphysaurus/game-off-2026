#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0660, what the ground pound is for: crossed tape means "pound here". Bedroom: the box by the bed is hollow, its lid gives way, and in it is another box.
    /// Hallway: a nail in the end of a loose board, three pounds and the board is a ramp to a shelf. Garden: a ruler over an eraser with an apple on it.
    /// The box takes the place of the old StepBox, which stays in the scene switched off. Everything is under "Pound targets (D-0660)".</summary>
    public static partial class CourseBuilder
    {
        internal const string PoundsRoot = "Pound targets (D-0660)";

        [MenuItem("Shift Jam/House/Pound Targets: Land (D-0660)")]
        public static void LandPounds()
        {
            var l = new MiniGameLanding("Pounds"); if (!l.Open(PoundsRoot)) return; Log.Clear(); var made = new PoundsMaker(l); if (l.Ok) made.Make(); l.Finish();
        }

        private sealed class PoundsMaker
        {
            private const string Data = "Assets/_Game/Data/", Bits = "Assets/_Imports/ithappy/Playroom/Prefabs/Stationery/", Fx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Taps = "Assets/_Tools/Feel/NiceVibrations/HapticSamples/Objects/";
            private readonly MiniGameLanding l; private readonly Transform root; private readonly Material card, inside, tape, wood, steel, paper, gold; private readonly ParticleSystem dust; private int coins; private Vector3 _ruler;
            private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            private Material Mat(string path) { var m = AssetDatabase.LoadAssetAtPath<Material>(path); l.Check(m != null, path); return m; }
            private Object[] Sounds(params string[] paths) => paths.Select(p => { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p); l.Check(c != null, p); return (Object)c; }).ToArray();

            internal PoundsMaker(MiniGameLanding landing)
            {
                l = landing; root = l.Root; card = Mat(Data + "ToyBoxCardboard.mat"); wood = Mat(Data + "House/Way_Wood.mat"); paper = Mat(Data + "PaperSheet.mat"); gold = Mat("Assets/_Game/Art/Garden/Materials/Yard_Gold.mat"); dust = PoundSettings.Load().dust;
                inside = card; tape = Own("PoundTape", new Color(0.93f, 0.34f, 0.14f), 0f, 0.35f); steel = Own("PoundNail", new Color(0.62f, 0.65f, 0.7f), 0.85f, 0.6f);
            }

            private Material Own(string name, Color c, float metal, float smooth)
            {
                string path = Data + "House/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
                m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(m); return m;
            }

            internal void Make() { BigBox(); Nail(); Seesaw(); Physics.SyncTransforms(); Checks(); }

            /// <summary>A block in its parent's own measure.</summary>
            private static GameObject Bit(Transform on, string name, Vector3 one, Vector3 other, Material m, bool solid = true, PrimitiveType kind = PrimitiveType.Cube)
            {
                GameObject g = GameObject.CreatePrimitive(kind); g.name = name; g.transform.SetParent(on, false); g.transform.localPosition = (one + other) * 0.5f; Vector3 size = one - other; g.transform.localScale = V(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)); g.GetComponent<Renderer>().sharedMaterial = m;
                if (!solid) Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
            }

            /// <summary>The sign for all of them: two strips of tape across each other.</summary>
            private GameObject Cross(Transform on, Vector3 at, float large)
            {
                Transform t = new GameObject("Crossed tape").transform; t.SetParent(on, false); t.localPosition = at;
                foreach (float turn in new[] { 45f, -45f }) { GameObject g = Bit(t, "Strip", V(-large, 0f, -large * 0.17f), V(large, 0.03f + (turn > 0f ? 0.012f : 0f), large * 0.17f), tape, false); g.transform.localRotation = Quaternion.Euler(0f, turn, 0f); } return t.gameObject;
            }

            private void Coin(Transform on, string trail, Vector3 at) { int i = coins++; var g = new GameObject($"Coin {trail} {i:00}") { layer = 2 }; g.transform.SetParent(on, false); g.transform.position = at; g.AddComponent<Collectible>().Setup(trail, i, 1.05f); }
            private static Light Glow(Transform on, Vector3 at, float range, float bright) => PointLight("Lamp", on, at, range, bright, new Color(1f, 0.84f, 0.62f));

            private void Lines(Transform on, Vector3 at, float yaw, string words, Vector2 size)
            {
                Transform t = l.Child("Note", on, at, Quaternion.Euler(0f, yaw, 0f)); Bit(t, "Paper", V(-size.x * 0.5f, -size.y * 0.5f, 0.03f), V(size.x * 0.5f, size.y * 0.5f, 0.08f), paper, false);
                foreach (float side in new[] { -1f, 1f }) Bit(t, "Strip", V(side * size.x * 0.5f - 0.6f, size.y * 0.5f - 0.35f, 0f), V(side * size.x * 0.5f + 0.6f, size.y * 0.5f + 0.15f, 0.04f), Mat(Data + "PackingTape.mat"), false).transform.localRotation = Quaternion.Euler(0f, 0f, side * -40f);
                Letters(t, "Lettering", V(0f, -0.1f, -0.01f), words, size.x * 0.84f, MarkerFont, Ink(Data + "MarkerInk.mat", new Color(0.09f, 0.09f, 0.12f)), Lettering.Reveal.WhenNear, 0.08f, size.y * 0.62f);
            }

            // ---------- the box by the bed, and the one in it ----------

            private void BigBox()
            {
                Transform on = Child(root, "1 The box by the bed"), old = Objectives.Resolve(l.Scene, "Environment/Zones/R1_Bedroom/Furniture/StepBox"); if (!l.Check(old != null, "the old box")) return;
                old.GetComponent<Renderer>().enabled = false; old.GetComponent<Collider>().enabled = false;
                Vector3 a = V(49f, 0.02f, -0.2f), b = V(67.3f, 19.2f, 24.1f); Transform things = Child(on, "What the light shows"); Glow(things, V(58f, 12f, 12f), 24f, 5f); Glow(things, V(58.3f, 3.4f, 1.8f), 9f, 2f);
                Hollow(on, "Big box", a, b, 0.35f, V(56.2f, 5.2f, 4.4f), 3.6f, new[] { things.gameObject }, 3f);
                Transform soft = l.Child("Soft: old paper", on, V(58.2f, 9f, 12f), Quaternion.identity); soft.gameObject.layer = 2; var falls = soft.gameObject.AddComponent<BoxCollider>(); falls.isTrigger = true; falls.size = V(17f, 16f, 23f); soft.gameObject.AddComponent<SoftFall>();
                var some = new System.Random(660); float R(float from, float to) => from + (to - from) * (float)some.NextDouble();
                for (int i = 0; i < 16; i++) { GameObject g = Bit(on, "Crumpled paper", V(-0.6f, 0f, -0.4f), V(0.6f, 0.5f, 0.4f), paper, false, PrimitiveType.Sphere); g.transform.position = V(R(50.5f, 66f), 0.5f, i % 2 == 0 ? R(8f, 11f) : R(21.5f, 23.2f)); g.transform.rotation = Quaternion.Euler(R(0, 360), R(0, 360), R(0, 360)); }
                Lines(on, V(58f, 8f, 23.66f), 0f, "Every box\nhas a box in it.", new Vector2(9f, 5f));
                // and the box in the box, with the star
                l.Star("box-in-a-box", "A box in a box", "Bedroom"); Transform goal = Child(on, "Goal"); YardQuestLander.Star(goal, "box-in-a-box", V(58f, 1.7f, 16.5f), YardQuestLander.StarMesh(), gold);
                Hollow(on, "Small box", V(56f, 0.37f, 14.5f), V(60f, 2.2f, 18.5f), 0.14f, Vector3.zero, 1.1f, new[] { goal.gameObject }, 1.4f);
                for (int i = 0; i < 8; i++) { float w = i * Mathf.PI * 0.25f; Coin(on, "box-by-the-bed", V(58f + 5f * Mathf.Cos(w), 1.4f, 14.5f + 5f * Mathf.Sin(w))); }
            }

            /// <summary>Walls, a floor and a lid of two flaps. <paramref name="door"/>: from which x on, how high, how wide the way out in the side to -z is; zero: none.</summary>
            private void Hollow(Transform on, string name, Vector3 a, Vector3 b, float w, Vector3 door, float cross, GameObject[] shows, float puff)
            {
                Transform t = Child(on, name); Bit(t, "Floor", a, V(b.x, a.y + w, b.z), inside); Bit(t, "Wall", a, V(a.x + w, b.y, b.z), card); Bit(t, "Wall", V(b.x - w, a.y, a.z), b, card); Bit(t, "Wall", V(a.x, a.y, b.z - w), b, card); var hinges = new System.Collections.Generic.List<(Transform, float, float)>();
                if (door == Vector3.zero) Bit(t, "Wall", a, V(b.x, b.y, a.z + w), card);
                else
                {
                    float x0 = door.x, x1 = door.x + door.z, y = a.y + w + door.y; Bit(t, "Wall", a, V(x0, b.y, a.z + w), card); Bit(t, "Wall", V(x1, a.y, a.z), V(b.x, b.y, a.z + w), card); Bit(t, "Wall", V(x0, y, a.z), V(x1, b.y, a.z + w), card);
                    Transform d = l.Child("Door (hinge)", t, V((x0 + x1) * 0.5f, a.y + w, a.z + w * 0.5f), Quaternion.Euler(-90f, 0f, 0f)); Bit(d, "Door", V(-door.z * 0.5f, -w * 0.45f, 0f), V(door.z * 0.5f, w * 0.45f, door.y), card); hinges.Add((d, -94f, 0.5f));
                }
                float x = (a.x + b.x) * 0.5f, half = (b.x - a.x) * 0.5f, deep = (b.z - a.z) * 0.5f; Collider[] lids = new Collider[2]; Transform sign = null;
                for (int i = 0; i < 2; i++)
                {
                    Transform h = l.Child("Lid (hinge)", t, V(x, b.y - w * 0.5f, i == 0 ? a.z + w : b.z - w), Quaternion.Euler(0f, 180f * i, 0f)); lids[i] = Bit(h, "Flap", V(-half, -w * 0.5f, -w), V(half, w * 0.5f, deep - w - 0.01f), card).GetComponent<Collider>(); hinges.Add((h, 86f, 0.05f * i));
                }
                sign = Child(t, "Tape on the lid"); Bit(sign, "Long strip", V(a.x, b.y, a.z + deep - 0.14f * cross), V(b.x, b.y + 0.02f, a.z + deep + 0.14f * cross), Mat(Data + "PackingTape.mat"), false); Cross(sign, V(x, b.y + 0.025f, a.z + deep), cross);
                var lid = l.Child("Lid", t, V(x, b.y, a.z + deep), Quaternion.identity).gameObject.AddComponent<PoundLid>();
                l.Set(lid, ("ground", lids), ("reach", Mathf.Min(half, deep) * 0.95f), ("needs", 1), ("sign", sign.gameObject), ("gives", Sounds(Fx + "Props/Paper_Rustle_v1.wav", Fx + "Props/Paper_Rustle_v2.wav")), ("hits", Sounds(Fx + "Toys/Chess_Drop_In_Box.wav")), ("burst", null), ("burstSize", puff), ("shows", shows));
                var so = new SerializedObject(lid); SerializedProperty flaps = so.FindProperty("flaps"); flaps.arraySize = hinges.Count; for (int i = 0; i < hinges.Count; i++) { SerializedProperty f = flaps.GetArrayElementAtIndex(i); f.FindPropertyRelative("hinge").objectReferenceValue = hinges[i].Item1; f.FindPropertyRelative("opens").floatValue = hinges[i].Item2; f.FindPropertyRelative("waits").floatValue = hinges[i].Item3; } so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---------- the nail in the hallway ----------

            private void Nail()
            {
                Transform on = Child(root, "2 The nail in the hallway"); const float x = 87f, z = -156.9f, high = 1.1f, flat = -7f, up = 21.5f;
                GameObject pencil = Bit(on, "Marker it lies on", V(-0.55f, -2.4f, -0.55f), V(0.55f, 2.4f, 0.55f), tape, true, PrimitiveType.Cylinder); pencil.transform.localScale = V(1.1f, 2.4f, 1.1f); pencil.transform.SetPositionAndRotation(V(x, 0.55f, z), Quaternion.Euler(90f, 0f, 0f));
                Transform board = l.Child("Loose board", on, V(x, high, z), Quaternion.Euler(0f, 0f, flat)); Bit(board, "Board", V(-3f, 0f, -1.4f), V(9f, 0.3f, 1.4f), wood);
                Transform nail = new GameObject("Nail").transform; nail.SetParent(board, false); nail.localPosition = V(-2.2f, 0.3f, 0f); GameObject pin = Bit(nail, "Pin", V(-0.17f, -0.6f, -0.17f), V(0.17f, 1.5f, 0.17f), steel, false, PrimitiveType.Cylinder); pin.transform.localScale = V(0.34f, 1.05f, 0.34f);
                Transform top = new GameObject("Head").transform; top.SetParent(nail, false); top.localPosition = V(0f, 1.5f, 0f); GameObject head = Bit(top, "Head", V(-0.6f, 0f, -0.6f), V(0.6f, 0.2f, 0.6f), steel, false, PrimitiveType.Cylinder); head.transform.localScale = V(1.2f, 0.1f, 1.2f); var box = top.gameObject.AddComponent<BoxCollider>(); box.center = V(0f, 0.1f, 0f); box.size = V(1.2f, 0.2f, 1.2f);
                GameObject sign = Cross(top, V(0f, 0.205f, 0f), 0.5f);
                // the shelf it leads to
                Transform shelf = Child(on, "Shelf"); Bit(shelf, "Board", V(95.2f, 6f, -159.95f), V(101f, 6.35f, -156f), wood); foreach (float at in new[] { 96f, 100f }) { Bit(shelf, "Bracket", V(at, 4.4f, -159.95f), V(at + 0.3f, 6f, -159.6f), steel); Bit(shelf, "Bracket", V(at, 5.7f, -159.95f), V(at + 0.3f, 6f, -156.8f), steel); }
                Transform lamp = Child(on, "What the light shows"); Glow(lamp, V(98.4f, 9.4f, -157.4f), 12f, 3f); Glow(on, V(85f, 5.6f, -155.6f), 10f, 2.2f);
                l.Star("nail", "Hit it on the head", "Hallway"); YardQuestLander.Star(Child(on, "Goal"), "nail", V(99.2f, 8f, -158f), YardQuestLander.StarMesh(), gold);
                for (int i = 0; i < 4; i++) Coin(on, "nail", V(89f + i * 1.9f, 2.9f + i * 0.85f, z)); for (int i = 0; i < 3; i++) Coin(on, "nail", V(96.2f + i, 7.4f, -157.2f));
                l.Set(top.gameObject.AddComponent<PoundNail>(), ("ground", new Object[] { box }), ("reach", 1.2f), ("needs", 3), ("sign", sign), ("hits", Sounds(Taps + "Hammer1.wav", Taps + "Hammer2.wav", Taps + "Hammer3.wav")), ("gives", Sounds(Fx + "Toys/Wooden_Toy_Drop_v1.wav", Fx + "Toys/Wooden_Toy_Drop_v2.wav")), ("burst", dust), ("burstSize", 1.4f),
                    ("board", board), ("from", flat), ("to", up), ("nail", nail), ("deep", 1.48f), ("shows", new Object[] { lamp.gameObject }));
            }

            // ---------- the ruler in the garden ----------

            private void Seesaw()
            {
                Physics.SyncTransforms(); const float high = 1.55f, half = 8f; RaycastHit hit = default; bool found = false;
                foreach (Vector3 at in new[] { V(812f, -130f, 160f), V(845f, -130f, 178f), V(852f, -130f, 160f), V(800f, -130f, 168f), V(858f, -130f, 200f), V(835f, -130f, 200f) }) if (!found && Physics.Raycast(at, Vector3.down, out hit, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider is TerrainCollider && !Physics.CheckBox(hit.point + Vector3.up * 14f, V(10f, 13f, 7f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) found = true;
                if (!l.Check(found, "a free place on the lawn")) return; _ruler = hit.point; l.Say($"the ruler lies at {hit.point:F1}");
                Transform on = l.Child("3 The ruler in the garden", root, hit.point, Quaternion.Euler(0f, 24f, 0f)); float tilt = Mathf.Asin((high - 0.05f) / half) * Mathf.Rad2Deg;
                GameObject eraser = l.Place(Bits + "Eraser_01.prefab", on, "Eraser"); if (eraser != null) { eraser.transform.localPosition = V(0f, high * 0.5f - 0.05f, 0f); eraser.transform.localScale = V(2.2f, high * 2f, 1.15f); }
                Transform plank = new GameObject("Ruler").transform; plank.SetParent(on, false); plank.localPosition = V(0f, high, 0f); plank.localRotation = Quaternion.Euler(0f, 0f, -tilt);
                GameObject look = l.Place(Bits + "Ruler_Big_01.prefab", plank, "Look"); if (look != null) { foreach (Collider c in look.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); look.transform.localPosition = V(2.56f * 1.03f, 0.2f, 0f); look.transform.localScale = V(1.03f, 2.4f, 2f); }
                Collider Half(string name, float from, float to) { var g = new GameObject(name); g.transform.SetParent(plank, false); var c = g.AddComponent<BoxCollider>(); c.center = V((from + to) * 0.5f, 0.1f, 0f); c.size = V(to - from, 0.2f, 3f); return c; }
                Collider mine = Half("His end", -half, -0.8f); Half("The apple's end", -0.8f, half); GameObject sign = Cross(plank, V(-6.5f, 0.21f, 0f), 1.25f);
                GameObject apple = l.Place("Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Props/apple_001.prefab", on, "Apple"); if (!l.Check(apple != null, "the apple")) return; foreach (Collider c in apple.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); apple.transform.localScale = Vector3.one * 1.35f; apple.transform.localPosition = V(6.6f, high - 6.6f * Mathf.Sin(tilt * Mathf.Deg2Rad) + 1.25f, 0f);
                l.Set(on.gameObject.AddComponent<PoundSeesaw>(), ("ground", new Object[] { mine }), ("needs", 1), ("sign", sign), ("hits", Sounds(Fx + "Toys/Wooden_Toy_Drop_v1.wav", Fx + "Toys/Wooden_Toy_Drop_v2.wav")), ("burst", null), ("plank", plank), ("tilt", tilt), ("half", half), ("wide", 1.5f), ("load", apple.transform), ("loadHigh", 9f), ("throws", 13f), ("flings", Sounds(Fx + "Toys/Spring_Boing.wav")));
                l.Star("seesaw", "What goes up", "Garden"); Vector3 over = on.TransformPoint(V(-6.2f, 0f, 0f)); YardQuestLander.Star(l.Child("Goal", root, over, Quaternion.identity), "seesaw", over + Vector3.up * 13.4f, YardQuestLander.StarMesh(), gold); foreach (float y in new[] { 5f, 7.5f, 10f }) Coin(on, "seesaw", over + Vector3.up * y);
                Bounds way = new Bounds(over + Vector3.up * 9f, V(2f, 12f, 2f)); foreach (Collider c in Physics.OverlapBox(way.center, way.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) if (!c.transform.IsChildOf(root)) l.Fail("over the ruler: " + c.name);
            }

            private void Checks()
            {
                string In(Vector3 at, Vector3 half) => string.Join(", ", Physics.OverlapBox(at, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(root) && !(c is TerrainCollider)).Select(c => c.name).Distinct());
                void Free(string what, Vector3 at, Vector3 half) { string s = In(at, half); l.Check(s.Length == 0, what + (s.Length > 0 ? ": " + s : "")); }
                Free("free inside the box", V(58.2f, 9.5f, 12f), V(8.7f, 9f, 11.6f)); Free("free before its door", V(58.4f, 2.3f, -3f), V(2f, 2f, 2.4f)); Free("free by the nail", V(89.5f, 3.8f, -156.9f), V(6f, 3.5f, 1.4f)); Free("free on the shelf", V(98f, 8.2f, -157.9f), V(2.6f, 1.7f, 1.6f));
                Vector3 r = _ruler + Vector3.up * 6f; Free("free round the ruler", r, V(9f, 5.2f, 5f)); l.Say($"{coins} coins");
            }
        }
    }
}
#endif
