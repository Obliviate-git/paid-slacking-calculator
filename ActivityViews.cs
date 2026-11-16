using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

internal sealed class NotesWindow : Form
{
    private static readonly CultureInfo Chinese = CultureInfo.GetCultureInfo("zh-CN");
    private readonly ActivityStore store;
    private readonly ComboBox yearPicker, monthPicker;
    private readonly FlowLayoutPanel entries;
    private readonly Label monthTitle, count;
    private List<WorkNote> notes = new List<WorkNote>();

    public NotesWindow(ActivityStore store)
    {
        SuspendLayout();
        this.store = store;
        Text = "工作记录";
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.Ink;
        Font = Theme.LargeBody;
        ClientSize = new Size(704, 520);
        MinimumSize = new Size(660, 420);

        var sidebar = new Panel
        {
            Bounds = new Rectangle(0, 0, 173, 520), BackColor = Theme.Surface,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
        };
        Controls.Add(sidebar);
        Theme.AddLabel(sidebar, "工作记录", new Rectangle(21, 23, 135, 34), Theme.Ink, Theme.Heading);
        yearPicker = AddDatePicker(sidebar, "年", 75);
        monthPicker = AddDatePicker(sidebar, "月", 151);
        DateTime current = DateTime.Today;
        int earliestYear = current.Year - 1;
        try
        {
            DateTime? oldest = store.FirstNoteDate();
            if (oldest.HasValue)
                earliestYear = Math.Min(earliestYear, oldest.Value.Year);
        }
        catch (Exception error)
        {
            if (!(error is IOException || error is UnauthorizedAccessException))
                throw;
        }
        for (int year = current.Year; year >= earliestYear; year--)
            yearPicker.Items.Add(year);
        for (int month = 1; month <= 12; month++)
            monthPicker.Items.Add(month);
        yearPicker.SelectedItem = current.Year;
        monthPicker.SelectedItem = current.Month;
        monthTitle = Theme.AddLabel(this, "", new Rectangle(205, 28, 305, 41), Theme.Ink, Theme.Heading);
        count = Theme.AddLabel(this, "", new Rectangle(530, 32, 146, 32), Theme.Muted, Theme.Small);
        count.TextAlign = ContentAlignment.MiddleRight;
        count.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        Controls.Add(new Panel
        {
            Bounds = new Rectangle(207, 81, 467, 1), BackColor = Theme.Line,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        });
        entries = new FlowLayoutPanel
        {
            Bounds = new Rectangle(206, 98, 474, 400),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true,
            AccessibleName = "本月工作记录"
        };
        Controls.Add(entries);
        yearPicker.SelectedIndexChanged += delegate { Reload(); };
        monthPicker.SelectedIndexChanged += delegate { Reload(); };
        Theme.ScaleToDisplay(this);
        Theme.StyleMonthPicker(yearPicker);
        Theme.StyleMonthPicker(monthPicker);
        ResumeLayout(true);
        entries.SizeChanged += delegate { RenderEntries(); };
        Reload();
    }

    private static ComboBox AddDatePicker(Control parent, string unit, int top)
    {
        Theme.AddLabel(parent, unit + "份", new Rectangle(21, top, 130, 25), Theme.Muted, Theme.Small);
        var picker = new ComboBox
        {
            Bounds = new Rectangle(23, top + 31, 126, 29),
            DropDownStyle = ComboBoxStyle.DropDownList,
            FormattingEnabled = true,
            AccessibleName = "选择记录" + unit + "份"
        };
        picker.Format += delegate(object sender, ListControlConvertEventArgs args)
        {
            args.Value = args.ListItem.ToString() + unit;
        };
        parent.Controls.Add(picker);
        return picker;
    }

    public void RefreshMonth(DateTime date)
    {
        int newestYear = (int)yearPicker.Items[0];
        for (int year = newestYear + 1; year <= date.Year; year++)
            yearPicker.Items.Insert(0, year);
        if (Equals(yearPicker.SelectedItem, date.Year) && Equals(monthPicker.SelectedItem, date.Month))
            Reload();
    }

