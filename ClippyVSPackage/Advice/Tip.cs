using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Linq;

namespace Recoding.ClippyVSPackage.Advice
{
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

        /// <summary>
        /// The event the tip is for. A tip that fits several uses "events" instead (or as well).
        /// </summary>
        [JsonProperty("event"), JsonConverter(typeof(StringEnumConverter))]
        public AdviceEvent? Event { get; set; }

        [JsonProperty("events", ItemConverterType = typeof(StringEnumConverter))]
        public AdviceEvent[] Events { get; set; } = new AdviceEvent[0];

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
        /// The message. Placeholders: {fileName}, {errorCount}, {warningCount}, {failedBuilds}, {errorCode}, and for code findings {symbol}, {line}, {count}.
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
            bool eventMatches = context.Event == Event || (Events != null && Events.Contains(context.Event));
            if (!eventMatches)
                return false;

            bool extensionMatches = Extensions == null
                || Extensions.Length == 0
                || Extensions.Contains(context.Extension, StringComparer.OrdinalIgnoreCase);

            return extensionMatches && (When == null || When.IsMet(context));
        }

        /// <summary>
        /// The finding this tip is about
        /// </summary>
        public CodeFinding Finding(AdviceContext context) => context.FindingById(When?.Finding);

        public string Render(AdviceContext context)
        {
            return Text
                .Replace("{fileName}", context.FileName)
                .Replace("{errorCount}", context.Diagnostics.Errors.ToString())
                .Replace("{warningCount}", context.Diagnostics.Warnings.ToString())
                .Replace("{failedBuilds}", context.ConsecutiveBuildFailures.ToString())
                .Replace("{errorCode}", When?.MatchedCode(context) ?? string.Empty)
                .Replace("{symbol}", Finding(context)?.Symbol ?? string.Empty)
                .Replace("{line}", Finding(context)?.Line.ToString() ?? string.Empty)
                .Replace("{count}", Finding(context)?.Count.ToString() ?? string.Empty);
        }
    }
}
