using System.Collections;
using System.Collections.Generic;
using AdventuresOfInertia.Arena;
using AdventuresOfInertia.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AdventuresOfInertia.Tests.PlayMode
{
    public class PlayerMovementTests
    {
        private GameObject _arenaGo;
        private GameObject _playerGo;
        private ArenaController _arena;
        private PlayerController _player;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _arenaGo = new GameObject("Arena");
            _arena = _arenaGo.AddComponent<ArenaController>();

            var baseSafetyGo = new GameObject("BaseTiles");
            baseSafetyGo.transform.SetParent(_arenaGo.transform, false);
            var baseCol = baseSafetyGo.AddComponent<BoxCollider2D>();
            baseCol.offset = new Vector2(0f, -2.6f);
            baseCol.size = new Vector2(20f, 0.8f);
            baseCol.sharedMaterial = new PhysicsMaterial2D("BaseZeroFriction") { friction = 0f, bounciness = 0f };

            var tiles = new List<ArenaTile>();
            for (int i = -4; i <= 4; i++)
            {
                var tileGo = new GameObject($"TopTile_{i}");
                tileGo.transform.SetParent(_arenaGo.transform, false);
                tileGo.transform.localPosition = new Vector3(i * 1f, -2.1f, 0f);
                var tileCol = tileGo.AddComponent<BoxCollider2D>();
                tileCol.size = new Vector2(0.96f, 0.2f);
                var tile = tileGo.AddComponent<ArenaTile>();
                tile.Initialize(-2.1f);
                tiles.Add(tile);
            }
            _arena.SetTiles(tiles);

            _playerGo = new GameObject("Player");
            _playerGo.transform.position = new Vector3(0f, -1.8f, 0f);
            var col = _playerGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.7f, 1f);
            col.offset = new Vector2(0f, 0.5f);
            _player = _playerGo.AddComponent<PlayerController>();
            _player.SetArenaController(_arena);

            for (int i = 0; i < 20; i++)
                yield return new WaitForFixedUpdate();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_playerGo != null) Object.Destroy(_playerGo);
            if (_arenaGo != null) Object.Destroy(_arenaGo);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HorizontalInput_MovesPlayerAndFlipsFacing()
        {
            float startX = _playerGo.transform.position.x;
            _player.SetManualInput(1f);

            for (int i = 0; i < 15; i++)
                yield return new WaitForFixedUpdate();

            Assert.Greater(_playerGo.transform.position.x, startX + 0.5f);
            Assert.AreEqual(1, _player.FacingDirection);
            Assert.AreEqual(PlayerMovementStateId.Run, _player.CurrentStateId);

            _player.SetManualInput(-0.5f, false);
            for (int i = 0; i < 10; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(-1, _player.FacingDirection);
            Assert.AreEqual(PlayerMovementStateId.Walk, _player.CurrentStateId);
        }

        [UnityTest]
        public IEnumerator StepAndJump_DipsTileOnStepAndBouncesOnJump()
        {
            // Verify step-on weight dip while standing
            bool anySteppedDip = false;
            foreach (var tile in _arena.Tiles)
            {
                if (tile.CurrentOffsetY < -0.01f) { anySteppedDip = true; break; }
            }
            Assert.IsTrue(anySteppedDip, "Expected top tile to dip slightly when player steps on it.");

            float startY = _playerGo.transform.position.y;
            _player.RequestJump();

            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(PlayerMovementStateId.Jump, _player.CurrentStateId);

            for (int i = 0; i < 6; i++)
                yield return new WaitForFixedUpdate();

            Assert.Greater(_playerGo.transform.position.y, startY + 0.5f);

            // Verify center tile launched into mid-air (~1.6 half-jump height) and returned cleanly
            float peakTileY = 0f;
            foreach (var tile in _arena.Tiles)
            {
                if (tile.CurrentOffsetY > peakTileY) peakTileY = tile.CurrentOffsetY;
            }
            Assert.Greater(peakTileY, 0.8f, "Expected jumped tile to launch into mid-air.");

            // Wait until tile lands back at 0 while player is still airborne/landing
            for (int i = 0; i < 16; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(0f, _arena.Tiles[4].CurrentOffsetY, 0.08f, "Expected jumped tile to return to exact baseY.");
        }

        [UnityTest]
        public IEnumerator WallBounceTile_RecoilsIntoWallOnImpact()
        {
            var wallGo = new GameObject("LeftWallBounce");
            wallGo.transform.position = new Vector3(-2.5f, -1.0f, 0f);
            wallGo.transform.localScale = new Vector3(0.2f, 4f, 1f);
            wallGo.AddComponent<BoxCollider2D>();
            var wallTile = wallGo.AddComponent<ArenaTile>();
            wallTile.InitializeWithAxis(new Vector2(-2.5f, -1.0f), Vector2.right);

            _player.SetManualInput(-1f, true);
            var rb = _playerGo.GetComponent<Rigidbody2D>();
            float peakInwardVx = float.MinValue;
            float minWallOffset = float.MaxValue;
            for (int i = 0; i < 30; i++)
            {
                yield return new WaitForFixedUpdate();
                if (rb.linearVelocity.x > peakInwardVx) peakInwardVx = rb.linearVelocity.x;
                if (wallTile.CurrentOffset < minWallOffset) minWallOffset = wallTile.CurrentOffset;
            }

            Assert.Less(minWallOffset, -0.005f, "Expected LeftWallBounce tile to recoil into wall on impact.");
            Assert.Greater(peakInwardVx, 0.5f, "Expected player to bounce back inward from wall.");
            Object.Destroy(wallGo);
        }

        [UnityTest]
        public IEnumerator WalkAcrossMultipleDippingTiles_DoesNotGetStuckOnTileSeams()
        {
            float startX = _playerGo.transform.position.x;
            _player.SetManualInput(1f, false);

            for (int i = 0; i < 40; i++)
                yield return new WaitForFixedUpdate();

            Assert.Greater(_playerGo.transform.position.x, startX + 2.2f, "Player snagged on dipped tile seams while walking.");
        }

        [UnityTest]
        public IEnumerator StraddleTwoTiles_DipsBothTilesSmoothly()
        {
            _playerGo.transform.position = new Vector3(0.5f, -1.9f, 0f);
            for (int i = 0; i < 20; i++)
                yield return new WaitForFixedUpdate();

            Assert.Less(_arena.Tiles[4].CurrentOffsetY, -0.005f, "Expected left straddled tile to dip.");
            Assert.Less(_arena.Tiles[5].CurrentOffsetY, -0.005f, "Expected right straddled tile to dip.");
        }

        [UnityTest]
        public IEnumerator WallJump_DoesNotAllowInfiniteClimbOutOfArena()
        {
            var wallGo = new GameObject("LeftWallBounce");
            wallGo.transform.position = new Vector3(-0.7f, 2f, 0f);
            wallGo.transform.localScale = new Vector3(0.2f, 16f, 1f);
            wallGo.AddComponent<BoxCollider2D>();
            var wallTile = wallGo.AddComponent<ArenaTile>();
            wallTile.InitializeWithAxis(new Vector2(-0.7f, 2f), Vector2.right);

            _player.SetManualInput(-1f, false);
            _player.RequestJump();
            for (int i = 0; i < 15; i++)
                yield return new WaitForFixedUpdate();

            _player.RequestJump();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.IsFalse(_player.IsGrounded, "Wall collider must not count as ground.");
            Assert.Less(_playerGo.transform.position.y, 4.0f, "Player must not climb wall out of arena.");
            Object.Destroy(wallGo);
        }

        [UnityTest]
        public IEnumerator StraddledJump_LiftsForwardTileHigherThanBehindTile()
        {
            _playerGo.transform.position = new Vector3(0.5f, -1.9f, 0f);
            _player.SetManualInput(0.1f, false);
            for (int i = 0; i < 15; i++)
                yield return new WaitForFixedUpdate();

            _player.SetManualInput(0f, false);
            _player.RequestJump();

            for (int i = 0; i < 10; i++)
                yield return new WaitForFixedUpdate();

            float behindY = _arena.Tiles[4].CurrentOffsetY;
            float forwardY = _arena.Tiles[5].CurrentOffsetY;
            Assert.Greater(behindY, 0.4f, "Expected behind straddled tile to lift.");
            Assert.Greater(forwardY, behindY, "Expected forward straddled tile to lift higher than behind tile.");
        }

        [UnityTest]
        public IEnumerator RepeatedShortTapRunAndJump_DoesNotFallThroughFloor()
        {
            _playerGo.transform.position = new Vector3(-4f, -1.9f, 0f);
            for (int s = 0; s < 5; s++)
                yield return new WaitForFixedUpdate();

            _player.SetManualInput(1f, true);
            float minY = float.MaxValue;

            for (int cycle = 0; cycle < 3; cycle++)
            {
                _player.RequestJump();
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                _player.ReleaseJump();

                for (int i = 0; i < 20; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (_playerGo.transform.position.y < minY)
                        minY = _playerGo.transform.position.y;
                }
            }

            Assert.GreaterOrEqual(minY, -2.3f, $"Player fell through floor! minY={minY}");
        }
    }
}
