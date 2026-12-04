using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sonat.Core.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// The package's episode card: the episode's thumbnail, name and level range, with parts that only show while the
    /// episode is locked (a tint, a padlock), being played or finished, and parts that alternate from one episode to the
    /// next. A locked card names the episode "???".
    /// The photo is loaded through <see cref="IJourneyArtProvider"/>; an <see cref="AspectRatioFitter"/> on it is kept
    /// at the sprite's aspect, so with <see cref="AspectRatioFitter.AspectMode.EnvelopeParent"/> under a mask it covers
    /// its frame whatever the thumbnail's size.
    /// </summary>
    public class JourneyEpisodeCardView : MonoBehaviour, IJourneyEpisodeCard
    {
        [SerializeField] private Image m_Photo;
        [SerializeField] private TMP_Text m_Title;
        [SerializeField] private TMP_Text m_Levels;

        [Tooltip("Shown only while the episode is locked: a tint over the photo, the padlock.")]
        [SerializeField] private GameObject[] m_Locked = Array.Empty<GameObject>();

        [Tooltip("Shown only while the episode is the one being played.")]
        [SerializeField] private GameObject[] m_Current = Array.Empty<GameObject>();

        [Tooltip("Shown only once every level of the episode is beaten.")]
        [SerializeField] private GameObject[] m_Finished = Array.Empty<GameObject>();

        [Tooltip("Shown only on the 1st, 3rd, 5th… episode: one side of a decoration that alternates down the map, " +
                 "such as photo tape.")]
        [SerializeField] private GameObject[] m_EvenOnly = Array.Empty<GameObject>();

        [Tooltip("Shown only on the 2nd, 4th, 6th… episode: the other side of an alternating decoration.")]
        [SerializeField] private GameObject[] m_OddOnly = Array.Empty<GameObject>();

        [Tooltip("Name a locked episode instead of showing journey.locked_title (\"???\").")]
        [SerializeField] private bool m_RevealLockedTitle;

        private Sprite m_LoadedPhoto;
        private Sprite m_Placeholder;
        private bool m_PlaceholderSaved;
        private CancellationTokenSource m_Loading;

        public JourneyEpisode Episode { get; private set; }
        public JourneyEpisodeState State { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        public void Bind(IJourneyService journey, JourneyEpisode episode, JourneyEpisodeState state)
        {
            bool samePhoto = Episode != null && episode != null && Episode.Data.thumbnail == episode.Data.thumbnail &&
                             m_LoadedPhoto != null;
            Episode = episode;
            State = state;
            if (episode == null)
            {
                gameObject.SetActive(false);
                return;
            }

            bool locked = state == JourneyEpisodeState.Locked;
            if (m_Title != null)
                m_Title.text = locked && !m_RevealLockedTitle
                    ? JourneyText.Get(JourneyText.LockedTitleKey, "???")
                    : JourneyText.Title(episode.Title);
            if (m_Levels != null)
                m_Levels.text = JourneyText.LevelRange(episode);

            SetActive(m_Locked, locked);
            SetActive(m_Current, state == JourneyEpisodeState.Current);
            SetActive(m_Finished, state == JourneyEpisodeState.Claimable || state == JourneyEpisodeState.Claimed);
            bool even = episode.Index % 2 == 0;
            SetActive(m_EvenOnly, even);
            SetActive(m_OddOnly, !even);

            if (!samePhoto)
                LoadPhoto(episode.Data.thumbnail);
        }

        public void Unbind()
        {
            CancelLoading();
            ReleasePhoto();
            Episode = null;
        }

        private void OnDestroy() => Unbind();

        private void LoadPhoto(string address)
        {
            CancelLoading();
            ReleasePhoto();
            if (m_Photo == null) return;
            if (!m_PlaceholderSaved)
            {
                m_Placeholder = m_Photo.sprite;
                m_PlaceholderSaved = true;
            }

            m_Photo.sprite = m_Placeholder;
            Fit(m_Placeholder);
            if (string.IsNullOrEmpty(address) || !ServiceLocator.TryGet<IJourneyArtProvider>(out var art)) return;

            m_Loading = new CancellationTokenSource();
            LoadPhotoAsync(art, address, m_Loading.Token).Forget();
        }

        private async UniTaskVoid LoadPhotoAsync(IJourneyArtProvider art, string address, CancellationToken ct)
        {
            Sprite sprite;
            try
            {
                sprite = await art.LoadSpriteAsync(address, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (sprite == null) return;
            if (ct.IsCancellationRequested || this == null || m_Photo == null)
            {
                art.Release(sprite);
                return;
            }

            m_LoadedPhoto = sprite;
            m_Photo.sprite = sprite;
            Fit(sprite);
        }

        private void Fit(Sprite sprite)
        {
            if (sprite == null || m_Photo == null) return;
            var fitter = m_Photo.GetComponent<AspectRatioFitter>();
            if (fitter != null && sprite.rect.height > 0f)
                fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
        }

        private void ReleasePhoto()
        {
            if (m_LoadedPhoto == null) return;
            if (m_Photo != null && m_Photo.sprite == m_LoadedPhoto)
                m_Photo.sprite = m_Placeholder;
            if (ServiceLocator.TryGet<IJourneyArtProvider>(out var art))
                art.Release(m_LoadedPhoto);
            m_LoadedPhoto = null;
        }

        private void CancelLoading()
        {
            if (m_Loading == null) return;
            m_Loading.Cancel();
            m_Loading.Dispose();
            m_Loading = null;
        }

        private static void SetActive(GameObject[] targets, bool active)
        {
            if (targets == null) return;
            foreach (var target in targets)
                if (target != null && target.activeSelf != active)
                    target.SetActive(active);
        }
    }
}