    private void Reload()
    {
        if (yearPicker.SelectedItem == null || monthPicker.SelectedItem == null)
            return;
        var selected = new DateTime((int)yearPicker.SelectedItem, (int)monthPicker.SelectedItem, 1);
        monthTitle.Text = selected.ToString("yyyy年M月", Chinese);
        try
        {
            notes = store.NotesForMonth(selected);
            count.Text = notes.Count + "条记录";
        }
        catch (Exception error)
        {
            if (!(error is IOException || error is UnauthorizedAccessException))
                throw;
            notes.Clear();
            count.Text = "暂时无法读取记录";
        }
        RenderEntries();
    }

    private void RenderEntries()
    {
        entries.SuspendLayout();
        while (entries.Controls.Count > 0)
            entries.Controls[0].Dispose();
        int padding = Math.Max(12, TextRenderer.MeasureText("字", Theme.Small).Height / 2);
        int width = Math.Max(200, entries.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4);
        DateTime? date = null;
        foreach (WorkNote note in notes)
        {
            if (date != note.Date)
            {
                var day = new Panel
                {
                    Size = new Size(width, padding * 3),
                    Margin = new Padding(0, date.HasValue ? padding : 0, 0, padding / 3)
                };
                entries.Controls.Add(day);
                string dateText = note.Date.ToString("M月d日", Chinese);
                int dateWidth = TextRenderer.MeasureText(dateText, Theme.Note).Width + padding;
                Theme.AddLabel(day, dateText, new Rectangle(0, 0, dateWidth, day.Height), Theme.Accent, Theme.Note);
                Theme.AddLabel(day, note.Date.ToString("dddd", Chinese),
                    new Rectangle(dateWidth, 0, padding * 7, day.Height), Theme.Muted, Theme.Small);
                date = note.Date;
            }
            var card = new Panel
            {
                Size = new Size(width, padding * 4),
                BackColor = Theme.Surface, Margin = new Padding(0, 0, 0, padding / 2)
            };
            entries.Controls.Add(card);
            var body = new RichTextBox
            {
                Bounds = new Rectangle(padding, padding, width - padding * 2, padding * 2),
                ReadOnly = true, DetectUrls = false, BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.None, BackColor = Theme.Surface, ForeColor = Theme.Ink,
                Font = Theme.LargeBody, AccessibleName = "工作记录"
            };
            body.ContentsResized += delegate(object sender, ContentsResizedEventArgs args)
            {
                // Rich Edit measures the same line breaks and wrapping that it draws.
                body.Height = Math.Max(body.Font.Height, args.NewRectangle.Bottom) + 2;
                card.Height = body.Bottom + padding;
            };
            body.MouseWheel += ScrollArchive;
            card.Controls.Add(body);
            body.Text = note.Text;
        }
        if (notes.Count == 0 && count.Text == "0条记录")
            Theme.AddLabel(entries, "这个月还没有工作记录", new Rectangle(0, 0, width, padding * 5),
                Theme.Muted, Theme.LargeBody);
        entries.ResumeLayout(true);
    }

    private void ScrollArchive(object sender, MouseEventArgs args)
    {
        var wheel = args as HandledMouseEventArgs;
        if (wheel != null)
            wheel.Handled = true;
        int lines = SystemInformation.MouseWheelScrollLines;
        int step = lines < 0 ? entries.ClientSize.Height : lines * Font.Height;
        int position = -entries.AutoScrollPosition.Y - args.Delta * step / 120;
        entries.AutoScrollPosition = new Point(0, Math.Max(0, position));
    }

    protected override void OnHandleCreated(EventArgs args)
    {
        base.OnHandleCreated(args);
        Theme.StyleTitleBar(this);
    }
}

internal sealed class WoodenFishButton : Button
{
    private const int Duration = 620;
    private static readonly Font HitFont = new Font("方正黑体_GBK", 14f, FontStyle.Regular,
        GraphicsUnit.Pixel);
    private readonly Stopwatch motion = new Stopwatch();
    private readonly Timer frames = new Timer { Interval = 16 };

    public WoodenFishButton()
    {
        AccessibleName = "敲木鱼";
        BackColor = Theme.Background;
        FlatStyle = FlatStyle.Flat;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        frames.Tick += delegate
        {
            if (motion.ElapsedMilliseconds >= Duration)
            {
                frames.Stop();
                motion.Reset();
            }
            Invalidate();
        };
    }

