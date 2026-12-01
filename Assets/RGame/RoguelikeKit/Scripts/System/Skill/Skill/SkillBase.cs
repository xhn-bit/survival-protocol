using DG.Tweening;
using RGame.CommonStat;
using RGame.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace RGame.RoguelikeKit
{
    public class SkillBase : MonoBehaviour, IPoolR
    {
        [SerializeField] protected AddBuffEvent _addBuffEvent;
        [SerializeField] protected BaseBuff _baseBuff;
        
        public UnityAction<SkillBase> OnDeath { get; set; }
        
        public string Key { get; set; }
        internal Tween ReturnTween { private get; set; }

        private Vector3 restingScale;
        private SpriteRenderer spriteRenderer;
        private Color restingColor;

        private void Awake()
        {
            restingScale = transform.localScale;
            spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
            if (spriteRenderer)
                restingColor = spriteRenderer.color;
        }

        public void Request()
        {
            SkillRequest();
        }

        public void Return()
        {
            OnDeath = null;
            var tween = ReturnTween;
            ReturnTween = null;
            tween?.Kill();
            transform.localScale = restingScale;
            if (spriteRenderer)
                spriteRenderer.color = restingColor;
        }
        
        public virtual void SkillRequest(){}

        protected void Attack(BaseEnemy meleeEnemy)
        {
            if (_addBuffEvent != null && _baseBuff != null)
            {
                _addBuffEvent.RaiseEvent(meleeEnemy, _baseBuff);
            }
        }
    }
}
