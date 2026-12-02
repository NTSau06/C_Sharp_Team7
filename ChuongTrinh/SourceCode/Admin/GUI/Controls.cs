using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SportZoneAdmin.GUI
{
    /// <summary>Mã biểu tượng của font "Segoe MDL2 Assets" có sẵn trên Windows 10/11.</summary>
    public static class Glyph
    {
        public const string Home = "\uE80F", List = "\uE71D", Bag = "\uE719", Box = "\uE7B8", Download = "\uE896", Cart = "\uE7BF", People = "\uE716";
        public const string User = "\uE77B", Tag = "\uE8EC", Chart = "\uE9D2", Lock = "\uE72E", SignOut = "\uF3B1", Search = "\uE721", Refresh = "\uE72C";
        public const string Add = "\uE710", Save = "\uE74E", Delete = "\uE74D", Edit = "\uE70F", Calendar = "\uE787", Money = "\uE8C7", Warning = "\uE7BA";
        public const string Eye = "\uE7B3", Check = "\uE73E", Document = "\uE8A5", Database = "\uE7F4", Undo = "\uE7A7", Cancel = "\uE711";
    }

    public class FlatButton : Button
    {
        private bool hover, down;
        public string Glyph { get; set; }
        public bool Outline { get; set; }
        public int Radius { get; set; } = 8;

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(UiHelper.ParentBack(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill, border, fore;
            if (Outline)
            {
                fill = down ? UiHelper.Line : hover ? UiHelper.PageBack : Color.White;
                border = hover ? UiHelper.Gray : UiHelper.Line;
                fore = Enabled ? UiHelper.TextColor : UiHelper.Muted;
            }
            else
            {
                Color baseColor = Enabled ? BackColor : UiHelper.Blend(BackColor, Color.White, 0.5);
                fill = border = !Enabled ? baseColor : down ? UiHelper.Darken(baseColor, 0.18) : hover ? UiHelper.Darken(baseColor, 0.09) : baseColor;
                fore = ForeColor;
            }

            using (GraphicsPath path = UiHelper.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), Radius))
            using (var b = new SolidBrush(fill))
            using (var p = new Pen(border))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }

            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
            Size ts = TextRenderer.MeasureText(g, Text, Font, Size.Empty, flags);
            bool showIcon = !string.IsNullOrEmpty(Glyph) && ts.Width + 34 <= Width;
            int iconW = showIcon ? 22 : 0, x = (Width - ts.Width - iconW) / 2;
            if (showIcon)
                TextRenderer.DrawText(g, Glyph, UiHelper.IconFont(10F), new Rectangle(x, 0, 18, Height), fore, flags | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x + iconW, 0, ts.Width + 4, Height), fore, flags);

            if (Focused && ShowFocusCues)
                using (GraphicsPath path = UiHelper.RoundedRect(new Rectangle(2, 2, Width - 5, Height - 5), Math.Max(2, Radius - 2)))
                using (var p = new Pen(Color.FromArgb(160, Outline ? UiHelper.Primary : Color.White)) { DashStyle = DashStyle.Dot })
                    g.DrawPath(p, path);
        }
    }

    public class SideMenuButton : Button
    {
        private bool hover, selected;
        public string Glyph { get; set; }
        public Color NormalText { get; set; } = Color.FromArgb(199, 210, 224);
        public bool Selected { get => selected; set { selected = value; Invalidate(); } }

        public SideMenuButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 10.5F);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(UiHelper.ParentBack(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (selected || hover)
                using (GraphicsPath path = UiHelper.RoundedRect(new Rectangle(10, 3, Width - 21, Height - 7), 8))
                using (var b = new SolidBrush(selected ? UiHelper.Primary : Color.FromArgb(38, 66, 96)))
                    g.FillPath(b, path);
            if (selected)
                using (GraphicsPath bar = UiHelper.RoundedRect(new Rectangle(10, Height / 2 - 10, 4, 20), 2))
                using (var b = new SolidBrush(UiHelper.Accent))
                    g.FillPath(b, bar);

            Color fore = selected || hover ? Color.White : NormalText;
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            if (!string.IsNullOrEmpty(Glyph))
                TextRenderer.DrawText(g, Glyph, UiHelper.IconFont(12F), new Rectangle(26, 0, 24, Height), fore, flags | TextFormatFlags.HorizontalCenter);
            using (var f = new Font(Font, selected ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(g, Text, f, new Rectangle(60, 0, Width - 70, Height), fore, flags);
        }
    }

    public class CardPanel : Panel
    {
        public int Radius { get; set; } = 10;
        public Color BorderColor { get; set; } = UiHelper.Line;

        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Color.White;
            Padding = new Padding(14);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(UiHelper.ParentBack(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = UiHelper.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), Radius))
            using (var b = new SolidBrush(BackColor))
            using (var p = new Pen(BorderColor))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
        }
    }

    public class InputBox : Panel
    {
        private readonly Label icon, toggle;
        private bool focused;
        public TextBox TextBox { get; private set; }

        public InputBox(string glyph, TextBox textBox, bool passwordToggle = false)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Color.White;
            Height = 46;
            Cursor = Cursors.IBeam;

            TextBox = textBox;
            TextBox.BorderStyle = BorderStyle.None;
            TextBox.BackColor = Color.White;
            TextBox.ForeColor = UiHelper.TextColor;
            TextBox.Font = new Font("Segoe UI", 11F);
            TextBox.Enter += (s, e) => { focused = true; icon.ForeColor = UiHelper.Primary; Invalidate(); };
            TextBox.Leave += (s, e) => { focused = false; icon.ForeColor = UiHelper.Muted; Invalidate(); };

            icon = new Label { Text = glyph, Font = UiHelper.IconFont(12F), ForeColor = UiHelper.Muted, BackColor = Color.White, TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.IBeam };
            icon.Click += (s, e) => TextBox.Focus();
            Click += (s, e) => TextBox.Focus();
            Controls.Add(icon);
            Controls.Add(TextBox);

            if (passwordToggle)
            {
                toggle = new Label { Text = Glyph.Eye, Font = UiHelper.IconFont(12F), ForeColor = UiHelper.Muted, BackColor = Color.White, TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand };
                new ToolTip().SetToolTip(toggle, "Hiện / ẩn mật khẩu");
                toggle.Click += (s, e) =>
                {
                    TextBox.UseSystemPasswordChar = !TextBox.UseSystemPasswordChar;
                    toggle.ForeColor = TextBox.UseSystemPasswordChar ? UiHelper.Muted : UiHelper.Primary;
                    TextBox.Focus();
                };
                Controls.Add(toggle);
            }
            LayoutInner();
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutInner(); }

        private void LayoutInner()
        {
            if (icon == null) return;
            icon.SetBounds(2, 2, 40, Height - 4);
            int right = toggle != null ? 42 : 12;
            if (toggle != null) toggle.SetBounds(Width - 42, 2, 40, Height - 4);
            TextBox.SetBounds(44, (Height - TextBox.PreferredHeight) / 2 + 1, Math.Max(10, Width - 44 - right), TextBox.PreferredHeight);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(UiHelper.ParentBack(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = UiHelper.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 8))
            using (var b = new SolidBrush(Color.White))
            using (var p = new Pen(focused ? UiHelper.Primary : UiHelper.Line, focused ? 1.6F : 1F))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
        }
    }

    public class IconBadge : Control
    {
        public string Glyph { get; set; }
        public Color Color { get; set; }

        public IconBadge()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Size = new Size(46, 46);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(UiHelper.ParentBack(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int d = Math.Min(Width, Height) - 1;
            using (var b = new SolidBrush(UiHelper.Blend(Color, Color.White, 0.86))) g.FillEllipse(b, 0, 0, d, d);
            TextRenderer.DrawText(g, Glyph, UiHelper.IconFont(14F), new Rectangle(0, 0, d, d), Color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
