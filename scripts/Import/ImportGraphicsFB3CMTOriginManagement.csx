using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;

// ORIGIN CONTROL YIPPIE
Dictionary<string, JsonElement> LoadAllOrigins(string rootFolder)
{
    var merged = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
    var options = new JsonSerializerOptions
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };
    
    // this is for convenience - modders can organize the origins on per-folder basis
    foreach (string file in Directory.GetFiles(rootFolder, "origins.json", SearchOption.AllDirectories))
    {
        try
        {
            string json = File.ReadAllText(file);
            var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json, options);

            if (data != null)
            {
                foreach (var kvp in data)
                    merged[kvp.Key] = kvp.Value;
            }
        }
        catch (Exception ex)
        {
            ScriptMessage($"Warning: Failed to parse {file}\n{ex.Message}");
        }
    }

    return merged;
}

(int OriginX, int OriginY) ResolveOrigin(string preset, int width, int height)
{
    string normalized = (preset ?? "").ToLowerInvariant().Replace("_", "").Replace("-", "").Trim();
    return normalized switch
    {
        "topleft" => (0, 0),
        "topcenter" or "topmiddle" => (width / 2, 0),
        "topright" => (width, 0),
        "middleleft" or "centerleft" => (0, height / 2),
        "center" or "middle" or "middlecenter" => (width / 2, height / 2),
        "middleright" or "centerright" => (width, height / 2),
        "bottomleft" => (0, height),
        "bottomcenter" or "bottommiddle" => (width / 2, height),
        "bottomright" => (width, height),
        _ => (0, 0)
    };
}

(int OriginX, int OriginY) ResolveOrigin(JsonElement element, int width, int height)
{
    // string presets
    if (element.ValueKind == JsonValueKind.String)
    {
        return ResolveOrigin(element.GetString(), width, height);
    }

    // arrays [x, y]
    if (element.ValueKind == JsonValueKind.Array && element.GetArrayLength() >= 2)
    {
        int x = element[0].TryGetInt32(out int parsedX) ? parsedX : 0;
        int y = element[1].TryGetInt32(out int parsedY) ? parsedY : 0;
        return (x, y);
    }

    return (0, 0);
}