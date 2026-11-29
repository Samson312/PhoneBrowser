namespace PhoneBrowser.Desktop.Extensions;

internal static class StringExtensions
{
    public static string ToUpperFirst(this string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return char.ToUpper(value[0]) + value.Substring(1);
    }
}

