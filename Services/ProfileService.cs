using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using autoclick.Models;

namespace autoclick.Services;

internal static class ProfileService
{
    private static readonly string ProfilesDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "autoclick", "Profiles");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static void Save(Profile profile)
    {
        Directory.CreateDirectory(ProfilesDir);
        profile.ModifiedAt = DateTime.UtcNow;
        var safeName = SanitizeFileName(profile.Name);
        var path = Path.Combine(ProfilesDir, safeName + ".json");
        var json = JsonSerializer.Serialize(profile, JsonOptions);
        File.WriteAllText(path, json);
    }

    public static Profile? Load(string name)
    {
        var path = Path.Combine(ProfilesDir, SanitizeFileName(name) + ".json");
        if (!File.Exists(path)) return null;

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<Profile>(json, JsonOptions);
    }

    public static List<string> GetProfileNames()
    {
        if (!Directory.Exists(ProfilesDir)) return new();

        return Directory.GetFiles(ProfilesDir, "*.json")
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .OrderBy(n => n)
            .ToList();
    }

    public static void Delete(string name)
    {
        var path = Path.Combine(ProfilesDir, SanitizeFileName(name) + ".json");
        if (File.Exists(path)) File.Delete(path);
    }

    public static void Export(string name, string destPath)
    {
        var srcPath = Path.Combine(ProfilesDir, SanitizeFileName(name) + ".json");
        if (File.Exists(srcPath)) File.Copy(srcPath, destPath, true);
    }

    public static Profile? Import(string srcPath)
    {
        if (!File.Exists(srcPath)) return null;

        var json = File.ReadAllText(srcPath);
        var profile = JsonSerializer.Deserialize<Profile>(json, JsonOptions);
        if (profile != null) Save(profile);
        return profile;
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Concat(name.Select(c => invalid.Contains(c) ? '_' : c));
    }
}
