using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

internal static class FestivalNotes
{
    private static readonly ChineseLunisolarCalendar Lunar = new ChineseLunisolarCalendar();

    // 香港天文台公历与农历日期对照表，按年记录2000至2100年清明的四月日期。
    // https://www.hko.gov.hk/en/gts/time/conversion.htm
    private const int QingmingFirstYear = 2000;
    private const string QingmingDays =
        "45554555445544554455" +
        "44554455445544554455" +
        "44454445444544454445" +
        "44454445444544444444" +
        "44444444444444444444" +
        "5";

    private static readonly Dictionary<int, string[]> SolarNotes = new Dictionary<int, string[]>
    {
        { 101, new[]
            {
                "元旦第一天，待办先去排队领号。",
                "去年的坏心情留在旧日历里，翻页吧。",
                "今天写错年份，算给去年打个招呼。",
                "新年第一件事，给自己倒杯热的。"
            }
        },
        { 501, new[]
            {
                "劳动节快乐，今天最重要的劳动是翻个身。",
                "工位已经收到你的节日问候，回了一个「收到」。",
                "今天的工时交给太阳，晒到哪儿算哪儿。",
                "平时给文档改名，今天给午睡续杯。"
            }
        },
        { 601, new[]
            {
                "今日允许大人认真吃一颗糖。",
                "小时候盼着长大，长大了发现今天也能过节。",
                "今天的待办第一条是拆零食。",
                "如果今天想画朵歪歪的花，可以给它涂两种颜色。"
            }
        },
        { 1001, new[]
            {
                "国庆第一天，闹钟也领到了假条。",
                "出去走走，手机里就多了几张不用报销的风景。",
                "假期行程改到第三版，最后批准在家吃饭。",
                "如果今天出门只买了串糖葫芦，也算有了行程。"
            }
        }
    };

    private static readonly Dictionary<int, string[]> LunarNotes = new Dictionary<int, string[]>
    {
        { 101, new[]
            {
                "大年初一，愿你收到的红包比工作群消息多。",
                "新春开机成功，默认打开的是饺子。",
                "新年第一份回执，从红包里拆。",
                "今天听见「来都来了」，后面最好跟着「再吃一碗」。"
            }
        },
        { 115, new[]
            {
                "元宵的待办很圆，舀一个就少一个。",
                "今天月亮和汤圆同时满格。",
                "记得把汤圆吹凉，芝麻馅跑得比消息提醒快。",
                "灯谜猜不出来，就把答案留给下一盏灯。"
            }
        },
        { 505, new[]
            {
                "端午限定，把今天的待办也用粽叶包起来。",
                "甜粽咸粽可以争，最后一个要先留给我。",
                "龙舟负责冲刺，今天的你慢慢划。",
                "剥粽子比拆附件开心多了，里面至少有糯米。"
            }
        },
        { 707, new[]
            {
                "七夕，喜鹊今天有外勤，记得给它们留点水。",
                "鹊桥一年开一次，牛郎应该没往日历里塞会。",
                "收到一朵花很好，路上遇见一棵开花的树也很好。",
                "今晚抬头看看，星星没有开已读回执。"
            }
        },
        { 815, new[]
            {
                "中秋，月亮今晚的完成度是百分之百。",
                "月饼切成四块，就能理直气壮地尝四种馅。",
                "隔得再远，今晚抬头看的是同一个月亮。",
                "今天的夜班由月亮值守，你可以早些睡。"
            }
        },
        { 909, new[]
            {
                "重阳登高，楼梯拐弯处歇一会儿也算在登。",
                "给家里打个电话，聊聊今天哪儿的桂花开了。",
                "爬到山顶再看一眼，原来工位也就那么一点大。",
                "今天适合吃块重阳糕，给散步补个尾声。"
            }
        }
    };

    private static readonly string[] NewYearsEve =
    {
        "除夕，今天唯一需要催进度的是锅里的饺子。",
        "年夜饭到齐了，群消息可以等明年再回。",
        "今年最后一声木鱼，敲给一路忙到今天的自己。",
        "今年的待办交接完毕，压轴节目是再添一碗。"
    };

    private static readonly string[] Qingming =
    {
        "清明的风刚好，走慢一点也来得及。",
        "青团圆圆的，拿在手里像一小团春天。",
        "出门转一圈，看看哪棵树先把新叶子藏不住了。",
        "清明有雨，回家换双干袜子，再泡一杯热茶。"
    };

    public static string[] ForDate(DateTime date)
    {
        string[] solar;
        int yearIndex = date.Year - QingmingFirstYear;
        if (date.Month == 4 && yearIndex >= 0 && yearIndex < QingmingDays.Length &&
            date.Day == QingmingDays[yearIndex] - '0')
            solar = Qingming;
        else
            SolarNotes.TryGetValue(date.Month * 100 + date.Day, out solar);

        string[] lunar = ForLunarDate(date.Date);
        if (solar == null || lunar == null)
            return solar ?? lunar;
        return solar.Concat(lunar).ToArray();
    }

    private static string[] ForLunarDate(DateTime date)
    {
        DateTime min = Lunar.MinSupportedDateTime.Date;
        DateTime max = Lunar.MaxSupportedDateTime.Date;
        if (date < min || date > max)
            return null;

        if (date < max)
        {
            DateTime tomorrow = date.AddDays(1);
            if (Lunar.GetMonth(tomorrow) == 1 && Lunar.GetDayOfMonth(tomorrow) == 1)
                return NewYearsEve;
        }

        int month = Lunar.GetMonth(date);
        int leap = Lunar.GetLeapMonth(Lunar.GetYear(date));
        if (month == leap)
            return null;
        if (leap != 0 && month > leap)
            month--;

        string[] notes;
        LunarNotes.TryGetValue(month * 100 + Lunar.GetDayOfMonth(date), out notes);
        return notes;
    }
}
