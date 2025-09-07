using System.Text.RegularExpressions;
using TreeApi.Exceptions;

namespace TreeApi.Validation;

public static class InputValidator
{
    public const int MaxStringLength = 50;
    private static readonly Regex NameRegex = new(@"^[a-zA-Z0-9]*$", RegexOptions.Compiled);
    public static void Validate(string? input, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new BusinessException($"{fieldName} is required");

        if (input.Length > MaxStringLength)
            throw new Exceptions.FormatException($"{fieldName} is too long (max {MaxStringLength} characters)");

        if (!NameRegex.IsMatch(input))
            throw new Exceptions.FormatException($"{fieldName} contains invalid characters");

        if (SuspiciousInputChecker.ContainsSuspiciousContent(input))
            throw new SecureException($"{fieldName} contains forbidden patterns");
    }

    public static long Validate(long id, string fieldName, int min = 1)
    {
        if (id < min)
            throw new Exceptions.FormatException($"{fieldName} cannot be less than {min}");

        return id;
    }
}

file static class SuspiciousInputChecker
{
    private static readonly string[] SqlKeywords =
    {
        "select", "insert", "update", "delete", "drop", "alter", "create", "truncate",
        "comment", "merge", "copy",
        "--", ";", "/*", "pg_read_file", "pg_write_file", "pg_execute_server_program", "pg_logdir_ls"
    };

    private static readonly string[] XssPatterns =
    {
        "<script", "</script", "javascript:", "onerror", "onload"
    };

    public static bool ContainsSuspiciousContent(string input)
    {
        var lowered = input.ToLowerInvariant();

        return SqlKeywords.Any(k => lowered.Contains(k)) ||
               XssPatterns.Any(k => lowered.Contains(k));
    }
}