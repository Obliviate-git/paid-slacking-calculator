using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

internal sealed class Dashboard : Form
{
    public const string AppName = "带薪摸鱼计算器";
    private static readonly CultureInfo Chinese = CultureInfo.GetCultureInfo("zh-CN");
    private static readonly string[] Quotes =
    {
        // 同事私聊
        "你也收到那条消息了？我还在想怎么回。",
        "午饭吃什么？这个可以现在拍板。",
        "你先接水，叫到你我敲桌子。",
        "那份表你找到了吗？我翻到上周二了。",
        "你先别关会，我还没记下来到底谁做。",
        "你去买咖啡吗？帮我看看楼下排不排队。",
        "你那边能打开吗？我这儿一直在转圈。",
        "刚才那句你听清了吗？我只听见了我的名字。",
        "我刚把表存了。你要改的话，从这版开始。",
        "下楼带伞吗？窗户上已经有水点了。",
        "电梯到了，你还下不下楼？",
        "你先吃，我回完这一条就来。",
        // 假装系统弹窗
        "【进度保存成功】可以起身活动两分钟。",
        "【耐心余额不足】木鱼就在右边。",
        "【窗口太多】请找回你最初想打开的那一个。",
        "【音频检测】你在静音状态下讲得很完整。",
        "【版本冲突】「最终版」和「真最终版」正在争夺文件名。",
        "【会议即将结束】检测到有人还有两点。",
        "【网络恢复】刚才没发出去的叹气已自动撤回。",
        "【杯底可见】请前往茶水间补充水量。",
        "【保存失败】文件名已经用尽所有「最终」。",
        "【状态同步中】消息已读，回话还在路上。",
        "【今日任务完成】请把待办从脑子里也关掉。",
        "【键盘休眠】预计在听到「散会」后恢复。",
        // 盯着工资跳
        "电脑重启的这两分钟，工资照样往前走。",
        "数字跳了三次，我终于想起来那份表发在哪个群。",
        "等共享屏幕的这会儿，右上角倒计时又少了一点。",
        "表格还在加载，今日已赚先更新了。",
        "去接一趟水回来，工资已经换了个尾数。",
        "上午的会讲了四十分钟，计算器一秒都记着。",
        "刚回完一条「收到」，又赚了几秒工资。",
        "发薪还得等几天，今天的零头先攒着。",
        "等电梯的时候看了一眼，够不够买根葱先另说。",
        "两个进度条之间，我选择看那个会涨钱的。",
        "午休这段表针照走，工资歇会儿，我也歇会儿。",
        "今天赚的零头，比文件名的版本号还精确。",
        // 淡淡发疯
        "再来一个「简单同步」，我就带着木鱼参会。",
        "今天的耐心已经用到小数点后三位。",
        "有些话在输入框里走了一圈，回来变成了「好的」。",
        "我跟这个表格已经熟到看见它就想撤回。",
        "我只说了「可以」，怎么下一封邮件就抄送了十二个人？",
        "我跟打印机对视了三秒，它决定继续卡纸。",
        "如果这也叫「小改一下」，那我今天只上了个小班。",
        "这份附件应该给我发工资，我替它活得太久了。",
        "刚才那声木鱼，算我对这场会的全部发言。",
        "我把「好的」打了三遍，终于挑了一遍最礼貌的。",
        "那句「还有个事」说出来以后，整个会议室都坐了回去。",
        "这周最顺利的操作，是电脑问我是否真的要关机。",
        // 无厘头
        "今天的待办长了腿，跑到明天那一栏去了。",
        "会议一结束，桌上那支笔自己松了口气。",
        "鼠标失踪了，鼠标垫说它什么也没看见。",
        "窗外那朵云路过三次了，可能找不到会议室。",
        "回形针抱得太紧，文件以为自己不能走。",
        "打印机吐出一张白纸，说今天只讲重点。",
        "工位上的仙人掌举手了。它想问什么时候散会。",
        "我刚给椅子让了个位，它说它还要再坐一会儿。",
        "下班铃还没响，鞋已经走到电梯口了。",
        "午饭吃掉了午休，下午来追究是谁批准的。",
        "我把烦恼放进抽屉，订书机替我订好了。",
        "门禁说滴，我说好，今天就聊到这里。",
        // 陈奕迅歌曲短摘
        "十年之后，我们是朋友。 ——《十年》",
        "你当我是浮夸吧。 ——《浮夸》",
        "得不到的永远在骚动。 ——《红玫瑰》",
        "你会不会忽然的出现。 ——《好久不见》",
        "世上有多少个缤纷乐园 任你行 ——《任我行》",
        "流水很清楚惜花这个责任 真的身份不过送运 ——《落花流水》",
        // 名著短译
        "生命太短，哪有那么多时间记仇。 ——《简·爱》",
        "我不是鸟，也没有什么网能困住我。 ——《简·爱》",
        "越是孤身一人，我就越要敬重自己。 ——《简·爱》",
        "你在哪里照料玫瑰，那里就长不出蓟。 ——《秘密花园》",
        "美好的新念头慢慢挤走了旧的坏念头，他也渐渐恢复了生气。 ——《秘密花园》",
        "一想到明天是全新的一天，还没犯过任何错，就觉得真好。 ——《绿山墙的安妮》",
        "真高兴，我活在一个有十月的世界里。 ——《绿山墙的安妮》",
        "这个老世界啊，你真可爱，我很高兴活在这里。 ——《绿山墙的安妮》",
        "当我醒来，心里也有了晨光，那才是早晨。 ——《瓦尔登湖》",
        "我有三把椅子，一把独处，两把待友，三把会客。 ——《瓦尔登湖》",
        "我走进树林，因为我想认真地生活。 ——《瓦尔登湖》",
        "往事只在想起来觉得快乐时，才值得回想。 ——《傲慢与偏见》",
        "再没什么比在船上随意消磨一会儿更值得了。 ——《柳林风声》",
        "搬进我的城堡前，我想先做一件了不起的事。 ——《小妇人》"
    };

