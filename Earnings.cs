using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Linq;

internal static class WorkCalendar
{
    private static readonly Dictionary<int, HashSet<int>> MakeupDays = new Dictionary<int, HashSet<int>>
    {
        { 2026, new HashSet<int> { 104, 214, 228, 509, 920, 1010 } },
        { 2027, new HashSet<int> { 131, 214, 508, 926, 1009 } }
    };

    // 国务院办公厅节假日安排，国办发明电〔2025〕7号、〔2026〕10号。
    // 2027年通知 https://www.forestry.gov.cn/lyj/1/szxx/20261105/695102.html
    private static readonly Dictionary<int, int[,]> Holidays = new Dictionary<int, int[,]>
    {
        { 2026, new int[,] {
            { 101, 103 }, { 215, 223 }, { 404, 406 }, { 501, 505 },
            { 619, 621 }, { 925, 927 }, { 1001, 1007 }
        } },
        { 2027, new int[,] {
            { 101, 103 }, { 205, 213 }, { 403, 405 }, { 501, 505 },
            { 609, 609 }, { 915, 915 }, { 1001, 1007 }
        } }
    };

    public static bool HasHolidaySchedule(int year)
    {
        return Holidays.ContainsKey(year);
    }

    public static DateTime NextPayday(DateTime date)
    {
        DateTime today = date.Date;
        DateTime nominal = new DateTime(today.Year, today.Month, 10);
        DateTime payday = PreviousWorkday(nominal);
        return payday >= today ? payday : PreviousWorkday(nominal.AddMonths(1));
    }

    private static DateTime PreviousWorkday(DateTime date)
    {
        while (!IsWorkday(date))
            date = date.AddDays(-1);
        return date;
    }

    public static bool IsWorkday(DateTime date)
    {
        if (HasHolidaySchedule(date.Year))
        {
            int day = date.Month * 100 + date.Day;
            if (MakeupDays[date.Year].Contains(day))
                return true;
            int[,] holidays = Holidays[date.Year];
            for (int i = 0; i < holidays.GetLength(0); i++)
                if (day >= holidays[i, 0] && day <= holidays[i, 1])
                    return false;
        }
        return date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday;
    }

    public static int CountWorkdays(DateTime date, int throughDay)
    {
        int count = 0;
        for (int day = 1; day <= throughDay; day++)
            if (IsWorkday(new DateTime(date.Year, date.Month, day)))
                count++;
        return count;
    }

    public static int CountWorkdays(DateTime start, DateTime end)
    {
        int count = 0;
        for (DateTime day = start.Date; day <= end.Date; day = day.AddDays(1))
            if (IsWorkday(day))
                count++;
        return count;
    }
}

internal sealed class BonusEntry
{
    public readonly long Id, Cents;
    public readonly DateTime Start, End;
    public readonly string Kind, Remark;
    public readonly bool WholeYear;
    private readonly int days;

    public BonusEntry(long id, long cents, string kind, string remark, DateTime start, DateTime end, bool wholeYear)
    {
        Id = id;
        Cents = cents;
        Kind = kind;
        Remark = remark;
        Start = start.Date;
        End = end.Date;
        WholeYear = wholeYear;
        days = WorkCalendar.CountWorkdays(Start, End);
    }

    public decimal AmountBetween(DateTime start, DateTime end)
    {
        DateTime first = start > Start ? start : Start;
        DateTime last = end < End ? end : End;
        return days > 0 && first <= last
            ? Cents * (decimal)WorkCalendar.CountWorkdays(first, last) / (100m * days) : 0m;
    }
}

internal sealed class BonusAllocation
{
    public readonly DateTime Date;
    public readonly decimal Today, BeforeToday;
    public readonly decimal[] Months = new decimal[12];

    public BonusAllocation(DateTime date, IEnumerable<BonusEntry> entries)
    {
        Date = date.Date;
        var monthStart = new DateTime(date.Year, date.Month, 1);
        foreach (BonusEntry entry in entries)
        {
            if (entry.Start.Year > date.Year || entry.End.Year < date.Year)
                continue;
            Today += entry.AmountBetween(Date, Date);
            BeforeToday += entry.AmountBetween(monthStart, Date.AddDays(-1));
            for (int month = 1; month <= 12; month++)
            {
                var start = new DateTime(date.Year, month, 1);
                Months[month - 1] += entry.AmountBetween(start, start.AddMonths(1).AddDays(-1));
            }
        }
    }
}

internal sealed class Earnings
{
    public const string AccruingStatus = "正在累计";
    private static readonly TimeSpan MorningStart = new TimeSpan(8, 30, 0);
    private static readonly TimeSpan MorningEnd = new TimeSpan(11, 30, 0);
    private static readonly TimeSpan AfternoonStart = new TimeSpan(13, 30, 0);
    private static readonly TimeSpan AfternoonEnd = new TimeSpan(17, 30, 0);
    public static readonly long WorkdayTicks =
        (MorningEnd - MorningStart + AfternoonEnd - AfternoonStart).Ticks;

