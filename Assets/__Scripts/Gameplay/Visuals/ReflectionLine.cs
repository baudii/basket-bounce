using System.Collections.Generic;
using BasketBounce.Gameplay.Levels;
using BasketBounce.Gameplay.Mechanics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BasketBounce.Gameplay.Visuals
{
    public class ReflectionLine : MonoBehaviour
    {
        [SerializeField] LineRenderer lineRenderer;
        [SerializeField] float maxLength;
        [SerializeField] int maxReflections;

        Scene scene;
        PhysicsScene2D physics;
        Rigidbody2D probe;
        LaserContact contact;
        GameObject geometry;
        LevelData level;
        readonly Dictionary<Rigidbody2D, Rigidbody2D> bodies = new();
        readonly PhysicsShapeGroup2D shapes = new();
        readonly List<Collider2D> originals = new();
        Vector2 lastStart, lastVelocity;
        float lastLength;

        void OnDisable() => lineRenderer.positionCount = 0;

        void OnDestroy()
        {
            if (scene.isLoaded && gameObject.scene.isLoaded)
                SceneManager.UnloadSceneAsync(scene);
        }

        void CreateProbe(Rigidbody2D ball)
        {
            // Only physics lives here. Simulating the preview must never advance the game.
            scene = SceneManager.CreateScene("Laser physics", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            physics = scene.GetPhysicsScene2D();
            var obj = new GameObject("Laser probe") { layer = ball.gameObject.layer };
            SceneManager.MoveGameObjectToScene(obj, scene);
            probe = obj.AddComponent<Rigidbody2D>();
            probe.mass = ball.mass;
            probe.gravityScale = ball.gravityScale;
            probe.sharedMaterial = ball.sharedMaterial;
            probe.collisionDetectionMode = ball.collisionDetectionMode;
            var source = ball.GetComponent<CircleCollider2D>();
            var circle = obj.AddComponent<CircleCollider2D>();
            circle.radius = source.bounds.extents.x;
            circle.sharedMaterial = source.sharedMaterial;
            contact = obj.AddComponent<LaserContact>();
        }

        GameObject BodyFor(Rigidbody2D source)
        {
            // GetShapes returns world coordinates for static geometry and body-local
            // coordinates otherwise. Keep all colliders on a falling shelf together.
            if (!source) return geometry;
            if (bodies.TryGetValue(source, out var copy)) return copy.gameObject;

            var obj = new GameObject(source.name);
            obj.transform.SetParent(geometry.transform, false);
            copy = obj.AddComponent<Rigidbody2D>();
            copy.constraints = source.constraints;
            copy.mass = source.mass;
            copy.collisionDetectionMode = source.collisionDetectionMode;
            bodies.Add(source, copy);
            return obj;
        }

        void CopyLevel(LevelData current)
        {
            if (geometry)
            {
                geometry.SetActive(false);
                Destroy(geometry);
            }
            geometry = new GameObject("Laser obstacles");
            SceneManager.MoveGameObjectToScene(geometry, scene);
            level = current;
            bodies.Clear();
            contact.ClearLevel();
            Physics2D.SyncTransforms();
            level.GetComponentsInChildren(originals);
            foreach (var original in originals)
            {
                if (!original.enabled) continue;
                original.TryGetComponent(out BouncePad pad);
                original.TryGetComponent(out Breakable block);
                // A switch can move a door during flight. End the preview there.
                if (original.isTrigger && !pad && !block && !original.TryGetComponent<Finish>(out _) &&
                    !original.TryGetComponent<Killable>(out _) && !original.TryGetComponent<ButtonActivator>(out _))
                    continue;

                shapes.Clear();
                if (original.GetShapes(shapes) == 0) continue;
                var copy = BodyFor(original.attachedRigidbody).AddComponent<CustomCollider2D>();
                copy.SetCustomShapes(shapes);
                copy.sharedMaterial = original.sharedMaterial;
                copy.isTrigger = original.isTrigger;
                contact.Register(copy, pad, block);
            }
        }

        void ResetBodies()
        {
            foreach (var pair in bodies)
            {
                var source = pair.Key;
                var copy = pair.Value;
                copy.bodyType = source.bodyType;
                copy.position = source.position;
                copy.rotation = source.rotation;
                copy.gravityScale = source.gravityScale;
                copy.linearVelocity = source.linearVelocity;
                copy.angularVelocity = source.angularVelocity;
            }
        }

        public void UpdateReflections(LevelData current, Rigidbody2D ball, Vector2 start, Vector2 velocity, float stretchForce)
        {
            float distance = maxLength * Mathf.Clamp01(stretchForce);
            if (distance <= 0 || velocity.sqrMagnitude < .01f)
            {
                lineRenderer.positionCount = 0;
                return;
            }

            if (lineRenderer.positionCount > 0 && current == level && start.Equals(lastStart) &&
                velocity.Equals(lastVelocity) && distance == lastLength) return;
            lastStart = start;
            lastVelocity = velocity;
            lastLength = distance;
            lineRenderer.positionCount = 0;
            if (!probe) CreateProbe(ball);
            if (level != current) CopyLevel(current);

            // Clear previous overlaps, including shots starting inside a pad.
            probe.simulated = false;
            physics.Simulate(0);
            ResetBodies();
            probe.simulated = true;
            probe.position = start;
            probe.linearVelocity = velocity;
            contact.ResetShot(velocity.magnitude);
            Trace(start, velocity, distance);
        }

        void Trace(Vector2 start, Vector2 velocity, float distance)
        {
            var point = start;
            Add(start);
            float dt = Time.fixedDeltaTime;
            int steps = Mathf.CeilToInt(distance / (dt * velocity.magnitude));
            for (int i = 0; i < steps; i++)
            {
                physics.Simulate(dt);
                var next = probe.position;
                var outgoing = probe.linearVelocity;
                if (contact.Stopped)
                {
                    point = next;
                    break;
                }
                if ((velocity - outgoing).sqrMagnitude > .0001f)
                {
                    if (lineRenderer.positionCount > maxReflections) break;
                    // The new velocity is already in effect at the end of this step.
                    Add(point);
                    velocity = outgoing;
                }
                point = next;
            }

            // Both ends of the gradient are transparent. A straight line needs an interior vertex.
            if (lineRenderer.positionCount == 1) Add((start + point) * .5f);
            Add(point);
        }

        void Add(Vector2 point)
        {
            int i = lineRenderer.positionCount;
            if (i > 0 && ((Vector2)lineRenderer.GetPosition(i - 1) - point).sqrMagnitude < .000004f) return;
            lineRenderer.positionCount = i + 1;
            lineRenderer.SetPosition(i, point);
        }
    }
}
