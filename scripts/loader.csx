using System.IO;
using System.Collections.Generic;

class DataLibMod {
	public string key { get; set; } = "";
    
    // G3M stuff
    public string name { get; set; } = "";
    public string version { get; set; } = "1.0.0";
	
	// if false, modifies audiogroups
	public bool embed_audio { get; set; } = true;
	
	// THIS THING IS USELESS RIGHT NOW
	// for it to be useful, the script has to be changed
	// to actually save texture group sprites externally
	public bool embed_sprites { get; set; } = true;
    
    public string default_sprite_origin { get; set; } = "topleft";
}

class DataLibLoader : UMPLoader
{
	public DataLibMod ModInfo { get; }
	
	public override string CodePath => "code/";
    public override bool UseGlobalScripts => true;
	public HashSet<string> AnimatronicObjects { get; } = new HashSet<string>();
	public HashSet<string> VentObjects { get; } = new HashSet<string>();
	public HashSet<string> MinigameObjects { get; } = new HashSet<string>();
	
	private bool TryHandleObjectPrefix(ref string fileName, string prefix, HashSet<string> targetSet)
    {
		if (!fileName.StartsWith(prefix))
			return false;

		string rest = fileName.Substring(prefix.Length);
		string objPrefix = $"o{ModInfo.key}";
		fileName = $"gml_Object_{objPrefix}{rest}";

		string objName = null;

		// THIS IS STUPID.
		int collisionIndex = rest.IndexOf("_Collision_");
		if (collisionIndex > 0)
		{
			objName = rest.Substring(0, collisionIndex);
		}
		else // everything that isn't "Collision" has two underscores 
		{
			int subEventIndex = rest.LastIndexOf('_');
			if (subEventIndex > 0)
			{
				int eventIndex = rest.LastIndexOf('_', subEventIndex - 1);
				if (eventIndex > 0)
				{
					objName = rest.Substring(0, eventIndex);
				}
			}
		}
		
		if (!string.IsNullOrEmpty(objName))
		{
			targetSet.Add($"{objPrefix}{objName}");
		}
		
		return true;
    }
	
	public override string[] GetCodeNames(string filePath)
    {
        List<string> entries = new List<string>();
        string fileName = Path.GetFileNameWithoutExtension(filePath);
		
		// assume all code files starting with o are for objects
		if (fileName.StartsWith("o"))
		{
			fileName = "gml_Object_" + fileName;
		}
		// payload files
		else if (fileName.StartsWith("dl_"))
		{
			fileName = $"gml{fileName.Substring(2)}";
		}
		// Mod Singleton creation
		else if (fileName.StartsWith("MOD") && !String.IsNullOrEmpty(ModInfo.key))
		{
			fileName = $"gml_Object_{ModInfo.key}" + fileName.Substring(3);
		}
		else if (TryHandleObjectPrefix(ref fileName, "a", AnimatronicObjects)) {}
		else if (TryHandleObjectPrefix(ref fileName, "vent", VentObjects)) {}
		else if (TryHandleObjectPrefix(ref fileName, "mg", MinigameObjects)) {}
		// unprefixed code = new object
		else if (!fileName.StartsWith("gml"))
		{
			fileName = $"gml_Object_o{ModInfo.key}{fileName}";
		}
		
        entries.Add(fileName);
        return entries.ToArray();
    }
	
	public DataLibLoader(UMPWrapper wrapper, DataLibMod modInfo) : base(wrapper)
    {
		ModInfo = modInfo;
    }
	
	public override bool AcceptFile(string filePath)
    {
        return true;
    }
	
	// Helper functions for asset tracking using keys
	public string mod()
    {
        return $"{ModInfo.key}";
    }
	
	public string s(string arg)
    {
        return $"s{ModInfo.key}_{arg.Trim()}";
    }
	
	public string o(string arg)
    {
        return $"o{ModInfo.key}{arg.Trim()}";
    }
	
	public string FB(string arg)
    {
        return $"FB_{ModInfo.key}_{arg.Trim()}";
    }
	
    public string CA(string arg)
    {
        return $"CA_{ModInfo.key}_{arg.Trim()}";
    }
    
	public string sfx(string arg)
	{
		return $"sfx{ModInfo.key}_{arg.Trim()}";
	}
	
    public string mus(string arg)
	{
		return $"mus_{ModInfo.key}_{arg.Trim()}";
	}
    
	public string voc(string arg)
	{
		return $"voc_{ModInfo.key}_{arg.Trim()}";
	}
	
	public string prefix(string pref, string name)
	{
		return $"{pref.Trim()}_{ModInfo.key}_{name.Trim()}";
	}
}