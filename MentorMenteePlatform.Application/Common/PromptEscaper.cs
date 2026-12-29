namespace MentorMenteePlatform.Application.Common;

public static class PromptEscaper
{
    public static string EscapeForPrompt(string value) =>
        (value ?? string.Empty)
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);
}