    private readonly Panel compact, expanded;
    private readonly Label compactAmount, compactStatus, compactTime;
    private readonly Panel compactTrack, compactFill;
    private readonly Label dateLabel, payday, workStatus, workdays, hourlyRate, tax, quote, bonusSummary;
    private readonly Label employeeHousing, employerHousing, employeeAnnuity, employerAnnuity;
    private readonly IncomeColumn today, month;
    private readonly ActivityStore activity;
    private readonly TextBox noteDraft;
    private readonly Label noteFeedback, tapCount;
    private readonly WoodenFishButton woodenFish;
    private NotesWindow notesWindow;
    private List<BonusEntry> bonuses;
    private BonusAllocation allocation;
    private string tapMonth;
    private readonly Timer refreshTimer;
    private readonly Random random = new Random();
    private long quoteHour = -1;

    public readonly SalarySettings Settings;
    public bool IsExpanded { get; private set; }
    public event Action SettingsRequested;

    public Dashboard(SalarySettings settings, ActivityStore activity)
    {
        SuspendLayout();
        Settings = settings;
        this.activity = activity;
        Text = AppName;
        AutoScaleMode = AutoScaleMode.None;
        Font = Theme.Body;
        BackColor = Theme.Background;
        ForeColor = Theme.Ink;
        StartPosition = FormStartPosition.Manual;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(744, 629);
        compact = AddPanel(this, new Rectangle(0, 0, 342, 157), Theme.Background);
        expanded = AddPanel(this, new Rectangle(Point.Empty, ClientSize), Theme.Background);
        expanded.Font = Theme.LargeBody;

        Theme.AddLabel(compact, "今日已赚", new Rectangle(18, 9, 160, 32), Theme.Ink, Theme.CompactHeading);
        Theme.AddButton(compact, "大窗", new Rectangle(210, 12, 53, 27), true)
            .Click += delegate { SetMode(true); };
        AddSettingsButton(compact, new Rectangle(270, 12, 54, 27));
        compactAmount = Theme.AddLabel(compact, "", new Rectangle(16, 43, 309, 64), Theme.Ink,
            Theme.CompactFigures);
        compactTrack = AddPanel(compact, new Rectangle(20, 115, 302, 2), Theme.Line);
        compactFill = AddPanel(compactTrack, Rectangle.Empty, Theme.Accent);
        compactStatus = Theme.AddLabel(compact, "", new Rectangle(18, 123, 118, 23), Theme.Accent, Theme.Small);
        compactTime = Theme.AddLabel(compact, "", new Rectangle(136, 123, 188, 23), Theme.Muted, Theme.Small);
        compactTime.TextAlign = ContentAlignment.MiddleRight;

        dateLabel = Theme.AddLabel(expanded, "", new Rectangle(26, 14, 234, 33), Theme.Muted);
        var paydayPrefix = Theme.AddLabel(expanded, "距发薪日", new Rectangle(395, 14, 108, 33), Theme.Ink);
        paydayPrefix.TextAlign = ContentAlignment.MiddleRight;
        payday = Theme.AddLabel(expanded, "", new Rectangle(505, 14, 25, 33), Theme.Accent,
            new Font("Segoe UI Semibold", Theme.LargeBody.Size));
        payday.TextAlign = ContentAlignment.MiddleCenter;
        var paydaySuffix = Theme.AddLabel(expanded, "天", new Rectangle(532, 14, 24, 33), Theme.Ink);
        payday.TextChanged += delegate
        {
            payday.Width = payday.PreferredWidth;
            payday.Left = paydaySuffix.Left - payday.Width;
            paydayPrefix.Left = payday.Left - paydayPrefix.Width;
        };
        Theme.AddButton(expanded, "小窗", new Rectangle(574, 15, 65, 29), true)
            .Click += delegate { SetMode(false); };
        AddSettingsButton(expanded, new Rectangle(648, 15, 69, 29));
        AddPanel(expanded, new Rectangle(28, 60, 688, 1), Theme.Line);

        today = new IncomeColumn(expanded, new Rectangle(25, 79, 325, 128), "今日已赚");
        month = new IncomeColumn(expanded, new Rectangle(395, 79, 325, 128), "本月已赚");
        AddPanel(expanded, new Rectangle(372, 84, 1, 117), Theme.Line);
        workStatus = Theme.AddLabel(expanded, "", new Rectangle(26, 217, 315, 28), Theme.Muted);
        var prefix = Theme.AddLabel(expanded, "本月", new Rectangle(342, 217, 45, 28), Theme.Muted);
        prefix.TextAlign = ContentAlignment.MiddleRight;
        workdays = Theme.AddLabel(expanded, "", new Rectangle(389, 217, 25, 28), Theme.Accent,
            new Font("Segoe UI Semibold", Theme.LargeBody.Size));
        workdays.TextAlign = ContentAlignment.MiddleCenter;
        Theme.AddLabel(expanded, "个工作日", new Rectangle(416, 217, 82, 28), Theme.Muted);
        hourlyRate = Theme.AddLabel(expanded, "", new Rectangle(519, 217, 199, 28), Theme.Muted);
        hourlyRate.TextAlign = ContentAlignment.MiddleRight;
        AddPanel(expanded, new Rectangle(28, 259, 688, 1), Theme.Line);

        Theme.AddLabel(expanded, "整月估算", new Rectangle(26, 268, 80, 29), Theme.Ink);
        bonusSummary = Theme.AddLabel(expanded, "", new Rectangle(354, 268, 364, 29), Theme.Muted, Theme.Small);
        bonusSummary.TextAlign = ContentAlignment.MiddleRight;
        employeeHousing = AddContribution(expanded, 26, "个人公积金");
        employerHousing = AddContribution(expanded, 166, "单位公积金");
        employeeAnnuity = AddContribution(expanded, 306, "个人年金");
        employerAnnuity = AddContribution(expanded, 446, "单位年金");
        tax = AddContribution(expanded, 586, "预扣个税");
        AddPanel(expanded, new Rectangle(28, 367, 688, 1), Theme.Line);

        Theme.AddLabel(expanded, "便签角", new Rectangle(26, 379, 86, 29), Theme.Accent, Theme.Small);
        quote = Theme.AddLabel(expanded, "", new Rectangle(112, 379, 604, 29),
            Color.FromArgb(186, 213, 191), Theme.Note);
        AddPanel(expanded, new Rectangle(28, 422, 688, 1), Theme.Line);

        Theme.AddLabel(expanded, "工作记录", new Rectangle(26, 432, 126, 34), Theme.Ink, Theme.Heading);
        Theme.AddLabel(expanded, "今天", new Rectangle(170, 436, 72, 27), Theme.Muted, Theme.Small);
        Theme.AddButton(expanded, "打开归档  ↗", new Rectangle(343, 434, 107, 29), true)
            .Click += delegate { OpenNotes(); };
        Panel composer = AddPanel(expanded, new Rectangle(28, 476, 422, 93), Theme.Surface);
        AddPanel(composer, new Rectangle(0, 0, 2, 93), Theme.Accent);
        noteDraft = new TextBox
        {
            Bounds = new Rectangle(18, 14, 387, 66), Multiline = true, AcceptsReturn = true,
            BackColor = Theme.Surface, ForeColor = Theme.Ink, BorderStyle = BorderStyle.None,
            MaxLength = 1000, AccessibleName = "今天完成的工作"
        };
        composer.Controls.Add(noteDraft);
        noteFeedback = Theme.AddLabel(expanded, "今天做完了什么？",
            new Rectangle(26, 578, 300, 27), Theme.Muted, Theme.Small);
        noteDraft.TextChanged += delegate
        {
            noteFeedback.Text = noteDraft.TextLength == 0 ? "今天做完了什么？" : "";
        };
        Theme.AddButton(expanded, "保存记录", new Rectangle(358, 577, 92, 29), true)
            .Click += delegate { SaveNote(); };

        AddPanel(expanded, new Rectangle(476, 443, 1, 159), Theme.Line);
        Theme.AddLabel(expanded, "敲木鱼", new Rectangle(501, 432, 215, 34), Theme.Ink, Theme.Heading);
        woodenFish = new WoodenFishButton { Bounds = new Rectangle(510, 464, 200, 110) };
        woodenFish.Click += delegate { TapFish(); };
        expanded.Controls.Add(woodenFish);
        tapCount = Theme.AddLabel(expanded, "", new Rectangle(501, 577, 215, 29), Theme.Muted, Theme.Small);
        tapCount.TextAlign = ContentAlignment.MiddleCenter;

        refreshTimer = new Timer { Interval = 1000 };
        refreshTimer.Tick += delegate { RefreshEarnings(); };
        VisibleChanged += delegate { UpdateTimer(); };
        Resize += delegate { UpdateTimer(); };
        Theme.ScaleToDisplay(this);
        SetMode(false);
        ResumeLayout(true);
    }

