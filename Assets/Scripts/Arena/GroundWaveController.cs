using System.Collections.Generic;
using AdventuresOfInertia.Core;
using AdventuresOfInertia.Player;
using UnityEngine;

namespace AdventuresOfInertia.Arena
{
    /// <summary>
    /// Propagates sequential floor-tile waves from a weapon impact point, launching/damaging Inertia
    /// at most once per wave and decaying subsequent tile amplitudes toward neutral after a hit.
    /// </summary>
    public class GroundWaveController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ArenaController arenaController;
        [SerializeField] private Transform playerTarget;
        [SerializeField] private ArenaTile leftWallTile;
        [SerializeField] private ArenaTile rightWallTile;

        [Header("Wave Tuning")]
        [SerializeField] private float waveSpeedTilesPerSec = 10f;
        [SerializeField] private float wavePeakHeight = 0.85f;
        [SerializeField] private float wavePulseDuration = 0.24f;
        [SerializeField] private float tileHalfWidth = 0.5f;
        [SerializeField] private float hitVerticalTolerance = 0.45f;
        [SerializeField] private int waveDamage = 1;
        [SerializeField] private Vector2 waveLaunchVelocity = new Vector2(-3.5f, 13.5f);
        [SerializeField] private float postHitAmplitudeDecayPerTile = 0.55f;
        [SerializeField] private float behindVibrationImpulse = 1.6f;
        [SerializeField] private float wallBounceOutwardDistance = 1.35f;
        [SerializeField] private float wallCornerPushRange = 2.0f;
        [SerializeField] private Vector2 wallCornerPushVelocity = new Vector2(11f, 5f);

        private bool _isWaveActive;
        private int _originIndex;
        private int _direction;
        private float _elapsed;
        private float _wallTriggerTime;
        private bool _wallTriggeredThisWave;
        private bool _hitPlayerThisWave;
        private int _hitTileIndex;
        private float _baseTileTopY;

        public bool IsWaveActive => _isWaveActive;

        private void Awake()
        {
            if (arenaController == null)
                arenaController = GetComponent<ArenaController>();
        }

        public void Configure(ArenaController arena, Transform player, ArenaTile leftWall = null, ArenaTile rightWall = null)
        {
            arenaController = arena;
            playerTarget = player;
            if (leftWall != null) leftWallTile = leftWall;
            if (rightWall != null) rightWallTile = rightWall;
        }

        public void TriggerWave(float impactWorldX, int direction)
        {
            if (arenaController == null || arenaController.Tiles == null || arenaController.Tiles.Count == 0)
                return;

            ClearAllWaveOffsets();

            _direction = direction >= 0 ? 1 : -1;
            _originIndex = FindNearestTileIndex(impactWorldX);
            _elapsed = 0f;
            _hitPlayerThisWave = false;
            _hitTileIndex = -1;
            _wallTriggeredThisWave = false;
            _isWaveActive = true;

            int edgeIndex = _direction < 0 ? 0 : (arenaController.Tiles.Count - 1);
            int stepsToEdge = Mathf.Abs(edgeIndex - _originIndex);
            _wallTriggerTime = (stepsToEdge / Mathf.Max(1f, waveSpeedTilesPerSec)) + wavePulseDuration * 0.45f;

            var originTile = arenaController.Tiles[_originIndex];
            var col = originTile.GetComponent<Collider2D>();
            _baseTileTopY = col != null ? col.bounds.max.y : originTile.transform.position.y + 0.1f;

            // Subtle vibration on tiles behind the impact point (no launch behind the Colossus)
            int behindIdx = _originIndex - _direction;
            if (behindIdx >= 0 && behindIdx < arenaController.Tiles.Count)
                arenaController.Tiles[behindIdx].TriggerVibration(behindVibrationImpulse);
        }

        private void TriggerWaveSideWallBounce()
        {
            ArenaTile targetWall = _direction < 0 ? leftWallTile : rightWallTile;
            if (targetWall == null) return;
            targetWall.TriggerJumpRecoil(wallBounceOutwardDistance, 0f);
            PushCornerPlayerInward(targetWall, -_direction);
        }

