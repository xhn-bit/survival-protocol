using System;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    public sealed class LockdownEnemy : BaseEnemy
    {
        public enum Pattern { Pulse, Targeted, Dual }
        private enum AttackState { Pursuit, Warning, Recovery }

        [Serializable]
        public struct AttackPhase
        {
            [Range(0f, 1f)] public float StartsAtHealth;
            public Pattern Attack;
            [Min(0.1f)] public float Radius;
            [Min(0.1f)] public float WarningSeconds;
            [Min(0f)] public float ApproachSeconds;
            [Min(0)] public int Damage;
        }

        private const int RingSegments = 64;
        private const float RecoverySeconds = 0.5f;
        private const float ImpactFlashSeconds = 0.16f;
        private static readonly Color WarningColor = new Color32(255, 174, 67, 255);
        private static readonly Color ImpactColor = new Color32(255, 75, 86, 255);

        [SerializeField] private string displayName;
        [SerializeField] private AttackPhase[] phases;
        [SerializeField] private Material warningMaterial;

        private LineRenderer primaryRing;
        private LineRenderer secondaryRing;
        private PlayerHit playerHit;
        private Collider2D playerHitbox;
        private AttackState state;
        private AttackPhase selectedAttack;
        private Vector2 primaryCenter;
        private Vector2 secondaryCenter;
        private float remaining;

        internal string DisplayName => displayName;
        internal int Phase { get; private set; }
        internal int PhaseCount => phases.Length;
        internal float HealthFraction => SpawnMaxHealth > 0
            ? Mathf.Clamp01((float)StatRuntime.GetValue("HP") / SpawnMaxHealth) : 1f;
        internal string Warning => state == AttackState.Warning ? selectedAttack.Attack switch
        {
            Pattern.Pulse => "近身脉冲 · 离开预警圈",
            Pattern.Targeted => "落点锁定 · 保持移动",
            _ => "双重脉冲 · 离开两个预警圈"
        } : string.Empty;

        protected override void Awake()
        {
            base.Awake();
            primaryRing = CreateRing("Attack ring");
            if (Array.Exists(phases, phase => phase.Attack == Pattern.Dual))
                secondaryRing = CreateRing("Target ring");
        }

        public override void Request()
        {
            state = AttackState.Pursuit;
            Phase = 0;
            remaining = phases[0].ApproachSeconds;
            var player = _globalConfig.GlobalPlayer;
            playerHit = player ? player.GetComponentInChildren<PlayerHit>() : null;
            playerHitbox = playerHit ? playerHit.GetComponent<Collider2D>() : null;
        }

        public override void Return()
        {
            HideRings();
            playerHit = null;
            playerHitbox = null;
            base.Return();
        }

        protected override void FixedUpdate()
        {
            if (IsDying)
            {
                HideRings();
                return;
            }
            base.FixedUpdate();
        }

        protected override void Move()
        {
            while (Phase + 1 < phases.Length && HealthFraction <= phases[Phase + 1].StartsAtHealth)
                Phase++;

            remaining -= Time.fixedDeltaTime;
            switch (state)
            {
                case AttackState.Pursuit:
                    Vector2 delta = _playerTransform.position - EnemyTransform.position;
                    var phase = phases[Phase];
                    MyRigidbody2D.linearVelocity = delta.sqrMagnitude > 1.2f * 1.2f
                        ? delta.normalized * (StatRuntime.GetValue("Speed") * _globalConfig.MoveSpeedBalanceFactor)
                        : Vector2.zero;
                    float attackRange = phase.Attack == Pattern.Pulse ? phase.Radius : 6f;
                    if (remaining <= 0f && delta.sqrMagnitude <= attackRange * attackRange)
                        BeginWarning(phase);
                    break;
                case AttackState.Warning:
                    if (remaining <= 0f)
                        Strike();
                    break;
                case AttackState.Recovery:
                    if (remaining <= RecoverySeconds - ImpactFlashSeconds)
                        HideRings();
                    if (remaining <= 0f)
                    {
                        state = AttackState.Pursuit;
                        remaining = phases[Phase].ApproachSeconds;
                    }
                    break;
            }
        }

        private void BeginWarning(AttackPhase phase)
        {
            MyRigidbody2D.linearVelocity = Vector2.zero;
            Vector2 playerCenter = playerHitbox
                ? playerHitbox.transform.TransformPoint(playerHitbox.offset) : _playerTransform.position;
            primaryCenter = phase.Attack == Pattern.Targeted ? playerCenter : (Vector2)EnemyTransform.position;
            secondaryCenter = playerCenter;
            selectedAttack = phase;
            state = AttackState.Warning;
            remaining = phase.WarningSeconds;
            ShowRing(primaryRing, primaryCenter, phase.Radius);
            if (phase.Attack == Pattern.Dual)
                ShowRing(secondaryRing, secondaryCenter, phase.Radius);
        }

        private void Strike()
        {
            state = AttackState.Recovery;
            remaining = RecoverySeconds;
            primaryRing.startColor = primaryRing.endColor = ImpactColor;
            if (selectedAttack.Attack == Pattern.Dual)
                secondaryRing.startColor = secondaryRing.endColor = ImpactColor;

            float radiusSquared = selectedAttack.Radius * selectedAttack.Radius;
            if (playerHit && playerHitbox && playerHitbox.isActiveAndEnabled &&
                (TouchesRing(primaryCenter, radiusSquared) ||
                 (selectedAttack.Attack == Pattern.Dual && TouchesRing(secondaryCenter, radiusSquared))))
                playerHit.OnHit(selectedAttack.Damage + EnemySpawnScaling.Bonus(selectedAttack.Damage, SpawnAttackBonusPercent));
        }

        private bool TouchesRing(Vector2 center, float radiusSquared) =>
            (playerHitbox.ClosestPoint(center) - center).sqrMagnitude <= radiusSquared;

        private LineRenderer CreateRing(string ringName)
        {
            var ring = new GameObject(ringName).AddComponent<LineRenderer>();
            ring.transform.SetParent(transform, false);
            ring.sharedMaterial = warningMaterial;
            ring.useWorldSpace = true;
            ring.loop = true;
            ring.positionCount = RingSegments;
            ring.widthMultiplier = 0.09f;
            ring.sortingOrder = 120;
            ring.enabled = false;
            return ring;
        }

        private static void ShowRing(LineRenderer ring, Vector2 center, float radius)
        {
            ring.startColor = ring.endColor = WarningColor;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = 2f * Mathf.PI * i / RingSegments;
                ring.SetPosition(i, new Vector3(center.x + Mathf.Cos(angle) * radius,
                    center.y + Mathf.Sin(angle) * radius, 0f));
            }
            ring.enabled = true;
        }

        private void HideRings()
        {
            if (primaryRing.enabled)
                primaryRing.enabled = false;
            if (secondaryRing && secondaryRing.enabled)
                secondaryRing.enabled = false;
        }
    }
}
