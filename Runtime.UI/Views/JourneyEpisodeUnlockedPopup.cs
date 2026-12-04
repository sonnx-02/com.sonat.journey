using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Sonat.Journey.UI
{
    /// <summary>"Episode Unlocked!": the episode just reached on a card, "Tap to continue".</summary>
    public class JourneyEpisodeUnlockedPopup : JourneyTapToClosePopup<JourneyEpisodeAnnouncement>,
        IJourneyEpisodeUnlockedPopup
    {
        [SerializeField] private JourneyEpisodeCardView m_Card;

        protected override string TitleText => JourneyText.Get(JourneyText.EpisodeUnlockedKey, "Episode Unlocked!");
        protected override string HintText => JourneyText.Get(JourneyText.TapToContinueKey, "Tap to continue");

        public override async UniTask Bind(JourneyEpisodeAnnouncement target, CancellationToken ct = default)
        {
            await base.Bind(target, ct);
            if (m_Card != null && target != null)
                m_Card.Bind(target.Journey, target.Episode, JourneyEpisodeState.Current);
        }

        public override void Unbind()
        {
            if (m_Card != null) m_Card.Unbind();
            base.Unbind();
        }
    }
}
