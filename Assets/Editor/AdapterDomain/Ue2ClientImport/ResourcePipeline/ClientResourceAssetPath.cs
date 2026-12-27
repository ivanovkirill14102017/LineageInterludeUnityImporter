using System;
using System.IO;
using L2Viewer.SceneDomain.Models;

internal static class ClientResourceAssetPath
{
    public static string Build(SceneResourceLocation source, string root, string prefix,
        string extension, string variant = null)
    {
        if (source == null || string.IsNullOrWhiteSpace(source.ClientRelativePath) ||
            string.IsNullOrWhiteSpace(source.ObjectName))
            throw new InvalidDataException("Client resource has no package path or object name.");

        var package = Path.ChangeExtension(source.ClientRelativePath.Replace('\\', '/'), null);
        if (string.IsNullOrWhiteSpace(package) || package.StartsWith("../", StringComparison.Ordinal) ||
            Path.IsPathRooted(package))
            throw new InvalidDataException($"Invalid client package path: {source.ClientRelativePath}");
        var objectParts = source.ObjectName.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (objectParts.Length == 0)
            throw new InvalidDataException($"Invalid client object path: {source.ObjectName}");
        var folder = $"{root}/{package}";
        for (var i = 0; i < objectParts.Length - 1; i++)
            folder += "/" + Sanitize(objectParts[i]);
        var name = $"{prefix}_{Sanitize(objectParts[objectParts.Length - 1])}";
        if (!string.IsNullOrWhiteSpace(variant)) name += "_" + Sanitize(variant);
        var path = $"{folder}/{name}.{extension.TrimStart('.')}";
        ClientAssetPaths.EnsureParentFolderExists(path);
        return path;
    }

    private static string Sanitize(string value)
    {
        if (value is "." or "..") throw new InvalidDataException($"Invalid resource name: {value}");
        return ClientAssetPaths.ReplaceInvalidPathCharacters(value);
    }
}
