#load "scripts/main.csx"

Environment.SetEnvironmentVariable("CMT_COMPILING_FOR_G3M", null);
Environment.SetEnvironmentVariable("CMT_SCRIPT_PATH", Path.GetDirectoryName(ScriptPath));

Build(true);