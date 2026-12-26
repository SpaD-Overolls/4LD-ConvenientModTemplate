using System.IO;
using System.Text;
using G3MLib.DataFile.Models;

void AssignParent(string ChildName, string ParentName)
{
	GameMakerGameObject childObj = Data.GameObjects.ByName(ChildName);
	GameMakerGameObject parentObj = Data.GameObjects.ByName(ParentName);
	if (childObj != null && parentObj != null)
	{
		childObj.ParentId = parentObj;
	}
}

//idk if this is used in the g3m scripts but keeping just in case
string ParseCharacterKey(string key, string modKey)
{
	if (key.StartsWith("c_"))
		return key;
	
	return $"c_{modKey.ToUpperInvariant()}_{key.ToLowerInvariant()}";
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