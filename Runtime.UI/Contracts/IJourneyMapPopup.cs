using Sonat.UI;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// The journey map: every episode as a card (current, finished, locked), scrolled to the current one. Opened with
    /// <c>IUIService.OpenPopup&lt;IJourneyMapPopup, IJourneyService&gt;(journey)</c>.
    /// </summary>
    public interface IJourneyMapPopup : IUIPopup<IJourneyService>
    {
    }
}
