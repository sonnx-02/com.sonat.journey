using System.Runtime.CompilerServices;
using UnityEngine.Scripting;

[assembly: InternalsVisibleTo("Sonat.Journey.LiveOps.EditorTests")]

// Only found through the [Service] reflection scan, so keep IL2CPP from stripping it (see Runtime/AssemblyInfo.cs).
[assembly: AlwaysLinkAssembly]
