using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A room's first look on arrival (D-0294, borrowed from Ocarina of Time's entrance shots): plays the RoomReveal on
    /// this object the first time this PC's player comes into the zone <see cref="zone"/> (ObjectiveSet > Zones, heard
    /// through Objectives.ZoneEntered). It waits until the moment is free: the player on the ground and not gliding or
    /// driving, and no title, opening, star, snatch camera, credits or other reveal under way; and it gives up on a
    /// wait longer than Give Up After (the next visit tries again). The reveal itself remembers it was seen per save
    /// slot (its Id). With Near set (his note 2026-12-29: it played while he was far off) it plays only once he is that close to
    /// what it shows, however long that takes, and not at all while he is somewhere else in the zone. Placed by Shift Jam > House > Land Zone Reveals (D-0294). Offline only.
    /// </summary>
    [RequireComponent(typeof(RoomReveal))]
    public sealed class ZoneReveal : MonoBehaviour
    {
        [SerializeField, Tooltip("The zone's id on ObjectiveSet > Zones (downstairs, garden...).")] private string zone = "";
        [SerializeField, Tooltip("Seconds it waits for a free moment before giving up until the next visit.")] private float giveUpAfter = 20f;

        [SerializeField, Tooltip("What it shows (world). Used with Near.")] private Vector3 place;
        [SerializeField, Min(0f), Tooltip("It plays only this near to Place. 0: anywhere in the zone.")] private float near;

        private RoomReveal _reveal;
        private float _waitingSince = -1f, _nextLook;

        private void Awake() => _reveal = GetComponent<RoomReveal>();
        private void OnEnable() => Objectives.ZoneEntered += OnZone;
        private void OnDisable() => Objectives.ZoneEntered -= OnZone;

        private void OnZone(int index)
        {
            ObjectiveSet set = Objectives.Set;
            if (set == null || set.zones == null || index < 0 || index >= set.zones.Length || set.zones[index] == null) return;
            if (set.zones[index].id == zone) { if (_waitingSince < 0f) _waitingSince = Time.time; }
            else if (near > 0f) _waitingSince = -1f;   // gone to another zone before he came near
        }

        private void Update()
        {
            if (_waitingSince < 0f) return;
            if (near <= 0f && Time.time - _waitingSince > giveUpAfter || NetSession.InParty) { _waitingSince = -1f; return; }
            if (Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + 0.25f;   // asked four times a second, not every frame (it looks the scene over)
            if (!Free()) return;
            _waitingSince = -1f;
            _reveal.Play();
        }

        private bool Free()
        {
            if (TitleMenu.IsOpen || PauseMenu.IsOpen || KeyHelp.IsOpen || StickerChart.IsOpen || Opening.Playing || StarGot.TakesScreen || GunSnatch.CameraBusy || CreditsRoll.Blocking || GameFlow.ShowingCard) return false;
            foreach (RoomReveal other in FindObjectsByType<RoomReveal>(FindObjectsSortMode.None)) if (other.Running) return false;
            GameObject player = GameObject.Find("Player");
            if (player == null || !player.TryGetComponent(out PlayerMotor motor) || !motor.isActiveAndEnabled) return false;
            if (near > 0f && (player.transform.position - place).sqrMagnitude > near * near) return false;
            return motor.Grounded && motor.Glide == null;
        }
    }
}
