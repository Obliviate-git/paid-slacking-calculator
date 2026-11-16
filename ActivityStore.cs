using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

internal static class AppStorage
{
    // AppData may be redirected when the calculator is launched by a packaged app.
    public static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".paid-slacking-calculator");
}

internal sealed class ActivityStore : IDisposable
{
    private const string Library = "winsqlite3.dll";
    private const int Row = 100;
    private const int Done = 101;
    private static readonly IntPtr Transient = new IntPtr(-1);
    private readonly string path;
    private IntPtr database;

    public ActivityStore(string path)
    {
        this.path = path;
    }

    public static ActivityStore ForCurrentUser()
    {
        return new ActivityStore(Path.Combine(AppStorage.DirectoryPath, "activity.sqlite3"));
    }

    public void AddNote(DateTime date, string text)
    {
        using (var statement = Prepare("INSERT INTO notes (day, body) VALUES (?1, ?2)"))
        {
            statement.Bind(1, DateKey(date));
            statement.Bind(2, text);
            statement.Step();
        }
    }

    public List<WorkNote> NotesForMonth(DateTime date)
    {
        DateTime start = new DateTime(date.Year, date.Month, 1);
        var notes = new List<WorkNote>();
        using (var statement = Prepare(
            "SELECT day, body FROM notes WHERE day >= ?1 AND day < ?2 ORDER BY day DESC, id DESC"))
        {
            statement.Bind(1, DateKey(start));
            statement.Bind(2, DateKey(start.AddMonths(1)));
            while (statement.Step())
                notes.Add(new WorkNote(ParseDate(statement.Text(0)), statement.Text(1)));
        }
        return notes;
    }

    public DateTime? FirstNoteDate()
    {
        using (var statement = Prepare("SELECT day FROM notes ORDER BY day LIMIT 1"))
            return statement.Step() ? (DateTime?)ParseDate(statement.Text(0)) : null;
    }

    public List<BonusEntry> Bonuses()
    {
        var entries = new List<BonusEntry>();
        using (var statement = Prepare("SELECT id, cents, kind, remark, starts, ends, whole_year " +
            "FROM bonuses ORDER BY starts DESC, id DESC"))
        {
            while (statement.Step())
                entries.Add(new BonusEntry(statement.Integer(0), statement.Integer(1), statement.Text(2),
                    statement.Text(3), ParseDate(statement.Text(4)), ParseDate(statement.Text(5)),
                    statement.Integer(6) != 0));
        }
        return entries;
    }

    public void SaveBonus(BonusEntry entry)
    {
        string sql = entry.Id == 0
            ? "INSERT INTO bonuses(cents, kind, remark, starts, ends, whole_year) VALUES (?1, ?2, ?3, ?4, ?5, ?6)"
            : "UPDATE bonuses SET cents=?1, kind=?2, remark=?3, starts=?4, ends=?5, whole_year=?6 WHERE id=?7";
        using (var statement = Prepare(sql))
        {
            statement.Bind(1, entry.Cents);
            statement.Bind(2, entry.Kind);
            statement.Bind(3, entry.Remark);
            statement.Bind(4, DateKey(entry.Start));
            statement.Bind(5, DateKey(entry.End));
            statement.Bind(6, entry.WholeYear ? 1L : 0L);
            if (entry.Id != 0)
                statement.Bind(7, entry.Id);
            statement.Step();
        }
    }

    public void RemoveBonus(long id)
    {
        using (var statement = Prepare("DELETE FROM bonuses WHERE id=?1"))
        {
            statement.Bind(1, id);
            statement.Step();
        }
    }

    public long TapCount(DateTime date)
    {
        using (var statement = Prepare("SELECT taps FROM fish_taps WHERE month = ?1"))
        {
            statement.Bind(1, SalarySettings.MonthKey(date));
            return statement.Step() ? statement.Integer(0) : 0;
        }
    }