    public readonly int Workdays;
    public readonly decimal? TodayGross, TodayNet, MonthGross, MonthNet;
    public readonly decimal MonthBonus;
    public readonly MonthlyPay Pay;
    public readonly long WorkedTicks;
    public readonly TimeSpan? UntilClockOut;
    public readonly string Status;

    public Earnings(DateTime now, SalarySettings settings, BonusAllocation bonuses = null)
    {
        Workdays = WorkCalendar.CountWorkdays(now, DateTime.DaysInMonth(now.Year, now.Month));
        if (!WorkCalendar.IsWorkday(now))
        {
            Status = "休息日";
        }
        else
        {
            TimeSpan time = now.TimeOfDay;
            UntilClockOut = TimeSpan.FromSeconds(Math.Max(0, Math.Ceiling((AfternoonEnd - time).TotalSeconds)));
            WorkedTicks = Elapsed(time, MorningStart, MorningEnd) +
                Elapsed(time, AfternoonStart, AfternoonEnd);

            if (time < MorningStart)
                Status = "未到上班时间";
            else if (time >= AfternoonEnd)
                Status = "今日已下班";
            else if (time >= MorningEnd && time < AfternoonStart)
                Status = "午休暂停";
            else
                Status = AccruingStatus;
        }
        decimal? salary = settings.ForMonth(now);
        decimal monthlyBonus = bonuses == null ? 0m : bonuses.Months[now.Month - 1];
        if (salary.HasValue || monthlyBonus > 0m)
        {
            Pay = MonthlyPay.Calculate(now, settings, salary ?? 0m, bonuses);
            long monthTicks = WorkCalendar.CountWorkdays(now, now.Day - 1) * WorkdayTicks + WorkedTicks;
            decimal totalTicks = Workdays * (decimal)WorkdayTicks;
            decimal todayBonus = bonuses == null ? 0m : bonuses.Today * WorkedTicks / WorkdayTicks;
            MonthBonus = (bonuses == null ? 0m : bonuses.BeforeToday) + todayBonus;
            TodayGross = Pay.SalaryGross * WorkedTicks / totalTicks + todayBonus;
            MonthGross = Pay.SalaryGross * monthTicks / totalTicks + MonthBonus;
            TodayNet = Pay.NetFor(WorkedTicks, totalTicks, todayBonus);
            MonthNet = Pay.NetFor(monthTicks, totalTicks, MonthBonus);
        }
    }

    private static long Elapsed(TimeSpan now, TimeSpan start, TimeSpan end)
    {
        return Math.Max(0, Math.Min(now.Ticks, end.Ticks) - start.Ticks);
    }
}

internal sealed class BeijingContributions
{
    public readonly decimal SocialBase, HousingBase, Housing, Social, Deductible;

    public BeijingContributions(DateTime month, SalarySettings settings, decimal salary)
    {
        if (salary <= 0m)
            return;

        decimal? annual = settings.AnnualSalary(month.Year - 1);
        decimal basis = annual.HasValue ? annual.Value / 12m : settings.DefaultSalary ?? salary;
        // 京人社发〔2025〕13号、京人社发〔2026〕7号及对应公积金年度通知。
        bool newerLimits = month >= new DateTime(2026, 7, 1);
        decimal upper = newerLimits ? 36348m : 35811m;
        SocialBase = Math.Max(newerLimits ? 7270m : 7162m, Math.Min(upper, basis));
        HousingBase = Math.Max(2540m, Math.Min(upper, basis));
        decimal pension = Round(SocialBase * 0.08m);
        decimal medical = Round(SocialBase * 0.02m);
        decimal unemployment = Round(SocialBase * 0.005m);
        Housing = Math.Round(HousingBase * 0.12m, 0, MidpointRounding.AwayFromZero);
        Deductible = pension + medical + unemployment + Housing;
        // 大额医疗互助费从现金扣除，基本医保缴费进入专项扣除。
        Social = pension + medical + unemployment + 3m;
    }

    private static decimal Round(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }
}

internal sealed class MonthlyPay
{
    private const decimal AnnuityRate = 0.02m;
    private const decimal EmployerAnnuityMultiplier = 2.4m;
    private const decimal BasicDeduction = 5000m;

    private static readonly decimal[,] TaxBrackets =
    {
        { 36000m, 0.03m, 0m }, { 144000m, 0.10m, 2520m }, { 300000m, 0.20m, 16920m },
        { 420000m, 0.25m, 31920m }, { 660000m, 0.30m, 52920m }, { 960000m, 0.35m, 85920m },
        { decimal.MaxValue, 0.45m, 181920m }
    };

