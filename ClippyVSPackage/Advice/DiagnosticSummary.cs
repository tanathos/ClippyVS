using System;
using System.Collections.Generic;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// What the Error List holds at a given moment: how many errors and warnings, and which diagnostic codes
    /// </summary>
    internal sealed class DiagnosticSummary
    {
        private readonly Dictionary<string, int> _codes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public static DiagnosticSummary Empty { get; } = new DiagnosticSummary();

        public int Errors { get; private set; }

        public int Warnings { get; private set; }

        /// <summary>
        /// How many diagnostics (errors and warnings) there are for each code
        /// </summary>
        public IReadOnlyDictionary<string, int> Codes => _codes;

        public void AddError(string code) { Errors++; AddCode(code); }

        public void AddWarning(string code) { Warnings++; AddCode(code); }

        private void AddCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return;

            _codes.TryGetValue(code, out int count);
            _codes[code] = count + 1;
        }
    }
}
