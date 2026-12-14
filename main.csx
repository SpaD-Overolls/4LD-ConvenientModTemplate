#load "scripts/ump.csx"
#load "scripts/loader.csx"
#load "scripts/utils.csx"

using UndertaleModLib.Models;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;
using System.Text.RegularExpressions;

void Build(bool forceExport = false)
{
	string scriptPath = Path.GetDirectoryName(ScriptPath);
	string jsonPath = Path.Combine(scriptPath, "datalib.json");
	
	DataLibMod mod;
	if (File.Exists(jsonPath))
	{
		try
		{
			mod = JsonSerializer.Deserialize<DataLibMod>(File.ReadAllText(jsonPath));
			if (mod == null)
			{
				throw new ScriptException("datalib.json is empty or null! Import aborted.");
			}
		}
		catch (JsonException ex)
		{
			throw new ScriptException($"Failed to parse datalib.json: {ex.Message}\nImport aborted.");
		}
	}
	else
	{
		mod = new();
	}
	
	mod.key = Regex.Replace(mod.key ?? "", "[^a-zA-Z0-9]", "").ToUpperInvariant();
	bool usesDL = !String.IsNullOrEmpty(mod.key);
	
	// Abort if specified a DataLib key and there's no DataLib
	UndertaleGameObject dataLibObj = Data.GameObjects.ByName("DataLib");
	if (dataLibObj == null && usesDL)
	{
		throw new ScriptException("DataLib is required but not installed! Import aborted.");
	}
	
	// the ACTUAL building process
	SetUpModEnvironment(mod, forceExport);
	try
	{
		// sanity checks so people can safely delete unused folders
		string importSpritesScript = Path.Combine(scriptPath, "assets", "Sprites", "ImportGraphicsFB3CMT.csx");
		if (File.Exists(importSpritesScript))
		{
			RunUMTScript(importSpritesScript);
		}
		
		string importAudioScript = Path.Combine(scriptPath, "assets", "Audio", "ImportAudioFB3CMT.csx");
		if (File.Exists(importAudioScript))
		{
			RunUMTScript(importAudioScript);
		}
		
		// generate DataLib payload if using DL
		if (usesDL)
		{
			GenerateDataLibPayloads(mod.key, scriptPath);
		}
		
		// UMP load
		DataLibLoader loader = new(UMP_WRAPPER, mod);
		loader.Load();
		
		// automatic reparenting
		AutomaticParenting(loader, usesDL);
		
		if (usesDL)
		{
			AssignParent(mod.key, "oSingletonParent");
		}
		
		// post load
		string postScript = Path.Combine(scriptPath, "post.csx");
		if (File.Exists(postScript))
		{
			RunUMTScript(postScript);
		}
		
		postScript = Path.Combine(scriptPath, "scripts", "post.csx");
		if (File.Exists(postScript))
		{
			RunUMTScript(postScript);
		}
		
		
	}
	finally
	{
		CleanUpDataLibPayloads(scriptPath);
		SetUpModEnvironment(null, false);
	}
	
	if (usesDL)
	{
		ScriptMessage($"{mod.key} (DataLib Mod) for Five Nights at Frickbear's 3 + Four Layers Down was imported!");
	}
	else
	{
		ScriptMessage("Convenient Mod Template mod for Five Nights at Frickbear's 3 + Four Layers Down was imported!");
	}
}