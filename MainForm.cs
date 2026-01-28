using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net;
using Microsoft.Web.WebView2.WinForms;
using System.Runtime.InteropServices;

namespace WebSplit
{
    public partial class MainForm : Form
    {
        private const int YouTubePortBase = 3331;
        private readonly List<YouTubeEmbedServer> _youTubeServers = new List<YouTubeEmbedServer>();
        private readonly List<Control> _slotControls = new List<Control>();
        private readonly List<WebView2> _webViews = new List<WebView2>();
        private AppLayoutSettings _layout;
        private bool _webViewInitialized;
        private Control _columnsHost;
        private readonly List<Control> _columnPanels = new List<Control>();
        private readonly List<SplitContainer> _splitContainers = new List<SplitContainer>();
        private readonly List<List<int>> _columnSlotIndices = new List<List<int>>();
        private readonly List<List<SplitContainer>> _columnSlotSplits = new List<List<SplitContainer>>();
        private readonly List<bool> _columnSlotSplitIsHorizontal = new List<bool>();
        private readonly List<Control> _columnSlotHosts = new List<Control>();
        private bool _suppressSplitterEvents;
        private Timer _saveColumnWidthsTimer;
        private string _layoutSlotSignature;

        private List<RdpConnectionSettings> _rdpConnections = new List<RdpConnectionSettings>();
        private readonly Dictionary<string, RdpConnectionSettings> _rdpByAddress = new Dictionary<string, RdpConnectionSettings>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<int> _rdpAutoConnectedSlots = new HashSet<int>();

        private bool _kioskEnabled;
        private FormBorderStyle _previousBorderStyle;
        private FormWindowState _previousWindowState;
        private bool _previousTopMost;
        private Rectangle _previousBounds;
        private bool _previousMenuVisible;
        private FormStartPosition _previousStartPosition;
        private LowLevelKeyboardHook _kioskKeyboardHook;

        public MainForm()
        {
            InitializeComponent();
        }
        private async void MainForm_Load(object sender, EventArgs e)
        {
            await ReloadAsync();
        }

        private async Task ReloadAsync()
        {
            var newLayout = LayoutSettingsStore.Load();
            newLayout.Normalize();
            var newSignature = GetSlotSignature(newLayout);

            bool layoutChanged = _layout == null ||
                                 !HasSameLayoutStructure(_layout, newLayout) ||
                                 _layout.Slots.Count != newLayout.Slots.Count ||
                                 !string.Equals(_layoutSlotSignature, newSignature, StringComparison.Ordinal);

            _layout = newLayout;
            _layoutSlotSignature = newSignature;

            if (layoutChanged || _slotControls.Count == 0)
            {
                RebuildLayout(_layout);
                _webViewInitialized = false;
            }

            if (!_webViewInitialized)
            {
                foreach (var browser in _webViews)
                {
                    await browser.EnsureCoreWebView2Async();
                }

                _webViewInitialized = true;
            }

            EnsureYouTubeServersStartedForLayout(_layout);
            ReloadRdpSettings();
            ApplyBrowserSettings(_layout);
            AutoConnectRdpForLayout(_layout);
        }

