using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

internal sealed class BonusWindow : Form
{
    private static readonly CultureInfo Chinese = CultureInfo.GetCultureInfo("zh-CN");
    private readonly ActivityStore store;
    private readonly ListBox entries;
    private readonly ComboBox kind;
    private readonly TextBox amount, remark;
    private readonly NumericUpDown year;
    private readonly CheckBox custom;
    private readonly DateTimePicker start, end;
    private readonly Button remove;
    private readonly Label feedback;
    private BonusEntry editing;

    public event Action Changed;

    public BonusWindow(ActivityStore store)
    {
        this.store = store;
        SuspendLayout();
        Text = "年度奖金";
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Theme.Background;
        ForeColor = Theme.Ink;
        Font = Theme.LargeBody;
        ClientSize = new Size(724, 418);

        Theme.AddLabel(this, "年度奖金", new Rectangle(22, 13, 174, 39), Theme.Ink, Theme.Heading);
        Theme.AddButton(this, "新增", new Rectangle(196, 18, 60, 28), true)
            .Click += delegate { NewEntry(); };
        entries = new ListBox
        {
            Bounds = new Rectangle(24, 64, 232, 323), BorderStyle = BorderStyle.None,
            BackColor = Theme.Surface, ForeColor = Theme.Ink, DrawMode = DrawMode.OwnerDrawFixed,
            IntegralHeight = false, AccessibleName = "奖金和补贴列表"
        };
        entries.DrawItem += DrawEntry;
        entries.SelectedIndexChanged += delegate
        {
            var entry = entries.SelectedItem as BonusEntry;
            if (entry != null)
                ShowEntry(entry);
        };
        Controls.Add(entries);

        Theme.AddLabel(this, "类型", new Rectangle(282, 18, 130, 25), Theme.Muted, Theme.Small);
        Theme.AddLabel(this, "税前金额（元）", new Rectangle(430, 18, 260, 25), Theme.Muted, Theme.Small);
        kind = new ComboBox
        {
            Bounds = new Rectangle(284, 47, 130, 29), DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = "收入类型"
        };
        kind.Items.AddRange(new object[] { "奖金", "补贴" });
        Controls.Add(kind);
        amount = Field(new Rectangle(432, 47, 264, 28), "税前金额", false);

        Theme.AddLabel(this, "分摊年度", new Rectangle(282, 92, 130, 26), Theme.Muted, Theme.Small);
        year = new NumericUpDown
        {
            Bounds = new Rectangle(284, 122, 130, 28), Minimum = 1900, Maximum = 2100,
            BackColor = Theme.Surface, ForeColor = Theme.Ink, AccessibleName = "分摊年度"
        };
        Controls.Add(year);
        custom = new CheckBox
        {
            Bounds = new Rectangle(432, 119, 264, 32), Text = "指定分摊起止日期", ForeColor = Theme.Ink,
            FlatStyle = FlatStyle.Flat
        };
        Controls.Add(custom);
        start = DateField(new Rectangle(284, 164, 185, 29), "分摊开始日期");
        end = DateField(new Rectangle(510, 164, 186, 29), "分摊结束日期");
        Theme.AddLabel(this, "至", new Rectangle(476, 163, 34, 30), Theme.Muted, Theme.Small);
        custom.CheckedChanged += delegate { UpdatePeriodFields(); };
        year.ValueChanged += delegate
        {
            if (!custom.Checked)
            {
                start.Value = new DateTime((int)year.Value, 1, 1);
                end.Value = new DateTime((int)year.Value, 12, 31);
            }
        };

        Theme.AddLabel(this, "备注", new Rectangle(282, 207, 414, 25), Theme.Muted, Theme.Small);
        remark = Field(new Rectangle(284, 238, 412, 83), "备注", true);
        feedback = Theme.AddLabel(this, "", new Rectangle(282, 328, 414, 25), Theme.Muted, Theme.Small);
        remove = Theme.AddButton(this, "移除", new Rectangle(284, 359, 68, 29), false);
        remove.Click += delegate { RemoveEntry(); };
        Theme.AddButton(this, "保存", new Rectangle(609, 359, 87, 29), true)
            .Click += delegate { SaveEntry(); };

        Theme.ScaleToDisplay(this);
        Theme.StyleMonthPicker(kind);
        entries.ItemHeight = TextRenderer.MeasureText("奖金", Theme.LargeBody).Height * 2 + 18;
        ResumeLayout(true);
        Reload();
        NewEntry();
    }

    private TextBox Field(Rectangle bounds, string name, bool multiline)
    {
        var field = new TextBox
        {
            Bounds = bounds, Multiline = multiline, AcceptsReturn = multiline,
            MaxLength = multiline ? 240 : 16, BackColor = Theme.Surface, ForeColor = Theme.Ink,
            BorderStyle = BorderStyle.FixedSingle, AccessibleName = name
        };
        Controls.Add(field);
        return field;
    }

