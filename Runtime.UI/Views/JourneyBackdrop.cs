using UnityEngine;
using UnityEngine.UI;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// A popup's own overlay, used instead of the shared popup dim when the design asks for a different opacity. The
    /// overlay keeps its authored colour; it reaches it in <see cref="Duration"/>, as the shared dim does. Make it reach
    /// well past the screen's edges: it is scaled with the popup by the open animation.
    /// </summary>
    internal static class JourneyBackdrop
    {
        public const float Duration = 0.2f;

        public static void FadeIn(Graphic backdrop)
        {
            if (backdrop == null) return;
            backdrop.canvasRenderer.SetAlpha(0f);
            backdrop.CrossFadeAlpha(1f, Duration, true);
        }
    }
}
