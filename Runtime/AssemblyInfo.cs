using System.Runtime.CompilerServices;
using UnityEngine.Scripting;

[assembly: InternalsVisibleTo("Sonat.Journey.EditorTests")]

// Only found through the [Service] reflection scan: keep IL2CPP from stripping the assembly, so
// [RuntimeInitializeOnLoadMethod] and the service registration survive player builds.
[assembly: AlwaysLinkAssembly]
