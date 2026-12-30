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
    public class EnemyAttackWavePlayModeTests
    {
        private GameObject _arenaGo;
        private GameObject _playerGo;
        private GameObject _enemyGo;
        private ArenaController _arena;
        private GroundWaveController _wave;
        private PlayerController _player;
        private HealthComponent _playerHealth;
        private EnemyController _enemy;
        private EnemyWeaponHitbox _weaponHitbox;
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
            _playerGo.transform.position = new Vector3(-2.0f, -1.9f, 0f);
            var pBox = _playerGo.AddComponent<BoxCollider2D>();
            pBox.size = new Vector2(0.55f, 1.25f);
            pBox.offset = new Vector2(0f, 0.625f);
            _playerHealth = _playerGo.AddComponent<HealthComponent>();
            _playerHealth.Configure(4, 0.5f);
            _player = _playerGo.AddComponent<PlayerController>();
            _player.SetArenaController(_arena);

            _wave.Configure(_arena, _playerGo.transform);

            _enemyGo = new GameObject("Colossus");
            _enemyGo.transform.position = new Vector3(3.5f, -1.9f, 0f);
            _enemyGo.transform.localScale = new Vector3(GameConstants.ColossusHeightScale, GameConstants.ColossusHeightScale, 1f);
            var eBox = _enemyGo.AddComponent<BoxCollider2D>();
            eBox.size = new Vector2(0.46f, 0.56f);
            eBox.offset = new Vector2(0f, 0.58f);
            var eCirc1 = _enemyGo.AddComponent<CircleCollider2D>();
            eCirc1.radius = 0.14f;
            eCirc1.offset = new Vector2(-0.16f, 0.14f);
            var eCirc2 = _enemyGo.AddComponent<CircleCollider2D>();
            eCirc2.radius = 0.14f;
            eCirc2.offset = new Vector2(0.16f, 0.14f);

            var weaponGo = new GameObject("WeaponHitbox");
            weaponGo.transform.SetParent(_enemyGo.transform, false);
            _weaponHitbox = weaponGo.AddComponent<EnemyWeaponHitbox>();

            _enemy = _enemyGo.AddComponent<EnemyController>();
            _enemy.SetArenaController(_arena);
            _enemy.SetGroundWaveController(_wave);
            _enemy.SetWeaponHitbox(_weaponHitbox);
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
        public IEnumerator Player_TakesDamageWithInvulnerability_AndStopsOnDefeat()
        {
            Assert.IsTrue(_player.OnHitReceived(new HitInfo { Damage = 1, Knockback = new Vector2(-3f, 2f) }));
            Assert.AreEqual(3, _playerHealth.CurrentHealth);
            Assert.IsTrue(_playerHealth.IsInvulnerable);

            // Second immediate hit during i-frames must be ignored
            Assert.IsFalse(_player.OnHitReceived(new HitInfo { Damage = 1 }));
            Assert.AreEqual(3, _playerHealth.CurrentHealth);

            // Force fatal hit after clearing i-frames
            _playerHealth.Configure(1, 0f);
            Assert.IsTrue(_player.OnHitReceived(new HitInfo { Damage = 1 }));
            Assert.IsTrue(_player.IsDefeated);
            yield return null;
        }

        [UnityTest]
        public IEnumerator WeaponSmash_ActivatesHitboxAndTriggersGroundWave()
        {
            _enemy.WakeFromStatue();
            _enemy.TriggerWeaponSmash();

            bool sawWeaponActive = false;
            bool sawWaveActive = false;
            for (int i = 0; i < 55; i++)
            {
                yield return new WaitForFixedUpdate();
                if (_weaponHitbox.IsActive) sawWeaponActive = true;
                if (_wave.IsWaveActive) sawWaveActive = true;
            }

            Assert.IsTrue(sawWeaponActive, "WeaponSmash should activate EnemyWeaponHitbox.");
            Assert.IsTrue(sawWaveActive, "WeaponSmash impact should trigger GroundWaveController.");
        }

        [UnityTest]
        public IEnumerator GroundWave_DamagesPlayerOnceAndDecaysSubsequentTileAmplitudes()
        {
            _enemyGo.SetActive(false);
            _playerGo.transform.position = new Vector3(0f, -2.0f, 0f);
            yield return new WaitForFixedUpdate();

            // Trigger wave from x = +2.0 moving left (-1) toward Inertia at x = 0
            _wave.TriggerWave(2.0f, -1);

            float maxPeakAfterPlayer = 0f;
            int hitTileIdx = 7; // TopTile_0 is index 7 (-7..7)
            for (int i = 0; i < 45; i++)
            {
                yield return new WaitForFixedUpdate();
                // Tiles to the left of x=0 (indices 0..5) should decay below full peak (0.85)
                for (int t = 0; t <= 4; t++)
                    maxPeakAfterPlayer = Mathf.Max(maxPeakAfterPlayer, _tiles[t].WaveOffsetY);
            }

            Assert.AreEqual(3, _playerHealth.CurrentHealth, "Ground wave should deal exactly 1 damage per wave.");
            Assert.Less(maxPeakAfterPlayer, 0.70f, "Tiles after hitting Inertia should decay toward neutral.");
            Assert.AreEqual(0f, _tiles[hitTileIdx].WaveOffsetY, 0.01f, "Wave offsets should settle back to 0.");
        }

        [UnityTest]
        public IEnumerator GroundWave_CanBeJumpedOverSafely()
        {
            _enemyGo.SetActive(false);
            _playerGo.transform.position = new Vector3(0f, -2.0f, 0f);
            yield return new WaitForFixedUpdate();

            _player.RequestJump();
            for (int i = 0; i < 5; i++)
                yield return new WaitForFixedUpdate();

            _wave.TriggerWave(2.0f, -1);
            for (int i = 0; i < 30; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(4, _playerHealth.CurrentHealth, "Jumping over the ground wave should avoid damage.");
        }

        [UnityTest]
        public IEnumerator PlayerHit_TriggersQuarterSecondTimePause_AndGameFlowShowsEndWindow()
        {
            var flowGo = new GameObject("GameFlow");
            var panelGo = new GameObject("EndPanel");
            var txtGo = new GameObject("ResultText", typeof(RectTransform), typeof(Text));
            var txt = txtGo.GetComponent<Text>();
            var btnGo = new GameObject("RestartBtn", typeof(RectTransform), typeof(Button));
            var btn = btnGo.GetComponent<Button>();

            var enemyHealth = _enemyGo.AddComponent<HealthComponent>();
            enemyHealth.Configure(2);

            var flow = flowGo.AddComponent<GameFlowManager>();
            flow.Configure(_playerHealth, enemyHealth, panelGo, txt, btn);

            Assert.IsFalse(flow.IsEndScreenVisible);

            // Hit player -> Time.timeScale should freeze to 0, then restore to 1 after ~0.25s real time
            Assert.IsTrue(_player.OnHitReceived(new HitInfo { Damage = 1 }));
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "Player hit should pause Time.timeScale for 0.25s.");

            yield return new WaitForSecondsRealtime(0.32f);
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Time.timeScale should restore to 1 after 0.25s.");

            // Defeat enemy -> LEVEL COMPLETED window should appear
            enemyHealth.TakeDamage(2);
            Assert.IsTrue(flow.IsEndScreenVisible);
            Assert.AreEqual("LEVEL COMPLETED", flow.CurrentResultText);

            Object.Destroy(flowGo);
            Object.Destroy(panelGo);
            Object.Destroy(txtGo);
            Object.Destroy(btnGo);
        }
    }
}
