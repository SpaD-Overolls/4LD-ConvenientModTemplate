using System.Collections.Generic;
using System.Text.Json.Serialization;

public class G3MMod 
{
    public string config_version { get; } = "2.0.0";
    public string id { get; set; } = "";
    
    public string name { get; set; } = "";
    public string version { get; set; } = "1.0.0";
    
    public List<string> authors { get; set; } = new();
    
    public string game { get; } = "frickbears3";
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string description { get; set; }
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string homepage { get; set; }
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string icon { get; set; }
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string game_version { get; set; }
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? dependencies { get; set; } = new();
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? conflicts { get; set; } = new();
    
    public List<string> tags { get; set; } = new();
    public List<G3MModFile> files { get; set; } = new();
}

public class G3MModFile
{
    public string source { get; set; } = "${mod_path}/";
    public string target { get; set; } = "${game_path}/";
    public string type { get; set; } = "patch";
}