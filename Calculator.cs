using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class Program
{
    [DllImport("user32.dll")]
    private static extern bool SetProcessDPIAware();

    [STAThread]
    private static void Main()
    {
        bool firstInstance;
        using (var activation = new EventWaitHandle(false, EventResetMode.AutoReset,
            @"Local\PaidSlackingCalculator.Open", out firstInstance))
        {
            if (!firstInstance)
            {
                activation.Set();
                return;
            }

            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var app = new TrayApp(activation))
                Application.Run(app);
        }
    }
}

internal sealed class TrayApp : ApplicationContext
{
    private readonly Dashboard dashboard;
    private readonly NotifyIcon trayIcon;
    private readonly Icon icon;
    private readonly ContextMenuStrip menu;
    private readonly RegisteredWaitHandle activationWait;
    private SalaryDialog settingsDialog;
    private bool exiting;

    public TrayApp(EventWaitHandle activation)
    {
        SalarySettings settings;
        try
        {
            settings = SalarySettings.Load();
        }
        catch (Exception error)
        {
            if (!(error is IOException || error is UnauthorizedAccessException ||
                error is InvalidDataException || error is System.Xml.XmlException ||
                error is ArgumentException || error is FormatException || error is OverflowException))
                throw;
            MessageBox.Show("无法读取本地收入设置，请重新填写并保存。", Dashboard.AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            settings = new SalarySettings();
        }

        icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        dashboard = new Dashboard(settings, ActivityStore.ForCurrentUser());
        dashboard.Icon = icon;
        dashboard.SettingsRequested += OpenSettings;
        dashboard.FormClosing += delegate(object sender, FormClosingEventArgs args)
        {
            if (args.CloseReason == CloseReason.UserClosing && !exiting)
            {
                args.Cancel = true;
                dashboard.Hide();
            }
        };

        menu = new ContextMenuStrip
        {
            ForeColor = Theme.Ink, BackColor = Theme.Surface, ShowImageMargin = false,
            Renderer = new ToolStripProfessionalRenderer(new TrayColors())
        };
        menu.Items.Add("打开小窗", null, delegate { ShowDashboard(false); });
        menu.Items.Add("打开大窗", null, delegate { ShowDashboard(true); });
        menu.Items.Add("工作记录", null, delegate { dashboard.OpenNotes(); });
        menu.Items.Add("收入设置", null, delegate { OpenSettings(); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, delegate { ExitThread(); });
        trayIcon = new NotifyIcon
        {
            Icon = icon, Text = Dashboard.AppName, ContextMenuStrip = menu, Visible = true
        };
        trayIcon.MouseClick += delegate(object sender, MouseEventArgs args)
        {
            if (args.Button == MouseButtons.Left)
                ShowDashboard(false);
        };

        ShowDashboard(false);
        activationWait = ThreadPool.RegisterWaitForSingleObject(activation, delegate
        {
            try
            {
                dashboard.BeginInvoke((Action)delegate { ShowDashboard(false); });
            }
            catch (InvalidOperationException)
            {
                // 窗口已退出。
            }
        }, null, Timeout.Infinite, false);
    }

    private void ShowDashboard(bool showExpanded)
    {
        if (exiting)
            return;
        if (settingsDialog != null)
        {
            settingsDialog.Activate();
            return;
        }
        if (dashboard.WindowState == FormWindowState.Minimized)
            dashboard.WindowState = FormWindowState.Normal;
        dashboard.SetMode(showExpanded);
        dashboard.Show();
        dashboard.Activate();
    }

    private void OpenSettings()
    {
        if (settingsDialog != null)
        {
            settingsDialog.Activate();
            return;
        }
        if (!dashboard.Visible || dashboard.WindowState == FormWindowState.Minimized)
            ShowDashboard(dashboard.Visible && dashboard.IsExpanded);
        using (settingsDialog = new SalaryDialog(dashboard.Settings, DateTime.Now, dashboard.OpenBonuses))
        {
            try
            {
                if (settingsDialog.ShowDialog(dashboard) == DialogResult.OK)
                    dashboard.RefreshEarnings();
            }
            finally
            {
                settingsDialog = null;
            }
        }
    }

    protected override void ExitThreadCore()
    {
        exiting = true;
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            activationWait.Unregister(null);
            trayIcon.Visible = false;
            trayIcon.Dispose();
            menu.Dispose();
            dashboard.Dispose();
            icon.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed class TrayColors : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return Theme.Line; } }
        public override Color ToolStripDropDownBackground { get { return Theme.Surface; } }
        public override Color MenuItemSelected { get { return Theme.Hover; } }
        public override Color MenuItemBorder { get { return Theme.Hover; } }
        public override Color SeparatorDark { get { return Theme.Line; } }
        public override Color SeparatorLight { get { return Theme.Line; } }
    }
}

internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(23, 24, 28);
    public static readonly Color Surface = Color.FromArgb(32, 33, 38);
    public static readonly Color Hover = Color.FromArgb(44, 45, 51);
    public static readonly Color Line = Color.FromArgb(52, 53, 60);
    public static readonly Color Ink = Color.FromArgb(246, 242, 235);
    public static readonly Color Muted = Color.FromArgb(170, 170, 181);
    public static readonly Color Accent = Color.FromArgb(232, 188, 137);

    public static readonly Font Body = new Font("Noto Sans SC", 10F);
    public static readonly Font Small = new Font("Noto Sans SC", 9F);
    public static readonly Font CompactHeading = new Font("Noto Serif SC Medium", 15F);
    public static readonly Font Heading = new Font("方正黑体_GBK", 15F);
    public static readonly Font Note = new Font("方正黑体_GBK", 11F);
    public static readonly Font LargeBody = new Font("方正黑体_GBK", 10F);
    public static readonly Font Figures = new Font("Segoe UI Variable Display", 12F);
    public static readonly Font LargeFigures = new Font("Segoe UI Semibold", 31F);
    public static readonly Font CompactFigures = new Font("Segoe UI Semibold", 36F);
    public static readonly Font LongFigures = new Font("Segoe UI Semibold", 23F);

    private const int DwmDarkMode = 20;
    private const int DwmBorderColor = 34;
    private const int DwmCaptionColor = 35;
    private const int DwmTextColor = 36;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    public static void StyleTitleBar(Form form)
    {
        int dark = 1;
        int border = ColorTranslator.ToWin32(Line);
        int caption = ColorTranslator.ToWin32(Background);
        int text = ColorTranslator.ToWin32(Muted);
        DwmSetWindowAttribute(form.Handle, DwmDarkMode, ref dark, sizeof(int));
        DwmSetWindowAttribute(form.Handle, DwmBorderColor, ref border, sizeof(int));
        DwmSetWindowAttribute(form.Handle, DwmCaptionColor, ref caption, sizeof(int));
        DwmSetWindowAttribute(form.Handle, DwmTextColor, ref text, sizeof(int));
    }

    public static void ScaleToDisplay(Form form)
    {
        using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
            form.Scale(new SizeF(graphics.DpiX / 96f, graphics.DpiY / 96f));
    }

    public static Label AddLabel(Control parent, string text, Rectangle bounds, Color color,
        Font font = null)
    {
        var label = new Label
        {
            Text = text, Bounds = bounds, ForeColor = color,
            TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false
        };
        if (font != null)
            label.Font = font;
        parent.Controls.Add(label);
        return label;
    }

    public static Button AddButton(Control parent, string text, Rectangle bounds, bool primary)
    {
        var button = new Button
        {
            Text = text, Bounds = bounds, FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Surface : Background, ForeColor = Ink,
            Font = Small, UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = primary ? 1 : 0;
        button.FlatAppearance.BorderColor = Line;
        button.FlatAppearance.MouseOverBackColor = Hover;
        button.FlatAppearance.MouseDownBackColor = Line;
        parent.Controls.Add(button);
        return button;
    }

    public static void StyleMonthPicker(ComboBox picker)
    {
        picker.FlatStyle = FlatStyle.Flat;
        picker.DrawMode = DrawMode.OwnerDrawFixed;
        picker.BackColor = Surface;
        picker.ForeColor = Ink;
        picker.ItemHeight = TextRenderer.MeasureText("2026-11", Body).Height + 6;
        picker.DrawItem += delegate(object sender, DrawItemEventArgs args)
        {
            bool highlighted = (args.State & (DrawItemState.Selected | DrawItemState.ComboBoxEdit))
                == DrawItemState.Selected;
            using (var background = new SolidBrush(highlighted ? Hover : Surface))
                args.Graphics.FillRectangle(background, args.Bounds);
            if (args.Index >= 0)
                TextRenderer.DrawText(args.Graphics, picker.GetItemText(picker.Items[args.Index]), Body,
                    args.Bounds, Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            args.DrawFocusRectangle();
        };
    }
}

internal sealed class SalaryDialog : Form
{
    private readonly TextBox defaultSalary, overrideSalary, annualSalary;
    private readonly ComboBox monthPicker;
    private readonly Label feedback;
    private readonly SalarySettings settings;
    private readonly Dictionary<string, string> drafts = new Dictionary<string, string>();
    private string month;
    private readonly int wageYear;

    public SalaryDialog(SalarySettings settings, DateTime date, Action<IWin32Window> openBonuses)
    {
        SuspendLayout();
        this.settings = settings;
        wageYear = date.Year - 1;
        Text = "收入设置";
        AutoScaleMode = AutoScaleMode.None;
        Font = Theme.Body;
        BackColor = Theme.Background;
        ForeColor = Theme.Ink;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(446, 331);

        Theme.AddLabel(this, "默认税前月薪（元）", new Rectangle(24, 15, 398, 26), Theme.Ink);
        defaultSalary = AddAmount(FormatAmount(settings.DefaultSalary), new Rectangle(24, 44, 398, 28),
            "默认税前月薪");
        Theme.AddLabel(this, "指定月份的税前月薪（可选）", new Rectangle(24, 82, 398, 26), Theme.Ink);
        monthPicker = new ComboBox
        {
            Bounds = new Rectangle(24, 112, 122, 28), DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = "选择月份"
        };
        Controls.Add(monthPicker);
        PayrollHistory history = settings.HistoryFor(date.Year);
        int firstMonth = history == null ? 1 : Math.Min(history.StartMonth, date.Month);
        for (int index = firstMonth; index <= date.Month; index++)
            monthPicker.Items.Add(SalarySettings.MonthKey(new DateTime(date.Year, index, 1)));
        monthPicker.SelectedIndex = monthPicker.Items.Count - 1;
        month = (string)monthPicker.SelectedItem;
        overrideSalary = AddAmount(FormatAmount(settings.MonthlyOverride(month)),
            new Rectangle(158, 112, 264, 28), "指定月份的税前月薪");
        monthPicker.SelectedIndexChanged += ChangeMonth;
        Theme.AddLabel(this, wageYear + "年税前总薪资（可选）",
            new Rectangle(24, 154, 398, 26), Theme.Ink);
        annualSalary = AddAmount(FormatAmount(settings.AnnualSalary(wageYear)),
            new Rectangle(24, 183, 398, 28), "上年税前总薪资");
        feedback = Theme.AddLabel(this, "北京五险一金按上年总薪资÷12核定，留空使用默认月薪。",
            new Rectangle(24, 220, 398, 27), Theme.Muted, Theme.Small);
        if (history != null)
            Theme.AddLabel(this, history.StartMonth + "月入职  ·  此前劳务 " +
                history.PriorLaborIncome.ToString("N0", CultureInfo.GetCultureInfo("zh-CN")) + "元  ·  已申报税额 " +
                history.PriorWithheld.ToString("N0", CultureInfo.GetCultureInfo("zh-CN")) + "元",
                new Rectangle(24, 248, 398, 25), Theme.Muted, Theme.Small);
        Theme.AddButton(this, "年度奖金", new Rectangle(24, 278, 99, 32), true)
            .Click += delegate { openBonuses(this); };
        Button cancel = Theme.AddButton(this, "取消", new Rectangle(230, 278, 88, 32), false);
        cancel.DialogResult = DialogResult.Cancel;
        Button save = Theme.AddButton(this, "保存", new Rectangle(332, 278, 90, 32), true);
        save.Click += Save;
        AcceptButton = save;
        CancelButton = cancel;
        ActiveControl = defaultSalary;
        Theme.ScaleToDisplay(this);
        Theme.StyleMonthPicker(monthPicker);
        ResumeLayout(true);
    }

    protected override void OnHandleCreated(EventArgs args)
    {
        base.OnHandleCreated(args);
        Theme.StyleTitleBar(this);
    }

    private TextBox AddAmount(string amount, Rectangle bounds, string accessibleName)
    {
        var field = new TextBox
        {
            Bounds = bounds, Text = amount,
            BorderStyle = BorderStyle.FixedSingle, ImeMode = ImeMode.Disable,
            BackColor = Theme.Surface, ForeColor = Theme.Ink, AccessibleName = accessibleName
        };
        Controls.Add(field);
        return field;
    }

    private void ChangeMonth(object sender, EventArgs args)
    {
        drafts[month] = overrideSalary.Text;
        month = (string)monthPicker.SelectedItem;
        string draft;
        overrideSalary.Text = drafts.TryGetValue(month, out draft)
            ? draft : FormatAmount(settings.MonthlyOverride(month));
    }

    private static string FormatAmount(decimal? amount)
    {
        return amount.HasValue ? amount.Value.ToString("0.##", CultureInfo.InvariantCulture) : "";
    }

    private void Save(object sender, EventArgs args)
    {
        decimal? defaultValue;
        if (!ReadAmount(defaultSalary.Text, out defaultValue))
        {
            ShowAmountError(defaultSalary);
            return;
        }
        decimal? annualValue;
        if (!ReadAmount(annualSalary.Text, out annualValue))
        {
            ShowAmountError(annualSalary);
            return;
        }
        drafts[month] = overrideSalary.Text;
        var overrides = new Dictionary<string, decimal?>();
        foreach (var entry in drafts)
        {
            decimal? amount;
            if (!ReadAmount(entry.Value, out amount))
            {
                monthPicker.SelectedItem = entry.Key;
                ShowAmountError(overrideSalary);
                return;
            }
            overrides.Add(entry.Key, amount);
        }

        try
        {
            settings.Save(defaultValue, overrides, wageYear, annualValue);
            DialogResult = DialogResult.OK;
        }
        catch (Exception error)
        {
            if (!(error is IOException || error is UnauthorizedAccessException))
                throw;
            feedback.Text = "无法写入本地收入设置。";
            feedback.ForeColor = Color.Salmon;
        }
    }

    private void ShowAmountError(TextBox field)
    {
        feedback.Text = "请输入0到999999999.99之间的金额，最多两位小数。";
        feedback.ForeColor = Color.Salmon;
        field.Focus();
        field.SelectAll();
    }

    private static bool ReadAmount(string input, out decimal? amount)
    {
        amount = null;
        input = input.Trim();
        if (input.Length == 0)
            return true;

        decimal value;
        if (decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
            && value <= 999999999.99m && decimal.Round(value, 2) == value)
        {
            amount = value;
            return true;
        }
        return false;
    }
}
