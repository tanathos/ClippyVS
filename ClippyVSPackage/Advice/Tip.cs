using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.IO;
using System.Linq;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// What just happened in the IDE
    /// </summary>
    internal enum AdviceEvent
    {
        FileOpened,
        FileSaved,
        BuildSucceeded,
        BuildFailed,
        DebuggerBreakpoint,
        DebuggerException
    }

    /// <summary>
    /// How much Clippy is allowed to talk
    /// </summary>
    internal enum Chattiness
    {
        Off,
        Quiet,
        Normal,
        Chatty
    }

    /// <summary>
    /// What the "Show me" button of a tip does
    /// </summary>
    internal enum TipAction
    {
        None,
        ShowErrorList
    }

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
    }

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

    /// <summary>
    /// A piece of advice, as written in tips.json
    /// </summary>
    internal sealed class Tip
    {
        /// <summary>
        /// Stable identifier: it is what "don't show this again" remembers, so it must never change once released
        /// </summary>
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("event"), JsonConverter(typeof(StringEnumConverter))]
        public AdviceEvent Event { get; set; }

        /// <summary>
        /// File extensions (with the dot) the tip applies to. Empty means any file.
        /// </summary>
        [JsonProperty("extensions")]
        public string[] Extensions { get; set; } = new string[0];

        /// <summary>
        /// Extra requirements, for tips that only make sense in a specific situation
        /// </summary>
        [JsonProperty("when")]
        public TipCondition When { get; set; } = new TipCondition();

        /// <summary>
        /// Among the tips that apply, only the ones with the highest priority are considered:
        /// a tip about the exact error beats a generic joke.
        /// </summary>
        [JsonProperty("priority")]
        public int Priority { get; set; }

        /// <summary>
        /// The message. Placeholders: {fileName}, {errorCount}, {warningCount}, {failedBuilds}, {errorCode}.
        /// </summary>
        [JsonProperty("text")]
        public string Text { get; set; }

        /// <summary>
        /// Relative chance of being picked among the tips with the same priority
        /// </summary>
        [JsonProperty("weight")]
        public double Weight { get; set; } = 1;

        /// <summary>
        /// Minutes before the same tip can be shown again
        /// </summary>
        [JsonProperty("cooldownMinutes")]
        public int CooldownMinutes { get; set; } = 240;

        /// <summary>
        /// A button that takes the user to what the tip is about
        /// </summary>
        [JsonProperty("action"), JsonConverter(typeof(StringEnumConverter))]
        public TipAction Action { get; set; }

        [JsonProperty("actionText")]
        public string ActionText { get; set; } = "Show me";

        public bool AppliesTo(AdviceContext context)
        {
            if (context.Event != Event)
                return false;

            bool extensionMatches = Extensions == null
                || Extensions.Length == 0
                || Extensions.Contains(context.Extension, StringComparer.OrdinalIgnoreCase);

            return extensionMatches && (When == null || When.IsMet(context));
        }

        public string Render(AdviceContext context)
        {
            return Text
                .Replace("{fileName}", context.FileName)
                .Replace("{errorCount}", context.Diagnostics.Errors.ToString())
                .Replace("{warningCount}", context.Diagnostics.Warnings.ToString())
                .Replace("{failedBuilds}", context.ConsecutiveBuildFailures.ToString())
                .Replace("{errorCode}", When?.MatchedCode(context) ?? string.Empty);
        }
    }
}
