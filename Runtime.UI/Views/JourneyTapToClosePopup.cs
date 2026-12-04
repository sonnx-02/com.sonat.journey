using System.Threading;
using Cysharp.Threading.Tasks;
using Sonat.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// A full-screen announcement that closes on a tap anywhere ("Tap to continue", "Tap to claim"). Taps in the first
    /// <see cref="m_TapDelay"/> seconds are ignored, so the tap that finished a level or closed the popup before does
    /// not skip this one; the hint fades in once taps count.
    /// </summary>
    public abstract class JourneyTapToClosePopup<T> : UIPopup<T> where T : class
    {
        [SerializeField] private Button m_TapArea;
        [SerializeField] private TMP_Text m_Title;
        [SerializeField] private TMP_Text m_Hint;
        [SerializeField, Min(0f)] private float m_TapDelay = 0.6f;
        [Tooltip("The design's own overlay, drawn instead of the shared popup dim (whose opacity is the same for every " +
                 "popup). It fades in on open. Leave empty to use the shared dim.")]
        [SerializeField] private Graphic m_Backdrop;

        private float m_OpenedAt;

        protected TMP_Text Title => m_Title;
        protected TMP_Text Hint => m_Hint;

        protected abstract string TitleText { get; }
        protected abstract string HintText { get; }

        public override bool DimsBackground => m_Backdrop == null;

        protected override void OnSetup()
        {
            base.OnSetup();
            if (m_TapArea != null) m_TapArea.onClick.AddListener(OnTapped);
        }

        public override async UniTask Bind(T target, CancellationToken ct = default)
        {
            await base.Bind(target, ct);
            m_OpenedAt = Time.unscaledTime;
            JourneyBackdrop.FadeIn(m_Backdrop);
            if (m_Title != null) m_Title.text = TitleText;
            if (m_Hint != null) m_Hint.text = HintText;
            RevealHintAsync(ct).Forget();
        }

        private async UniTaskVoid RevealHintAsync(CancellationToken ct)
        {
            if (m_Hint == null || m_TapDelay <= 0f) return;
            m_Hint.alpha = 0f;
            for (float t = 0f; t < m_TapDelay; t += Time.unscaledDeltaTime)
                if (await UniTask.Yield(PlayerLoopTiming.Update, ct).SuppressCancellationThrow() || m_Hint == null)
                    return;
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                m_Hint.alpha = t / 0.25f;
                if (await UniTask.Yield(PlayerLoopTiming.Update, ct).SuppressCancellationThrow() || m_Hint == null)
                    return;
            }

            m_Hint.alpha = 1f;
        }

        private void OnTapped()
        {
            if (Target == null || Time.unscaledTime - m_OpenedAt < m_TapDelay) return;
            CloseSelf().Forget();
        }
    }
}
