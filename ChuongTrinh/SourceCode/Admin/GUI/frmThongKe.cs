using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using SportZoneAdmin.BLL;
using SportZoneAdmin.DTO;
using SportZoneAdmin.Utils;

namespace SportZoneAdmin.GUI
{
    /// <summary>UC 1.2.6 - Thống kê doanh thu theo thời gian, báo cáo chi tiết và xuất Excel / PDF / CSV.</summary>
    public class frmThongKe : Form
    {
        private readonly ThongKeBLL bll = new ThongKeBLL();
        private readonly ComboBox cboKieu, cboTieuChi;
        private readonly DateTimePicker dtFrom1, dtTo1, dtFrom2, dtTo2;
        private readonly Chart chart;
        private readonly DataGridView grid1, grid2;
        private readonly Label lblTong, lblSoDon, lblGiam, lblSummary2;
        private string subtitle1 = "", subtitle2 = "";

        private static readonly string[] TenKieu = { "Theo ngày", "Theo tuần", "Theo tháng", "Theo quý", "Theo năm" };
        private static readonly string[] TenTieuChi = { "Theo sản phẩm", "Theo danh mục", "Theo mã giảm giá", "Theo khách hàng", "Theo phương thức thanh toán" };

        public frmThongKe()
        {
            UiHelper.SetupChild(this, "Thống kê doanh thu");
            var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };

            // ----- TAB 1: DOANH THU THEO THỜI GIAN
            var tab1 = new TabPage("Doanh thu theo thời gian") { BackColor = Color.White };
            FlowLayoutPanel tb1 = UiHelper.MakeToolbar();
            cboKieu = UiHelper.AddTool(tb1, "Kiểu:", UiHelper.MakeCombo(120));
            cboKieu.Items.AddRange(TenKieu);
            cboKieu.SelectedIndex = (int)KieuThongKe.Thang;
            var dauThang = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dtFrom1 = UiHelper.AddTool(tb1, "Từ ngày:", UiHelper.MakeDate(dauThang.AddMonths(-5)));
            dtTo1 = UiHelper.AddTool(tb1, "Đến ngày:", UiHelper.MakeDate(DateTime.Today));
            UiHelper.AddTool(tb1, null, UiHelper.MakeButton("Xem thống kê", UiHelper.Primary, 130)).Click += (s, e) => XemDoanhThu();
            UiHelper.AddTool(tb1, null, UiHelper.MakeButton("Xuất Excel", UiHelper.Blue, 110)).Click += (s, e) => Export(grid1, "Báo cáo doanh thu theo thời gian", subtitle1, "excel");
            UiHelper.AddTool(tb1, null, UiHelper.MakeButton("Xuất PDF", UiHelper.Danger, 100)).Click += (s, e) => Export(grid1, "Báo cáo doanh thu theo thời gian", subtitle1, "pdf");

            var cards = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 118, Padding = new Padding(8, 12, 8, 6), BackColor = Color.White };
            lblTong = AddCard(cards, "Tổng doanh thu (thực thu)", Glyph.Money, UiHelper.Success);
            lblSoDon = AddCard(cards, "Số đơn hoàn tất", Glyph.Cart, UiHelper.Blue);
            lblGiam = AddCard(cards, "Tổng tiền giảm giá", Glyph.Tag, UiHelper.Orange);

            chart = new Chart { Dock = DockStyle.Fill, BackColor = Color.White };
            var area = new ChartArea("main");
            area.AxisX.MajorGrid.LineColor = area.AxisY.MajorGrid.LineColor = Color.Gainsboro;
            area.AxisY.LabelStyle.Format = "#,##0";
            area.AxisX.LabelStyle.Font = area.AxisY.LabelStyle.Font = new Font("Segoe UI", 8.5F);
            chart.ChartAreas.Add(area);
            chart.Series.Add(new Series("Doanh thu") { ChartType = SeriesChartType.Column, Color = UiHelper.Primary, ToolTip = "#VALX: #VALY{#,##0} đ" });
            chart.Titles.Add(new Title("Biểu đồ doanh thu", Docking.Top, new Font("Segoe UI", 11F, FontStyle.Bold), UiHelper.PrimaryDark));

