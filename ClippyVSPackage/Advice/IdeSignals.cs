using Community.VisualStudio.Toolkit;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using System;
using System.Threading.Tasks;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// Turns what happens in the IDE into <see cref="AdviceContext"/>s for the advisor
    /// </summary>
    internal sealed class IdeSignals
    {
        private readonly Advisor _advisor;
        private readonly BuildTracker _builds = new BuildTracker();
        private readonly CodeAnalyzer _code = new CodeAnalyzer();
        private readonly IdleWatcher _idle = new IdleWatcher();

        // Kept in a field: COM event sources are collected, and the subscription with them
        private readonly EnvDTE.DebuggerEvents _debuggerEvents;

        public IdeSignals(Advisor advisor)
        {
            _advisor = advisor;

            VS.Events.DocumentEvents.Opened += path => RaiseLater(() => CreateFileContextAsync(AdviceEvent.FileOpened, path));
            VS.Events.DocumentEvents.Saved += path => RaiseLater(() => CreateFileContextAsync(AdviceEvent.FileSaved, path));

            VS.Events.BuildEvents.SolutionBuildDone += succeeded => RaiseLater(() => OnBuildDoneAsync(succeeded));

            // The Toolkit event does not say why the debugger stopped, and stepping stops it on every line
            ThreadHelper.ThrowIfNotOnUIThread();
            _debuggerEvents = ((DTE)Package.GetGlobalService(typeof(DTE))).Events.DebuggerEvents;
            _debuggerEvents.OnEnterBreakMode += OnEnterBreakMode;

            _idle.Idle += () => Raise(() => new AdviceContext(AdviceEvent.Idle));
            _idle.Start();
        }

        private async Task<AdviceContext> CreateFileContextAsync(AdviceEvent adviceEvent, string path)
        {
            var context = new AdviceContext(adviceEvent, path);

            if (context.Extension == ".cs")
                context.Findings = await _code.AnalyzeAsync(path);

            return context;
        }

        private async Task<AdviceContext> OnBuildDoneAsync(bool succeeded)
        {
            DiagnosticSummary diagnostics = await ErrorListReader.ReadAsync();
            return _builds.OnBuildDone(succeeded, diagnostics);
        }

        private void OnEnterBreakMode(dbgEventReason reason, ref dbgExecutionAction action)
        {
            // Only the interesting reasons are worth a word
            switch (reason)
            {
                case dbgEventReason.dbgEventReasonBreakpoint:
                    Raise(() => new AdviceContext(AdviceEvent.DebuggerBreakpoint));
                    break;
                case dbgEventReason.dbgEventReasonExceptionThrown:
                case dbgEventReason.dbgEventReasonExceptionNotHandled:
                    Raise(() => new AdviceContext(AdviceEvent.DebuggerException));
                    break;
            }
        }

        private void Raise(Func<AdviceContext> create)
        {
            RaiseLater(() => Task.FromResult(create()));
        }

        /// <summary>
        /// IDE events can arrive on any thread, and the balloon lives on the UI one
        /// </summary>
        private void RaiseLater(Func<Task<AdviceContext>> create)
        {
            ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
            {
                AdviceContext context = await create();

                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                _advisor.Offer(context);
            }).FileAndForget("ClippyVS/Advice");
        }
    }
}
