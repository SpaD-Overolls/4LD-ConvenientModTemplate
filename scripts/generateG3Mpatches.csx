using G3MLib.Modding.Patching;

EnsureDataLoaded();

string scriptPath = Environment.GetEnvironmentVariable("CMT_SCRIPT_PATH");
string gameDir = Path.GetDirectoryName(FilePath);
string modifiedDir = Path.Combine(gameDir, ".cmt_modified");
string compiledModPath = Path.Combine(scriptPath, "COMPILED_MOD");

if (Directory.Exists(modifiedDir))
{
    foreach (string modFilePath in Directory.GetFiles(modifiedDir))
    {
        string fileName = Path.GetFileName(modFilePath);
        string origFilePath = Path.Combine(gameDir, fileName);

        // redirect non-standard data.win names
        if (fileName == "data.win")
            origFilePath = Path.Combine(gameDir, Path.GetFileName(FilePath));

        string patchFileName = $"{Path.GetFileNameWithoutExtension(fileName)}.g3mpatch";
        string patchOutputPath = Path.Combine(compiledModPath, patchFileName);

        var result = Task.Run(() => PatchService.CreatePatchAsync(origFilePath, modFilePath, patchOutputPath)).GetAwaiter().GetResult();

        if (!result.Success)
        {
            throw new ScriptException($"Failed to create patch for {fileName}: {result.Error}");
        }
    }
}