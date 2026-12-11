using Recoding.ClippyVSPackage.Advice;
using System;
using System.Collections.Generic;
using System.IO;

namespace Recoding.ClippyVSPackage.Tests
{
    internal static class TestData
    {
        /// <summary>
        /// The tips.json that ships with the extension
        /// </summary>
        public static IReadOnlyList<Tip> ShippedTips()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "tips.json");
            return TipCatalog.Parse(File.ReadAllText(path));
        }

        public static readonly DateTime Start = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);

        public static DiagnosticSummary Diagnostics(int errors, int warnings, params string[] errorCodes)
        {
            var summary = new DiagnosticSummary();

            for (int i = 0; i < errors; i++)
                summary.AddError(i < errorCodes.Length ? errorCodes[i] : "CS9999");

            for (int i = 0; i < warnings; i++)
                summary.AddWarning("CS8600");

            return summary;
        }
    }
}
