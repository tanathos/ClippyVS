using System.IO;
using System.Linq;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// The situation a tip is chosen for
    /// </summary>
    internal sealed class AdviceContext
    {
        public AdviceContext(AdviceEvent @event, string documentPath = null)
        {
            Event = @event;
            DocumentPath = documentPath;
        }

        public AdviceEvent Event { get; }

        public string DocumentPath { get; }

        public string Extension => string.IsNullOrEmpty(DocumentPath) ? string.Empty : Path.GetExtension(DocumentPath).ToLowerInvariant();

        public string FileName => string.IsNullOrEmpty(DocumentPath) ? string.Empty : Path.GetFileName(DocumentPath);

        /// <summary>
        /// The Error List after a build
        /// </summary>
        public DiagnosticSummary Diagnostics { get; set; } = DiagnosticSummary.Empty;

        /// <summary>
        /// Failed builds in a row, this one included (0 after a successful build)
        /// </summary>
        public int ConsecutiveBuildFailures { get; set; }

        /// <summary>
        /// For a successful build: how many builds had failed in a row before it
        /// </summary>
        public int PreviousBuildFailures { get; set; }

        /// <summary>
        /// What the analysis of the file found (C# files only)
        /// </summary>
        public System.Collections.Generic.IReadOnlyList<CodeFinding> Findings { get; set; } = new CodeFinding[0];

        public CodeFinding FindingById(string id) => string.IsNullOrEmpty(id) ? null : Findings.FirstOrDefault(f => f.Id == id);
    }
}
