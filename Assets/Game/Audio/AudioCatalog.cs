using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Audio
{
    [Serializable]
    public sealed class AudioCueDefinition
    {
        [SerializeField] private AudioCueId id;
        [SerializeField] private string sourceId;
        [SerializeField] private string displayName;
        [SerializeField] private AudioCueCategory category;
        [SerializeField] private AudioClip[] clips;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField] private bool loop;
        [SerializeField, Min(0f)] private float minimumInterval;
        [SerializeField, Range(0f, 1f)] private float spatialBlend;

        public AudioCueId Id => id;
        public string SourceId => sourceId;
        public string DisplayName => displayName;
        public AudioCueCategory Category => category;
        public IReadOnlyList<AudioClip> Clips => clips;
        public float Volume => volume;
        public bool Loop => loop;
        public float MinimumInterval => minimumInterval;
        public float SpatialBlend => spatialBlend;

        public AudioClip GetRandomClip()
        {
            if (clips == null || clips.Length == 0)
            {
                return null;
            }

            return clips[UnityEngine.Random.Range(0, clips.Length)];
        }
    }

    [CreateAssetMenu(
        fileName = "AudioCatalog",
        menuName = "Tick Tock Cat/音频/音频目录")]
    public sealed class AudioCatalog : ScriptableObject
    {
        [SerializeField] private List<AudioCueDefinition> cues =
            new List<AudioCueDefinition>();

        private Dictionary<AudioCueId, AudioCueDefinition> lookup;

        public bool TryGet(AudioCueId id, out AudioCueDefinition cue)
        {
            EnsureLookup();
            return lookup.TryGetValue(id, out cue);
        }

        private void OnEnable()
        {
            lookup = null;
        }

        private void EnsureLookup()
        {
            if (lookup != null)
            {
                return;
            }

            lookup = new Dictionary<AudioCueId, AudioCueDefinition>();
            foreach (AudioCueDefinition cue in cues)
            {
                if (cue != null)
                {
                    lookup[cue.Id] = cue;
                }
            }
        }
    }
}
