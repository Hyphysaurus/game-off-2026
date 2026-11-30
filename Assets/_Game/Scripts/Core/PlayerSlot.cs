using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Party play (D-0110): which seat a player sits in (0 to 3), with its own camera rig and input. PartyJoin adds one
    /// to every player in a party scene. Scripts that used to take "the" camera ask RigFor / ViewFor with themselves:
    /// inside a party player that is its own camera; in single player the rig that follows that player's body (D-0276:
    /// by who it follows, never by a search of the scene or a tag); for a thing that belongs to no player, seat 1's rig
    /// and the view on the screen (GameView).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerSlot : MonoBehaviour
    {
        /// <summary>Every seated player, in seat order.</summary>
        public static readonly List<PlayerSlot> All = new List<PlayerSlot>();

        public int Index { get; private set; }
        public ShoulderCamera Rig { get; private set; }
        public PlayerInput Input { get; private set; }

        public void Seat(int index, ShoulderCamera rig, PlayerInput input)
        {
            Index = index; Rig = rig; Input = input;
            All.Remove(this);
            int at = 0;
            while (at < All.Count && All[at].Index < index) at++;
            All.Insert(at, this);
        }

        private void OnDestroy() => All.Remove(this);

        /// <summary>The camera rig of the player <paramref name="part"/> belongs to (a weapon in its hand, its body, its
        /// own scripts): a seat's own rig, else the rig that follows that body; for a thing of no player, seat 1's rig
        /// (ShoulderCamera.Primary). Null when the scene has no rig awake.</summary>
        public static ShoulderCamera RigFor(Component part)
        {
            if (part != null)
            {
                PlayerSlot slot = part.GetComponentInParent<PlayerSlot>();
                if (slot != null && slot.Rig != null) return slot.Rig;
                ShoulderCamera following = ShoulderCamera.Following(part.transform);
                if (following != null) return following;
            }
            return ShoulderCamera.Primary;
        }

        /// <summary>The camera that player sees through (its rig's own camera, even while the title's or another view is
        /// on the screen); for a thing of no player, the view on the screen now (GameView.Current). Null when there is
        /// neither.</summary>
        public static Camera ViewFor(Component part)
        {
            if (part != null)
            {
                PlayerSlot slot = part.GetComponentInParent<PlayerSlot>();
                if (slot != null && slot.Rig != null) return slot.Rig.View;
                ShoulderCamera following = ShoulderCamera.Following(part.transform);
                if (following != null) return following.View;
            }
            return GameView.Current;
        }
    }
}
