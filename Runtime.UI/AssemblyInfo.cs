using System.Runtime.CompilerServices;
using UnityEngine.Scripting;

[assembly: InternalsVisibleTo("Sonat.Journey.UI.EditorTests")]

// The default reward presenter is only found through the [Service] reflection scan (see Runtime/AssemblyInfo.cs).
[assembly: AlwaysLinkAssembly]
