using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;

namespace WebSplit
{
    [DataContract]
    internal sealed class WebSplitConfigFile
    {
        [DataMember(Order = 1)]
        public int Version { get; set; } = 1;

        [DataMember(Order = 2)]
        public AppLayoutSettings Layout { get; set; }

        [DataMember(Order = 3)]
        public List<RdpConnectionSettings> RdpConnections { get; set; }
    }

    [DataContract]
    internal sealed class AppLayoutSettings
    {
        [DataMember(Order = 1)]
        public List<LayoutColumnSettings> Columns { get; set; } = new List<LayoutColumnSettings>();

        [DataMember(Order = 2)]
        public List<BrowserSlotSettings> Slots { get; set; } = new List<BrowserSlotSettings>();

        public int SlotCount
        {
            get
            {
                if (Columns == null)
                {
                    return 0;
                }

                int total = 0;
                foreach (var col in Columns)
                {
                    if (col != null)
                    {
                        total += Math.Max(0, col.Count);
                    }
                }
                return total;
            }
        }

        public void Normalize()
        {
            if (Columns == null)
            {
                Columns = new List<LayoutColumnSettings>();
            }

            if (Columns.Count == 0)
            {
                Columns.Add(LayoutColumnSettings.CreateDefault());
            }

            bool anyWeight = false;
            double totalWeight = 0;

            foreach (var col in Columns)
            {
                if (col == null)
                {
                    continue;
                }

                if (col.Count < 1)
                {
                    col.Count = 1;
                }

                if (string.IsNullOrWhiteSpace(col.Orientation))
                {
                    col.Orientation = "Vertical";
                }

                if (!string.Equals(col.Orientation, "Vertical", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(col.Orientation, "Horizontal", StringComparison.OrdinalIgnoreCase))
                {
                    col.Orientation = "Vertical";
                }

                if (col.WidthWeight > 0)
                {
                    anyWeight = true;
                    totalWeight += col.WidthWeight;
                }
            }

            if (!anyWeight)
            {
                foreach (var col in Columns)
                {
                    if (col != null)
                    {
                        col.WidthWeight = 1.0;
                    }
                }
                totalWeight = Columns.Count;
            }

            if (totalWeight <= 0)
            {
                totalWeight = 1;
            }

            foreach (var col in Columns)
            {
                if (col == null)
                {
                    continue;
                }

                if (col.WidthWeight <= 0)
                {
                    col.WidthWeight = 1.0;
                }

                col.WidthWeight = col.WidthWeight / totalWeight;
            }

            int desired = SlotCount;
            if (Slots == null)
            {
                Slots = new List<BrowserSlotSettings>();
            }

            while (Slots.Count < desired)
            {
                Slots.Add(BrowserSlotSettings.CreateDefault());
            }

            if (Slots.Count > desired)
            {
                Slots.RemoveRange(desired, Slots.Count - desired);
            }

            // Normalize per-column slot size weights.
            int slotIndex = 0;
            for (int colIndex = 0; colIndex < Columns.Count; colIndex++)
            {
                var col = Columns[colIndex];
                int count = col == null ? 1 : Math.Max(1, col.Count);

                bool anySlotWeight = false;
                double totalSlotWeight = 0;

                for (int i = 0; i < count && slotIndex + i < Slots.Count; i++)
                {
                    var slot = Slots[slotIndex + i];
                    if (slot != null && slot.SizeWeight > 0)
                    {
                        anySlotWeight = true;
                        totalSlotWeight += slot.SizeWeight;
                    }
                }

                if (!anySlotWeight)
                {
                    for (int i = 0; i < count && slotIndex + i < Slots.Count; i++)
                    {
                        if (Slots[slotIndex + i] != null)
                        {
                            Slots[slotIndex + i].SizeWeight = 1.0;
                        }
                    }
                    totalSlotWeight = count;
                }

                if (totalSlotWeight <= 0)
                {
                    totalSlotWeight = 1;
                }

                for (int i = 0; i < count && slotIndex + i < Slots.Count; i++)
                {
                    var slot = Slots[slotIndex + i];
                    if (slot == null)
                    {
                        continue;
                    }

                    if (slot.SizeWeight <= 0)
                    {
                        slot.SizeWeight = 1.0;
                    }

                    slot.SizeWeight = slot.SizeWeight / totalSlotWeight;
                }

                slotIndex += count;
            }
        }

        public static AppLayoutSettings CreateDefault()
        {
            var s = new AppLayoutSettings
            {
                Columns = new List<LayoutColumnSettings> { LayoutColumnSettings.CreateDefault() },
                Slots = new List<BrowserSlotSettings> { BrowserSlotSettings.CreateDefault() },
            };
            s.Normalize();
            return s;
        }
    }

