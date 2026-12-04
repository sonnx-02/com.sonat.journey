using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sonat.Core.Services;
using UnityEngine;
#if SONAT_ADDRESSABLES
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

namespace Sonat.Journey.UI
{
    /// <summary>
    /// The package's art loader: Addressables when the project has them (the address is the Addressables key), else
    /// <see cref="Resources"/> (the address is a Resources path). A missing address logs once and gives null, so a view
    /// keeps its placeholder.
    /// </summary>
    [Service(typeof(IJourneyArtProvider))]
    public class JourneyArtProvider : IJourneyArtProvider
    {
        private const string LogPrefix = "[Sonat.Journey.UI]";

        private readonly HashSet<string> m_Missing = new HashSet<string>(StringComparer.Ordinal);
#if SONAT_ADDRESSABLES
        // One handle per load: the same sprite loaded twice (a map card and a popup card) is released twice.
        private readonly Dictionary<Sprite, List<AsyncOperationHandle<Sprite>>> m_Handles =
            new Dictionary<Sprite, List<AsyncOperationHandle<Sprite>>>();
#endif

        public virtual void Init() { }

        public virtual void Dispose()
        {
#if SONAT_ADDRESSABLES
            foreach (var handles in m_Handles.Values)
            foreach (var handle in handles)
                if (handle.IsValid()) Addressables.Release(handle);
            m_Handles.Clear();
#endif
        }

        public virtual async UniTask<Sprite> LoadSpriteAsync(string address, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(address) || m_Missing.Contains(address)) return null;
#if SONAT_ADDRESSABLES
            // UniTask's Addressables support is not compiled in here, so wait on the handles themselves.
            var locationsHandle = Addressables.LoadResourceLocationsAsync(address, typeof(Sprite));
            await UniTask.WaitUntil(() => locationsHandle.IsDone, cancellationToken: ct);
            bool found = locationsHandle.Status == AsyncOperationStatus.Succeeded && locationsHandle.Result?.Count > 0;
            Addressables.Release(locationsHandle);
            if (!found)
                return Missing(address);

            var handle = Addressables.LoadAssetAsync<Sprite>(address);
            try
            {
                await UniTask.WaitUntil(() => handle.IsDone, cancellationToken: ct);
                var sprite = handle.Status == AsyncOperationStatus.Succeeded ? handle.Result : null;
                if (sprite == null)
                {
                    Addressables.Release(handle);
                    return Missing(address);
                }

                if (!m_Handles.TryGetValue(sprite, out var handles))
                    m_Handles[sprite] = handles = new List<AsyncOperationHandle<Sprite>>();
                handles.Add(handle);
                return sprite;
            }
            catch (OperationCanceledException)
            {
                if (handle.IsValid()) Addressables.Release(handle);
                throw;
            }
            catch (Exception e)
            {
                if (handle.IsValid()) Addressables.Release(handle);
                Debug.LogWarning($"{LogPrefix} Could not load '{address}' ({e.GetType().Name}: {e.Message}).");
                return null;
            }
#else
            var request = Resources.LoadAsync<Sprite>(address);
            await request.ToUniTask(cancellationToken: ct);
            return request.asset as Sprite ?? Missing(address);
#endif
        }

        public virtual void Release(Sprite sprite)
        {
            if (sprite == null) return;
#if SONAT_ADDRESSABLES
            if (!m_Handles.TryGetValue(sprite, out var handles) || handles.Count == 0) return;
            var handle = handles[handles.Count - 1];
            handles.RemoveAt(handles.Count - 1);
            if (handles.Count == 0) m_Handles.Remove(sprite);
            if (handle.IsValid()) Addressables.Release(handle);
#endif
        }

        private Sprite Missing(string address)
        {
            if (m_Missing.Add(address))
                Debug.LogWarning($"{LogPrefix} No sprite at '{address}'.");
            return null;
        }
    }
}