    public void SetMode(bool showExpanded)
    {
        IsExpanded = showExpanded;
        if (showExpanded)
            tapMonth = null;
        expanded.Visible = showExpanded;
        compact.Visible = !showExpanded;
        ClientSize = showExpanded ? expanded.Size : compact.Size;

        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        int margin = Math.Max(12, compact.Width / 32);
        Location = showExpanded
            ? new Point(area.Left + Math.Max(0, (area.Width - Width) / 2),
                area.Top + Math.Max(0, (area.Height - Height) / 2))
            : new Point(Math.Max(area.Left, area.Right - Width - margin),
                Math.Max(area.Top, area.Bottom - Height - margin));
        if (Visible)
            RefreshEarnings();
    }

    public void RefreshEarnings()
    {
        DateTime now = DateTime.Now;
        if (IsExpanded && (allocation == null || allocation.Date != now.Date))
            allocation = new BonusAllocation(now, bonuses ?? LoadBonuses());
        var earnings = new Earnings(now, Settings, IsExpanded ? allocation : null);
        string status = earnings.Pay == null ? "请设置月薪" : earnings.Status;
        string elapsed = TimeSpan.FromTicks(earnings.WorkedTicks).ToString(@"hh\:mm\:ss");
        if (!IsExpanded)
        {
            SetHeadline(compactAmount, earnings.TodayNet, Theme.CompactFigures);
            compactStatus.Text = status;
            compactTime.Text = "下班倒计时  " + (earnings.UntilClockOut.HasValue
                ? earnings.UntilClockOut.Value.ToString(@"hh\:mm\:ss") : "—");
            compactFill.Size = new Size((int)(compactTrack.Width * earnings.WorkedTicks /
                Earnings.WorkdayTicks), compactTrack.Height);
            return;
        }

        dateLabel.Text = now.ToString("yyyy年M月d日  dddd", Chinese);
        DateTime nextPayday = WorkCalendar.NextPayday(now);
        int daysToPayday = (nextPayday - now.Date).Days;
        payday.Text = daysToPayday.ToString(Chinese);
        today.SetAmounts(earnings.TodayGross, earnings.TodayNet);
        month.SetAmounts(earnings.MonthGross, earnings.MonthNet);
        workStatus.Text = (status == Earnings.AccruingStatus ? "今日已过" : status) + "   " + elapsed + " / 07:00:00";
        MonthlyPay pay = earnings.Pay;
        decimal? rate = pay == null ? (decimal?)null : pay.SalaryGross / earnings.Workdays / 7m;
        workdays.Text = earnings.Workdays.ToString(Chinese);
        hourlyRate.Text = "税前时薪 " + Money(rate);
        employeeHousing.Text = Money(pay == null ? null : (decimal?)pay.EmployeeHousing);
        employerHousing.Text = Money(pay == null ? null : (decimal?)pay.EmployerHousing);
        employeeAnnuity.Text = Money(pay == null ? null : (decimal?)pay.EmployeeAnnuity);
        employerAnnuity.Text = Money(pay == null ? null : (decimal?)pay.EmployerAnnuity);
        tax.Text = Money(pay == null ? null : (decimal?)pay.Withholding);
        bonusSummary.Text = earnings.MonthBonus > 0m ? "本月已摊奖金及补贴  " + Money(earnings.MonthBonus) : "";
        string monthKey = SalarySettings.MonthKey(now);
        if (monthKey != tapMonth)
        {
            tapMonth = monthKey;
            try
            {
                ShowTapCount(activity.TapCount(now));
            }
            catch (Exception error)
            {
                if (!(error is IOException || error is UnauthorizedAccessException))
                    throw;
                tapCount.Text = "暂时无法读取次数";
            }
        }
        long hour = now.Ticks / TimeSpan.TicksPerHour;
        if (quoteHour != hour)
        {
            string[] pool = FestivalNotes.ForDate(now) ?? Quotes;
            int previous = Array.IndexOf(pool, quote.Text);
            int next = random.Next(previous < 0 ? pool.Length : pool.Length - 1);
            if (previous >= 0 && next >= previous)
                next++;
            quoteHour = hour;
            quote.Text = pool[next];
        }
    }

