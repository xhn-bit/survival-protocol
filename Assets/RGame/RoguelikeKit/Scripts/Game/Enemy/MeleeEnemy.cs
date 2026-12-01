#region

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RGame.CommonStat;
using RGame.Framework;
using UnityEngine;
using UnityEngine.Events;

#endregion

namespace RGame.RoguelikeKit
{
    /// <summary>
    /// Enemy that engages in melee attacks by chasing the player continuously.
    /// Enhanced with instant teleport mechanics when too far from player.
    /// </summary>
    public class MeleeEnemy : BaseEnemy
    {
        [Header("Teleport Settings")]
        [SerializeField] private float teleportCooldown = 5f;
        private float teleportArcAngle = 90f;
        
        private const float TELEPORT_DISTANCE = 20f;
        private const float TRIGGER_DISTANCE = 20f;
        
        private float _teleportCooldownTimer = 5f;
        private CrowdSeparation crowd;
        private int originalBodyLayer = -1;
        private int movementPhase;
        private double? lastCrowdMove;

        internal Vector2 CrowdSteering { get; set; }
        internal bool CanUseCrowdSteering => isActiveAndEnabled && !IsDying && MyRigidbody2D.simulated;

        internal void UseCrowdLayer(int bodyLayer, CrowdSeparation separation, bool contactDrivenWeapon = false)
        {
            if (originalBodyLayer >= 0 || MyRigidbody2D.gameObject.layer != LayerMask.NameToLayer("Enemy"))
                return;

            originalBodyLayer = MyRigidbody2D.gameObject.layer;
            MyRigidbody2D.gameObject.layer = bodyLayer;
            crowd = separation;
            if (crowd)
                movementPhase = crowd.Register(this);
            if (contactDrivenWeapon && MyWeapon is EnemyMeleeWeapon weapon)
                weapon.UseContactTicks(this);
        }

        public override void Return()
        {
            LeaveCrowd();
            base.Return();
        }

        protected override void OnDestroy()
        {
            LeaveCrowd();
            base.OnDestroy();
        }

        private void LeaveCrowd()
        {
            if (crowd)
                crowd.Unregister(this);
            if (MyWeapon is EnemyMeleeWeapon weapon && weapon)
                weapon.UseContactTicks(null);
            crowd = null;
            lastCrowdMove = null;
            CrowdSteering = Vector2.zero;
            if (originalBodyLayer >= 0 && MyRigidbody2D)
                MyRigidbody2D.gameObject.layer = originalBodyLayer;
            originalBodyLayer = -1;
        }
        
        protected override void FixedUpdate()
        {
            if (!crowd || !crowd.DrivesMovement)
                base.FixedUpdate();
        }

        protected override void Move()
        {
            Vector3 playerPosition = _playerTransform.position;
            AdvanceMovement(playerPosition, playerPosition - EnemyTransform.position,
                _globalConfig.GlobalPlayer, Time.fixedDeltaTime, skipUnchangedScale: false);
        }

        internal bool MoveByCrowd(Player player, Vector3 playerPosition, double now, float fixedDelta,
            int activePhase, bool stagger)
        {
            if (!CanUseCrowdSteering || StatRuntime == null)
            {
                lastCrowdMove = null;
                return false;
            }

            Vector3 delta = playerPosition - EnemyTransform.position;
            if (stagger && lastCrowdMove.HasValue && movementPhase != activePhase &&
                delta.sqrMagnitude > CrowdSeparation.NearMovementRadiusSquared)
                return false;

            float elapsed = lastCrowdMove.HasValue ? (float)(now - lastCrowdMove.Value) : fixedDelta;
            lastCrowdMove = now;
            AdvanceMovement(playerPosition, delta, player, elapsed, skipUnchangedScale: true);
            return true;
        }

        private void AdvanceMovement(Vector3 playerPosition, Vector3 delta, Player player, float elapsed,
            bool skipUnchangedScale)
        {
            if (_teleportCooldownTimer > 0f)
                _teleportCooldownTimer -= elapsed;

            if (_teleportCooldownTimer <= 0f && delta.sqrMagnitude > TRIGGER_DISTANCE * TRIGGER_DISTANCE)
            {
                TeleportToPlayer(playerPosition, player.MoveDirection);
                _teleportCooldownTimer = teleportCooldown;
                return;
            }

            Vector3 direction = delta.normalized;
            float speed = StatRuntime.GetValue("Speed") * _globalConfig.MoveSpeedBalanceFactor;

            Vector2 movement = direction;
            if (crowd)
                movement = Vector2.ClampMagnitude(movement + CrowdSteering, 1f);
            MyRigidbody2D.linearVelocity = movement * speed;
            
            if (direction.x == 0f) return;
            Vector3 scale = EnemyTransform.localScale;
            float horizontalScale = Mathf.Sign(direction.x) * Mathf.Abs(scale.x);
            if (!skipUnchangedScale || horizontalScale != scale.x || scale.z != 1f)
                EnemyTransform.localScale = new Vector3(horizontalScale, scale.y, 1f);
        }
        
        private void TeleportToPlayer(Vector3 playerPosition, Vector2 playerMoveDirection)
        {
            // If player is not moving, use random direction
            if (playerMoveDirection.magnitude < 0.1f)
            {
                float randomAngle = UnityEngine.Random.Range(0f, 360f);
                playerMoveDirection = new Vector2(Mathf.Cos(randomAngle * Mathf.Deg2Rad), 
                                                 Mathf.Sin(randomAngle * Mathf.Deg2Rad));
            }
            else
            {
                playerMoveDirection = playerMoveDirection.normalized;
            }
            
            // Add random angle variation within the arc
            float randomAngleOffset = UnityEngine.Random.Range(-teleportArcAngle / 2f, teleportArcAngle / 2f);
            float baseAngle = Mathf.Atan2(playerMoveDirection.y, playerMoveDirection.x) * Mathf.Rad2Deg;
            float finalAngle = (baseAngle + randomAngleOffset) * Mathf.Deg2Rad;
            
            // Calculate final teleport direction (same direction as player movement)
            Vector2 teleportDirection = new Vector2(Mathf.Cos(finalAngle), Mathf.Sin(finalAngle));
            
            // Calculate teleport position (in front of player movement)
            Vector3 teleportPosition = playerPosition + (Vector3)(teleportDirection * TELEPORT_DISTANCE);
            
            // Apply teleport
            EnemyTransform.position = teleportPosition;
            
            // Optional: Add teleport effect here
            OnTeleport(teleportPosition);
        }
        
        /// <summary>
        /// Called when enemy teleports. Override this to add visual/audio effects.
        /// </summary>
        /// <param name="teleportPosition">The position enemy teleported to</param>
        protected virtual void OnTeleport(Vector3 teleportPosition)
        {
            // Override in derived classes to add teleport effects
            // Example: spawn particles, play sound, etc.
        }
    }
}
