#load "ump.csx"
#load "loader.csx"
#load "utils.csx"

using UndertaleModLib.Models;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;
using System.Text.RegularExpressions;

void Build(bool forceExport = false)
{
    bool isCompiling = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CMT_COMPILING_FOR_G3M"));
	string scriptPath = Environment.GetEnvironmentVariable("CMT_SCRIPT_PATH");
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
        CleanUpEnvironment(scriptPath);
		throw new ScriptException("DataLib is required but not installed! Import aborted.");
	}
	
	// the ACTUAL building process
	SetUpModEnvironment(mod, forceExport);
	try
	{
        // stuff for compiling
        string gameDir = Path.GetDirectoryName(FilePath);
        string compiledModPath = Path.Combine(scriptPath, "COMPILED_MOD");
        
        if (Directory.Exists(compiledModPath))
            Directory.Delete(compiledModPath, true);
        
        string spritesFolder = Path.Combine(scriptPath, "assets", "Sprites");
        string audioFolder = Path.Combine(scriptPath, "assets", "Audio");
        
        // sanity checks so people can safely delete unused folders
        string importSpritesScript = Path.Combine(scriptPath, "scripts", "Import", "ImportGraphicsFB3CMT.csx");
        if (Directory.Exists(spritesFolder))
        {
            RunUMTScript(importSpritesScript);
        }
        
        string importAudioScript = Path.Combine(scriptPath, "scripts", "Import", "ImportAudioFB3CMT.csx");
        if (Directory.Exists(audioFolder))
        {
            RunUMTScript(importAudioScript);
        }
        
		// generate DataLib payload if using DL
		if (usesDL)
		{
			GenerateDataLibPayload(mod.key, scriptPath);
		}
		
        // run UMP and other code things only if compiling
        // when room support gets added, it will go here too
        if (!isCompiling)
        {
            
            // NOTE FOR ROOM SUPPORT: initialize new rooms here
            //             (new code might reference new rooms)
            
            // UMP load
            DataLibLoader loader = new(UMP_WRAPPER, mod);
            loader.Load();
            
            // NOTE FOR ROOM SUPPORT: populate new rooms here
            //          (new rooms might contain new objects)
            
            // automatic reparenting
            AutomaticParenting(loader, usesDL);
            
            if (usesDL)
            {
                AssignParent(mod.key, "oSingletonParent");
            }
		}
        else
        {      
            string codeSource = Path.Combine(scriptPath, "code");
            string codeDest = Path.Combine(compiledModPath, "code");
            CopyDirectory(codeSource, codeDest);
            
            string scriptSource = Path.Combine(scriptPath, "scripts", "G3M");
            CopyDirectory(scriptSource, compiledModPath);
            
            if (File.Exists(jsonPath))
            {
                string jsonDest = Path.Combine(compiledModPath, "datalib.json");
                File.Copy(jsonPath, jsonDest, true);
            }
            
            string assetSource = Path.Combine(scriptPath, "assets");
            if (Directory.Exists(assetSource))
            {
                string assetDest = Path.Combine(compiledModPath, "assets");
                Directory.CreateDirectory(assetDest);
                
                if (Directory.Exists(spritesFolder))
                {
                    string spriteDest = Path.Combine(assetDest, "Sprites");
                    CopyDirectory(spritesFolder, spriteDest, true);
                }
            }
            
            // G3M version uses the same loader, so copy it in code instead of having a second version of it.
            string loaderScriptPath = Path.Combine(scriptPath, "scripts", "loader.csx");
            File.Copy(loaderScriptPath, Path.Combine(compiledModPath, "scripts", "loader.csx"));
            
            string originManagerPath = Path.Combine(scriptPath, "scripts", "Import", "ImportGraphicsFB3CMTOriginManagement.csx");
            File.Copy(originManagerPath, Path.Combine(compiledModPath, "scripts", "ImportGraphicsFB3CMTOriginManagement.csx"));
        }
        
		// there used to be post-load script, but i decided against it
        // if anyone really needs a post-load, they can add it themselves
        //
        //                                                              - spa
	}
	finally
	{
        CleanUpEnvironment(scriptPath);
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