    public void OpenNotes()
    {
        if (notesWindow == null || notesWindow.IsDisposed)
            notesWindow = new NotesWindow(activity);
        else
            notesWindow.RefreshMonth(DateTime.Today);
        notesWindow.Show();
        if (notesWindow.WindowState == FormWindowState.Minimized)
            notesWindow.WindowState = FormWindowState.Normal;
        notesWindow.Activate();
    }

    public void OpenBonuses(IWin32Window owner)
    {
        using (var bonusWindow = new BonusWindow(activity))
        {
            bonusWindow.StartPosition = FormStartPosition.CenterParent;
            bonusWindow.ShowInTaskbar = false;
            bonusWindow.Changed += delegate
            {
                bonuses = null;
                allocation = null;
                if (Visible && IsExpanded)
                    RefreshEarnings();
            };
            bonusWindow.ShowDialog(owner);
        }
    }

    private List<BonusEntry> LoadBonuses()
    {
        try
        {
            bonuses = activity.Bonuses();
        }
        catch (Exception error)
        {
            if (!(error is IOException || error is UnauthorizedAccessException))
                throw;
            return new List<BonusEntry>();
        }
        return bonuses;
    }

    private void SaveNote()
    {
        string text = noteDraft.Text.Trim();
        if (text.Length == 0)
        {
            noteFeedback.Text = "写点今天完成的工作。";
            noteDraft.Focus();
            return;
        }

        DateTime date = DateTime.Today;
        try
        {
            activity.AddNote(date, text);
        }
        catch (Exception error)
        {
            if (!(error is IOException || error is UnauthorizedAccessException))
                throw;
            noteFeedback.Text = "保存失败，请重试。";
            return;
        }
        noteDraft.Clear();
        noteFeedback.Text = "已保存";
        if (notesWindow != null && !notesWindow.IsDisposed)
            notesWindow.RefreshMonth(date);
    }

