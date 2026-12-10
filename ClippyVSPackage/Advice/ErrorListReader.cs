using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Shell.TableControl;
using Microsoft.VisualStudio.Shell.TableManager;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// Reads the Error List. It holds the compiler and analyzer results the user is looking at, for any language,
    /// so Clippy doesn't need its own analysis. It reflects the Error List's current filters.
    /// </summary>
    internal static class ErrorListReader
    {
        public static async Task<DiagnosticSummary> ReadAsync()
        {
            var summary = new DiagnosticSummary();

            try
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

                IErrorList errorList = await VS.GetRequiredServiceAsync<SVsErrorList, IErrorList>();

                // The list is updated a moment after the build ends
                await errorList.TableControl.ForceUpdateAsync();

                foreach (ITableEntryHandle entry in errorList.TableControl.Entries)
                {
                    if (!entry.TryGetValue(StandardTableKeyNames.ErrorSeverity, out __VSERRORCATEGORY severity))
                        continue;

                    entry.TryGetValue(StandardTableKeyNames.ErrorCode, out string code);

                    if (severity == __VSERRORCATEGORY.EC_ERROR)
                        summary.AddError(code);
                    else if (severity == __VSERRORCATEGORY.EC_WARNING)
                        summary.AddWarning(code);
                }
            }
            catch (Exception ex)
            {
                // Without the Error List Clippy still knows the build result, he just can't be specific
                Debug.WriteLine("ClippyVS: could not read the Error List: " + ex.Message);
            }

            return summary;
        }
    }
}