        private static string GetSlotSignature(AppLayoutSettings layout)
        {
            if (layout == null || layout.Slots == null)
            {
                return string.Empty;
            }

            var sb = new StringBuilder();
            for (int i = 0; i < layout.Slots.Count; i++)
            {
                var s = layout.Slots[i];
                sb.Append('|');
                sb.Append((s?.Type ?? "").Trim());
                if (s != null && string.Equals(s.Type, "Rdp", StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append(':');
                    sb.Append((s.RdpAddress ?? "").Trim());
                }
            }
            return sb.ToString();
        }

        private void ReloadRdpSettings()
        {
            _rdpConnections = RdpSettingsStore.Load();
            _rdpByAddress.Clear();

            foreach (var conn in _rdpConnections)
            {
                var addr = (conn?.Address ?? string.Empty).Trim();
                if (addr.Length == 0)
                {
                    continue;
                }

                if (!_rdpByAddress.ContainsKey(addr))
                {
                    _rdpByAddress.Add(addr, conn);
                }
            }
        }

        private RdpConnectionSettings FindRdpConnectionForSlot(BrowserSlotSettings slot)
        {
            if (slot == null)
            {
                return null;
            }

            var addr = (slot.RdpAddress ?? string.Empty).Trim();
            if (addr.Length == 0)
            {
                return null;
            }

            RdpConnectionSettings conn;
            return _rdpByAddress.TryGetValue(addr, out conn) ? conn : null;
        }

        private void AutoConnectRdpForLayout(AppLayoutSettings layout)
        {
            if (layout == null || layout.Slots == null)
            {
                return;
            }

            for (int i = 0; i < layout.Slots.Count; i++)
            {
                var slot = layout.Slots[i];
                if (slot == null || !string.Equals(slot.Type, "Rdp", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var conn = FindRdpConnectionForSlot(slot);
                if (conn == null || !conn.ShowInGrid)
                {
                    continue;
                }

                if (_rdpAutoConnectedSlots.Contains(i))
                {
                    continue;
                }

                _rdpAutoConnectedSlots.Add(i);

                if (i >= 0 && i < _slotControls.Count)
                {
                    var tile = _slotControls[i] as RdpTileControl;
                    if (tile != null && tile.Visible)
                    {
                        tile.Connect();
                    }
                }
            }
        }

        private static bool HasSameLayoutStructure(AppLayoutSettings a, AppLayoutSettings b)
        {
            if (a == null || b == null || a.Columns == null || b.Columns == null)
            {
                return false;
            }

            if (a.Columns.Count != b.Columns.Count)
            {
                return false;
            }

            for (int i = 0; i < a.Columns.Count; i++)
            {
                var ac = a.Columns[i];
                var bc = b.Columns[i];
                if (ac == null || bc == null)
                {
                    return false;
                }

                if (ac.Count != bc.Count)
                {
                    return false;
                }

                if (!string.Equals(ac.Orientation, bc.Orientation, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        private void RebuildLayout(AppLayoutSettings layout)
        {
            tableLayoutPanel1.SuspendLayout();
            try
            {
                var toDispose = tableLayoutPanel1.Controls.Cast<Control>().ToArray();
                foreach (var control in toDispose)
                {
                    control.Dispose();
                }

                tableLayoutPanel1.Controls.Clear();
                tableLayoutPanel1.ColumnStyles.Clear();
                tableLayoutPanel1.RowStyles.Clear();

                tableLayoutPanel1.ColumnCount = 1;
                tableLayoutPanel1.RowCount = 1;
                tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
                tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

                _slotControls.Clear();
                _webViews.Clear();
                _columnPanels.Clear();
                _splitContainers.Clear();
                _columnSlotIndices.Clear();
                _columnSlotSplits.Clear();
                _columnSlotSplitIsHorizontal.Clear();
                _columnSlotHosts.Clear();
                _columnsHost = null;

                _columnsHost = BuildColumnsHost(layout);
                tableLayoutPanel1.Controls.Add(_columnsHost, 0, 0);

                EnsureSaveColumnWidthsTimer();
                AttachSplitterEvents();
                BeginInvoke((Action)ApplyAllSizeWeights);
            }
            finally
            {
                tableLayoutPanel1.ResumeLayout(true);
            }
        }

        private Control BuildColumnsHost(AppLayoutSettings layout)
        {
            int colCount = (layout?.Columns?.Count ?? 0);
            if (colCount < 1)
            {
                colCount = 1;
            }

            var cols = layout?.Columns;
            if (cols == null || cols.Count < colCount)
            {
                cols = new List<LayoutColumnSettings>();
                for (int i = 0; i < colCount; i++)
                {
                    cols.Add(LayoutColumnSettings.CreateDefault());
                }
            }

            var columnControls = new List<Control>();
            for (int c = 0; c < colCount; c++)
            {
                var col = cols[c] ?? LayoutColumnSettings.CreateDefault();
                int count = Math.Max(1, col.Count);
                bool innerHorizontal = string.Equals(col.Orientation, "Horizontal", StringComparison.OrdinalIgnoreCase);

                var slotControls = new List<Control>();
                var slotIndices = new List<int>();
                for (int i = 0; i < count; i++)
                {
                    int slotIndex = _slotControls.Count;
                    var slotSetting = (layout != null && layout.Slots != null && slotIndex < layout.Slots.Count)
                        ? (layout.Slots[slotIndex] ?? BrowserSlotSettings.CreateDefault())
                        : BrowserSlotSettings.CreateDefault();

                    Control control = CreateSlotControl(slotIndex, slotSetting);
                    _slotControls.Add(control);

                    slotControls.Add(control);
                    slotIndices.Add(slotIndex);
                }

                var splits = new List<SplitContainer>();
                var slotHost = BuildSplitChain(slotControls, innerHorizontal ? Orientation.Vertical : Orientation.Horizontal, splits);

                _columnSlotIndices.Add(slotIndices);
                _columnSlotSplits.Add(splits);
                _columnSlotSplitIsHorizontal.Add(!innerHorizontal); // true => stacked top/bottom (height-based)
                _columnSlotHosts.Add(slotHost);

                _columnPanels.Add(slotHost);
                columnControls.Add(slotHost);
            }

            if (columnControls.Count == 1)
            {
                return columnControls[0];
            }

            // Chain SplitContainers so the user can drag to resize each column.
            SplitContainer root = null;
            SplitContainer current = null;
            for (int i = 0; i < columnControls.Count - 1; i++)
            {
                var split = new SplitContainer
                {
                    Dock = DockStyle.Fill,
                    Orientation = Orientation.Vertical,
                    IsSplitterFixed = false,
                    FixedPanel = FixedPanel.None,
                    Panel1MinSize = 50,
                    Panel2MinSize = 50,
                    SplitterWidth = 6,
                };

                _splitContainers.Add(split);

                split.Panel1.Controls.Add(columnControls[i]);

                if (root == null)
                {
                    root = split;
                }
                else
                {
                    current.Panel2.Controls.Add(split);
                }

                current = split;
            }

            // Last column goes to the deepest Panel2.
            current.Panel2.Controls.Add(columnControls[columnControls.Count - 1]);
            return root;
        }

        private static Control BuildSplitChain(List<Control> items, Orientation orientation, List<SplitContainer> outSplits)
        {
            if (items == null || items.Count == 0)
            {
                return new Panel { Dock = DockStyle.Fill };
            }

            if (items.Count == 1)
            {
                return items[0];
            }

            SplitContainer root = null;
            SplitContainer current = null;

            for (int i = 0; i < items.Count - 1; i++)
            {
                var split = new SplitContainer
                {
                    Dock = DockStyle.Fill,
                    Orientation = orientation,
                    IsSplitterFixed = false,
                    FixedPanel = FixedPanel.None,
                    Panel1MinSize = 50,
                    Panel2MinSize = 50,
                    SplitterWidth = 6,
                };

                outSplits?.Add(split);
                split.Panel1.Controls.Add(items[i]);

                if (root == null)
                {
                    root = split;
                }
                else
                {
                    current.Panel2.Controls.Add(split);
                }

                current = split;
            }

            current.Panel2.Controls.Add(items[items.Count - 1]);
            return root;
        }

        private Control CreateSlotControl(int slotIndex, BrowserSlotSettings slot)
        {
            var type = (slot?.Type ?? "Url").Trim();

            if (string.Equals(type, "Rdp", StringComparison.OrdinalIgnoreCase))
            {
                var tile = new RdpTileControl { Dock = DockStyle.Fill };
                return tile;
            }

            var browser = new WebView2
            {
                Dock = DockStyle.Fill,
                DefaultBackgroundColor = Color.Black,
            };
            _webViews.Add(browser);
            return browser;
        }

        private void EnsureSaveColumnWidthsTimer()
        {
            if (_saveColumnWidthsTimer != null)
            {
                return;
            }

            _saveColumnWidthsTimer = new Timer();
            _saveColumnWidthsTimer.Interval = 400;
            _saveColumnWidthsTimer.Tick += (_, __) =>
            {
                _saveColumnWidthsTimer.Stop();
                SaveColumnWidthWeightsFromUi();
                SaveSlotSizeWeightsFromUi();
            };
        }

        private void AttachSplitterEvents()
        {
            foreach (var split in _splitContainers)
            {
                split.SplitterMoved -= Split_SplitterMoved;
                split.SplitterMoved += Split_SplitterMoved;
            }

            for (int c = 0; c < _columnSlotSplits.Count; c++)
            {
                var splits = _columnSlotSplits[c];
                if (splits == null)
                {
                    continue;
                }

                foreach (var split in splits)
                {
                    split.SplitterMoved -= Split_SplitterMoved;
                    split.SplitterMoved += Split_SplitterMoved;
                }
            }

            if (_columnsHost != null)
            {
                _columnsHost.SizeChanged -= ColumnsHost_SizeChanged;
                _columnsHost.SizeChanged += ColumnsHost_SizeChanged;
            }
        }

        private void ColumnsHost_SizeChanged(object sender, EventArgs e)
        {
            if (_suppressSplitterEvents)
            {
                return;
            }

            ApplyAllSizeWeights();
        }

        private void Split_SplitterMoved(object sender, SplitterEventArgs e)
        {
            if (_suppressSplitterEvents)
            {
                return;
            }

            if (_saveColumnWidthsTimer != null)
            {
                _saveColumnWidthsTimer.Stop();
                _saveColumnWidthsTimer.Start();
            }
        }

        private void ApplyAllSizeWeights()
        {
            ApplyColumnWidthWeights();
            ApplySlotSizeWeights();
        }

        private void ApplyColumnWidthWeights()
        {
            if (_layout == null || _layout.Columns == null || _layout.Columns.Count <= 1)
            {
                return;
            }

            if (_columnsHost == null || _columnsHost.ClientSize.Width <= 0)
            {
                return;
            }

            if (_splitContainers.Count == 0)
            {
                return;
            }

            var weights = _layout.Columns.Select(c => c == null ? 0 : c.WidthWeight).ToArray();
            double sum = weights.Sum();
            if (sum <= 0)
            {
                for (int i = 0; i < weights.Length; i++)
                {
                    weights[i] = 1.0 / weights.Length;
                }
            }
            else
            {
                for (int i = 0; i < weights.Length; i++)
                {
                    weights[i] = weights[i] / sum;
                }
            }

            _suppressSplitterEvents = true;
            try
            {
                double remaining = 1.0;
                for (int i = 0; i < _splitContainers.Count; i++)
                {
                    var split = _splitContainers[i];
                    int width = split.ClientSize.Width;
                    if (width <= 0)
                    {
                        continue;
                    }

                    double targetFrac = remaining > 0 ? (weights[i] / remaining) : 0.5;
                    int desired = (int)Math.Round(targetFrac * width);
                    int min = split.Panel1MinSize;
                    int max = width - split.Panel2MinSize - split.SplitterWidth;
                    if (desired < min) desired = min;
                    if (desired > max) desired = max;
                    split.SplitterDistance = desired;
                    remaining -= weights[i];
                }
            }
            finally
            {
                _suppressSplitterEvents = false;
            }
        }

        private void ApplySlotSizeWeights()
        {
            if (_layout == null || _layout.Slots == null || _layout.Columns == null)
            {
                return;
            }

            if (_columnSlotHosts.Count != _layout.Columns.Count)
            {
                return;
            }

            _suppressSplitterEvents = true;
            try
            {
                for (int colIndex = 0; colIndex < _layout.Columns.Count; colIndex++)
                {
                    var slotIndices = _columnSlotIndices[colIndex];
                    var splits = _columnSlotSplits[colIndex];
                    var host = _columnSlotHosts[colIndex];
                    if (slotIndices == null || slotIndices.Count <= 1 || splits == null || splits.Count == 0 || host == null)
                    {
                        continue;
                    }

                    bool stackVertical = _columnSlotSplitIsHorizontal[colIndex]; // true => top/bottom split (height-based)
                    int hostSize = stackVertical ? host.ClientSize.Height : host.ClientSize.Width;
                    if (hostSize <= 0)
                    {
                        continue;
                    }

                    double[] weights = new double[slotIndices.Count];
                    double sum = 0;
                    for (int i = 0; i < slotIndices.Count; i++)
                    {
                        int idx = slotIndices[i];
                        double w = (idx >= 0 && idx < _layout.Slots.Count && _layout.Slots[idx] != null) ? _layout.Slots[idx].SizeWeight : 0;
                        weights[i] = w;
                        sum += w;
                    }

                    if (sum <= 0)
                    {
                        for (int i = 0; i < weights.Length; i++)
                        {
                            weights[i] = 1.0 / weights.Length;
                        }
                    }
                    else
                    {
                        for (int i = 0; i < weights.Length; i++)
                        {
                            weights[i] = weights[i] / sum;
                        }
                    }

                    double remaining = 1.0;
                    for (int i = 0; i < splits.Count; i++)
                    {
                        var split = splits[i];
                        int size = stackVertical ? split.ClientSize.Height : split.ClientSize.Width;
                        if (size <= 0)
                        {
                            continue;
                        }

                        double targetFrac = remaining > 0 ? (weights[i] / remaining) : 0.5;
                        int desired = (int)Math.Round(targetFrac * size);

                        int min = split.Panel1MinSize;
                        int max = size - split.Panel2MinSize - split.SplitterWidth;
                        if (desired < min) desired = min;
                        if (desired > max) desired = max;

                        split.SplitterDistance = desired;
                        remaining -= weights[i];
                    }
                }
            }
            finally
            {
                _suppressSplitterEvents = false;
            }
        }

        private void SaveColumnWidthWeightsFromUi()
        {
            if (_layout == null || _layout.Columns == null || _layout.Columns.Count <= 1)
            {
                return;
            }

            if (_columnsHost == null || _columnsHost.ClientSize.Width <= 0)
            {
                return;
            }

            if (_columnPanels.Count != _layout.Columns.Count)
            {
                return;
            }

            int total = _columnsHost.ClientSize.Width;
            if (total <= 0)
            {
                return;
            }

            double[] weights = new double[_columnPanels.Count];
            for (int i = 0; i < _columnPanels.Count; i++)
            {
                weights[i] = Math.Max(1, _columnPanels[i].Width) / (double)total;
            }

            double sum = weights.Sum();
            if (sum <= 0)
            {
                return;
            }

            for (int i = 0; i < weights.Length; i++)
            {
                weights[i] = weights[i] / sum;
            }

            for (int i = 0; i < weights.Length && i < _layout.Columns.Count; i++)
            {
                if (_layout.Columns[i] != null)
                {
                    _layout.Columns[i].WidthWeight = weights[i];
                }
            }

            LayoutSettingsStore.Save(_layout);
        }

        private void SaveSlotSizeWeightsFromUi()
        {
            if (_layout == null || _layout.Columns == null || _layout.Slots == null)
            {
                return;
            }

            if (_columnSlotHosts.Count != _layout.Columns.Count || _columnSlotIndices.Count != _layout.Columns.Count)
            {
                return;
            }

            for (int colIndex = 0; colIndex < _layout.Columns.Count; colIndex++)
            {
                var host = _columnSlotHosts[colIndex];
                var slotIndices = _columnSlotIndices[colIndex];
                if (host == null || slotIndices == null || slotIndices.Count == 0)
                {
                    continue;
                }

                bool stackVertical = _columnSlotSplitIsHorizontal[colIndex];
                int total = stackVertical ? host.ClientSize.Height : host.ClientSize.Width;
                if (total <= 0)
                {
                    continue;
                }

                double[] weights = new double[slotIndices.Count];
                for (int i = 0; i < slotIndices.Count; i++)
                {
                    int idx = slotIndices[i];
                    if (idx < 0 || idx >= _slotControls.Count)
                    {
                        weights[i] = 0;
                        continue;
                    }

                    var control = _slotControls[idx];
                    int size = stackVertical ? control.Height : control.Width;
                    weights[i] = Math.Max(1, size) / (double)total;
                }

                double sum = weights.Sum();
                if (sum <= 0)
                {
                    continue;
                }

                for (int i = 0; i < weights.Length; i++)
                {
                    weights[i] = weights[i] / sum;
                }

                for (int i = 0; i < slotIndices.Count; i++)
                {
                    int idx = slotIndices[i];
                    if (idx >= 0 && idx < _layout.Slots.Count && _layout.Slots[idx] != null)
                    {
                        _layout.Slots[idx].SizeWeight = weights[i];
                    }
                }
            }

            LayoutSettingsStore.Save(_layout);
        }

        private void EnsureYouTubeServersStarted(int desired)
        {
            while (_youTubeServers.Count > desired)
            {
                var last = _youTubeServers[_youTubeServers.Count - 1];
                _youTubeServers.RemoveAt(_youTubeServers.Count - 1);
                last.Dispose();
            }

            for (int i = _youTubeServers.Count; i < desired; i++)
            {
                int port = YouTubePortBase + i;
                var server = new YouTubeEmbedServer(port);
                server.Start();
                _youTubeServers.Add(server);
            }
        }

        private void ApplyBrowserSettings(AppLayoutSettings layout)
        {
            for (int i = 0; i < layout.Slots.Count && i < _slotControls.Count; i++)
            {
                var slot = layout.Slots[i] ?? BrowserSlotSettings.CreateDefault();
                ApplySlotSetting(i, slot);
            }
        }

        private void EnsureYouTubeServersStartedForLayout(AppLayoutSettings layout)
        {
            int lastIndex = -1;
            if (layout != null && layout.Slots != null)
            {
                for (int i = 0; i < layout.Slots.Count; i++)
                {
                    var s = layout.Slots[i];
                    if (s != null && string.Equals(s.Type, "YouTube", StringComparison.OrdinalIgnoreCase))
                    {
                        lastIndex = i;
                    }
                }
            }

            EnsureYouTubeServersStarted(lastIndex + 1);
        }

        private void ApplySlotSetting(int index, BrowserSlotSettings slot)
        {
            if (index < 0 || index >= _slotControls.Count)
            {
                return;
            }

            var control = _slotControls[index];
            control.Visible = slot == null || slot.ShowInGrid;
            var type = (slot?.Type ?? "Url").Trim();

            if (string.Equals(type, "YouTube", StringComparison.OrdinalIgnoreCase))
            {
                var browser = control as WebView2;
                if (browser == null)
                {
                    return;
                }

                if (!control.Visible)
                {
                    browser.Source = new Uri("about:blank");
                    return;
                }

                if (LinkUtils.TryExtractYouTubeVideoId(slot.YouTubeLink, out var videoId))
                {
                    if (index < _youTubeServers.Count)
                    {
                        _youTubeServers[index].VideoId = videoId;
                    }
                }

                browser.Source = new Uri($"http://localhost:{YouTubePortBase + index}/");
                return;
            }

            if (string.Equals(type, "Rdp", StringComparison.OrdinalIgnoreCase))
            {
                var tile = control as RdpTileControl;
                if (tile == null)
                {
                    return;
                }

                var conn = FindRdpConnectionForSlot(slot);
                if (conn == null)
                {
                    tile.Visible = true;
                    tile.Bind(null, "Bağlantı bulunamadı");
                    return;
                }

                tile.Visible = (slot == null || slot.ShowInGrid) && conn.ShowInGrid;
                tile.Bind(conn, conn.ShowInGrid ? "Hazır" : "Gizli");
                return;
            }

            var web = control as WebView2;
            if (web == null)
            {
                return;
            }

            if (!control.Visible)
            {
                web.Source = new Uri("about:blank");
                return;
            }

            if (string.IsNullOrWhiteSpace(slot.Url))
            {
                web.Source = new Uri("about:blank");
                return;
            }

            if (!Uri.TryCreate(LinkUtils.NormalizeUrl(slot.Url), UriKind.Absolute, out var uri))
            {
                web.Source = new Uri("about:blank");
                return;
            }

            web.Source = uri;
        }

        private async void ayarlarToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (var form = new SettingsForm())
            {
                form.ShowDialog(this);
            }

            await ReloadAsync();
        }

        private void tamEkranToolStripButton_Click(object sender, EventArgs e)
        {
            SetKioskMode(!_kioskEnabled);
        }

        private void kullanimToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                this,
                "Kullanım:\r\n" +
                "- Dosya > Ayarlar: kolon/slot düzeni, linkler ve RDP ayarları\r\n" +
                "- Slot 'Grid' kapalıysa ana ekranda gizlenir\r\n" +
                "- RDP slotları: Ayarlar > RDP listesindeki adres ile eşleşmeli\r\n\r\n" +
                "Kısayollar:\r\n" +
                "- ESC / F11: kiosk modundan çık\r\n",
                "Kullanım",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }

        private void hakkindaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (var f = new AboutForm())
            {
                f.ShowDialog(this);
            }
        }

        private void SetKioskMode(bool enabled)
        {
            if (_kioskEnabled == enabled)
            {
                return;
            }

            _kioskEnabled = enabled;

            if (enabled)
            {
                _previousBorderStyle = FormBorderStyle;
                _previousWindowState = WindowState;
                _previousTopMost = TopMost;
                _previousBounds = Bounds;
                _previousMenuVisible = menuStrip1.Visible;
                _previousStartPosition = StartPosition;

                KeyPreview = true;
                FormBorderStyle = FormBorderStyle.None;
                TopMost = true;

                WindowState = FormWindowState.Normal;
                StartPosition = FormStartPosition.Manual;
                Bounds = SystemInformation.VirtualScreen;

                menuStrip1.Visible = false;

                if (_kioskKeyboardHook == null)
                {
                    _kioskKeyboardHook = new LowLevelKeyboardHook();
                    _kioskKeyboardHook.KeyDown += KioskKeyboardHook_KeyDown;
                }

                _kioskKeyboardHook.Start();
            }
            else
            {
                menuStrip1.Visible = _previousMenuVisible;

                TopMost = _previousTopMost;
                FormBorderStyle = _previousBorderStyle;
                WindowState = FormWindowState.Normal;
                StartPosition = _previousStartPosition;
                Bounds = _previousBounds;
                WindowState = _previousWindowState;

                _kioskKeyboardHook?.Stop();
            }
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (_kioskEnabled && e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                SetKioskMode(false);
                return;
            }

            if (_kioskEnabled && e.KeyCode == Keys.F11)
            {
                e.Handled = true;
                SetKioskMode(false);
                return;
            }
        }

        private void KioskKeyboardHook_KeyDown(object sender, Keys key)
        {
            if (key != Keys.Escape && key != Keys.F11)
            {
                return;
            }

            BeginInvoke((Action)(() =>
            {
                if (_kioskEnabled && ContainsFocus)
                {
                    SetKioskMode(false);
                }
            }));
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_kioskEnabled && keyData == Keys.Escape)
            {
                SetKioskMode(false);
                return true;
            }

            if (_kioskEnabled && keyData == Keys.F11)
            {
                SetKioskMode(false);
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);

            _kioskKeyboardHook?.Dispose();
            _kioskKeyboardHook = null;
            _saveColumnWidthsTimer?.Dispose();
            _saveColumnWidthsTimer = null;

            foreach (var server in _youTubeServers)
            {
                server?.Dispose();
            }
            _youTubeServers.Clear();
        }
    }

    internal sealed class YouTubeEmbedServer : IDisposable
    {
        private readonly HttpListener _listener;
        private Task _loop;
        private volatile string _videoId;

        public YouTubeEmbedServer(int port)
        {
            Port = port;
            _listener = new HttpListener();
            _listener.Prefixes.Add($"http://localhost:{port}/");
        }

        public int Port { get; }

        public string VideoId
        {
            get => _videoId;
            set => _videoId = value;
        }

        public void Start()
        {
            if (_listener.IsListening)
            {
                return;
            }

            _listener.Start();
            _loop = Task.Run(ListenLoop);
        }

        private async Task ListenLoop()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch
                {
                    break;
                }

                try
                {
                    await WriteResponse(context.Response);
                }
                catch
                {
                    try { context.Response.OutputStream.Close(); } catch { }
                }
            }
        }

        private async Task WriteResponse(HttpListenerResponse response)
        {
            var videoId = _videoId;
            if (!LinkUtils.IsValidYouTubeId(videoId))
            {
                videoId = "dQw4w9WgXcQ";
            }

            string html = $@"
<!DOCTYPE html>
<html>
<head>
<meta charset='utf-8'>
<title>YouTube</title>
<style>
html,body {{
    margin:0;
    padding:0;
    background:black;
    height:100%;
}}
iframe {{
    width:100%;
    height:100%;
    border:0;
}}
</style>
</head>
<body>
<iframe 
    src='https://www.youtube.com/embed/{videoId}?autoplay=1&mute=1&playsinline=1'
    allow='autoplay; encrypted-media'
    allowfullscreen>
</iframe>
</body>
</html>";

            byte[] buffer = Encoding.UTF8.GetBytes(html);
            response.ContentType = "text/html";
            response.ContentLength64 = buffer.Length;
            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
            response.OutputStream.Close();
        }

        public void Dispose()
        {
            try { _listener.Stop(); } catch { }
            try { _listener.Close(); } catch { }

            try { _loop?.Wait(250); } catch { }
        }
    }

    internal sealed class LowLevelKeyboardHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;

        private IntPtr _hookHandle = IntPtr.Zero;
        private HookProc _hookProc;

        public event EventHandler<Keys> KeyDown;

        public void Start()
        {
            if (_hookHandle != IntPtr.Zero)
            {
                return;
            }

            _hookProc = HookCallback;
            _hookHandle = SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc, GetModuleHandle(null), 0);
        }

        public void Stop()
        {
            if (_hookHandle == IntPtr.Zero)
            {
                return;
            }

            UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
            _hookProc = null;
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                {
                    int vkCode = Marshal.ReadInt32(lParam);
                    try
                    {
                        KeyDown?.Invoke(this, (Keys)vkCode);
                    }
                    catch
                    {
                    }
                }
            }

            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            Stop();
        }

        private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
    }
}
