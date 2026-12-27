using UnityEngine;

internal static class SkyTimeSlider
{
    public static void Draw(SharedSkyController settings)
    {
        if (!Application.isPlaying || !settings.ShowTimeSlider)
            return;

        var rect = new Rect(Screen.width - 330f, 16f, 314f, 72f);
        GUILayout.BeginArea(rect, GUI.skin.window);
        var hour = Mathf.FloorToInt(settings.TimeOfDayHours) % 24;
        var minute = Mathf.FloorToInt((settings.TimeOfDayHours - Mathf.Floor(settings.TimeOfDayHours)) * 60f);
        GUILayout.Label($"Sky time  {hour:00}:{minute:00}");
        settings.TimeOfDayHours = GUILayout.HorizontalSlider(settings.TimeOfDayHours, 0f, 24f);
        GUILayout.EndArea();
    }
}
