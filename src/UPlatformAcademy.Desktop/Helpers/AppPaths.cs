using System;
using System.IO;

namespace UPlatformAcademy.Desktop.Helpers;

public static class AppPaths
{
    public static string GetAppDataDirectory()
    {
        var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var appDir = Path.Combine(baseDir, "UPlatformAcademy");
        Directory.CreateDirectory(appDir);
        return appDir;
    }

    public static string GetDatabasePath()
        => Path.Combine(GetAppDataDirectory(), "uplatform_academy.db");
}