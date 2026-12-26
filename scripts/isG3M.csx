using System;
using System.Diagnostics;

bool IsG3M()
{
    string procName = Process.GetCurrentProcess().ProcessName;
    if (procName.Contains("G3M", StringComparison.OrdinalIgnoreCase))
        return true;

    return false;
}