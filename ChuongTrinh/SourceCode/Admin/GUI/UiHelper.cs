using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SportZoneAdmin.BLL;
using SportZoneAdmin.DTO;

namespace SportZoneAdmin.GUI
{
    /// <summary>Hàm dựng giao diện và thông báo dùng chung cho các Form (bảng màu Bảng 3.19, đồng bộ với Web).</summary>
    public static class UiHelper
    {
        public static readonly Color Primary = Color.FromArgb(44, 74, 107);
        public static readonly Color PrimaryDark = Color.FromArgb(30, 53, 80);
        public static readonly Color PrimarySoft = Color.FromArgb(232, 238, 245);
        public static readonly Color Accent = Color.FromArgb(244, 180, 0);
        public static readonly Color Blue = Color.FromArgb(37, 99, 235);
        public static readonly Color Danger = Color.FromArgb(211, 47, 47);
        public static readonly Color Success = Color.FromArgb(21, 128, 61);
        public static readonly Color Gray = Color.FromArgb(100, 116, 139);
        public static readonly Color Orange = Color.FromArgb(232, 115, 12);
        public static readonly Color Purple = Color.FromArgb(124, 58, 237);
        public static readonly Color WarningBack = Color.FromArgb(253, 236, 236);
        public static readonly Color PageBack = Color.FromArgb(244, 246, 248);
        public static readonly Color MenuBack = PrimaryDark;
        public static readonly Color Line = Color.FromArgb(226, 232, 240);
        public static readonly Color TextColor = Color.FromArgb(31, 41, 51);
        public static readonly Color Muted = Color.FromArgb(100, 116, 139);

        public static readonly Font BaseFont = new Font("Segoe UI", 10F);
        public static readonly Font BoldFont = new Font("Segoe UI", 10F, FontStyle.Bold);
        public static readonly Font SmallFont = new Font("Segoe UI", 9F);
        public static readonly Font CardTitleFont = new Font("Segoe UI Semibold", 11F);
        public static readonly Font TitleFont = new Font("Segoe UI", 15F, FontStyle.Bold);
        public static readonly Font BigNumberFont = new Font("Segoe UI", 18F, FontStyle.Bold);

        private static readonly Dictionary<float, Font> iconFonts = new Dictionary<float, Font>();
        private static Icon appIcon;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        public static Font IconFont(float size)
        {
            if (!iconFonts.TryGetValue(size, out Font f)) iconFonts[size] = f = new Font("Segoe MDL2 Assets", size);
            return f;
        }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Icon AppIcon
        {
            get
            {
                if (appIcon == null)
                {
                    using (var bmp = new Bitmap(64, 64))
                    {
                        using (Graphics g = Graphics.FromImage(bmp))
                        {
                            g.Clear(Color.Transparent);
                            DrawShopLogo(g, new Rectangle(2, 2, 60, 60));
                        }
                        IntPtr hIcon = bmp.GetHicon();
                        try { using (Icon tmp = Icon.FromHandle(hIcon)) appIcon = (Icon)tmp.Clone(); }
                        finally { DestroyIcon(hIcon); }
                    }
                }
                return appIcon;
            }
        }

        public static void DrawShopLogo(Graphics g, Rectangle bounds)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = bounds.X, y = bounds.Y, w = bounds.Width, h = bounds.Height;
            Func<float, float, PointF> pt = (nx, ny) => new PointF(x + nx * w, y + ny * h);