    public long Tap(DateTime date)
    {
        using (var statement = Prepare("INSERT INTO fish_taps (month, taps) VALUES (?1, 1) " +
            "ON CONFLICT(month) DO UPDATE SET taps = taps + 1 RETURNING taps"))
        {
            statement.Bind(1, SalarySettings.MonthKey(date));
            if (!statement.Step())
                throw new IOException("SQLite did not return the updated tap count.");
            long count = statement.Integer(0);
            statement.Step();
            return count;
        }
    }

    private static string DateKey(DateTime date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static DateTime ParseDate(string text)
    {
        return DateTime.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private Statement Prepare(string sql)
    {
        if (database == IntPtr.Zero)
            Open();
        return new Statement(this, sql);
    }

    private void Open()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        try
        {
            Check(sqlite3_open16(path, out database));
            Check(sqlite3_busy_timeout(database, 750));
            using (var schema = new Statement(this, "CREATE TABLE IF NOT EXISTS notes " +
                "(id INTEGER PRIMARY KEY, day TEXT NOT NULL, body TEXT NOT NULL)"))
                schema.Step();
            using (var index = new Statement(this, "CREATE INDEX IF NOT EXISTS notes_by_day ON notes(day, id)"))
                index.Step();
            using (var schema = new Statement(this, "CREATE TABLE IF NOT EXISTS fish_taps " +
                "(month TEXT PRIMARY KEY, taps INTEGER NOT NULL)"))
                schema.Step();
            using (var schema = new Statement(this, "CREATE TABLE IF NOT EXISTS bonuses (" +
                "id INTEGER PRIMARY KEY, cents INTEGER NOT NULL CHECK(cents > 0), kind TEXT NOT NULL, " +
                "remark TEXT NOT NULL, starts TEXT NOT NULL, ends TEXT NOT NULL, whole_year INTEGER NOT NULL)"))
                schema.Step();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private void Check(int result)
    {
        if (result == 0)
            return;
        string detail = database == IntPtr.Zero ? "" : Marshal.PtrToStringUni(sqlite3_errmsg16(database));
        throw new IOException("SQLite " + result + ": " + detail);
    }

    public void Dispose()
    {
        if (database != IntPtr.Zero)
        {
            sqlite3_close(database);
            database = IntPtr.Zero;
        }
    }

    private sealed class Statement : IDisposable
    {
        private readonly ActivityStore owner;
        private readonly IntPtr handle;

        public Statement(ActivityStore owner, string sql)
        {
            this.owner = owner;
            owner.Check(sqlite3_prepare16_v2(owner.database, sql, -1, out handle, IntPtr.Zero));
        }

        public void Bind(int index, string value)
        {
            owner.Check(sqlite3_bind_text16(handle, index, value, checked(value.Length * 2), Transient));
        }

        public void Bind(int index, long value)
        {
            owner.Check(sqlite3_bind_int64(handle, index, value));
        }

        public bool Step()
        {
            int result = sqlite3_step(handle);
            if (result == Row)
                return true;
            if (result != Done)
                owner.Check(result);
            return false;
        }

        public string Text(int index)
        {
            IntPtr value = sqlite3_column_text16(handle, index);
            return Marshal.PtrToStringUni(value, sqlite3_column_bytes16(handle, index) / 2);
        }

        public long Integer(int index)
        {
            return sqlite3_column_int64(handle, index);
        }

        public void Dispose()
        {
            sqlite3_finalize(handle);
        }
    }

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int sqlite3_open16(string filename, out IntPtr db);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_close(IntPtr db);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_busy_timeout(IntPtr db, int milliseconds);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr sqlite3_errmsg16(IntPtr db);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int sqlite3_prepare16_v2(IntPtr db, string sql, int length, out IntPtr statement, IntPtr tail);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int sqlite3_bind_text16(IntPtr statement, int index, string value, int length, IntPtr destructor);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_bind_int64(IntPtr statement, int index, long value);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_step(IntPtr statement);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_finalize(IntPtr statement);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr sqlite3_column_text16(IntPtr statement, int index);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_column_bytes16(IntPtr statement, int index);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern long sqlite3_column_int64(IntPtr statement, int index);
}

internal sealed class WorkNote
{
    public readonly DateTime Date;
    public readonly string Text;

    public WorkNote(DateTime date, string text)
    {
        Date = date;
        Text = text;
    }
}
