using Recoding.ClippyVSPackage.Advice;
using System;
using Xunit;

namespace Recoding.ClippyVSPackage.Tests
{
    /// <summary>
    /// The tips triggered by builds and the debugger, with the shipped tips.json
    /// </summary>
    public class BuildAdviceTests
    {
        private static readonly System.Collections.Generic.IReadOnlyList<Tip> Tips = TestData.ShippedTips();

        private static Tip Choose(AdviceContext context)
            => new AdviceScheduler(Tips, null, new FakeClock().AsFunc(), new Random(7)).Choose(context, Chattiness.Chatty);

        [Fact]
        public void The_tracker_counts_failures_in_a_row_and_resets_on_success()
        {
            var tracker = new BuildTracker();

            Assert.Equal(1, tracker.OnBuildDone(false, TestData.Diagnostics(1, 0)).ConsecutiveBuildFailures);
            Assert.Equal(2, tracker.OnBuildDone(false, TestData.Diagnostics(1, 0)).ConsecutiveBuildFailures);

            AdviceContext success = tracker.OnBuildDone(true, TestData.Diagnostics(0, 0));
            Assert.Equal(AdviceEvent.BuildSucceeded, success.Event);
            Assert.Equal(0, success.ConsecutiveBuildFailures);
            Assert.Equal(2, success.PreviousBuildFailures);

            Assert.Equal(0, tracker.OnBuildDone(true, TestData.Diagnostics(0, 0)).PreviousBuildFailures);
        }

        [Fact]
        public void A_plain_failed_build_gets_the_generic_tip_with_the_number_of_errors()
        {
            var tracker = new BuildTracker();
            AdviceContext context = tracker.OnBuildDone(false, TestData.Diagnostics(2, 0));

            Tip tip = Choose(context);

            Assert.Equal("build-failed", tip.Id);
            Assert.Contains("2", tip.Render(context));
            Assert.Equal(TipAction.ShowErrorList, tip.Action);
        }

        [Fact]
        public void A_known_error_code_beats_the_generic_tip()
        {
            var tracker = new BuildTracker();
            AdviceContext context = tracker.OnBuildDone(false, TestData.Diagnostics(1, 0, "CS1002"));

            Tip tip = Choose(context);

            Assert.Equal("build-cs1002", tip.Id);
            Assert.StartsWith("CS1002:", tip.Render(context));
        }

        [Fact]
        public void Error_codes_are_matched_ignoring_case()
        {
            var context = new AdviceContext(AdviceEvent.BuildFailed) { Diagnostics = TestData.Diagnostics(1, 0, "cs0246"), ConsecutiveBuildFailures = 1 };

            Assert.Equal("build-cs0246", Choose(context).Id);
        }

        [Fact]
        public void Three_failures_in_a_row_get_their_own_tip()
        {
            var tracker = new BuildTracker();
            tracker.OnBuildDone(false, TestData.Diagnostics(3, 0));
            tracker.OnBuildDone(false, TestData.Diagnostics(3, 0));
            AdviceContext third = tracker.OnBuildDone(false, TestData.Diagnostics(3, 0));

            Tip tip = Choose(third);

            Assert.Equal("build-failed-repeat", tip.Id);
            Assert.StartsWith("3 failed builds", tip.Render(third));
        }

        [Fact]
        public void A_build_that_works_after_failures_is_celebrated_but_not_the_next_one()
        {
            var tracker = new BuildTracker();
            tracker.OnBuildDone(false, TestData.Diagnostics(1, 0));

            Assert.Equal("build-fixed", Choose(tracker.OnBuildDone(true, TestData.Diagnostics(0, 0))).Id);
            Assert.Null(Choose(tracker.OnBuildDone(true, TestData.Diagnostics(0, 0))));
        }

        [Fact]
        public void Many_warnings_are_mentioned_few_are_not()
        {
            var tracker = new BuildTracker();

            AdviceContext many = tracker.OnBuildDone(true, TestData.Diagnostics(0, 30));
            Assert.Equal("build-warnings", Choose(many).Id);
            Assert.Contains("30 warnings", Choose(many).Render(many));

            Assert.Null(Choose(tracker.OnBuildDone(true, TestData.Diagnostics(0, 5))));
        }

        [Fact]
        public void A_failed_build_with_an_empty_error_list_gets_no_tip()
        {
            var context = new AdviceContext(AdviceEvent.BuildFailed) { Diagnostics = TestData.Diagnostics(0, 0), ConsecutiveBuildFailures = 1 };

            Assert.Null(Choose(context));
        }

        [Fact]
        public void The_debugger_events_have_tips()
        {
            Assert.Equal("debug-breakpoint", Choose(new AdviceContext(AdviceEvent.DebuggerBreakpoint)).Id);
            Assert.Equal("debug-exception", Choose(new AdviceContext(AdviceEvent.DebuggerException)).Id);
        }
    }
}
