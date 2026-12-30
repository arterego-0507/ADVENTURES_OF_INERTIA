using System.Collections.Generic;
using UnityEngine;

namespace AdventuresOfInertia.Arena
{
    /// <summary>
    /// Coordinates scene-placed responsive top tiles for step-on weight dips and jump reaction bounces.
    /// </summary>
    public class ArenaController : MonoBehaviour
    {
        [Header("Scene-Placed Top Tiles")]
        [SerializeField] private List<ArenaTile> topTiles = new List<ArenaTile>();
        [SerializeField] private float tileHalfWidth = 0.5f;
        [SerializeField] private float behindTileHeightRatio = 0.65f;
        [SerializeField] private float behindTileDelay = 0.04f;

        public IReadOnlyList<ArenaTile> Tiles => topTiles;

        private void Awake()
        {
            if (topTiles.Count == 0)
                GetComponentsInChildren(true, topTiles);
        }

        public void SetTiles(IEnumerable<ArenaTile> tiles)
        {
            topTiles.Clear();
            if (tiles != null)
                topTiles.AddRange(tiles);
        }

        public ArenaTile NotifyStepAt(float worldX, float footHalfWidth = 0.25f)
        {
            if (topTiles.Count == 0) return null;

            float footMin = worldX - footHalfWidth;
            float footMax = worldX + footHalfWidth;
            ArenaTile primary = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < topTiles.Count; i++)
            {
                float tileX = topTiles[i].transform.position.x;
                bool overlaps = (tileX + tileHalfWidth) >= footMin && (tileX - tileHalfWidth) <= footMax;
                topTiles[i].SetSteppedOn(overlaps);

                if (overlaps)
                {
                    float d = Mathf.Abs(tileX - worldX);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        primary = topTiles[i];
                    }
                }
            }

            return primary;
        }

        public void ClearSteppedTiles()
        {
            for (int i = 0; i < topTiles.Count; i++)
                topTiles[i].SetSteppedOn(false);
        }

        public void NotifyEnemyStepVibrationAt(float worldX, float footHalfWidth, float impulse)
        {
            if (topTiles.Count == 0) return;

            float footMin = worldX - footHalfWidth;
            float footMax = worldX + footHalfWidth;
            for (int i = 0; i < topTiles.Count; i++)
            {
                float tileX = topTiles[i].transform.position.x;
                if ((tileX + tileHalfWidth) >= footMin && (tileX - tileHalfWidth) <= footMax)
                    topTiles[i].TriggerVibration(impulse);
            }
        }

        public void NotifyBothSidesRoarBounce(float centerWorldX, float sideRadius = 3.0f, float bounceHeight = 0.7f)
        {
            for (int i = 0; i < topTiles.Count; i++)
            {
                float dx = Mathf.Abs(topTiles[i].transform.position.x - centerWorldX);
                if (dx <= sideRadius)
                    topTiles[i].TriggerJumpRecoil(bounceHeight, dx * 0.03f);
            }
        }

        public ArenaTile NotifyJumpAt(float worldX, float footHalfWidth, int facingDir, float launchHeight = -1f)
        {
            if (topTiles.Count == 0) return null;

            float footMin = worldX - footHalfWidth;
            float footMax = worldX + footHalfWidth;
            var overlapped = new List<ArenaTile>(2);

            for (int i = 0; i < topTiles.Count; i++)
            {
                float tileX = topTiles[i].transform.position.x;
                if ((tileX + tileHalfWidth) >= footMin && (tileX - tileHalfWidth) <= footMax)
                    overlapped.Add(topTiles[i]);
            }

            if (overlapped.Count == 0)
            {
                int fallback = FindNearestTileIndex(worldX);
                if (fallback < 0) return null;
                topTiles[fallback].TriggerJumpRecoil(launchHeight, 0f);
                return topTiles[fallback];
            }

            if (overlapped.Count == 1)
            {
                overlapped[0].TriggerJumpRecoil(launchHeight, 0f);
                return overlapped[0];
            }

            // Asymmetric two-tile lift: forward tile lifts higher, behind tile lifts lower with slight stagger.
            ArenaTile forward = overlapped[0];
            float bestDot = forward.transform.position.x * facingDir;
            for (int i = 1; i < overlapped.Count; i++)
            {
                float dot = overlapped[i].transform.position.x * facingDir;
                if (dot > bestDot)
                {
                    bestDot = dot;
                    forward = overlapped[i];
                }
            }

            for (int i = 0; i < overlapped.Count; i++)
            {
                bool isForward = ReferenceEquals(overlapped[i], forward);
                float h = isForward ? launchHeight : (launchHeight > 0f ? launchHeight * behindTileHeightRatio : -1f);
                overlapped[i].TriggerJumpRecoil(h, isForward ? 0f : behindTileDelay);
            }

            return forward;
        }

        private int FindNearestTileIndex(float worldX)
        {
            if (topTiles.Count == 0) return -1;

            int bestIndex = 0;
            float bestDist = Mathf.Abs(topTiles[0].transform.position.x - worldX);
            for (int i = 1; i < topTiles.Count; i++)
            {
                float d = Mathf.Abs(topTiles[i].transform.position.x - worldX);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIndex = i;
                }
            }
            return bestIndex;
        }
    }
}
