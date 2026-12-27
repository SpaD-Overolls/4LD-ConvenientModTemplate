using UndertaleModLib;
using UndertaleModLib.Models;
using UndertaleModLib.Util;
using static UndertaleModLib.Models.UndertaleSound;
using static UndertaleModLib.UndertaleData;
using System.Threading.Tasks;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UndertaleModLib.Decompiler;
using UndertaleModLib.Compiler;

// Original script is from Undertale Mod Tool
// Modified by SpaD_Overolls for use with UMP for Frickbear's 3

EnsureDataLoaded();

bool isCompiling = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CMT_COMPILING_FOR_G3M"));

int maxCount = 1;

UndertaleEmbeddedAudio audioFile = null;
bool usesAGRP = (Data.AudioGroups.Count > 0);

string scriptPath = Environment.GetEnvironmentVariable("CMT_SCRIPT_PATH");
string importFolder = Path.Combine(scriptPath, "assets", "Audio");
string[] dirFiles = Directory.GetFiles(importFolder, "*.*", SearchOption.AllDirectories)
                             .Where(f => f.EndsWith(".ogg", StringComparison.InvariantCultureIgnoreCase) || 
                                         f.EndsWith(".wav", StringComparison.InvariantCultureIgnoreCase))
                             .ToArray();

string folderName = new DirectoryInfo(importFolder).Name;

bool replaceSoundPropertiesCheck = true;

bool GeneralSound_embedSound = Environment.GetEnvironmentVariable("DATALIB_EMBED_AUDIO") == "True";
bool GeneralSound_decodeLoad = false;
bool GeneralSound_needAGRP = false;

maxCount = dirFiles.Length;

string modKey = Environment.GetEnvironmentVariable("DATALIB_MOD_KEY") ?? "";
Dictionary<string, string> pendingSubtitles = new();


static string ParseAudioGroup(string rootFolder, string filePath)
{
    string relativeDir = Path.GetDirectoryName(Path.GetRelativePath(rootFolder, filePath));
    string audioGroup = "audiogroup_default";

    if (!string.IsNullOrEmpty(relativeDir) && relativeDir != ".")
    {
        string[] parts = relativeDir.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length > 0)
        {
            audioGroup = parts[0];
        }
    }

    return audioGroup;
}