    [DataContract]
    internal sealed class LayoutColumnSettings
    {
        // "Vertical" => altlı üstlü (stack), "Horizontal" => yan yana
        [DataMember(Order = 1)]
        public string Orientation { get; set; } = "Vertical";

        [DataMember(Order = 2)]
        public int Count { get; set; } = 1;

        // Relative width weight among columns (normalized so total == 1).
        [DataMember(Order = 3)]
        public double WidthWeight { get; set; } = 0;

        public static LayoutColumnSettings CreateDefault()
        {
            return new LayoutColumnSettings { Orientation = "Vertical", Count = 1, WidthWeight = 0 };
        }
    }

    [DataContract]
    internal sealed class BrowserSlotSettings
    {
        [DataMember(Order = 1)]
        public string Type { get; set; } = "Url"; // "Url" | "YouTube" | "Rdp"

        [DataMember(Order = 2)]
        public string Url { get; set; } = "https://www.google.com";

        [DataMember(Order = 3)]
        public string YouTubeLink { get; set; } = "";

        // Relative size weight within its column group (normalized per column).
        [DataMember(Order = 4)]
        public double SizeWeight { get; set; } = 0;

        [DataMember(Order = 5)]
        public string RdpAddress { get; set; } = "";

        [DataMember(Order = 6)]
        public bool ShowInGrid { get; set; } = true;

        public static BrowserSlotSettings CreateDefault()
        {
            return new BrowserSlotSettings
            {
                Type = "Url",
                Url = "https://www.google.com",
                YouTubeLink = "",
                SizeWeight = 0,
                RdpAddress = "",
                ShowInGrid = true,
            };
        }
    }

    internal static class LayoutSettingsStore
    {
        public static void ExportToConfigFile(string filePath, AppLayoutSettings settings)
        {
            ExportToConfigFile(filePath, settings, RdpSettingsStore.Load());
        }

        public static void ExportToConfigFile(string filePath, AppLayoutSettings settings, List<RdpConnectionSettings> rdpConnections)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("filePath is required.", nameof(filePath));
            }

            settings = settings ?? AppLayoutSettings.CreateDefault();
            settings.Normalize();

            var config = new WebSplitConfigFile
            {
                Version = 1,
                Layout = settings,
                RdpConnections = rdpConnections ?? new List<RdpConnectionSettings>(),
            };

            var serializer = new DataContractSerializer(typeof(WebSplitConfigFile));
            var writerSettings = new XmlWriterSettings
            {
                Indent = true,
                Encoding = new UTF8Encoding(false),
            };

            using (var fs = File.Create(filePath))
            using (var xw = XmlWriter.Create(fs, writerSettings))
            {
                serializer.WriteObject(xw, config);
            }
        }

