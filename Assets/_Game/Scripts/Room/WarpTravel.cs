using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Travel between raised warp points (D-0393). The house map asks which flags are raised, whether the player may leave
    /// from where they stand, and sends them: a short black cut, the player put down at the flag, and that flag made the
    /// place a fall returns to and Continue starts from. Solo, on foot, on the ground.
    /// </summary>
    public static class WarpTravel
    {
        private const string PlayerName = "Player";
        private const float CutOut = 0.2f, CutIn = 0.35f;

        /// <summary>Fills <paramref name="into"/> with this slot's raised flags, in their Order, then by name.</summary>
        public static void Raised(List<WarpPoint> into)
        {
            into.Clear();
            foreach (WarpPoint point in WarpPoint.All)
                if (point.Raised) into.Add(point);
            into.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.Title, b.Title));
        }

        /// <summary>False, with a few words to show, when the player cannot travel from where they are now.</summary>
        public static bool CanLeave(out string why)
        {
            why = null;
            if (!HouseAtlasDiscovery.SoloSession) { why = "No travel in a party"; return false; }
            if (!Find(out PlayerMotor motor, out Shifter shifter, out Respawn respawn)) { why = "No travel right now"; return false; }
            if (GameMode.Current != GameMode.Mode.Play) { why = "Leave first person to travel"; return false; }
            if (FlatZone.Current != null) { why = "Leave the flat zone to travel"; return false; }
            if (Driving.Vehicle != null || !motor.isActiveAndEnabled) { why = "Get out first to travel"; return false; }
            if (motor.Glide != null || !motor.Grounded) { why = "Land first to travel"; return false; }
            if (shifter.Shifting || respawn.Busy) { why = "No travel right now"; return false; }
            return true;
        }

        /// <summary>Sends the player to <paramref name="to"/>. Call with the game running (after the map has closed).</summary>
        public static bool Go(WarpPoint to)
        {
            if (to == null || !to.Raised || !Find(out PlayerMotor motor, out Shifter shifter, out Respawn respawn)) return false;
            void Arrive()
            {
                if (to == null || motor == null) return;   // the scene changed under the cut
                if (to.ToyOnly && shifter.Size != ShiftSize.Toy) shifter.SetSizeNow(ShiftSize.Toy);
                Vector3 at = to.ArrivePosition;
                Quaternion facing = to.ArriveFacing;
                motor.Warp(at, facing);
                ShoulderCamera rig = PlayerSlot.RigFor(motor.transform);
                if (rig != null) rig.Warp(facing.eulerAngles.y);   // D-0580: he arrives looking into the room
                respawn.SetPoint(at, facing);
                SaveGame.Save(at, facing.eulerAngles.y, shifter.Size, to.Title);
                Debug.Log($"[Warp] travelled to '{to.Id}' ({to.Title})");
            }
            ScreenFade fade = ScreenFade.Find();
            if (fade != null) fade.Cut(CutOut, Arrive, CutIn);
            else Arrive();
            return true;
        }

        private static bool Find(out PlayerMotor motor, out Shifter shifter, out Respawn respawn)
        {
            motor = null; shifter = null; respawn = null;
            GameObject player = GameObject.Find(PlayerName);   // the authored solo player, as the map and the doors find it
            return player != null && player.TryGetComponent(out motor) && player.TryGetComponent(out shifter) && player.TryGetComponent(out respawn);
        }
    }
}
