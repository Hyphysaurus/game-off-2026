using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The Device Lab: the scene where new moves and devices are tried before the game gets them. It puts the moves on trial on the lab's player when it
    /// starts, and lends the tools there are. Nothing here touches the player's prefab or any other scene. Made by Shift Jam / Device Lab / Build.
    /// </summary>
    public sealed class DeviceLab : MonoBehaviour
    {
        public const string SceneName = "DeviceLab";
        [SerializeField] private PlayerMotor player;
        [SerializeField, Tooltip("On trial.")] private bool wallRun = true, railGrind = true, bigJumps = true, climbing = true, bars = true, jetpack = true, trellis = true, pound = true, spin = true, ball = true;
        [SerializeField, Tooltip("Lent for the visit: the hook, the plane, the spring shoes. Off, a course has to be done with the move it is for.")] private bool lendTools;

        internal void Fit(PlayerMotor who) => player = who;

        /// <summary>The moves on trial, on this player. One it has already stays as it is.</summary>
        internal static void Give(GameObject p, bool wallRun = true, bool railGrind = true, bool bigJumps = true, bool climbing = true, bool bars = true, bool jetpack = true, bool trellis = true, bool pound = true, bool spin = true, bool ball = true)
        {
            if (wallRun && !p.TryGetComponent(out WallRunner _)) p.AddComponent<WallRunner>();
            if (railGrind && !p.TryGetComponent(out RailGrinder _)) p.AddComponent<RailGrinder>();
            if (bigJumps && !p.TryGetComponent(out Acrobat _)) p.AddComponent<Acrobat>();
            if (climbing && !p.TryGetComponent(out ClimbWall _)) p.AddComponent<ClimbWall>();
            if (bars && !p.TryGetComponent(out BarSwinger _)) p.AddComponent<BarSwinger>();
            if (jetpack && !p.TryGetComponent(out Jetpack _)) p.AddComponent<Jetpack>();   // not on yet: it hangs on its stand
            if (trellis && !p.TryGetComponent(out TrellisClimber _)) p.AddComponent<TrellisClimber>();
            if (pound && !p.TryGetComponent(out GroundPound _)) p.AddComponent<GroundPound>();
            if (spin && !p.TryGetComponent(out AirSpin _)) p.AddComponent<AirSpin>();
            if (ball && !p.TryGetComponent(out BallRoll _)) p.AddComponent<BallRoll>();
        }

        private void Start()
        {
            if (player == null) { Debug.LogWarning("DeviceLab: no player set.", this); return; }
            GameObject p = player.gameObject;
            Give(p, wallRun, railGrind, bigJumps, climbing, bars, jetpack, trellis, pound, spin, ball);
            if (p.TryGetComponent(out Glider plane)) plane.SetOwned(lendTools); if (p.TryGetComponent(out Grapple hook)) hook.SetOwned(lendTools); if (p.TryGetComponent(out SpringShoes shoes)) shoes.SetOwned(lendTools); if (p.TryGetComponent(out Skates skates)) skates.SetOwned(true);   // a course on rails is done with them
             if (p.TryGetComponent(out Jetpack pack)) pack.SetOwned(false);   // here it is on its stand and in its chest, whatever the save holds
        }
    }
}
