using Newtonsoft.Json.Linq;

namespace Sonat.Journey
{
    /// <summary>Entry point for server data (LiveOps, remote config); see <see cref="JourneyData.ApplyPatch"/>.</summary>
    public interface IJourneyDataPatchable
    {
        void ApplyDataPatch(JToken patch);
    }
}
