using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A coin out of a broken toy (D-0317: the kid's stomp, a dart or a grenade breaks a toy, and the first time on a save
    /// slot it gives coins). It bursts out of the toy, bounces where it lands for a moment (Bonus Hang Seconds), then
    /// flies to this PC's player and pops as a coin of the trails does (CoinWallet keeps it: "bonus:&lt;toy&gt;:&lt;n&gt;").
    /// A toy that builds itself back and is broken again gives nothing more. Offline only; numbers on CollectibleSettings
    /// > Coins from broken toys.
    /// </summary>
    public sealed class BonusCoin : MonoBehaviour
    {
        private const float Gravity = 30f;      // toy units a second each second, times the coin's size
        private const float FlySeconds = 0.35f;

        private string _id;
        private float _size, _hangUntil, _flyT;
        private Vector3 _velocity, _flyFrom;
        private bool _flying;
        private Transform _player;

        /// <summary>The toy broke: its coins, unless this slot has had them.</summary>
        public static void FromBreak(Component toy)
        {
            if (toy == null || !Application.isPlaying || NetSession.InParty) return;
            CollectibleSettings s = CollectibleSettings.Load();
            if (!s.breakCoins || s.coinsPerBreak <= 0) return;
            string baseId = toy.gameObject.scene.name + "/" + PathOf(toy.transform);
            Bounds box = new Bounds(toy.transform.position, Vector3.one);
            bool any = false;
            foreach (Renderer r in toy.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
            float size = Mathf.Clamp(Mathf.Max(box.size.x, Mathf.Max(box.size.y, box.size.z)) * s.bonusShare, s.bonusMinSize, s.bonusMaxSize);
            for (int i = 0; i < s.coinsPerBreak; i++)
            {
                string id = baseId + ":" + i;
                if (CoinWallet.HasBonus(id)) continue;
                var go = new GameObject("BonusCoin " + i);
                go.layer = LayerMask.NameToLayer("Ignore Raycast");
                go.transform.position = box.center;
                var pivot = new GameObject("Pivot").transform;
                pivot.SetParent(go.transform, false);
                Collectible.BuildLoose(pivot, size, go.layer);
                var coin = go.AddComponent<BonusCoin>();
                coin._id = id;
                coin._size = size;
                Vector2 flat = Random.insideUnitCircle.normalized * Random.Range(1.5f, 3f);
                coin._velocity = new Vector3(flat.x, Random.Range(4f, 6f), flat.y) * size;
                coin._hangUntil = Time.time + s.bonusHangSeconds + i * 0.08f;
            }
        }

        private void Update()
        {
            transform.Rotate(0f, 540f * Time.deltaTime, 0f, Space.World);
            if (!_flying)
            {
                _velocity.y -= Gravity * _size * Time.deltaTime;
                Vector3 next = transform.position + _velocity * Time.deltaTime;
                if (_velocity.y < 0f && Physics.Raycast(transform.position + Vector3.up * _size * 0.5f, Vector3.down, out RaycastHit hit,
                        _size * 0.5f - _velocity.y * Time.deltaTime + 0.01f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    next.y = hit.point.y + _size * 0.5f;
                    _velocity = new Vector3(_velocity.x * 0.5f, -_velocity.y * 0.45f, _velocity.z * 0.5f);   // a bounce
                }
                transform.position = next;
                if (Time.time >= _hangUntil && FindPlayer()) { _flying = true; _flyT = 0f; _flyFrom = transform.position; }
                return;
            }
            if (_player == null) { _flying = false; return; }
            _flyT += Time.deltaTime / FlySeconds;
            float k = Mathf.Clamp01(_flyT);
            Vector3 target = _player.position + Vector3.up * 0.9f * PlayerScale();
            transform.position = Vector3.LerpUnclamped(_flyFrom, target, k * k);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, k);
            if (k < 1f) return;
            CoinWallet.AddBonus(_id);
            Collectible.PopLoose(transform.position, _size);
            Destroy(gameObject);
        }

        /// <summary>This PC's player (its shift charge has a HUD).</summary>
        private bool FindPlayer()
        {
            if (_player != null) return true;
            foreach (ShiftCharge c in FindObjectsByType<ShiftCharge>(FindObjectsSortMode.None))
                if (c.HasHud) { _player = c.transform; return true; }
            return false;
        }

        private float PlayerScale()
        {
            Shifter s = _player != null ? _player.GetComponent<Shifter>() : null;
            return s != null ? s.Scale : 1f;
        }

        private static string PathOf(Transform t)
        {
            string p = t.name;
            for (Transform up = t.parent; up != null; up = up.parent) p = up.name + "/" + p;
            return p;
        }
    }
}
