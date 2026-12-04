using System;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// "Slide to Explore": a handle dragged along a track. Let go past <see cref="m_ConfirmAt"/> of the way and it runs
    /// to the end and <see cref="Confirmed"/> fires; earlier and it springs back. The label fades as the handle covers it.
    /// <see cref="m_Handle"/> is a child of <see cref="m_Track"/> anchored at its left edge (anchors x = 0); it slides from
    /// its authored x to the mirrored position at the right edge.
    /// </summary>
    public class JourneySlideToConfirm : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private RectTransform m_Track;
        [SerializeField] private RectTransform m_Handle;
        [SerializeField] private TMP_Text m_Label;

        [SerializeField, Range(0.1f, 1f)] private float m_ConfirmAt = 0.8f;
        [SerializeField, Min(0.01f)] private float m_SettleDuration = 0.18f;

        private float m_StartX;
        private bool m_StartSaved;
        private bool m_Confirmed;
        private bool m_Dragging;
        private Vector2 m_PointerOffset;

        public event Action Confirmed;

        public TMP_Text Label => m_Label;

        /// <summary>Puts the handle back at the start and lets the player slide again.</summary>
        public void ResetSlide()
        {
            SaveStart();
            m_Confirmed = false;
            m_Dragging = false;
            SetProgress(0f);
        }

        private void Awake() => SaveStart();

        private void SaveStart()
        {
            if (m_StartSaved || m_Handle == null) return;
            m_StartX = m_Handle.anchoredPosition.x;
            m_StartSaved = true;
        }

        /// <summary>
        /// The handle is a child of the track anchored to its left edge: it ends as far from the right edge as it starts
        /// from the left one.
        /// </summary>
        private float EndX => m_Track == null ? m_StartX : Mathf.Max(m_StartX, m_Track.rect.width - m_StartX);

        private float Progress =>
            Mathf.Approximately(EndX, m_StartX) ? 0f : Mathf.InverseLerp(m_StartX, EndX, m_Handle.anchoredPosition.x);

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (m_Confirmed || m_Handle == null) return;
            SaveStart();
            m_Dragging = true;
            var parent = (RectTransform)m_Handle.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position,
                eventData.pressEventCamera, out var local);
            m_PointerOffset = new Vector2(m_Handle.localPosition.x - local.x, 0f);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!m_Dragging || m_Handle == null) return;
            var parent = (RectTransform)m_Handle.parent;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position,
                    eventData.pressEventCamera, out var local)) return;
            float localX = local.x + m_PointerOffset.x;
            float delta = localX - m_Handle.localPosition.x;
            float x = Mathf.Clamp(m_Handle.anchoredPosition.x + delta, m_StartX, EndX);
            SetX(x);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!m_Dragging) return;
            m_Dragging = false;
            bool confirm = Progress >= m_ConfirmAt;
            SettleAsync(confirm).Forget();
        }

        private async UniTaskVoid SettleAsync(bool confirm)
        {
            if (confirm) m_Confirmed = true;
            float from = m_Handle.anchoredPosition.x;
            float to = confirm ? EndX : m_StartX;
            var ct = this.GetCancellationTokenOnDestroy();
            for (float t = 0f; t < m_SettleDuration; t += Time.unscaledDeltaTime)
            {
                SetX(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / m_SettleDuration)));
                if (await UniTask.Yield(PlayerLoopTiming.Update, ct).SuppressCancellationThrow()) return;
                if (m_Dragging) return;
            }

            SetX(to);
            if (confirm) Confirmed?.Invoke();
        }

        private void SetProgress(float progress) => SetX(Mathf.Lerp(m_StartX, EndX, progress));

        private void SetX(float x)
        {
            if (m_Handle == null) return;
            var position = m_Handle.anchoredPosition;
            position.x = x;
            m_Handle.anchoredPosition = position;
            if (m_Label != null) m_Label.alpha = 1f - Mathf.Clamp01(Progress * 1.6f);
        }
    }
}
