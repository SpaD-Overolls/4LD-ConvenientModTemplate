#load "ump.csx"
#load "loader.csx"
#load "utils_g3m.csx"

using G3MLib.DataFile.Models;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;
using System.Text.RegularExpressions;

void Build()
{
    string scriptPath = Path.Combine(Path.GetDirectoryName(ScriptPath), "..");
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
	GameMakerGameObject dataLibObj = Data.GameObjects.ByName("DataLib");
	if (dataLibObj == null && usesDL)
	{
		throw new ScriptException("DataLib is required but not installed! Import aborted.");
	}
	
	// the ACTUAL building process
	try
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
	finally
	{
	}
}