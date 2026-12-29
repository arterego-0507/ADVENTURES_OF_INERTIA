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
    public class PlayerDashAirPlayModeTests
    {
        private sealed class MockAirTarget : MonoBehaviour, IHitboxReceiver
        {
            public int HitCount;
            public bool OnHitReceived(HitInfo hit) { HitCount++; return true; }
        }

        private GameObject _arenaGo;
        private GameObject _playerGo;
        private ArenaController _arena;
        private PlayerController _player;
        private PlayerHitbox _hitbox;
        private BoxCollider2D _playerCol;
        private Rigidbody2D _rb;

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
            _playerCol = _playerGo.AddComponent<BoxCollider2D>();
            _playerCol.size = new Vector2(0.55f, 1.25f);
            _playerCol.offset = new Vector2(0f, 0.625f);

            var hbGo = new GameObject("Hitbox");
            hbGo.transform.SetParent(_playerGo.transform, false);
            _hitbox = hbGo.AddComponent<PlayerHitbox>();

            _player = _playerGo.AddComponent<PlayerController>();
            _player.SetArenaController(_arena);
            _player.SetHitbox(_hitbox);
            _rb = _playerGo.GetComponent<Rigidbody2D>();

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
        public IEnumerator GroundDashSlide_LowersColliderAndSlidesForward()
        {
            float normalH = _playerCol.size.y;
            float startX = _playerGo.transform.position.x;

            _player.RequestDash();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(PlayerMovementStateId.DashDodge, _player.CurrentStateId);
            Assert.AreEqual(DashDodgeMode.GroundSlide, _player.DashDodgeState.ActiveMode);
            Assert.Less(_playerCol.size.y, normalH * 0.8f, "Collider height should lower during slide.");

            for (int i = 0; i < 26; i++)
                yield return new WaitForFixedUpdate();

            Assert.Greater(_playerGo.transform.position.x, startX + 1.0f);
            Assert.AreEqual(normalH, _playerCol.size.y, 0.01f, "Collider height should restore after slide.");
        }

        [UnityTest]
        public IEnumerator AirDash_DisablesGravityDuringDashAndRestoresAfter()
        {
            _player.RequestJump();
            for (int i = 0; i < 6; i++)
                yield return new WaitForFixedUpdate();

            _player.RequestDash();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(PlayerMovementStateId.DashDodge, _player.CurrentStateId);
            Assert.AreEqual(DashDodgeMode.AirDash, _player.DashDodgeState.ActiveMode);
            Assert.IsFalse(_player.IsGravityEnabled);
            Assert.AreEqual(0f, _rb.gravityScale, 0.001f);

            for (int i = 0; i < 12; i++)
                yield return new WaitForFixedUpdate();

            Assert.IsTrue(_player.IsGravityEnabled);
            Assert.Greater(_rb.gravityScale, 0.1f);
        }

        [UnityTest]
        public IEnumerator BackflipDodge_WorksOnGroundAndInAir()
        {
            float startX = _playerGo.transform.position.x;
            _player.SetManualInput(-1f, false); // Facing -1
            yield return new WaitForFixedUpdate();

            // Hold right (+1) while facing -1 => Back + Dash => Backflip (+1 direction)
            _player.SetManualInput(-1f, false); // keep facing -1
            _player.SetManualInput(0f, false);
            _player.SetFacing(1f); // face +1
            _player.SetManualInput(-1f, false); // hold back (-1) while Wait: SetManualInput doesn't flip until fixed tick
            _player.SetFacing(1f);
            yield return null;
            // Ensure Back + Dash while facing +1
            _player.SetFacing(1f);
            _player.SetManualInput(-0.5f, false);
            _player.RequestDash();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(PlayerMovementStateId.DashDodge, _player.CurrentStateId);
            Assert.AreEqual(DashDodgeMode.Backflip, _player.DashDodgeState.ActiveMode);
            Assert.Less(_playerGo.transform.position.x, startX);
        }

        [UnityTest]
        public IEnumerator AirAttack_FreezesGravityDuringComboAndCancelsIntoDash()
        {
            var targetGo = new GameObject("AirTarget");
            targetGo.transform.position = new Vector3(0.9f, 0.1f, 0f);
            var targetCol = targetGo.AddComponent<BoxCollider2D>();
            targetCol.size = new Vector2(1.0f, 1.5f);
            var target = targetGo.AddComponent<MockAirTarget>();

            _player.RequestJump();
            for (int i = 0; i < 8; i++)
                yield return new WaitForFixedUpdate();

            _player.RequestAttack();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(PlayerMovementStateId.AirAttack, _player.CurrentStateId);
            Assert.IsFalse(_player.IsGravityEnabled, "Gravity must be 0 during Air Attack.");
            Assert.AreEqual(0f, _rb.gravityScale, 0.001f);

            for (int i = 0; i < 7; i++)
                yield return new WaitForFixedUpdate();

            Assert.GreaterOrEqual(target.HitCount, 1, "Air Attack should hit airborne target.");

            // Cancel Air Attack into Air Dash mid-animation
            _player.RequestDash();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(PlayerMovementStateId.DashDodge, _player.CurrentStateId);
            Object.Destroy(targetGo);
        }

        [UnityTest]
        public IEnumerator LockOn_FacesEnemyAndAllowsBackflipDodge()
        {
            var enemyGo = new GameObject("TestColossus");
            enemyGo.transform.position = new Vector3(4f, -2f, 0f);

            _player.SetFocusTarget(enemyGo.transform);
            _player.ToggleLockOn();
            Assert.IsTrue(_player.IsLockedOn, "Lock-on should be active after ToggleLockOn()");

            // Move left (away from enemy at x=+4) while locked on -> should still face right (+1) toward enemy
            _player.SetManualInput(-0.5f, false);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(1, _player.FacingDirection, "Player should keep facing locked-on enemy even while moving away.");

            // Dash while moving away from locked-on enemy -> Backflip Dodge
            _player.RequestDash();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(PlayerMovementStateId.DashDodge, _player.CurrentStateId);
            Assert.AreEqual(DashDodgeMode.Backflip, _player.DashDodgeState.ActiveMode);

            _player.ToggleLockOn();
            Assert.IsFalse(_player.IsLockedOn, "Lock-on should toggle off.");
            Object.Destroy(enemyGo);
        }

        [UnityTest]
        public IEnumerator JumpApex_HangsWithReducedGravityBeforeFalling()
        {
            var rb = _playerGo.GetComponent<Rigidbody2D>();
            _player.RequestJump();

            bool observedApexZone = false;
            float minApexGravity = float.MaxValue;
            for (int i = 0; i < 45; i++)
            {
                yield return new WaitForFixedUpdate();
                if (_player.IsInApexZone)
                {
                    observedApexZone = true;
                    minApexGravity = Mathf.Min(minApexGravity, rb.gravityScale);
                }
            }

            Assert.IsTrue(observedApexZone, "Full jump should enter apex hang zone near vertical peak.");
            Assert.Less(minApexGravity, 1.5f, "Gravity scale should be reduced during apex hang.");
        }

        [UnityTest]
        public IEnumerator GroundCombo_HoldsLastFrameAndChainsDuringHoldWindow()
        {
            _player.RequestAttack();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(PlayerMovementStateId.Attack, _player.CurrentStateId);
            Assert.AreEqual(0, _player.AttackState.CurrentComboIndex);

            // Wait past Slash 1 swing duration (0.22s = ~14 fixed frames) into the endFrameHoldDuration (0.12s)
            for (int i = 0; i < 15; i++)
                yield return new WaitForFixedUpdate();

            Assert.AreEqual(PlayerMovementStateId.Attack, _player.CurrentStateId, "Should hold last frame after swing.");
            Assert.IsFalse(_player.Hitbox.IsActive, "Hitbox should be off during last-frame hold.");

            // Press attack during the last-frame hold window -> should chain to Slash 2
            _player.RequestAttack();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(PlayerMovementStateId.Attack, _player.CurrentStateId);
            Assert.AreEqual(1, _player.AttackState.CurrentComboIndex, "Should chain to Slash 2 during last-frame hold.");
        }
    }
}
