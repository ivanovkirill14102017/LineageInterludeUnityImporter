using System;
using System.IO;
using L2Viewer.PackageCore;
using UnityEditor;
using UnityEngine;

internal static class TextureAssetWriter
{
    public static Texture2D CreateTextureAsset(TextureData textureData, string assetPath, bool linear, bool generateAlphaIfMissing = false)
    {
        WriteTextureAssetFile(textureData, assetPath, linear, generateAlphaIfMissing);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    public static void WriteTextureAssetFile(TextureData textureData, string assetPath, bool linear, bool generateAlphaIfMissing = false)
    {
        if (textureData == null)
            throw new InvalidOperationException($"Could not decode texture asset: {assetPath}");

        var texture = new Texture2D(textureData.Width, textureData.Height, TextureFormat.RGBA32, false, linear)
        {
            name = Path.GetFileNameWithoutExtension(assetPath)
        };

        try
        {
            var bytes = textureData.RgbaBytes;
            if (bytes != null && bytes.Length > 0)
            {
                // Flip texture vertically (Unity expects bottom-up, raw is top-down)
                int width = textureData.Width;
                int height = textureData.Height;
                int rowPitch = width * 4;
                byte[] flippedBytes = new byte[bytes.Length];
                for (int y = 0; y < height; y++)
                {
                    int srcOffset = y * rowPitch;
                    int dstOffset = (height - 1 - y) * rowPitch;
                    Array.Copy(bytes, srcOffset, flippedBytes, dstOffset, rowPitch);
                }
                bytes = flippedBytes;

                if (generateAlphaIfMissing)
                {
                    bool hasAlpha = false;
                    for (int i = 3; i < bytes.Length; i += 4)
                    {
                        if (bytes[i] < 255)
                        {
                            hasAlpha = true;
                            break;
                        }
                    }

                    if (!hasAlpha)
                    {
                        // Generate alpha from grayscale (luminance)
                        for (int i = 0; i < bytes.Length; i += 4)
                        {
                            byte r = bytes[i];
                            byte g = bytes[i + 1];
                            byte b = bytes[i + 2];
                            byte lum = (byte)(0.299f * r + 0.587f * g + 0.114f * b);
                            bytes[i + 3] = lum;
                        }
                    }
                }
            }

            texture.LoadRawTextureData(bytes);
            texture.Apply(false, false);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Failed to load texture data for {assetPath}: {ex.Message}");
        }

        byte[] pngBytes = texture.EncodeToPNG();
        File.WriteAllBytes(assetPath, pngBytes);
        UnityEngine.Object.DestroyImmediate(texture); // Prevent memory leak which causes PNG encoding to fail
    }

}
