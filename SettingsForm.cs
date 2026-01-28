using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WebSplit
{
    internal sealed class SettingsForm : Form
    {
        private DataGridView _columnsGrid;
        private DataGridView _slotsGrid;
        private readonly BindingList<ColumnRow> _columnsBinding;
        private readonly BindingList<SlotRow> _slotsBinding;
        private bool _syncing;
        private readonly BindingList<RdpRow> _rdpBinding;
        private DataGridView _rdpGrid;
        private int _columnDragRowIndex = -1;
        private Point _columnDragStartPoint;

        private sealed class ColumnRow
        {
            public int No { get; set; }
            public string Orientation { get; set; } // "Altlı Üstlü" | "Yan Yana"
            public int Count { get; set; }
            public double WidthWeight { get; set; }
        }

        private sealed class SlotRow
        {
            public int No { get; set; }
            public int Column { get; set; }
            public int Position { get; set; }
            public string Type { get; set; } // "Normal" | "YouTube"
            public string Url { get; set; }
            public string YouTubeLink { get; set; }
            public string RdpAddress { get; set; }
            public double SizeWeight { get; set; }
            public bool ShowInGrid { get; set; }
        }

        private sealed class RdpRow
        {
            public string Address { get; set; }
            public string Username { get; set; }
            public string Password { get; set; }
            public bool ShowInGrid { get; set; }
        }

        public SettingsForm()
        {
            Text = "Ayarlar";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = SystemFonts.MessageBoxFont;
            ClientSize = new Size(1040, 640);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                ColumnCount = 1,
                RowCount = 2,
            };
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));

            _columnsBinding = new BindingList<ColumnRow>();
            _slotsBinding = new BindingList<SlotRow>();
            _rdpBinding = new BindingList<RdpRow>();

            var tabs = new TabControl { Dock = DockStyle.Fill };
            var tabLayout = new TabPage { Text = "Ekran" };
            var tabRdp = new TabPage { Text = "RDP" };

            var layoutPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            layoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 170f));
            layoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            var top = BuildColumnsPanel();
            layoutPanel.Controls.Add(top, 0, 0);
            _slotsGrid = BuildSlotsGrid();
            layoutPanel.Controls.Add(_slotsGrid, 0, 1);
            tabLayout.Controls.Add(layoutPanel);

            var rdpPanel = BuildRdpPanel();
            tabRdp.Controls.Add(rdpPanel);

            tabs.TabPages.Add(tabLayout);
            tabs.TabPages.Add(tabRdp);

            root.Controls.Add(tabs, 0, 0);

            var bottom = BuildButtons();
            root.Controls.Add(bottom, 0, 1);

            Controls.Add(root);

            LoadFromSettings();
        }

        private Control BuildColumnsPanel()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
            };
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));

            _columnsGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AllowDrop = true,
            };

            _columnsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(ColumnRow.No),
                DataPropertyName = nameof(ColumnRow.No),
                HeaderText = "Kolon",
                ReadOnly = true,
                Width = 60,
            });

            var orientationCol = new DataGridViewComboBoxColumn
            {
                Name = nameof(ColumnRow.Orientation),
                DataPropertyName = nameof(ColumnRow.Orientation),
                HeaderText = "İç Yerleşim",
                Width = 140,
                FlatStyle = FlatStyle.Flat,
            };
            orientationCol.Items.Add("Altlı Üstlü");
            orientationCol.Items.Add("Yan Yana");
            _columnsGrid.Columns.Add(orientationCol);

            _columnsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(ColumnRow.Count),
                DataPropertyName = nameof(ColumnRow.Count),
                HeaderText = "Kutu Sayısı",
                Width = 90,
            });

            _columnsGrid.DataSource = _columnsBinding;
            _columnsGrid.CellValueChanged += (_, __) => SyncSlotsToColumns();
            _columnsGrid.RowsAdded += (_, __) => SyncSlotsToColumns();
            _columnsGrid.RowsRemoved += (_, __) => SyncSlotsToColumns();
            _columnsGrid.MouseDown += ColumnsGrid_MouseDown;
            _columnsGrid.MouseMove += ColumnsGrid_MouseMove;
            _columnsGrid.DragOver += ColumnsGrid_DragOver;
            _columnsGrid.DragDrop += ColumnsGrid_DragDrop;
            _columnsGrid.CurrentCellDirtyStateChanged += (_, __) =>
            {
                if (_columnsGrid.IsCurrentCellDirty)
                {
                    _columnsGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };
            _columnsGrid.DataError += (_, __) => { };

            panel.Controls.Add(_columnsGrid, 0, 0);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 6, 0, 0),
            };

            var addCol = new Button { Text = "Kolon Ekle", AutoSize = true };
            var removeCol = new Button { Text = "Kolon Sil", AutoSize = true };
            var help = new Label
            {
                Text = "Her kolonun içindeki kutular: Altlı Üstlü (dikey) veya Yan Yana (yatay) olabilir.",
                AutoSize = true,
                Padding = new Padding(12, 6, 0, 0),
            };

            addCol.Click += (_, __) => AddColumn();
            removeCol.Click += (_, __) => RemoveSelectedColumn();

            buttons.Controls.Add(addCol);
            buttons.Controls.Add(removeCol);
            buttons.Controls.Add(help);

            panel.Controls.Add(buttons, 0, 1);

            return panel;
        }

        private void ColumnsGrid_MouseDown(object sender, MouseEventArgs e)
        {
            var hit = _columnsGrid.HitTest(e.X, e.Y);
            _columnDragRowIndex = hit.RowIndex;
            _columnDragStartPoint = new Point(e.X, e.Y);
        }

        private void ColumnsGrid_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (_columnDragRowIndex < 0 || _columnDragRowIndex >= _columnsBinding.Count)
            {
                return;
            }

            var dx = Math.Abs(e.X - _columnDragStartPoint.X);
            var dy = Math.Abs(e.Y - _columnDragStartPoint.Y);
            if (dx < SystemInformation.DragSize.Width / 2 && dy < SystemInformation.DragSize.Height / 2)
            {
                return;
            }

            _columnsGrid.DoDragDrop(_columnDragRowIndex, DragDropEffects.Move);
        }

        private void ColumnsGrid_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(int)))
            {
                e.Effect = DragDropEffects.Move;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void ColumnsGrid_DragDrop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(int)))
            {
                return;
            }

            int from = (int)e.Data.GetData(typeof(int));
            var clientPoint = _columnsGrid.PointToClient(new Point(e.X, e.Y));
            int to = _columnsGrid.HitTest(clientPoint.X, clientPoint.Y).RowIndex;
            if (to < 0)
            {
                to = _columnsBinding.Count - 1;
            }

            MoveColumn(from, to);
        }

        private void MoveColumn(int fromIndex, int toIndex)
        {
            if (fromIndex == toIndex)
            {
                return;
            }

            if (fromIndex < 0 || fromIndex >= _columnsBinding.Count)
            {
                return;
            }

            if (toIndex < 0) toIndex = 0;
            if (toIndex >= _columnsBinding.Count) toIndex = _columnsBinding.Count - 1;

            // Compute slot segment for the column (column-major).
            int oldStart = 0;
            for (int i = 0; i < fromIndex; i++)
            {
                oldStart += Math.Max(1, _columnsBinding[i].Count);
            }
            int segCount = Math.Max(1, _columnsBinding[fromIndex].Count);
            if (oldStart + segCount > _slotsBinding.Count)
            {
                segCount = Math.Max(0, _slotsBinding.Count - oldStart);
            }

            var seg = new List<SlotRow>();
            for (int i = 0; i < segCount; i++)
            {
                seg.Add(_slotsBinding[oldStart]);
                _slotsBinding.RemoveAt(oldStart);
            }

            var col = _columnsBinding[fromIndex];
            _columnsBinding.RemoveAt(fromIndex);
            if (toIndex > fromIndex)
            {
                toIndex--;
            }
            _columnsBinding.Insert(toIndex, col);

            int newStart = 0;
            for (int i = 0; i < toIndex; i++)
            {
                newStart += Math.Max(1, _columnsBinding[i].Count);
            }
            if (newStart > _slotsBinding.Count)
            {
                newStart = _slotsBinding.Count;
            }

            for (int i = 0; i < seg.Count; i++)
            {
                _slotsBinding.Insert(newStart + i, seg[i]);
            }

            SyncSlotsToColumns();

            try
            {
                _columnsGrid.ClearSelection();
                if (toIndex >= 0 && toIndex < _columnsGrid.Rows.Count)
                {
                    _columnsGrid.Rows[toIndex].Selected = true;
                    _columnsGrid.CurrentCell = _columnsGrid.Rows[toIndex].Cells[0];
                }
            }
            catch
            {
            }
        }

        private DataGridView BuildSlotsGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
                MultiSelect = false,
            };

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(SlotRow.No),
                DataPropertyName = nameof(SlotRow.No),
                HeaderText = "#",
                ReadOnly = true,
                Width = 46,
            });

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(SlotRow.Column),
                DataPropertyName = nameof(SlotRow.Column),
                HeaderText = "Kolon",
                ReadOnly = true,
                Width = 60,
            });

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(SlotRow.Position),
                DataPropertyName = nameof(SlotRow.Position),
                HeaderText = "Sıra",
                ReadOnly = true,
                Width = 52,
            });

            grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = nameof(SlotRow.ShowInGrid),
                DataPropertyName = nameof(SlotRow.ShowInGrid),
                HeaderText = "Grid",
                Width = 50,
            });

            var typeCol = new DataGridViewComboBoxColumn
            {
                Name = nameof(SlotRow.Type),
                DataPropertyName = nameof(SlotRow.Type),
                HeaderText = "Tür",
                Width = 110,
                FlatStyle = FlatStyle.Flat,
            };
            typeCol.Items.Add("Normal");
            typeCol.Items.Add("YouTube");
            typeCol.Items.Add("RDP");
            grid.Columns.Add(typeCol);

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(SlotRow.Url),
                DataPropertyName = nameof(SlotRow.Url),
                HeaderText = "Normal Link",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 40f,
            });

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(SlotRow.YouTubeLink),
                DataPropertyName = nameof(SlotRow.YouTubeLink),
                HeaderText = "YouTube Link",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 30f,
            });

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(SlotRow.RdpAddress),
                DataPropertyName = nameof(SlotRow.RdpAddress),
                HeaderText = "RDP Adres",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 30f,
            });

            grid.DataSource = _slotsBinding;
            grid.CellValueChanged += (_, __) => UpdateSlotReadOnlyState();
            grid.CurrentCellDirtyStateChanged += (_, __) =>
            {
                if (grid.IsCurrentCellDirty)
                {
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };
            grid.DataError += (_, __) => { };

            return grid;
        }

        private Control BuildButtons()
        {
            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 6, 0, 0),
            };
            container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));

            var left = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
            };

            var importBtn = new Button { Text = "İçe Aktar...", AutoSize = true };
            var exportBtn = new Button { Text = "Dışa Aktar...", AutoSize = true };
            importBtn.Click += (_, __) => ImportConfig();
            exportBtn.Click += (_, __) => ExportConfig();
            left.Controls.Add(importBtn);
            left.Controls.Add(exportBtn);

            var right = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
            };

            var save = new Button { Text = "Kaydet", AutoSize = true };
            var cancel = new Button { Text = "İptal", AutoSize = true, DialogResult = DialogResult.Cancel };
            save.Click += (_, __) => SaveAndClose();

            AcceptButton = save;
            CancelButton = cancel;

            right.Controls.Add(save);
            right.Controls.Add(cancel);

            container.Controls.Add(left, 0, 0);
            container.Controls.Add(right, 1, 0);
            return container;
        }

        private void LoadFromSettings()
        {
            var layout = LayoutSettingsStore.Load();
            ApplyLayoutToUi(layout);
        }

        private void ApplyLayoutToUi(AppLayoutSettings layout)
        {
            layout = layout ?? AppLayoutSettings.CreateDefault();
            layout.Normalize();

            _columnsBinding.Clear();
            for (int i = 0; i < layout.Columns.Count; i++)
            {
                var col = layout.Columns[i];
                _columnsBinding.Add(new ColumnRow
                {
                    No = i + 1,
                    Orientation = string.Equals(col.Orientation, "Horizontal", StringComparison.OrdinalIgnoreCase) ? "Yan Yana" : "Altlı Üstlü",
                    Count = col.Count,
                    WidthWeight = col.WidthWeight,
                });
            }

            _slotsBinding.Clear();
            for (int i = 0; i < layout.Slots.Count; i++)
            {
                var slot = layout.Slots[i];
                _slotsBinding.Add(new SlotRow
                {
                    No = i + 1,
                    Type = string.Equals(slot.Type, "YouTube", StringComparison.OrdinalIgnoreCase) ? "YouTube" :
                           (string.Equals(slot.Type, "Rdp", StringComparison.OrdinalIgnoreCase) ? "RDP" : "Normal"),
                    Url = slot.Url ?? string.Empty,
                    YouTubeLink = slot.YouTubeLink ?? string.Empty,
                    RdpAddress = slot.RdpAddress ?? string.Empty,
                    SizeWeight = slot.SizeWeight,
                    ShowInGrid = slot.ShowInGrid,
                });
            }

            SyncSlotsToColumns();
            UpdateSlotReadOnlyState();

            _rdpBinding.Clear();
            foreach (var conn in RdpSettingsStore.Load())
            {
                _rdpBinding.Add(new RdpRow
                {
                    Address = conn.Address ?? string.Empty,
                    Username = conn.Username ?? string.Empty,
                    Password = conn.Password ?? string.Empty,
                    ShowInGrid = conn.ShowInGrid,
                });
            }
        }

        private void AddColumn()
        {
            _columnsBinding.Add(new ColumnRow
            {
                No = _columnsBinding.Count + 1,
                Orientation = "Altlı Üstlü",
                Count = 1,
                WidthWeight = 0,
            });
            SyncSlotsToColumns();
        }

        private void RemoveSelectedColumn()
        {
            if (_columnsBinding.Count <= 1)
            {
                return;
            }

            int idx = _columnsGrid.CurrentRow?.Index ?? -1;
            if (idx < 0 || idx >= _columnsBinding.Count)
            {
                idx = _columnsBinding.Count - 1;
            }

            _columnsBinding.RemoveAt(idx);
            SyncSlotsToColumns();
        }

        private void SyncSlotsToColumns()
        {
            if (_syncing)
            {
                return;
            }

            _syncing = true;
            try
            {
                if (_columnsBinding.Count == 0)
                {
                    _columnsBinding.Add(new ColumnRow { No = 1, Orientation = "Altlı Üstlü", Count = 1 });
                }

                for (int i = 0; i < _columnsBinding.Count; i++)
                {
                    var c = _columnsBinding[i];
                    c.No = i + 1;

                    if (c.Count < 1)
                    {
                        c.Count = 1;
                    }

                    if (c.Count > 50)
                    {
                        c.Count = 50;
                    }

                    if (!string.Equals(c.Orientation, "Altlı Üstlü", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(c.Orientation, "Yan Yana", StringComparison.OrdinalIgnoreCase))
                    {
                        c.Orientation = "Altlı Üstlü";
                    }
                }

                int desired = _columnsBinding.Sum(c => Math.Max(1, c.Count));

                while (_slotsBinding.Count < desired)
                {
                _slotsBinding.Add(new SlotRow
                {
                    No = _slotsBinding.Count + 1,
                    Type = "Normal",
                    Url = "https://www.google.com",
                    YouTubeLink = "",
                    RdpAddress = "",
                    SizeWeight = 0,
                    ShowInGrid = true,
                });
            }

                while (_slotsBinding.Count > desired)
                {
                    _slotsBinding.RemoveAt(_slotsBinding.Count - 1);
                }

                int slotIndex = 0;
                for (int colIndex = 0; colIndex < _columnsBinding.Count; colIndex++)
                {
                    int count = Math.Max(1, _columnsBinding[colIndex].Count);
                    for (int pos = 0; pos < count; pos++)
                    {
                        if (slotIndex >= _slotsBinding.Count)
                        {
                            break;
                        }

                        var slot = _slotsBinding[slotIndex];
                        slot.No = slotIndex + 1;
                        slot.Column = colIndex + 1;
                        slot.Position = pos + 1;
                        slotIndex++;
                    }
                }

                _columnsGrid.Refresh();
                _slotsGrid.Refresh();
                UpdateSlotReadOnlyState();
            }
            finally
            {
                _syncing = false;
            }
        }

        private void UpdateSlotReadOnlyState()
        {
            foreach (DataGridViewRow row in _slotsGrid.Rows)
            {
                if (!(row.DataBoundItem is SlotRow item))
                {
                    continue;
                }

                bool isYouTube = string.Equals(item.Type, "YouTube", StringComparison.OrdinalIgnoreCase);
                bool isRdp = string.Equals(item.Type, "RDP", StringComparison.OrdinalIgnoreCase);
                bool isNormal = !isYouTube && !isRdp;

                row.Cells[nameof(SlotRow.Url)].ReadOnly = !isNormal;
                row.Cells[nameof(SlotRow.YouTubeLink)].ReadOnly = !isYouTube;
                row.Cells[nameof(SlotRow.RdpAddress)].ReadOnly = !isRdp;
            }
        }

        private void SaveAndClose()
        {
            var layout = BuildLayoutFromUi();

            var error = ValidateLayout(layout);
            if (!string.IsNullOrWhiteSpace(error))
            {
                MessageBox.Show(this, error, "Hatalı Ayar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LayoutSettingsStore.Save(layout);
            RdpSettingsStore.Save(BuildRdpFromUi());
            DialogResult = DialogResult.OK;
            Close();
        }

        private AppLayoutSettings BuildLayoutFromUi()
        {
            _columnsGrid.EndEdit();
            _slotsGrid.EndEdit();

            SyncSlotsToColumns();

            var layout = new AppLayoutSettings
            {
                Columns = _columnsBinding.Select(c => new LayoutColumnSettings
                {
                    Orientation = string.Equals(c.Orientation, "Yan Yana", StringComparison.OrdinalIgnoreCase) ? "Horizontal" : "Vertical",
                    Count = Math.Max(1, c.Count),
                    WidthWeight = c.WidthWeight,
                }).ToList(),
                Slots = _slotsBinding.Select(s => new BrowserSlotSettings
                {
                    Type = string.Equals(s.Type, "YouTube", StringComparison.OrdinalIgnoreCase) ? "YouTube" :
                           (string.Equals(s.Type, "RDP", StringComparison.OrdinalIgnoreCase) ? "Rdp" : "Url"),
                    Url = (s.Url ?? string.Empty).Trim(),
                    YouTubeLink = (s.YouTubeLink ?? string.Empty).Trim(),
                    RdpAddress = (s.RdpAddress ?? string.Empty).Trim(),
                    SizeWeight = s.SizeWeight,
                    ShowInGrid = s.ShowInGrid,
                }).ToList(),
            };
            layout.Normalize();
            return layout;
        }

        private List<RdpConnectionSettings> BuildRdpFromUi()
        {
            if (_rdpGrid != null)
            {
                _rdpGrid.EndEdit();
            }

            var list = new List<RdpConnectionSettings>();
            foreach (var row in _rdpBinding)
            {
                if (row == null)
                {
                    continue;
                }

                var address = (row.Address ?? string.Empty).Trim();
                if (address.Length == 0)
                {
                    continue;
                }

                list.Add(new RdpConnectionSettings
                {
                    Address = address,
                    Username = (row.Username ?? string.Empty).Trim(),
                    Password = row.Password ?? string.Empty,
                    ShowInGrid = row.ShowInGrid,
                });
            }
            return list;
        }

        private Control BuildRdpPanel()
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(6) };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
            var add = new Button { Text = "Ekle", AutoSize = true };
            var remove = new Button { Text = "Sil", AutoSize = true };
            buttons.Controls.Add(add);
            buttons.Controls.Add(remove);
            panel.Controls.Add(buttons, 0, 0);

            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
            };

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(RdpRow.Address),
                HeaderText = "Adres",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 45f,
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(RdpRow.Username),
                HeaderText = "Kullanıcı",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 25f,
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(RdpRow.Password),
                HeaderText = "Şifre",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 25f,
            });

            grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                DataPropertyName = nameof(RdpRow.ShowInGrid),
                HeaderText = "Grid",
                Width = 50,
            });

            grid.DataSource = _rdpBinding;
            grid.DataError += (_, __) => { };

            add.Click += (_, __) =>
            {
                _rdpBinding.Add(new RdpRow { Address = "", Username = "", Password = "", ShowInGrid = true });
            };
            remove.Click += (_, __) =>
            {
                int idx = grid.CurrentRow?.Index ?? -1;
                if (idx >= 0 && idx < _rdpBinding.Count)
                {
                    _rdpBinding.RemoveAt(idx);
                }
            };

            panel.Controls.Add(grid, 0, 1);

            _rdpGrid = grid;
            return panel;
        }

        private void ExportConfig()
        {
            var layout = BuildLayoutFromUi();
            var error = ValidateLayout(layout);
            if (!string.IsNullOrWhiteSpace(error))
            {
                MessageBox.Show(this, error, "Hatalı Ayar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var rdp = BuildRdpFromUi();

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "WebSplit Config (*.config)|*.config|Tüm Dosyalar (*.*)|*.*";
                sfd.DefaultExt = "config";
                sfd.AddExtension = true;
                sfd.FileName = "websplit.config";

                if (sfd.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    LayoutSettingsStore.ExportToConfigFile(sfd.FileName, layout, rdp);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Dışa Aktarma Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ImportConfig()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "WebSplit Config (*.config)|*.config|Tüm Dosyalar (*.*)|*.*";
                ofd.Multiselect = false;

                if (ofd.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    var layout = LayoutSettingsStore.ImportFromConfigFile(ofd.FileName);
                    var error = ValidateLayout(layout);
                    if (!string.IsNullOrWhiteSpace(error))
                    {
                        MessageBox.Show(this, error, "Geçersiz Config", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    ApplyLayoutToUi(layout);
                    ReloadRdpFromStore();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "İçe Aktarma Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ReloadRdpFromStore()
        {
            _rdpBinding.Clear();
            foreach (var conn in RdpSettingsStore.Load())
            {
                _rdpBinding.Add(new RdpRow
                {
                    Address = conn.Address ?? string.Empty,
                    Username = conn.Username ?? string.Empty,
                    Password = conn.Password ?? string.Empty,
                    ShowInGrid = conn.ShowInGrid,
                });
            }
        }

        private static string ValidateLayout(AppLayoutSettings layout)
        {
            var rdp = RdpSettingsStore.Load();
            for (int i = 0; i < layout.Slots.Count; i++)
            {
                int no = i + 1;
                var slot = layout.Slots[i];

                if (string.Equals(slot.Type, "YouTube", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(slot.YouTubeLink) || !LinkUtils.TryExtractYouTubeVideoId(slot.YouTubeLink, out _))
                    {
                        return $"Kutucuk {no}: Geçersiz YouTube link/ID.";
                    }
                }
                else if (string.Equals(slot.Type, "Rdp", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(slot.RdpAddress))
                    {
                        return $"Kutucuk {no}: RDP adres boş olamaz.";
                    }

                    bool exists = rdp.Any(x => string.Equals((x.Address ?? "").Trim(), slot.RdpAddress.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (!exists)
                    {
                        return $"Kutucuk {no}: RDP adres RDP listesinde yok.";
                    }
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(slot.Url) || !Uri.TryCreate(LinkUtils.NormalizeUrl(slot.Url), UriKind.Absolute, out _))
                    {
                        return $"Kutucuk {no}: Geçersiz normal link.";
                    }
                }
            }

            return string.Empty;
        }
    }
}
