using System.Collections.Generic;
using BasketBounce.Gameplay.Mechanics;
using UnityEngine;

namespace BasketBounce.Gameplay.Visuals
{
    // Receives callbacks only from the isolated physics scene. Never activate real switches.
    public class LaserContact : MonoBehaviour
    {
        readonly Dictionary<Collider2D, BouncePad> pads = new();
        readonly Dictionary<Breakable, Collider2D> blocks = new();
        readonly Dictionary<Collider2D, (int count, Breakable block)> hits = new();
        public bool Stopped { get; private set; }
        float speed;

        public void Register(Collider2D copy, BouncePad pad, Breakable block)
        {
            if (pad) pads.Add(copy, pad);
            if (block) blocks.Add(block, copy);
        }

        public void ClearLevel()
        {
            pads.Clear();
            blocks.Clear();
        }

        public void ResetShot(float launchSpeed)
        {
            speed = launchSpeed;
            Stopped = false;
            hits.Clear();
            foreach (var block in blocks)
            {
                block.Value.enabled = true;
                hits.Add(block.Value, (block.Key.HitsRemaining, block.Key));
            }
        }

        void OnCollisionEnter2D(Collision2D collision) => Hit(collision.collider);

        bool Hit(Collider2D other)
        {
            if (!hits.TryGetValue(other, out var remaining)) return false;
            hits[other] = (remaining.count - 1, remaining.block);
            if (remaining.count <= 1)
            {
                if (remaining.block.HasFallDelay)
                {
                    Stopped = true;
                    return true;
                }
                other.enabled = false;
                var body = other.attachedRigidbody;
                body.bodyType = RigidbodyType2D.Dynamic;
                body.gravityScale = remaining.block.FallGravity;
            }
            return true;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (pads.TryGetValue(other, out var pad))
            {
                GetComponent<Rigidbody2D>().linearVelocity = (Vector2)pad.transform.up * speed;
                foreach (var target in pad.Targets)
                    if (target is Breakable block && blocks.TryGetValue(block, out var copy))
                        Hit(copy);
            }
            else if (!Hit(other))
                Stopped = true;
        }
    }
}
