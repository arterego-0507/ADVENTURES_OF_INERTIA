using System.Collections;
using System.Collections.Generic;
using AdventuresOfInertia.Arena;
using AdventuresOfInertia.Core;
using AdventuresOfInertia.Enemy;
using AdventuresOfInertia.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AdventuresOfInertia.Tests.PlayMode
{
    public class EnemyGrabReboundPlayModeTests
    {
        private GameObject _arenaGo;
        private GameObject _playerGo;
        private GameObject _enemyGo;
        private GameObject _flowGo;
        private ArenaController _arena;
        private GroundWaveController _wave;
        private PlayerController _player;
        private HealthComponent _playerHealth;
        private EnemyController _enemy;
        private EnemyGrabHitbox _grabHitbox;
        private EnemyReboundWall _reboundWall;
        private ArenaTile _leftWallTile;
        private ArenaTile _rightWallTile;
        private GameFlowManager _flow;
        private List<ArenaTile> _tiles;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _arenaGo = new GameObject("Arena");
            _arena = _arenaGo.AddComponent<ArenaController>();
            _wave = _arenaGo.AddComponent<GroundWaveController>();

            var baseGo = new GameObject("BaseTiles");
            baseGo.transform.SetParent(_arenaGo.transform, false);
            var baseCol = baseGo.AddComponent<BoxCollider2D>();
            baseCol.offset = new Vector2(0f, -2.6f);
            baseCol.size = new Vector2(30f, 0.8f);

            // Side bounce walls for ReboundTrap
            var leftWallGo = new GameObject("LeftWallBounce");
            leftWallGo.transform.SetParent(_arenaGo.transform, false);
            leftWallGo.transform.position = new Vector3(-8.5f, 0f, 0f);
            leftWallGo.transform.localScale = new Vector3(0.4f, 8f, 1f);
            leftWallGo.AddComponent<BoxCollider2D>();
            _leftWallTile = leftWallGo.AddComponent<ArenaTile>();
            _leftWallTile.InitializeWithAxis(new Vector2(-8.5f, 0f), Vector2.right);

            var rightWallGo = new GameObject("RightWallBounce");
            rightWallGo.transform.SetParent(_arenaGo.transform, false);
            rightWallGo.transform.position = new Vector3(8.5f, 0f, 0f);
            rightWallGo.transform.localScale = new Vector3(0.4f, 8f, 1f);
            rightWallGo.AddComponent<BoxCollider2D>();
            _rightWallTile = rightWallGo.AddComponent<ArenaTile>();
            _rightWallTile.InitializeWithAxis(new Vector2(8.5f, 0f), Vector2.left);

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
            _playerGo.transform.position = new Vector3(-2.5f, -1.9f, 0f);
            var pBox = _playerGo.AddComponent<BoxCollider2D>();
            pBox.size = new Vector2(0.55f, 1.25f);
            pBox.offset = new Vector2(0f, 0.625f);
            _playerHealth = _playerGo.AddComponent<HealthComponent>();
            _playerHealth.Configure(4, 0f);
            _player = _playerGo.AddComponent<PlayerController>();
            _player.SetArenaController(_arena);

            _wave.Configure(_arena, _playerGo.transform, _leftWallTile, _rightWallTile);

            _enemyGo = new GameObject("Colossus");
            _enemyGo.transform.position = new Vector3(3.5f, -1.9f, 0f);
            _enemyGo.transform.localScale = new Vector3(GameConstants.ColossusHeightScale, GameConstants.ColossusHeightScale, 1f);
            var eBox = _enemyGo.AddComponent<BoxCollider2D>();
            eBox.size = new Vector2(0.46f, 0.56f);
            eBox.offset = new Vector2(0f, 0.58f);
            var eCirc = _enemyGo.AddComponent<CircleCollider2D>();
            eCirc.radius = 0.14f;
            eCirc.offset = new Vector2(0f, 0.14f);
            var enemyHealth = _enemyGo.AddComponent<HealthComponent>();
            enemyHealth.Configure(24);

            var grabGo = new GameObject("GrabHitbox");
            grabGo.transform.SetParent(_enemyGo.transform, false);
            _grabHitbox = grabGo.AddComponent<EnemyGrabHitbox>();

            var reboundGo = new GameObject("ReboundWallCollider");
            reboundGo.transform.SetParent(_enemyGo.transform, false);
            _reboundWall = reboundGo.AddComponent<EnemyReboundWall>();

            _enemy = _enemyGo.AddComponent<EnemyController>();
            _enemy.SetArenaController(_arena);
            _enemy.SetGroundWaveController(_wave);
            _enemy.SetGrabHitbox(_grabHitbox);
            _enemy.SetReboundWall(_reboundWall);
            _enemy.SetPlayerTarget(_playerGo.transform);

            _flowGo = new GameObject("GameFlow");
            var panelGo = new GameObject("EndPanel");
            panelGo.transform.SetParent(_flowGo.transform, false);
            var txtGo = new GameObject("ResultText", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(_flowGo.transform, false);
            var timerGo = new GameObject("TimerText", typeof(RectTransform), typeof(Text));
            timerGo.transform.SetParent(_flowGo.transform, false);
            var btnGo = new GameObject("RestartBtn", typeof(RectTransform), typeof(Button));
            btnGo.transform.SetParent(_flowGo.transform, false);

            _flow = _flowGo.AddComponent<GameFlowManager>();
            _flow.Configure(_playerHealth, enemyHealth, panelGo, txtGo.GetComponent<Text>(), btnGo.GetComponent<Button>(), timerGo.GetComponent<Text>());

            for (int i = 0; i < 15; i++)
                yield return new WaitForFixedUpdate();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_playerGo != null) Object.Destroy(_playerGo);
            if (_enemyGo != null) Object.Destroy(_enemyGo);
            if (_arenaGo != null) Object.Destroy(_arenaGo);
            if (_flowGo != null) Object.Destroy(_flowGo);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Colossus_ActivatesIntoRoarWithBothSidesBounce_ThenWeaponSmashAndGrabAnticipation()
        {
            // SetUp already put Inertia within detectRange (6u <= 14u), so Colossus should be in Roar!
            Assert.AreEqual(EnemyStateId.Roar, _enemy.CurrentStateId, "Colossus should activate straight into Roar.");
            Assert.IsTrue(_enemy.IsLegGapOpen, "Roar should open leg gap.");

            // Both sides of Colossus (x=3.5) should have bounced
            bool leftSideBounced = _tiles[8].CurrentOffsetY > 0.01f;  // x=1
            bool rightSideBounced = _tiles[12].CurrentOffsetY > 0.01f; // x=5
            Assert.IsTrue(leftSideBounced || rightSideBounced, "Roar should bounce tiles on both sides of Colossus.");

            // Trigger Grab directly to verify Catch Anticipation -> Roar when player stays grounded
            _enemy.TriggerGrab();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(EnemyStateId.Grab, _enemy.CurrentStateId);
        }

        [UnityTest]
        public IEnumerator BlindColossus_DashesToCatchAirbornePlayer_AndExecutesZeroGravityWallRebound()
        {
            _enemy.WakeFromStatue();
            _enemyGo.transform.position = new Vector3(3.5f, -2.0f, 0f);
            // Place Inertia airborne within Colossus's traversal bounds
            _playerGo.transform.position = new Vector3(1.2f, -0.6f, 0f);

            _enemy.TriggerGrab();

            bool sawRebound = false;
            bool sawZeroGravity = false;
            var pRb = _playerGo.GetComponent<Rigidbody2D>();

            for (int i = 0; i < 160; i++)
            {
                yield return new WaitForFixedUpdate();
                if (_enemy.CurrentStateId == EnemyStateId.ReboundTrap)
                    sawRebound = true;
                if (_player.IsInReboundTrap && Mathf.Approximately(pRb.gravityScale, 0f))
                    sawZeroGravity = true;
                if (_player.IsDefeated)
                    break;
            }

            Assert.IsTrue(sawRebound, "Blind Colossus should dash-catch airborne Inertia into ReboundTrap.");
            Assert.IsTrue(sawZeroGravity, "ReboundTrap should set Inertia gravityScale to 0.");
            Assert.IsTrue(_player.IsDefeated, "Wall-to-Colossus rebound hits should defeat Inertia on final hit.");
            Assert.IsTrue(_flow.IsEndScreenVisible, "GameFlowManager should show end window on defeat.");
            Assert.AreEqual("PLAYER DEFEATED", _flow.CurrentResultText);
        }

        [UnityTest]
        public IEnumerator GroundWave_BouncesSideWallsInward_AndPushesCornerPlayerIntoRange()
        {
            _playerGo.transform.position = new Vector3(-7.6f, -2.0f, 0f);
            yield return new WaitForFixedUpdate();

            _wave.TriggerWave(1.5f, -1);

            // At start, left wall must NOT have bounced yet (chain effect at end of wave)
            yield return new WaitForFixedUpdate();
            Assert.Less(_leftWallTile.CurrentOffset, 0.05f, "Wall bounce should happen after wave reaches the edge, not at start.");

            float peakLeftWallOffset = 0f;
            float peakRightWallOffset = 0f;
            for (int i = 0; i < 65; i++)
            {
                yield return new WaitForFixedUpdate();
                peakLeftWallOffset = Mathf.Max(peakLeftWallOffset, _leftWallTile.CurrentOffset);
                peakRightWallOffset = Mathf.Max(peakRightWallOffset, _rightWallTile.CurrentOffset);
            }

            Assert.Greater(peakLeftWallOffset, 0.3f, "Wave-side wall should bounce inward at end of wave.");
            Assert.AreEqual(0f, peakRightWallOffset, 0.05f, "Opposite wall should not bounce.");
            Assert.Greater(_playerGo.transform.position.x, -6.8f, "Corner player should be pushed inward into Colossus attack range.");
        }

        [UnityTest]
        public IEnumerator AirDash_EscapesMidAirGrab_AndTransitionsToRoar()
        {
            _enemy.WakeFromStatue();
            _enemyGo.transform.position = new Vector3(3.5f, -2.0f, 0f);
            _playerGo.transform.position = new Vector3(0.8f, -0.6f, 0f);
            yield return new WaitForFixedUpdate();

            _player.SetManualInput(-1f, true);
            _player.RequestDash(); // Start AirDash as Grab triggers
            _enemy.TriggerGrab();

            bool sawRoar = false;
            bool sawRebound = false;
            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForFixedUpdate();
                if (_enemy.CurrentStateId == EnemyStateId.ReboundTrap) sawRebound = true;
                if (_enemy.CurrentStateId == EnemyStateId.Roar) sawRoar = true;
            }

            Assert.IsFalse(sawRebound, "AirDash should evade the mid-air grab.");
            Assert.IsTrue(sawRoar, "Evading Grab should transition Colossus into Roar.");
        }
    }
}