foreach (string file in dirFiles)
{
	string filename = Path.GetFileName(file);
	string soundName = Path.GetFileNameWithoutExtension(file);
	bool isOGG = Path.GetExtension(filename).ToLower() == ".ogg";
	bool embedSound = true;
	bool decodeLoad = isOGG ? GeneralSound_decodeLoad : false;
	
	// find subs
	string txtPath = Path.ChangeExtension(file, ".txt");
	string detectedSubtitle = null;
	if (File.Exists(txtPath))
	{
		string rawGmlArray = File.ReadAllText(txtPath).Trim().TrimEnd(';');
		if (!string.IsNullOrEmpty(rawGmlArray))
		{
			detectedSubtitle = rawGmlArray;
		}
	}
	
	
	int audioID = -1;
	int audioGroupID = -1;
	int embAudioID = -1;
	
	string audioGroupName = ParseAudioGroup(importFolder, file);
	bool isDefaultGroup = GeneralSound_embedSound ||
						  audioGroupName.Equals("audiogroup_default", StringComparison.OrdinalIgnoreCase) || 
						  audioGroupName.Equals("Default", StringComparison.OrdinalIgnoreCase);
	bool needAGRP = !isDefaultGroup;
	
	// Prefix stuff!
	string typePrefix = audioGroupName switch
	{
		"Music" => "mus_",
		"SoundEffects" => "sfx",
		"JumpScreams" => "sfx",
		_ => "voc_"
	};
	
	if (!soundName.StartsWith(typePrefix))
	{
		string fPrefix = string.IsNullOrEmpty(modKey) ? "" : $"{modKey}_";
		soundName = $"{typePrefix}{fPrefix}{soundName}";
	}
	
	// deathcoin
	if (audioGroupName == "Voicelines_Deathcoin" && !soundName.Contains("Deathcoin"))
	{
		soundName += "_Deathcoin";
	}
	
	// register subs into the sub queue
	if (detectedSubtitle is not null)
	{
		pendingSubtitles[soundName] = detectedSubtitle;
	}
	
	// Search for an existing sound with the given name.
	UndertaleSound existingSound = null;
	for (var i = 0; i < Data.Sounds.Count; i++)
	{
		if (Data.Sounds[i]?.Name?.Content == soundName)
		{
			existingSound = Data.Sounds[i];
			break;
		}
	}

	// Try to find an audiogroup, if needed.
	if (usesAGRP)
	{
		if (needAGRP)
		{
			if (audioGroupID == -1)
			{
				// Find the audio group we need.
				for (int i = 0; i < Data.AudioGroups.Count; i++)
				{
					if (Data.AudioGroups[i]?.Name?.Content == audioGroupName)
					{
						audioGroupID = i;
						break;
					}
				}
				
				// spa says:
				// if audio group doesnt exist, use default one
				// original script creates new ones but i dont want ppl to have this power
				// because im evil						:kanaglad:
				if (audioGroupID == -1)
				{
					audioGroupID = Data.GetBuiltinSoundGroupID();
					needAGRP = false;
				}
			}
		}
	}

	// If the audiogroup ID is for the builtin audiogroup ID, it's embedded in the main data file and doesn't need to be loaded.
	if (audioGroupID == Data.GetBuiltinSoundGroupID())
	{
		needAGRP = false;
	}
    
    // FOR COMPILING!
    if (isCompiling)
	{
		string targetGroupFolder = needAGRP ? $"audiogroup{audioGroupID}" : "audiogroup_default";
		
		string destDir = Path.Combine(scriptPath, "COMPILED_MOD", "assets", "Audio", targetGroupFolder);
		Directory.CreateDirectory(destDir);
		
		string newFilename = soundName + Path.GetExtension(file);
		string destFile = Path.Combine(destDir, newFilename);
        
		File.Copy(file, destFile, true);
		
		// dont modify anything
		continue;
	}
    
	// Create embedded audio entry if required.
	if (embedSound)
	{
		UndertaleEmbeddedAudio soundData = new() { Data = File.ReadAllBytes(file) };

		// Update data file with new embedded audio, or update the sound's external audio group file if needed.
		if (needAGRP)
		{
			// Load audiogroup into memory.
			UndertaleData audioGroupDat;
			string relativeAudioGroupPath;
			if (audioGroupID < Data.AudioGroups.Count && Data.AudioGroups[audioGroupID] is UndertaleAudioGroup { Path.Content: string customRelativePath })
			{
				relativeAudioGroupPath = customRelativePath;
			}
			else
			{
				relativeAudioGroupPath = $"audiogroup{audioGroupID}.dat";
			}
			string audioGroupPath = Paths.JoinVerifyWithinDirectory(Path.GetDirectoryName(FilePath), relativeAudioGroupPath);
			using (FileStream audioGroupReadStream = new(audioGroupPath, FileMode.Open, FileAccess.Read))
			{
				audioGroupDat = UndertaleIO.Read(audioGroupReadStream);
			}

			// Add the EmbeddedAudio entry to the audiogroup data.
			MainThreadAction(() =>
			{
				if (existingSound is not null && existingSound.GroupID == audioGroupID && existingSound.AudioID >= 0 && existingSound.AudioID < audioGroupDat.EmbeddedAudio.Count)
				{
					audioGroupDat.EmbeddedAudio[existingSound.AudioID] = soundData;
					audioID = existingSound.AudioID;
				}
				else
				{
					audioGroupDat.EmbeddedAudio.Add(soundData);
					audioID = audioGroupDat.EmbeddedAudio.Count - 1;
				}
			});

			// Write audio group back to disk.
			using FileStream audioGroupWriteStream = new(audioGroupPath, FileMode.Create);
			UndertaleIO.Write(audioGroupWriteStream, audioGroupDat);
		}
		else
		{
			// Update data file's embedded audio.
			MainThreadAction(() =>
			{
				Data.EmbeddedAudio.Add(soundData);
				if (existingSound is not null)
				{
					Data.EmbeddedAudio.Remove(existingSound.AudioFile);
				}
			});
			embAudioID = Data.EmbeddedAudio.Count - 1;
		}
	}

	// Determine sound flags.
	UndertaleSound.AudioEntryFlags flags = UndertaleSound.AudioEntryFlags.Regular;
	if (isOGG && embedSound && decodeLoad)
	{
		// OGG, embed, decode on load.
		flags = UndertaleSound.AudioEntryFlags.IsEmbedded | UndertaleSound.AudioEntryFlags.IsCompressed | UndertaleSound.AudioEntryFlags.Regular;
	}
	if (isOGG && embedSound && !decodeLoad)
	{
		// OGG, embed, not decode on load.
		flags = UndertaleSound.AudioEntryFlags.IsCompressed | UndertaleSound.AudioEntryFlags.Regular;
	}
	if (!isOGG)
	{
		// WAV, always embed.
		flags = UndertaleSound.AudioEntryFlags.IsEmbedded | UndertaleSound.AudioEntryFlags.Regular;
	}
	if (isOGG && !embedSound)
	{
		// OGG, external.
		flags = UndertaleSound.AudioEntryFlags.Regular;
		audioID = -1;
	}

	// Determine final embedded audio reference (or null).
	UndertaleEmbeddedAudio finalAudioReference = null;
	if (!embedSound)
	{
		finalAudioReference = null;
	}
	if (embedSound && !needAGRP)
	{
		finalAudioReference = Data.EmbeddedAudio[embAudioID];
	}
	if (embedSound && needAGRP)
	{
		finalAudioReference = null;
	}

	// Determine final audio group reference (or null).
	UndertaleAudioGroup finalGroupReference = null;
	if (!usesAGRP)
	{
		finalGroupReference = null;
	}
	else
	{
		finalGroupReference = needAGRP ? Data.AudioGroups[audioGroupID] : Data.AudioGroups[Data.GetBuiltinSoundGroupID()];
	}

	// Update/create actual sound asset.
	if (existingSound is null)
	{
		UndertaleSound newSound = new()
		{
			Flags = flags,
			Effects = 0,
			Volume = 1.0f,
			Pitch = 1.0f,
			AudioID = audioID,
			AudioFile = finalAudioReference,
			AudioGroup = finalGroupReference,
			GroupID = needAGRP ? audioGroupID : Data.GetBuiltinSoundGroupID()
		};
		MainThreadAction(() =>
		{
			newSound.Name = Data.Strings.MakeString(soundName);
			newSound.Type = isOGG ? Data.Strings.MakeString(".ogg") : Data.Strings.MakeString(".wav");
			newSound.File = Data.Strings.MakeString(filename);
			Data.Sounds.Add(newSound);
			Project?.MarkAssetForExport(newSound);
		});
	}
	else if (replaceSoundPropertiesCheck)
	{
		MainThreadAction(() =>
		{
			existingSound.Flags = flags;
			existingSound.Type = isOGG ? Data.Strings.MakeString(".ogg") : Data.Strings.MakeString(".wav");
			existingSound.File = Data.Strings.MakeString(filename);
			existingSound.Effects = 0;
			existingSound.Volume = 1.0f;
			existingSound.Pitch = 1.0f;
			existingSound.AudioID = audioID;
			existingSound.AudioFile = finalAudioReference;
			existingSound.AudioGroup = finalGroupReference;
			existingSound.GroupID = needAGRP ? audioGroupID : Data.GetBuiltinSoundGroupID();
			Project?.MarkAssetForExport(existingSound);
		});
	}
	else
	{
		MainThreadAction(() =>
		{
			existingSound.AudioFile = finalAudioReference;
			existingSound.AudioID = audioID;
			Project?.MarkAssetForExport(existingSound);
		});
	}
}

