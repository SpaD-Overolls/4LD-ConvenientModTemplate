using System.IO;
using System.Text;
using UndertaleModLib.Models;

void AssignParent(string ChildName, string ParentName)
{
	UndertaleGameObject childObj = Data.GameObjects.ByName(ChildName);
	UndertaleGameObject parentObj = Data.GameObjects.ByName(ParentName);
	if (childObj != null && parentObj != null)
	{
		childObj.ParentId = parentObj;
	}
}

void SetUpModEnvironment(DataLibMod mod, bool forceExport)
{
    Environment.SetEnvironmentVariable("DATALIB_MOD_KEY", mod?.key);
    Environment.SetEnvironmentVariable("CMT_EMBED_AUDIO", forceExport ? "False" : mod?.embed_audio.ToString());
    Environment.SetEnvironmentVariable("CMT_EMBED_SPRITES", forceExport ? "False" : mod?.embed_sprites.ToString());
    Environment.SetEnvironmentVariable("CMT_DEFAULT_ORIGIN_PRESET", mod?.default_sprite_origin.ToString());
}

// generating a gml_Object_DataLib_Create_0.gml with all the entries
// as well as creating patches for gml_GlobalScript_TextboxScripts
void GenerateDataLibPayload(string modKey, string scriptPath)
{
	if (String.IsNullOrEmpty(modKey)) return;
	
	string dataDir = Path.Combine(scriptPath, "data");
	string codeDir = Path.Combine(scriptPath, "code");
	Directory.CreateDirectory(codeDir);
	
	string outputPath = Path.Combine(codeDir, "dl_Object_DataLib_Create_0.gml");
	StringBuilder payload = new StringBuilder();
	
	payload.AppendLine("/// PATCH");
	payload.AppendLine("/// APPEND");
	
	// Mod registration is mandatory, however, defining mod.gml - is not
	string modFile = Path.Combine(dataDir, "mod.gml");
	string modExtraContent = File.Exists(modFile) ? File.ReadAllText(modFile).Trim() : "";
	
	payload.AppendLine("register_mod({");
	if (!string.IsNullOrEmpty(modExtraContent))
	{
		payload.AppendLine($"    Key: \"{modKey}\",");
		payload.AppendLine(modExtraContent);
	}
	else
	{
		payload.AppendLine($"    Key: \"{modKey}\"");
	}
	
	payload.AppendLine("});");
	
    // DataLib entry injection
	if (Directory.Exists(dataDir))
	{
        // this is needed to prevent mods from requesting nonexistent classes
        string other10Code = "";
        if (Data.Code.ByName("gml_Object_DataLib_Other_10") != null)
        {
            other10Code = GetDecompiledText("gml_Object_DataLib_Other_10");
        }
        
		foreach (string subDir in Directory.GetDirectories(dataDir))
		{
			string registerType = ToSnakeCase(Path.GetFileName(subDir));
            string funcName = $"register_{registerType}";
            
            // dont inject class if it doesnt exist
            if (!other10Code.Contains($"function {funcName}"))
			{
				continue;
			}
            
			foreach (string file in Directory.GetFiles(subDir, "*.gml", SearchOption.AllDirectories))
			{
				string content = File.ReadAllText(file).Trim();
				if (string.IsNullOrEmpty(content)) continue;
				
				payload.AppendLine();
				payload.AppendLine($"{funcName}({{");
				
				if (!content.Contains("Key:"))
				{
					string char_key = ParseCharacterKey(Path.GetFileNameWithoutExtension(file), modKey);
					payload.AppendLine($"Key: \"{char_key}\",");
				}
				
				payload.AppendLine(content);
				payload.AppendLine("});");
			}
		}
	}
	
	payload.AppendLine("/// END");
	File.WriteAllText(outputPath, payload.ToString());
	
	// dialgue!
	payload.Clear();
	string dialogueDir = Path.Combine(scriptPath, "dialogue");
	if (Directory.Exists(dialogueDir))
	{
		bool at_least_one_dialogue = false;
		string salvDir = Path.Combine(dialogueDir, "Salvage");
		if (Directory.Exists(salvDir))
		{
			payload.AppendLine("/// PATCH");
			payload.AppendLine("/// AFTER");
			payload.AppendLine("            switch (salvage_dialogue_key)");
			payload.AppendLine("            {");
			payload.AppendLine("/// CODE");
			
			foreach (string file in Directory.GetFiles(salvDir, "*.gml", SearchOption.AllDirectories))
			{
				string content = File.ReadAllText(file).Trim();
				if (string.IsNullOrEmpty(content)) continue;
				
				string char_key = ParseCharacterKey(Path.GetFileNameWithoutExtension(file), modKey);
				at_least_one_dialogue = true;
				
				payload.AppendLine($"case \"{char_key}\": success = true;");
				payload.AppendLine(content);
				payload.AppendLine("break;");
			}
			
			payload.AppendLine("/// END");
		}
		
		if (at_least_one_dialogue)
		{
			outputPath = Path.Combine(codeDir, "dl_GlobalScript_TextboxScripts.gml");
			File.WriteAllText(outputPath, payload.ToString());
		}
	}
}

