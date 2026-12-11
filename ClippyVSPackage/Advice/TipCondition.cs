using Newtonsoft.Json;
using System.Linq;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// Extra requirements of a tip, beyond the event and the file type. All the ones that are set must hold.
    /// </summary>
    internal sealed class TipCondition
    {
        [JsonProperty("minErrors")]
        public int MinErrors { get; set; }

        [JsonProperty("minWarnings")]
        public int MinWarnings { get; set; }

        [JsonProperty("minConsecutiveFailures")]
        public int MinConsecutiveFailures { get; set; }

        [JsonProperty("minPreviousFailures")]
        public int MinPreviousFailures { get; set; }

        /// <summary>
        /// The analysis of the file found this (one of the ids of CodeFindings)
        /// </summary>
        [JsonProperty("finding")]
        public string Finding { get; set; }

        /// <summary>
        /// At least one of these diagnostic codes (CS1002...) is in the Error List
        /// </summary>
        [JsonProperty("anyErrorCode")]
        public string[] AnyErrorCode { get; set; } = new string[0];

        public bool IsMet(AdviceContext context)
        {
            return context.Diagnostics.Errors >= MinErrors
                && context.Diagnostics.Warnings >= MinWarnings
                && context.ConsecutiveBuildFailures >= MinConsecutiveFailures
                && context.PreviousBuildFailures >= MinPreviousFailures
                && (string.IsNullOrEmpty(Finding) || context.FindingById(Finding) != null)
                && (AnyErrorCode == null || AnyErrorCode.Length == 0 || MatchedCode(context) != null);
        }

        /// <summary>
        /// The first of the wanted codes that is in the Error List
        /// </summary>
        public string MatchedCode(AdviceContext context)
        {
            return AnyErrorCode?.FirstOrDefault(code => context.Diagnostics.Codes.ContainsKey(code));
        }
    }
}
