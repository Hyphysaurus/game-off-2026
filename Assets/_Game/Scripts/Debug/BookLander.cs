#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lays the game books about the house (D-0484). Re-run safe: replaces its own root.</summary>
    public static class BookLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Game Books (D-0484)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Book");
            if (!l.Open("Game Book (D-0484)")) return;
            var s = l.Settings<BookSettings>(BookSettings.ResourceName); l.Cue(s, "turn", Sfx + "Props/Book_Page_Turn_v1.wav"); l.Cue(s, "mark", Sfx + "UI/UI_Confirm_v1.wav");
            Material glow = l.Glow("Assets/_Game/Art/MiniGames/BookBeam.mat"); glow.SetColor("_BaseColor", new Color(1f, 0.85f, 0.3f, 0.45f)); EditorUtility.SetDirty(glow);
            Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            Transform mark = l.Child("Mark", l.Root, Vector3.zero, Quaternion.identity); GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder); beam.name = "Beam"; Object.DestroyImmediate(beam.GetComponent<Collider>()); beam.transform.SetParent(mark, false); beam.transform.localPosition = Vector3.up * 35f; beam.transform.localScale = new Vector3(3f, 35f, 3f); var look = beam.GetComponent<MeshRenderer>(); look.sharedMaterial = glow; look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; look.receiveShadows = false;
            var shared = mark.gameObject.AddComponent<BookMark>(); l.Set(shared, ("beam", beam));

            var rooms = new (string name, Vector3 wish)[] { ("Bedroom", new Vector3(0f, 0f, 10f)), ("Playroom", new Vector3(480f, 0f, -130f)), ("Downstairs", new Vector3(330f, -160f, -150f)), ("Garden", new Vector3(505f, -160f, 120f)) }; var books = new List<Transform>();
            foreach (var (name, wish) in rooms)
            {
                Vector3 w = wish; if (name == "Garden") w.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f); Vector3 at = l.Free(w, new Vector2(4.5f, 5f), 12f, 120f); if (!l.Ok) { l.Finish(); return; }
                Transform book = l.Child("Book, " + name, l.Root, at, Quaternion.identity); GameObject g = l.Place(Pack + "Prefabs/Stationery/Notebook_0" + (books.Count + 1) + ".prefab", book); if (g == null) { l.Finish(); return; }
                foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Rigidbody || c is MonoBehaviour)) Object.DestroyImmediate(c);
                // flat on the floor, the cover up
                Vector3 size = MiniGameLanding.Box(g.transform).size; if (size.y > size.z) g.transform.rotation = Quaternion.Euler(90f, 0f, 0f) * g.transform.rotation; else if (size.y > size.x) g.transform.rotation = Quaternion.Euler(0f, 0f, 90f) * g.transform.rotation; Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= 5.5f / Mathf.Max(b.size.x, b.size.z); b = MiniGameLanding.Box(g.transform); g.transform.position += at - new Vector3(b.center.x, b.min.y, b.center.z); l.Say($"{name}: notebook {size:F1}, now {b.size:F1}");
                GameObject mat = GameObject.CreatePrimitive(PrimitiveType.Cube); mat.name = "Mat"; Object.DestroyImmediate(mat.GetComponent<Collider>()); mat.transform.SetParent(book, false); mat.transform.localPosition = Vector3.up * 0.03f; mat.transform.localScale = new Vector3(5.6f, 0.06f, 6.7f); mat.GetComponent<MeshRenderer>().sharedMaterial = gold; g.transform.position += Vector3.up * 0.05f;   // so that it is seen from afar
                Vector3 eye = at + new Vector3(0f, 9f, -6f); Transform view = l.Child("View", book, eye, Quaternion.LookRotation(at - eye));
                Transform spot = l.Child("Play", book, at, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(7f, 5f, 8f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>(); l.Set(spot.gameObject.AddComponent<BookGame>(), ("session", session), ("view", view), ("mark", shared)); books.Add(book);
            }

            MiniGameLanding.RoomAt(Vector3.zero); List<BookPage> pages = BookPages.All(Resources.Load<ObjectiveSet>("ObjectiveSet"), l.Scene.handle);
            foreach (var room in pages.GroupBy(p => p.Room)) l.Say($"{room.Key} ({room.Count()}): " + string.Join(", ", room.Select(p => p.Title + (p.Star == "" ? " (no star)" : "")))); l.Check(pages.Count >= 50 && pages.All(p => p.Room != ""), pages.Count + " games, every one in a room"); l.Check(pages.Select(p => p.Title).Distinct().Count() == pages.Count, "no name twice");
            BookPage shown = pages.First(p => p.Title == "Ring Tower"); mark.position = shown.Game.transform.position; Vector3 o = books[0].position; l.Picture("book_view", o + new Vector3(0f, 9f, -6f), o, s.fieldOfView); l.Picture("book_beam", o + new Vector3(0f, 6f, -14f), mark.position + Vector3.up * 8f, 60f); Vector3 q = books[3].position; l.Picture("book_garden", q + new Vector3(-9f, 8f, -12f), q, 60f); mark.localPosition = Vector3.zero; beam.SetActive(false); l.Finish();
        }
    }
}
#endif
