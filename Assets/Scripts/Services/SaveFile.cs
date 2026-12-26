using System;
using System.IO;
using UnityEngine;

public class SaveFile
{
    private readonly string path = Path.Combine(Application.persistentDataPath, "island-v1.json");

    public void Write(WorldSave data, Action<WorldSave> validate)
    {
        data.version = 1;
        data.savedAt = DateTime.Now.ToString("yyyy-MM-dd  HH:mm");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            using var writer = new StreamWriter(stream);
            writer.Write(JsonUtility.ToJson(data));
            writer.Flush();
            stream.Flush(true);
        }
        validate(Read(temp));
        if (File.Exists(path))
            File.Replace(temp, path, TryRead(path, validate) == null ? null : path + ".bak");
        else
            File.Move(temp, path);
    }

    public WorldSave Load(Action<WorldSave> validate, out string status)
    {
        WorldSave data = TryRead(path, validate);
        bool backup = data == null;
        data ??= TryRead(path + ".bak", validate);
        status = data == null
            ? (File.Exists(path) || File.Exists(path + ".bak") ? "SAVE UNAVAILABLE" : "NO SAVED GAME")
            : (backup ? "BACKUP   /   " : "") + data.savedAt + $"     •     WAVE {data.wave}";
        return data;
    }

    private WorldSave TryRead(string file, Action<WorldSave> validate)
    {
        if (!File.Exists(file))
            return null;
        try
        {
            WorldSave data = Read(file);
            validate(data);
            return data;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Cannot read {file}: {ex.Message}");
            return null;
        }
    }

    private WorldSave Read(string file)
    {
        var s = JsonUtility.FromJson<WorldSave>(File.ReadAllText(file));
        if (s == null || s.version != 1 || string.IsNullOrEmpty(s.savedAt) || s.resources == null
            || !(s.health > 0 && s.coreHealth > 0 && s.hour >= 0 && s.hour < 24)
            || s.wave < 0 || s.miners < 1 || s.defenders < 1 || s.tiers == null
            || s.tiers.Length != Enum.GetValues(typeof(ToolKind)).Length
            || s.tool < 0 || s.tool >= s.tiers.Length || s.nodes == null || s.nodes.Count == 0
            || s.buildings == null || s.bots == null || s.enemies == null || s.portals == null || s.camps == null)
            throw new InvalidDataException("Missing or incompatible save data.");
        return s;
    }
}
