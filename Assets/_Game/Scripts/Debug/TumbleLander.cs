#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the tumble course in the garden (D-0488). Re-run safe: replaces its own root.</summary>
    public static class TumbleLander
    {
        private const string Stadium = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Obstacles/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float End = 46f, Half = 3.3f;

        [MenuItem("Shift Jam/Mini Games/Land Tumble Course (D-0488)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Tumble");
            if (!l.Open("Tumble Course (D-0488)")) return;
            var s = l.Settings<TumbleSettings>(TumbleSettings.ResourceName);
            l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "knock", Sfx + "Toys/Spring_Boing.wav"); l.Cue(s, "safe", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Tumble course", "Garden");
            var wish = new Vector3(420f, 0f, 300f); wish.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f); l.Root.position = l.Free(wish, new Vector2(End * 0.5f + 5f, 6f), 12f, 300f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;
            l.Root.rotation = Quaternion.Euler(0f, 90f, 0f); const float Top = 0.4f; Transform near = l.Child("Near end", l.Root, l.Root.TransformPoint(new Vector3(0f, Top, -End * 0.5f)), l.Root.rotation);

            string Find(string name) => AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/_Imports/ithappy/Battle_Stadium" }).Select(AssetDatabase.GUIDToAssetPath).First(p => System.IO.Path.GetFileNameWithoutExtension(p) == name);
            GameObject Looks(string name, Transform on) { GameObject g = l.Place(Find(name), on); foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody || c is Animator || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; return g; }
            // mats, end to end, a little over both ends
            Transform mats = l.Child("Mats", l.Root, o, l.Root.rotation); int many = 4; float one = (End + 6f) / many; for (int i = 0; i < many; i++) { GameObject m = Looks("obstacle_9_001", mats); m.transform.localScale = new Vector3(m.transform.localScale.x * (Half * 2f + 0.8f) / 6f, m.transform.localScale.y * Top / 0.4f, m.transform.localScale.z * one / 12f); m.transform.localPosition = new Vector3(0f, 0f, -End * 0.5f - 3f + (i + 0.5f) * one); }
            float top = MiniGameLanding.Box(mats).max.y - o.y; l.Check(Mathf.Abs(top - Top) < 0.08f, $"the mats are {top:F2} high"); var ground = l.Child("Solid", l.Root, o, l.Root.rotation).gameObject.AddComponent<BoxCollider>(); ground.center = Vector3.up * (Top * 0.5f - 0.1f); ground.size = new Vector3(Half * 2f + 0.8f, Top + 0.2f, End + 6f);

            var pieces = new[]
            {
                new TumblePiece { along = 6f, phase = 0f }, new TumblePiece { along = 10f, phase = 0.5f }, new TumblePiece { along = 14f, phase = 0.25f },
                new TumblePiece { along = 22.5f, spins = true, phase = 0.1f },
                new TumblePiece { along = 31.5f, phase = 0.15f, thick = 0.7f, size = 1.5f }, new TumblePiece { along = 34f, phase = 0.4f, thick = 0.7f, size = 1.5f },
                new TumblePiece { along = 41f, spins = true, phase = -0.3f }
            };
            float[] safe = { 0f, 17.4f, 28.4f, 36f }; Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"), green = l.Paint("PegGreen", new Color(0.2f, 0.68f, 0.38f), 0.6f);
            var moving = new Object[pieces.Length]; for (int i = 0; i < pieces.Length; i++)
            {
                TumblePiece p = pieces[i]; Transform t = l.Child(p.spins ? "Bar " + (i + 1) : "Hammer " + (i + 1), near, near.TransformPoint(new Vector3(0f, p.spins ? 0f : p.high, p.along)), near.rotation); moving[i] = t; GameObject g = Looks(p.spins ? "obstacle_6_001" : p.thick < 1f ? "obstacle_3_002" : "obstacle_4_002", t);
                if (p.spins) continue;
                // the frame it hangs from
                foreach (float x in new[] { -1f, 1f }) { Transform post = l.Block("Post", near); post.localPosition = new Vector3(x * (Half + 1.1f), p.high * 0.5f - Top, p.along); post.localScale = new Vector3(0.5f, p.high + Top * 2f, 0.5f); post.gameObject.AddComponent<BoxCollider>(); } Transform beam = l.Block("Beam", near); beam.localPosition = new Vector3(0f, p.high + 0.2f, p.along); beam.localScale = new Vector3(Half * 2f + 2.7f, 0.5f, 0.5f);
            }
            void Spot(string name, float z, float size, Material m) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(near, false); g.transform.localPosition = new Vector3(0f, 0.05f, z); g.transform.localScale = new Vector3(Half * 2f, 0.06f, size); g.GetComponent<MeshRenderer>().sharedMaterial = m; } for (int i = 0; i < safe.Length; i++) Spot("Safe spot", safe[i], 1.4f, i == 0 ? gold : green); Spot("End", End, 1.6f, gold);
            Transform play = l.Child("Play", l.Root, near.position, l.Root.rotation); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 3f, -0.5f); area.size = new Vector3(Half * 2f + 2f, 6f, 5f);
            var game = play.gameObject.AddComponent<TumbleGame>(); l.Set(game, ("near", near), ("moving", moving), ("half", Half), ("end", End)); var so = new SerializedObject(game); SerializedProperty list = so.FindProperty("pieces"), spots = so.FindProperty("safe"); list.arraySize = pieces.Length; for (int i = 0; i < pieces.Length; i++) { SerializedProperty q = list.GetArrayElementAtIndex(i); foreach (var field in typeof(TumblePiece).GetFields()) { SerializedProperty f = q.FindPropertyRelative(field.Name); if (field.FieldType == typeof(bool)) f.boolValue = (bool)field.GetValue(pieces[i]); else f.floatValue = (float)field.GetValue(pieces[i]); } } spots.arraySize = safe.Length; for (int i = 0; i < safe.Length; i++) spots.GetArrayElementAtIndex(i).floatValue = safe[i]; so.ApplyModifiedPropertiesWithoutUndo();

            // do the rules hit where the pictures are? the head's middle and the arms, measured on the pieces themselves
            for (int i = 0; i < pieces.Length; i++)
            {
                TumblePiece p = pieces[i]; Transform t = (Transform)moving[i]; float worst = 0f; foreach (float time in new[] { 0.3f, 0.9f, 1.7f })
                {
                    TumbleGame.Pose(t, p, TumbleRun.Angle(s, p, time)); int inside = 0, all = 0; foreach (MeshFilter mf in t.GetComponentsInChildren<MeshFilter>()) foreach (Vector3 v in mf.sharedMesh.vertices) { Vector3 w = near.InverseTransformPoint(mf.transform.TransformPoint(v)); if (w.y > 1.6f || w.y < 0f || Mathf.Abs(w.x) > Half) continue; all++; if (TumbleRun.Hits(s, p, time, w)) inside++; } if (all > 0) worst = Mathf.Max(worst, 1f - inside / (float)all);
                }
                l.Check(worst < 0.12f, $"{t.name}: where the toy can touch it, the rules miss at most {worst:P0}"); TumbleGame.Pose(t, p, p.spins ? 30f : TumbleRun.Angle(s, p, 0.4f));
            }
            string[] names = { "sprints, waits for its moments", "walks, waits for its moments", "sprints straight on", "walks straight on" }; for (int k = 0; k < 4; k++) { int star = 0, whole = 0; float time = 0f, knocks = 0f; for (int seed = 0; seed < 60; seed++) { TumbleRun r = Play(s, pieces, safe, k % 2 == 0 ? 12.2f : 7.75f, k < 2, seed * 0.31f); if (!r.Done) continue; whole++; time += r.Time; knocks += r.Knocks; if (r.Time <= s.starSeconds) star++; } l.Say($"{names[k]}: there {whole} of 60, {time / Mathf.Max(1, whole):F1} s, {knocks / Mathf.Max(1, whole):F1} knocks, the star {star}"); if (k == 0) l.Check(star >= 55, "good timing wins the star"); if (k > 1) l.Check(star <= 12, "running blindly seldom does"); }
            Physics.SyncTransforms(); foreach (float z in safe) l.Check(!Physics.CheckCapsule(near.TransformPoint(new Vector3(0f, 0.6f, z)), near.TransformPoint(new Vector3(0f, 1.5f, z)), 0.35f, ~0, QueryTriggerInteraction.Ignore), $"room to stand on the spot at {z}");
            l.Picture("tumble_start", near.TransformPoint(new Vector3(-2f, 6f, -11f)), near.TransformPoint(new Vector3(0f, 2f, 12f)), 60f); l.Picture("tumble_side", near.TransformPoint(new Vector3(-30f, 17f, 23f)), near.TransformPoint(new Vector3(0f, 1f, 23f)), 60f); l.Finish();
        }

        /// <summary>One that waits looks ahead from each calm place along five lines and goes, a little late, when one of them is clear;
        /// the others run along one line.</summary>
        private static TumbleRun Play(TumbleSettings s, TumblePiece[] pieces, float[] safe, float speed, bool waits, float late)
        {
            var run = new TumbleRun(s, pieces, safe, Half, End); const float Dt = 1f / 60f, React = 0.12f; float z = 0f, x = waits ? 0f : -2f, rest = late, to = -1f; float[] calm = { 8f, 12f, 17.4f, 28.4f, 32.8f, 36f, End + 0.5f };
            bool Clear(float line, float goal) { float t = run.Time + React, at = z; while (at < goal) { t += Dt; at += speed * Dt; foreach (TumblePiece p in pieces) if (TumbleRun.Hits(s, p, t, new Vector3(line, 0f, at))) return false; } for (int n = 0; n < 15; n++) { t += Dt; foreach (TumblePiece p in pieces) if (TumbleRun.Hits(s, p, t, new Vector3(line, 0f, at))) return false; } return true; }
            while (!run.Done && run.Time < 120f)
            {
                if (rest > 0f) rest -= Dt; else if (!waits) z += speed * Dt;
                else if (to >= 0f) { z = Mathf.Min(to, z + speed * Dt); if (z >= to) to = -1f; }
                else { float goal = calm.First(c => c > z + 0.05f); foreach (float line in new[] { 0f, -1.2f, 1.2f, -2.4f, 2.4f }) if (Clear(line, goal)) { x = line; to = goal; rest = React; break; } }
                TumbleRun.Event e = run.Tick(Dt, new Vector3(x, 0f, z)); if (e == TumbleRun.Event.Knocked || e == TumbleRun.Event.Off) { z = safe[run.Spot]; rest = 0.3f; to = -1f; }
            }
            return run;
        }
    }
}
#endif
