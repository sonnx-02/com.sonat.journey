using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sonat.UI;
using UnityEngine;

namespace Sonat.Journey.UI
{
    internal static class JourneyWindows
    {
        private const string LogPrefix = "[Sonat.Journey.UI]";

        /// <summary>
        /// Opens a journey popup, falling back to its base address. Null (with a warning) when it cannot be opened, for
        /// example when no view is registered for it: the caller then leaves its announcement pending.
        /// </summary>
        public static async UniTask<T> TryOpenAsync<T, TBind>(IUIService ui, TBind model, UIOpenBy openBy,
            CancellationToken ct)
            where T : class, IUIPopup<TBind>
            where TBind : class
        {
            if (ui == null) return null;
            try
            {
                var popup = await ui.OpenPopup<T, TBind>(model, requireExactVariant: false, openBy: openBy, ct: ct);
                if (popup == null)
                    Debug.LogWarning($"{LogPrefix} No {typeof(T).Name} could be opened.");
                return popup;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{LogPrefix} No {typeof(T).Name} could be opened ({e.GetType().Name}: {e.Message}).");
                return null;
            }
        }

        /// <summary>Completes once <paramref name="window"/> has left the overlay stack.</summary>
        public static UniTask WaitClosedAsync(IUIService ui, IUIWindow window, CancellationToken ct)
        {
            if (ui == null || window == null) return UniTask.CompletedTask;
            return UniTask.WaitUntil(() => ui.IndexOf(window) < 0, cancellationToken: ct);
        }
    }
}
