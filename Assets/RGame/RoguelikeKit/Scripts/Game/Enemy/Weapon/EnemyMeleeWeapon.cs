using Unity.Profiling;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    /// <summary>
    /// Melee weapon that directly applies damage to the player.
    /// </summary>
    public class EnemyMeleeWeapon : BaseEnemyWeapon
    {
        internal const string UpdateMarkerName = "SurvivalProtocol.MeleeWeaponUpdate";
        internal static readonly ProfilerMarker UpdateMarker = new(UpdateMarkerName);

        private BaseEnemy contactOwner;
        private Collider2D playerContact;
        private double lastContactTick;

        internal void UseContactTicks(BaseEnemy owner)
        {
            if (contactOwner == owner || (owner && !enabled))
                return;

            if (!owner)
                AdvanceCooldown((float)(Time.fixedTimeAsDouble - lastContactTick));
            contactOwner = owner;
            lastContactTick = Time.fixedTimeAsDouble;
            ClearContact();
            enabled = !owner;
        }

        protected override void FixedUpdate()
        {
            using var sample = UpdateMarker.Auto();
            if (!contactOwner)
            {
                base.FixedUpdate();
                return;
            }

            double now = Time.fixedTimeAsDouble;
            float elapsed = (float)(now - lastContactTick);
            lastContactTick = now;
            if (!playerContact || !playerContact.isActiveAndEnabled || !_playerHit)
            {
                AdvanceCooldown(elapsed);
                ClearContact();
                enabled = false;
                return;
            }

            TickAttack(elapsed);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (contactOwner)
                TryBindContact(other);
            else if (other.CompareTag("PlayerHit"))
                _isPlayerInRange = true;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (contactOwner && !playerContact)
                TryBindContact(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (contactOwner)
            {
                if (playerContact == other)
                {
                    ClearContact();
                    enabled = false;
                }
            }
            else if (other.CompareTag("PlayerHit"))
                _isPlayerInRange = false;
        }

        private void TryBindContact(Collider2D other)
        {
            if (playerContact || !other.CompareTag("PlayerHit") ||
                !other.TryGetComponent<PlayerHit>(out var player))
                return;

            playerContact = other;
            _playerHit = player;
            _isPlayerInRange = true;
            enabled = true;
        }

        private void OnDisable() => ClearContact();

        private void ClearContact()
        {
            playerContact = null;
            _playerHit = null;
            _isPlayerInRange = false;
        }

        protected override void PerformAttack()
        {
            if (_playerHit)
                _playerHit.OnHit(_stat.GetValue("Attack"));
        }
    }
}
