using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// Reads a source file from disk and inspects it, off the UI thread. The code never leaves the machine.
    /// </summary>
    internal sealed class CodeAnalyzer
    {
        /// <summary>
        /// Bigger files are most likely generated: nobody wants advice about them
        /// </summary>
        private const long MaxFileBytes = 500 * 1024;

        private static readonly TimeSpan MinTimeBetweenAnalyses = TimeSpan.FromSeconds(30);

        private readonly Dictionary<string, DateTime> _lastAnalysis = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        public Task<IReadOnlyList<CodeFinding>> AnalyzeAsync(string path)
        {
            // A file saved over and over is analyzed once in a while, not on every save
            lock (_lastAnalysis)
            {
                if (_lastAnalysis.TryGetValue(path, out DateTime last) && DateTime.UtcNow - last < MinTimeBetweenAnalyses)
                    return Task.FromResult<IReadOnlyList<CodeFinding>>(new CodeFinding[0]);

                _lastAnalysis[path] = DateTime.UtcNow;
            }

            return Task.Run(() => Analyze(path));
        }

        private static IReadOnlyList<CodeFinding> Analyze(string path)
        {
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists || file.Length > MaxFileBytes)
                    return new CodeFinding[0];

                return CSharpInspector.Inspect(File.ReadAllText(path));
            }
            catch (Exception ex)
            {
                // Advice is optional: a locked file or a missing Roslyn is no reason to bother the user
                Debug.WriteLine("ClippyVS: could not analyze " + path + ": " + ex.Message);
                return new CodeFinding[0];
            }
        }
    }
}
