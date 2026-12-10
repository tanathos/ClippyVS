namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// Remembers how the builds are going, to tell "first failure" from "third in a row"
    /// </summary>
    internal sealed class BuildTracker
    {
        private int _consecutiveFailures;

        public AdviceContext OnBuildDone(bool succeeded, DiagnosticSummary diagnostics)
        {
            int previousFailures = 0;

            if (succeeded)
            {
                previousFailures = _consecutiveFailures;
                _consecutiveFailures = 0;
            }
            else
            {
                _consecutiveFailures++;
            }

            return new AdviceContext(succeeded ? AdviceEvent.BuildSucceeded : AdviceEvent.BuildFailed)
            {
                Diagnostics = diagnostics ?? DiagnosticSummary.Empty,
                ConsecutiveBuildFailures = _consecutiveFailures,
                PreviousBuildFailures = previousFailures
            };
        }
    }
}