    private void TapFish()
    {
        DateTime now = DateTime.Now;
        try
        {
            ShowTapCount(activity.Tap(now));
            tapMonth = SalarySettings.MonthKey(now);
            woodenFish.Pulse();
        }
        catch (Exception error)
        {
            if (!(error is IOException || error is UnauthorizedAccessException))
                throw;
            tapCount.Text = "这次没存上，点一下重试。";
        }
    }

    private void ShowTapCount(long count)
    {
        tapCount.Text = "本月敲了 " + count.ToString("N0", Chinese) + " 次";
    }

    protected override void OnHandleCreated(EventArgs args)
    {
        base.OnHandleCreated(args);
        Theme.StyleTitleBar(this);
    }

    private void AddSettingsButton(Control parent, Rectangle bounds)
    {
        Button settings = Theme.AddButton(parent, "设置", bounds, false);
        settings.AccessibleName = "收入设置";
        settings.Click += delegate
        {
            if (SettingsRequested != null)
                SettingsRequested();
        };
    }

    private static Label AddContribution(Control parent, int left, string title)
    {
        Theme.AddLabel(parent, title, new Rectangle(left, 301, 132, 22), Theme.Muted, Theme.Small);
        return Theme.AddLabel(parent, "", new Rectangle(left, 324, 132, 29), Theme.Ink, Theme.Figures);
    }

