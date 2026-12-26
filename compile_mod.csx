#load "scripts/isG3M.csx"
#load "scripts/main.csx"

Environment.SetEnvironmentVariable("CMT_COMPILING_FOR_G3M", null);
Environment.SetEnvironmentVariable("CMT_SCRIPT_PATH", Path.GetDirectoryName(ScriptPath));

// remnant of when the script used to generate a g3mpatch instead of repackaging g3m-translated scripts.
if (!IsG3M())
{
    /*bool emergencyCancel = !ScriptQuestion("This script is intended for G3M Studio. UndertaleModTool cannot generate G3M patches, meaning you will have to generate those manually in G3M.\nDo you wish to continue?");
    
    if (emergencyCancel)
    {
        return;
    }*/
    
    Environment.SetEnvironmentVariable("CMT_COMPILING_FOR_G3M", "UTMT");
}
else
{
    Environment.SetEnvironmentVariable("CMT_COMPILING_FOR_G3M", "G3MS");
}

Build(true);