string ParseCharacterKey(string key, string modKey)
{
	if (key.StartsWith("c_"))
		return key;
	
	return $"c_{modKey.ToUpperInvariant()}_{key.ToLowerInvariant()}";
}

string ToSnakeCase(string text)
{
    if (string.IsNullOrEmpty(text))
        return text;
    
    var sb = new StringBuilder(text.Length + 4);
    
    for (int i = 0; i < text.Length; i++)
    {
        char c = text[i];
        
        if (char.IsUpper(c))
        {
            if (i > 0)
            {
                bool prevIsUpper = char.IsUpper(text[i - 1]);
                bool nextIsLower = i + 1 < text.Length && char.IsLower(text[i + 1]);

                if (!prevIsUpper || nextIsLower)
                {
                    sb.Append('_');
                }
            }
            
            sb.Append(char.ToLowerInvariant(c));
        }
        else
        {
            sb.Append(c);
        }
    }
    
    return sb.ToString();
}

void CleanUpDataLibPayload(string scriptPath)
{
	string payloadPath = Path.Combine(scriptPath, "code", "dl_Object_DataLib_Create_0.gml");
	if (File.Exists(payloadPath))
		File.Delete(payloadPath);
	
	payloadPath = Path.Combine(scriptPath, "code", "dl_GlobalScript_TextboxScripts.gml");
	if (File.Exists(payloadPath))
		File.Delete(payloadPath);
    
    payloadPath = Path.Combine(scriptPath, "code", "dl_GlobalScript_VoiceLineSubtitles.gml");
	if (File.Exists(payloadPath))
		File.Delete(payloadPath);
}

void CleanUpEnvironment(string scriptPath)
{
    CleanUpDataLibPayload(scriptPath);
    SetUpModEnvironment(null, false);
    Environment.SetEnvironmentVariable("CMT_DATA_MODIFIED", null);
    Environment.SetEnvironmentVariable("CMT_COMPILING_FOR_G3M", null);
    Environment.SetEnvironmentVariable("CMT_SCRIPT_PATH", null);
}

void AutomaticParenting(DataLibLoader loader, bool usesDL)
{
	foreach (string objName in loader.AnimatronicObjects)
	{
		AssignParent(objName, "oAnimatronicParent");
	}
	
	foreach (string objName in loader.VentObjects)
	{
		AssignParent(objName, "oVentParent");
	}
	
	foreach (string objName in loader.MinigameObjects)
	{
		AssignParent(objName, "oMinigameParent");
	}
}

void CopyDirectory(string sourceDir, string destinationDir, bool filterForAssets = false)
{
    if (!Directory.Exists(sourceDir)) return;

    Directory.CreateDirectory(destinationDir);
    
    var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) 
    { 
        ".png", ".ogg", ".wav", ".json"
    };
    
    foreach (string file in Directory.GetFiles(sourceDir))
    {
        if (filterForAssets)
        {
            string ext = Path.GetExtension(file);
            if (!allowedExtensions.Contains(ext))
            {
                continue;
            }
        }
        string destFile = Path.Combine(destinationDir, Path.GetFileName(file));
        File.Copy(file, destFile, true);
    }

    foreach (string subDir in Directory.GetDirectories(sourceDir))
    {
        string destSubDir = Path.Combine(destinationDir, Path.GetFileName(subDir));
        CopyDirectory(subDir, destSubDir, filterForAssets);
    }
}