    private DateTimePicker DateField(Rectangle bounds, string name)
    {
        var picker = new DateTimePicker
        {
            Bounds = bounds, Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd",
            MinDate = new DateTime(1900, 1, 1), MaxDate = new DateTime(2100, 12, 31),
            AccessibleName = name
        };
        Controls.Add(picker);
        return picker;
    }

    private void DrawEntry(object sender, DrawItemEventArgs args)
    {
        if (args.Index < 0)
            return;
        var entry = (BonusEntry)entries.Items[args.Index];
        var bounds = args.Bounds;
        using (var fill = new SolidBrush((args.State & DrawItemState.Selected) != 0 ? Theme.Hover : Theme.Surface))
            args.Graphics.FillRectangle(fill, bounds);
        var title = new Rectangle(bounds.X + 12, bounds.Y + 4, bounds.Width - 22, bounds.Height / 2);
        var detail = new Rectangle(title.X, title.Bottom, title.Width, bounds.Height / 2 - 5);
        TextRenderer.DrawText(args.Graphics, entry.Kind + "  ¥ " + (entry.Cents / 100m).ToString("N2", Chinese),
            Theme.LargeBody, title, Theme.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        string subtitle = (entry.WholeYear ? entry.Start.Year + "年" : entry.Start.ToString("yyyy-MM-dd")) +
            (entry.Remark.Length == 0 ? "" : "  ·  " + entry.Remark.Replace('\r', ' ').Replace('\n', ' '));
        TextRenderer.DrawText(args.Graphics, subtitle, Theme.Small, detail, Theme.Muted,
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        args.DrawFocusRectangle();
    }

    private void Reload()
    {
        try
        {
            var rows = store.Bonuses();
            entries.Items.Clear();
            foreach (BonusEntry entry in rows)
                entries.Items.Add(entry);
        }
        catch (Exception error)
        {
            if (!(error is IOException || error is UnauthorizedAccessException))
                throw;
            feedback.Text = "暂时无法读取奖金和补贴。";
        }
    }

    private void NewEntry()
    {
        entries.ClearSelected();
        var current = DateTime.Today;
        ShowEntry(new BonusEntry(0, 0, "奖金", "", new DateTime(current.Year, 1, 1),
            new DateTime(current.Year, 12, 31), true));
        amount.Focus();
    }

    private void ShowEntry(BonusEntry entry)
    {
        editing = entry;
        kind.SelectedItem = entry.Kind;
        amount.Text = entry.Cents == 0 ? "" : (entry.Cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);
        remark.Text = entry.Remark;
        year.Value = entry.Start.Year;
        custom.Checked = !entry.WholeYear;
        start.Value = entry.Start;
        end.Value = entry.End;
        remove.Visible = entry.Id != 0;
        feedback.Text = "";
        UpdatePeriodFields();
    }

    private void UpdatePeriodFields()
    {
        year.Enabled = !custom.Checked;
        start.Enabled = end.Enabled = custom.Checked;
        if (!custom.Checked)
        {
            start.Value = new DateTime((int)year.Value, 1, 1);
            end.Value = new DateTime((int)year.Value, 12, 31);
        }
    }

    private void SaveEntry()
    {
        decimal value;
        if (!decimal.TryParse(amount.Text.Trim(), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out value) || value <= 0 || value > 999999999.99m ||
            decimal.Round(value, 2) != value)
        {
            feedback.Text = "请输入正金额，最多两位小数。";
            amount.Focus();
            return;
        }

        DateTime first = custom.Checked ? start.Value.Date : new DateTime((int)year.Value, 1, 1);
        DateTime last = custom.Checked ? end.Value.Date : new DateTime((int)year.Value, 12, 31);
        if (first > last || WorkCalendar.CountWorkdays(first, last) == 0)
        {
            feedback.Text = "请选择顺序正确且包含工作日的日期。";
            return;
        }

        try
        {
            store.SaveBonus(new BonusEntry(editing.Id, (long)(value * 100m), (string)kind.SelectedItem,
                remark.Text.Trim(), first, last, !custom.Checked));
            OnChanged();
            feedback.Text = "已保存";
        }
        catch (Exception error)
        {
            if (!(error is IOException || error is UnauthorizedAccessException))
                throw;
            feedback.Text = "保存失败，请重试。";
        }
    }

    private void RemoveEntry()
    {
        if (MessageBox.Show(this, "移除这笔" + editing.Kind + "？", Text,
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;
        try
        {
            store.RemoveBonus(editing.Id);
            OnChanged();
            feedback.Text = "已移除";
        }
        catch (Exception error)
        {
            if (!(error is IOException || error is UnauthorizedAccessException))
                throw;
            feedback.Text = "移除失败，请重试。";
        }
    }

    private void OnChanged()
    {
        Reload();
        NewEntry();
        if (Changed != null)
            Changed();
    }

    protected override void OnHandleCreated(EventArgs args)
    {
        base.OnHandleCreated(args);
        Theme.StyleTitleBar(this);
    }
}