            grid1 = UiHelper.MakeGrid();
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = System.Windows.Forms.Orientation.Horizontal, SplitterWidth = 6 };
            split.Panel1.Controls.Add(chart);
            split.Panel2.Controls.Add(grid1);
            tab1.Controls.AddRange(new Control[] { split, cards, tb1 });
            split.BringToFront();
            split.SizeChanged += (s, e) =>
            {
                int desired = (int)(split.Height * 0.58);
                if (desired > split.Panel1MinSize && desired < split.Height - split.Panel2MinSize && Math.Abs(split.SplitterDistance - desired) > 40)
                    split.SplitterDistance = desired;
            };

            // ----- TAB 2: BÁO CÁO CHI TIẾT
            var tab2 = new TabPage("Báo cáo doanh thu chi tiết") { BackColor = Color.White };
            FlowLayoutPanel tb2 = UiHelper.MakeToolbar();
            cboTieuChi = UiHelper.AddTool(tb2, "Tiêu chí:", UiHelper.MakeCombo(220));
            cboTieuChi.Items.AddRange(TenTieuChi);
            cboTieuChi.SelectedIndex = 0;
            dtFrom2 = UiHelper.AddTool(tb2, "Từ ngày:", UiHelper.MakeDate(new DateTime(DateTime.Today.Year, 1, 1)));
            dtTo2 = UiHelper.AddTool(tb2, "Đến ngày:", UiHelper.MakeDate(DateTime.Today));
            UiHelper.AddTool(tb2, null, UiHelper.MakeButton("Xem báo cáo", UiHelper.Primary, 120)).Click += (s, e) => XemBaoCao();
            UiHelper.AddTool(tb2, null, UiHelper.MakeButton("Xuất Excel", UiHelper.Blue, 110)).Click += (s, e) => Export(grid2, "Báo cáo doanh thu " + cboTieuChi.Text.ToLower(), subtitle2, "excel");
            UiHelper.AddTool(tb2, null, UiHelper.MakeButton("Xuất PDF", UiHelper.Danger, 100)).Click += (s, e) => Export(grid2, "Báo cáo doanh thu " + cboTieuChi.Text.ToLower(), subtitle2, "pdf");
            UiHelper.AddTool(tb2, null, UiHelper.MakeButton("CSV", UiHelper.Gray, 70)).Click += (s, e) => Export(grid2, "Báo cáo doanh thu " + cboTieuChi.Text.ToLower(), subtitle2, "csv");

            lblSummary2 = new Label { Dock = DockStyle.Bottom, Height = 34, Font = UiHelper.BoldFont, ForeColor = UiHelper.Primary, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };
            grid2 = UiHelper.MakeGrid();
            tab2.Controls.AddRange(new Control[] { grid2, lblSummary2, tb2 });
            grid2.BringToFront();

            tabs.TabPages.AddRange(new[] { tab1, tab2 });
            tabs.SelectedIndexChanged += (s, e) => { if (tabs.SelectedTab == tab2 && grid2.DataSource == null) XemBaoCao(); };
            UiHelper.StyleTabs(tabs);
            Controls.Add(tabs);
        }

        protected override void OnLoad(EventArgs e) { base.OnLoad(e); XemDoanhThu(); }

        private static Label AddCard(FlowLayoutPanel parent, string title, string glyph, Color color)
        {
            CardPanel card = UiHelper.MakeStatCard(title, glyph, color, out Label value);
            card.Size = new Size(290, 96);
            parent.Controls.Add(card);
            return value;
        }

        private void XemDoanhThu()
        {
            var kieu = (KieuThongKe)cboKieu.SelectedIndex;
            List<DoanhThuDTO> data = null;
            if (!UiHelper.Try(this, () => data = bll.DoanhThuTheoKy(dtFrom1.Value, dtTo1.Value, kieu))) return;

            UiHelper.Bind(grid1, data, "Ky|Kỳ||100", "SoDon|Số đơn hoàn tất|N0|70", "DoanhThuGop|Doanh thu gộp|N0|90", "TienGiam|Giảm giá|N0|80", "DoanhThu|Doanh thu thực thu|N0|100");
            Series s = chart.Series[0];
            s.Points.Clear();
            foreach (DoanhThuDTO d in data) s.Points.AddXY(d.Ky, (double)d.DoanhThu);
            ChartArea area = chart.ChartAreas[0];
            area.AxisX.Interval = data.Count <= 31 ? 1 : 0;
            area.AxisX.LabelStyle.Angle = data.Count > 8 ? -45 : 0;
            chart.Titles[0].Text = $"Biểu đồ doanh thu {TenKieu[(int)kieu].ToLower()} ({dtFrom1.Value:dd/MM/yyyy} - {dtTo1.Value:dd/MM/yyyy})";

            decimal tong = data.Sum(x => x.DoanhThu);
            lblTong.Text = $"{tong:N0} đ";
            lblSoDon.Text = data.Sum(x => x.SoDon).ToString("N0");
            lblGiam.Text = $"{data.Sum(x => x.TienGiam):N0} đ";
            subtitle1 = $"{TenKieu[(int)kieu]}, từ {dtFrom1.Value:dd/MM/yyyy} đến {dtTo1.Value:dd/MM/yyyy}. Tổng thực thu: {tong:N0} đ; số đơn: {lblSoDon.Text}";
            if (tong == 0) UiHelper.Info(this, "Không có doanh thu phát sinh trong khoảng thời gian đã chọn.");
        }

        private void XemBaoCao()
        {
            var tieuChi = (TieuChiBaoCao)cboTieuChi.SelectedIndex;
            List<BaoCaoDoanhThuDTO> data = null;
            if (!UiHelper.Try(this, () => data = bll.BaoCao(dtFrom2.Value, dtTo2.Value, tieuChi))) return;

            string[] nhomNames = { "Sản phẩm", "Danh mục", "Mã giảm giá", "Khách hàng", "Phương thức thanh toán" };
            string tenNhom = nhomNames[Math.Max(0, Math.Min(nhomNames.Length - 1, (int)tieuChi))];
            UiHelper.Bind(grid2, data,
                $"Nhom|{tenNhom}||200", "SoDon|Số đơn hoàn thành|N0|70", "SoLuongBan|Số lượng bán|N0|70",
                "DoanhThuGop|Doanh thu gộp|N0|90", "ChietKhau|Chiết khấu|N0|80", "ThucThu|Doanh thu thực tế|N0|100");

            decimal thucThu = data.Sum(x => x.ThucThu);
            lblSummary2.Text = $"Tổng doanh thu thực tế: {thucThu:N0} đ   |   Chiết khấu: {data.Sum(x => x.ChietKhau):N0} đ   |   Số lượng bán: {data.Sum(x => x.SoLuongBan):N0}";
            subtitle2 = $"{cboTieuChi.Text}, từ {dtFrom2.Value:dd/MM/yyyy} đến {dtTo2.Value:dd/MM/yyyy}. Tổng thực thu: {thucThu:N0} đ";
            if (data.Count == 0) UiHelper.Info(this, "Không có dữ liệu doanh thu trong khoảng thời gian đã chọn.");
        }

        private void Export(DataGridView grid, string title, string subtitle, string format)
        {
            if (grid.Rows.Count == 0) { UiHelper.Warn(this, "Báo cáo trống, không thể xuất file. Hãy bấm Xem trước."); return; }
            string ext = format == "excel" ? "xlsx" : format;
            string filter = format == "excel" ? "Excel (*.xlsx)|*.xlsx" : format == "pdf" ? "PDF (*.pdf)|*.pdf" : "CSV (*.csv)|*.csv";
            using (var dlg = new SaveFileDialog { Filter = filter, FileName = $"BaoCaoDoanhThu_{DateTime.Now:yyyyMMdd_HHmm}.{ext}", Title = "Lưu báo cáo" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                Cursor = Cursors.WaitCursor;
                bool ok = UiHelper.Try(this, () =>
                {
                    if (format == "excel") ReportExporter.ExportExcel(dlg.FileName, title, subtitle, grid);
                    else if (format == "pdf") ReportExporter.ExportPdf(dlg.FileName, title, subtitle, grid);
                    else ReportExporter.ExportCsv(dlg.FileName, title, subtitle, grid);
                });
                Cursor = Cursors.Default;
                if (ok && UiHelper.Confirm(this, $"Đã xuất báo cáo:\n{dlg.FileName}\n\nMở file ngay?"))
                    try { if (File.Exists(dlg.FileName)) Process.Start(dlg.FileName); }
                    catch (Exception ex) { UiHelper.Warn(this, "Không mở được file: " + ex.Message); }
            }
        }
    }
}
