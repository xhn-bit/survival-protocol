using System;
using System.Collections.Generic;
using RGame.Framework;
using UnityEngine;
using UnityEngine.Events;

namespace RGame.RoguelikeKit
{
    public class TimerData
    {
        public float Timer;
        public FloatWrapper EndTime;
        public UnityAction Callback;
        
        public TimerData(FloatWrapper endTime, UnityAction callback)
        {
            EndTime = endTime;
            Callback = callback;
        }
    }
    
    public class TimeStepManager : MonoBehaviour
    {
        [SerializeField] private VoidEventChannelSO mFixedUpdateChannel;
        [SerializeField] private AddTimerChannel _addTimerChannel;
        
        private List<TimerData> _activeTimers = new List<TimerData>();

        private void OnEnable()
        {
            _addTimerChannel.RegisterListener(AddTimer);
            _addTimerChannel.TimerCancelled += CancelTimer;
        }

        private void OnDisable()
        {
            _addTimerChannel.UnregisterListener(AddTimer);
            _addTimerChannel.TimerCancelled -= CancelTimer;
        }
        
        private void FixedUpdate()
        {
            mFixedUpdateChannel.RaiseEvent();

            for (int i = 0; i < _activeTimers.Count; i++)
            {
                var timer = _activeTimers[i];
                if (timer.Callback == null || !timer.EndTime)
                {
                    _activeTimers.RemoveAt(i--);
                    continue;
                }

                timer.Timer += Time.fixedDeltaTime;
                if (timer.Timer > timer.EndTime.Value)
                {
                    timer.Timer -= timer.EndTime.Value;
                    timer.Callback.Invoke();
                }
            }
        }

        private void CancelTimer(FloatWrapper interval)
        {
            foreach (var timer in _activeTimers)
            {
                if (timer.EndTime == interval)
                    timer.Callback = null;
            }
        }
        
        private void AddTimer(FloatWrapper endTime, UnityAction callback)
        {
            _activeTimers.Add(new TimerData(endTime, callback));
        }
    }
}
