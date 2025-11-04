using System;
using System.IO;
using System.Text.Json;
using BizOptimizer.App.Models;

namespace BizOptimizer.App.Services;

public sealed class UserPreferencesService
{
    private readonly string _preferencesPath;
    private readonly object _syncRoot = new();
    private UserPreferences _preferences;

    public UserPreferencesService()
    {
        var appDirectory = AppContext.BaseDirectory;
        _preferencesPath = Path.Combine(appDirectory, "user_preferences.json");
        _preferences = Load();
    }

    public UserPreferences Current => _preferences;

    public void SetNavigationWidth(double width)
    {
        if (double.IsNaN(width) || double.IsInfinity(width))
        {
            return;
        }

        _preferences.NavigationWidth = Math.Max(60d, width);
        Save();
    }

    public void SetMenuCollapsed(bool isCollapsed)
    {
        _preferences.IsMenuCollapsed = isCollapsed;
        Save();
    }

    private UserPreferences Load()
    {
        try
        {
            if (File.Exists(_preferencesPath))
            {
                var json = File.ReadAllText(_preferencesPath);
                var prefs = JsonSerializer.Deserialize<UserPreferences>(json);
                if (prefs is not null)
                {
                    return prefs;
                }
            }
        }
        catch
        {
            // ignore corrupted file and fall back to defaults
        }

        return new UserPreferences();
    }

    private void Save()
    {
        lock (_syncRoot)
        {
            try
            {
                var directory = Path.GetDirectoryName(_preferencesPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(_preferences,
                    new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_preferencesPath, json);
            }
            catch
            {
                // persistence errors are non-fatal; ignore silently
            }
        }
    }
}
