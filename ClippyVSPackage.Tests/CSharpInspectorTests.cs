using Recoding.ClippyVSPackage.Advice;
using System;
using System.Linq;
using System.Text;
using Xunit;

namespace Recoding.ClippyVSPackage.Tests
{
    public class CSharpInspectorTests
    {
        private static CodeFinding Find(string source, string id) => CSharpInspector.Inspect(source).FirstOrDefault(f => f.Id == id);

        private static string Method(int statements)
        {
            var sb = new StringBuilder("class A {\n void Big() {\n");
            for (int i = 0; i < statements; i++)
                sb.Append("  System.Console.WriteLine(" + i + ");\n");
            return sb.Append(" }\n void Small() { }\n}\n").ToString();
        }

        [Fact]
        public void Tidy_code_has_no_findings()
        {
            const string tidy = @"using System;
class A
{
    public int Value { get; set; }
    public const int K = 1;
    public readonly int R = 2;
    void Ok(int x)
    {
        try { Console.WriteLine(x); } catch (Exception ex) { Console.WriteLine(ex); }
        if (x > 0) { if (x > 1) { } } else if (x < -5) { }
    }
    async void Click(object sender, EventArgs e) { await System.Threading.Tasks.Task.Delay(1); }
}";

            Assert.Empty(CSharpInspector.Inspect(tidy));
        }

        [Fact]
        public void Async_void_is_found_with_its_name_line_and_count()
        {
            CodeFinding finding = Find("class A {\n async void Load() { await System.Threading.Tasks.Task.Delay(1); }\n async void Other() {}\n}", CodeFindings.AsyncVoid);

            Assert.NotNull(finding);
            Assert.Equal("Load", finding.Symbol);
            Assert.Equal(2, finding.Line);
            Assert.Equal(2, finding.Count);
        }

        [Fact]
        public void Async_void_event_handlers_and_async_Task_are_fine()
        {
            Assert.Null(Find("class A { async void OnX(object sender, System.EventArgs e) {} }", CodeFindings.AsyncVoid));
            Assert.Null(Find("class A { async System.Threading.Tasks.Task Load() {} }", CodeFindings.AsyncVoid));
        }

        [Fact]
        public void An_empty_catch_is_found_but_a_catch_with_a_statement_is_not()
        {
            CodeFinding finding = Find("class A {\n void M() {\n  try { }\n  catch { }\n }\n}", CodeFindings.EmptyCatch);

            Assert.NotNull(finding);
            Assert.Equal(4, finding.Line);
            Assert.Equal(1, finding.Count);

            Assert.Null(Find("class A { void M() { try { } catch (System.Exception e) { throw; } } }", CodeFindings.EmptyCatch));
        }

        [Fact]
        public void A_long_method_is_found_a_medium_one_is_not()
        {
            CodeFinding finding = Find(Method(90), CodeFindings.LongMethod);

            Assert.NotNull(finding);
            Assert.Equal("Big", finding.Symbol);
            Assert.True(finding.Count >= 90);

            Assert.Null(Find(Method(70), CodeFindings.LongMethod));
        }

        [Fact]
        public void Five_todos_are_found_four_are_not()
        {
            const string five = "// TODO one\nclass A {\n // todo two\n /* FIXME three */\n void M() { } // HACK four\n // TODO five\n}";
            CodeFinding finding = Find(five, CodeFindings.ManyTodos);

            Assert.NotNull(finding);
            Assert.Equal(5, finding.Count);
            Assert.Equal(1, finding.Line);

            Assert.Null(Find("// TODO\n// TODO\n// TODO\n// TODO\nclass A{}", CodeFindings.ManyTodos));
        }

        [Fact]
        public void A_public_field_is_found_but_not_consts_readonly_or_non_public_ones()
        {
            CodeFinding finding = Find("class A {\n public int Count;\n public const int K = 1;\n}", CodeFindings.PublicField);

            Assert.NotNull(finding);
            Assert.Equal("Count", finding.Symbol);
            Assert.Equal(2, finding.Line);
            Assert.Equal(1, finding.Count);

            Assert.Null(Find("class A { private int x; internal int y; public readonly int z = 1; }", CodeFindings.PublicField));
        }

