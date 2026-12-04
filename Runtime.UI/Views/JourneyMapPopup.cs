using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using Sonat.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// The package's journey map: a header with the title and a close button over a vertical list of every episode card,
    /// scrolled so the current episode sits at <see cref="m_CurrentAnchor"/> of the view. It renders on its own canvas
    /// (<see cref="m_SortingOrder"/>) and, with <see cref="m_KeepHubBarVisible"/>, lifts the hub's section bar above itself
    /// while open, so the game's navigation stays on screen; tapping the bar closes the map. Popups opened over the map
    /// (rewards, unlocks) sort above both. Cards are copies of <see cref="m_CardTemplate"/>.
    /// </summary>
    public class JourneyMapPopup : UIPopup<IJourneyService>, IJourneyMapPopup
    {
        [SerializeField] private TMP_Text m_Title;
        [SerializeField] private Button m_Close;
        [SerializeField] private ScrollRect m_Scroll;
        [SerializeField] private RectTransform m_Content;

        [Tooltip("Inactive card under the content; one copy is made per episode.")]
        [SerializeField] private JourneyEpisodeCardView m_CardTemplate;

        [Tooltip("The map's own canvas. Sorted under the popups (2000) and above the screens (1000) and the hub (500).")]
        [SerializeField] private Canvas m_Canvas;
        [SerializeField] private int m_SortingOrder = 1500;

        [Tooltip("Draw the hub's section bar above the map while it is open; a tap on the bar closes the map.")]
        [SerializeField] private bool m_KeepHubBarVisible = true;
        [SerializeField] private int m_HubBarSortingOrder = 1600;

        [Tooltip("Where the current episode's card centre sits in the view: 0 = top edge, 1 = bottom edge.")]
        [SerializeField, Range(0f, 1f)] private float m_CurrentAnchor = 0.45f;
        [SerializeField, Min(0f)] private float m_ScrollDuration = 0.6f;

        private readonly List<JourneyEpisodeCardView> m_Cards = new List<JourneyEpisodeCardView>();
        private IDisposable m_Changed;
        private JourneyHubBarLift m_HubBar;
        private CancellationTokenSource m_Scrolling;
        private int m_ShownCurrent = -1;

        public override bool DimsBackground => false;
        public override bool ClosesOnNavigation => true;

        /// <summary>A full-screen map fades in (CanvasGroup on the root) rather than popping like a dialog.</summary>
        protected override UIAnimAsset DefaultOpenAnimation => null;

        /// <summary>The cards on the map, one per episode in order.</summary>
        public IReadOnlyList<JourneyEpisodeCardView> Cards => m_Cards;

        protected override void OnSetup()
        {
            base.OnSetup();
            if (m_Close != null) m_Close.onClick.AddListener(OnCloseClicked);
            if (m_CardTemplate != null) m_CardTemplate.gameObject.SetActive(false);
        }

        public override async UniTask Bind(IJourneyService target, CancellationToken ct = default)
        {
            await base.Bind(target, ct);
            if (m_Canvas != null)
            {
                m_Canvas.overrideSorting = true;
                m_Canvas.sortingOrder = m_SortingOrder;
            }

            if (m_Title != null) m_Title.text = JourneyText.Get(JourneyText.TitleKey, "Journey");

            m_Changed?.Dispose();
            m_ShownCurrent = -1;
            Rebuild(false);
            m_Changed = target?.OnChanged.Subscribe(_ => Rebuild(true));

            if (m_KeepHubBarVisible && m_HubBar == null)
                m_HubBar = JourneyHubBarLift.Raise(m_HubBarSortingOrder, _ => OnCloseClicked());
        }

        public override void Unbind()
        {
            m_Changed?.Dispose();
            m_Changed = null;
            m_HubBar?.Dispose();
            m_HubBar = null;
            CancelScroll();
            foreach (var card in m_Cards)
                if (card != null) card.Unbind();
            base.Unbind();
        }

        /// <summary>Binds a card per episode and scrolls to the current one (smoothly when it changed while open).</summary>
        public void Rebuild(bool animate)
        {
            var journey = Target;
            int count = journey?.EpisodeCount ?? 0;
            EnsureCards(count);
            for (var i = 0; i < m_Cards.Count; i++)
            {
                var card = m_Cards[i];
                bool used = i < count;
                card.gameObject.SetActive(used);
                if (used) card.Bind(journey, journey.GetEpisode(i), journey.GetEpisodeState(i));
            }

            int current = journey?.CurrentEpisodeIndex.CurrentValue ?? -1;
            if (current != m_ShownCurrent)
            {
                ScrollTo(current, animate && m_ShownCurrent >= 0);
                m_ShownCurrent = current;
            }
        }

        /// <summary>Scrolls so <paramref name="index"/>'s card sits at <see cref="m_CurrentAnchor"/> of the view.</summary>
        public void ScrollTo(int index, bool animate)
        {
            if (m_Scroll == null || m_Content == null || index < 0 || index >= m_Cards.Count) return;
            CancelScroll();
            m_Scrolling = new CancellationTokenSource();
            ScrollAsync(m_Cards[index].Rect, animate, m_Scrolling.Token).Forget();
        }

        private async UniTaskVoid ScrollAsync(RectTransform card, bool animate, CancellationToken ct)
        {
            // The layout settles a frame after the cards are bound.
            await UniTask.Yield(PlayerLoopTiming.PostLateUpdate, ct).SuppressCancellationThrow();
            if (ct.IsCancellationRequested || card == null) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(m_Content);

            var viewport = m_Scroll.viewport != null ? m_Scroll.viewport : (RectTransform)m_Scroll.transform;
            float viewHeight = viewport.rect.height;
            float contentHeight = m_Content.rect.height;
            var corners = new Vector3[4];
            card.GetWorldCorners(corners);
            var centre = m_Content.InverseTransformPoint((corners[0] + corners[2]) * 0.5f);
            // Distance from the content's top edge to the card's centre.
            float fromTop = m_Content.rect.yMax - centre.y;
            float target = Mathf.Clamp(fromTop - viewHeight * m_CurrentAnchor, 0f, Mathf.Max(0f, contentHeight - viewHeight));

            m_Scroll.StopMovement();
            var start = m_Content.anchoredPosition;
            var end = new Vector2(start.x, target);
            if (!animate || m_ScrollDuration <= 0f)
            {
                m_Content.anchoredPosition = end;
                return;
            }

            for (float t = 0f; t < m_ScrollDuration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / m_ScrollDuration);
                m_Content.anchoredPosition = Vector2.LerpUnclamped(start, end, k);
                if (await UniTask.Yield(PlayerLoopTiming.Update, ct).SuppressCancellationThrow()) return;
            }

            m_Content.anchoredPosition = end;
        }

        private void EnsureCards(int count)
        {
            if (m_CardTemplate == null) return;
            while (m_Cards.Count < count)
            {
                var card = Instantiate(m_CardTemplate, m_CardTemplate.transform.parent, false);
                card.name = $"{m_CardTemplate.name} {m_Cards.Count + 1}";
                card.gameObject.SetActive(true);
                m_Cards.Add(card);
            }
        }

        private void CancelScroll()
        {
            if (m_Scrolling == null) return;
            m_Scrolling.Cancel();
            m_Scrolling.Dispose();
            m_Scrolling = null;
        }

        private void OnCloseClicked() => CloseSelf().Forget();
    }
}
