using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameVis;

/// <summary>Playback of an authorized recording: { "fps": 20, "frames": [ { "players": [ ... ] } ] }</summary>
public sealed class Recording
{
    [JsonPropertyName("fps")] public double Fps { get; set; } = 20;
    [JsonPropertyName("frames")] public List<RecFrame> Frames { get; set; } = new();
}

public sealed class RecFrame
{
    [JsonPropertyName("players")] public List<RecPlayer> Players { get; set; } = new();
}

public sealed class RecPlayer
{
    [JsonPropertyName("name")] public string Name { get; set; } = "Player";
    [JsonPropertyName("team")] public string Team { get; set; } = "Alpha";
    [JsonPropertyName("x")] public double X { get; set; }
    [JsonPropertyName("z")] public double Z { get; set; }
    [JsonPropertyName("hp")] public double Hp { get; set; } = 100;
    [JsonPropertyName("weapon")] public string? Weapon { get; set; }
    [JsonPropertyName("state")] public string? State { get; set; }
}

public static class RecordingLoader
{
    private static readonly JsonSerializerOptions Opts = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    /// <summary>Returns null (with a message) when the file is not a usable recording.</summary>
    public static Recording? Load(string path, out string error)
    {
        error = "";
        try
        {
            var rec = JsonSerializer.Deserialize<Recording>(File.ReadAllText(path), Opts);
            if (rec is null || rec.Frames.Count < 2)
            {
                error = "The file must contain a \"frames\" array with at least 2 frames.";
                return null;
            }
            if (rec.Frames[0].Players.Count == 0)
            {
                error = "Each frame must contain a \"players\" array.";
                return null;
            }
            if (rec.Fps <= 0) rec.Fps = 20;
            if (rec.Fps > 120) rec.Fps = 120;
            return rec;
        }
        catch (Exception ex)
        {
            error = "Could not read the recording: " + ex.Message;
            return null;
        }
    }
}
