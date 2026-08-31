using System.Reflection;

namespace Tada.Cli.Extensions;

public static class AssemblyExtensions
{
    public static string GetResourceText(this Assembly assembly, string resourceName)
    {
        var resource = $"{assembly.GetName().Name}.{resourceName}";
        using Stream stream = assembly.GetManifestResourceStream(resource)!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    public static string GetScriptText(this string scriptName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        return assembly.GetResourceText(scriptName);
    }

    public static string ConcatScripts(this string[] scriptNames, string solutionName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var scripts = scriptNames.Select(scriptName => assembly.GetResourceText(scriptName));
        return string.Join(Environment.NewLine, scripts)
            .ReplaceSolutionName(solutionName)
            .Replace("\r\n", "")
            .Replace("\n", "");
    }

}