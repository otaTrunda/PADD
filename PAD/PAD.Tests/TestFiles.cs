using System;
using System.IO;

namespace PAD.Tests
{
    /// <summary>
    /// Locates the test case files, independently of the operating system and of the build output folder.
    /// </summary>
    public static class TestFiles
    {
        /// <summary>
        /// Folder of the test project (the build output is in bin/{Configuration}/{TargetFramework} below it).
        /// </summary>
        private static readonly string ProjectFolder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));

        /// <summary>
        /// Gets the full path of a file given by its path relative to the test project folder.
        /// </summary>
        /// <param name="pathParts">Folders and the file name, relative to the test project folder.</param>
        /// <returns>Full path of the file.</returns>
        public static string GetPath(params string[] pathParts)
        {
            return Path.Combine(ProjectFolder, Path.Combine(pathParts));
        }
    }
}
