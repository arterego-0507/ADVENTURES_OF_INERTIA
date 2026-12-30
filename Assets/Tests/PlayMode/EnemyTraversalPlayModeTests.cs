using System.Collections;
using System.Collections.Generic;
using AdventuresOfInertia.Arena;
using AdventuresOfInertia.Core;
using AdventuresOfInertia.Enemy;
using AdventuresOfInertia.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AdventuresOfInertia.Tests.PlayMode
{
    public class EnemyTraversalPlayModeTests
    {
        private GameObject _arenaGo;
        private GameObject _playerGo;
        private GameObject _enemyGo;
        private ArenaController _arena;
        private PlayerController _player;
        private EnemyController _enemy;
        private BoxCollider2D _legGateCol;
        private EnemyKickHitbox _kickHitbox;
        private List<ArenaTile> _tiles;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _arenaGo = new GameObject("Arena");
            _arena = _arenaGo.AddComponent<ArenaController>();

            var baseGo = new GameObject("BaseTiles");
            baseGo.transform.SetParent(_arenaGo.transform, false);
            var baseCol = baseGo.AddComponent<BoxCollider2D>();
            baseCol.offset = new Vector2(0f, -2.6f);
            baseCol.size = new Vector2(28f, 0.8f);

            _tiles = new List<ArenaTile>();
            for (int i = -7; i <= 7; i++)
            {
                var tileGo = new GameObject($"TopTile_{i}");
                tileGo.transform.SetParent(_arenaGo.transform, false);
                tileGo.transform.localPosition = new Vector3(i * 1f, -2.1f, 0f);
                var tileCol = tileGo.AddComponent<BoxCollider2D>();
                tileCol.size = new Vector2(0.99f, 0.2f);
                var tile = tileGo.AddComponent<ArenaTile>();
                tile.Initialize(-2.1f);
                _tiles.Add(tile);
            }
            _arena.SetTiles(_tiles);

            _playerGo = new GameObject("Inertia");
            _playerGo.transform.position = new Vector3(-4.5f, -1.9f, 0f);
            var pBox = _playerGo.AddComponent<BoxCollider2D>();
            pBox.size = new Vector2(0.55f, 1.25f);
            pBox.offset = new Vector2(0f, 0.625f);
            _player = _playerGo.AddComponent<PlayerController>();
            _player.SetArenaController(_arena);

            _enemyGo = new GameObject("Colossus");
            _enemyGo.transform.position = new Vector3(3.5f, -1.9f, 0f);
            _enemyGo.transform.localScale = new Vector3(GameConstants.ColossusHeightScale, GameConstants.ColossusHeightScale, 1f);
            var eBox = _enemyGo.AddComponent<BoxCollider2D>();
            eBox.size = new Vector2(0.46f, 0.56f);
            eBox.offset = new Vector2(0f, 0.58f); // Upper body above leg-gap
            var eCirc1 = _enemyGo.AddComponent<CircleCollider2D>();
            eCirc1.radius = 0.14f;
            eCirc1.offset = new Vector2(-0.16f, 0.14f);
            var eCirc2 = _enemyGo.AddComponent<CircleCollider2D>();
            eCirc2.radius = 0.14f;
            eCirc2.offset = new Vector2(0.16f, 0.14f);

            var legGateGo = new GameObject("LegGap");
            legGateGo.transform.SetParent(_enemyGo.transform, false);
            _legGateCol = legGateGo.AddComponent<BoxCollider2D>();
            _legGateCol.isTrigger = false;
            _legGateCol.size = new Vector2(0.40f, 0.28f);
            _legGateCol.offset = new Vector2(0.10f, 0.14f);

            var kickGo = new GameObject("KickHitbox");
            kickGo.transform.SetParent(_enemyGo.transform, false);
            _kickHitbox = kickGo.AddComponent<EnemyKickHitbox>();

            _enemy = _enemyGo.AddComponent<EnemyController>();
            _enemy.SetArenaController(_arena);
            _enemy.SetLegGateCollider(_legGateCol);
            _enemy.SetKickHitbox(_kickHitbox);
            _enemy.SetPlayerTarget(_playerGo.transform);

            for (int i = 0; i < 15; i++)
                yield return new WaitForFixedUpdate();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_playerGo != null) Object.Destroy(_playerGo);
            if (_enemyGo != null) Object.Destroy(_enemyGo);
            if (_arenaGo != null) Object.Destroy(_arenaGo);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Colossus_WakesFromStatueAndApproachesToPreferredRange()
        {
            float startEnemyX = _enemyGo.transform.position.x;

            for (int i = 0; i < 90; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreNotEqual(EnemyStateId.IntroStatue, _enemy.CurrentStateId, "Colossus should wake from IntroStatue.");
            Assert.Less(_enemyGo.transform.position.x, startEnemyX - 0.5f, "Colossus should walk toward Inertia.");
            Assert.AreEqual(-1, _enemy.FacingDirection, "Colossus should face left toward Inertia.");
        }

        [UnityTest]
        public IEnumerator Colossus_RepositionsAndTurnsWhenPlayerCrossesBehind()
        {
            _enemy.WakeFromStatue();
            for (int i = 0; i < 20; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(-1, _enemy.FacingDirection);

            _playerGo.transform.position = new Vector3(6.5f, -2.0f, 0f);

            bool sawReposition = false;
            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForFixedUpdate();
                if (_enemy.CurrentStateId == EnemyStateId.Reposition)
                    sawReposition = true;
            }

            Assert.IsTrue(sawReposition, "Colossus should enter Reposition when Inertia crosses behind.");
            Assert.AreEqual(1, _enemy.FacingDirection, "Colossus should turn to face Inertia on the opposite side.");
        }

        [UnityTest]
        public IEnumerator Colossus_BlocksAndKicksWhenNotRoaring_OpensOnRoarForSlide()
        {
            _enemy.WakeFromStatue();
            _enemyGo.transform.position = new Vector3(3.5f, -2.0f, 0f);
            _playerGo.transform.position = new Vector3(2.1f, -2.0f, 0f);

            Assert.IsFalse(_enemy.IsLegGapOpen, "Leg gap must be closed when not roaring.");
            Assert.IsTrue(_legGateCol.enabled, "LegGate blocker should be enabled when not roaring.");

            bool sawKick = false;
            bool sawKickHitbox = false;
            for (int i = 0; i < 45; i++)
            {
                yield return new WaitForFixedUpdate();
                if (_enemy.CurrentStateId == EnemyStateId.Kick) sawKick = true;
                if (_kickHitbox.IsActive) sawKickHitbox = true;
            }

            Assert.IsTrue(sawKick, "Approaching closed LegGate should trigger Kick state.");
            Assert.IsTrue(sawKickHitbox, "Kick should activate KickHitbox during strike frames.");
            Assert.Less(_playerGo.transform.position.x, _enemyGo.transform.position.x,
                "Inertia must not cross through closed legs while not roaring.");

            // Trigger Roar -> opens LegGate so Inertia can slide through
            _enemy.TriggerRoar();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(EnemyStateId.Roar, _enemy.CurrentStateId);
            Assert.IsTrue(_enemy.IsLegGapOpen, "Roar should open the leg gap.");
            Assert.IsFalse(_legGateCol.enabled, "LegGate blocker must disable during Roar.");

            _playerGo.transform.position = new Vector3(1.5f, -2.0f, 0f);
            _player.SetManualInput(1f, true);
            yield return new WaitForFixedUpdate();
            _player.RequestDash();

            for (int i = 0; i < 24; i++)
                yield return new WaitForFixedUpdate();

            Assert.Greater(_playerGo.transform.position.x, _enemyGo.transform.position.x + 0.3f,
                "Inertia should slide cleanly through the open leg gap during Roar.");
        }

        [UnityTest]
        public IEnumerator Colossus_VibratesTilesOnStep()
        {
            _enemyGo.transform.position = new Vector3(3.5f, -2.0f, 0f);
            yield return new WaitForFixedUpdate();

            _enemy.TriggerFootstepVibration();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            float minOffset = 0f;
            for (int i = 0; i < _tiles.Count; i++)
                minOffset = Mathf.Min(minOffset, _tiles[i].CurrentOffsetY);

            Assert.Less(minOffset, -0.01f, "Colossus footstep vibration should produce clearly visible downward tile recoil.");
        }

        [UnityTest]
        public IEnumerator Colossus_StopsAtArenaBounds_AndCannotBePushedByPlayer()
        {
            _enemy.WakeFromStatue();
            _enemyGo.transform.position = new Vector3(-5.2f, -2.0f, 0f);
            _playerGo.transform.position = new Vector3(-6.8f, -2.0f, 0f);
            yield return new WaitForFixedUpdate();

            for (int i = 0; i < 40; i++)
                yield return new WaitForFixedUpdate();

            Assert.GreaterOrEqual(_enemyGo.transform.position.x, -5.8f, "Colossus should stop near minArenaX and not walk into the corner.");

            // Verify Inertia running into closed LegGate at maxArenaX cannot push Colossus past bound
            _enemyGo.transform.position = new Vector3(5.55f, -2.0f, 0f);
            yield return new WaitForFixedUpdate();
            float enemyStartX = _enemyGo.transform.position.x;
            _playerGo.transform.position = new Vector3(enemyStartX - 2.2f, -2.0f, 0f);
            _player.SetManualInput(1f, true);
            for (int i = 0; i < 25; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(enemyStartX, _enemyGo.transform.position.x, 0.15f, "Inertia should not be able to push the heavy Colossus.");
        }
    }
}
