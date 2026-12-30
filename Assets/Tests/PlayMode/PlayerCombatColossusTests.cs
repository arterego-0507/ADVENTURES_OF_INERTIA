using System.Collections;
using System.Collections.Generic;
using AdventuresOfInertia.Arena;
using AdventuresOfInertia.Core;
using AdventuresOfInertia.Enemy;
using AdventuresOfInertia.Player;
using AdventuresOfInertia.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AdventuresOfInertia.Tests.PlayMode
{
    public class PlayerCombatColossusTests
    {
        private GameObject _arenaGo;
        private GameObject _playerGo;
        private GameObject _enemyGo;
        private GameObject _hudGo;
        private PlayerController _player;
        private EnemyController _enemy;
        private HealthComponent _enemyHealth;
        private RectTransform _enemyFillRect;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _arenaGo = new GameObject("Arena");
            var arena = _arenaGo.AddComponent<ArenaController>();
            var baseGo = new GameObject("BaseTiles");
            baseGo.transform.SetParent(_arenaGo.transform, false);
            var baseCol = baseGo.AddComponent<BoxCollider2D>();
            baseCol.offset = new Vector2(0f, -2.6f);
            baseCol.size = new Vector2(28f, 0.8f);

            var tiles = new List<ArenaTile>();
            for (int i = -6; i <= 6; i++)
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
            arena.SetTiles(tiles);

            _playerGo = new GameObject("Inertia");
            _playerGo.transform.position = new Vector3(1.1f, -1.9f, 0f);
            var pBox = _playerGo.AddComponent<BoxCollider2D>();
            pBox.size = new Vector2(0.55f, 1.25f);
            pBox.offset = new Vector2(0f, 0.625f);
            var hbGo = new GameObject("Hitbox");
            hbGo.transform.SetParent(_playerGo.transform, false);
            var hitbox = hbGo.AddComponent<PlayerHitbox>();
            _player = _playerGo.AddComponent<PlayerController>();
            _player.SetArenaController(arena);
            _player.SetHitbox(hitbox);

            _enemyGo = new GameObject("Colossus");
            _enemyGo.transform.position = new Vector3(2.8f, -1.9f, 0f);
            _enemyGo.transform.localScale = new Vector3(GameConstants.ColossusHeightScale, GameConstants.ColossusHeightScale, 1f);
            var eBox = _enemyGo.AddComponent<BoxCollider2D>();
            eBox.size = new Vector2(0.46f, 0.56f);
            eBox.offset = new Vector2(0f, 0.58f);
            var eCirc = _enemyGo.AddComponent<CircleCollider2D>();
            eCirc.radius = 0.14f;
            eCirc.offset = new Vector2(0f, 0.14f);

            _enemyHealth = _enemyGo.AddComponent<HealthComponent>();
            _enemyHealth.Configure(12);

            _enemy = _enemyGo.AddComponent<EnemyController>();
            _enemy.SetArenaController(arena);

            // Armoured Leg Zone (y = 0..0.32 local -> 0..1.44 world)
            var legZoneGo = new GameObject("ArmouredLegZone");
            legZoneGo.transform.SetParent(_enemyGo.transform, false);
            var legCol = legZoneGo.AddComponent<BoxCollider2D>();
            legCol.isTrigger = true;
            legCol.size = new Vector2(0.55f, 0.30f);
            legCol.offset = new Vector2(0f, 0.15f);
            var legZone = legZoneGo.AddComponent<EnemyHitZone>();
            legZone.Configure(HitZoneType.Armoured, _enemyHealth, _enemy);

            // Vulnerable Upper-Body Zone (y = 0.34..0.85 local -> 1.53..3.82 world)
            var upperZoneGo = new GameObject("VulnerableUpperZone");
            upperZoneGo.transform.SetParent(_enemyGo.transform, false);
            var upperCol = upperZoneGo.AddComponent<BoxCollider2D>();
            upperCol.isTrigger = true;
            upperCol.size = new Vector2(0.55f, 0.50f);
            upperCol.offset = new Vector2(0f, 0.58f);
            var upperZone = upperZoneGo.AddComponent<EnemyHitZone>();
            upperZone.Configure(HitZoneType.Vulnerable, _enemyHealth, _enemy);

            // HUD HealthBar
            _hudGo = new GameObject("TestHUD");
            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(_hudGo.transform, false);
            _enemyFillRect = fillGo.GetComponent<RectTransform>();
            var bar = _hudGo.AddComponent<HealthBarUI>();
            bar.Bind(_enemyHealth, _enemyFillRect, fillGo.GetComponent<Image>());

            for (int i = 0; i < 15; i++)
                yield return new WaitForFixedUpdate();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_playerGo != null) Object.Destroy(_playerGo);
            if (_enemyGo != null) Object.Destroy(_enemyGo);
            if (_arenaGo != null) Object.Destroy(_arenaGo);
            if (_hudGo != null) Object.Destroy(_hudGo);
            yield return null;
        }

        [UnityTest]
        public IEnumerator GroundedAttack_OnArmouredLegs_DealsZeroDamage()
        {
            int startHp = _enemyHealth.CurrentHealth;
            _player.SetManualInput(1f, false);
            yield return new WaitForFixedUpdate();

            _player.RequestAttack();
            for (int i = 0; i < 16; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(startHp, _enemyHealth.CurrentHealth, "Grounded slash on armoured legs must deal 0 damage.");
            Assert.AreEqual(1f, _enemyFillRect.anchorMax.x, 0.001f);
        }

        [UnityTest]
        public IEnumerator JumpAirAttack_OnVulnerableUpperBody_DamagesColossusAndUpdatesHealthBar()
        {
            int startHp = _enemyHealth.CurrentHealth;
            _player.SetManualInput(0.5f, false);
            _player.RequestJump();
            for (int i = 0; i < 10; i++)
                yield return new WaitForFixedUpdate();

            _player.RequestAttack();
            for (int i = 0; i < 14; i++)
                yield return new WaitForFixedUpdate();

            Assert.Less(_enemyHealth.CurrentHealth, startHp, "Air attack on upper body should reduce Colossus health.");
            Assert.Less(_enemyFillRect.anchorMax.x, 1f, "Colossus HealthBarUI fill should shrink on damage.");
        }
    }
}
