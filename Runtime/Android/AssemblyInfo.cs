using System.Runtime.CompilerServices;

// Exposes PlayStoreUpdater.ToFlowResult to the edit-mode test assembly.
[assembly: InternalsVisibleTo("MyUnityPackage.AppUpdate.EditorTests")]
