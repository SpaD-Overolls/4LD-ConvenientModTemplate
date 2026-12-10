using System.IO;
using System.Text;
using System.Text.RegularExpressions;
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
    Environment.SetEnvironmentVariable("DATALIB_EMBED_AUDIO", forceExport ? "False" : mod?.embed_audio.ToString());
    Environment.SetEnvironmentVariable("DATALIB_EMBED_SPRITES", forceExport ? "False" : mod?.embed_sprites.ToString());
}

// generating a gml_Object_DataLib_Create_0.gml with all the entries
void GenerateDataLibPayload(string modKey, string scriptPath)
{
	if (String.IsNullOrEmpty(modKey)) return;
	
	string dataDir = Path.Combine(scriptPath, "data");
	string codeDir = Path.Combine(scriptPath, "code");
	Directory.CreateDirectory(codeDir);
	
	string outputPath = Path.Combine(codeDir, "gml_Object_DataLib_Create_0.gml");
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
	
	if (Directory.Exists(dataDir))
	{
		foreach (string subDir in Directory.GetDirectories(dataDir))
		{
			string registerType = Path.GetFileName(subDir).ToLowerInvariant();

			foreach (string file in Directory.GetFiles(subDir, "*.gml", SearchOption.AllDirectories))
			{
				string content = File.ReadAllText(file).Trim();
				if (string.IsNullOrEmpty(content)) continue;

				payload.AppendLine();
				payload.AppendLine($"register_{registerType}({{");
				payload.AppendLine(content);
				payload.AppendLine("});");
			}
		}
	}
	
	payload.AppendLine("/// END");
	File.WriteAllText(outputPath, payload.ToString());
}

void CleanUpDataLibPayload(string scriptPath)
{
	string outputPath = Path.Combine(scriptPath, "code", "gml_Object_DataLib_Create_0.gml");
	if (File.Exists(outputPath))
	{
		File.Delete(outputPath);
	}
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