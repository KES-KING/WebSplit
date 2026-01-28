using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace WebSplit
{
    [DataContract]
    internal sealed class RdpConnectionSettings
    {
        [DataMember(Order = 1)]
        public string Address { get; set; } = "";

        [DataMember(Order = 2)]
        public string Username { get; set; } = "";

        [DataMember(Order = 3)]
        public string Password { get; set; } = "";

        [DataMember(Order = 4)]
        public bool ShowInGrid { get; set; } = true;
    }

    internal static class RdpSettingsStore
    {
        public static List<RdpConnectionSettings> Load()
        {
            var raw = Properties.Settings.Default.RdpJson ?? string.Empty;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return new List<RdpConnectionSettings>();
            }

            try
            {
                var serializer = new DataContractJsonSerializer(typeof(List<RdpConnectionSettings>));
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(raw)))
                {
                    var list = serializer.ReadObject(ms) as List<RdpConnectionSettings>;
                    return list ?? new List<RdpConnectionSettings>();
                }
            }
            catch
            {
                return new List<RdpConnectionSettings>();
            }
        }

        public static void Save(List<RdpConnectionSettings> connections)
        {
            if (connections == null)
            {
                connections = new List<RdpConnectionSettings>();
            }

            var serializer = new DataContractJsonSerializer(typeof(List<RdpConnectionSettings>));
            using (var ms = new MemoryStream())
            {
                serializer.WriteObject(ms, connections);
                Properties.Settings.Default.RdpJson = Encoding.UTF8.GetString(ms.ToArray());
                Properties.Settings.Default.Save();
            }
        }
    }
}
