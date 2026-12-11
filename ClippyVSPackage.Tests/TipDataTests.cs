using Recoding.ClippyVSPackage.Advice;
using System;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Recoding.ClippyVSPackage.Tests
{
    /// <summary>
    /// tips.json is edited by hand: these tests catch the typos
    /// </summary>
    public class TipDataTests
    {
        private static readonly System.Collections.Generic.IReadOnlyList<Tip> Tips = TestData.ShippedTips();

        [Fact]
        public void The_shipped_file_loads_and_has_tips()
        {
            Assert.NotEmpty(Tips);
        }

        [Fact]
        public void Every_id_is_unique()
        {
            var duplicates = Tips.GroupBy(t => t.Id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();

            Assert.Empty(duplicates);
        }

        [Fact]
        public void Every_tip_has_a_text_and_an_event()
        {
            foreach (Tip tip in Tips)
            {
                Assert.False(string.IsNullOrWhiteSpace(tip.Text), tip.Id + " has no text");
                Assert.True(tip.Event.HasValue || tip.Events.Length > 0, tip.Id + " has no event");
            }
        }

        [Fact]
        public void Extensions_start_with_a_dot()
        {
            foreach (Tip tip in Tips)
                Assert.All(tip.Extensions, e => Assert.StartsWith(".", e));
        }

        [Fact]
        public void Findings_named_in_tips_exist()
        {
            string[] known = typeof(CodeFindings)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => (string)f.GetRawConstantValue())
                .ToArray();

            foreach (Tip tip in Tips.Where(t => !string.IsNullOrEmpty(t.When?.Finding)))
                Assert.Contains(tip.When.Finding, known);
        }

        [Fact]
        public void Every_code_finding_has_a_tip()
        {
            string[] known = typeof(CodeFindings)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => (string)f.GetRawConstantValue())
                .ToArray();

            foreach (string finding in known)
                Assert.Contains(Tips, t => t.When?.Finding == finding);
        }

        [Fact]
        public void Placeholders_are_known_ones()
        {
            string[] known = { "{fileName}", "{errorCount}", "{warningCount}", "{failedBuilds}", "{errorCode}", "{symbol}", "{line}", "{count}" };

            foreach (Tip tip in Tips)
            {
                var found = System.Text.RegularExpressions.Regex.Matches(tip.Text, @"\{[A-Za-z]+\}").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value);
                Assert.All(found, p => Assert.Contains(p, known));
            }
        }

        [Fact]
        public void Tips_with_an_action_have_a_button_text()
        {
            foreach (Tip tip in Tips.Where(t => t.Action != TipAction.None))
                Assert.False(string.IsNullOrWhiteSpace(tip.ActionText), tip.Id + " has an action but no button text");
        }

        [Fact]
        public void Weights_and_cooldowns_make_sense()
        {
            foreach (Tip tip in Tips)
            {
                Assert.True(tip.Weight > 0, tip.Id + " has no weight");
                Assert.True(tip.CooldownMinutes >= 0, tip.Id + " has a negative cooldown");
            }
        }

        [Fact]
        public void Invalid_entries_are_dropped_instead_of_breaking_the_file()
        {
            var tips = TipCatalog.Parse("{\"tips\":[{\"id\":\"\",\"text\":\"a\"},{\"id\":\"b\",\"text\":\"\"},{\"id\":\"ok\",\"event\":\"FileOpened\",\"text\":\"hi {fileName}\"}]}");

            Assert.Single(tips);
            Assert.Equal("hi Foo.CS", tips[0].Render(new AdviceContext(AdviceEvent.FileOpened, @"C:\x\Foo.CS")));
        }

        [Fact]
        public void A_tip_can_name_a_single_event_or_a_list()
        {
            var tips = TipCatalog.Parse("{\"tips\":[{\"id\":\"one\",\"event\":\"FileSaved\",\"text\":\"a\"},{\"id\":\"many\",\"events\":[\"FileOpened\",\"BuildFailed\"],\"text\":\"b\"}]}");

            Assert.True(tips[0].AppliesTo(new AdviceContext(AdviceEvent.FileSaved)));
            Assert.False(tips[0].AppliesTo(new AdviceContext(AdviceEvent.FileOpened)));
            Assert.True(tips[1].AppliesTo(new AdviceContext(AdviceEvent.FileOpened)));
            Assert.True(tips[1].AppliesTo(new AdviceContext(AdviceEvent.BuildFailed)));
            Assert.False(tips[1].AppliesTo(new AdviceContext(AdviceEvent.FileSaved)));
        }
    }
}