        [Fact]
        public void Deep_nesting_is_found_but_an_else_if_chain_is_not_deep()
        {
            const string deep = "class A { void Deep(int x) { if (x>0) { for(;;) { while (x>0) { foreach (var i in new int[0]) { if (i>0) { x++; } } } } } } }";
            CodeFinding finding = Find(deep, CodeFindings.DeepNesting);

            Assert.NotNull(finding);
            Assert.Equal("Deep", finding.Symbol);
            Assert.Equal(5, finding.Count);

            const string chain = "class A { void M(int x) { if (x==1) {} else if (x==2) {} else if (x==3) {} else if (x==4) {} else if (x==5) {} else if (x==6) {} } }";
            Assert.Null(Find(chain, CodeFindings.DeepNesting));
        }

        [Fact]
        public void Seven_parameters_are_many_six_are_not()
        {
            CodeFinding finding = Find("class A { void Many(int a,int b,int c,int d,int e,int f,int g) {} void Few(int a) {} }", CodeFindings.ManyParameters);

            Assert.NotNull(finding);
            Assert.Equal("Many", finding.Symbol);
            Assert.Equal(7, finding.Count);

            Assert.Null(Find("class A { void M(int a,int b,int c,int d,int e,int f) {} }", CodeFindings.ManyParameters));
        }

        [Fact]
        public void A_file_over_1500_lines_is_giant_1500_is_not()
        {
            CodeFinding finding = Find(new string('\n', 1600) + "class A {}", CodeFindings.GiantFile);

            Assert.NotNull(finding);
            Assert.Equal(1, finding.Line);
            Assert.Equal(1601, finding.Count);

            Assert.Null(Find(new string('\n', 1499) + "class A {}", CodeFindings.GiantFile));
        }

        [Theory]
        [InlineData("using AutoMapper;\nclass A {}")]
        [InlineData("using AutoMapper.Configuration;\nclass A {}")]
        public void An_AutoMapper_using_is_found(string source)
        {
            CodeFinding finding = Find(source, CodeFindings.AutoMapper);

            Assert.NotNull(finding);
            Assert.Equal(1, finding.Line);
        }

        [Fact]
        public void Other_usings_are_not_AutoMapper()
        {
            Assert.Null(Find("using System;\nusing AutoMapperLike;\nclass A {}", CodeFindings.AutoMapper));
        }

        [Fact]
        public void A_class_that_only_forwards_to_one_repository_is_a_thin_wrapper()
        {
            const string source = @"class CustomerService
{
    private readonly IRepo _repo;
    public CustomerService(IRepo repo) { _repo = repo; }
    public Customer Get(int id) { return _repo.Get(id); }
    public void Save(Customer c) { _repo.Save(c); }
    public System.Threading.Tasks.Task<int> CountAsync() => _repo.CountAsync();
    public async System.Threading.Tasks.Task DeleteAsync(int id) { await this._repo.DeleteAsync(id); }
}";
            CodeFinding finding = Find(source, CodeFindings.ThinWrapper);

            Assert.NotNull(finding);
            Assert.Equal("CustomerService", finding.Symbol);
            Assert.Equal(1, finding.Line);
            Assert.Equal(4, finding.Count);
        }

        [Fact]
        public void A_class_with_real_logic_or_several_dependencies_is_not_a_thin_wrapper()
        {
            // One method does more than forward
            Assert.Null(Find(@"class A { IRepo _r;
 void X() { _r.X(); } void Y() { _r.Y(); }
 void Z() { if (_r != null) { _r.Z(); } } }", CodeFindings.ThinWrapper));

            // Forwards to two different things
            Assert.Null(Find(@"class A { IRepo _r; IOther _o;
 void X() { _r.X(); } void Y() { _r.Y(); } void Z() { _o.Z(); } }", CodeFindings.ThinWrapper));

            // Too small to call it a layer
            Assert.Null(Find("class A { IRepo _r; void X() { _r.X(); } void Y() { _r.Y(); } }", CodeFindings.ThinWrapper));

            // Calls a static helper, not a dependency
            Assert.Null(Find("class A { void X() { Console.X(); } void Y() { Console.Y(); } void Z() { Console.Z(); } }", CodeFindings.ThinWrapper));
        }

        [Theory]
        [InlineData("")]
        [InlineData("class { void ( { catch { } ")]
        [InlineData("}}}}")]
        public void Broken_or_empty_code_does_not_throw(string source)
        {
            CSharpInspector.Inspect(source);
        }

        [Fact]
        public void A_cancelled_inspection_stops()
        {
            using (var cancelled = new System.Threading.CancellationTokenSource())
            {
                cancelled.Cancel();

                Assert.ThrowsAny<OperationCanceledException>(() => CSharpInspector.Inspect(Method(50), cancelled.Token));
            }
        }
    }
}
