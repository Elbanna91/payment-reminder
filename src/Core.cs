// مواعيد الدفع - Payment Reminder  v3 (WPF)
// C# 5 / .NET Framework 4.x  (compiled with the built-in csc.exe)
// Core: data model, date/text helpers, storage, sound, icon, installer
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Threading;
using Microsoft.Win32;
using SD = System.Drawing;
using SD2 = System.Drawing.Drawing2D;
using SDI = System.Drawing.Imaging;
using WF = System.Windows.Forms;

[assembly: AssemblyTitle("Payment Reminder")]
[assembly: AssemblyProduct("Payment Reminder")]
[assembly: AssemblyVersion("3.3.0.0")]
[assembly: AssemblyFileVersion("3.3.0.0")]

namespace PaymentReminder
{
    // ===================================================================== Palette (ARGB ints, stored in data.json)
    static class Pal
    {
        public static readonly int[] Colors =
        {
            unchecked((int)0xFF6C8CFF), unchecked((int)0xFF34D399), unchecked((int)0xFFA78BFA), unchecked((int)0xFFF472B6),
            unchecked((int)0xFFFB923C), unchecked((int)0xFF22D3EE), unchecked((int)0xFFFBBF24), unchecked((int)0xFF94A3B8)
        };
        // v2 (light theme) palette, same order -> remapped on migration
        public static readonly int[] OldV2 =
        {
            unchecked((int)0xFF2563EB), unchecked((int)0xFF16A34A), unchecked((int)0xFF7C3AED), unchecked((int)0xFFDB2777),
            unchecked((int)0xFFEA580C), unchecked((int)0xFF0D9488), unchecked((int)0xFFCA8A04), unchecked((int)0xFF475569)
        };
    }

