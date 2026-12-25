using System.Runtime.CompilerServices;

// Exposes the store request seam of AppUpdateChecker to the edit-mode test assembly.
[assembly: InternalsVisibleTo("MyUnityPackage.AppUpdate.EditorTests")]
