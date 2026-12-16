using UnityEngine;

namespace PearlPanic
{
    /// <summary>Base for everything that hurts Pip. Collision is simple circle / capsule maths.</summary>
    public abstract class Hazard : MonoBehaviour
    {
        /// <summary>Does a circle at <paramref name="point"/> with <paramref name="radius"/> touch this hazard?</summary>
        public abstract bool Hits(Vector2 point, float radius);

        /// <summary>Puts the hazard back where it was placed in the scene (called when a dive starts).</summary>
        public virtual void ResetState() { }

        /// <summary>Roughly where the hazard is (used to keep pearls from spawning on top of it).</summary>
        public virtual Vector2 Center => transform.position;

        /// <summary>How much space pearls should keep from <see cref="Center"/>.</summary>
        public virtual float KeepAway => 1.1f;

        /// <summary>True while the game is running (not in a banner, pause or end screen).</summary>
        protected static bool Live => GameManager.Instance != null && GameManager.Instance.IsPlaying;

        protected static Vector2 PlayerPos =>
            GameManager.Instance != null && GameManager.Instance.player != null
                ? GameManager.Instance.player.Position : Vector2.zero;
    }
}
