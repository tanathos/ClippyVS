using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;
using Task = System.Threading.Tasks.Task;

namespace Recoding.ClippyVSPackage
{
    /// <summary>
    /// Tools > Clippy
    /// </summary>
    [Command(PackageGuids.ClippyVSCmdSetString, PackageIds.ShowClippy)]
    internal sealed class ShowClippyCommand : BaseCommand<ShowClippyCommand>
    {
        protected override async Task ExecuteAsync(OleMenuCmdEventArgs e)
        {
            await Package.JoinableTaskFactory.SwitchToMainThreadAsync();
            ClippyVisualStudioPackage.Instance?.ShowClippy();
        }
    }
}
