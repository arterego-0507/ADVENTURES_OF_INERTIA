using System.Collections;
using System.Collections.Generic;
using AdventuresOfInertia.Arena;
using AdventuresOfInertia.Core;
using AdventuresOfInertia.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AdventuresOfInertia.Tests.PlayMode
{
    public class PlayerComboPlayModeTests
    {
        private sealed class MockTarget : MonoBehaviour, IHitboxReceiver
        {
            public int HitCount;
            public int LastComboStep;
            public int TotalDamage;

            public bool OnHitReceived(HitInfo hit)
            {
                HitCount++;
                LastComboStep = hit.ComboStep;
                TotalDamage += hit.Damage;
                return true;
            }
        }

        private GameObject _arenaGo;
        private GameObject _playerGo;
        private ArenaController _arena;
        private PlayerController _player;
        private PlayerHitbox _hitbox;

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
                tileCol.size = new Vector2(0.99f, 0.2f);
                var tile = tileGo.AddComponent<ArenaTile>();
                tile.Initialize(-2.1f);
                tiles.Add(tile);
            }
            _arena.SetTiles(tiles);

            _playerGo = new GameObject("Player");
            _playerGo.transform.position = new Vector3(0f, -1.9f, 0f);
            var col = _playerGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.55f, 1.25f);
            col.offset = new Vector2(0f, 0.625f);

            var hbGo = new GameObject("Hitbox");
            hbGo.transform.SetParent(_playerGo.transform, false);
            _hitbox = hbGo.AddComponent<PlayerHitbox>();

            _player = _playerGo.AddComponent<PlayerController>();
            _player.SetArenaController(_arena);
            _player.SetHitbox(_hitbox);

            for (int i = 0; i < 15; i++)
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
        public IEnumerator GroundCombo_ChainsThreeSlashesAndHitsTargetOncePerSwing()
        {
            var targetGo = new GameObject("Target");
            targetGo.transform.position = new Vector3(1.1f, -1.4f, 0f);
            var targetCol = targetGo.AddComponent<BoxCollider2D>();
            targetCol.size = new Vector2(0.8f, 1.2f);
            var target = targetGo.AddComponent<MockTarget>();

            // Slash 1
            _player.RequestAttack();
            for (int i = 0; i < 6; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(PlayerMovementStateId.Attack, _player.CurrentStateId);
            Assert.AreEqual(0, _player.AttackState.CurrentComboIndex);

            // Buffer Slash 2 while Slash 1 is active
            _player.RequestAttack();
            for (int i = 0; i < 12; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(1, _player.AttackState.CurrentComboIndex);

            // Buffer Slash 3 while Slash 2 is active
            _player.RequestAttack();
            for (int i = 0; i < 18; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(2, _player.AttackState.CurrentComboIndex);

            // Wait for Slash 3 to finish
            for (int i = 0; i < 20; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(3, target.HitCount, "Expected exactly 1 hit per slash across the 3-hit combo.");
            Assert.AreEqual(4, target.TotalDamage, "Expected 1 + 1 + 2 = 4 total combo damage.");
            Object.Destroy(targetGo);
        }

        [UnityTest]
        public IEnumerator WallBounce_TurnsPlayerAwayFromWall()
        {
            var wallGo = new GameObject("LeftWallBounce");
            wallGo.transform.position = new Vector3(-2.0f, 0f, 0f);
            wallGo.transform.localScale = new Vector3(0.2f, 10f, 1f);
            wallGo.AddComponent<BoxCollider2D>();
            var wallTile = wallGo.AddComponent<ArenaTile>();
            wallTile.InitializeWithAxis(new Vector2(-2.0f, 0f), Vector2.right);

            _player.SetManualInput(-1f, true);
            bool turnedAway = false;
            for (int i = 0; i < 30; i++)
            {
                yield return new WaitForFixedUpdate();
                if (_player.CurrentStateId == PlayerMovementStateId.WallBounce && _player.FacingDirection == 1)
                    turnedAway = true;
            }

            Assert.IsTrue(turnedAway, "Expected WallBounce to enter WallBounce state and turn player away (+1).");
            Object.Destroy(wallGo);
        }
    }
}
