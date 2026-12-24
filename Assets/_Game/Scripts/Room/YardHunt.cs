using UnityEngine;

namespace ShiftJam
{
    /// <summary>The gem hunt (D-0551): each gem walked into is kept in the save; with all of them the chest's star appears.</summary>
    public sealed class YardHunt : MonoBehaviour
    {
        [SerializeField] private Transform[] gems = new Transform[0];
        [SerializeField] private GameObject prize;
        [SerializeField] private Light glow;

        private static string Key(Transform gem) => "yard:gem:" + gem.name;
        private static bool Found(Transform gem) => SaveGame.Seen(SaveGame.Slot, Key(gem));

        private void Awake() { foreach (Transform gem in gems) gem.gameObject.AddComponent<YardGem>().Owner = this; }
        private void OnEnable() { SaveGame.Changed += Refresh; Refresh(); }
        private void OnDisable() { SaveGame.Changed -= Refresh; }

        private void Refresh()
        {
            int found = 0;
            foreach (Transform gem in gems)
            {
                bool has = Found(gem);
                if (has) found++;
                if (gem.gameObject.activeSelf == has) gem.gameObject.SetActive(!has);
            }
            if (prize != null) prize.SetActive(found == gems.Length);
            if (glow != null) glow.intensity = 4f * found / Mathf.Max(1, gems.Length);
        }

        private void Update() { foreach (Transform gem in gems) if (gem.gameObject.activeSelf) gem.Rotate(Vector3.up, 70f * Time.deltaTime, Space.World); }

        public void Touched(Transform gem, Collider by)
        {
            if (Found(gem) || PlayerTouch.Find(by, out _) == null) return;
            SaveGame.MarkSeen(SaveGame.Slot, Key(gem));
            int found = 0;
            foreach (Transform g in gems) if (Found(g)) found++;
            Toasts.Say(found == gems.Length ? "The chest is open!" : $"Gem {found} of {gems.Length}", SayStyle.Default);
            Refresh();
        }
    }
}
