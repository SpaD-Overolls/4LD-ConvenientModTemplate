using System;
using System.IO;
using System.Linq;
using G3MLib.DataFile;
using G3MLib.DataFile.Models;
using static G3MLib.DataFile.Models.GameMakerSound;
using static G3MLib.DataFile.GameMakerData;

EnsureDataLoaded();

string targetFileName = Path.GetFileName(FilePath);
string groupBaseName = Path.GetFileNameWithoutExtension(FilePath);
bool isDataWin = !(targetFileName.StartsWith("audiogroup", StringComparison.OrdinalIgnoreCase) &&
                   targetFileName.EndsWith(".dat", StringComparison.OrdinalIgnoreCase));

string folderName = isDataWin ? "audiogroup_default" : groupBaseName;
string modDir = Path.Combine(Path.GetDirectoryName(ScriptPath), "..");
string audioDir = Path.Combine(modDir, "assets", "Audio", folderName);

if (!Directory.Exists(audioDir))
    return;

string[] audioFiles = Directory.GetFiles(audioDir, "*.*", SearchOption.TopDirectoryOnly)
    .Where(f => f.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase) ||
                f.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
    .ToArray();

if (audioFiles.Length == 0)
    return;

int groupId = 0;
if (!isDataWin && groupBaseName.Length > "audiogroup".Length && int.TryParse(groupBaseName.Substring("audiogroup".Length), out int parsedId))
{
    groupId = parsedId;
}

string dataWinPath = Path.Combine(Path.GetDirectoryName(FilePath), "data.win");
GameMakerData targetData = Data;
if (!isDataWin)
{
    using FileStream fs = new(dataWinPath, FileMode.Open, FileAccess.Read);
    targetData = GameMakerIO.Read(fs);
}

foreach (string file in audioFiles)
{
    string soundName = Path.GetFileNameWithoutExtension(file);
    string filename = Path.GetFileName(file);
    bool isOGG = Path.GetExtension(file).Equals(".ogg", StringComparison.OrdinalIgnoreCase);
    byte[] audioBytes = File.ReadAllBytes(file);

    GameMakerSound sound = targetData.Sounds.ByName(soundName);
    bool isNew = sound == null;

    if (isNew)
    {
        sound = new GameMakerSound
        {
            Name = targetData.Strings.MakeString(soundName),
            Volume = 1.0f,
            Pitch = 1.0f,
            Preload = true
        };
        targetData.Sounds.Add(sound);
    }

    int targetAudioId = (!isNew && sound.GroupID == groupId && sound.AudioID >= 0)
        ? sound.AudioID
        : Data.EmbeddedAudio.Count;

    while (Data.EmbeddedAudio.Count <= targetAudioId)
        Data.EmbeddedAudio.Add(new GameMakerEmbeddedAudio { Data = Array.Empty<byte>() });
    
    Data.EmbeddedAudio[targetAudioId] = new GameMakerEmbeddedAudio { Data = audioBytes };
    
    sound.File = targetData.Strings.MakeString(filename);
    sound.Type = targetData.Strings.MakeString(isOGG ? ".ogg" : ".wav");
    sound.Flags = isOGG
        ? (AudioEntryFlags.IsCompressed | AudioEntryFlags.Regular)
        : (AudioEntryFlags.IsEmbedded | AudioEntryFlags.Regular);
    sound.AudioID = targetAudioId;
    sound.AudioFile = isDataWin ? Data.EmbeddedAudio[targetAudioId] : null;
    sound.GroupID = groupId;
    if (targetData.AudioGroups != null && groupId < targetData.AudioGroups.Count)
        sound.AudioGroup = targetData.AudioGroups[groupId];
}

if (!isDataWin)
{
    string tempDataWinPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}_data.win");
    using (FileStream fs = new(tempDataWinPath, FileMode.Create, FileAccess.Write))
        GameMakerIO.Write(fs, targetData);
    
    File.Move(tempDataWinPath, dataWinPath, overwrite: true);
}