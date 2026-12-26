using System;
using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>
    /// D-0303, his "break them up with Fraggo (or a Fraggo-like shatter if their meshes are skinned) and disappear when
    /// knocked out, like toys popping": a knocked-out monster or toy soldier squashes flat for a moment, then pops into
    /// pieces that fly out, bounce and shrink away, with a puff, a pop and a blink of hit-stop. Its owner (DarkMonster,
    /// ToySoldier, MischiefSoldier) starts it on its knock-out, hears when it has popped (and decides there whether it stays
    /// gone or builds itself back), and asks it to show the body again (a reset, a New Game, building back).
    /// WHY a cut of our own and not Fraggo's: Fraggo cuts a mesh in the editor (Breakable's cuts, D-0101), and the monsters
    /// and the funny soldiers are skinned: the pose they fall in is only known at the knock-out. So the body's pose is baked
    /// as it stands (SkinnedMeshRenderer.BakeMesh; a plain mesh as it is) and its triangles are shared out between a few
    /// seed points spread over it (each triangle goes to its nearest seed): the pieces are patches of its own surface, in
    /// its own materials. A part whose mesh cannot be read in a built game (Read/Write off) breaks into small blocks in
    /// its own material instead. A one-off cost at a knock-out, never every frame.
    /// The pieces are on Ignore Raycast (no shot, sight line or camera stops on them) and never touch this PC's player.
    /// Added to the owner the first time it pops (nothing to place). Numbers on Resources/ToyPop (ToyPopSettings).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ToyBreak : MonoBehaviour
    {
        private enum Phase { Whole, Waiting, Squashing, Popped, Growing }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static int _stoppedAt = -1;

        private ToyPopSettings _s;
        private Phase _phase = Phase.Whole;
        private float _at, _height = 1f;
        private Vector3 _knock;
        private Func<bool> _wait;
        private Action _popped;
        private Vector3 _rest = Vector3.one;
        private bool _restKnown;
        private readonly List<Renderer> _hidden = new List<Renderer>();

        /// <summary>True from the knock-out until it has popped (waiting for a flight to end, or squashing).</summary>
        public bool Breaking => _phase == Phase.Waiting || _phase == Phase.Squashing;
        /// <summary>True while its body is hidden (popped, or put away as gone by a save).</summary>
        public bool Popped => _phase == Phase.Popped;

        /// <summary>The ToyBreak on <paramref name="owner"/>'s object (added the first time).</summary>
        public static ToyBreak Of(Component owner)
        {
            if (owner == null) return null;
            return owner.TryGetComponent(out ToyBreak b) ? b : owner.gameObject.AddComponent<ToyBreak>();
        }

        private void Awake() => _s = ToyPopSettings.Load();

        /// <summary>
        /// The knock-out: it waits while <paramref name="wait"/> says so (a launched monster still flying), squashes for
        /// Squash Seconds, then pops and calls <paramref name="popped"/>. <paramref name="height"/>: how tall the body
        /// stands, world units (the pieces, the puff and the burst are sized by it).
        /// </summary>
        public void Begin(in DamageInfo hit, float height, Func<bool> wait, Action popped)
        {
            if (_s == null) _s = ToyPopSettings.Load();
            if (_phase == Phase.Squashing || _phase == Phase.Growing) PutScaleBack();
            ShowBody();
            _knock = hit.Knock;
            _height = Mathf.Max(0.01f, height);
            _wait = wait;
            // D-0346: a blast's knock-out flies floppy first and pops where it settles. Only a toy with no flight of its own
            // (the soldiers): a monster's own launch (its wait) already throws it, and two throws would fight.
            // D-0608: and by any hit hard enough (a sniper's dart, a pillow, a charged bat), away from where it came.
            bool hard = _s.ragdollHardKnock > 0f && hit.Knock.magnitude >= _s.ragdollHardKnock * Mathf.Max(0.01f, transform.lossyScale.y);
            if (_s.blastRagdoll && (Grenade.Blasting || hard) && wait == null)
            {
                ToyRagdoll rag = ToyRagdoll.Of(this);
                Vector3 from = Grenade.Blasting ? Grenade.BlastAt : transform.position - Vector3.ProjectOnPlane(hit.Knock, Vector3.up).normalized * _height;
                float push = Grenade.Blasting ? Grenade.BlastPush : Mathf.Min(hit.Knock.magnitude, 1.5f * _s.ragdollHardKnock * Mathf.Max(0.01f, transform.lossyScale.y));
                if (rag.Go(from, push * _s.ragdollFling, _s)) _wait = () => rag.Flying;
            }
            _popped = popped;
            _phase = Phase.Waiting;
            _at = Time.time;
            enabled = true;
        }

        /// <summary>Hidden at once with no pieces or sound (a save that says it is gone for good).</summary>
        public void HideNow()
        {
            if (TryGetComponent(out ToyRagdoll rag)) rag.Undo();   // D-0346
            if (_phase == Phase.Squashing || _phase == Phase.Growing) PutScaleBack();
            HideBody();
            _phase = Phase.Popped;
            _wait = null; _popped = null;
            enabled = false;
        }

        /// <summary>The body shown again (a reset, a New Game, building back). <paramref name="grow"/>: it grows back from
        /// small (building back in play), with a puff and a pop unless <paramref name="puff"/> is false (an owner with a
        /// get-up puff of its own); else it is simply there, at its own size.</summary>
        public void Restore(bool grow, bool puff = true)
        {
            if (TryGetComponent(out ToyRagdoll rag)) rag.Undo();   // D-0346: its own bones back before it shows
            bool wasHidden = _phase == Phase.Popped;
            if (_phase == Phase.Squashing || _phase == Phase.Growing) PutScaleBack();
            ShowBody();
            _wait = null; _popped = null;
            if (grow && wasHidden && _s != null && isActiveAndEnabled)
            {
                Remember();
                _phase = Phase.Growing;
                _at = Time.time;
                transform.localScale = _rest * _s.growFrom;
                if (puff)
                {
                    Vector3 middle = transform.position + Vector3.up * (_height * 0.5f);
                    Puff(middle);
                    Sound(middle);
                }
                enabled = true;
                return;
            }
            _phase = Phase.Whole;
            enabled = false;
        }

        private void Update()
        {
            switch (_phase)
            {
                case Phase.Waiting:
                    if (_wait != null && _wait()) return;   // still flying: it pops where it lands
                    Remember();
                    _phase = Phase.Squashing;
                    _at = Time.time;
                    if (_s.squashSeconds <= 0f) Pop();
                    return;
                case Phase.Squashing:
                {
                    float k = Mathf.Clamp01((Time.time - _at) / Mathf.Max(0.001f, _s.squashSeconds));
                    float a = _s.squashAmount * k * k;   // flatter and flatter, faster at the end: the pressure before the pop
                    transform.localScale = Vector3.Scale(_rest, new Vector3(1f + a, Mathf.Max(0.05f, 1f - a), 1f + a));
                    if (k >= 1f) Pop();
                    return;
                }
                case Phase.Growing:
                {
                    float k = Mathf.Clamp01((Time.time - _at) / Mathf.Max(0.02f, _s.growSeconds));
                    float g = Mathf.LerpUnclamped(_s.growFrom, 1f, Spring(k));
                    transform.localScale = _rest * Mathf.Max(0.01f, g);
                    if (k >= 1f) { PutScaleBack(); _phase = Phase.Whole; enabled = false; }
                    return;
                }
                default:
                    enabled = false;
                    return;
            }
        }

        /// <summary>The pop: pieces of the body as it stands now (squashed), the body hidden and its own size back, the
        /// puff, the sound, a blink of hit-stop; then the owner is told.</summary>
        private void Pop()
        {
            Vector3 middle = transform.position + Vector3.up * (_height * 0.5f * (1f - _s.squashAmount));
            Color colour = BodyColour();
            ToyPop.Shatter(transform, middle, _knock, _height, _s);
            HideBody();
            PutScaleBack();
            _phase = Phase.Popped;
            enabled = false;
            Puff(middle, colour);
            Sound(middle);
            if (_s.hitStop > 0f && MayStop()) MMFreezeFrameEvent.Trigger(_s.hitStop);
            Action told = _popped;
            _popped = null; _wait = null;
            told?.Invoke();
            // D-0346: the body is hidden now, so the ragdoll comes off unseen: the toy is left exactly as a pop without one
            // leaves it, and its owner's get-up sets its own collider as before
            if (TryGetComponent(out ToyRagdoll rag)) rag.Undo();
        }

        private void Puff(Vector3 at) => Puff(at, BodyColour());

        private void Puff(Vector3 at, Color colour)
        {
            if (_s.puffBits <= 0) return;
            PaintSplats keeper = PaintSplats.InScene();
            if (keeper != null) keeper.Puff(at, Vector3.up, colour, _s.puffBits, _s.puffSpeed * _height, _s.puffSize * _height, 3f * _height, _s.puffSeconds);
        }

        /// <summary>One of the pop takes where it popped, its pitch picked within Pop Pitch Spread of 1 (a 3D one-shot
        /// that removes itself, as a breakable prop's).</summary>
        private void Sound(Vector3 at)
        {
            AudioClip[] clips = _s.popSounds;
            if (clips == null || clips.Length == 0 || _s.popVolume <= 0f) return;
            AudioClip clip = clips[UnityEngine.Random.Range(0, clips.Length)];
            if (clip == null) return;
            var go = new GameObject("Toy Pop Sound");
            go.transform.position = at;
            var a = go.AddComponent<AudioSource>();
            a.clip = clip;
            a.volume = _s.popVolume;
            a.pitch = 1f + UnityEngine.Random.Range(-_s.popPitchSpread, _s.popPitchSpread);
            a.spatialBlend = 1f;
            a.dopplerLevel = 0f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = Mathf.Max(0.1f, _s.popReach * 0.1f);
            a.maxDistance = Mathf.Max(a.minDistance + 1f, _s.popReach);
            a.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, a.pitch) + 0.1f);
        }

        /// <summary>May the whole game freeze now? Never online or in a party (time is everyone's there), never over a menu
        /// or the console, only while time runs at 1, and once a frame (MonsterJuice's rule for its hit-stops).</summary>
        internal static bool MayStop()
        {
            if (NetSession.Online || NetSession.InParty) return false;
            if (!Mathf.Approximately(Time.timeScale, 1f)) return false;
            if (PauseMenu.IsOpen || TitleMenu.IsOpen || DebugConsole.IsOpen || KeyHelp.IsOpen) return false;
            if (_stoppedAt == Time.frameCount) return false;
            _stoppedAt = Time.frameCount;
            return true;
        }

        /// <summary>The colour of its first drawn material (its base colour), or the settings' puff colour.</summary>
        private Color BodyColour()
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (!ToyPop.Drawn(r)) continue;
                Material m = r.sharedMaterial;
                if (m == null) continue;
                if (m.HasProperty(BaseColorId)) return m.GetColor(BaseColorId);
                if (m.HasProperty(ColorId)) return m.GetColor(ColorId);
            }
            return _s != null ? _s.puffColour : Color.white;
        }

        private void Remember()
        {
            if (_restKnown) return;
            _rest = transform.localScale;
            _restKnown = true;
        }

        private void PutScaleBack()
        {
            if (_restKnown) transform.localScale = _rest;
        }

        /// <summary>Its drawn parts off, remembering which were on (showing turns back on those only).</summary>
        private void HideBody()
        {
            if (_hidden.Count > 0) return;   // already hidden: the first record stands
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (!ToyPop.Drawn(r)) continue;
                r.enabled = false;
                _hidden.Add(r);
            }
        }

        private void ShowBody()
        {
            for (int i = 0; i < _hidden.Count; i++) if (_hidden[i] != null) _hidden[i].enabled = true;
            _hidden.Clear();
        }

        private void OnDisable()
        {
            // Switched off mid-squash or mid-grow: its own size back (a pop it was waiting for does not happen).
            if (_phase == Phase.Squashing || _phase == Phase.Growing || _phase == Phase.Waiting)
            {
                PutScaleBack();
                if (_phase == Phase.Growing) _phase = Phase.Whole;
            }
        }

        /// <summary>0 at the start, 1 at the end, overshooting and ringing a little (the Squash spring).</summary>
        private static float Spring(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t - 0.075f) * (2f * Mathf.PI) / 0.3f) + 1f;
        }
    }

    /// <summary>D-0303: the cut itself (see ToyBreak): a body's drawn parts into pieces that fly, bounce and shrink away.</summary>
    public static class ToyPop
    {
        private const int IgnoreRaycast = 2;
        private static readonly LinkedList<ToyPopPiece> Pieces = new LinkedList<ToyPopPiece>();
        private static PhysicsMaterial _bouncy;
        private static Mesh _block;
        private static Transform _player;
        private static float _findAgain;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetStatics() { Pieces.Clear(); _bouncy = null; _block = null; _player = null; _findAgain = 0f; }

        /// <summary>A part that is drawn as a body (a plain or skinned mesh, switched on); never effects, trails or lines.</summary>
        public static bool Drawn(Renderer r) =>
            r != null && r.enabled && !r.forceRenderingOff && (r is SkinnedMeshRenderer || r is MeshRenderer) && r.gameObject.activeInHierarchy;

        /// <summary>Breaks every drawn part under <paramref name="root"/> into pieces flying out from <paramref name="middle"/>
        /// (carrying some of <paramref name="knock"/>), sized for a body <paramref name="height"/> tall. Hides nothing (the
        /// caller does).</summary>
        public static void Shatter(Transform root, Vector3 middle, Vector3 knock, float height, ToyPopSettings s)
        {
            if (root == null || s == null) return;
            var parts = new List<Renderer>();
            int triangles = 0;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                if (!Drawn(r)) continue;
                parts.Add(r);
                triangles += Mathf.Max(1, TriangleGuess(r));
            }
            if (parts.Count == 0) return;
            int budget = Mathf.Max(2, s.pieces);
            foreach (Renderer r in parts)
            {
                int share = Mathf.Max(1, Mathf.RoundToInt(budget * (float)Mathf.Max(1, TriangleGuess(r)) / Mathf.Max(1, triangles)));
                try
                {
                    if (!Cut(r, share, middle, knock, height, s)) Blocks(r, share, root, middle, knock, height, s);
                }
                catch (Exception e)
                {
                    // A part that cannot be read or baked must never stop the knock-out: it breaks into blocks instead.
                    Debug.LogWarning("TOY POP: " + r.name + " could not be cut (" + e.Message + "); it breaks into blocks.");
                    Blocks(r, share, root, middle, knock, height, s);
                }
            }
            int most = Mathf.Max(8, s.mostPieces);
            while (Pieces.Count > most) { ToyPopPiece old = Pieces.First.Value; Pieces.RemoveFirst(); if (old != null) old.Fade(); }
        }

        private static int TriangleGuess(Renderer r)
        {
            Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.TryGetComponent(out MeshFilter mf) ? mf.sharedMesh : null;
            if (m == null) return 0;
            long n = 0;
            for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3;
            return (int)Mathf.Min(n, int.MaxValue);
        }

        /// <summary>The part's own surface cut into about <paramref name="count"/> patches. False when its mesh cannot be
        /// read (the caller breaks it into blocks).</summary>
        private static bool Cut(Renderer r, int count, Vector3 middle, Vector3 knock, float height, ToyPopSettings s)
        {
            Mesh source;
            Matrix4x4 toWorld;
            bool baked = false;
            if (r is SkinnedMeshRenderer sk)
            {
                if (sk.sharedMesh == null || !sk.sharedMesh.isReadable) return false;
                source = new Mesh { name = "~ToyPopBake" };
                sk.BakeMesh(source, true);   // the pose as it stands, its scale in the points
                baked = true;
                Transform t = sk.transform;
                toWorld = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
            }
            else
            {
                if (!r.TryGetComponent(out MeshFilter mf) || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return false;
                source = mf.sharedMesh;
                toWorld = r.transform.localToWorldMatrix;
            }
            try
            {
                return CutMesh(source, toWorld, r.sharedMaterials, r.gameObject.layer, count, middle, knock, height, s, r.shadowCastingMode);
            }
            finally
            {
                if (baked) Object.Destroy(source);
            }
        }

        private static bool CutMesh(Mesh m, Matrix4x4 toWorld, Material[] mats, int layer, int count, Vector3 middle, Vector3 knock, float height, ToyPopSettings s, ShadowCastingMode shadows)
        {
            Vector3[] v = m.vertices;
            if (v == null || v.Length == 0) return false;
            Vector3[] n = m.normals;
            Vector2[] uv = m.uv;
            Color[] col = m.colors;
            bool hasN = n != null && n.Length == v.Length, hasUv = uv != null && uv.Length == v.Length, hasCol = col != null && col.Length == v.Length;

            var world = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) world[i] = toWorld.MultiplyPoint3x4(v[i]);
            Vector3[] worldN = null;
            if (hasN)
            {
                worldN = new Vector3[n.Length];
                for (int i = 0; i < n.Length; i++) worldN[i] = toWorld.MultiplyVector(n[i]).normalized;
            }

            int subs = m.subMeshCount;
            var tris = new int[subs][];
            int total = 0;
            for (int sub = 0; sub < subs; sub++)
            {
                if (m.GetTopology(sub) != MeshTopology.Triangles) { tris[sub] = Array.Empty<int>(); continue; }
                tris[sub] = m.GetTriangles(sub);
                total += tris[sub].Length / 3;
            }
            if (total == 0) return false;

            // Each triangle's middle, and its place in a flat list (sub-mesh, first index).
            var centre = new Vector3[total];
            var subOf = new int[total];
            var firstOf = new int[total];
            int k = 0;
            for (int sub = 0; sub < subs; sub++)
                for (int i = 0; i + 2 < tris[sub].Length; i += 3)
                {
                    centre[k] = (world[tris[sub][i]] + world[tris[sub][i + 1]] + world[tris[sub][i + 2]]) / 3f;
                    subOf[k] = sub; firstOf[k] = i; k++;
                }

            // Seeds spread over the body: the first at random, each next the triangle furthest from every seed so far.
            count = Mathf.Clamp(count, 1, Mathf.Min(24, total));
            var seeds = new Vector3[count];
            var nearest = new float[total];
            seeds[0] = centre[UnityEngine.Random.Range(0, total)];
            for (int t = 0; t < total; t++) nearest[t] = (centre[t] - seeds[0]).sqrMagnitude;
            for (int c = 1; c < count; c++)
            {
                int far = 0;
                for (int t = 1; t < total; t++) if (nearest[t] > nearest[far]) far = t;
                seeds[c] = centre[far];
                for (int t = 0; t < total; t++) nearest[t] = Mathf.Min(nearest[t], (centre[t] - seeds[c]).sqrMagnitude);
            }

            // Each triangle to its nearest seed.
            var owner = new int[total];
            var sizes = new int[count];
            for (int t = 0; t < total; t++)
            {
                int best = 0; float bestD = float.MaxValue;
                for (int c = 0; c < count; c++)
                {
                    float d = (centre[t] - seeds[c]).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = c; }
                }
                owner[t] = best; sizes[best]++;
            }

            // One mesh a piece, its points around its own middle (each triangle its own three points: the cut edges stay sharp).
            for (int c = 0; c < count; c++)
            {
                if (sizes[c] == 0) continue;
                Vector3 mid = Vector3.zero;
                for (int t = 0; t < total; t++) if (owner[t] == c) mid += centre[t];
                mid /= sizes[c];

                int points = sizes[c] * 3;
                var pv = new Vector3[points];
                var pn = hasN ? new Vector3[points] : null;
                var puv = hasUv ? new Vector2[points] : null;
                var pcol = hasCol ? new Color[points] : null;
                var perSub = new List<int>[subs];
                for (int sub = 0; sub < subs; sub++) perSub[sub] = new List<int>();
                int p = 0;
                for (int t = 0; t < total; t++)
                {
                    if (owner[t] != c) continue;
                    int[] src = tris[subOf[t]];
                    for (int j = 0; j < 3; j++)
                    {
                        int vi = src[firstOf[t] + j];
                        pv[p] = world[vi] - mid;
                        if (hasN) pn[p] = worldN[vi];
                        if (hasUv) puv[p] = uv[vi];
                        if (hasCol) pcol[p] = col[vi];
                        perSub[subOf[t]].Add(p);
                        p++;
                    }
                }
                var mesh = new Mesh { name = "Toy Pop Piece" };
                if (points > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.vertices = pv;
                if (hasN) mesh.normals = pn;
                if (hasUv) mesh.uv = puv;
                if (hasCol) mesh.colors = pcol;
                mesh.subMeshCount = subs;
                for (int sub = 0; sub < subs; sub++) mesh.SetTriangles(perSub[sub], sub, false);
                mesh.RecalculateBounds();
                if (!hasN) mesh.RecalculateNormals();
                Spawn(mesh, true, mid, Quaternion.identity, mats, layer, middle, knock, height, s, shadows);
            }
            return true;
        }

        /// <summary>A part that cannot be cut: small blocks in its own material, spread over the body's box.</summary>
        private static void Blocks(Renderer r, int count, Transform root, Vector3 middle, Vector3 knock, float height, ToyPopSettings s)
        {
            if (_block == null) _block = BlockMesh();
            Material[] mats = { r.sharedMaterial };
            float size = Mathf.Max(0.05f, height * 0.18f);
            Vector3 foot = root.position;
            for (int i = 0; i < Mathf.Clamp(count, 1, 12); i++)
            {
                Vector3 at = foot + new Vector3(UnityEngine.Random.Range(-0.3f, 0.3f) * height, UnityEngine.Random.Range(0.15f, 0.85f) * height, UnityEngine.Random.Range(-0.3f, 0.3f) * height);
                Quaternion turn = UnityEngine.Random.rotation;
                GameObject go = Spawn(_block, false, at, turn, mats, r.gameObject.layer, middle, knock, height, s, r.shadowCastingMode);
                go.transform.localScale = Vector3.one * size;
            }
        }

        /// <summary>One piece in the world: drawn, solid (a box round it), bouncing, flying out from the middle.</summary>
        private static GameObject Spawn(Mesh mesh, bool ownsMesh, Vector3 at, Quaternion turn, Material[] mats, int layer, Vector3 middle, Vector3 knock, float height, ToyPopSettings s, ShadowCastingMode shadows)
        {
            var go = new GameObject("Toy Pop Piece");
            go.layer = IgnoreRaycast;
            go.transform.SetPositionAndRotation(at, turn);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = go.AddComponent<MeshRenderer>();
            look.sharedMaterials = mats;
            look.shadowCastingMode = shadows;
            var box = go.AddComponent<BoxCollider>();
            Bounds b = mesh.bounds;
            float least = ownsMesh ? Mathf.Max(0.01f, s.leastPieceSize * height) : 0f;   // a block is its own box (scaled after)
            box.center = b.center;
            box.size = new Vector3(Mathf.Max(b.size.x, least), Mathf.Max(b.size.y, least), Mathf.Max(b.size.z, least));
            box.sharedMaterial = Bouncy(s);
            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.05f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            Vector3 away = at - middle;
            away = away.sqrMagnitude > 1e-6f ? away.normalized : UnityEngine.Random.onUnitSphere;
            float speed = UnityEngine.Random.Range(Mathf.Min(s.burst.x, s.burst.y), Mathf.Max(s.burst.x, s.burst.y)) * height;
            body.linearVelocity = (away + Vector3.up * s.upward).normalized * speed + knock * s.carryKnock;
            body.angularVelocity = UnityEngine.Random.insideUnitSphere * s.spin;
            Transform player = Player();
            if (player != null)
                foreach (Collider c in player.GetComponentsInChildren<Collider>()) if (c != null && c.enabled) Physics.IgnoreCollision(box, c);
            var piece = go.AddComponent<ToyPopPiece>();
            piece.Begin(s, Pieces.AddLast(piece), ownsMesh ? mesh : null);
            return go;
        }

        private static PhysicsMaterial Bouncy(ToyPopSettings s)
        {
            if (_bouncy == null)
                _bouncy = new PhysicsMaterial("Toy Pop Bounce") { bounceCombine = PhysicsMaterialCombine.Maximum, frictionCombine = PhysicsMaterialCombine.Average, dynamicFriction = 0.4f, staticFriction = 0.5f };
            _bouncy.bounciness = s.bounce;
            return _bouncy;
        }

        /// <summary>This PC's player (the one named Player), looked for at most once a second.</summary>
        private static Transform Player()
        {
            if (_player != null) return _player;
            if (Time.unscaledTime < _findAgain) return null;
            _findAgain = Time.unscaledTime + 1f;
            GameObject p = GameObject.Find("Player");
            _player = p != null ? p.transform : null;
            return _player;
        }

        /// <summary>A unit block (made once, shared by every block piece).</summary>
        private static Mesh BlockMesh()
        {
            var m = new Mesh { name = "Toy Pop Block" };
            Vector3[] c =
            {
                new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f),
                new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f)
            };
            int[][] faces = { new[] { 0, 3, 2, 1 }, new[] { 4, 5, 6, 7 }, new[] { 0, 1, 5, 4 }, new[] { 3, 7, 6, 2 }, new[] { 0, 4, 7, 3 }, new[] { 1, 2, 6, 5 } };
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (int[] f in faces)
            {
                int start = v.Count;
                for (int i = 0; i < 4; i++) v.Add(c[f[i]]);
                t.Add(start); t.Add(start + 1); t.Add(start + 2);
                t.Add(start); t.Add(start + 2); t.Add(start + 3);
            }
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        internal static void Forget(LinkedListNode<ToyPopPiece> node) { if (node != null && node.List == Pieces) Pieces.Remove(node); }
    }

    /// <summary>D-0303: one popped piece: it bounces about for Piece Life seconds, shrinks away and is gone (its mesh too).</summary>
    public sealed class ToyPopPiece : MonoBehaviour
    {
        private ToyPopSettings _s;
        private LinkedListNode<ToyPopPiece> _node;
        private Mesh _mesh;
        private Vector3 _size;
        private float _born, _fadeAt = -1f;

        internal void Begin(ToyPopSettings s, LinkedListNode<ToyPopPiece> node, Mesh owned)
        {
            _s = s; _node = node; _mesh = owned;
            _born = Time.time;
        }

        /// <summary>Shrink away now (too many pieces about).</summary>
        internal void Fade() { if (_fadeAt < 0f) { _fadeAt = Time.time; _size = transform.localScale; } }

        private void Update()
        {
            if (_fadeAt < 0f)
            {
                if (Time.time - _born >= _s.pieceLife) Fade();
                return;
            }
            float k = (Time.time - _fadeAt) / Mathf.Max(0.02f, _s.fadeSeconds);
            if (k >= 1f) { Destroy(gameObject); return; }
            transform.localScale = _size * (1f - k * k);
        }

        private void OnDestroy()
        {
            ToyPop.Forget(_node);
            _node = null;
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