    public void Pulse()
    {
        motion.Restart();
        frames.Start();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs args)
    {
        Graphics graphics = args.Graphics;
        graphics.Clear(Theme.Background);
        var original = graphics.Save();
        graphics.ScaleTransform(ClientSize.Width / 200f, ClientSize.Height / 112f);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float elapsed = (float)motion.ElapsedMilliseconds;
        float strike = Math.Max(0f, 1f - Math.Abs(elapsed - 90f) / 90f);
        using (var shadow = new SolidBrush(Color.FromArgb(105, 8, 8, 10)))
            graphics.FillEllipse(shadow, 34, 92, 109, 10);

        var body = graphics.Save();
        graphics.TranslateTransform(0, 7 * strike);
        graphics.ScaleTransform(1f, 1f - 0.075f * strike);
        DrawWood(graphics);
        graphics.Restore(body);

        var mallet = graphics.Save();
        graphics.TranslateTransform(157, 25);
        graphics.RotateTransform(-33f * strike);
        using (var handle = new Pen(Color.FromArgb(166, 107, 63), 4.5f))
        using (var head = new SolidBrush(Color.FromArgb(220, 166, 112)))
        {
            handle.StartCap = handle.EndCap = LineCap.Round;
            graphics.DrawLine(handle, -50, -7, 15, 12);
            graphics.FillEllipse(head, -59, -17, 17, 17);
        }
        graphics.Restore(mallet);

        if (motion.IsRunning)
        {
            float progress = Math.Min(1f, elapsed / Duration);
            using (var brush = new SolidBrush(Color.FromArgb((int)(255 * (1f - progress)), Theme.Accent)))
                graphics.DrawString("耐心+1", HitFont, brush, 145, 68f - 37f * progress);
        }
        graphics.Restore(original);

        if (Focused && ShowFocusCues)
        {
            Rectangle focus = ClientRectangle;
            focus.Inflate(-3, -3);
            ControlPaint.DrawFocusRectangle(graphics, focus, Theme.Muted, Theme.Background);
        }
    }

    private static void DrawWood(Graphics graphics)
    {
        using (var shape = new GraphicsPath())
        using (var grain = new Pen(Color.FromArgb(115, 240, 181, 121), 1.4f))
        using (var rim = new Pen(Color.FromArgb(202, 136, 80), 1.6f))
        using (var recess = new SolidBrush(Color.FromArgb(61, 35, 26)))
        {
            shape.AddBezier(36, 74, 33, 59, 45, 49, 57, 44);
            shape.AddBezier(57, 44, 58, 27, 75, 24, 88, 27);
            shape.AddBezier(88, 27, 103, 24, 117, 30, 118, 44);
            shape.AddBezier(118, 44, 131, 48, 142, 59, 139, 74);
            shape.AddBezier(139, 74, 136, 92, 114, 98, 88, 98);
            shape.AddBezier(88, 98, 61, 98, 40, 92, 36, 74);
            shape.CloseFigure();

            using (var wood = new LinearGradientBrush(new Point(0, 29), new Point(0, 99),
                Color.FromArgb(192, 125, 72), Color.FromArgb(112, 62, 39)))
                graphics.FillPath(wood, shape);
            graphics.DrawPath(rim, shape);

            using (var opening = new GraphicsPath())
            {
                opening.AddBezier(69, 43, 76, 32, 99, 32, 107, 43);
                opening.AddBezier(107, 43, 99, 49, 77, 49, 69, 43);
                opening.CloseFigure();
                graphics.FillPath(recess, opening);
                graphics.DrawPath(grain, opening);
            }
            using (var slot = new GraphicsPath())
            {
                slot.AddBezier(49, 66, 65, 51, 108, 50, 126, 65);
                slot.AddBezier(126, 65, 107, 57, 69, 57, 49, 66);
                slot.CloseFigure();
                graphics.FillPath(recess, slot);
            }
            graphics.DrawBezier(grain, 49, 69, 64, 62, 106, 62, 127, 69);
            graphics.DrawBezier(grain, 44, 79, 64, 91, 111, 93, 131, 78);
            graphics.DrawBezier(grain, 52, 86, 68, 95, 107, 96, 122, 87);
            graphics.DrawBezier(grain, 52, 54, 57, 51, 64, 51, 67, 54);
            graphics.DrawBezier(grain, 56, 58, 61, 55, 68, 55, 72, 57);
            graphics.DrawBezier(grain, 105, 55, 110, 52, 116, 52, 122, 56);
            graphics.DrawBezier(grain, 109, 59, 115, 57, 121, 57, 126, 60);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            frames.Dispose();
        base.Dispose(disposing);
    }
}
