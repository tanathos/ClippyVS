using Community.VisualStudio.Toolkit;
using System.Runtime.InteropServices;

namespace Recoding.ClippyVSPackage
{
    /// <summary>
    /// The Tools > Options > Clippy VS > General page
    /// </summary>
    internal partial class OptionsProvider
    {
        [ComVisible(true)]
        [Guid(PackageGuids.OptionsPageString)]
        public class GeneralOptionsPage : BaseOptionPage<GeneralOptions> { }
    }
}
