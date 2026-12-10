using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// The tips shipped with the extension (embedded tips.json)
    /// </summary>
    internal static class TipCatalog
    {
        private const string ResourceName = "tips.json";

        private class TipFile
        {
            [JsonProperty("tips")]
            public List<Tip> Tips { get; set; } = new List<Tip>();
        }

        public static IReadOnlyList<Tip> Load()
        {
            try
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
                using (var reader = new StreamReader(stream))
                {
                    return Parse(reader.ReadToEnd());
                }
            }
            catch (Exception ex)
            {
                // No tips is better than a broken Clippy
                Debug.WriteLine("ClippyVS: could not load the tips: " + ex.Message);
                return new Tip[0];
            }
        }

        internal static IReadOnlyList<Tip> Parse(string json)
        {
            var file = JsonConvert.DeserializeObject<TipFile>(json) ?? new TipFile();

            // A tip without an id or a text can't be remembered or shown
            return file.Tips.Where(t => !string.IsNullOrWhiteSpace(t.Id) && !string.IsNullOrWhiteSpace(t.Text)).ToList();
        }
    }
}