        public static AppLayoutSettings ImportFromConfigFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("filePath is required.", nameof(filePath));
            }

            var serializer = new DataContractSerializer(typeof(WebSplitConfigFile));
            using (var fs = File.OpenRead(filePath))
            using (var xr = XmlReader.Create(fs))
            {
                var config = serializer.ReadObject(xr) as WebSplitConfigFile;
                if (config != null)
                {
                    if (config.RdpConnections != null)
                    {
                        RdpSettingsStore.Save(config.RdpConnections);
                    }
                }

                var layout = (config != null ? config.Layout : null) ?? AppLayoutSettings.CreateDefault();
                layout.Normalize();
                return layout;
            }
        }

        public static AppLayoutSettings Load()
        {
            var raw = Properties.Settings.Default.LayoutJson ?? string.Empty;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return MigrateOrDefault();
            }

            try
            {
                var serializer = new DataContractJsonSerializer(typeof(AppLayoutSettings));
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(raw)))
                {
                    var obj = (AppLayoutSettings)serializer.ReadObject(ms);
                    if (obj == null)
                    {
                        obj = AppLayoutSettings.CreateDefault();
                    }
                    // If we "successfully" deserialize but there's no Columns, it's very likely the older schema.
                    if (obj.Columns == null || obj.Columns.Count == 0)
                    {
                        throw new SerializationException("LayoutJson schema mismatch (missing Columns).");
                    }
                    obj.Normalize();
                    return obj;
                }
            }
            catch
            {
                // Backward compatibility: previous schema was Rows/Columns + Slots.
                var v1 = TryLoadV1(raw);
                if (v1 != null)
                {
                    var converted = ConvertFromV1(v1);
                    Save(converted);
                    return converted;
                }

                return MigrateOrDefault();
            }
        }

        public static void Save(AppLayoutSettings settings)
        {
            if (settings == null)
            {
                settings = AppLayoutSettings.CreateDefault();
            }
            settings.Normalize();

            var serializer = new DataContractJsonSerializer(typeof(AppLayoutSettings));
            using (var ms = new MemoryStream())
            {
                serializer.WriteObject(ms, settings);
                Properties.Settings.Default.LayoutJson = Encoding.UTF8.GetString(ms.ToArray());
                Properties.Settings.Default.Save();
            }
        }

        private static AppLayoutSettings MigrateOrDefault()
        {
            // Default is 1x1. Migrate only if the old 1..4 settings look intentionally configured.
            var s = Properties.Settings.Default;
            bool hasOld = !string.IsNullOrWhiteSpace(s.Browser2Type) ||
                          !string.IsNullOrWhiteSpace(s.Browser2Url) ||
                          !string.IsNullOrWhiteSpace(s.Browser2YouTubeLink) ||
                          !string.IsNullOrWhiteSpace(s.Browser3Type) ||
                          !string.IsNullOrWhiteSpace(s.Browser3Url) ||
                          !string.IsNullOrWhiteSpace(s.Browser3YouTubeLink) ||
                          !string.IsNullOrWhiteSpace(s.Browser4Type) ||
                          !string.IsNullOrWhiteSpace(s.Browser4Url) ||
                          !string.IsNullOrWhiteSpace(s.Browser4YouTubeLink) ||
                          (!string.IsNullOrWhiteSpace(s.Browser1YouTubeLink) && string.Equals(s.Browser1Type, "YouTube", StringComparison.OrdinalIgnoreCase)) ||
                          (!string.IsNullOrWhiteSpace(s.Browser1Url) && !string.Equals(s.Browser1Url, "https://www.google.com", StringComparison.OrdinalIgnoreCase));

            if (!hasOld)
            {
                var def = AppLayoutSettings.CreateDefault();
                Save(def);
                return def;
            }

            // Convert the old 2x2 grid to: 2 columns, each column vertical with 2 items (column-major ordering).
            var migrated = new AppLayoutSettings();
            migrated.Columns.Add(new LayoutColumnSettings { Orientation = "Vertical", Count = 2 });
            migrated.Columns.Add(new LayoutColumnSettings { Orientation = "Vertical", Count = 2 });

            migrated.Slots = new List<BrowserSlotSettings>
            {
                new BrowserSlotSettings { Type = NormalizeType(s.Browser1Type), Url = s.Browser1Url, YouTubeLink = s.Browser1YouTubeLink }, // (r0,c0)
                new BrowserSlotSettings { Type = NormalizeType(s.Browser3Type), Url = s.Browser3Url, YouTubeLink = s.Browser3YouTubeLink }, // (r1,c0)
                new BrowserSlotSettings { Type = NormalizeType(s.Browser2Type), Url = s.Browser2Url, YouTubeLink = s.Browser2YouTubeLink }, // (r0,c1)
                new BrowserSlotSettings { Type = NormalizeType(s.Browser4Type), Url = s.Browser4Url, YouTubeLink = s.Browser4YouTubeLink }, // (r1,c1)
            };
            migrated.Normalize();
            Save(migrated);
            return migrated;
        }

        [DataContract]
        private sealed class AppLayoutSettingsV1
        {
            [DataMember(Order = 1)]
            public int Rows { get; set; }

            [DataMember(Order = 2)]
            public int Columns { get; set; }

            [DataMember(Order = 3)]
            public List<BrowserSlotSettings> Slots { get; set; }
        }

        private static AppLayoutSettingsV1 TryLoadV1(string raw)
        {
            try
            {
                var serializer = new DataContractJsonSerializer(typeof(AppLayoutSettingsV1));
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(raw)))
                {
                    return (AppLayoutSettingsV1)serializer.ReadObject(ms);
                }
            }
            catch
            {
                return null;
            }
        }

        private static AppLayoutSettings ConvertFromV1(AppLayoutSettingsV1 v1)
        {
            int rows = v1 == null ? 1 : v1.Rows;
            int cols = v1 == null ? 1 : v1.Columns;
            if (rows < 1) rows = 1;
            if (cols < 1) cols = 1;

            var converted = new AppLayoutSettings();
            for (int c = 0; c < cols; c++)
            {
                converted.Columns.Add(new LayoutColumnSettings { Orientation = "Vertical", Count = rows });
            }

            var sourceSlots = v1.Slots ?? new List<BrowserSlotSettings>();
            // v1 was row-major; new is column-major.
            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    int idx = r * cols + c;
                    converted.Slots.Add(idx >= 0 && idx < sourceSlots.Count && sourceSlots[idx] != null
                        ? sourceSlots[idx]
                        : BrowserSlotSettings.CreateDefault());
                }
            }

            converted.Normalize();
            return converted;
        }

        private static string NormalizeType(string type)
        {
            if (string.Equals(type, "YouTube", StringComparison.OrdinalIgnoreCase))
            {
                return "YouTube";
            }
            return "Url";
        }
    }
}
