using System.Reflection;

namespace Tassi;

/// <summary>The library version. Single source: the <c>Version</c> property of the csproj.</summary>
internal static class SdkVersion
{
    internal static string Current { get; } = Read();

    private static string Read()
    {
        var informational = typeof(SdkVersion).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrEmpty(informational))
        {
            return "0.0.0";
        }

        // The SDK may append "+<commit>" to the informational version.
        var plus = informational!.IndexOf('+');

        return plus == -1 ? informational : informational.Substring(0, plus);
    }
}
