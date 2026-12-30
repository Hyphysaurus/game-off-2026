#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0664, act one, step 4: the hook moment in the playroom. The hook lay on the carpet under the castle's wall; it is in a chest on the keep now, by the crane.
    /// The way up is the knights' banner, down the wall you come to from the wardrobe. Nothing new on the floor. Run it again after the castle's crane was laid anew.</summary>
    public static partial class CourseBuilder
    {
        internal const string HookMomentRoot = "Hook moment (D-0664)";

        [MenuItem("Shift Jam/House/Hook Moment: Land (D-0664)")]
        public static void LandHookMoment()
        {
            var l = new MiniGameLanding("HookMoment"); if (!l.Open(HookMomentRoot)) return; Log.Clear(); var made = new ClimbsMaker(l, "Banner"); if (l.Ok) made.Banner(); l.Finish();
        }

        private sealed partial class ClimbsMaker
        {
            internal void Banner()
            {
                const float z = -250f; Physics.SyncTransforms(); float face = 0f, lip = 0f;
                for (float y = 0.4f; y < 9.6f; y += 0.2f) foreach (float d in new[] { -1.6f, 0f, 1.6f }) if (Physics.Raycast(V(533f, y, z + d), Vector3.left, out RaycastHit h, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.collider.name == "Castle") face = Mathf.Max(face, h.point.x);
                if (Physics.Raycast(V(528.95f, 14f, z), Vector3.down, out RaycastHit sill, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) lip = sill.point.y;
                if (!l.Check(face > 528f && face < 530f && lip > 8f && lip < 10.5f, $"the keep's wall comes out to {face:F2}, the gap between its teeth is at {lip:F2}")) return;
                foreach (Collider c in Physics.OverlapBox(V(533.2f, 5f, z), V(2.4f, 4.6f, 2.4f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) if (c.name != "Castle" && c.bounds.size.x < 60f) l.Say("before the wall: " + c.name + " " + c.bounds.min.ToString("F1") + c.bounds.max.ToString("F1") + (c.TryGetComponent(out Renderer seen) && seen.enabled ? "" : " (not seen)"));
                float x = face + 0.42f, top = lip - 0.45f; Transform on = Child(root, "The knights' banner"); Scarf(on, "Banner", V(x, 0.9f, z), -90f, new[] { V(x, 0.9f, z), V(x, (0.9f + top) * 0.5f, z), V(x, top, z) }, 3.6f, Vector3.left, "Castle");
                look.Box(Mat(House + "Way_Wood.mat"), V(face - 0.05f, lip - 0.42f, z - 2.4f), V(x + 0.1f, lip - 0.2f, z + 2.4f)); foreach (float y in new[] { 2.2f, 4.6f, 7f }) Coin(on, "banner", V(x + 1.1f, y, z)); Line(on, "Way", new[] { V(x + 1f, 1.2f, z), V(x + 0.8f, 5f, z), V(x + 0.6f, lip + 0.6f, z), V(527f, lip + 0.6f, z) }, Lamp(on, V(x + 2.6f, 7.4f, z), 9f, 2.4f));
                look.Lay(); over.Lay(false); Physics.SyncTransforms();

                // the hook: off the carpet, into the chest
                Transform old = l.All.FirstOrDefault(t => t != null && t.name == "Knights' grappling hook"); if (l.Check(old != null, "the hook on the carpet")) old.gameObject.SetActive(false);
                var item = AssetDatabase.LoadAssetAtPath<TreasureItem>("Assets/_Game/Resources/Treasure/hook.asset"); l.Check(item != null && item.chest != null, "the hook as a treasure");
                Vector3 stand = V(524.2f, 0f, -245f); if (!l.Check(Physics.Raycast(V(stand.x, 20f, stand.z), Vector3.down, out RaycastHit floor, 16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.point.y > 8f, "the keep's roof")) return; stand.y = floor.point.y;
                l.Check(!Physics.CheckBox(stand + Vector3.up * 1.4f, V(1.5f, 1.2f, 1.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore), "room for the chest"); Transform chest = l.Child("Treasure chest (hook)", root, stand, Quaternion.LookRotation(V(0.55f, 0f, -0.85f))); chest.gameObject.AddComponent<TreasureChest>().Fit(item, false); Lamp(on, stand + V(0.6f, 4f, -1.4f), 10f, 2.6f);

                // the look round, from the toy to Saturn
                var reveal = Child(root, "Where the hook leads"); void Key(string name, Vector3 eye, Vector3 at) { l.Child(name, reveal, eye, Quaternion.LookRotation(at - eye)); }
                Key("1 Crane", V(526f, 13.5f, -243f), V(498f, 14.5f, -249f)); Key("2 Shelf", V(506f, 27f, -262f), V(562f, 39f, -279f)); bool Clear(Vector3 a, Vector3 b) => !Physics.CheckSphere(b, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !Physics.SphereCast(a, 3f, (b - a).normalized, out _, Vector3.Distance(a, b), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Vector3 two = V(506f, 27f, -262f), four = V(462f, 74f, -112f), three = Vector3.zero; foreach (float py in new[] { 58f, 66f, 72f, 50f }) foreach (float pz in new[] { -250f, -230f, -210f, -190f }) foreach (float px in new[] { 480f, 465f, 450f, 495f, 510f }) if (three == Vector3.zero && Clear(two, V(px, py, pz)) && Clear(V(px, py, pz), four)) three = V(px, py, pz);
                if (!l.Check(three != Vector3.zero, $"a free way for the camera, by {three:F0}")) return; Key("3 Fan", three, V(480f, 84f, -128f)); Key("4 Saturn", four, V(389f, 86f, -40f));
                var pan = reveal.gameObject.AddComponent<RoomReveal>(); l.Set(pan, ("id", "hook-moment"), ("duration", 7f), ("handBack", 1.2f), ("skipAfter", 0.8f), ("music", null), ("letterbox", 0.09f));
                for (int i = 0; i + 1 < reveal.childCount; i++) if (Physics.Linecast(reveal.GetChild(i).position, reveal.GetChild(i + 1).position, out RaycastHit wall, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) l.Say($"the camera goes through {wall.collider.name} after key {i + 1}");
                Transform winch = l.Child("The crane winds", root, V(515f, 13f, -250f), Quaternion.identity); var ear = winch.gameObject.AddComponent<AudioSource>(); ear.clip = HookPlacesLander.Sound("Hook_Winch_Loop"); l.Check(ear.clip != null, "the winch's sound"); ear.playOnAwake = false; ear.spatialBlend = 1f; ear.minDistance = 10f; ear.maxDistance = 70f; ear.rolloffMode = AudioRolloffMode.Linear; ear.volume = 0.6f;
                l.Set(chest.gameObject.AddComponent<HookMoment>(), ("look", pan), ("crane", ear)); l.Say($"{coins} coins");
            }
        }
    }
}
#endif
