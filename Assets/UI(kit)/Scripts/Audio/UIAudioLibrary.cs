using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    [Serializable]
    public class UISoundEntry
    {
        public UISoundId soundId;
        public UIAudioCategory category;
        public AudioClip clip;

        [Range(0f, 1f)]
        public float defaultVolume = 0.85f;

        [Range(0f, 0.15f)]
        public float pitchVariance = 0.03f;

        [Tooltip("Intervalo mínimo (segundos) entre reproduções repetidas deste som.")]
        [Min(0f)]
        public float cooldownSeconds = 0.04f;

        [Tooltip("Máximo de instâncias simultâneas permitidas para este som.")]
        [Range(1, 4)]
        public int maxSimultaneousVoices = 2;
    }

    /// <summary>
    /// Biblioteca central de efeitos sonoros do UI Kit de MOLIMO.
    /// Permite adicionar, substituir ou remover clips diretamente no Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "UIAudioLibrary", menuName = "Molimo/Audio/UI Audio Library")]
    public class UIAudioLibrary : ScriptableObject
    {
        [SerializeField] private List<UISoundEntry> entries = new List<UISoundEntry>();

        private Dictionary<UISoundId, UISoundEntry> _lookup;

        public IReadOnlyList<UISoundEntry> Entries => entries;

        private void OnEnable()
        {
            RebuildLookup();
        }

        public void RebuildLookup()
        {
            _lookup = new Dictionary<UISoundId, UISoundEntry>(entries.Count);
            foreach (UISoundEntry entry in entries)
            {
                if (entry == null) continue;
                _lookup[entry.soundId] = entry;
            }
        }

        public bool TryGetEntry(UISoundId id, out UISoundEntry entry)
        {
            if (_lookup == null) RebuildLookup();
            return _lookup.TryGetValue(id, out entry);
        }

        public List<UISoundEntry> GetEntriesByCategory(UIAudioCategory category)
        {
            return entries.FindAll(e => e != null && e.category == category);
        }

        public void SetEntries(List<UISoundEntry> newEntries)
        {
            entries = newEntries ?? new List<UISoundEntry>();
            RebuildLookup();
        }
    }
}
