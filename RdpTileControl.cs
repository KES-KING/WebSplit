using System;
using System.Drawing;
using System.Windows.Forms;

namespace WebSplit
{
    internal sealed class RdpTileControl : UserControl
    {
        private readonly Label _addressLabel;
        private readonly Label _userLabel;
        private readonly Label _statusLabel;
        private readonly Button _connectButton;
        private readonly RdpAxHost _rdp;

        private RdpConnectionSettings _connection;
        private bool _connected;

        public RdpTileControl()
        {
            BackColor = Color.FromArgb(20, 20, 20);
            ForeColor = Color.White;
            Padding = new Padding(10);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));

            _addressLabel = new Label { AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold) };
            _userLabel = new Label { AutoSize = true };
            _statusLabel = new Label { AutoSize = true, ForeColor = Color.Gainsboro };

            _connectButton = new Button { Text = "Bağlan", Dock = DockStyle.Right, Width = 90 };
            _connectButton.Click += (_, __) => Connect();

            _rdp = new RdpAxHost
            {
                Dock = DockStyle.Fill,
                Enabled = true,
            };
            _rdp.SizeChanged += (_, __) =>
            {
                if (_connected)
                {
                    _rdp.UpdateResolutionToControl();
                }
            };

            layout.Controls.Add(_addressLabel, 0, 0);
            layout.Controls.Add(_userLabel, 0, 1);
            layout.Controls.Add(_statusLabel, 0, 2);
            layout.Controls.Add(_rdp, 0, 3);
            layout.Controls.Add(_connectButton, 0, 4);

            Controls.Add(layout);

            Bind(null, "RDP");
        }

        public RdpConnectionSettings Connection => _connection;

        public void Bind(RdpConnectionSettings connection, string status)
        {
            _connection = connection;

            if (connection == null)
            {
                _addressLabel.Text = "RDP";
                _userLabel.Text = "";
                _statusLabel.Text = status ?? "";
                _connectButton.Enabled = false;
                _rdp.Visible = false;
                return;
            }

            _addressLabel.Text = connection.Address ?? "";
            var user = (connection.Username ?? "").Trim();
            _userLabel.Text = user.Length > 0 ? ("Kullanıcı: " + user) : "Kullanıcı: (boş)";
            _statusLabel.Text = status ?? "";
            _connectButton.Enabled = true;
            _rdp.Visible = true;
            if (_connected)
            {
                _rdp.UpdateResolutionToControl();
            }
        }

        public void Connect()
        {
            if (_connection == null)
            {
                return;
            }

            if (_connected)
            {
                return;
            }

            _statusLabel.Text = "Bağlanıyor...";
            if (_rdp.TryConnect(_connection.Address, _connection.Username, _connection.Password, out var error))
            {
                _connected = true;
                _rdp.UpdateResolutionToControl();
                _statusLabel.Text = "Bağlandı";
                return;
            }

            _statusLabel.Text = string.IsNullOrWhiteSpace(error) ? "Bağlantı hatası" : ("Bağlantı hatası: " + error);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    _rdp?.DisconnectSafe();
                }
                catch
                {
                }
            }

            base.Dispose(disposing);
        }
    }
}
