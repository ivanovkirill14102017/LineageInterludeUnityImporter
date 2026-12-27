using System;
using UnityEngine;
internal static class ParticleTextureSheetAdapter
{
    internal static void Configure(ParticleSystem.TextureSheetAnimationModule textureSheet, ParticleLayerSettings layer)
    {
        var tilesX = Math.Max(1, layer.TextureUSubdivisions ?? 1);
        var tilesY = Math.Max(1, layer.TextureVSubdivisions ?? 1);
        if (tilesX <= 1 && tilesY <= 1)
        {
            textureSheet.enabled = false;
            return;
        }

        var frameCount = Math.Max(1, tilesX * tilesY);
        var startFrame = Mathf.Clamp(layer.SubdivisionStart ?? 0, 0, frameCount - 1);
        var endFrame = Mathf.Clamp(layer.SubdivisionEnd ?? startFrame, startFrame, frameCount - 1);
        // Unity stores sheet positions normalized by the total number of frames.
        var normalizedStartFrame = startFrame / (float)frameCount;
        var normalizedEndFrame = endFrame / (float)frameCount;

        textureSheet.enabled = true;
        textureSheet.mode = ParticleSystemAnimationMode.Grid;
        textureSheet.numTilesX = tilesX;
        textureSheet.numTilesY = tilesY;
        textureSheet.animation = ParticleSystemAnimationType.WholeSheet;
        textureSheet.cycleCount = 1;

        if (layer.UseRandomSubdivision && endFrame > startFrame)
        {
            textureSheet.startFrame = new ParticleSystem.MinMaxCurve(normalizedStartFrame, normalizedEndFrame);
            textureSheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            return;
        }

        textureSheet.startFrame = new ParticleSystem.MinMaxCurve(0f);
        if (endFrame > startFrame)
        {
            var curve = AnimationCurve.Linear(0f, normalizedStartFrame, 1f, normalizedEndFrame);
            textureSheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, curve);
        }
        else
        {
            textureSheet.frameOverTime = new ParticleSystem.MinMaxCurve(normalizedStartFrame);
        }
    }

}