    private void UpdateTimer()
    {
        refreshTimer.Enabled = Visible && WindowState != FormWindowState.Minimized;
        if (refreshTimer.Enabled)
            RefreshEarnings();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            refreshTimer.Dispose();
            if (notesWindow != null)
                notesWindow.Dispose();
            activity.Dispose();
        }
        base.Dispose(disposing);
    }

    private static Panel AddPanel(Control parent, Rectangle bounds, Color background)
    {
        var panel = new Panel { Bounds = bounds, BackColor = background };
        parent.Controls.Add(panel);
        return panel;
    }

    private static string Money(decimal? amount)
    {
        return amount.HasValue ? "¥ " + amount.Value.ToString("N3", Chinese) : "—";
    }

    private static void SetHeadline(Label label, decimal? amount, Font preferred)
    {
        string text = Money(amount);
        label.Font = text.Length > 14 ? Theme.LongFigures : preferred;
        label.Text = text;
    }

    private sealed class IncomeColumn
    {
        private readonly Label gross, net;

        public IncomeColumn(Control parent, Rectangle bounds, string title)
        {
            var panel = AddPanel(parent, bounds, Theme.Background);
            Theme.AddLabel(panel, title, new Rectangle(0, 0, 126, 33), Theme.Ink, Theme.Heading);
            net = Theme.AddLabel(panel, "", new Rectangle(0, 34, 324, 63), Theme.Ink, Theme.LargeFigures);
            Theme.AddLabel(panel, "税前", new Rectangle(2, 98, 43, 25), Theme.Muted, Theme.Small);
            gross = Theme.AddLabel(panel, "", new Rectangle(45, 98, 270, 25), Theme.Muted, Theme.Figures);
        }

        public void SetAmounts(decimal? grossAmount, decimal? netAmount)
        {
            gross.Text = Money(grossAmount);
            SetHeadline(net, netAmount, Theme.LargeFigures);
        }
    }
}
