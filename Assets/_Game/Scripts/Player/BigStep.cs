using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The life-size body's feet (D-0565). A CharacterController grows with its transform, all but its Step Offset: that
    /// stays in WORLD units (measured at scale 35: the player's 0.3 got over a box 0.2 high and stopped dead at one of
    /// 0.4), and Unity caps it at the controller's unscaled height, 1.8, so it cannot simply be set higher. A life-size
    /// player, 63 tall, was stopped by the edge of a rug, a toy on the floor or the first stair, and had to jump each one.
    /// So the motor asks here after a step that was cut short: is what stopped it no higher than the controller's step
    /// TIMES the body's size (10.5 at life size, the same share of the body as the toy's 0.3)? Then the body goes up, along
    /// and down, as the controller does by itself at toy size. And walking down it keeps its feet on the next step instead
    /// of dropping to it. Never onto a loose thing (that one is shoved), a figure, or a tall slope steeper than the
    /// controller's limit. At toy size nothing here does anything.
    /// </summary>
    internal static class BigStep
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[48];
        private const float Thin = 0.97f;       // the capsule of the casts up and down against the body's: what it leans on is not in its way
        private const float Snug = 0.998f;      // the capsule of the casts along: as wide as the body, less a hair, so that a wall it touches is not in its way
        private const float Margin = 0.02f;     // own units: kept free above, and added to the way down
        private const float Skin = 0.002f;      // own units: kept free in front of a wall
        private const float Hair = 0.003f;      // own units: a thing's top may be this much more than a step (the feet stand a hair above the floor)
        private const float Graze = 0.05f;      // own units: something higher than a step may touch its flank as it comes down, but not hold it up by more than this
        private const float Aside = 0.1f;       // own units: and it moves aside this far, not more, to come down past such a thing
        private const float Look = 0.6f;        // own units: so far on the way is looked at for room up there...
        private const float Room = 0.075f;      // own units: ...and with less than this it is no place for a foot (the skirting board of a wall)

        /// <summary>The highest thing this body walks up at this size, world units.</summary>
        public static float Tall(CharacterController body, float scale) => body.stepOffset * scale;

        private static bool Big(float scale) => scale > 1.01f;

        /// <summary>The body was stopped short by <paramref name="left"/> (world units, sideways): if that was something it
        /// may step onto, it steps. True = it did (and stands on it). The same three moves as the controller's own: up by a
        /// step, along (round walls too: the shoulder against the stairs' wall, a doorpost with a board's end at its foot), and
        /// down. Tried with casts first, so a step that comes to nothing never moves the body.</summary>
        public static bool Up(CharacterController body, Vector3 left, float scale)
        {
            left.y = 0f;
            float go = left.magnitude;
            if (!Big(scale) || go < 1e-3f * scale) return false;
            float tall = Tall(body, scale), margin = Margin * scale;
            int mask = Mask(body.gameObject.layer);
            float lift = tall + margin;
            if (Cast(body, Vector3.zero, Vector3.up, lift + margin, scale, Thin, mask, out RaycastHit over)) lift = Mathf.Min(lift, over.distance - margin);
            if (lift <= margin) return false;
            Vector3 raised = Vector3.up * lift;
            if (Along(body, raised, left * (Look * scale / go), scale, mask).magnitude < Room * scale) return false;   // as tall as a wall, or there is one right behind it
            Vector3 gone = Along(body, raised, left, scale, mask), first = gone;
            if (gone.magnitude < 0.05f * go) return false;
            // The thing's own top against what the body stands on, not against its feet: a round foot resting on an edge hangs
            // below it, and in two steps like that it would be up on something nearly twice as high.
            float stood = Stands(body, scale, Thin, mask), most = tall + Hair * scale, graze = Graze * scale;
            RaycastHit under;
            for (int i = 0; !Lands(body, raised + gone, lift + tall + margin, stood + most, graze, scale, mask, out under, out RaycastHit held); i++)
            {
                // Something higher than a step would catch its flank on the way down (a rail beside the stairs, a landing's
                // edge). Past it, a little to the side, never up onto it; and only if that still gets the body on.
                if (held.collider == null || i == 2) return false;
                Vector3 off = body.transform.TransformPoint(body.center) + gone - held.point;
                off.y = 0f;
                float near = off.magnitude, need = (body.radius + Skin) * scale - near;
                if (near < 1e-3f * scale || need <= 0f || need > Aside * scale) return false;
                gone += Along(body, raised + gone, off * (need / near), scale, mask);
                if (Vector3.Dot(gone, first) < 0.05f * go * first.magnitude) return false;
            }
            float rise = lift - under.distance;
            if (rise > tall + margin) return false;
            // Nothing to step up on there, so what stopped the body only touches its rim, and it is over it. Or it is a loose thing.
            if (rise <= 0.002f * scale && Shoves(body, left / go, go, scale, mask)) return false;
            if (TooSteep(body, under, gone.normalized, scale)) return false;
            Vector3 from = body.transform.position;
            body.Move(raised);
            body.Move(left);
            if (gone != first) { Vector3 aside = from + gone - body.transform.position; body.Move(new Vector3(aside.x, 0f, aside.z)); }
            body.Move(Vector3.down * (lift + margin));
            if (body.transform.position.y > from.y + Mathf.Max(0f, rise) + graze && Stands(body, scale, 1f, mask) - stood > most)
            {
                // It hangs with its flank on the edge of something higher than a step (a rail, a bed), that the casts went
                // past, and would be on top of it a step later. Back the way it came.
                body.Move(raised);
                Vector3 back = from - body.transform.position;
                body.Move(new Vector3(back.x, 0f, back.z));
                body.Move(Vector3.up * Mathf.Min(0f, from.y - body.transform.position.y));
                return false;
            }
            if (!body.isGrounded) Down(body, scale);
            return true;
        }

        /// <summary>The body walked off an edge: if the floor is no more than a step below, its feet go down onto it. True =
        /// it stands.</summary>
        public static bool Down(CharacterController body, float scale)
        {
            if (!Big(scale)) return false;
            float tall = Tall(body, scale), margin = Margin * scale, thin = body.radius * scale * (1f - Thin);
            if (!Cast(body, Vector3.zero, Vector3.down, tall + thin, scale, Thin, Mask(body.gameObject.layer), out RaycastHit under)) return false;
            body.Move(Vector3.down * (Mathf.Max(0f, under.distance - thin) + margin));
            return body.isGrounded;
        }

        /// <summary>The height of what carries the body now: the stair's edge its round foot rests on, or the floor.</summary>
        private static float Stands(CharacterController body, float scale, float share, int mask)
        {
            float feet = body.transform.position.y, lift = Margin * scale, thin = body.radius * scale * (1f - Thin);
            return Cast(body, Vector3.up * lift, Vector3.down, 3f * lift + thin, scale, share, mask, out RaycastHit on) ? Mathf.Max(feet, on.point.y) : feet;
        }

        /// <summary>What the body comes to rest on when it goes down from <paramref name="shift"/>: the first thing under it whose
        /// top is no higher than <paramref name="highest"/>. False: nothing there, or something higher (<paramref name="held"/>)
        /// holds it up first.</summary>
        private static bool Lands(CharacterController body, Vector3 shift, float far, float highest, float graze, float scale, int mask, out RaycastHit under, out RaycastHit held)
        {
            int n = Sweep(body, shift, Vector3.down, far, scale, Snug, mask);
            under = held = default;
            float near = float.PositiveInfinity, first = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                RaycastHit hit = Hits[i];
                if (hit.distance <= 0f || Passes(hit.collider, body) || Loose(hit.collider)) continue;
                if (hit.point.y > highest) { if (hit.distance < first) { first = hit.distance; held = hit; } }
                else if (hit.distance < near) { near = hit.distance; under = hit; }
            }
            if (near == float.PositiveInfinity) held = default;
            return near < float.PositiveInfinity && near <= first + graze;
        }

        /// <summary>A slope steeper than the body may walk, on something that goes on higher than a step: no way up. (A low
        /// thing with steep sides is stepped over whole.)</summary>
        private static bool TooSteep(CharacterController body, RaycastHit under, Vector3 way, float scale)
        {
            float tall = Tall(body, scale), feet = body.transform.position.y;
            if (under.collider.bounds.max.y <= feet + tall + Margin * scale) return false;
            Vector3 probe = under.point + way * (Margin * scale) + Vector3.up * tall;
            return under.collider.Raycast(new Ray(probe, Vector3.down), out RaycastHit top, 2f * tall)
                && top.normal.y < Mathf.Cos(body.slopeLimit * Mathf.Deg2Rad);
        }

        /// <summary>Where the body gets from <paramref name="shift"/> when it wants to go by <paramref name="want"/>: up to a
        /// wall and on along it, the way the controller goes.</summary>
        private static Vector3 Along(CharacterController body, Vector3 shift, Vector3 want, float scale, int mask)
        {
            Vector3 gone = Vector3.zero;
            float skin = Skin * scale;
            for (int i = 0; i < 3; i++)
            {
                float go = want.magnitude;
                if (go < 1e-4f * scale) break;
                Vector3 way = want / go;
                if (!Cast(body, shift + gone, way, go + skin, scale, Snug, mask, out RaycastHit front)) return gone + want;
                float ahead = Mathf.Clamp(front.distance - skin, 0f, go);
                gone += way * ahead;
                Vector3 side = front.normal;
                side.y = 0f;
                if (side.sqrMagnitude < 1e-6f) break;
                want = Vector3.ProjectOnPlane(way * (go - ahead), side.normalized);
            }
            return gone;
        }

        /// <summary>A loose thing or a figure is what stands before the body's feet: it shoves that, it does not climb it.</summary>
        private static bool Shoves(CharacterController body, Vector3 way, float go, float scale, int mask)
        {
            int n = Sweep(body, way * (-Margin * scale), way, go + 2f * Margin * scale, scale, 1f, mask);
            for (int i = 0; i < n; i++) if (!Passes(Hits[i].collider, body) && Loose(Hits[i].collider)) return true;
            return false;
        }

        /// <summary>The nearest thing that counts in the way of the body's capsule (<paramref name="share"/> of its radius)
        /// moved by <paramref name="shift"/>.</summary>
        private static bool Cast(CharacterController body, Vector3 shift, Vector3 way, float far, float scale, float share, int mask, out RaycastHit best)
        {
            int n = Sweep(body, shift, way, far, scale, share, mask);
            best = default;
            float near = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                // Distance 0: already touching it where the cast begins; the controller's own move deals with those.
                if (Hits[i].distance <= 0f || Hits[i].distance >= near || Passes(Hits[i].collider, body) || Loose(Hits[i].collider)) continue;
                near = Hits[i].distance;
                best = Hits[i];
            }
            return near < float.PositiveInfinity;
        }

        private static int Sweep(CharacterController body, Vector3 shift, Vector3 way, float far, float scale, float share, int mask)
        {
            float full = body.radius * scale, half = Mathf.Max(0f, body.height * scale * 0.5f - full);
            Vector3 centre = body.transform.TransformPoint(body.center) + shift;
            return Physics.CapsuleCastNonAlloc(centre - Vector3.up * half, centre + Vector3.up * half, full * share, way, Hits, far, mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Never in the body's way: its own parts, a bat's hit shape, a pair that is set to pass.</summary>
        private static bool Passes(Collider c, CharacterController body) =>
            c == body || c.transform.IsChildOf(body.transform) || HitShapes.IsShape(c) || Physics.GetIgnoreCollision(body, c);

        /// <summary>In its way, but shoved or walked round, never stepped onto: a loose thing, a figure.</summary>
        private static bool Loose(Collider c)
        {
            if (c is CharacterController) return true;
            Rigidbody body = c.attachedRigidbody;
            return body != null && !body.isKinematic;
        }

        private static int Mask(int layer)
        {
            int mask = 0;
            for (int i = 0; i < 32; i++) if (!Physics.GetIgnoreLayerCollision(layer, i)) mask |= 1 << i;
            return mask;
        }
    }
}