        private void PushCornerPlayerInward(ArenaTile wallTile, int inwardDir)
        {
            if (playerTarget == null || wallTile == null) return;
            float dist = Mathf.Abs(playerTarget.position.x - wallTile.transform.position.x);
            if (dist > wallCornerPushRange) return;

            var player = playerTarget.GetComponentInParent<PlayerController>();
            player?.ApplyEnemyKnockback(new Vector2(inwardDir * wallCornerPushVelocity.x, wallCornerPushVelocity.y), 0.25f);
        }

        private void FixedUpdate()
        {
            if (!_isWaveActive || arenaController == null || arenaController.Tiles == null)
                return;

            _elapsed += Time.fixedDeltaTime;
            IReadOnlyList<ArenaTile> tiles = arenaController.Tiles;
            int count = tiles.Count;
            bool anyActive = false;

            if (!_wallTriggeredThisWave && _elapsed >= _wallTriggerTime)
            {
                _wallTriggeredThisWave = true;
                TriggerWaveSideWallBounce();
            }

            for (int i = 0; i < count; i++)
            {
                int stepsFromOrigin = (i - _originIndex) * _direction;
                if (stepsFromOrigin < 0)
                {
                    tiles[i].SetWaveOffset(0f);
                    continue;
                }

                float startTime = stepsFromOrigin / Mathf.Max(1f, waveSpeedTilesPerSec);
                float localTime = _elapsed - startTime;
                if (localTime < 0f)
                {
                    anyActive = true;
                    tiles[i].SetWaveOffset(0f);
                    continue;
                }

                if (localTime >= wavePulseDuration)
                {
                    tiles[i].SetWaveOffset(0f);
                    continue;
                }

                anyActive = true;
                float u = localTime / Mathf.Max(0.05f, wavePulseDuration);
                float amp = wavePeakHeight * GetAmplitudeScaleForTile(i);
                float offsetY = Mathf.Sin(u * Mathf.PI) * amp;
                tiles[i].SetWaveOffset(offsetY);

                if (!_hitPlayerThisWave && offsetY > 0.12f)
                    TryHitPlayerOnTile(tiles[i], i, offsetY);
            }

            if (!anyActive)
            {
                _isWaveActive = false;
                ClearAllWaveOffsets();
            }
        }

        private float GetAmplitudeScaleForTile(int tileIndex)
        {
            if (!_hitPlayerThisWave || _hitTileIndex < 0)
                return 1f;

            int tilesAfterHit = (tileIndex - _hitTileIndex) * _direction;
            if (tilesAfterHit <= 0)
                return 1f;

            return Mathf.Pow(Mathf.Clamp01(postHitAmplitudeDecayPerTile), tilesAfterHit);
        }

        private void TryHitPlayerOnTile(ArenaTile tile, int tileIndex, float offsetY)
        {
            if (playerTarget == null) return;

            float dx = Mathf.Abs(playerTarget.position.x - tile.transform.position.x);
            if (dx > tileHalfWidth)
                return;

            float tileSurfaceY = _baseTileTopY + offsetY;
            if (playerTarget.position.y > tileSurfaceY + hitVerticalTolerance)
                return;

            var receiver = playerTarget.GetComponentInParent<IHitboxReceiver>();
            if (receiver == null)
                return;

            bool accepted = receiver.OnHitReceived(new HitInfo
            {
                Damage = waveDamage,
                Knockback = new Vector2(_direction * Mathf.Abs(waveLaunchVelocity.x), Mathf.Abs(waveLaunchVelocity.y)),
                HitPoint = tile.transform.position,
                ComboStep = 1
            });

            if (accepted)
            {
                _hitPlayerThisWave = true;
                _hitTileIndex = tileIndex;
            }
        }

        private void ClearAllWaveOffsets()
        {
            if (arenaController == null || arenaController.Tiles == null) return;
            for (int i = 0; i < arenaController.Tiles.Count; i++)
                arenaController.Tiles[i].SetWaveOffset(0f);
        }

        private int FindNearestTileIndex(float worldX)
        {
            var tiles = arenaController.Tiles;
            int best = 0;
            float bestDist = Mathf.Abs(tiles[0].transform.position.x - worldX);
            for (int i = 1; i < tiles.Count; i++)
            {
                float d = Mathf.Abs(tiles[i].transform.position.x - worldX);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }
    }
}
