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
        DebuggerException,

        /// <summary>
        /// The user has been quiet for a few minutes
        /// </summary>
        Idle
    }
}
