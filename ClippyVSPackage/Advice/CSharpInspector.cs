using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// Looks for things worth a comment in a C# source file. Syntax only: it needs no project or compilation,
    /// so it is fast and works on a file that doesn't build. Each check reports its first (or worst) occurrence.
    /// </summary>
    internal static class CSharpInspector
    {
        public const int LongMethodLines = 80;
        public const int ManyParameters = 7;
        public const int DeepNestingLevels = 5;
        public const int ManyTodos = 5;
        public const int GiantFileLines = 1500;
        public const int ThinWrapperMinMethods = 3;

        private static readonly string[] TodoMarkers = { "TODO", "FIXME", "HACK" };

        public static IReadOnlyList<CodeFinding> Inspect(string source, CancellationToken cancellationToken = default(CancellationToken))
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken);
            SyntaxNode root = tree.GetRoot(cancellationToken);
            SourceText text = tree.GetText(cancellationToken);

            var findings = new List<CodeFinding>();

            // Types of members that have a body to inspect
            List<BaseMethodDeclarationSyntax> methods = root.DescendantNodes().OfType<BaseMethodDeclarationSyntax>().ToList();

            AddAsyncVoid(methods, text, findings);
            AddEmptyCatch(root, text, findings);
            AddLongMethod(methods, text, findings);
            AddManyTodos(root, text, findings);
            AddPublicField(root, text, findings);
            AddDeepNesting(methods, text, findings);
            AddManyParameters(methods, text, findings);
            AddGiantFile(text, findings);
            AddAutoMapper(root, text, findings);
            AddThinWrapper(root, text, findings);

            return findings;
        }

        private static int LineOf(SourceText text, int position) => text.Lines.GetLineFromPosition(position).LineNumber + 1;

        private static string NameOf(BaseMethodDeclarationSyntax method)
        {
            switch (method)
            {
                case MethodDeclarationSyntax m: return m.Identifier.ValueText;
                case ConstructorDeclarationSyntax c: return c.Identifier.ValueText;
                case DestructorDeclarationSyntax d: return "~" + d.Identifier.ValueText;
                case OperatorDeclarationSyntax o: return "operator " + o.OperatorToken.ValueText;
                default: return method.Kind().ToString();
            }
        }

        /// <summary>
        /// An async void method can't be awaited and its exceptions crash the process, except as an event handler
        /// </summary>
        private static void AddAsyncVoid(List<BaseMethodDeclarationSyntax> methods, SourceText text, List<CodeFinding> findings)
        {
            List<MethodDeclarationSyntax> offenders = methods
                .OfType<MethodDeclarationSyntax>()
                .Where(m => m.Modifiers.Any(SyntaxKind.AsyncKeyword))
                .Where(m => m.ReturnType is PredefinedTypeSyntax p && p.Keyword.IsKind(SyntaxKind.VoidKeyword))
                .Where(m => !LooksLikeEventHandler(m))
                .ToList();

            if (offenders.Count > 0)
                findings.Add(new CodeFinding(CodeFindings.AsyncVoid, LineOf(text, offenders[0].Identifier.SpanStart), offenders[0].Identifier.ValueText, offenders.Count));
        }

        private static bool LooksLikeEventHandler(MethodDeclarationSyntax method)
        {
            ParameterListSyntax parameters = method.ParameterList;

            return parameters.Parameters.Count == 2
                && parameters.Parameters[0].Type is PredefinedTypeSyntax first
                && first.Keyword.IsKind(SyntaxKind.ObjectKeyword);
        }

        /// <summary>
        /// A catch block without statements swallows the exception
        /// </summary>
        private static void AddEmptyCatch(SyntaxNode root, SourceText text, List<CodeFinding> findings)
        {
            List<CatchClauseSyntax> offenders = root.DescendantNodes().OfType<CatchClauseSyntax>()
                .Where(c => c.Block.Statements.Count == 0)
                .ToList();

            if (offenders.Count > 0)
                findings.Add(new CodeFinding(CodeFindings.EmptyCatch, LineOf(text, offenders[0].CatchKeyword.SpanStart), count: offenders.Count));
        }

        private static void AddLongMethod(List<BaseMethodDeclarationSyntax> methods, SourceText text, List<CodeFinding> findings)
        {
            BaseMethodDeclarationSyntax longest = null;
            int longestLines = 0;

            foreach (BaseMethodDeclarationSyntax method in methods)
            {
                CSharpSyntaxNode body = (CSharpSyntaxNode)method.Body ?? method.ExpressionBody;
                if (body == null)
                    continue;

                int lines = LineOf(text, body.Span.End) - LineOf(text, body.SpanStart) + 1;
                if (lines > longestLines)
                {
                    longest = method;
                    longestLines = lines;
                }
            }

            if (longest != null && longestLines > LongMethodLines)
                findings.Add(new CodeFinding(CodeFindings.LongMethod, LineOf(text, longest.SpanStart), NameOf(longest), longestLines));
        }

        private static void AddManyTodos(SyntaxNode root, SourceText text, List<CodeFinding> findings)
        {
            List<SyntaxTrivia> todos = root.DescendantTrivia()
                .Where(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia))
                .Where(t => TodoMarkers.Any(marker => t.ToString().IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0))
                .ToList();

            if (todos.Count >= ManyTodos)
                findings.Add(new CodeFinding(CodeFindings.ManyTodos, LineOf(text, todos[0].SpanStart), count: todos.Count));
        }

        /// <summary>
        /// A public field that can be changed from outside: a property would leave room for validation later
        /// </summary>
        private static void AddPublicField(SyntaxNode root, SourceText text, List<CodeFinding> findings)
        {
            List<FieldDeclarationSyntax> offenders = root.DescendantNodes().OfType<FieldDeclarationSyntax>()
                .Where(f => f.Modifiers.Any(SyntaxKind.PublicKeyword))
                .Where(f => !f.Modifiers.Any(SyntaxKind.ConstKeyword) && !f.Modifiers.Any(SyntaxKind.ReadOnlyKeyword))
                .ToList();

            if (offenders.Count > 0)
                findings.Add(new CodeFinding(CodeFindings.PublicField, LineOf(text, offenders[0].SpanStart), offenders[0].Declaration.Variables[0].Identifier.ValueText, offenders.Count));
        }

        private static void AddDeepNesting(List<BaseMethodDeclarationSyntax> methods, SourceText text, List<CodeFinding> findings)
        {
            BaseMethodDeclarationSyntax worstMethod = null;
            SyntaxNode worstNode = null;
            int worstDepth = 0;

            foreach (BaseMethodDeclarationSyntax method in methods)
            {
                foreach (StatementSyntax statement in method.DescendantNodes().OfType<StatementSyntax>().Where(IsNestingStatement))
                {
                    int depth = NestingDepth(statement, method);
                    if (depth > worstDepth)
                    {
                        worstMethod = method;
                        worstNode = statement;
                        worstDepth = depth;
                    }
                }
            }

            if (worstMethod != null && worstDepth >= DeepNestingLevels)
                findings.Add(new CodeFinding(CodeFindings.DeepNesting, LineOf(text, worstNode.SpanStart), NameOf(worstMethod), worstDepth));
        }

        private static bool IsNestingStatement(SyntaxNode node)
        {
            switch (node.Kind())
            {
                case SyntaxKind.IfStatement:
                    // "else if" continues a chain, it is not one level deeper
                    return !(node.Parent is ElseClauseSyntax);
                case SyntaxKind.ForStatement:
                case SyntaxKind.ForEachStatement:
                case SyntaxKind.WhileStatement:
                case SyntaxKind.DoStatement:
                case SyntaxKind.SwitchStatement:
                case SyntaxKind.TryStatement:
                case SyntaxKind.LockStatement:
                case SyntaxKind.UsingStatement:
                    return true;
                default:
                    return false;
            }
        }

        private static int NestingDepth(SyntaxNode statement, SyntaxNode method)
        {
            int depth = 0;

            for (SyntaxNode node = statement; node != null && node != method; node = node.Parent)
            {
                if (IsNestingStatement(node))
                    depth++;
            }

            return depth;
        }

        private static void AddManyParameters(List<BaseMethodDeclarationSyntax> methods, SourceText text, List<CodeFinding> findings)
        {
            BaseMethodDeclarationSyntax widest = methods
                .OrderByDescending(m => m.ParameterList.Parameters.Count)
                .FirstOrDefault();

            if (widest != null && widest.ParameterList.Parameters.Count >= ManyParameters)
                findings.Add(new CodeFinding(CodeFindings.ManyParameters, LineOf(text, widest.SpanStart), NameOf(widest), widest.ParameterList.Parameters.Count));
        }

        private static void AddGiantFile(SourceText text, List<CodeFinding> findings)
        {
            if (text.Lines.Count > GiantFileLines)
                findings.Add(new CodeFinding(CodeFindings.GiantFile, 1, count: text.Lines.Count));
        }

        /// <summary>
        /// A using directive for AutoMapper: the most predictable package in a .NET project
        /// </summary>
        private static void AddAutoMapper(SyntaxNode root, SourceText text, List<CodeFinding> findings)
        {
            UsingDirectiveSyntax directive = root.DescendantNodes().OfType<UsingDirectiveSyntax>()
                .FirstOrDefault(u =>
                {
                    string name = u.Name?.ToString();
                    return name == "AutoMapper" || (name != null && name.StartsWith("AutoMapper.", StringComparison.Ordinal));
                });

            if (directive != null)
                findings.Add(new CodeFinding(CodeFindings.AutoMapper, LineOf(text, directive.SpanStart)));
        }

        /// <summary>
        /// A class whose methods all do nothing but pass the call on to one injected dependency (usually a repository)
        /// </summary>
        private static void AddThinWrapper(SyntaxNode root, SourceText text, List<CodeFinding> findings)
        {
            foreach (ClassDeclarationSyntax type in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
            {
                if (type.Modifiers.Any(SyntaxKind.StaticKeyword))
                    continue;

                List<MethodDeclarationSyntax> methods = type.Members.OfType<MethodDeclarationSyntax>().ToList();
                if (methods.Count < ThinWrapperMinMethods)
                    continue;

                // Only fields and constructor parameters count as "the wrapped thing"
                var dependencies = new HashSet<string>(StringComparer.Ordinal);
                foreach (FieldDeclarationSyntax field in type.Members.OfType<FieldDeclarationSyntax>())
                    foreach (VariableDeclaratorSyntax variable in field.Declaration.Variables)
                        dependencies.Add(variable.Identifier.ValueText);
                foreach (ConstructorDeclarationSyntax constructor in type.Members.OfType<ConstructorDeclarationSyntax>())
                    foreach (ParameterSyntax parameter in constructor.ParameterList.Parameters)
                        dependencies.Add(parameter.Identifier.ValueText);

                var targets = new HashSet<string>(StringComparer.Ordinal);
                bool allDelegate = true;

                foreach (MethodDeclarationSyntax method in methods)
                {
                    string target = DelegationTarget(method);
                    if (target == null || !dependencies.Contains(target))
                    {
                        allDelegate = false;
                        break;
                    }

                    targets.Add(target);
                }

                if (allDelegate && targets.Count == 1)
                    findings.Add(new CodeFinding(CodeFindings.ThinWrapper, LineOf(text, type.Identifier.SpanStart), type.Identifier.ValueText, methods.Count));
            }
        }

        /// <summary>
        /// For a method that is just "return/await dependency.Something(...)": the name of the dependency
        /// </summary>
        private static string DelegationTarget(MethodDeclarationSyntax method)
        {
            ExpressionSyntax expression = method.ExpressionBody?.Expression;

            if (expression == null && method.Body != null && method.Body.Statements.Count == 1)
            {
                StatementSyntax only = method.Body.Statements[0];
                if (only is ReturnStatementSyntax ret)
                    expression = ret.Expression;
                else if (only is ExpressionStatementSyntax es)
                    expression = es.Expression;
            }

            if (expression is AwaitExpressionSyntax awaited)
                expression = awaited.Expression;

            if (expression is InvocationExpressionSyntax invocation
                && invocation.Expression is MemberAccessExpressionSyntax access)
            {
                ExpressionSyntax owner = access.Expression;

                if (owner is IdentifierNameSyntax id)
                    return id.Identifier.ValueText;

                // this._repository.Something()
                if (owner is MemberAccessExpressionSyntax inner
                    && inner.Expression is ThisExpressionSyntax
                    && inner.Name is IdentifierNameSyntax innerName)
                    return innerName.Identifier.ValueText;
            }

            return null;
        }
    }
}
