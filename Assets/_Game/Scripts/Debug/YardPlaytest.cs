#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ShiftJam
{
    /// <summary>A play-mode walk through the backyard (D-0549 to D-0551), driven by a virtual keyboard. Only acts when Unity is
    /// started with -yardtest (batch: -executeMethod ShiftJam.YardPlaytest.Run). Writes Logs/yardtest/. Never saves a scene.</summary>
    public sealed class YardPlaytest : MonoBehaviour
    {
        private const string Flag = "-yardtest", Dir = "Logs/yardtest/";
        private const float Lawn = -160.3f;
        private static Keyboard _keys;
        private static readonly Dictionary<string, int> Errors = new Dictionary<string, int>();

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            BackUp();
            EditorApplication.isPlaying = true;
        }

        // His save data: every key a walk can write, kept in a file before play and put back after (restore by hand: -executeMethod ShiftJam.YardPlaytest.Restore).
        private const string Kept = Dir + "prefs-before.txt";
        private static readonly string[] Texts = { "ShiftJam.Save.v2.0", "ShiftJam.Save.v2.1", "ShiftJam.Save.v2.2", "ShiftJam.Seen.v1.0", "ShiftJam.Seen.v1.1", "ShiftJam.Seen.v1.2", "ShiftJam.Box.v1.0", "ShiftJam.Box.v1.1", "ShiftJam.Box.v1.2" };

        private static void BackUp()
        {
            Directory.CreateDirectory(Dir);
            if (File.Exists(Kept)) Restore();   // an earlier run that never finished
            var lines = Texts.Select(k => PlayerPrefs.HasKey(k) ? k + "\t" + PlayerPrefs.GetString(k) : k).ToList();
            lines.Add(PlayerPrefs.HasKey("ShiftJam.Slot") ? "ShiftJam.Slot\t" + PlayerPrefs.GetInt("ShiftJam.Slot") : "ShiftJam.Slot");
            File.WriteAllLines(Kept, lines);
            PlayerPrefs.SetInt("ShiftJam.Slot", 2);
            foreach (var k in Texts.Where(k => k.EndsWith(".2"))) PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
        }

        public static void Restore()
        {
            if (!File.Exists(Kept)) return;
            foreach (var line in File.ReadAllLines(Kept))
            {
                var p = line.Split(new[] { '\t' }, 2);
                if (p.Length == 1) PlayerPrefs.DeleteKey(p[0]);
                else if (p[0] == "ShiftJam.Slot") PlayerPrefs.SetInt(p[0], int.Parse(p[1]));
                else PlayerPrefs.SetString(p[0], p[1]);
            }
            PlayerPrefs.Save();
            File.Copy(Kept, Dir + "prefs-restored.txt", true);
            File.Delete(Kept);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Ready()
        {
            if (!Environment.GetCommandLineArgs().Contains(Flag)) return;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keys = InputSystem.AddDevice<Keyboard>("YardKeys");
            Application.logMessageReceived += (msg, stack, type) =>
            {
                if (type != LogType.Error && type != LogType.Exception) return;
                string key = msg.Split('\n')[0] + " @ " + (stack ?? "").Split('\n').FirstOrDefault(x => x.Contains("ShiftJam"));
                Errors[key] = Errors.TryGetValue(key, out int n) ? n + 1 : 1;
            };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (!Environment.GetCommandLineArgs().Contains(Flag)) return;
            var go = new GameObject("YardPlaytest");
            DontDestroyOnLoad(go);
            go.AddComponent<YardPlaytest>();
        }

        private PlayerMotor _motor;
        private Shifter _shift;
        private ShoulderCamera _rig;
        private float _started;

        private void Say(string line) { File.AppendAllText(Dir + "results.txt", line + "\n"); Debug.Log("[YardTest] " + line); }
        private void Result(string what, bool? ok, string evidence) => Say($"{(ok == null ? "NOT REACHED" : ok.Value ? "PASS" : "FAIL")} | {what} | {evidence}");
        private Vector3 P => _motor.transform.position;
        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        private static string V(Vector3 v) => $"({v.x:F1}, {v.y:F1}, {v.z:F1})";

        private void Keys(params Key[] down) => InputSystem.QueueStateEvent(_keys, new KeyboardState(down));

        private void Start()
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Dir + "results.txt", "");
            Time.captureDeltaTime = 1f / 60f;
            _started = Time.realtimeSinceStartup;
            StartCoroutine(Guarded(Environment.GetCommandLineArgs().Contains("-yardprobe") ? Chain() : All()));
        }

        private int _frozen;

        private void Update()
        {
            if (_motor != null && Time.timeScale == 0f) { if (_frozen++ == 0) Say("info | time was held at 0 during the walk; set back to 1"); Time.timeScale = 1f; }
            if (Time.realtimeSinceStartup - _started > 420f) { Say("STOPPED: seven minutes"); End(); }
        }

        private IEnumerator Guarded(IEnumerator run)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(run);
            while (stack.Count > 0)
            {
                object next;
                try
                {
                    if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                    next = stack.Peek().Current;
                }
                catch (Exception e) { Say("DRIVER ERROR: " + e); stack.Pop(); continue; }
                if (next is IEnumerator inner) { stack.Push(inner); continue; }
                yield return next;
            }
            End();
        }

        private void End()
        {
            foreach (var e in Errors.OrderByDescending(x => x.Value).Take(15)) Say($"ERRORLOG x{e.Value}: {e.Key}");
            Restore();
            Say("DONE (saves restored)");
            EditorApplication.Exit(0);
        }

        private IEnumerator Wait(float seconds) { for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null; }

        private IEnumerator Size(ShiftSize want)
        {
            if (_shift.Size == want) yield break;
            _shift.ShiftTo(want);
            float t = 0f;
            while ((_shift.Shifting || _shift.Size != want) && t < 6f) { t += Time.deltaTime; yield return null; }
            yield return Wait(0.3f);
        }

        private IEnumerator Place(Vector3 at, Vector3 look)
        {
            Keys();
            float yaw = Quaternion.LookRotation(Flat(look - at) == Vector3.zero ? Vector3.forward : Flat(look - at)).eulerAngles.y;
            var turn = Quaternion.Euler(0f, yaw, 0f);
            _motor.Warp(at, turn);
            if (_motor.TryGetComponent(out Respawn r)) r.SetPoint(at, turn);
            if (_rig != null) _rig.Warp(yaw, 10f);
            yield return Wait(0.5f);
        }

        /// <summary>Holds forward toward the target until within near, or the time runs out. Jump: asked each frame.</summary>
        private IEnumerator Walk(Vector3 to, float near, float seconds, Func<bool> jump = null)
        {
            float held = 0f;
            for (float t = 0f; t < seconds && Flat(to - P).magnitude > near; t += Time.deltaTime)
            {
                if (_rig != null) _rig.Warp(Quaternion.LookRotation(Flat(to - P)).eulerAngles.y, 10f);
                if (jump != null && _motor.Grounded && held <= -0.1f && jump()) held = 0.45f;
                held -= Time.deltaTime;
                if (held > 0f) Keys(Key.W, Key.Space); else Keys(Key.W);
                yield return null;
            }
            Keys();
            yield return null;
        }

        private void Shot(string name)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var rt = new RenderTexture(960, 540, 24);
            var was = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = was;
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Dir + name + ".png", tex.EncodeToPNG());
            Destroy(tex); rt.Release();
        }

        private static Transform Named(string root, string path)
        {
            var go = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == root);
            return go == null ? null : go.transform.Find(path);
        }

        private void Near(Vector3 at, float r, string label)
        {
            var seen = Physics.OverlapBox(at, new Vector3(r, 25f, r), Quaternion.identity, ~0, QueryTriggerInteraction.Collide)
                .Where(c => !(c is TerrainCollider) && c.bounds.size.x < 150f).OrderBy(c => c.bounds.min.y).Take(30);
            foreach (var c in seen)
                Say($"info | {label}: {c.transform.parent?.name}/{c.name} {c.GetType().Name}{(c.isTrigger ? " trigger" : "")} x {c.bounds.min.x:F1}..{c.bounds.max.x:F1} z {c.bounds.min.z:F1}..{c.bounds.max.z:F1} up {c.bounds.min.y - Lawn:F1}..{c.bounds.max.y - Lawn:F1}");
        }

        private IEnumerator Probe()
        {
            var again = Setup();
            while (again.MoveNext()) yield return again.Current;
            var layout = AssetDatabase.LoadAssetAtPath<GroundsLayout>("Assets/_Game/Data/Garden/GroundsLayout.asset");
            int b = 0;
            foreach (var bridge in layout.bridges)
            {
                b++;
                Vector3 p0 = new Vector3(bridge.from.x, Lawn + 0.5f, bridge.from.y), p1 = new Vector3(bridge.to.x, Lawn, bridge.to.y);
                Vector3 way = p1 - p0; way.y = 0f; way.Normalize(); Vector3 side = new Vector3(way.z, 0f, -way.x);
                Near((p0 + p1) * 0.5f, 25f, "bridge " + b);
                foreach (float off in new[] { 0f, -8f, 8f })
                    foreach (bool hop in new[] { false, true })
                    {
                        yield return Size(ShiftSize.Toy);
                        yield return Place(p0 - way * 8f + side * off, p1 + side * off);
                        float top = -99f, still = 0f; Vector3 last = P;
                        IEnumerator w = Walk(p1 + way * 8f + side * off, 3f, 16f, () => hop && still > 0.25f);
                        while (w.MoveNext()) { top = Mathf.Max(top, P.y - Lawn); still = Flat(P - last).magnitude < 0.02f ? still + Time.deltaTime : 0f; last = P; yield return w.Current; }
                        bool over = Flat(p1 + way * 8f + side * off - P).magnitude < 6f;
                        Result($"probe bridge {b}, line {off:F0} off centre, {(hop ? "jumping when stuck" : "walking")}", over, $"ended {V(P)}, {Vector3.Dot(Flat(P - p0), way):F1} along of {Flat(p1 - p0).magnitude:F0}, highest {top:F1}");
                        if (off == 0f && !hop) Shot("bridge-probe-" + b);
                    }
                yield return Place(p0 - way * 20f + side * 22f + Vector3.up, (p0 + p1) * 0.5f); Shot("bridge-side-" + b);
            }

            var grove = Named("Yard Beats (D-0551)", "Mushroom grove");
            var caps = Enumerable.Range(0, 3).Select(i => grove.Find("Cap " + i).position).ToArray();
            Say($"info | cap boxes at {V(caps[0])}, {V(caps[1])}, {V(caps[2])}; lawn {Lawn}");
            Near(caps[1], 16f, "grove");
            foreach (var dir in new[] { Vector3.left, Vector3.back, Vector3.forward })
                foreach (float from in new[] { 5f, 7f, 9f })
                {
                    Vector3 start = new Vector3(caps[0].x, Lawn + 0.3f, caps[0].z) + dir * 14f;
                    yield return Place(start, caps[0]);
                    float high = 0f, held = 0f; bool jumped = false; float up = -1f;
                    for (float t = 0f; t < 5f; t += Time.deltaTime)
                    {
                        float d = Flat(caps[0] - P).magnitude;
                        if (!jumped && d < from && _motor.Grounded) { jumped = true; held = 0.6f; }
                        held -= Time.deltaTime;
                        if (_rig != null && d > 0.3f) _rig.Warp(Quaternion.LookRotation(Flat(caps[0] - P)).eulerAngles.y, 10f);
                        if (d > 0.4f) { if (held > 0f) Keys(Key.W, Key.Space); else Keys(Key.W); } else Keys();
                        high = Mathf.Max(high, P.y - Lawn);
                        if (_motor.Grounded && d < 3f) up = Mathf.Max(up, P.y - Lawn);
                        yield return null;
                    }
                    Keys();
                    Say($"info | mushroom approach from {dir}, jump at {from}: highest {high:F1}, stood at {up:F1} on cap 1, ended {V(P)}");
                }
            // is the chain sound once he is on the first cap?
            yield return Place(caps[0] + Vector3.up * 1.5f, caps[1]);
            float best = 0f; var order = new List<string>();
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                Vector3 goal = P.x < caps[1].x - 1f && best < 6f ? caps[1] : caps[2];
                if (t > 0.5f && _rig != null && Flat(goal - P).magnitude > 0.3f) _rig.Warp(Quaternion.LookRotation(Flat(goal - P)).eulerAngles.y, 10f);
                if (t > 0.5f && Flat(goal - P).magnitude > 1f) Keys(Key.W); else Keys();
                best = Mathf.Max(best, P.y - Lawn);
                if (order.Count < 24 && Time.frameCount % 15 == 0) order.Add($"({P.x - caps[0].x:F0},{P.y - Lawn:F0})");
                yield return null;
            }
            Keys();
            Say($"info | dropped onto cap 1: highest {best:F1}, path (x from cap 1, height) {string.Join(" ", order)}");
            Shot("mushrooms-from-cap");
            yield return Place(caps[1] + new Vector3(0f, -caps[1].y + Lawn + 0.3f, -30f), caps[1]); Shot("mushrooms-front");

            yield return Size(ShiftSize.Kid);
            yield return Place(new Vector3(-300f, Lawn + 0.5f, -300f), new Vector3(-390f, Lawn, -300f));
            var k = Walk(new Vector3(-390f, Lawn, -300f), 3f, 20f, () => P.y < Lawn - 2f);
            while (k.MoveNext()) yield return k.Current;
            yield return Wait(2f);
            Near(P, 8f, "where life size ended");
            Say($"info | life size ended {V(P)}, grounded {_motor.Grounded}");
            Shot("stream-kid-end");
        }

        private IEnumerator Chain()
        {
            var again = Setup();
            while (again.MoveNext()) yield return again.Current;
            yield return Size(ShiftSize.Toy);
            var grove = Named("Yard Beats (D-0551)", "Mushroom grove");
            var caps = Enumerable.Range(0, 3).Select(i => grove.Find("Cap " + i).position).ToArray();
            Vector3 star = grove.Find("Star yard-mushrooms").position;
            // how soon after a bounce he starts forward, and how near the middle he lets go
            float bestNear = 999f; int bestCap = 0, reached = 0, runs = 0;
            foreach (float delay in new[] { 0f, 0.15f, 0.3f, 0.45f, 0.6f })
                foreach (float lead in new[] { 0.3f, 1.5f, 3f })
                {
                    yield return Place(caps[0] + Vector3.up * 1.2f, caps[1]);
                    int at = 0, top = 1; float since = 0f, near = 999f, was = 0f;
                    for (float t = 0f; t < 7f; t += Time.deltaTime)
                    {
                        float vy = _motor.Velocity.y;
                        if (was <= 0f && vy > 5f)   // a throw: which cap was it, and aim at the next
                        {
                            int c = Enumerable.Range(0, 3).OrderBy(i => (P - caps[i]).sqrMagnitude).First();
                            if (Flat(P - caps[c]).magnitude < 3.5f && Mathf.Abs(P.y - caps[c].y) < 3f) { at = c + 1; top = Mathf.Max(top, c + 1); since = 0f; }
                        }
                        was = vy; since += Time.deltaTime;
                        Vector3 goal = at == 0 ? caps[0] : at < 3 ? caps[at] : star;
                        if (_rig != null && Flat(goal - P).magnitude > 0.2f) _rig.Warp(Quaternion.LookRotation(Flat(goal - P)).eulerAngles.y, 10f);
                        if (since > delay && Flat(goal - P).magnitude > lead) Keys(Key.W); else Keys();
                        near = Mathf.Min(near, (P + Vector3.up - star).magnitude);
                        yield return null;
                    }
                    Keys(); runs++; if (near <= 2.6f) reached++;
                    bestNear = Mathf.Min(bestNear, near); bestCap = Mathf.Max(bestCap, top);
                    Say($"info | chain: forward after {delay:F2} s, let go {lead:F1} short: highest cap {top}, nearest to star {near:F1}");
                    if (near <= 2.6f) Shot("mushrooms-at-star");
                }
            Result("mushroom chain from the first cap to the star", reached > 0, $"{reached} of {runs} timings reached it; highest cap bounced {bestCap} of 3, nearest {bestNear:F1}");
        }

        private IEnumerator Setup()
        {
            for (int f = 0; f < 30; f++) yield return null;
            foreach (var title in FindObjectsByType<TitleMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Destroy(title.gameObject);
            Time.timeScale = 1f; AudioListener.pause = false;
            yield return null; yield return null;
            Time.timeScale = 1f;
            _motor = FindFirstObjectByType<PlayerMotor>();
            _shift = _motor.GetComponent<Shifter>();
            if (_motor.TryGetComponent(out PlayerInput input)) input.enabled = true;
            _rig = PlayerSlot.RigFor(_motor.transform);
            if (_rig != null) _rig.enabled = true;
            yield return Wait(3f);
        }

        private IEnumerator All()
        {
            for (int f = 0; f < 30; f++) yield return null;   // frames, not seconds: the title holds time still
            Say($"info | after 30 frames: timeScale {Time.timeScale}, deltaTime {Time.deltaTime}");
            foreach (var title in FindObjectsByType<TitleMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Destroy(title.gameObject);
            Time.timeScale = 1f; AudioListener.pause = false;
            yield return null; yield return null;
            Time.timeScale = 1f;
            _motor = FindFirstObjectByType<PlayerMotor>();
            _shift = _motor.GetComponent<Shifter>();
            if (_motor.TryGetComponent(out PlayerInput input)) input.enabled = true;
            _rig = PlayerSlot.RigFor(_motor.transform);
            if (_rig != null) _rig.enabled = true;
            SaveGame.Clear(SaveGame.Slot);
            yield return Wait(3f);
            Say($"info | world up: timeScale {Time.timeScale}, frame {Time.frameCount}, size {_shift.Size}, at {V(P)}, rig {_rig != null}, {Time.realtimeSinceStartup - _started:F0} s real");
            yield return Size(ShiftSize.Toy);

            // 0: does the driver move him at all
            yield return Place(new Vector3(-60f, Lawn + 0.3f, -500f), new Vector3(-60f, Lawn, -480f));
            Vector3 a0 = P;
            yield return Walk(a0 + Vector3.forward * 15f, 1f, 4f);
            bool moves = Flat(P - a0).magnitude > 10f;
            Result("driver: toy walks on the lawn", moves, $"{V(a0)} to {V(P)}, size {_shift.Size}");
            if (!moves) yield break;

            // 1: the stream, off the bridges, and the bridges
            foreach (var size in new[] { ShiftSize.Toy, ShiftSize.Kid })
            {
                yield return Size(size);
                var from = new Vector3(-300f, Lawn + 0.5f, -300f); var to = new Vector3(-390f, Lawn, -300f);
                yield return Place(from, to);
                float low = P.y;
                IEnumerator w = Walk(to, 3f, 20f, () => P.y < Lawn - 2f);
                while (w.MoveNext()) { low = Mathf.Min(low, P.y); yield return w.Current; }
                Result($"wade the stream at z -300, {size}", Flat(to - P).magnitude < 6f, $"ended {V(P)}, lowest y {low:F1}");
                if (size == ShiftSize.Toy) Shot("stream-toy");
                // Jump west into the fence from the bank, then stand still: nobody should be left up on it.
                var far = new Vector3(-460f, Lawn, -300f);
                for (int t = 0; t < 3; t++) { var hop = Walk(far, 1f, 6f, () => true); while (hop.MoveNext()) yield return hop.Current; }
                yield return new WaitForSeconds(3f);
                Result($"not left on the fence, {size}", P.y < Lawn + 8f, $"ended {V(P)}");
            }
            var layout = AssetDatabase.LoadAssetAtPath<GroundsLayout>("Assets/_Game/Data/Garden/GroundsLayout.asset");
            int b = 0;
            foreach (var bridge in layout.bridges)
            {
                b++;
                foreach (var size in new[] { ShiftSize.Toy, ShiftSize.Kid })
                {
                    yield return Size(size);
                    Vector3 p0 = new Vector3(bridge.from.x, Lawn + 0.5f, bridge.from.y), p1 = new Vector3(bridge.to.x, Lawn, bridge.to.y);
                    Vector3 way = (p1 - p0); way.y = 0f; way.Normalize();
                    yield return Place(p0 - way * 6f, p1);
                    float low = P.y;
                    IEnumerator w = Walk(p1 + way * 6f, 3f, 20f, () => P.y < Lawn - 2f);
                    while (w.MoveNext()) { low = Mathf.Min(low, P.y); yield return w.Current; }
                    Result($"bridge {b}, {size}", Flat(p1 + way * 6f - P).magnitude < 6f && low > Lawn - 3f, $"ended {V(P)}, lowest y {low:F1}");
                }
                Shot("bridge-" + b);
            }
            yield return Size(ShiftSize.Toy);

            // 2: stepping stones, jump by jump
            var stones = Named("Yard Quest (D-0550)", "Stepping stones");
            if (stones == null) Result("stepping stones", null, "root not found");
            else
            {
                var list = stones.Cast<Transform>().Where(t => t.name == "Stone").ToList();
                var start = stones.Find("Start");
                yield return Place(start.position + Vector3.up * 0.2f, list[0].position);
                Say($"info | stones {list.Count}, start {V(start.position)}, first stone {V(list[0].position)}, player {V(P)}");
                int reached = 0, falls = 0; var missed = new List<int>();
                for (int i = 0; i < list.Count; i++)
                {
                    Vector3 goal = new Vector3(list[i].position.x, Lawn + 0.6f, list[i].position.z);
                    bool got = false;
                    for (int tries = 0; tries < 3 && !got; tries++)
                    {
                        Transform from = i > 0 ? list[i - 1] : null;
                        float radius = from != null ? from.lossyScale.x * 0.5f : 1f;
                        IEnumerator w = Walk(goal, 0.6f, 4f, () => from == null ? Flat(goal - P).magnitude < 4f : Flat(P - from.position).magnitude > radius - 0.6f);
                        while (w.MoveNext()) yield return w.Current;
                        yield return Wait(0.35f);
                        got = Flat(goal - P).magnitude < list[i].lossyScale.x * 0.5f + 0.3f && P.y > Lawn - 0.5f;
                        if (!got)
                        {
                            falls++;
                            Say($"info | stone {i + 1} try {tries + 1}: ended {V(P)}, wanted {V(goal)}");
                            if (i > 0) yield return Place(new Vector3(list[i - 1].position.x, Lawn + 0.8f, list[i - 1].position.z), goal);
                            else yield return Place(start.position + Vector3.up * 0.2f, goal);
                        }
                    }
                    if (got) reached++; else { missed.Add(i + 1); yield return Place(goal + Vector3.up * 0.3f, i + 1 < list.Count ? list[i + 1].position : goal + Vector3.forward); }
                    if (i == list.Count / 2) Shot("stones-mid");
                }
                Result("stepping stones: bot lands each", missed.Count == 0, $"{reached} of {list.Count} landed, {falls} missed tries, never landed: {(missed.Count == 0 ? "none" : string.Join(",", missed))}");
                Shot("stones-end");
                // water puts a toy back
                Vector3 mid = (list[list.Count - 8].position + list[list.Count - 7].position) * 0.5f + Vector3.right * 5f;
                yield return Place(new Vector3(mid.x, Lawn + 1f, mid.z), start.position);
                yield return Wait(2f);
                Result("falling in the water returns the toy to the start", Flat(P - start.position).magnitude < 4f, $"dropped at {V(mid)}, ended {V(P)}");
            }

            // 3: mushrooms
            var grove = Named("Yard Beats (D-0551)", "Mushroom grove");
            if (grove == null) Result("mushroom bounce", null, "not found");
            else
            {
                var caps = Enumerable.Range(0, 3).Select(i => grove.Find("Cap " + i).position + Vector3.up * 0.15f).ToArray();
                Vector3 star = grove.Find("Star yard-mushrooms").position;
                float best = -999f, nearest = 999f; var got = new bool[3];
                for (int tries = 0; tries < 3 && nearest > 2.5f; tries++)
                {
                    yield return Place(caps[0] + new Vector3(-9f, -caps[0].y + Lawn + 0.3f, 0f), caps[0]);
                    int at = 0;
                    for (float t = 0f; t < 9f && nearest > 2.5f; t += Time.deltaTime)
                    {
                        Vector3 target = at < 3 ? caps[at] : star;
                        if (at < 3 && Flat(P - caps[at]).magnitude < 2.6f && P.y > caps[at].y - 0.3f && _motor.Velocity.y > 2f) { got[at] = true; at++; continue; }
                        if (_rig != null && Flat(target - P).magnitude > 0.3f) _rig.Warp(Quaternion.LookRotation(Flat(target - P)).eulerAngles.y, 10f);
                        bool jump = at == 0 && _motor.Grounded && Flat(target - P).magnitude < 4.5f;
                        if (Flat(target - P).magnitude > 0.5f) { if (jump) Keys(Key.W, Key.Space); else Keys(Key.W); } else Keys();
                        best = Mathf.Max(best, P.y - Lawn);
                        nearest = Mathf.Min(nearest, (P + Vector3.up - star).magnitude);
                        yield return null;
                    }
                    Keys();
                    Say($"info | mushroom try {tries + 1}: caps bounced {got.Count(x => x)}, highest so far {best:F1}, nearest to star {nearest:F1}");
                }
                Result("mushroom bounce reaches the star", nearest <= 2.6f, $"bounced on caps {string.Join(",", got)}, highest {best:F1} above lawn (star at {star.y - Lawn:F1}), nearest {nearest:F1}");
                yield return Place(caps[0] + new Vector3(-6f, -caps[0].y + Lawn + 0.3f, -6f), caps[1]); Shot("mushrooms");
            }

            // 5: slimes
            var quest = "Yard Quest (D-0550)";
            var slimes = FindObjectsByType<DarkMonster>(FindObjectsSortMode.None).Where(m => m.name.StartsWith("Woods slime")).OrderBy(m => m.name).ToArray();
            SaveGame.Clear(SaveGame.Slot);
            yield return Wait(1f);
            DarkMonster.ReviveAll();
            yield return Wait(1f);
            if (slimes.Length == 0) Result("slimes", null, "none active");
            else
            {
                var s = slimes[0];
                yield return Place(s.transform.position + new Vector3(0f, 0.3f, -7f), s.transform.position);
                var was = slimes.Select(m => m.transform.position).ToArray();
                Vector3 me = P; float closest = 999f, pushed = 0f;
                for (float t = 0f; t < 6f; t += Time.deltaTime) { foreach (var m in slimes) closest = Mathf.Min(closest, Flat(m.transform.position - P).magnitude); pushed = Mathf.Max(pushed, Flat(P - me).magnitude); yield return null; }
                Shot("slimes");
                string moved = string.Join(", ", slimes.Select((m, i) => $"{m.name.Split(' ').Last()}: {Flat(m.transform.position - was[i]).magnitude:F1} (y {m.transform.position.y - Lawn:F1})"));
                Result("slimes wake and come for the toy", closest < 3f, $"{slimes.Length} active, closest {closest:F1}, toy pushed {pushed:F1}, moved {moved}");
            }

            // 4: lanterns by flashlight
            var lamps = Enumerable.Range(1, 3).Select(i => Named(quest, "Woods lantern " + i)).ToArray();
            var flashlight = FindObjectsByType<Flashlight>(FindObjectsSortMode.None).OrderBy(f => f.name).FirstOrDefault();
            if (lamps.Any(x => x == null) || flashlight == null) Result("lanterns", null, "lamps or flashlight not found");
            else
            {
                yield return Place(lamps[0].position + new Vector3(0f, 0.5f, -5f), lamps[0].position);
                flashlight.transform.position = P + Vector3.up;
                var who = _motor.GetComponentInChildren<Interactor>();
                Say($"info | flashlight '{flashlight.name}', can take {flashlight.CanTake(who)}");
                flashlight.Interact(who);
                yield return Wait(0.5f);
                flashlight.Set(true, false);
                int lit = 0;
                foreach (var lamp in lamps)
                {
                    var light = lamp.GetComponent<NestLight>();
                    foreach (float back in new[] { 5f, 3f, 7f })
                    {
                        if (light.Lit) break;
                        yield return Place(lamp.position + new Vector3(0f, 0.3f, -back), lamp.position);
                        if (_rig != null) _rig.Warp(0f, 5f);
                        yield return Wait(3f);
                    }
                    var target = lamp.GetComponent<LightTarget>();
                    Say($"info | {lamp.name} at {V(lamp.position)}: lit {light.Lit}, fill {target.Fill:F2}, in hand {flashlight.InHand}, beam from {V(flashlight.Beam.transform.position)} facing {V(flashlight.Beam.transform.forward)}");
                    if (light.Lit) lit++;
                    Shot("lantern-" + lamp.name.Last());
                }
                var nest = Named(quest, "Woods nest").GetComponent<MonsterNest>();
                Result("lanterns fill from the held flashlight", lit == 3, $"{lit} of 3 lit, in hand {flashlight.InHand}");
                Result("all three lit puts the nest to sleep", lit == 3 ? !nest.Awake_ : (bool?)null, $"nest awake {nest.Awake_}");
                flashlight.Set(false, true);
            }

            // 6: the camp
            var camp = Named(quest, "Soldier camp");
            if (camp == null) Result("soldier camp", null, "not found");
            else
            {
                var squad = camp.GetComponentsInChildren<ToySoldier>();
                var gate = camp.GetComponent<SquadGate>();
                var post = squad.Length > 0 ? squad[0].transform.position : new Vector3(-239f, Lawn, -510f);
                var health = _motor.GetComponent<Damageable>();
                float hp = health != null ? health.Health : -1f;
                yield return Place(post + new Vector3(0f, 0.3f, -9f), post);
                Vector3 me = P; float pushed = 0f, lowHp = hp, turned = 0f;
                var faces = squad.Select(x => x.transform.forward).ToArray();
                for (float t = 0f; t < 7f; t += Time.deltaTime)
                {
                    pushed = Mathf.Max(pushed, Flat(P - me).magnitude); if (health != null) lowHp = Mathf.Min(lowHp, health.Health);
                    for (int i = 0; i < squad.Length; i++) turned = Mathf.Max(turned, Vector3.Angle(faces[i], squad[i].transform.forward));
                    yield return null;
                }
                Shot("camp");
                Result("soldiers notice and shoot the toy", pushed > 0.5f || lowHp < hp, $"{squad.Length} soldiers, health {hp} to {lowHp}, pushed {pushed:F1}, most turn {turned:F0} deg, ys {string.Join(",", squad.Select(x => (x.transform.position.y - Lawn).ToString("F1")))}");
                foreach (var x in squad) if (x.TryGetComponent(out Damageable d)) d.Hit(new DamageInfo(10000f, Vector3.zero, x.transform.position, _motor.transform));
                yield return Wait(1f);
                Result("knocking all four down counts the camp as broken (damage applied by script, not by shooting)", gate.Routed, $"routed {gate.Routed}");
            }

            // 7: plate and log
            var plate = Named(quest, "Plate");
            var log = Named(quest, "Hollow log");
            if (plate == null || log == null) Result("plate and log", null, "not found");
            else
            {
                var shutter = log.Find("Shutter").gameObject;
                Result("log starts shut", shutter.activeSelf, $"shutter active {shutter.activeSelf}");
                yield return Size(ShiftSize.Toy);
                yield return Place(plate.position + new Vector3(0f, 0.3f, -14f), plate.position);
                yield return Walk(plate.position, 2f, 5f);
                yield return Wait(0.5f);
                Result("a toy does not press the plate", shutter.activeSelf, $"at {V(P)}, shutter active {shutter.activeSelf}");
                yield return Size(ShiftSize.Kid);
                yield return Place(plate.position + new Vector3(0f, 0.5f, -45f), plate.position);
                yield return Walk(plate.position, 6f, 6f);
                yield return Wait(0.5f);
                Shot("plate-kid");
                Result("life size presses the plate and opens the log", !shutter.activeSelf, $"size {_shift.Size} at {V(P)}, shutter active {shutter.activeSelf}");
                yield return Size(ShiftSize.Toy);
                var star = log.Find("Star yard-log").position;
                yield return Place(log.position + new Vector3(0f, 0.3f, -18f), star);
                yield return Walk(star, 1f, 6f, () => P.y < Lawn - 0.1f);
                Shot("log-inside");
                Result("a toy walks into the log to the star", Flat(star - P).magnitude < 2f, $"ended {V(P)}, star {V(star)}");
            }

            // 8: gems and chest
            var hunt = Named("Yard Beats (D-0551)", "Gem hunt");
            if (hunt == null) Result("gems", null, "not found");
            else
            {
                var gems = hunt.Cast<Transform>().Where(t => t.name.StartsWith("Gem ")).ToArray();
                var prize = hunt.Find("Prize").gameObject;
                Result("chest star hidden before the gems", !prize.activeSelf, $"prize active {prize.activeSelf}");
                foreach (var gem in gems)
                {
                    Vector3 at = gem.position; bool got = false;
                    foreach (var side in new[] { Vector3.back, Vector3.right, Vector3.forward, Vector3.left })
                    {
                        yield return Place(new Vector3(at.x, Lawn + 0.5f, at.z) + side * 7f, at);
                        yield return Walk(at, 0.5f, 4f, () => P.y < Lawn - 0.3f);
                        yield return Wait(0.2f);
                        if (SaveGame.Seen(SaveGame.Slot, "yard:gem:" + gem.name)) { got = true; break; }
                    }
                    Result($"{gem.name} can be walked into", got, $"at {V(at)}, player ended {V(P)}");
                }
                Result("all five gems show the chest star", prize.activeSelf, $"prize active {prize.activeSelf}");
                var chest = prize.transform.Find("Star yard-chest").position;
                yield return Place(chest + new Vector3(0f, -1.5f, -12f), chest); Shot("chest");
                yield return Walk(chest, 0.6f, 5f);
                Result("a toy can reach the chest star", Flat(chest - P).magnitude < 2f, $"ended {V(P)}, star {V(chest)}");
            }

            // 9: kitten
            var kitten = Named("Yard Beats (D-0551)", "Lost kitten"); var basket = Named("Yard Beats (D-0551)", "Kitten basket");
            if (kitten == null || basket == null) Result("kitten", null, "not found");
            else
            {
                Vector3 lost = kitten.position;
                yield return Place(lost + new Vector3(0f, 0.3f, -10f), lost);
                Shot("kitten");
                yield return Walk(lost, 4f, 5f);
                yield return Wait(0.5f);
                float longest = 0f;
                for (int leg = 1; leg <= 8; leg++)
                {
                    Vector3 step = Vector3.Lerp(lost, basket.position, leg / 8f); step.y = Lawn;
                    yield return Walk(step, 3f, 12f, () => P.y < Lawn - 0.3f);
                    longest = Mathf.Max(longest, Flat(kitten.position - P).magnitude);
                    Say($"info | kitten leg {leg}: toy {V(P)}, kitten {V(kitten.position)}");
                }
                yield return Walk(basket.position + new Vector3(0f, 0f, 6f), 2f, 6f);
                yield return Wait(3f);
                bool home = Flat(kitten.position - basket.position).magnitude < 1f;
                Result("kitten follows to the basket", home, $"kitten ended {V(kitten.position)}, basket {V(basket.position)}, longest gap {longest:F1}");
                Shot("kitten-home");
            }

            // 10: the new mascots
            foreach (var name in new[] { "The woods bird", "The bridge robot", "The pond chick" })
            {
                var lost = FindFirstObjectByType<LostMascots>(FindObjectsInactive.Include);
                var t = lost.transform.parent.Find(name);
                if (t == null) { Result(name, null, "not found"); continue; }
                Vector3 at = t.position; bool got = false;
                foreach (var side in new[] { Vector3.back, Vector3.right, Vector3.forward, Vector3.left })
                {
                    yield return Place(new Vector3(at.x, Lawn + 0.5f, at.z) + side * 7f, at);
                    yield return Walk(at, 0.5f, 4f, () => P.y < Lawn - 0.3f);
                    yield return Wait(0.2f);
                    if (SaveGame.Seen(SaveGame.Slot, "mascot:" + name)) { got = true; break; }
                }
                Result($"mascot '{name}' can be walked into", got, $"at {V(at)}, player ended {V(P)}");
            }

            // 11: what the trees cost, against open lawn (one camera render and readback; not a game frame rate)
            foreach (var (name, eye, at) in new[] { ("lawn", new Vector3(300f, -130f, -700f), new Vector3(340f, -150f, -900f)), ("woods", new Vector3(-60f, -130f, -900f), new Vector3(-400f, -140f, -1200f)) })
            {
                yield return Size(ShiftSize.Toy);
                yield return Place(new Vector3(eye.x, Lawn + 0.3f, eye.z), at);
                var cam = Camera.main; var rt = new RenderTexture(1280, 720, 24); var tex = new Texture2D(1, 1);
                var watch = new System.Diagnostics.Stopwatch();
                for (int i = 0; i < 40; i++)
                {
                    if (i == 10) watch.Start();
                    var was = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = was;
                    RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null;
                }
                watch.Stop(); rt.Release();
                Say($"info | render time {name}: {watch.Elapsed.TotalMilliseconds / 30.0:F1} ms per 1280x720 frame");
                Shot("view-" + name);
            }
        }
    }
}
#endif
