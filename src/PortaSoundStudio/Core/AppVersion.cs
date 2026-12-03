using System;
using System.Reflection;

namespace PSS790Player.Core
{
    /// <summary>
    /// Single source of truth for the displayed app version: read at runtime from
    /// the assembly version set in PortaSoundStudio.csproj (&lt;Version&gt; /
    /// &lt;AssemblyVersion&gt;). Bump the csproj only; the About modal and header
    /// pick it up automatically. The fallback literal is only used if the
    /// assembly version cannot be read.
    /// </summary>
    public static class AppVersion
    {
        public static string Current
        {
            get
            {
                try
                {
                    var version = typeof(AppVersion).Assembly.GetName().Version;
                    if (version != null)
                    {
                        return version.ToString(3);
                    }
                }
                catch { }
                return "3.1.7";
            }
        }
    }
}
