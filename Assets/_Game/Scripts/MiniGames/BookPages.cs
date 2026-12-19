using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One mini game in the game book.</summary>
    public sealed class BookPage { public string Title, Room, Star; public int Order; public Component Game; }

    /// <summary>All mini games of the open scene, room by room (D-0484). Nothing is listed by hand: <see cref="GameStops"/> finds
    /// them, the sticker chart's zones name the rooms, and the star is the one in the game's own settings. The discs are left
    /// out: those are for finding.</summary>
    public static class BookPages
    {
        public static List<BookPage> All(ObjectiveSet set, int scene)
        {
            var all = new List<BookPage>(); if (set == null) return all;
            foreach (Component game in GameStops.All())
            {
                if (game is DiscPickup || game.GetComponent<BookGame>() != null) continue;
                Vector3 at = game.transform.position + Vector3.up * 0.9f; int zone = ZoneBox.ZoneAt(at, scene, set.zones); if (zone < 0) zone = ZoneBox.Nearest(at, scene, set.zones);
                all.Add(new BookPage { Game = game, Title = GameStops.Name(game), Room = zone < 0 ? "" : set.zones[zone].room, Order = zone < 0 ? int.MaxValue : set.zones[zone].order, Star = StarOf(game, set) });
            }
            return all.OrderBy(p => p.Order).ThenBy(p => p.Room).ThenBy(p => p.Title).ToList();
        }

        /// <summary>XGame's star is the word `star` in Resources/XSettings; empty when it has none.</summary>
        private static string StarOf(Component game, ObjectiveSet set)
        {
            foreach (MonoBehaviour b in game.GetComponents<MonoBehaviour>())
            {
                if (!(b is IInteractable)) continue; string n = b.GetType().Name; if (n.EndsWith("Game")) n = n.Substring(0, n.Length - 4);
                Object s = Resources.Load(n + "Settings"); if (s != null && s.GetType().GetField("star")?.GetValue(s) is string id && set.stars.Any(x => x != null && x.id == id)) return id;
            }
            return "";
        }
    }
}