    public readonly decimal EmployeeHousing, EmployerHousing;
    public readonly decimal EmployeeSocial, SocialBase, HousingBase;
    public readonly decimal EmployeeAnnuity, EmployerAnnuity;
    public readonly decimal SalaryGross, Net, Withholding;
    public readonly decimal? Settlement;
    private readonly decimal salaryCash, cashBeforeTax;

    private MonthlyPay(decimal salary, decimal bonus, decimal withholding, BeijingContributions contributions,
        decimal? settlement)
    {
        EmployeeHousing = contributions.Housing;
        EmployerHousing = EmployeeHousing;
        EmployeeSocial = contributions.Social;
        SocialBase = contributions.SocialBase;
        HousingBase = contributions.HousingBase;
        EmployeeAnnuity = salary * AnnuityRate;
        EmployerAnnuity = EmployeeAnnuity * EmployerAnnuityMultiplier;
        SalaryGross = salary;
        Withholding = withholding;
        Settlement = settlement;
        salaryCash = salary - EmployeeHousing - EmployeeAnnuity - EmployeeSocial;
        cashBeforeTax = salaryCash + bonus;
        Net = cashBeforeTax - Withholding;
    }

    public decimal NetFor(long ticks, decimal totalTicks, decimal bonus)
    {
        if (bonus == 0m && cashBeforeTax == salaryCash)
            return Net * ticks / totalTicks;
        return cashBeforeTax == 0m ? 0m : (salaryCash * ticks / totalTicks + bonus) * Net / cashBeforeTax;
    }

    public static MonthlyPay Calculate(DateTime date, SalarySettings settings, decimal currentSalary,
        BonusAllocation bonuses)
    {
        decimal cumulativeTaxable = 0m;
        decimal alreadyWithheld = 0m;
        decimal thisMonth = 0m;
        bool employed = false;
        PayrollHistory history = settings.HistoryFor(date.Year);
        int startMonth = history == null ? 1 : history.StartMonth;
        int endMonth = history == null ? date.Month : 12;
        decimal annualIncome = history == null ? 0m : history.PriorLaborIncome * 0.8m;
        if (history != null && bonuses != null)
            for (int month = 1; month < startMonth; month++)
                annualIncome += bonuses.Months[month - 1];
        var currentContributions = new BeijingContributions(date, settings, currentSalary);
        for (int month = startMonth; month <= endMonth; month++)
        {
            var monthDate = new DateTime(date.Year, month, 1);
            decimal? salary = month == date.Month
                ? currentSalary : settings.ForMonth(monthDate);
            decimal bonus = bonuses == null ? 0m : bonuses.Months[month - 1];
            employed = employed || salary.HasValue || bonus > 0m;
            if (!employed)
                continue;
            decimal grossSalary = salary ?? 0m;
            var contributions = month == date.Month
                ? currentContributions : new BeijingContributions(monthDate, settings, grossSalary);
            decimal taxableIncome = grossSalary * (1m - AnnuityRate) + bonus - contributions.Deductible;
            annualIncome += taxableIncome;
            int deductionMonths = history != null && history.FirstSalary && month == startMonth ? startMonth : 1;
            cumulativeTaxable += taxableIncome - BasicDeduction * deductionMonths;
            decimal withheld = Math.Max(0m, CumulativeTax(cumulativeTaxable) - alreadyWithheld);
            if (month == date.Month)
                thisMonth = withheld;
            alreadyWithheld += withheld;
        }
        decimal? settlement = history == null ? (decimal?)null :
            CumulativeTax(annualIncome - BasicDeduction * 12) - alreadyWithheld - history.PriorWithheld;
        return new MonthlyPay(currentSalary, bonuses == null ? 0m : bonuses.Months[date.Month - 1],
            thisMonth, currentContributions, settlement);
    }

    private static decimal CumulativeTax(decimal taxable)
    {
        if (taxable <= 0m)
            return 0m;
        for (int i = 0; i < TaxBrackets.GetLength(0); i++)
        {
            if (taxable <= TaxBrackets[i, 0])
                return Math.Round(taxable * TaxBrackets[i, 1] - TaxBrackets[i, 2], 2,
                    MidpointRounding.AwayFromZero);
        }
        throw new ArgumentOutOfRangeException("taxable");
    }
}

internal sealed class PayrollHistory
{
    public readonly int Year, StartMonth;
    public readonly decimal PriorLaborIncome, PriorWithheld;
    public readonly bool FirstSalary;

