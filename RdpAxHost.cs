using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WebSplit
{
    internal sealed class RdpAxHost : AxHost
    {
        public RdpAxHost() : base(GetClsid())
        {
        }

        public object OcxObject
        {
            get
            {
                try
                {
                    return GetOcx();
                }
                catch
                {
                    return null;
                }
            }
        }

        public bool TryConnect(string address, string username, string password, out string error)
        {
            error = null;
            try
            {
                CreateControl();
                var ocx = OcxObject;
                if (ocx == null)
                {
                    error = "RDP kontrolü oluşturulamadı.";
                    return false;
                }

                var hostPort = ParseHostPort(address, out var port);

                dynamic rdp = ocx;
                int w = Math.Max(1, ClientSize.Width);
                int h = Math.Max(1, ClientSize.Height);
                TrySetProperty(rdp, "DesktopWidth", w);
                TrySetProperty(rdp, "DesktopHeight", h);
                rdp.Server = hostPort;
                rdp.UserName = username ?? string.Empty;

                TrySetAdvancedSetting(rdp, "EnableCredSspSupport", true);
                TrySetAdvancedSetting(rdp, "SmartSizing", true);
                if (port.HasValue)
                {
                    TrySetAdvancedSetting(rdp, "RDPPort", port.Value);
                }

                if (!string.IsNullOrEmpty(password))
                {
                    // Many versions expose ClearTextPassword via AdvancedSettings2+
                    TrySetAdvancedSetting(rdp, "ClearTextPassword", password);
                }

                rdp.Connect();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public void UpdateResolutionToControl()
        {
            try
            {
                var ocx = OcxObject;
                if (ocx == null)
                {
                    return;
                }

                dynamic rdp = ocx;
                int w = Math.Max(1, ClientSize.Width);
                int h = Math.Max(1, ClientSize.Height);
                TrySetProperty(rdp, "DesktopWidth", w);
                TrySetProperty(rdp, "DesktopHeight", h);

                // If connected, try to apply without reconnect.
                TryInvokeUpdateSessionDisplaySettings(rdp, w, h);
            }
            catch
            {
            }
        }

        public void DisconnectSafe()
        {
            try
            {
                var ocx = OcxObject;
                if (ocx == null)
                {
                    return;
                }
                dynamic rdp = ocx;
                rdp.Disconnect();
            }
            catch
            {
            }
        }

        private static void TrySetAdvancedSetting(dynamic rdp, string name, object value)
        {
            // Try AdvancedSettings2..9 in descending order, then AdvancedSettings.
            string[] props = new[]
            {
                "AdvancedSettings9",
                "AdvancedSettings8",
                "AdvancedSettings7",
                "AdvancedSettings6",
                "AdvancedSettings5",
                "AdvancedSettings4",
                "AdvancedSettings3",
                "AdvancedSettings2",
                "AdvancedSettings",
            };

            for (int i = 0; i < props.Length; i++)
            {
                try
                {
                    dynamic adv = rdp.GetType().InvokeMember(props[i], System.Reflection.BindingFlags.GetProperty, null, rdp, null);
                    if (adv == null)
                    {
                        continue;
                    }

                    adv.GetType().InvokeMember(name, System.Reflection.BindingFlags.SetProperty, null, adv, new[] { value });
                    return;
                }
                catch
                {
                }
            }
        }

        private static void TrySetProperty(dynamic obj, string name, object value)
        {
            try
            {
                obj.GetType().InvokeMember(name, System.Reflection.BindingFlags.SetProperty, null, obj, new[] { value });
            }
            catch
            {
            }
        }

        private static void TryInvokeUpdateSessionDisplaySettings(dynamic rdp, int width, int height)
        {
            // Many versions expose UpdateSessionDisplaySettings on newer IMsRdpClient interfaces.
            try
            {
                // connected != 0
                var connectedObj = rdp.GetType().InvokeMember("Connected", System.Reflection.BindingFlags.GetProperty, null, rdp, null);
                if (connectedObj is short s && s == 0)
                {
                    return;
                }
            }
            catch
            {
            }

            try
            {
                rdp.GetType().InvokeMember(
                    "UpdateSessionDisplaySettings",
                    System.Reflection.BindingFlags.InvokeMethod,
                    null,
                    rdp,
                    new object[] { (uint)width, (uint)height, (uint)width, (uint)height, 0, 0, 0 }
                );
            }
            catch
            {
            }
        }

        private static string ParseHostPort(string address, out int? port)
        {
            port = null;
            var a = (address ?? string.Empty).Trim();
            if (a.StartsWith("rdp://", StringComparison.OrdinalIgnoreCase))
            {
                a = a.Substring("rdp://".Length);
            }

            // Very simple host:port parsing (IPv6 not handled).
            int idx = a.LastIndexOf(':');
            if (idx > 0 && idx < a.Length - 1)
            {
                var host = a.Substring(0, idx).Trim();
                var p = a.Substring(idx + 1).Trim();
                if (int.TryParse(p, out var parsedPort))
                {
                    port = parsedPort;
                    return host;
                }
            }

            return a;
        }

        private static string GetClsid()
        {
            // Try newer "NotSafeForScripting" clients first.
            string[] progIds = new[]
            {
                "MsTscAx.MsRdpClient11NotSafeForScripting",
                "MsTscAx.MsRdpClient10NotSafeForScripting",
                "MsTscAx.MsRdpClient9NotSafeForScripting",
                "MsTscAx.MsRdpClient8NotSafeForScripting",
                "MsTscAx.MsRdpClient7NotSafeForScripting",
                "MsTscAx.MsRdpClient6NotSafeForScripting",
                "MsTscAx.MsRdpClient5NotSafeForScripting",
                "MsTscAx.MsTscAx",
                "MsTscAx.MsTscAx.1",
            };

            for (int i = 0; i < progIds.Length; i++)
            {
                try
                {
                    var t = Type.GetTypeFromProgID(progIds[i], throwOnError: false);
                    if (t != null)
                    {
                        return t.GUID.ToString("B");
                    }
                }
                catch
                {
                }
            }

            throw new COMException("Microsoft RDP ActiveX (MsTscAx) bulunamadı. COM referansını eklediğinizden emin olun.");
        }
    }
}
