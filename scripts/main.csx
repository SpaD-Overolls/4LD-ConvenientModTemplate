#load "ump.csx"
#load "loader.csx"
#load "utils.csx"
#load "g3m_mod_stuff.csx"

using UndertaleModLib.Models;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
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
	
    // name fallbacks yay
    if (string.IsNullOrEmpty(mod.name))
    {
        if (usesDL)
        {
            mod.name = mod.key + " [DataLib]";
        }
        else
        {
            mod.name = "Convenient Mod Template mod";
        }
    }
    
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
            
            string assetDest = Path.Combine(compiledModPath, "assets");
            
            string spriteDest = Path.Combine(assetDest, "Sprites");
            string audioDest = Path.Combine(assetDest, "Audio");
            
            if (Directory.Exists(assetSource))
            {
                Directory.CreateDirectory(assetDest);
                
                if (Directory.Exists(spritesFolder))
                {
                    CopyDirectory(spritesFolder, spriteDest, true);
                }
            }
            
            // G3M version uses the same loader, so copy it in code instead of having a second version of it.
            string loaderScriptPath = Path.Combine(scriptPath, "scripts", "loader.csx");
            File.Copy(loaderScriptPath, Path.Combine(compiledModPath, "scripts", "loader.csx"));
            
            string originManagerPath = Path.Combine(scriptPath, "scripts", "Import", "ImportGraphicsFB3CMTOriginManagement.csx");
            File.Copy(originManagerPath, Path.Combine(compiledModPath, "scripts", "ImportGraphicsFB3CMTOriginManagement.csx"));
            
            // mod_config.json generation
            G3MMod? mod_config = null;
            string configPath = Path.Combine(scriptPath, "mod_config.json");
            if (File.Exists(configPath))
            {
                try
                {
                    mod_config = JsonSerializer.Deserialize<G3MMod>(File.ReadAllText(configPath));
                }
                catch (JsonException)
                {
                    // handled by the same thing as not having one in the first place
                }
            }
            
            bool write_config_to_root = false;
            
            // fallbacking
            if (mod_config == null)
            {
                mod_config = new G3MMod();
                
                mod_config.name = mod.name;
                mod_config.version = mod.version;
                mod_config.id = $"local_{Random.Shared.Next():x8}";
                
                write_config_to_root = true;
            }
            
            // generating the files section
            mod_config.files = new();
            
            // graphics step
            if (Directory.Exists(spriteDest) && Directory.EnumerateFiles(spriteDest, "*.png", SearchOption.AllDirectories).Any())
            {
                G3MModFile sprite_step = new();
                
                sprite_step.source += "scripts/ImportGraphicsFB3CMT_G3M.csx";
                sprite_step.target += "data.win";
                
                mod_config.files.Add(sprite_step);
            }
            
            // audio step. very fragile, prone to breaking if audio is handled wrong
            // but should be fine bcos its generated by compiler
            if (Directory.Exists(audioDest))
            {
                foreach (string dir in Directory.GetDirectories(audioDest))
                {
                    string folderName = Path.GetFileName(dir);
                    bool isDefaultGroup = folderName == "audiogroup_default";
                    
                    G3MModFile audio_step = new();
                    audio_step.source += "scripts/ImportAudioFB3CMT_G3M.csx";
                    audio_step.target += isDefaultGroup ? "data.win" : $"{folderName}.dat";
                    
                    mod_config.files.Add(audio_step);
                }
            }
            
            // code step
            if (Directory.Exists(codeDest) && Directory.EnumerateFiles(codeDest, "*.gml", SearchOption.AllDirectories).Any())
            {
                G3MModFile code_step = new();
                
                code_step.source += "apply_mod.csx";
                code_step.target += "data.win";
                
                mod_config.files.Add(code_step);
            }
            
            // icon stuff. VERY IMPORTANT
            string iconRelPath = "";
            string iconSource = "";
            string iconDest = "";
            
            if (!string.IsNullOrEmpty(mod_config.icon))
            {
                iconRelPath = mod_config.icon.Replace("${mod_path}/", "");
                iconSource = Path.Combine(scriptPath, iconRelPath);
                iconDest = Path.Combine(compiledModPath, iconRelPath);
                
                if (File.Exists(iconSource))
                    File.Copy(iconSource, iconDest, true);
                else
                    mod_config.icon = null;
            }
            
            // not an else in case previous step reset it
            if (string.IsNullOrEmpty(mod_config.icon))
            {
                iconSource = Path.Combine(scriptPath, "icon.png");
                iconDest = Path.Combine(compiledModPath, "icon.png");
                
                if (File.Exists(iconSource))
                {
                    File.Copy(iconSource, iconDest, true);
                    mod_config.icon = "${mod_path}/icon.png";
                }
            }
            
            // these fields don't get written if empty, unlike authors or tags
            if (mod_config.dependencies?.Count == 0) mod_config.dependencies = null;
            if (mod_config.conflicts?.Count == 0) mod_config.conflicts = null;
            
            // writing the json
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };

            string outputJson = JsonSerializer.Serialize(mod_config, options);
            
            File.WriteAllText(Path.Combine(compiledModPath, "mod_config.json"), outputJson);
            
            if (write_config_to_root)
                File.WriteAllText(configPath, outputJson);
        }
        
		// there used to be post-load script, but i decided against it
        // if anyone really needs a post-load, they can add it themselves
        //
        // ALTHOUGH DO KEEP IN MIND: the G3M version of this script is a different file
        // so you'd need to add a G3M ver of your post-load into your G3M main
        // at scripts/G3M/scripts/
        //                                                              - spa
	}
	finally
	{
        CleanUpEnvironment(scriptPath);
	}
    
    string actionMessage = isCompiling ? "compiled successfully" : "imported";
	ScriptMessage($"{mod.name} for Five Nights at Frickbear's 3 + Four Layers Down was {actionMessage}!");
}