    public PayrollHistory(XElement element)
    {
        Year = (int)element.Attribute("year");
        StartMonth = (int)element.Attribute("startMonth");
        PriorLaborIncome = (decimal)element.Attribute("priorLaborIncome");
        PriorWithheld = (decimal)element.Attribute("priorWithheld");
        FirstSalary = (bool)element.Attribute("firstSalary");
        if (Year < 1 || Year > 9999 || StartMonth < 1 || StartMonth > 12 ||
            PriorLaborIncome < 0m || PriorWithheld < 0m)
            throw new InvalidDataException("Invalid payroll history.");
    }

    public XElement ToXml()
    {
        return new XElement("payroll-history", new XAttribute("year", Year),
            new XAttribute("startMonth", StartMonth), new XAttribute("priorLaborIncome", PriorLaborIncome),
            new XAttribute("priorWithheld", PriorWithheld), new XAttribute("firstSalary", FirstSalary));
    }
}

internal sealed class SalarySettings
{
    private readonly Dictionary<string, decimal> monthlyAmounts = new Dictionary<string, decimal>();
    private readonly Dictionary<int, decimal> annualAmounts = new Dictionary<int, decimal>();
    private static readonly string FilePath = Path.Combine(AppStorage.DirectoryPath, "settings.xml");

    public decimal? DefaultSalary { get; private set; }
    private PayrollHistory history;

    public PayrollHistory HistoryFor(int year)
    {
        return history != null && history.Year == year ? history : null;
    }

    public decimal? MonthlyOverride(string month)
    {
        decimal value;
        return monthlyAmounts.TryGetValue(month, out value) ? (decimal?)value : null;
    }

    public decimal? AnnualSalary(int year)
    {
        decimal value;
        return annualAmounts.TryGetValue(year, out value) ? (decimal?)value : null;
    }

    public decimal? ForMonth(DateTime date)
    {
        PayrollHistory year = HistoryFor(date.Year);
        if (year != null && date.Month < year.StartMonth)
            return null;
        return MonthlyOverride(MonthKey(date)) ?? DefaultSalary;
    }

    public static string MonthKey(DateTime date)
    {
        return date.ToString("yyyy-MM", CultureInfo.InvariantCulture);
    }

    public static SalarySettings Load()
    {
        var settings = new SalarySettings();
        XElement root;
        try
        {
            root = XElement.Load(FilePath);
        }
        catch (FileNotFoundException)
        {
            return settings;
        }
        catch (DirectoryNotFoundException)
        {
            return settings;
        }

        if (root.Name != "salary")
            throw new InvalidDataException();
        settings.DefaultSalary = (decimal?)root.Attribute("default");
        foreach (XElement item in root.Elements("month"))
            settings.monthlyAmounts.Add((string)item.Attribute("date"), (decimal)item.Attribute("amount"));
        foreach (XElement item in root.Elements("annual"))
            settings.annualAmounts.Add((int)item.Attribute("year"), (decimal)item.Attribute("amount"));
        XElement payrollHistory = root.Element("payroll-history");
        if (payrollHistory != null)
            settings.history = new PayrollHistory(payrollHistory);
        return settings;
    }

    public void Save(decimal? defaultSalary, IDictionary<string, decimal?> overrides, int wageYear,
        decimal? annualSalary)
    {
        var amounts = new Dictionary<string, decimal>(monthlyAmounts);
        foreach (var entry in overrides)
        {
            if (entry.Value.HasValue)
                amounts[entry.Key] = entry.Value.Value;
            else
                amounts.Remove(entry.Key);
        }

        var root = new XElement("salary");
        if (defaultSalary.HasValue)
            root.Add(new XAttribute("default", defaultSalary.Value));
        foreach (var entry in amounts)
            root.Add(new XElement("month", new XAttribute("date", entry.Key),
                new XAttribute("amount", entry.Value)));
        foreach (var entry in annualAmounts)
            if (entry.Key != wageYear)
                root.Add(new XElement("annual", new XAttribute("year", entry.Key),
                    new XAttribute("amount", entry.Value)));
        if (annualSalary.HasValue)
            root.Add(new XElement("annual", new XAttribute("year", wageYear),
                new XAttribute("amount", annualSalary.Value)));
        if (history != null)
            root.Add(history.ToXml());

        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        string temporary = FilePath + ".tmp";
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            root.Save(stream);
            stream.Flush(true);
        }
        if (File.Exists(FilePath))
            File.Replace(temporary, FilePath, null);
        else
            File.Move(temporary, FilePath);

        DefaultSalary = defaultSalary;
        if (annualSalary.HasValue)
            annualAmounts[wageYear] = annualSalary.Value;
        else
            annualAmounts.Remove(wageYear);
        monthlyAmounts.Clear();
        foreach (var entry in amounts)
            monthlyAmounts.Add(entry.Key, entry.Value);
    }
}