            using (var shield = new GraphicsPath())
            {
                shield.AddLine(pt(0.50f, 0.03f), pt(0.93f, 0.16f));
                shield.AddLine(pt(0.93f, 0.16f), pt(0.93f, 0.50f));
                shield.AddBezier(pt(0.93f, 0.50f), pt(0.93f, 0.74f), pt(0.75f, 0.90f), pt(0.50f, 0.98f));
                shield.AddBezier(pt(0.50f, 0.98f), pt(0.25f, 0.90f), pt(0.07f, 0.74f), pt(0.07f, 0.50f));
                shield.AddLine(pt(0.07f, 0.50f), pt(0.07f, 0.16f));
                shield.CloseFigure();

                using (var bg = new LinearGradientBrush(bounds, Color.FromArgb(26, 49, 76), Color.FromArgb(46, 82, 120), 45F))
                    g.FillPath(bg, shield);
                using (var arcPen = new Pen(Color.FromArgb(56, 255, 255, 255), Math.Max(1.5f, w * 0.048f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawBezier(arcPen, pt(0.20f, 0.67f), pt(0.32f, 0.78f), pt(0.56f, 0.79f), pt(0.78f, 0.58f));
                using (var wing = new SolidBrush(Color.FromArgb(62, 255, 255, 255)))
                {
                    g.FillPolygon(wing, new[] { pt(0.17f, 0.34f), pt(0.34f, 0.34f), pt(0.30f, 0.40f), pt(0.17f, 0.40f) });
                    g.FillPolygon(wing, new[] { pt(0.20f, 0.45f), pt(0.32f, 0.45f), pt(0.29f, 0.50f), pt(0.20f, 0.50f) });
                }
                PointF[] bolt = { pt(0.33f, 0.25f), pt(0.72f, 0.25f), pt(0.53f, 0.48f), pt(0.73f, 0.48f), pt(0.36f, 0.80f), pt(0.48f, 0.55f), pt(0.29f, 0.55f) };
                using (var gold = new LinearGradientBrush(bounds, Color.FromArgb(255, 212, 71), Color.FromArgb(217, 146, 0), 45F))
                    g.FillPolygon(gold, bolt);
                using (var hl = new SolidBrush(Color.FromArgb(135, 255, 243, 196)))
                    g.FillPolygon(hl, new[] { pt(0.57f, 0.25f), pt(0.72f, 0.25f), pt(0.53f, 0.48f), pt(0.45f, 0.48f) });
                using (var border = new Pen(Accent, Math.Max(1.8f, w * 0.045f)) { LineJoin = LineJoin.Round })
                    g.DrawPath(border, shield);
            }
        }

        public static Color Blend(Color a, Color b, double t) =>
            Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

        public static Color Darken(Color c, double t) => Blend(c, Color.Black, t);

        public static Color ParentBack(Control c)
        {
            for (Control p = c.Parent; p != null; p = p.Parent)
                if (p.BackColor.A == 255) return p.BackColor;
            return Color.White;
        }

        public static void ClickAll(Control root, EventHandler handler)
        {
            root.Cursor = Cursors.Hand;
            root.Click += handler;
            foreach (Control c in root.Controls) ClickAll(c, handler);
        }

        public static void SetupChild(Form f, string title)
        {
            f.Text = title;
            f.Font = BaseFont;
            f.ForeColor = TextColor;
            f.BackColor = Color.White;
            f.FormBorderStyle = FormBorderStyle.None;
        }

        private static string GlyphFor(string text)
        {
            string t = (text ?? "").ToLowerInvariant();
            if (t.StartsWith("+") || t.StartsWith("thêm") || t.StartsWith("chọn ảnh")) return Glyph.Add;
            if (t.StartsWith("lưu") || t.StartsWith("đồng ý")) return Glyph.Save;
            if (t.StartsWith("xóa")) return Glyph.Delete;
            if (t.StartsWith("làm mới")) return Glyph.Refresh;
            if (t.StartsWith("tìm") || t.StartsWith("lọc")) return Glyph.Search;
            if (t.StartsWith("xem")) return Glyph.Eye;
            if (t.StartsWith("xuất") || t == "csv") return Glyph.Download;
            if (t.StartsWith("xác nhận")) return Glyph.Check;
            if (t.StartsWith("hủy")) return Glyph.Cancel;
            if (t.StartsWith("cập nhật") || t.StartsWith("sửa")) return Glyph.Edit;
            if (t.StartsWith("khôi phục")) return Glyph.Undo;
            if (t.StartsWith("đăng nhập")) return Glyph.User;
            return null;
        }

        public static Button MakeButton(string text, Color back, int width = 120) => new FlatButton
        {
            Text = text, Glyph = GlyphFor(text), Outline = back == Gray, Width = width, Height = 34,
            BackColor = back, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 9.75F),
            Margin = new Padding(3, 3, 6, 3), UseVisualStyleBackColor = false
        };

        public static FlowLayoutPanel MakeToolbar()
        {
            var tb = new FlowLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 56), Padding = new Padding(8, 10, 8, 8), WrapContents = true, BackColor = Color.White
            };
            tb.Resize += (s, e) => tb.Invalidate();
            tb.Paint += (s, e) => { using (var p = new Pen(Line)) e.Graphics.DrawLine(p, 0, tb.Height - 1, tb.Width, tb.Height - 1); };
            return tb;
        }

