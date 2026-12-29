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
        [SerializeField] private float neighborRecoilFactor = 0.45f;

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

        public ArenaTile NotifyStepAt(float worldX)
        {
            int index = FindNearestTileIndex(worldX);
            if (index < 0) return null;

            for (int i = 0; i < topTiles.Count; i++)
                topTiles[i].SetSteppedOn(i == index);

            return topTiles[index];
        }

        public void ClearSteppedTiles()
        {
            for (int i = 0; i < topTiles.Count; i++)
                topTiles[i].SetSteppedOn(false);
        }

        public ArenaTile NotifyJumpAt(float worldX, float impulse)
        {
            int index = FindNearestTileIndex(worldX);
            if (index < 0) return null;

            ArenaTile center = topTiles[index];
            center.TriggerJumpRecoil(impulse);

            if (index > 0) topTiles[index - 1].TriggerJumpRecoil(impulse * neighborRecoilFactor);
            if (index < topTiles.Count - 1) topTiles[index + 1].TriggerJumpRecoil(impulse * neighborRecoilFactor);

            return center;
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
