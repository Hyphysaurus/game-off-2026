#if UNITY_EDITOR
using System.Linq;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lays the grounds again with the wavy fence, stream and woods (D-0549), says what was switched off in the old
    /// grounds and is on again, and photographs the yard. Run Land Upstairs after it: that hides the veranda's roof again.</summary>
    public static class YardLander
    {
        public static void Land()
        {
            var l = new MiniGameLanding("Yard"); if (!l.Open("Yard Check")) return;
            var outside = Objectives.Resolve(l.Scene, "Environment/Zones/R0_Outside");
            string[] Off() => outside.Find(GroundsBuilder.RootName).GetComponentsInChildren<Transform>(true).Where(t => !t.gameObject.activeSelf).Select(t => t.parent.name + "/" + t.name).ToArray();
            string[] before = Off();
            string report = GroundsBuilder.Land(l.Scene);
            Debug.Log(report);
            l.Check(!report.Contains("NOT landed"), "every part landed");
            l.Say("switched off before: " + string.Join(", ", before) + " | after: " + string.Join(", ", Off()));
            Physics.SyncTransforms();
            foreach (Component game in GameStops.All().Where(g => g.transform.position.y < -100f && g.transform.position.z > 30f))
                if (!GameStops.Stand(game, ShiftSize.Kid, 35f, null, out _, out _)) l.Say("LOOK: no clear floor to play " + GameStops.Name(game));
            bool fog = RenderSettings.fog; RenderSettings.fog = false;
            l.Picture("yard-top", new Vector3(400f, 1700f, -340f), new Vector3(400f, -160f, -339.9f), 82f);
            RenderSettings.fog = fog;
            l.Picture("yard-stream", new Vector3(-190f, -70f, 120f), new Vector3(-340f, -160f, -250f), 65f);
            l.Picture("yard-woods", new Vector3(-60f, -100f, -720f), new Vector3(-360f, -130f, -1100f), 70f);
            l.Picture("yard-pondwoods", new Vector3(300f, -50f, 180f), new Vector3(520f, -130f, 640f), 70f);
            Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }
    }
}
#endif
