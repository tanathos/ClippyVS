using Recoding.ClippyVSPackage.Advice;
using System;
using System.Linq;
using Xunit;

namespace Recoding.ClippyVSPackage.Tests
{
    public class CodeAdviceTests
    {
        private static readonly System.Collections.Generic.IReadOnlyList<Tip> Tips = TestData.ShippedTips();

        private static Tip Choose(AdviceContext context, int seed = 1)
            => new AdviceScheduler(Tips, null, new FakeClock().AsFunc(), new Random(seed)).Choose(context, Chattiness.Chatty);

        private static readonly System.Collections.Generic.IReadOnlyList<CodeFinding> AsyncVoidFound =
            CSharpInspector.Inspect("class A {\n async void Load() {}\n}");

        [Fact]
        public void A_saved_file_with_a_finding_gets_the_tip_about_it()
        {
            var context = new AdviceContext(AdviceEvent.FileSaved, @"C:\p\Foo.cs") { Findings = AsyncVoidFound };

            Tip tip = Choose(context);

            Assert.Equal("code-async-void", tip.Id);
            Assert.StartsWith("Load is an async void", tip.Render(context));
            Assert.Equal(TipAction.GoToLine, tip.Action);
        }

        [Fact]
        public void An_opened_file_with_a_finding_gets_the_finding_tip_instead_of_a_joke()
        {
            var context = new AdviceContext(AdviceEvent.FileOpened, @"C:\p\Foo.cs") { Findings = AsyncVoidFound };

            for (int seed = 0; seed < 20; seed++)
                Assert.Equal("code-async-void", Choose(context, seed).Id);
        }

        [Fact]
        public void An_opened_file_without_findings_still_gets_a_joke()
        {
            Tip tip = Choose(new AdviceContext(AdviceEvent.FileOpened, @"C:\p\Foo.cs"));

            Assert.StartsWith("cs-", tip.Id);
        }

        [Fact]
        public void A_saved_file_without_findings_gets_nothing()
        {
            Assert.Null(Choose(new AdviceContext(AdviceEvent.FileSaved, @"C:\p\Foo.cs")));
        }

        [Fact]
        public void Findings_only_matter_for_csharp_files()
        {
            Assert.Null(Choose(new AdviceContext(AdviceEvent.FileSaved, @"C:\p\a.xaml") { Findings = AsyncVoidFound }));
        }

        [Fact]
        public void Every_finding_tip_renders_its_placeholders()
        {
            var context = new AdviceContext(AdviceEvent.FileSaved, @"C:\p\Foo.cs")
            {
                Findings = new[]
                {
                    new CodeFinding(CodeFindings.AsyncVoid, 4, "Load", 1),
                    new CodeFinding(CodeFindings.EmptyCatch, 7, null, 1),
                    new CodeFinding(CodeFindings.LongMethod, 10, "Big", 120),
                    new CodeFinding(CodeFindings.ManyTodos, 1, null, 8),
                    new CodeFinding(CodeFindings.PublicField, 3, "Count", 1),
                    new CodeFinding(CodeFindings.DeepNesting, 12, "Deep", 6),
                    new CodeFinding(CodeFindings.ManyParameters, 20, "Many", 9),
                    new CodeFinding(CodeFindings.GiantFile, 1, null, 1800),
                    new CodeFinding(CodeFindings.AutoMapper, 2),
                    new CodeFinding(CodeFindings.ThinWrapper, 5, "CustomerService", 4)
                }
            };

            foreach (Tip tip in Tips.Where(t => t.When?.Finding != null))
            {
                string text = tip.Render(context);

                Assert.DoesNotContain("{", text);
                Assert.DoesNotContain("  ", text);
            }
        }
    }
}
