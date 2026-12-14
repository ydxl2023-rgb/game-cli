using System.Collections.Generic;
using Oathx.Core;
using UnityEngine;

namespace Oathx.Battle.Render
{
    /// <summary>Scene-owned cache of reusable visual prefabs and their transient mounts.</summary>
    public sealed class EffectPool : XSimpleSingleton<EffectPool>
    {
        /// <summary>Maximum retained clones per prefab.</summary>
        private const int capacity = 16;

        /// <summary>Cached components and authored playback defaults.</summary>
        private sealed class Entry
        {
            public GameObject prefab;
            public GameObject instance;
            public ParticleSystem[] particles;
            public bool[] loops;
            public TrailRenderer[] trails;
            public AudioSource[] audio;
            public LegacyEffectTransform[] motions;
        }

        /// <summary>Idle clones indexed by the actual source asset.</summary>
        private readonly Dictionary<GameObject, Stack<Entry>> idle = new Dictionary<GameObject, Stack<Entry>>();

        /// <summary>Only live leases may be recycled.</summary>
        private readonly Dictionary<GameObject, Entry> active = new Dictionary<GameObject, Entry>();

        /// <summary>Inactive staging parent prevents effects starting before placement.</summary>
        private Transform storage;

        /// <summary>Reusable presentation mount prototype.</summary>
        private GameObject mount;

        /// <summary>Reusable sound source prototype.</summary>
        private GameObject sound;

        /// <summary>Prepare an inactive hierarchy for cold creation and storage.</summary>
        private Transform GetStorage()
        {
            if (!storage)
            {
                storage = new GameObject("EffectPool").transform;
                storage.gameObject.SetActive(false);
            }

            return storage;
        }

        /// <summary>Prepare simultaneous uses of a common effect before gameplay.</summary>
        public void Warm(GameObject prefab, int count)
        {
            if (!idle.TryGetValue(prefab, out var available))
            {
                available = new Stack<Entry>();
                idle.Add(prefab, available);
            }

            while (available.Count < Mathf.Min(count, capacity))
                available.Push(Create(prefab));
        }

        /// <summary>Acquire an inactive wrapper or audio source.</summary>
        public GameObject RentRoot(Transform parent, bool audio = false)
        {
            if (!mount)
            {
                mount = new GameObject("BattleVisual");
                mount.transform.SetParent(GetStorage(), false);
                sound = new GameObject("BattleSound");
                sound.transform.SetParent(storage, false);
                sound.AddComponent<AudioSource>().playOnAwake = false;
            }

            return Rent(audio ? sound : mount, parent);
        }

        /// <summary>Acquire an inactive instance. Activate after placing it at its mount.</summary>
        public GameObject Rent(GameObject prefab, Transform parent)
        {
            if (!idle.TryGetValue(prefab, out var available))
            {
                available = new Stack<Entry>();
                idle.Add(prefab, available);
            }

            var entry = available.Count == 0 ? Create(prefab) : available.Pop();
            var instance = entry.instance;
            var source = prefab.transform;
            instance.transform.SetParent(parent, false);
            instance.transform.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
            instance.transform.localScale = source.localScale;
            active.Add(instance, entry);

            return instance;
        }

        /// <summary>Mount a prepared prefab beneath an inactive visual wrapper.</summary>
        public GameObject Attach(GameObject prefab, Transform parent)
        {
            var instance = Rent(prefab, parent);
            instance.SetActive(true);

            return instance;
        }

        /// <summary>Prepare legacy components only once per clone.</summary>
        private Entry Create(GameObject prefab)
        {
            var instance = Object.Instantiate(prefab, GetStorage(), false);
            instance.SetActive(false);
            BattlePresentation.PrepareInstance(instance);
            var entry = new Entry
            {
                prefab = prefab,
                instance = instance,
                particles = instance.GetComponentsInChildren<ParticleSystem>(true),
                audio = instance.GetComponentsInChildren<AudioSource>(true),
                trails = instance.GetComponentsInChildren<TrailRenderer>(true),
                motions = instance.GetComponentsInChildren<LegacyEffectTransform>(true)
            };

            entry.loops = new bool[entry.particles.Length];
            for (int i = 0; i < entry.particles.Length; i++)
            {
                var main = entry.particles[i].main;
                entry.loops[i] = main.loop;
                if (main.stopAction == ParticleSystemStopAction.Destroy)
                    main.stopAction = ParticleSystemStopAction.None;
            }

            foreach (var trail in entry.trails)
                trail.autodestruct = false;

            foreach (var motion in entry.motions)
                motion.PrepareLease();

            return entry;
        }

        /// <summary>Return a visual wrapper and its independently leased children.</summary>
        public void ReleaseRoot(GameObject root)
        {
            if (!root)
                return;

            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Release(root.transform.GetChild(i).gameObject);

            Release(root);
        }

        /// <summary>Stop all playback and detach from the previous actor before reuse.</summary>
        public bool Release(GameObject instance)
        {
            if (!instance || !active.TryGetValue(instance, out var entry))
                return false;

            active.Remove(instance);
            var available = idle[entry.prefab];
            instance.SetActive(false);
            if (available.Count >= capacity)
            {
                Object.Destroy(instance);

                return true;
            }

            instance.transform.SetParent(GetStorage(), false);
            foreach (var motion in entry.motions)
                motion.ResetLease();

            for (int i = 0; i < entry.particles.Length; i++)
            {
                var particle = entry.particles[i];
                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = particle.main;
                main.loop = entry.loops[i];
            }

            foreach (var trail in entry.trails)
                trail.Clear();

            foreach (var audio in entry.audio)
            {
                audio.Stop();
                if (entry.prefab == sound)
                    audio.clip = null;
            }

            available.Push(entry);

            return true;
        }

        /// <summary>Release all cached objects and asset references on scene teardown.</summary>
        public void Clear()
        {
            foreach (var instance in active.Keys)
            {
                if (instance)
                    Object.Destroy(instance);
            }

            active.Clear();
            idle.Clear();
            if (storage)
                Object.Destroy(storage.gameObject);

            storage = null;
            mount = null;
            sound = null;
        }
    }
}
