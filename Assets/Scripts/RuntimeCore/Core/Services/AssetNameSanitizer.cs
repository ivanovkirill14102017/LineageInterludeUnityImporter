using System.IO;
using System.Linq;

public static class AssetNameSanitizer
{
    public static string Sanitize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Sequence";

        var invalid = Path.GetInvalidFileNameChars();
        var characters = value.Select(character =>
            invalid.Contains(character) || char.IsWhiteSpace(character) ? '_' : character).ToArray();
        return new string(characters);
    }
}