// Subtitle injection
if (pendingSubtitles.Count > 0)
{
    StringBuilder casesBuilder = new();
    foreach (var kvp in pendingSubtitles)
    {
        casesBuilder.AppendLine();
        casesBuilder.AppendLine($"case {kvp.Key}:");
        casesBuilder.AppendLine($"  return {kvp.Value};");
        casesBuilder.AppendLine($"  break;");
    }

    if (casesBuilder.Length <= 0) return;
    
    if (isCompiling) // make a payload
    {
        casesBuilder.Insert(0, "/// PATCH\n\n\n/// AFTER\n    switch (arg0)\n    {\n/// CODE\n");
        casesBuilder.AppendLine("/// END");
        
        string outputPath = Path.Combine(scriptPath, "code", "dl_GlobalScript_VoiceLineSubtitles.gml");
        File.WriteAllText(outputPath, casesBuilder.ToString());
    }
    else // inject directly
    {
        UndertaleCode codeEntry = Data.Code.ByName("gml_GlobalScript_VoiceLineSubtitles");

        if (codeEntry != null)
        {
            GlobalDecompileContext decompileContext = new(Data);
            Underanalyzer.Decompiler.IDecompileSettings decompileSettings = new Underanalyzer.Decompiler.DecompileSettings();
            string gmlSource = new Underanalyzer.Decompiler.DecompileContext(decompileContext, codeEntry, decompileSettings).DecompileToString();
        
            int switchIndex = gmlSource.IndexOf("switch (arg0)");
            if (switchIndex != -1)
            {
                int openBraceIndex = gmlSource.IndexOf('{', switchIndex);
                if (openBraceIndex != -1)
                {
                    gmlSource = gmlSource.Insert(openBraceIndex + 1, casesBuilder.ToString());

                    UndertaleModLib.Compiler.CompileGroup compileGroup = new(Data);
                    compileGroup.QueueCodeReplace(codeEntry, gmlSource);
                    var result = compileGroup.Compile();

                    if (!result.Successful)
                    {
                        throw new Exception($"Subtitle compile failed:\n{result.PrintAllErrors(false)}");
                    }
                }
            }
        
        }
    }
}