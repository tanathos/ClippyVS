using Microsoft.VisualStudio.Settings;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Settings;
using System;
using System.Globalization;

namespace Recoding.ClippyVSPackage
{
    /// <summary>
    /// Versions up to 0.4 kept the settings by hand in a "ClippyVS" collection of the settings store.
    /// The first time a newer version runs, those values are moved to the option models and removed.
    /// </summary>
    internal static class LegacySettings
    {
        private const string Collection = "ClippyVS";

        public static void Migrate()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            try
            {
                var manager = new ShellSettingsManager(ServiceProvider.GlobalProvider);
                WritableSettingsStore store = manager.GetWritableSettingsStore(SettingsScope.UserSettings);

                if (!store.CollectionExists(Collection))
                    return;

                if (store.PropertyExists(Collection, "ShowAtStartup"))
                {
                    GeneralOptions.Instance.ShowAtStartup = store.GetBoolean(Collection, "ShowAtStartup");
                    GeneralOptions.Instance.Save();
                }

                if (TryReadPosition(store, "RelativeTop", out double top) && TryReadPosition(store, "RelativeLeft", out double left))
                {
                    PositionOptions.Instance.RelativeTop = top;
                    PositionOptions.Instance.RelativeLeft = left;
                    PositionOptions.Instance.Save();
                }

                store.DeleteCollection(Collection);
            }
            catch (Exception ex)
            {
                // Losing an old preference is not worth failing the load of the package
                System.Diagnostics.Debug.WriteLine("ClippyVS: settings migration failed: " + ex.Message);
            }
        }

        private static bool TryReadPosition(WritableSettingsStore store, string name, out double value)
        {
            value = double.NaN;

            if (!store.PropertyExists(Collection, name))
                return false;

            // Written with the user's culture by old versions, so a decimal comma is possible
            string text = store.GetString(Collection, name).Replace(',', '.');
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}
