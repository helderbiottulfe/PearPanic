using System.Collections.Generic;
using UnityEngine;

namespace PearlPanic
{
    /// <summary>
    /// One dive's hazards and air vents, placed in the Game scene under "Dives".
    /// Only the current dive's layout is switched on while playing. To redesign a dive,
    /// switch its object on in the Hierarchy, then move, add (Ctrl+D) or delete the hazards and vents inside it.
    /// Dive timing, quota and colours live in LevelData.cs.
    /// </summary>
    public class DiveLayout : MonoBehaviour
    {
        [Tooltip("0 = Dive 1 ... 4 = Dive 5 (matches LevelData.All).")]
        public int diveIndex;

        public void Activate(List<Hazard> hazards, List<AirVent> vents)
        {
            gameObject.SetActive(true);
            hazards.Clear();
            vents.Clear();
            hazards.AddRange(GetComponentsInChildren<Hazard>());
            vents.AddRange(GetComponentsInChildren<AirVent>());
            foreach (Hazard h in hazards) h.ResetState();
            foreach (AirVent v in vents) v.ResetState();
        }

        /// <summary>Builds a dive's layout from LevelData (used by the scene builder, or at runtime if the scene has none).</summary>
        public static DiveLayout Build(Transform parent, int index)
        {
            LevelData L = LevelData.All[index];
            var go = new GameObject($"Dive {index + 1} - {L.name}");
            go.transform.SetParent(parent, false);
            var layout = go.AddComponent<DiveLayout>();
            layout.diveIndex = index;
            Transform root = go.transform;

            float halfSpan = Arena.MaxX - 1f;
            var taken = new List<float>();

            foreach (float f in L.vents)
            {
                float x = f * halfSpan;
                AirVent.Create(root, x, L.ventsFlicker);
                taken.Add(x);
            }

            float startX = Arena.MinX + 2f;
            for (int i = 0; i < L.urchins; i++)
            {
                bool rolling = i < L.rollingUrchins;
                float x = 0f;
                for (int tries = 0; tries < 40; tries++)
                {
                    x = Random.Range(Arena.MinX + 1f, Arena.MaxX - 1f);
                    bool ok = Mathf.Abs(x - startX) > 2f;
                    foreach (float t in taken) if (Mathf.Abs(x - t) < 1.7f) ok = false;
                    if (ok) break;
                }
                taken.Add(x);
                SeaUrchin.Create(root, x, rolling, 1.1f + index * 0.15f);
            }

            for (int i = 0; i < L.jellyfish; i++)
            {
                Vector2 pos = new Vector2(Random.Range(-1f, Arena.MaxX - 1f), Random.Range(-1.5f, 2.8f));
                Jellyfish.Create(root, pos, L.jellySpeed, i < L.followingJellyfish);
            }

            foreach (LevelData.EelSpot spot in L.eelDens)
                EelDen.Create(root, spot.rightSide, spot.y, L.eelRestMin, L.eelRestMax);

            return layout;
        }
    }
}
