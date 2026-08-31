namespace Tada.Cli.Extensions;

public static class StringExtensions
{
    public static string ReplaceSolutionName(this string input, string solutionName)
    {
        return input.Replace("$SOLUTION_NAME", solutionName);
    }
}