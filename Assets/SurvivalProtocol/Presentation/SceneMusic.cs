using RGame.Framework;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class SceneMusic : MonoBehaviour
    {
        [SerializeField] private SettingsSO settings;
        [SerializeField] private FloatEventChannelSO masterChanged;
        [SerializeField] private FloatEventChannelSO musicChanged;
        [SerializeField] private AudioClip background;
        [SerializeField] private AudioClip boss;

        private AudioSource source;

        private void Awake() => source = GetComponent<AudioSource>();

        private void OnEnable()
        {
            masterChanged.RegisterListener(ApplyVolume);
            musicChanged.RegisterListener(ApplyVolume);
            ApplyVolume(0f);
            Play(background);
        }

        private void OnDisable()
        {
            masterChanged.UnregisterListener(ApplyVolume);
            musicChanged.UnregisterListener(ApplyVolume);
            source.Stop();
        }

        private void ApplyVolume(float _) =>
            source.volume = 0.65f * Mathf.Clamp01(settings.MasterVolume) * Mathf.Clamp01(settings.MusicVolume);

        internal void PlayBoss() => Play(boss);
        internal void PlayBackground() => Play(background);

        private void Play(AudioClip clip)
        {
            if (!clip || (source.clip == clip && source.isPlaying))
                return;

            source.clip = clip;
            source.loop = true;
            source.Play();
        }
    }
}
