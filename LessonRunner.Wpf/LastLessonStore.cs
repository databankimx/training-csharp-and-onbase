#region Copyright
/* ******************************************************************** *
 *                    Copyright (C) 2026, DataBank IMX                  *
 *                                                                      *
 * All rights reserved                                                  *
 *                                                                      *
 * For further information consult:                                     *
 *  - The DataBank IMX End User License Agreement (EULA)                *
 *    or                                                                *
 *  - DataBank IMX Intellectual Property Statement                      *
 *                                                                      *
 * Above referenced documents available upon request from:              *
 *     development@databankimx.com                                      *
 *                                                                      *
 * ******************************************************************** */
#endregion

#region Using Directives
using System;
using System.IO;
using System.Text.Json;
#endregion

namespace LessonRunner.Wpf;

/// <summary>
/// The chapter and step that were open when the runner last closed.
/// </summary>
/// <param name="ChapterFolder">The project folder of the chapter, such as CSharp.Ch01.HelloWorld.</param>
/// <param name="StepFile">The file name of the step's source, or null when no step was selected.</param>
internal sealed record LastLesson(string ChapterFolder, string? StepFile);

/// <summary>
/// Saves and loads the last opened lesson in the user's local application data folder.
/// </summary>
/// <remarks>
/// A problem reading or writing the file is ignored. The runner works without it; it just opens on the welcome page.
/// </remarks>
internal static class LastLessonStore
{
    // The file that holds the last lesson, in %LOCALAPPDATA%\LessonRunner.
    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LessonRunner",
        "last-lesson.json");

    /// <summary>
    /// Loads the last opened lesson.
    /// </summary>
    /// <returns>The saved lesson, or null when there is none or it cannot be read.</returns>
    public static LastLesson? Load()
    {
        try
        {
            return File.Exists(FilePath)
                ? JsonSerializer.Deserialize<LastLesson>(File.ReadAllText(FilePath))
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Saves the lesson that is open now.
    /// </summary>
    /// <param name="lesson">The chapter and step to remember.</param>
    public static void Save(LastLesson lesson)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(lesson));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not remembering the lesson is not worth interrupting the learner for.
        }
    }
}
