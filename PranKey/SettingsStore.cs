using System;
using Microsoft.Win32;

namespace PranKey;

internal sealed class AppSettings
{
    public int MinKeys { get; set; } = 50;
    public int MaxKeys { get; set; } = 70;
    public bool EnableRepeat { get; set; } = true;
    public bool EnableDrop { get; set; }
    public bool EnableNearby { get; set; }
}

internal static class SettingsStore
{
    private const string RegistryPath = @"Software\NextHex\Prankey";

    private const string MinKeysName = "MinKeys";
    private const string MaxKeysName = "MaxKeys";
    private const string EnableRepeatName = "EnableRepeat";
    private const string EnableDropName = "EnableDrop";
    private const string EnableNearbyName = "EnableNearby";

    public static AppSettings Load()
    {
        var settings = new AppSettings();

        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RegistryPath, writable: false);
            if (key == null)
            {
                Save(settings);
                return settings;
            }

            settings.MinKeys = ReadClampedInt(key, MinKeysName, settings.MinKeys, 1, 1000);
            settings.MaxKeys = ReadClampedInt(key, MaxKeysName, settings.MaxKeys, settings.MinKeys, 1000);
            settings.EnableRepeat = ReadBool(key, EnableRepeatName, settings.EnableRepeat);
            settings.EnableDrop = ReadBool(key, EnableDropName, settings.EnableDrop);
            settings.EnableNearby = ReadBool(key, EnableNearbyName, settings.EnableNearby);
        }
        catch
        {
            // Fall back to defaults if registry access fails.
        }

        return settings;
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath);
            key.SetValue(MinKeysName, settings.MinKeys, RegistryValueKind.DWord);
            key.SetValue(MaxKeysName, settings.MaxKeys, RegistryValueKind.DWord);
            key.SetValue(EnableRepeatName, settings.EnableRepeat ? 1 : 0, RegistryValueKind.DWord);
            key.SetValue(EnableDropName, settings.EnableDrop ? 1 : 0, RegistryValueKind.DWord);
            key.SetValue(EnableNearbyName, settings.EnableNearby ? 1 : 0, RegistryValueKind.DWord);
        }
        catch
        {
            // Ignore registry write failures so the app keeps running.
        }
    }

    public static void Save(KeyboardPrankService service)
    {
        Save(new AppSettings
        {
            MinKeys = service.MinKeys,
            MaxKeys = service.MaxKeys,
            EnableRepeat = service.EnableRepeat,
            EnableDrop = service.EnableDrop,
            EnableNearby = service.EnableNearby
        });
    }

    private static int ReadClampedInt(RegistryKey key, string name, int fallback, int min, int max)
    {
        object? raw = key.GetValue(name);
        if (raw is int value)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        return fallback;
    }

    private static bool ReadBool(RegistryKey key, string name, bool fallback)
    {
        object? raw = key.GetValue(name);
        if (raw is int value)
        {
            return value != 0;
        }

        return fallback;
    }
}
