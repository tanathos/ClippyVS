using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using Task = System.Threading.Tasks.Task;

namespace Recoding.ClippyVSPackage
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [InstalledProductRegistration("#110", "#112", "0.4", IconResourceID = 400)]
    [ProvideMenuResource("Menus.ctmenu", 1)]
    [ProvideAutoLoad(VSConstants.UICONTEXT.NoSolution_string, PackageAutoLoadFlags.BackgroundLoad)]
    [ProvideAutoLoad(VSConstants.UICONTEXT.SolutionExists_string, PackageAutoLoadFlags.BackgroundLoad)]
    [ProvideOptionPage(typeof(OptionsProvider.GeneralOptionsPage), "Clippy VS", "General", 0, 0, true, SupportsProfiles = true)]
    [Guid(PackageGuids.ClippyVSPackageString)]
    public sealed class ClippyVisualStudioPackage : ToolkitPackage
    {
        /// <summary>
        /// The loaded package, for the commands
        /// </summary>
        internal static ClippyVisualStudioPackage Instance { get; private set; }

        /// <summary>
        /// The one and only Clippy window, created on first use
        /// </summary>
        private SpriteContainer _container;

        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            // The package is loaded on a background thread: everything below touches the UI
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            Instance = this;

            LegacySettings.Migrate();

            await this.RegisterCommandsAsync();

            if (GeneralOptions.Instance.ShowAtStartup)
                ShowClippyWhenMainWindowIsVisible();
        }

        /// <summary>
        /// Clippy is owned by the main window, and WPF only accepts an owner that has already been shown.
        /// The package can be loaded while the start window is still up, so wait for the main window if needed.
        /// </summary>
        private void ShowClippyWhenMainWindowIsVisible()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            Window mainWindow = Application.Current.MainWindow;

            if (mainWindow.IsVisible)
            {
                ShowClippy();
                return;
            }

            mainWindow.IsVisibleChanged += MainWindow_IsVisibleChanged;

            void MainWindow_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
            {
                if (!mainWindow.IsVisible)
                    return;

                mainWindow.IsVisibleChanged -= MainWindow_IsVisibleChanged;
                ShowClippy();
            }
        }

        internal void ShowClippy()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            if (_container == null)
                _container = new SpriteContainer();

            _container.Show();
        }
    }
}
