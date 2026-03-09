using System.IO;

namespace ChocoNegi.UnityTerminal.Editor
{
    public static class PathUtils
    {
        /// <summary>
        /// Resolve relative path to distiguish between development and package.<br/>
        /// Start from <see cref="TerminalConstants.PACKAGE_NAME"/>
        /// </summary>
        /// <param name="relativePath">The relative path.</param>
        /// <returns>The full path of the asset.</returns>
        public static string ResolveAssetRelativePath(string relativePath)
        {
            return Path.Combine("Packages", TerminalConstants.PACKAGE_NAME, relativePath).Replace("\\", "/");
        }
    }
}