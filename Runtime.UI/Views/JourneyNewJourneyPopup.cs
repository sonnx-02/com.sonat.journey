using System.Threading;
using Cysharp.Threading.Tasks;
using Sonat.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// "New Journey unlocked!": the journey's name, a subtitle and "Slide to Explore". Sliding sets
    /// <see cref="JourneyNewJourneyAnnouncement.Explore"/> and closes; the caller then opens the map.
    /// </summary>
    public class JourneyNewJourneyPopup : UIPopup<JourneyNewJourneyAnnouncement>, IJourneyNewJourneyPopup
    {
        [SerializeField] private TMP_Text m_Title;
        [SerializeField] private TMP_Text m_Subtitle;
        [SerializeField] private JourneySlideToConfirm m_Slide;
        [Tooltip("The design's own overlay, drawn instead of the shared popup dim (whose opacity is the same for every " +
                 "popup). It fades in on open. Leave empty to use the shared dim.")]
        [SerializeField] private Graphic m_Backdrop;

        public override bool DimsBackground => m_Backdrop == null;

        protected override void OnSetup()
        {
            base.OnSetup();
            if (m_Slide != null) m_Slide.Confirmed += OnConfirmed;
        }

        public override async UniTask Bind(JourneyNewJourneyAnnouncement target, CancellationToken ct = default)
        {
            await base.Bind(target, ct);
            JourneyBackdrop.FadeIn(m_Backdrop);
            if (m_Title != null && target != null) m_Title.text = JourneyText.Title(target.Info.Title);
            if (m_Subtitle != null) m_Subtitle.text = JourneyText.Get(JourneyText.NewJourneyKey, "New Journey unlocked!");
            if (m_Slide != null)
            {
                m_Slide.ResetSlide();
                if (m_Slide.Label != null)
                    m_Slide.Label.text = JourneyText.Get(JourneyText.SlideToExploreKey, "Slide to Explore");
            }
        }

        private void OnConfirmed()
        {
            if (Target == null) return;
            Target.Explore = true;
            CloseSelf().Forget();
        }
    }
}
