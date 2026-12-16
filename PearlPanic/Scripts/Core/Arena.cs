using UnityEngine;

namespace PearlPanic
{
    /// <summary>Play-area bounds in world units. The camera is orthographic, size 5 (10 units tall).</summary>
    public static class Arena
    {
        public const float CameraSize = 5f;
        public const float FloorY = -3.85f;   // top of the sand
        public const float TopY = 3.55f;      // just under the HUD bar

        public static float HalfWidth
        {
            get
            {
                // Scenes are laid out for 16:9 in the editor; in play mode the real screen shape is used.
                Camera cam = Application.isPlaying ? Camera.main : null;
                float aspect = cam != null ? cam.aspect : 16f / 9f;
                return CameraSize * Mathf.Max(1.2f, aspect);
            }
        }

        public static float MinX => -HalfWidth + 0.45f;
        public static float MaxX => HalfWidth - 0.45f;

        public static Vector2 RandomPoint(float marginX, float minY, float maxY)
        {
            return new Vector2(Random.Range(MinX + marginX, MaxX - marginX), Random.Range(minY, maxY));
        }

        /// <summary>Makes sure there is an orthographic main camera set up for the game.</summary>
        public static Camera SetupCamera(Color background)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = CameraSize;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            return cam;
        }
    }
}
