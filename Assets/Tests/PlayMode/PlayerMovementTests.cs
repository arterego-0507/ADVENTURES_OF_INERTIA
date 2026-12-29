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

            _player.SetManualInput(-1f);
            for (int i = 0; i < 5; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(-1, _player.FacingDirection);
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
        }
    }
}
