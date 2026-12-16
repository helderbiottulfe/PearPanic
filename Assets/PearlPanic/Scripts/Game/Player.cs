using UnityEngine;

namespace PearlPanic
{
    /// <summary>Pip the diver: floaty underwater swimming, a short dash, and hit reactions.</summary>
    public class Player : MonoBehaviour
    {
        public const float Radius = 0.36f;

        const float Accel = 26f;
        const float MaxSpeed = 5.2f;
        const float WaterDrag = 3.2f;
        const float DashSpeed = 12f;
        const float DashTime = 0.18f;
        const float DashCooldown = 1.1f;
        public const float DashAirCost = 4f;

        [SerializeField] SpriteRenderer body;
        [SerializeField] Transform visual;
        Vector2 velocity;
        Vector2 lastMoveDir = Vector2.right;
        float invulnerable;
        float dashTimer;
        float dashCooldown;
        float bubbleTimer;
        float hurtFlash;

        public bool IsInvulnerable => invulnerable > 0f;
        public float DashReady => 1f - Mathf.Clamp01(dashCooldown / DashCooldown);
        public Vector2 Position => transform.position;
        public Vector2 Velocity => velocity;

        void Awake()
        {
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (visual == null && body != null) visual = body.transform;
        }

        public static Player Create(Transform parent)
        {
            GameAssets.EnsureLoaded();
            var go = new GameObject("Pip (Player)");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Player>();
            p.visual = new GameObject("Visual").transform;
            p.visual.SetParent(go.transform, false);
            p.body = p.visual.gameObject.AddComponent<SpriteRenderer>();
            p.body.sprite = GameAssets.Pip;
            p.body.sortingOrder = 20;
            p.visual.localScale = Vector3.one * 1.15f;
            return p;
        }

        public void ResetTo(Vector2 pos)
        {
            transform.position = pos;
            velocity = Vector2.zero;
            invulnerable = 1.5f;
            dashTimer = 0f;
            dashCooldown = 0f;
        }

        /// <summary>Returns true if a dash started this frame (the game manager charges air for it).</summary>
        public bool Tick(bool canControl, float dt)
        {
            bool dashed = false;
            Vector2 input = canControl ? GameInput.Move() : Vector2.zero;
            if (input.sqrMagnitude > 0.01f) lastMoveDir = input.normalized;

            if (dashCooldown > 0f) dashCooldown -= dt;
            if (canControl && dashCooldown <= 0f && GameInput.DashPressed())
            {
                Vector2 dir = input.sqrMagnitude > 0.01f ? input.normalized : lastMoveDir;
                velocity = dir * DashSpeed;
                dashTimer = DashTime;
                dashCooldown = DashCooldown;
                dashed = true;
                Sfx.Play("dash", 0.7f);
                Fx.Bubbles(transform.position, 6, 0.3f, 0.3f);
            }

            if (dashTimer > 0f)
            {
                dashTimer -= dt;
            }
            else
            {
                velocity += input * Accel * dt;
                velocity *= 1f - Mathf.Clamp01(WaterDrag * dt * (input.sqrMagnitude > 0.01f ? 0.6f : 1f));
                if (velocity.magnitude > MaxSpeed) velocity = Vector2.Lerp(velocity, velocity.normalized * MaxSpeed, 10f * dt);
            }

            // Move and keep inside the arena
            Vector2 pos = (Vector2)transform.position + velocity * dt;
            float minY = Arena.FloorY + 0.45f, maxY = Arena.TopY - 0.3f;
            if (pos.x < Arena.MinX) { pos.x = Arena.MinX; velocity.x = Mathf.Max(0f, velocity.x); }
            if (pos.x > Arena.MaxX) { pos.x = Arena.MaxX; velocity.x = Mathf.Min(0f, velocity.x); }
            if (pos.y < minY) { pos.y = minY; velocity.y = Mathf.Max(0f, velocity.y); }
            if (pos.y > maxY) { pos.y = maxY; velocity.y = Mathf.Min(0f, velocity.y); }
            transform.position = pos;

            Animate(dt);
            return dashed;
        }

        void Animate(float dt)
        {
            // Face the swim direction, tilt with vertical speed, gentle bob while idle
            if (Mathf.Abs(velocity.x) > 0.2f) body.flipX = velocity.x < 0f;
            float tilt = Mathf.Clamp(velocity.y * 4f, -22f, 22f) * (body.flipX ? -1f : 1f);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(0, 0, tilt), 10f * dt);
            float bob = Mathf.Sin(Time.time * 3f) * 0.05f;
            visual.localPosition = new Vector3(0f, bob, 0f);

            float squash = dashTimer > 0f ? 0.15f : 0f;
            visual.localScale = new Vector3(1.15f * (1f + squash), 1.15f * (1f - squash), 1f);

            // Breathing bubbles from the helmet
            bubbleTimer -= dt;
            if (bubbleTimer <= 0f)
            {
                bubbleTimer = Random.Range(0.5f, 1.1f);
                Vector2 helmet = (Vector2)transform.position + new Vector2(body.flipX ? -0.25f : 0.25f, 0.35f);
                Fx.Bubbles(helmet, 1, 0.05f, 0.2f);
            }

            // Blink while invulnerable, flash red right after a hit
            if (invulnerable > 0f)
            {
                invulnerable -= dt;
                body.enabled = invulnerable <= 0f || Mathf.Repeat(invulnerable, 0.16f) > 0.06f;
            }
            else body.enabled = true;

            if (hurtFlash > 0f) hurtFlash -= dt;
            body.color = hurtFlash > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white;
        }

        public void Hurt(Vector2 from)
        {
            Vector2 away = (Vector2)transform.position - from;
            if (away.sqrMagnitude < 0.001f) away = Vector2.up;
            velocity = away.normalized * 9f;
            dashTimer = 0.12f;
            invulnerable = 2f;
            hurtFlash = 0.35f;
        }

        public void SetVisible(bool visible)
        {
            body.enabled = visible;
        }
    }
}
