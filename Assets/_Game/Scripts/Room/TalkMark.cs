using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The "!" over a house character who has something new to say (D-0221, Mario 64's Toad): a gold "!" in the HUD's
    /// pixels with a dark outline (D-0609), floating over its head, bobbing, always turned to the camera. The character (HouseCharacter)
    /// makes it the first time it is wanted and switches it on and off; it goes once the character has been talked to for
    /// the current step. Its size, gap, bob and colour are on Resources/ObjectiveSet (shares of the character's height, so a
    /// character scaled up wears a bigger one). Made at run time, nothing in a scene; nothing allocates per frame.
    /// </summary>
    public sealed class TalkMark : MonoBehaviour
    {
        // o the dark outline, w the mark itself (tinted Step Mark Colour)
        private static readonly string[] Rows =
        {
            ".oooooo.",
            "oowwwwoo",
            "owwwwwwo",
            "owwwwwwo",
            "owwwwwwo",
            "owwwwwwo",
            "oowwwwoo",
            ".owwwwo.",
            ".owwwwo.",
            ".oowwoo.",
            "..oooo..",
            ".oooooo.",
            ".owwwwo.",
            ".owwwwo.",
            ".oooooo.",
        };
        private static Sprite _drawn;

        private SpriteRenderer _text;
        private Collider _body;
        private float _phase;
        private Color _colour = Color.clear;

        /// <summary>A mark over <paramref name="over"/>, standing on top of <paramref name="body"/> (its solid capsule).</summary>
        public static TalkMark Make(Transform over, Collider body)
        {
            var go = new GameObject("StepMark (D-0221)");
            go.transform.SetParent(over, false);
            var mark = go.AddComponent<TalkMark>();
            mark._body = body;
            mark.Build();
            return mark;
        }

        private void Build()
        {
            _text = gameObject.AddComponent<SpriteRenderer>();
            _text.sprite = Drawn;
            _text.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // a sign over a head casts nothing
            _text.receiveShadows = false;
            _phase = Random.value * Mathf.PI * 2f;   // each character bobs on its own beat
        }

        private void LateUpdate()
        {
            ObjectiveSet set = Objectives.Set;
            Transform over = transform.parent;
            if (over == null || _text == null) return;
            if (set.stepMarkColour != _colour) { _colour = set.stepMarkColour; _text.color = _colour; }

            // The character's height in the world: its capsule, or its scale when it has none.
            float tall = _body != null && _body.enabled ? _body.bounds.size.y : Mathf.Abs(over.lossyScale.y) * 1.8f;
            float headTop = _body != null && _body.enabled ? _body.bounds.max.y : over.position.y + tall;
            float height = tall * set.stepMarkSize;
            float parent = Mathf.Max(0.0001f, Mathf.Abs(over.lossyScale.y));
            float scale = height / (Drawn.bounds.size.y * parent);
            if (Mathf.Abs(transform.localScale.x - scale) > 0.0001f) transform.localScale = new Vector3(scale, scale, scale);

            float bob = Mathf.Sin(Time.time * set.stepMarkBobsPerSecond * Mathf.PI * 2f + _phase) * 0.5f + 0.5f;
            Vector3 at = over.position;
            at.y = headTop + tall * (set.stepMarkGap + set.stepMarkBob * bob) + height * 0.5f;
            Camera cam = GameView.Current;   // the view on the screen (D-0276)
            Quaternion facing = cam != null ? Quaternion.LookRotation(cam.transform.forward, cam.transform.up) : transform.rotation;
            transform.SetPositionAndRotation(at, facing);
        }

        private static Sprite Drawn
        {
            get
            {
                if (_drawn != null) return _drawn;
                int w = Rows[0].Length, h = Rows.Length; var px = new Color32[w * h]; Color32 ink = PixelKit.Ink;
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[(h - 1 - y) * w + x] = Rows[y][x] == 'w' ? new Color32(255, 255, 255, 255) : Rows[y][x] == 'o' ? ink : new Color32(ink.r, ink.g, ink.b, 0);
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Talk mark", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                tex.SetPixels32(px); tex.Apply(false, true);
                _drawn = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect); _drawn.hideFlags = HideFlags.DontSave;
                return _drawn;
            }
        }
    }
}
