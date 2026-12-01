using System;
using System.Collections.Generic;
using RGame.CommonStat;
using RGame.Framework;
using Unity.VisualScripting;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Events;

namespace RGame.RoguelikeKit
{
    /// <summary>
    /// Base class for enemies: handles stat initialization, movement, death, drops, and pooling.
    /// </summary>
    public abstract class BaseEnemy : MonoBehaviour, IPoolR
    {
        public const string UpdateMarkerName = "SurvivalProtocol.EnemyMovement";
        internal static readonly ProfilerMarker UpdateMarker = new ProfilerMarker(UpdateMarkerName);

        [SerializeField] protected GlobalConfigSO _globalConfig;
        [SerializeField] private ValueConfigSO _valueConfig;
        [SerializeField] protected PoolRuntimeSO _poolRuntime;
        [SerializeField] private List<string> _dropKeys;

        public Rigidbody2D MyRigidbody2D { get; private set; }
        public SpriteRenderer MySpriteRenderer { get; private set; }
        public EnemyHit MyHit { get; private set; }
        public BaseEnemyWeapon MyWeapon { get; private set; }
        internal Transform EnemyTransform { get; private set; }
        public UnityAction<BaseEnemy> OnDeath { get; set; }
        public event UnityAction<BaseEnemy> DespawnRequested;
        public CommonStatRuntimeSO StatRuntime => _stat;
        public string Key { get; set; }

        private CommonStatRuntimeSO _stat;
        protected Transform _playerTransform;
        private bool _isDead;
        protected bool IsDying => _isDead;
        internal bool IsTargetable => isActiveAndEnabled && !IsDying && MyHit && MyHit.CanReceiveHit;
        private int MaxHP;
        protected int SpawnMaxHealth => MaxHP;
        protected int SpawnAttackBonusPercent => spawnScaling.Attack;
        private EnemySpawnScaling spawnScaling;
        private int bonusHealth;
        private int bonusAttack;
        private int bonusSpeed;
        private bool relocatedHitSensor;
        private bool relocatedWeaponSensor;
        
        protected virtual void Awake()
        {
            EnemyTransform = transform;
            MyRigidbody2D = GetComponentInChildren<Rigidbody2D>();
            MySpriteRenderer = GetComponentInChildren<SpriteRenderer>();
            MyHit = GetComponentInChildren<EnemyHit>();
            MyWeapon = GetComponentInChildren<BaseEnemyWeapon>();
        }

        protected virtual void Start()
        {
            _stat = ScriptableObject.CreateInstance<CommonStatRuntimeSO>();
            _stat.SetValueConfigSO(_valueConfig);

            MyWeapon?.SetStat(_stat);
            MyHit?.SetStat(_stat);

            if (MyHit != null)
            {
                MyHit.OnDeath += HandleDeath;
                MyHit.OnDeathEnd += HandleDeathEnd;
            }

            MaxHP = _stat.GetValue("HP");
            if (spawnScaling.HasBonus)
                ApplySpawnScaling();
        }

        internal void ConfigureSpawnScaling(EnemySpawnScaling scaling)
        {
            spawnScaling = scaling;
            if (_stat != null)
                ApplySpawnScaling();
        }

        private void ApplySpawnScaling()
        {
            bonusHealth = EnemySpawnScaling.Bonus(MaxHP, spawnScaling.Health);
            if (bonusHealth != 0)
            {
                _stat.ModifyValue("HP", bonusHealth, true);
                _stat.ModifyValue("HP", bonusHealth);
                MaxHP += bonusHealth;
            }

            bonusAttack = ApplyStatBonus("Attack", spawnScaling.Attack);
            bonusSpeed = ApplyStatBonus("Speed", spawnScaling.Speed);
        }

        private int ApplyStatBonus(string statName, int percent)
        {
            if (percent == 0 || !_stat.RuntimeValues.TryGetValue(statName, out var stat))
                return 0;
            int bonus = EnemySpawnScaling.Bonus(stat.GetCurrentValue(), percent);
            if (bonus != 0)
                _stat.ModifyValue(statName, bonus);
            return bonus;
        }

        private void OnEnable()
        {
           
        }

        protected virtual void OnDestroy()
        {
            if (MyHit != null)
            {
                MyHit.OnDeath -= HandleDeath;
                MyHit.OnDeathEnd -= HandleDeathEnd;
            }
        }

        protected virtual void FixedUpdate()
        {
            using var sample = UpdateMarker.Auto();
            if (_isDead) return;

            if (_playerTransform == null && _globalConfig.GlobalPlayer != null)
                _playerTransform = _globalConfig.GlobalPlayer.transform;
         
            if (_playerTransform != null)
                Move();
        }

        protected abstract void Move();

        private void HandleDeath()
        {
            _isDead = true;
            MyRigidbody2D.linearVelocity = Vector2.zero;

            foreach (var key in _dropKeys)
            {
                var drop = _poolRuntime.Request(key);
                drop.transform.position = transform.position;
            }
        }

        private void HandleDeathEnd()
        {
            _isDead = false;
            _globalConfig.CurrentGetKill++;
            _stat.ModifyValue("HP", MaxHP - _stat.GetValue("HP"));
            OnDeath?.Invoke(this);
        }

        protected void RequestDespawn()
        {
            if (DespawnRequested != null)
                DespawnRequested.Invoke(this);
            else
                _poolRuntime.Return(gameObject);
        }

        public virtual void Request() { }

        internal void SetSensorLayer(int layer)
        {
            relocatedHitSensor |= MoveDefaultSensor(MyHit, layer);
            relocatedWeaponSensor |= MoveDefaultSensor(MyWeapon, layer);
        }

        private static bool MoveDefaultSensor(MonoBehaviour sensor, int layer)
        {
            if (!sensor || sensor.gameObject.layer != 0 ||
                sensor.GetComponent<Collider2D>() is not { isTrigger: true })
                return false;

            sensor.gameObject.layer = layer;
            return true;
        }

        public virtual void Return()
        {
            if (relocatedHitSensor)
                MyHit.gameObject.layer = 0;
            if (relocatedWeaponSensor)
                MyWeapon.gameObject.layer = 0;
            relocatedHitSensor = relocatedWeaponSensor = false;

            _isDead = false;
            _playerTransform = null;
            MyRigidbody2D.linearVelocity = Vector2.zero;
            if (spawnScaling.HasBonus)
            {
                spawnScaling = default;
                if (_stat != null)
                {
                    if (bonusHealth != 0)
                    {
                        MaxHP -= bonusHealth;
                        _stat.ModifyValue("HP", -bonusHealth, true);
                    }
                    if (bonusAttack != 0)
                        _stat.ModifyValue("Attack", -bonusAttack);
                    if (bonusSpeed != 0)
                        _stat.ModifyValue("Speed", -bonusSpeed);
                }
                bonusHealth = bonusAttack = bonusSpeed = 0;
            }
            if (_stat != null && _stat.GetValue("HP") != MaxHP)
                _stat.ModifyValue("HP", MaxHP - _stat.GetValue("HP"));
        }
    }

}