    // ===================================================================== Model
    public class Group
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int ColorArgb { get; set; }
        public string ParentId { get; set; }       // null = top level (only two levels)
        public string DefaultCycle { get; set; }   // "" (monthly) or "d28" — default for new subscriptions
        public bool Expanded { get; set; }
        public Group() { Id = Guid.NewGuid().ToString("N"); Name = ""; ColorArgb = Pal.Colors[0]; DefaultCycle = ""; Expanded = true; }
    }

    public class Subscription
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public string Category { get; set; }         // v1 only, used for migration
        public string GroupId { get; set; }
        public bool AutoRenew { get; set; }
        public string Notes { get; set; }
        public string NextDue { get; set; }          // yyyy-MM-dd HH:mm
        public int AnchorDay { get; set; }
        public string Recurrence { get; set; }       // once, weekly, monthly, quarterly, semiannual, yearly, days
        public int CycleDays { get; set; }           // for Recurrence == "days" (e.g. 28)
        public List<int> Reminders { get; set; }
        public List<string> Fired { get; set; }
        public string SnoozeUntil { get; set; }
        public string LastOverdueNotice { get; set; }
        public bool Active { get; set; }

        public Subscription()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = ""; Currency = D.Currencies[0]; Category = ""; Notes = "";
            Recurrence = "monthly";
            CycleDays = 28;
            Reminders = new List<int> { 7, 3, 1, 0 };
            Fired = new List<string>();
            Active = true;
            DateTime d = DateTime.Today.AddDays(7).AddHours(10);
            NextDue = D.Str(d);
            AnchorDay = d.Day;
        }

        [ScriptIgnore]
        public DateTime Due { get { return D.Parse(NextDue); } }
    }

    public class Payment
    {
        public string SubId { get; set; }
        public string Name { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public string DueDate { get; set; }
        public string PaidAt { get; set; }
        public bool Auto { get; set; }
    }

    public class Settings
    {
        public string Sound { get; set; }
        public bool RepeatSound { get; set; }
        public bool AutoStart { get; set; }
        public bool InstallAsked { get; set; }
        public bool TrayHintShown { get; set; }
        public bool ShowTotals { get; set; }
        public string Lang { get; set; }   // "ar" / "en"
        public string HomeView { get; set; }   // "group" (default) / "date"
        public Settings() { RepeatSound = true; ShowTotals = true; }
    }

    public class AppData
    {
        public int Version { get; set; }
        public List<Group> Groups { get; set; }
        public List<Subscription> Subs { get; set; }
        public List<Payment> History { get; set; }
        public Settings Settings { get; set; }
        public AppData() { Version = 0; Groups = new List<Group>(); Subs = new List<Subscription>(); History = new List<Payment>(); Settings = new Settings(); }
    }

    // ===================================================================== Language
    static class L
    {
        public static bool En;
        public static readonly CultureInfo Us = new CultureInfo("en-US");
        public static string T(string ar, string en) { return En ? en : ar; }
        public static System.Windows.FlowDirection Dir
        {
            get { return En ? System.Windows.FlowDirection.LeftToRight : System.Windows.FlowDirection.RightToLeft; }
        }
    }

    // ===================================================================== Dates & text helpers
    static class D
    {
        const string Fmt = "yyyy-MM-dd HH:mm";
        static readonly string[] Months = { "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو", "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر" };
        static readonly string[] Days = { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت" };
        public static readonly string[] RecCodes = { "once", "weekly", "monthly", "quarterly", "semiannual", "yearly", "days" };
        static readonly string[] RecNames = { "مرة واحدة", "أسبوعي", "شهري", "كل 3 شهور", "كل 6 شهور", "سنوي", "كل كام يوم" };
        static readonly string[] RecNamesEn = { "One time", "Weekly", "Monthly", "Every 3 months", "Every 6 months", "Yearly", "Every few days" };
        public static readonly string[] Currencies = { "ليرة", "دولار", "يورو", "بيتكوين" };
        static readonly string[] CurrenciesEn = { "Lira", "USD", "EUR", "BTC" };
        public const string BTC = "بيتكوين";

        public static DateTime Parse(string s)
        {
            DateTime d;
            if (s != null && DateTime.TryParseExact(s, Fmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            return DateTime.MinValue;
        }
        public static string Str(DateTime d) { return d.ToString(Fmt, CultureInfo.InvariantCulture); }
        public static string MonthName(int m) { return L.En ? L.Us.DateTimeFormat.GetMonthName(m) : Months[m - 1]; }
        public static string MonthShort(int m) { return L.En ? L.Us.DateTimeFormat.GetAbbreviatedMonthName(m) : Months[m - 1]; }
        public static string Pretty(DateTime d)
        {
            if (L.En) return d.ToString("dddd, MMMM d, yyyy", L.Us);
            return Days[(int)d.DayOfWeek] + " " + d.Day + " " + Months[d.Month - 1] + " " + d.Year;
        }
        public static string Short(DateTime d)
        {
            if (L.En) return d.ToString("MMM d, yyyy", L.Us);
            return d.Day + " " + Months[d.Month - 1] + " " + d.Year;
        }
        public static string DayMonth(DateTime d)
        {
            if (L.En) return d.ToString("ddd, MMM d", L.Us);
            return Days[(int)d.DayOfWeek] + " " + d.Day + " " + Months[d.Month - 1];
        }
        public static string Time12(DateTime d)
        {
            if (L.En) return d.ToString("h:mm tt", L.Us);
            int h = d.Hour % 12; if (h == 0) h = 12;
            return h + ":" + d.Minute.ToString("00") + (d.Hour < 12 ? " ص" : " م");
        }
        public static string DaysText(int n)
        {
            if (L.En) return n == 1 ? "1 day" : n + " days";
            if (n == 1) return "يوم";
            if (n == 2) return "يومين";
            if (n >= 3 && n <= 10) return n + " أيام";
            return n + " يوم";
        }
        public static string SubsText(int n)
        {
            if (L.En) return n == 0 ? "No subscriptions" : (n == 1 ? "1 subscription" : n + " subscriptions");
            if (n == 0) return "مفيش اشتراكات";
            if (n == 1) return "اشتراك واحد";
            if (n == 2) return "اشتراكين";
            if (n >= 3 && n <= 10) return n + " اشتراكات";
            return n + " اشتراك";
        }
        public static string DatesText(int n)
        {
            if (L.En) return n == 1 ? "1 payment" : n + " payments";
            if (n == 1) return "ميعاد واحد";
            if (n == 2) return "ميعادين";
            if (n >= 3 && n <= 10) return n + " مواعيد";
            return n + " ميعاد";
        }
        public static string GroupsText(int n)
        {
            if (L.En) return n == 1 ? "1 sub-group" : n + " sub-groups";
            if (n == 1) return "جروب فرعي واحد";
            if (n == 2) return "جروبين فرعيين";
            if (n >= 3 && n <= 10) return n + " جروبات فرعية";
            return n + " جروب فرعي";
        }
        public static string NormCurrency(string c)
        {
            c = (c ?? "").Trim();
            if (c == "$" || c.ToUpperInvariant() == "USD") return "دولار";
            if (c == "€" || c.ToUpperInvariant() == "EUR") return "يورو";
            if (c.ToUpperInvariant() == "BTC" || c == "₿") return BTC;
            if (c == "") return Currencies[0];
            string u = c.ToUpperInvariant();
            if (c == "ليره" || c == "ليرة تركية" || c == "ليره تركيه" || c == "₺" || u == "TRY" || u == "TL" || u == "LIRA") return "ليرة";
            if (c == "دولار امريكي" || c == "دولار أمريكي" || c == "دولارات") return "دولار";
            return c;
        }
        public static string CurName(string c)
        {
            if (!L.En) return c;
            int i = Array.IndexOf(Currencies, c);
            return i >= 0 ? CurrenciesEn[i] : c;
        }
        public static string Money(decimal a, string cur)
        {
            string fmt = cur == BTC ? "#,0.########" : "#,0.##";
            return a.ToString(fmt, CultureInfo.InvariantCulture) + " " + CurName(cur);
        }
        // Converts Arabic-Indic digits and separators, then parses
        public static string Latin(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder();
            foreach (char ch in s.Trim())
            {
                if (ch >= '٠' && ch <= '٩') sb.Append((char)('0' + (ch - '٠')));
                else if (ch >= '۰' && ch <= '۹') sb.Append((char)('0' + (ch - '۰')));
                else if (ch == '٫') sb.Append('.');
                else if (ch == '٬' || ch == ',') { }
                else sb.Append(ch);
            }
            return sb.ToString();
        }
        public static bool TryAmount(string s, out decimal v)
        {
            return decimal.TryParse(Latin(s), NumberStyles.Number, CultureInfo.InvariantCulture, out v) && v >= 0;
        }

        // -------- recurrence
        public static string CycleName(Subscription s)
        {
            if (s.Recurrence == "days")
            {
                int n = Math.Max(1, s.CycleDays);
                if (L.En) return n == 1 ? "Every day" : "Every " + n + " days";
                return n == 1 ? "كل يوم" : "كل " + DaysText(n);
            }
            int i = Array.IndexOf(RecCodes, s.Recurrence);
            return i >= 0 ? (L.En ? RecNamesEn[i] : RecNames[i]) : s.Recurrence;
        }
        public static double MonthlyFactor(Subscription s)
        {
            switch (s.Recurrence)
            {
                case "weekly": return 52.0 / 12.0;
                case "monthly": return 1;
                case "quarterly": return 1.0 / 3;
                case "semiannual": return 1.0 / 6;
                case "yearly": return 1.0 / 12;
                case "days": return 30.44 / Math.Max(1, s.CycleDays);
                default: return 0;
            }
        }
        public static List<string> Totals(IEnumerable<Subscription> subs)
        {
            return subs.Where(x => x.Active && MonthlyFactor(x) > 0)
                .GroupBy(x => x.Currency)
                .OrderBy(g => Array.IndexOf(Currencies, g.Key) < 0 ? 99 : Array.IndexOf(Currencies, g.Key))
                .Select(g =>
                {
                    decimal sum = g.Sum(x => x.Amount * (decimal)MonthlyFactor(x));
                    return Money(g.Key == BTC ? Math.Round(sum, 8) : Math.Round(sum, 0), g.Key);
                }).ToList();
        }
        public static string TotalsText(IEnumerable<Subscription> subs)
        {
            var t = Totals(subs);
            return t.Count > 0 ? string.Join(" + ", t) : "0";
        }

        public static DateTime Advance(DateTime d, string rec, int anchor)
        {
            switch (rec)
            {
                case "weekly": return d.AddDays(7);
                case "monthly": return AddMonths(d, 1, anchor);
                case "quarterly": return AddMonths(d, 3, anchor);
                case "semiannual": return AddMonths(d, 6, anchor);
                case "yearly": return AddMonths(d, 12, anchor);
                default: return d;
            }
        }
        static DateTime AddMonths(DateTime d, int m, int anchor)
        {
            DateTime t = d.AddMonths(m);
            int dim = DateTime.DaysInMonth(t.Year, t.Month);
            int day = Math.Min(anchor > 0 ? anchor : d.Day, dim);
            return new DateTime(t.Year, t.Month, day, d.Hour, d.Minute, 0);
        }
        // automatic renewal: always from the due date
        public static DateTime AdvanceAuto(Subscription s, DateTime due)
        {
            if (s.Recurrence == "days") return due.AddDays(Math.Max(1, s.CycleDays));
            return Advance(due, s.Recurrence, s.AnchorDay);
        }
        // manual "paid": day cycles count from the actual payment day, the rest from the due date
        public static DateTime NextAfterPay(Subscription s, DateTime paid)
        {
            DateTime due = s.Due;
            if (s.Recurrence == "days")
            {
                TimeSpan tod = due == DateTime.MinValue ? TimeSpan.FromHours(10) : due.TimeOfDay;
                return paid.Date.AddDays(Math.Max(1, s.CycleDays)).Add(tod);
            }
            if (due == DateTime.MinValue) due = paid;
            return Advance(due, s.Recurrence, s.AnchorDay);
        }
        public static DateTime PrevDue(Subscription s)
        {
            DateTime d = s.Due;
            switch (s.Recurrence)
            {
                case "days": return d.AddDays(-Math.Max(1, s.CycleDays));
                case "weekly": return d.AddDays(-7);
                case "monthly": return d.AddMonths(-1);
                case "quarterly": return d.AddMonths(-3);
                case "semiannual": return d.AddMonths(-6);
                case "yearly": return d.AddMonths(-12);
                default: return DateTime.MinValue;
            }
        }
        // 0..1 how much of the current cycle has passed
        public static double Progress(Subscription s, DateTime now)
        {
            DateTime prev = PrevDue(s), due = s.Due;
            if (prev == DateTime.MinValue || due <= prev) return now >= due ? 1 : 0;
            double p = (now - prev).TotalSeconds / (due - prev).TotalSeconds;
            return Math.Max(0, Math.Min(1, p));
        }

        // -------- status text
        static int CalDays(DateTime due, DateTime now) { return (due.Date - now.Date).Days; }
        public static string RenewText(DateTime due, DateTime now)
        {
            int cal = CalDays(due, now);
            if (cal >= 2) return L.T("يتجدد بعد ", "Renews in ") + DaysText(cal);
            if (cal == 1) return L.T("يتجدد بكرة", "Renews tomorrow");
            return L.T("يتجدد النهارده", "Renews today");
        }
        public static string Status(DateTime due, DateTime now)
        {
            TimeSpan t = due - now;
            if (t.TotalSeconds <= 0)
            {
                int late = (now.Date - due.Date).Days;
                if (late <= 0) return L.T("ميعاد الدفع النهارده! (الساعة ", "Due today! (at ") + Time12(due) + ")";
                return L.En ? DaysText(late) + " overdue!" : "متأخر " + DaysText(late) + " عن ميعاده!";
            }
            int cal = CalDays(due, now);
            if (cal == 0) return L.T("النهارده الساعة ", "Today at ") + Time12(due);
            if (cal == 1) return L.T("بكرة الساعة ", "Tomorrow at ") + Time12(due);
            return L.T("بعد ", "In ") + DaysText(cal) + " — " + DayMonth(due);
        }
        public static string ShortStatus(Subscription s, DateTime now)
        {
            DateTime due = s.Due;
            if (s.AutoRenew) return RenewText(due, now);
            if (due <= now)
            {
                int late = (now.Date - due.Date).Days;
                if (late <= 0) return L.T("ميعاده النهارده!", "Due today!");
                return L.En ? DaysText(late) + " late" : "متأخر " + DaysText(late);
            }
            int cal = CalDays(due, now);
            if (cal == 0) return L.T("النهارده ", "Today ") + Time12(due);
            if (cal == 1) return L.T("بكرة", "Tomorrow");
            return L.T("بعد ", "In ") + DaysText(cal);
        }
        public static string LeftText(Subscription s, DateTime now)
        {
            DateTime due = s.Due;
            if (due <= now)
            {
                int late = (now.Date - due.Date).Days;
                if (late <= 0) return L.T("ميعاده النهارده", "Due today");
                return L.En ? DaysText(late) + " past due" : "عدّى ميعاده بـ " + DaysText(late);
            }
            int cal = CalDays(due, now);
            string left;
            if (L.En) left = cal == 0 ? "Hours left" : DaysText(cal) + " left";
            else left = cal == 0 ? "فاضل ساعات" : "فاضل " + DaysText(cal);
            if (s.Recurrence == "days") left += L.T(" من ", " of ") + s.CycleDays;
            return left;
        }
        public static string StatusHex(Subscription s, DateTime now)
        {
            if (s.AutoRenew) return "#7DA2FF";
            TimeSpan t = s.Due - now;
            if (t.TotalSeconds <= 0) return "#F87171";
            if (t.TotalDays <= 2) return "#FB923C";
            if (t.TotalDays <= 7) return "#FBBF24";
            return "#34D399";
        }
    }

    // ===================================================================== Pre-UI message boxes
    static class Msg
    {
        static WF.MessageBoxOptions Rtl { get { return L.En ? 0 : WF.MessageBoxOptions.RtlReading | WF.MessageBoxOptions.RightAlign; } }
        static string Title { get { return L.T("مواعيد الدفع", "Payment Reminder"); } }
        public static bool Ask(string t)
        {
            return WF.MessageBox.Show(t, Title, WF.MessageBoxButtons.YesNo, WF.MessageBoxIcon.Question, WF.MessageBoxDefaultButton.Button1, Rtl) == WF.DialogResult.Yes;
        }
        public static void Warn(string t)
        {
            WF.MessageBox.Show(t, Title, WF.MessageBoxButtons.OK, WF.MessageBoxIcon.Warning, WF.MessageBoxDefaultButton.Button1, Rtl);
        }
    }

    // ===================================================================== Storage
    static class Store
    {
        public static string Dir, FilePath;
        public static AppData Data;
        public static bool TestMode;
        public const int CurrentVersion = 3;

        public static void Load()
        {
            string env = Environment.GetEnvironmentVariable("PR_DATA_DIR");
            TestMode = !string.IsNullOrEmpty(env);
            Dir = TestMode ? env : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PaymentReminder");
            Directory.CreateDirectory(Dir);
            FilePath = Path.Combine(Dir, "data.json");
            Data = null;
            if (File.Exists(FilePath))
            {
                try { Data = Deserialize(File.ReadAllText(FilePath, Encoding.UTF8)); }
                catch (Exception)
                {
                    try { File.Copy(FilePath, FilePath + ".broken-" + DateTime.Now.ToString("yyyyMMddHHmmss"), true); } catch { }
                    string bak = FilePath + ".bak";
                    if (File.Exists(bak)) { try { Data = Deserialize(File.ReadAllText(bak, Encoding.UTF8)); } catch { } }
                }
            }
            bool existed = Data != null;
            if (Data == null) Data = new AppData();
            int oldVersion = Data.Version;
            Normalize(Data);
            if (existed && oldVersion < CurrentVersion)
            {
                string backup = FilePath + ".v" + Math.Max(1, oldVersion) + "-backup";
                try { if (!File.Exists(backup)) File.Copy(FilePath, backup, false); } catch { }
            }
            if (Data.Settings.Lang != "ar" && Data.Settings.Lang != "en")
            {
                Data.Settings.Lang = existed || CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? "ar" : "en";
                existed = false;
            }
            L.En = Data.Settings.Lang == "en";
            if (!existed || oldVersion < CurrentVersion) Save();
        }

        public static AppData Deserialize(string json)
        {
            var js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            var d = js.Deserialize<AppData>(json);
            if (d == null) throw new Exception("empty");
            return d;
        }

        static string Key(string name)
        {
            string n = (name ?? "").Trim();
            if (n.StartsWith("ال")) n = n.Substring(2);
            return n.Length > 4 ? n.Substring(0, 4) : n;
        }

        public static void Normalize(AppData d)
        {
            int old = d.Version;
            if (d.Subs == null) d.Subs = new List<Subscription>();
            if (d.History == null) d.History = new List<Payment>();
            if (d.Settings == null) d.Settings = new Settings();
            if (d.Groups == null) d.Groups = new List<Group>();
            if (d.Groups.Count == 0)
            {
                int pi = 0;
                foreach (var n in new[] { "التليفون", "نمشي", "السيرفرات" })
                    d.Groups.Add(new Group { Name = n, ColorArgb = Pal.Colors[pi++], DefaultCycle = n == "التليفون" ? "d28" : "" });
            }
            foreach (var g in d.Groups)
            {
                if (string.IsNullOrEmpty(g.Id)) g.Id = Guid.NewGuid().ToString("N");
                if (g.Name == null) g.Name = "";
                if (g.DefaultCycle == null) g.DefaultCycle = "";
                if (old < 3)
                {
                    int i = Array.IndexOf(Pal.OldV2, g.ColorArgb);
                    if (i >= 0) g.ColorArgb = Pal.Colors[i];
                    if (g.ParentId == null && g.DefaultCycle == "" && Key(g.Name) == Key("تليفون")) g.DefaultCycle = "d28";
                }
            }
            foreach (var g in d.Groups)
            {
                if (string.IsNullOrEmpty(g.ParentId)) { g.ParentId = null; continue; }
                var p = d.Groups.FirstOrDefault(x => x.Id == g.ParentId);
                if (p == null || p == g) { g.ParentId = null; continue; }
                if (p.ParentId != null) g.ParentId = p.ParentId == g.Id ? null : p.ParentId;   // keep two levels only
            }
            foreach (var g in d.Groups)   // a parent must be top level
                if (g.ParentId != null)
                {
                    var p = d.Groups.FirstOrDefault(x => x.Id == g.ParentId);
                    if (p == null || p.ParentId != null) g.ParentId = null;
                }
            foreach (var s in d.Subs)
            {
                if (s.Reminders == null) s.Reminders = new List<int>();
                if (s.Fired == null) s.Fired = new List<string>();
                if (string.IsNullOrEmpty(s.Id)) s.Id = Guid.NewGuid().ToString("N");
                if (string.IsNullOrEmpty(s.Recurrence) || Array.IndexOf(D.RecCodes, s.Recurrence) < 0) s.Recurrence = "monthly";
                if (s.Recurrence == "days" && s.CycleDays < 1) s.CycleDays = 28;
                if (s.CycleDays < 1) s.CycleDays = 28;
                if (s.Name == null) s.Name = "";
                if (s.Category == null) s.Category = "";
                if (s.Notes == null) s.Notes = "";
                s.Currency = D.NormCurrency(s.Currency);
                if (s.Recurrence == "once") s.AutoRenew = false;
                if (string.IsNullOrEmpty(s.GroupId) || !d.Groups.Any(g => g.Id == s.GroupId))
                {
                    string cat = s.Category.Trim();
                    Group g = null;
                    if (cat != "")
                    {
                        g = d.Groups.FirstOrDefault(x => x.Name == cat) ?? d.Groups.FirstOrDefault(x => Key(x.Name) == Key(cat));
                        if (g == null) { g = new Group { Name = cat, ColorArgb = Pal.Colors[d.Groups.Count % Pal.Colors.Length] }; d.Groups.Add(g); }
                    }
                    else
                    {
                        g = d.Groups.FirstOrDefault(x => x.Name == "عام");
                        if (g == null) { g = new Group { Name = "عام", ColorArgb = Pal.Colors[7] }; d.Groups.Add(g); }
                    }
                    s.GroupId = g.Id;
                }
            }
            foreach (var p in d.History) p.Currency = D.NormCurrency(p.Currency);
            d.Version = CurrentVersion;
        }

        // -------- group helpers
        public static Group G(string id) { return id == null ? null : Data.Groups.FirstOrDefault(g => g.Id == id); }
        public static List<Group> Tops() { return Data.Groups.Where(g => g.ParentId == null).ToList(); }
        public static List<Group> Kids(string id) { return Data.Groups.Where(g => g.ParentId == id).ToList(); }
        public static Group Top(Group g) { if (g == null || g.ParentId == null) return g; return G(g.ParentId) ?? g; }
        public static int ColorOf(Group g) { var t = Top(g); return t != null ? t.ColorArgb : Pal.Colors[7]; }
        public static string PathOf(Group g)
        {
            if (g == null) return "";
            var p = g.ParentId != null ? G(g.ParentId) : null;
            return p != null ? p.Name + " › " + g.Name : g.Name;
        }
        public static Group GroupOf(Subscription s) { return G(s.GroupId); }
        public static List<string> GroupIdsDeep(Group g)
        {
            var ids = new List<string> { g.Id };
            ids.AddRange(Kids(g.Id).Select(k => k.Id));
            return ids;
        }
        public static List<Subscription> SubsIn(Group g, bool deep)
        {
            if (g == null) return new List<Subscription>();
            var ids = deep ? GroupIdsDeep(g) : new List<string> { g.Id };
            return Data.Subs.Where(s => s.Active && ids.Contains(s.GroupId)).ToList();
        }
        public static string DefaultCycleFor(string gid)
        {
            var t = Top(G(gid));
            return t != null ? (t.DefaultCycle ?? "") : "";
        }

        public static void Save()
        {
            var js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            string json = js.Serialize(Data);
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, FilePath + ".bak");
            else File.Move(tmp, FilePath);
        }
    }

    // ===================================================================== Sound
    static class Sound
    {
        static SoundPlayer player;
        static DispatcherTimer stopTimer;

        public static string DefaultSound()
        {
            string media = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media");
            string[] names = { "Alarm01.wav", "Windows Notify Calendar.wav", "Windows Notify System Generic.wav", "chimes.wav", "notify.wav" };
            foreach (var n in names)
            {
                string p = Path.Combine(media, n);
                if (File.Exists(p)) return p;
            }
            return null;
        }

        public static void Play(bool forAlert)
        {
            string p = Store.Data.Settings.Sound;
            if (string.IsNullOrEmpty(p) || !File.Exists(p)) p = DefaultSound();
            PlayFile(p, forAlert && Store.Data.Settings.RepeatSound);
        }

        public static void PlayFile(string path, bool loop)
        {
            Stop();
            if (path == null || !File.Exists(path)) { SystemSounds.Exclamation.Play(); return; }
            try
            {
                player = new SoundPlayer(path);
                if (loop)
                {
                    player.PlayLooping();
                    stopTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
                    stopTimer.Tick += (a, e) => Stop();
                    stopTimer.Start();
                }
                else player.Play();
            }
            catch { SystemSounds.Exclamation.Play(); }
        }

        public static void Stop()
        {
            if (stopTimer != null) { stopTimer.Stop(); stopTimer = null; }
            if (player != null) { try { player.Stop(); player.Dispose(); } catch { } player = null; }
        }
    }

    // ===================================================================== Icon (GDI+)
    static class IconMaker
    {
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

        public static SD.Bitmap Draw(int s)
        {
            var bmp = new SD.Bitmap(s, s, SDI.PixelFormat.Format32bppArgb);
            using (var g = SD.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SD2.SmoothingMode.AntiAlias;
                g.PixelOffsetMode = SD2.PixelOffsetMode.HighQuality;
                g.Clear(SD.Color.Transparent);
                float pad = s * 0.04f;
                var r = new SD.RectangleF(pad, pad, s - 2 * pad, s - 2 * pad);
                using (var path = new SD2.GraphicsPath())
                {
                    float rad = s * 0.22f, d = rad * 2;
                    path.AddArc(r.X, r.Y, d, d, 180, 90);
                    path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                    path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                    path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                    path.CloseFigure();
                    using (var br = new SD2.LinearGradientBrush(r, SD.Color.FromArgb(59, 130, 246), SD.Color.FromArgb(29, 78, 216), 90f))
                        g.FillPath(br, path);
                }
                float cx = s * 0.5f, cy = s * 0.54f, R = s * 0.30f;
                g.FillEllipse(SD.Brushes.White, cx - R, cy - R, 2 * R, 2 * R);
                using (var pen = new SD.Pen(SD.Color.FromArgb(30, 58, 138), Math.Max(1.3f, s * 0.075f)))
                {
                    pen.StartCap = SD2.LineCap.Round; pen.EndCap = SD2.LineCap.Round;
                    g.DrawLine(pen, cx, cy, cx, cy - R * 0.62f);
                    g.DrawLine(pen, cx, cy, cx + R * 0.48f, cy + R * 0.12f);
                }
                float bR = s * 0.15f, bx = s * 0.78f, by = s * 0.22f, ring = Math.Max(1f, s * 0.045f);
                g.FillEllipse(SD.Brushes.White, bx - bR - ring, by - bR - ring, 2 * (bR + ring), 2 * (bR + ring));
                using (var red = new SD.SolidBrush(SD.Color.FromArgb(239, 68, 68)))
                    g.FillEllipse(red, bx - bR, by - bR, 2 * bR, 2 * bR);
            }
            return bmp;
        }

        public static SD.Icon Make(int s)
        {
            using (var b = Draw(s))
            {
                IntPtr h = b.GetHicon();
                SD.Icon ic = (SD.Icon)SD.Icon.FromHandle(h).Clone();
                DestroyIcon(h);
                return ic;
            }
        }

        public static byte[] Png(int s)
        {
            using (var b = Draw(s))
            using (var ms = new MemoryStream()) { b.Save(ms, SDI.ImageFormat.Png); return ms.ToArray(); }
        }

        public static void WriteIco(string path)
        {
            int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
            var pngs = sizes.Select(sz => Png(sz)).ToList();
            using (var fs = File.Create(path))
            using (var w = new BinaryWriter(fs))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    byte dim = (byte)(sizes[i] >= 256 ? 0 : sizes[i]);
                    w.Write(dim); w.Write(dim); w.Write((byte)0); w.Write((byte)0);
                    w.Write((short)1); w.Write((short)32);
                    w.Write(pngs[i].Length); w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (var p in pngs) w.Write(p);
            }
        }
    }

    // ===================================================================== Install / update / autostart
    static class Installer
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "PaymentReminder";
        const string ShortcutName = "مواعيد الدفع.lnk";

        public static string SelfPath { get { return Process.GetCurrentProcess().MainModule.FileName; } }
        public static string InstallDir
        {
            get { return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"), "PaymentReminder"); }
        }
        public static string InstalledExe { get { return Path.Combine(InstallDir, "PaymentReminder.exe"); } }

        public static bool IsInstalledCopy()
        {
            try { return string.Equals(Path.GetFullPath(SelfPath), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }

        public static bool SameAsInstalled()
        {
            try
            {
                byte[] a = File.ReadAllBytes(SelfPath), b = File.ReadAllBytes(InstalledExe);
                return a.Length == b.Length && a.SequenceEqual(b);
            }
            catch { return false; }
        }

        public static void Install()
        {
            Directory.CreateDirectory(InstallDir);
            File.Copy(SelfPath, InstalledExe, true);
            CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), ShortcutName), InstalledExe);
            CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), ShortcutName), InstalledExe);
            SetAutoStart(true, InstalledExe);
        }

        // Close the running installed copy (if any), then replace it with this exe.
        public static bool UpdateInstalled(string exitEventName)
        {
            try { using (var ev = EventWaitHandle.OpenExisting(exitEventName)) ev.Set(); } catch { }
            for (int i = 0; i < 50; i++)
            {
                try { File.Copy(SelfPath, InstalledExe, true); return true; }
                catch (IOException) { Thread.Sleep(300); }
                catch (UnauthorizedAccessException) { Thread.Sleep(300); }
            }
            return false;
        }

        public static void SetAutoStart(bool on, string exe)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) k.SetValue(RunName, "\"" + exe + "\" --tray");
                else if (k.GetValue(RunName) != null) k.DeleteValue(RunName, false);
            }
        }

        // If auto-start is on but points at another (old/missing) exe, point it at this installed copy.
        public static void RepairAutoStart()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    var v = k.GetValue(RunName) as string;
                    if (v == null) return;
                    if (v.IndexOf(InstalledExe, StringComparison.OrdinalIgnoreCase) < 0)
                        k.SetValue(RunName, "\"" + InstalledExe + "\" --tray");
                    Store.Data.Settings.AutoStart = true;
                }
            }
            catch { }
        }

        static void CreateShortcut(string lnk, string target)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object sh = Activator.CreateInstance(t);
            object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
            Type st = sc.GetType();
            st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
            st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(target) });
            st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
            st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "مواعيد الدفع" });
            st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
        }
    }
}