        public static T AddTool<T>(FlowLayoutPanel toolbar, string label, T control) where T : Control
        {
            if (!string.IsNullOrEmpty(label))
                toolbar.Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = Muted, Margin = new Padding(8, 9, 2, 3) });
            if (!(control is Button)) control.Margin = new Padding(3, 5, 6, 3);
            if (control is TextBox tb) tb.BorderStyle = BorderStyle.FixedSingle;
            toolbar.Controls.Add(control);
            return control;
        }

        public static Label MakeTitle(string text) => new Label
        {
            Text = text, Dock = DockStyle.Top, Height = 42, Font = TitleFont,
            ForeColor = PrimaryDark, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0)
        };

        public static Label MakeCardHeader(string title, string glyph = null)
        {
            var lbl = new Label
            {
                Text = (glyph != null ? "      " : "") + title, Dock = DockStyle.Top, Height = 38,
                Font = CardTitleFont, ForeColor = PrimaryDark, TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.White
            };
            lbl.Paint += (s, e) =>
            {
                if (glyph != null)
                    TextRenderer.DrawText(e.Graphics, glyph, IconFont(12F), new Rectangle(0, 0, 24, lbl.Height - 6), Primary,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
                using (var p = new Pen(Line)) e.Graphics.DrawLine(p, 0, lbl.Height - 1, lbl.Width, lbl.Height - 1);
            };
            return lbl;
        }

        public static CardPanel MakeCard(string title, Control content, string glyph = null)
        {
            var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 8, 16, 14) };
            content.Dock = DockStyle.Fill;
            card.Controls.Add(content);
            card.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.White });
            card.Controls.Add(MakeCardHeader(title, glyph));
            return card;
        }

        public static Panel MakeEditor(string title, out TableLayoutPanel fields, out FlowLayoutPanel buttons, int width = 410)
        {
            var panel = new Panel { Dock = DockStyle.Right, Width = width, Padding = new Padding(12, 10, 8, 8), BackColor = Color.White };
            var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 6, 12, 12), AutoScroll = true };
            fields = new TableLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2, Font = BaseFont, ForeColor = TextColor, BackColor = Color.White, Padding = new Padding(0, 8, 0, 0)
            };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            buttons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 14, 0, 0), Font = BaseFont, BackColor = Color.White };
            card.Controls.Add(buttons);
            card.Controls.Add(fields);
            card.Controls.Add(MakeCardHeader(title));
            panel.Controls.Add(card);
            return panel;
        }

        public static T AddField<T>(TableLayoutPanel table, string label, T control) where T : Control
        {
            int row = table.RowCount++;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = Muted, Anchor = AnchorStyles.Left | AnchorStyles.Top, Margin = new Padding(3, 9, 3, 3) }, 0, row);
            control.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            control.Margin = new Padding(3, 5, 3, 3);
            if (control is TextBox tb) tb.BorderStyle = BorderStyle.FixedSingle;
            table.Controls.Add(control, 1, row);
            return control;
        }

        public static TextBox MakeMultiline(int height = 70) =>
            new TextBox { Multiline = true, Height = height, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.FixedSingle };

        public static NumericUpDown MakeNumber(decimal min, decimal max, decimal increment, bool thousands = true) =>
            new NumericUpDown { Minimum = min, Maximum = max, Increment = increment, ThousandsSeparator = thousands, TextAlign = HorizontalAlignment.Right, BorderStyle = BorderStyle.FixedSingle };

        public static void SetNum(NumericUpDown num, decimal val) =>
            num.Value = Math.Min(num.Maximum, Math.Max(num.Minimum, val));

        public static DateTimePicker MakeDate(DateTime value, string format = "dd/MM/yyyy", int width = 125) =>
            new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = format, Value = value, Width = width };

        public static ComboBox MakeCombo(int width = 170) =>
            new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width, FlatStyle = FlatStyle.Flat };

        public static void OnTextChangedDebounced(TextBox textBox, Action action)
        {
            var timer = new Timer { Interval = 350 };
            timer.Tick += (s, e) => { timer.Stop(); action(); };
            textBox.TextChanged += (s, e) => { timer.Stop(); timer.Start(); };
            textBox.Disposed += (s, e) => timer.Dispose();
        }

        public static void StyleTabs(TabControl tabs)
        {
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.SizeMode = TabSizeMode.Fixed;
            tabs.ItemSize = new Size(210, 38);
            tabs.DrawItem += (s, e) =>
            {
                bool sel = e.Index == tabs.SelectedIndex;
                Rectangle r = tabs.GetTabRect(e.Index);
                e.Graphics.FillRectangle(Brushes.White, r);
                using (var f = new Font("Segoe UI", 10F, sel ? FontStyle.Bold : FontStyle.Regular))
                    TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, f, r, sel ? Primary : Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                if (sel) using (var b = new SolidBrush(Primary)) e.Graphics.FillRectangle(b, r.X + 12, r.Bottom - 3, r.Width - 24, 3);
            };
        }

        public static CardPanel MakeStatCard(string title, string glyph, Color color, out Label value, string footer = null)
        {
            var card = new CardPanel { Size = new Size(260, 100), Padding = new Padding(16, 12, 12, 10), Margin = new Padding(0, 0, 14, 0) };
            var right = new Panel { Dock = DockStyle.Right, Width = 50, BackColor = Color.White };
            right.Controls.Add(new IconBadge { Glyph = glyph, Color = color, Dock = DockStyle.Top, Width = 46, Height = 46 });
            var lblTitle = new Label { Text = title, Dock = DockStyle.Top, Height = 22, ForeColor = Muted, Font = SmallFont, BackColor = Color.White, AutoEllipsis = true };
            value = new Label { Text = "0", Dock = DockStyle.Top, Height = 40, ForeColor = TextColor, Font = BigNumberFont, BackColor = Color.White, AutoEllipsis = true };
            card.Controls.Add(right);
            if (footer != null) card.Controls.Add(new Label { Text = footer, Dock = DockStyle.Top, Height = 20, ForeColor = color, Font = SmallFont, BackColor = Color.White });
            card.Controls.Add(value);
            card.Controls.Add(lblTitle);
            lblTitle.SendToBack();
            right.SendToBack();
            return card;
        }

        public static DataGridView MakeGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, RowHeadersVisible = false, BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None, EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 40, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, GridColor = Line
            };
            g.ColumnHeadersDefaultCellStyle.BackColor = g.ColumnHeadersDefaultCellStyle.SelectionBackColor = PrimarySoft;
            g.ColumnHeadersDefaultCellStyle.ForeColor = g.ColumnHeadersDefaultCellStyle.SelectionForeColor = PrimaryDark;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.75F);
            g.ColumnHeadersDefaultCellStyle.Padding = g.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            g.DefaultCellStyle.ForeColor = g.DefaultCellStyle.SelectionForeColor = TextColor;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 226, 240);
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 252);
            g.RowTemplate.Height = 34;
            g.DataBindingComplete += (s, e) => ApplyColumns(g);
            g.CellPainting += PaintStatusBadge;
            return g;
        }

        private static void PaintStatusBadge(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var grid = (DataGridView)sender;
            string prop = grid.Columns[e.ColumnIndex].DataPropertyName;
            if (prop != "TrangThai" && prop != "TinhTrangKho") return;
            string text = e.Value as string;
            if (string.IsNullOrEmpty(text)) return;
            Color color = prop == "TinhTrangKho" ? StockColor(text) : StatusColor(text);
            if (color == Color.Black) return;

            e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) != 0);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int w = Math.Min(TextRenderer.MeasureText(e.Graphics, text, SmallFont).Width + 16, e.CellBounds.Width - 8);
            var pill = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + (e.CellBounds.Height - 22) / 2, w, 22);
            using (GraphicsPath path = RoundedRect(pill, 11))
            using (var b = new SolidBrush(Blend(color, Color.White, 0.86)))
                e.Graphics.FillPath(b, path);
            TextRenderer.DrawText(e.Graphics, text, SmallFont, pill, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.Handled = true;
        }

        public static void Bind(DataGridView grid, object data, params string[] spec)
        {
            grid.Tag = spec;
            grid.DataSource = null;
            grid.DataSource = data;
            ApplyColumns(grid);
        }

        private static void ApplyColumns(DataGridView grid)
        {
            if (!(grid.Tag is string[] spec)) return;
            foreach (DataGridViewColumn c in grid.Columns) c.Visible = false;
            int order = 0;
            foreach (string s in spec)
            {
                string[] p = s.Split('|');
                if (!grid.Columns.Contains(p[0])) continue;
                DataGridViewColumn col = grid.Columns[p[0]];
                col.Visible = true;
                col.HeaderText = p.Length > 1 ? p[1] : p[0];
                col.DisplayIndex = order++;
                if (p.Length > 2 && p[2] != "")
                {
                    col.DefaultCellStyle.Format = p[2];
                    if (p[2].StartsWith("N")) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                if (p.Length > 3 && p[3] != "") col.FillWeight = float.Parse(p[3], CultureInfo.InvariantCulture);
            }
        }

        public static T Selected<T>(DataGridView grid) where T : class =>
            grid.SelectedRows.Count == 0 ? null : grid.SelectedRows[0].DataBoundItem as T;

        public static void SelectRow<T>(DataGridView grid, string colName, Func<T, bool> match) where T : class
        {
            foreach (DataGridViewRow r in grid.Rows)
                if (r.DataBoundItem is T item && match(item))
                {
                    grid.ClearSelection();
                    grid.CurrentCell = r.Cells[grid.Columns[colName].Index];
                    r.Selected = true;
                    return;
                }
        }

        public static Color StatusColor(string trangThai)
        {
            switch (trangThai)
            {
                case TrangThaiDonHang.ChoXacNhan: return Orange;
                case TrangThaiDonHang.DaXacNhan: return Blue;
                case TrangThaiDonHang.DangGiao: return Purple;
                case TrangThaiDonHang.DaGiao: return Success;
                case TrangThaiDonHang.GiaoThatBai:
                case TrangThaiDonHang.DaHuy: return Danger;
                default: return Color.Black;
            }
        }

        public static Color StockColor(string tinhTrang)
        {
            switch (tinhTrang)
            {
                case "Hết hàng": return Danger;
                case "Sắp hết hàng": return Orange;
                case "Còn hàng": return Success;
                default: return Color.Black;
            }
        }

        public static void Info(IWin32Window owner, string message) =>
            MessageBox.Show(owner, message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Warn(IWin32Window owner, string message) =>
            MessageBox.Show(owner, message, "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static bool Confirm(IWin32Window owner, string message) =>
            MessageBox.Show(owner, message, "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        public static ErrorProvider MakeErrorProvider(ContainerControl form) =>
            new ErrorProvider(form) { BlinkStyle = ErrorBlinkStyle.NeverBlink };

        public static bool TrySave(IWin32Window owner, ErrorProvider ep, IDictionary<string, Control> fields, Action action)
        {
            foreach (Control c in fields.Values) ep.SetError(c, "");
            try { action(); return true; }
            catch (BusinessException ex) when (ex.Field != null && fields.ContainsKey(ex.Field))
            {
                Control c = fields[ex.Field];
                ep.SetError(c, ex.Message);
                c.Focus();
                Warn(owner, ex.Message);
                return false;
            }
            catch (Exception ex) { return Try(owner, () => { throw ex; }); }
        }

        public static bool Try(IWin32Window owner, Action action)
        {
            try { action(); return true; }
            catch (BusinessException ex) { Warn(owner, ex.Message); }
            catch (SqlException ex) { MessageBox.Show(owner, "Lỗi cơ sở dữ liệu:\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            catch (Exception ex) { MessageBox.Show(owner, "Đã xảy ra lỗi:\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            return false;
        }
    }

    public static class InputDialog
    {
        public static string Show(IWin32Window owner, string title, string prompt, string defaultValue = "", bool multiline = false)
        {
            using (var f = new Form
            {
                Text = title, Font = UiHelper.BaseFont, FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false,
                ShowInTaskbar = false, ClientSize = new Size(440, multiline ? 240 : 160)
            })
            {
                var lbl = new Label { Text = prompt, Left = 12, Top = 12, Width = 416, Height = 40 };
                var txt = new TextBox
                {
                    Left = 12, Top = 56, Width = 416, Text = defaultValue, Multiline = multiline,
                    Height = multiline ? 110 : 27, ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None
                };
                Button ok = UiHelper.MakeButton("Đồng ý", UiHelper.Primary, 100);
                ok.Location = new Point(220, f.ClientSize.Height - 46);
                ok.DialogResult = DialogResult.OK;
                Button cancel = UiHelper.MakeButton("Hủy bỏ", UiHelper.Gray, 100);
                cancel.Location = new Point(328, f.ClientSize.Height - 46);
                cancel.DialogResult = DialogResult.Cancel;

                f.Controls.AddRange(new Control[] { lbl, txt, ok, cancel });
                if (!multiline) f.AcceptButton = ok;
                f.CancelButton = cancel;
                return f.ShowDialog(owner) == DialogResult.OK ? txt.Text.Trim() : null;
            }
        }
    }
}
