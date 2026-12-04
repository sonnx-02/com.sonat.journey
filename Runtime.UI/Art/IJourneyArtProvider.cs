using System.Threading;
using Cysharp.Threading.Tasks;
using Sonat.Core.Services;
using UnityEngine;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// Loads the art an episode names by address (<see cref="EpisodeData.thumbnail"/>, <see cref="EpisodeData.background"/>).
    /// The package registers <see cref="JourneyArtProvider"/> (Addressables when installed, else Resources); a game that
    /// downloads episode art on demand replaces it with <c>[Service(typeof(IJourneyArtProvider), 10)]</c>.
    /// </summary>
    public interface IJourneyArtProvider : IService
    {
        /// <summary>The sprite at <paramref name="address"/>, or null when it is missing or cannot be loaded now.</summary>
        UniTask<Sprite> LoadSpriteAsync(string address, CancellationToken ct);

        /// <summary>Gives back a sprite <see cref="LoadSpriteAsync"/> returned. Null is ignored.</summary>
        void Release(Sprite sprite);
    }
}
