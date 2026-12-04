// Pages: home, group, add/edit, settings, history
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using IO = System.IO;

namespace PaymentReminder
{
    // ===================================================================== Base page
    abstract class PageBase : Grid
    {
        public string NavKey = "";
        protected readonly ScrollViewer Scroll;
        protected readonly StackPanel Body;
        protected bool Animate;
        int stagger;

        protected PageBase(double maxWidth)
        {
            Scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
            Body = new StackPanel { Margin = new Thickness(38, 30, 38, 60) };
            if (maxWidth > 0)
            {
                Body.HorizontalAlignment = HorizontalAlignment.Left;
                Scroll.SizeChanged += (a, e) => Body.Width = Math.Max(200, Math.Min(Scroll.ActualWidth - 10, maxWidth + 76) - 76);
            }
            Scroll.Content = Body;
            Children.Add(Scroll);
        }
        public virtual void Render(bool animate)
        {
            Animate = animate;
            stagger = 0;
            Body.Children.Clear();
            Build();
        }
        protected abstract void Build();
        public void ScrollTop() { Scroll.ScrollToTop(); }
        public void ScrollTo(double y) { Scroll.ScrollToVerticalOffset(y); }
        public virtual bool AutoRefresh { get { return true; } }

        protected T In<T>(T e) where T : UIElement { return In(e, 70); }
        protected T In<T>(T e, double step) where T : UIElement
        {
            if (Animate) Anim.FadeUp(e, Math.Min(stagger, 10) * step);
            stagger++;
            return e;
        }
        protected void Add(UIElement e) { Body.Children.Add(e); }

        protected static Grid Header(string pre, string title, string sub, params UIElement[] actions)
        {
            var g = U.Cols("*", "auto");
            g.Margin = new Thickness(0, 0, 0, 26);
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
            if (pre != null) left.Children.Add(U.T(pre, 14, Th.Muted2));
            var h = U.T(title, 30, Th.Text, FontWeights.Bold);
            h.TextWrapping = TextWrapping.Wrap;
            left.Children.Add(U.M(h, 0, pre != null ? 4 : 0, 0, 0));
            if (sub != null) left.Children.Add(U.M(U.T(sub, 14, Th.Muted), 0, 4, 0, 0));
            U.At(g, left, 0);
            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
            foreach (var a in actions) { ((FrameworkElement)a).Margin = new Thickness(10, 0, 0, 0); right.Children.Add(a); }
            U.At(g, right, 1);
            return g;
        }

        protected static WrapPanel Crumbs(string current, Group parent)
        {
            var w = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            w.Children.Add(U.Link(L.T("الرئيسية", "Home"), () => Ctl.I.Main.GoHome()));
            if (parent != null)
            {
                w.Children.Add(U.M(U.T("›", 13.5, Th.Muted2), 8, 0, 8, 0));
                string pid = parent.Id;
                w.Children.Add(U.Link(parent.Name, () => Ctl.I.OpenGroup(pid)));
            }
            w.Children.Add(U.M(U.T("›", 13.5, Th.Muted2), 8, 0, 8, 0));
            w.Children.Add(U.T(current, 13.5, Th.Muted2));
            return w;
        }

        protected static Border Empty(string text)
        {
            var t = U.T(text, 14.5, Th.Muted2);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.TextWrapping = TextWrapping.Wrap;
            return U.Dashed(t, 16);
        }

        protected static TextBlock Section(string text)
        {
            return U.M(U.T(text, 19, Th.Text, FontWeights.Bold), 0, 0, 0, 14);
        }
    }

    // ===================================================================== Cards shared by pages
    static class Cards
    {
        public static Border Sub(Subscription s, DateTime now, bool showPath, bool animate)
        {
            var card = U.Card(16, new Thickness(20, 18, 20, 14), true);
            card.Margin = new Thickness(0, 0, 0, 12);
            string color = D.StatusHex(s, now);
            DateTime due = s.Due;

            var top = U.Cols("*", "auto", "auto");
            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(U.Ell(U.T(s.Name, 17, Th.Text, FontWeights.SemiBold)));
            var chips = new WrapPanel { Margin = new Thickness(0, 7, 0, 0) };
            chips.Children.Add(U.Chip(D.CycleName(s), Th.Chip, Th.ChipText));
            if (s.AutoRenew) chips.Children.Add(U.Chip(L.T("بيتجدد تلقائي", "Auto-renews"), Th.AutoChip, Th.Auto));
            if (showPath) chips.Children.Add(U.M(U.T(Store.PathOf(Store.GroupOf(s)), 12, Th.Dim), 4, 3, 0, 0));
            info.Children.Add(chips);
            if (!string.IsNullOrWhiteSpace(s.Notes))
            {
                string first = s.Notes.Split('\n')[0].Trim();
                var n = U.Ell(U.T(first, 12.5, Th.Muted2));
                n.ToolTip = s.Notes;
                info.Children.Add(U.M(n, 0, 2, 0, 0));
            }
            U.At(top, info, 0);

            var money = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
            var mt = U.T(D.Money(s.Amount, s.Currency), 20, Th.Text, FontWeights.Bold);
            mt.HorizontalAlignment = HorizontalAlignment.Right;
            var st = U.T(D.ShortStatus(s, now), 13, color, FontWeights.SemiBold);
            st.HorizontalAlignment = HorizontalAlignment.Right;
            money.Children.Add(mt); money.Children.Add(st);
            U.At(top, money, 1);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 0, 0) };
            if (!s.AutoRenew)
            {
                var pay = U.GreenBtn(L.T("تم الدفع", "Paid"));
                pay.Margin = new Thickness(0, 0, 8, 0);
                pay.Click += () => Ctl.I.AskPay(s);
                actions.Children.Add(pay);
            }
            var ed = U.IconBtn(Ico.Edit, Th.Muted, 17, L.T("تعديل", "Edit"));
            ed.Click += () => Ctl.I.Edit(s);
            var del = U.IconBtn(Ico.Trash, Th.Muted, 17, L.T("حذف", "Delete"));
            del.Click += () => Ctl.I.DeleteSub(s);
            actions.Children.Add(ed); actions.Children.Add(del);
            U.At(top, actions, 2);

            var body = new StackPanel();
            body.Children.Add(top);
            if (s.Recurrence != "once") body.Children.Add(U.Bar(D.Progress(s, now), color, animate));
            var bottom = U.Cols("*", "auto");
            bottom.Margin = new Thickness(0, s.Recurrence != "once" ? 7 : 12, 0, 0);
            U.At(bottom, U.T(D.LeftText(s, now), 12, Th.Dim), 0);
            U.At(bottom, U.T(L.T("الميعاد: ", "Due: ") + D.DayMonth(due) + " • " + D.Time12(due), 12, Th.Dim), 1);
            body.Children.Add(bottom);
            card.Child = body;
            return card;
        }
    }

    // ===================================================================== Home
    class HomePage : PageBase
    {
        public HomePage() : base(0) { NavKey = "home"; }

        protected override void Build()
        {
            DateTime now = DateTime.Now;
            var subs = Store.Data.Subs.Where(x => x.Active).ToList();
            int soon = subs.Count(s => s.Due <= now.AddDays(7));
            var add = U.Primary(L.T("+ اشتراك جديد", "+ New subscription"));
            add.Click += () => Ctl.I.AddNew(null);
            string h = soon == 0 ? L.T("أهلاً بيك، مفيش مواعيد الأسبوع ده", "Welcome! Nothing due this week") : L.T("أهلاً بيك، عندك ", "Welcome! You have ") + D.DatesText(soon) + L.T(" الأسبوع ده", " this week");
            Add(Header(D.Pretty(now), h, null, add));

            var manual = subs.Where(s => !s.AutoRenew).ToList();
            int week = manual.Count(s => s.Due > now && s.Due <= now.AddDays(7));
            int late = manual.Count(s => s.Due <= now);
            int auto = subs.Count(s => s.AutoRenew);
            var totals = D.Totals(subs);

            var grid = new UniformGrid { Columns = 4, Margin = new Thickness(-8, 0, -8, 30) };
            grid.Children.Add(Stat(L.T("الالتزامات الشهرية", "Monthly commitments"), totals.Count == 0 ? "0" : string.Join("\n", totals), Th.Text, L.T("تقريباً، لكل الاشتراكات المتكررة", "Approx., for all recurring items"), totals.Count > 1));
            grid.Children.Add(Stat(L.T("مستحق خلال أسبوع", "Due within a week"), week.ToString(), Th.Amber, week == 0 ? L.T("مفيش حاجة قريبة", "Nothing coming up") : L.T("محتاج تدفعهم قريب", "To pay soon"), false));
            grid.Children.Add(Stat(L.T("متأخر", "Overdue"), late.ToString(), late > 0 ? Th.Red : Th.Ok, late > 0 ? L.T("عدّى ميعادهم ولسه متدفعوش", "Past due and not paid yet") : L.T("كله متدفع في ميعاده", "Everything is paid on time"), false));
            grid.Children.Add(Stat(L.T("بيتجدد تلقائي", "Auto-renews"), auto.ToString(), Th.Auto, L.T("مش محتاج تعمل حاجة", "Nothing to do"), false));
            Add(grid);

            bool byGroup = Store.Data.Settings.HomeView != "date";
            var secRow = U.Cols("*", "auto");
            secRow.Margin = new Thickness(0, 0, 0, 14);
            var sec = U.T(L.T("اللي جاي قريب", "Coming up"), 19, Th.Text, FontWeights.Bold);
            sec.VerticalAlignment = VerticalAlignment.Center;
            U.At(secRow, sec, 0);
            if (subs.Count > 0) U.At(secRow, ViewSwitch(byGroup), 1);
            Add(secRow);

            if (subs.Count == 0) { Add(In(Empty(L.T("لسه مفيش اشتراكات. دوس \"+ اشتراك جديد\" وابدأ.", "No subscriptions yet. Click \"+ New subscription\" to start.")))); return; }
            if (!byGroup)
            {
                foreach (var s in subs.OrderBy(s => s.Due).Take(12)) Add(In(Row(s, now)));
                return;
            }

            // ---- by group: everything overdue or due in the next 14 days, one card per top-level group
            DateTime horizon = now.Date.AddDays(15);
            var near = subs.Where(s => s.Due < horizon).ToList();
            if (near.Count == 0) { Add(In(Empty(L.T("مفيش مواعيد في الأسبوعين الجايين.", "Nothing due in the next two weeks.")))); return; }
            var groups = near.GroupBy(s => Store.Top(Store.GroupOf(s)))
                             .OrderBy(g => g.Min(s => s.Due)).ToList();
            foreach (var grp in groups) Add(In(GroupBlock(grp.Key, grp.OrderBy(s => s.Due).ToList(), now)));
            Add(U.M(U.T(L.T("بيظهر هنا المتأخر واللي ميعاده خلال أسبوعين.", "Showing overdue items and anything due in the next two weeks."), 12.5, Th.Dim), 4, 2, 0, 0));
        }

        static readonly HashSet<string> Collapsed = new HashSet<string>();
        static readonly HashSet<string> Expanded = new HashSet<string>();

        FrameworkElement ViewSwitch(bool byGroup)
        {
            var wrap = new Border { Background = Th.B(Th.Input), BorderBrush = Th.B(Th.InputBorder), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(3) };
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var kv in new[] { new KeyValuePair<string, string>("group", L.T("حسب الجروب", "By group")), new KeyValuePair<string, string>("date", L.T("حسب التاريخ", "By date")) })
            {
                bool on = (kv.Key == "group") == byGroup;
                string key = kv.Key;
                var b = new Btn(U.T(kv.Value, 13, on ? "#FFFFFF" : Th.Muted, FontWeights.SemiBold), on ? Th.PillOn : null, on ? Th.PillOn : Th.NavHover)
                { Padding = new Thickness(12, 5, 12, 6), CornerRadius = new CornerRadius(8) };
                b.Click += () => { if (Store.Data.Settings.HomeView == key || (key == "group" && Store.Data.Settings.HomeView == null)) return; Store.Data.Settings.HomeView = key; Store.Save(); Render(false); };
                row.Children.Add(b);
            }
            wrap.Child = row;
            wrap.VerticalAlignment = VerticalAlignment.Center;
            return wrap;
        }

        static string SumText(IEnumerable<Subscription> list)
        {
            return string.Join(" + ", list.GroupBy(s => s.Currency).OrderByDescending(g => g.Count()).Select(g => D.Money(g.Sum(s => s.Amount), g.Key)));
        }

        Border GroupBlock(Group top, List<Subscription> items, DateTime now)
        {
            string gid = top != null ? top.Id : "";
            string color = Th.Hex(top != null ? Store.ColorOf(top) : Pal.Colors[7]);
            var card = U.Card(16, new Thickness(0), false);
            card.Margin = new Thickness(0, 0, 0, 14);
            card.ClipToBounds = true;
            var outer = new StackPanel();

            // header
            var head = U.Cols(34, "*", "auto", "auto");
            var chevIc = U.Icon(Ico.Chevron, 14, Th.Muted2, 2.5);
            var rot = new RotateTransform(Collapsed.Contains(gid) ? 90 : 0);
            chevIc.RenderTransform = rot; chevIc.RenderTransformOrigin = new Point(0.5, 0.5);
            chevIc.HorizontalAlignment = HorizontalAlignment.Center; chevIc.VerticalAlignment = VerticalAlignment.Center;
            U.At(head, chevIc, 0);
            var title = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            title.Children.Add(U.Row(U.M(U.Dot(color, 11), 0, 0, 10, 0), U.Ell(U.T(top != null ? top.Name : L.T("بدون جروب", "No group"), 17, Th.Text, FontWeights.Bold))));
            title.Children.Add(U.M(U.Ell(U.T(D.SubsText(items.Count) + " • " + SumText(items), 12.5, Th.Muted2)), 21, 3, 0, 0));
            U.At(head, title, 1);
            int late = items.Count(s => !s.AutoRenew && s.Due <= now);
            int soon = items.Count(s => !s.AutoRenew && s.Due > now && s.Due <= now.AddDays(3));
            var badges = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (late > 0) badges.Children.Add(Pill(late + " " + L.T("متأخر", "overdue"), Th.Red));
            if (soon > 0) badges.Children.Add(Pill(soon + " " + L.T("خلال 3 أيام", "in 3 days"), Th.Orange));
            U.At(head, badges, 2);
            var open = U.Link(L.T("فتح الجروب", "Open group"), () => { if (gid != "") Ctl.I.OpenGroup(gid); });
            open.VerticalAlignment = VerticalAlignment.Center; open.Margin = new Thickness(14, 0, 4, 0);
            U.At(head, open, 3);
            var headBtn = new Btn(head, Th.Alpha(color, 0x14), Th.Alpha(color, 0x22)) { Padding = new Thickness(10, 13, 18, 13), CornerRadius = new CornerRadius(0) };
            outer.Children.Add(headBtn);
            outer.Children.Add(new Border { Height = 1, Background = Th.B(Th.CardBorder) });

            // body: items directly in the group first, then each sub-group under its own small heading
            var body = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
            var parts = items.GroupBy(s => s.GroupId)
                .Select(g => new { Gid = g.Key, Items = g.ToList() })
                .OrderBy(x => x.Gid == gid ? 0 : 1).ThenBy(x => x.Items.Min(s => s.Due)).ToList();
            bool multi = parts.Count > 1 || (parts.Count == 1 && parts[0].Gid != gid);
            foreach (var part in parts)
            {
                if (multi)
                {
                    var sg = Store.G(part.Gid);
                    string label = part.Gid == gid || sg == null ? L.T("في الجروب نفسه", "Directly in this group") : sg.Name;
                    var lab = U.Row(U.T(label, 13, Th.SoftText, FontWeights.SemiBold), U.M(U.T("  " + part.Items.Count + "  •  " + SumText(part.Items), 12, Th.Dim), 4, 0, 0, 0));
                    var labB = new Border { Padding = new Thickness(22, 12, 22, 4), Child = lab };
                    if (sg != null && part.Gid != gid)
                    {
                        string sid = sg.Id;
                        labB.Cursor = Cursors.Hand; labB.Background = Brushes.Transparent;
                        labB.MouseLeftButtonUp += (a, e) => Ctl.I.OpenGroup(sid);
                        labB.ToolTip = L.T("فتح ", "Open ") + sg.Name;
                    }
                    body.Children.Add(labB);
                }
                string pk = gid + "/" + part.Gid;
                int limit = Expanded.Contains(pk) ? int.MaxValue : 4;
                for (int i = 0; i < part.Items.Count && i < limit; i++) body.Children.Add(Line(part.Items[i], now, i > 0));
                if (part.Items.Count > limit)
                {
                    var rest = part.Items.Skip(limit).ToList();
                    var more = U.Link(L.T("+ عرض ", "+ Show ") + rest.Count + L.T(" كمان", " more"), null);
                    var moreB = new Border { Padding = new Thickness(80, 6, 18, 8), Child = more };
                    var holder = body;
                    U.LinkClick(more, () =>
                    {
                        Expanded.Add(pk);
                        int at = holder.Children.IndexOf(moreB);
                        holder.Children.RemoveAt(at);
                        foreach (var x in rest) { var ln = Line(x, now, true); holder.Children.Insert(at++, ln); Anim.FadeUp(ln, 0); }
                    });
                    body.Children.Add(moreB);
                }
            }
            if (Collapsed.Contains(gid)) body.Visibility = Visibility.Collapsed;
            outer.Children.Add(body);

            headBtn.Click += () =>
            {
                bool col = !Collapsed.Contains(gid);
                if (col) Collapsed.Add(gid); else Collapsed.Remove(gid);
                Anim.To(rot, RotateTransform.AngleProperty, col ? 90 : 0, 220);
                body.Visibility = col ? Visibility.Collapsed : Visibility.Visible;
                if (!col) Anim.FadeUp(body, 0);
            };
            card.Child = outer;
            return card;
        }

        static Border Pill(string text, string color)
        {
            return new Border { Background = Th.B(Th.Alpha(color, 0x22)), CornerRadius = new CornerRadius(99), Padding = new Thickness(10, 3, 10, 4), Margin = new Thickness(8, 0, 0, 0), Child = U.T(text, 12, color, FontWeights.SemiBold), VerticalAlignment = VerticalAlignment.Center };
        }

        // compact row used inside a group card
        FrameworkElement Line(Subscription s, DateTime now, bool divider)
        {
            DateTime due = s.Due;
            var g = U.Cols(48, "*", 130, 128, 96);
            var day = U.T(due.Day.ToString(), 16, Th.Text, FontWeights.Bold); day.HorizontalAlignment = HorizontalAlignment.Center;
            var mon = U.T(D.MonthShort(due.Month), 10.5, Th.Muted); mon.HorizontalAlignment = HorizontalAlignment.Center;
            var badge = new Border { Background = Th.B(Th.Badge), CornerRadius = new CornerRadius(9), Padding = new Thickness(0, 3, 0, 4), Child = U.Col(day, mon), VerticalAlignment = VerticalAlignment.Center };
            U.At(g, badge, 0);
            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 10, 0) };
            info.Children.Add(U.Ell(U.T(s.Name, 14.5, Th.Text, FontWeights.SemiBold)));
            string sub2 = D.CycleName(s) + (s.AutoRenew ? " • " + L.T("بيتجدد تلقائي", "Auto-renews") : "");
            if (!string.IsNullOrWhiteSpace(s.Notes)) sub2 += " • " + s.Notes.Split('\n')[0].Trim();
            info.Children.Add(U.M(U.Ell(U.T(sub2, 12, Th.Dim)), 0, 1, 0, 0));
            U.At(g, info, 1);
            var m = U.T(D.Money(s.Amount, s.Currency), 14.5, Th.Text, FontWeights.Bold);
            m.VerticalAlignment = VerticalAlignment.Center; m.HorizontalAlignment = HorizontalAlignment.Right; m.Margin = new Thickness(0, 0, 14, 0);
            U.At(g, m, 2);
            string color = D.StatusHex(s, now);
            var chipT = U.T(D.ShortStatus(s, now), 12.5, color, FontWeights.SemiBold);
            chipT.HorizontalAlignment = HorizontalAlignment.Center;
            var chip = new Border { Background = Th.B(Th.Alpha(color, 0x22)), CornerRadius = new CornerRadius(99), Padding = new Thickness(8, 4, 8, 5), Child = chipT, VerticalAlignment = VerticalAlignment.Center };
            U.At(g, chip, 3);
            if (!s.AutoRenew)
            {
                var pay = U.GreenBtn(L.T("تم الدفع", "Paid"));
                pay.Padding = new Thickness(12, 7, 12, 7);
                pay.Margin = new Thickness(10, 0, 0, 0);
                pay.VerticalAlignment = VerticalAlignment.Center;
                pay.Click += () => Ctl.I.AskPay(s);
                U.At(g, pay, 4);
            }
            var row = new Btn(g, null, Th.NavHover) { Padding = new Thickness(18, 8, 18, 8), CornerRadius = new CornerRadius(0), ToolTip = L.T("تعديل", "Edit") };
            row.Click += () => Ctl.I.Edit(s);
            if (!divider) return row;
            var wrap = new StackPanel();
            wrap.Children.Add(new Border { Height = 1, Background = Th.B("#18223A"), Margin = new Thickness(80, 0, 18, 0) });
            wrap.Children.Add(row);
            return wrap;
        }

        Border Stat(string label, string value, string color, string sub, bool small)
        {
            var c = U.Card(16, new Thickness(20, 18, 20, 18), true);
            c.Margin = new Thickness(8, 0, 8, 0);
            var sp = new StackPanel();
            sp.Children.Add(U.T(label, 13, Th.Muted));
            var v = U.T(value, small ? 19 : 30, color, FontWeights.Bold);
            v.Margin = new Thickness(0, 6, 0, 2);
            v.LineHeight = small ? 27 : 40;
            sp.Children.Add(v);
            sp.Children.Add(U.Ell(U.T(sub, 12.5, Th.Dim)));
            c.Child = sp;
            return In(c, 80);
        }

        Border Row(Subscription s, DateTime now)
        {
            var card = U.Card(14, new Thickness(14, 12, 16, 12), true);
            card.Margin = new Thickness(0, 0, 0, 10);
            card.Cursor = Cursors.Hand;
            var g = U.Cols(54, "*", "auto", "auto", "auto");
            DateTime due = s.Due;
            var badge = new Border { Background = Th.B(Th.Badge), CornerRadius = new CornerRadius(11), Padding = new Thickness(0, 5, 0, 6) };
            var day = U.T(due.Day.ToString(), 20, Th.Text, FontWeights.Bold); day.HorizontalAlignment = HorizontalAlignment.Center;
            var mon = U.T(D.MonthShort(due.Month), 11, Th.Muted); mon.HorizontalAlignment = HorizontalAlignment.Center;
            badge.Child = U.Col(day, mon);
            U.At(g, badge, 0);

            var grp = Store.GroupOf(s);
            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
            info.Children.Add(U.Ell(U.T(s.Name, 15.5, Th.Text, FontWeights.SemiBold)));
            var line = new TextBlock { FontSize = 12.5, Foreground = Th.B(Th.Muted2), Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            line.Inlines.Add(new System.Windows.Documents.Run("● ") { Foreground = Th.B(Th.Hex(Store.ColorOf(grp))) });
            line.Inlines.Add(new System.Windows.Documents.Run(Store.PathOf(grp) + " • " + D.CycleName(s)));
            info.Children.Add(line);
            U.At(g, info, 1);

            var m = U.T(D.Money(s.Amount, s.Currency), 15, Th.Text, FontWeights.Bold);
            m.VerticalAlignment = VerticalAlignment.Center; m.Margin = new Thickness(16, 0, 0, 0);
            U.At(g, m, 2);

            string color = D.StatusHex(s, now);
            var chipT = U.T(D.ShortStatus(s, now), 13, color, FontWeights.SemiBold);
            chipT.HorizontalAlignment = HorizontalAlignment.Center;
            var chip = new Border { Background = Th.B(Th.Alpha(color, 0x22)), CornerRadius = new CornerRadius(99), Padding = new Thickness(12, 5, 12, 6), MinWidth = 120, Child = chipT, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
            U.At(g, chip, 3);

            if (!s.AutoRenew && due <= now.AddDays(7))
            {
                var pay = U.GreenBtn(L.T("تم الدفع", "Paid"));
                pay.Padding = new Thickness(14, 8, 14, 8);
                pay.Margin = new Thickness(12, 0, 0, 0);
                pay.VerticalAlignment = VerticalAlignment.Center;
                pay.Click += () => Ctl.I.AskPay(s);
                U.At(g, pay, 4);
            }
            card.Child = g;
            string gid = s.GroupId;
            card.MouseLeftButtonUp += (a, e) => Ctl.I.OpenGroup(gid);
            return card;
        }
    }

    // ===================================================================== Group
    class GroupPage : PageBase
    {
        public readonly string Gid;
        public GroupPage(string gid) : base(0) { Gid = gid; NavKey = gid; }

        protected override void Build()
        {
            var g = Store.G(Gid);
            if (g == null) { Add(Empty(L.T("الجروب ده مبقاش موجود.", "This group no longer exists."))); return; }
            DateTime now = DateTime.Now;
            var parent = g.ParentId != null ? Store.G(g.ParentId) : null;
            Add(Crumbs(g.Name, parent));

            var deep = Store.SubsIn(g, true);
            string color = Th.Hex(Store.ColorOf(g));
            var head = U.Cols("*", "auto");
            head.Margin = new Thickness(0, 0, 0, 24);
            var tile = new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(14), Background = Th.B(color), Opacity = 0.9, VerticalAlignment = VerticalAlignment.Center };
            var tt = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            tt.Children.Add(U.T(g.Name, 28, Th.Text, FontWeights.Bold));
            string stats = D.SubsText(deep.Count);
            var totals = D.Totals(deep);
            if (totals.Count > 0) stats += " • " + string.Join(" + ", totals) + L.T(" / شهرياً", " / month");
            if (g.DefaultCycle == "d28") stats += L.T(" • الجديد هنا كل 28 يوم", " • new items: every 28 days");
            tt.Children.Add(U.T(stats, 14, Th.Muted));
            U.At(head, U.Row(tile, tt), 0);
            var add = U.Primary(L.T("+ اشتراك هنا", "+ Add here"));
            add.Click += () => Ctl.I.AddNew(Gid);
            var edit = U.Ghost(L.T("تعديل", "Edit"), Ico.Edit);
            edit.Click += () => Ctl.I.EditGroup(g);
            var del = U.DangerGhost(L.T("حذف", "Delete"), Ico.Trash);
            del.Click += () => Ctl.I.DeleteGroup(g);
            edit.Margin = new Thickness(0, 0, 8, 0); del.Margin = new Thickness(0, 0, 10, 0);
            var acts = U.Row(edit, del, add);
            acts.VerticalAlignment = VerticalAlignment.Center;
            U.At(head, acts, 1);
            Add(head);

            if (g.ParentId == null)
            {
                var kids = Store.Kids(g.Id);
                if (kids.Count > 0) Add(U.M(U.T(L.T("الجروبات الفرعية", "Sub-groups"), 14, Th.Muted2, FontWeights.SemiBold), 0, 0, 0, 10));
                var wp = new WrapPanel { Margin = new Thickness(0, 0, 0, 22) };
                foreach (var k in kids)
                {
                    var ks = Store.SubsIn(k, false);
                    var c = U.Card(14, new Thickness(18, 16, 18, 16), true);
                    c.Width = 230; c.Margin = new Thickness(0, 0, 14, 14); c.Cursor = Cursors.Hand;
                    var kt = string.Join(" + ", D.Totals(ks));
                    c.Child = U.Col(U.Ell(U.T(k.Name, 15.5, Th.Text, FontWeights.SemiBold)),
                                    U.M(U.Ell(U.T(D.SubsText(ks.Count) + (kt != "" ? " • " + kt : ""), 13, Th.Muted2)), 0, 4, 0, 0));
                    string kid = k.Id;
                    c.MouseLeftButtonUp += (a, e) => Ctl.I.OpenGroup(kid);
                    wp.Children.Add(In(c));
                }
                var addKidText = U.Row(U.Icon(Ico.Plus, 15, Th.AccentText, 2.2), U.M(U.T(L.T("جروب فرعي جوّه ", "Sub-group in ") + g.Name, 14, Th.AccentText), 8, 0, 0, 0));
                var addKid = new Btn(addKidText, null, Th.NavHover) { Padding = new Thickness(18, 0, 18, 0), CornerRadius = new CornerRadius(14), BorderBrush = Th.B(Th.ModalBorder), BorderThickness = new Thickness(1), Height = kids.Count > 0 ? 74 : 48, Margin = new Thickness(0, 0, 14, 14) };
                addKidText.VerticalAlignment = VerticalAlignment.Center;
                addKid.Click += () => Ctl.I.AddGroup(Gid);
                wp.Children.Add(In(addKid));
                Add(wp);
            }

            var list = (g.ParentId == null ? deep : Store.SubsIn(g, false)).OrderBy(s => s.Due).ToList();
            Add(Section(L.T("الاشتراكات", "Subscriptions")));
            if (list.Count == 0) Add(In(Empty(L.T("مفيش اشتراكات هنا لسه.", "No subscriptions here yet."))));
            foreach (var s in list) Add(In(Cards.Sub(s, now, s.GroupId != g.Id, Animate)));
        }
    }

    // ===================================================================== Add / edit
    class EditPage : PageBase
    {
        public readonly Subscription S;
        readonly bool IsNew;
        bool built, cycleTouched;
        TextBox tName, tAmount, tDays, tTime, tNotes;
        Dropdown dGroup;
        PillGroup pCur, pCyc, pRem;
        ToggleRow tgAuto;
        DateField fDate;
        TextBlock hint;
        FrameworkElement daysBox;

        public EditPage(Subscription s, bool isNew) : base(720)
        {
            S = s; IsNew = isNew; NavKey = "edit";
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var footer = new Border { Background = Th.B(Th.Bg), BorderBrush = Th.B(Th.SideBorder), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(38, 14, 38, 14) };
            var fg = U.Cols("auto", "auto", "*", "auto");
            var save = U.Primary(L.T("حفظ", "Save"));
            save.Padding = new Thickness(34, 12, 34, 12);
            save.Click += Save;
            var cancel = U.Ghost(L.T("إلغاء", "Cancel"));
            cancel.Margin = new Thickness(10, 0, 0, 0);
            cancel.Click += () => Ctl.I.Main.Back();
            U.At(fg, save, 0); U.At(fg, cancel, 1);
            if (!isNew)
            {
                var del = U.DangerGhost(L.T("حذف الاشتراك", "Delete subscription"), Ico.Trash);
                del.Click += () => Ctl.I.DeleteSub(S);
                U.At(fg, del, 3);
            }
            fg.HorizontalAlignment = HorizontalAlignment.Left;
            SizeChanged += (a, e) => fg.Width = Math.Max(200, Math.Min(ActualWidth - 86, 720));
            footer.Child = fg;
            Grid.SetRow(footer, 1);
            Children.Add(footer);
        }
        public override bool AutoRefresh { get { return false; } }
        public override void Render(bool animate)
        {
            if (built) return;
            built = true;
            base.Render(animate);
        }

        static StackPanel Field(string label, UIElement e)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 22) };
            sp.Children.Add(U.Label(label));
            sp.Children.Add(e);
            return sp;
        }

        static KeyValuePair<string, string>[] Cycles { get { return new[] {
            new KeyValuePair<string, string>("monthly", L.T("شهري", "Monthly")),
            new KeyValuePair<string, string>("d28", L.T("كل 28 يوم", "Every 28 days")),
            new KeyValuePair<string, string>("yearly", L.T("سنوي", "Yearly")),
            new KeyValuePair<string, string>("days", L.T("كل X يوم", "Every X days")),
            new KeyValuePair<string, string>("weekly", L.T("أسبوعي", "Weekly")),
            new KeyValuePair<string, string>("quarterly", L.T("كل 3 شهور", "Every 3 months")),
            new KeyValuePair<string, string>("semiannual", L.T("كل 6 شهور", "Every 6 months")),
            new KeyValuePair<string, string>("once", L.T("مرة واحدة", "One time")),
        }; } }

        protected override void Build()
        {
            var g = Store.GroupOf(S);
            string title = IsNew ? L.T("اشتراك جديد", "New subscription") : L.T("تعديل: ", "Edit: ") + S.Name;
            Add(Crumbs(IsNew ? L.T("اشتراك جديد", "New subscription") : L.T("تعديل", "Edit"), null));
            var h = U.T(title, 28, Th.Text, FontWeights.Bold);
            h.TextTrimming = TextTrimming.CharacterEllipsis;
            Add(U.M(h, 0, 0, 0, 22));

            var card = U.Card(18, new Thickness(26, 26, 26, 6), false);
            var body = new StackPanel();
            card.Child = body;

            tName = U.Input(S.Name);
            body.Children.Add(Field(L.T("الاسم", "Name"), tName));

            var opts = new List<KeyValuePair<string, string>>();
            foreach (var t in Store.Tops())
            {
                opts.Add(new KeyValuePair<string, string>(t.Id, t.Name));
                foreach (var k in Store.Kids(t.Id)) opts.Add(new KeyValuePair<string, string>(k.Id, "      " + t.Name + " › " + k.Name));
            }
            dGroup = new Dropdown(opts, S.GroupId);
            dGroup.Changed += () =>
            {
                if (IsNew && !cycleTouched) { pCyc.Set(Store.DefaultCycleFor(dGroup.Value) == "d28" ? "d28" : "monthly"); UpdateCycle(); }
            };
            body.Children.Add(Field(L.T("الجروب", "Group"), dGroup));

            var amountRow = U.Cols(200, "*");
            tAmount = U.Input(S.Amount == 0 && IsNew ? "" : S.Amount.ToString(S.Currency == D.BTC ? "0.########" : "0.##", CultureInfo.InvariantCulture));
            tAmount.VerticalAlignment = VerticalAlignment.Top;
            U.At(amountRow, Field(L.T("المبلغ", "Amount"), tAmount), 0);
            pCur = new PillGroup(D.Currencies.Select(c => new KeyValuePair<string, string>(c, D.CurName(c))).ToList(), new[] { S.Currency }, false);
            var curF = Field(L.T("العملة", "Currency"), pCur);
            curF.Margin = new Thickness(18, 0, 0, 14);
            U.At(amountRow, curF, 1);
            body.Children.Add(amountRow);

            string code = S.Recurrence == "days" ? (S.CycleDays == 28 ? "d28" : "days") : S.Recurrence;
            pCyc = new PillGroup(Cycles, new[] { code }, false);
            pCyc.Changed += () => { cycleTouched = true; UpdateCycle(); };
            tDays = U.Input(S.Recurrence == "days" && S.CycleDays != 28 ? S.CycleDays.ToString() : "30");
            tDays.Width = 90;
            var dRow = U.Row(U.M(U.T(L.T("كل", "Every"), 14, Th.SoftText), 0, 0, 10, 0), tDays, U.M(U.T(L.T("يوم (بتتحسب من يوم الدفع)", "days (counted from the payment day)"), 14, Th.SoftText), 10, 0, 0, 0));
            ((FrameworkElement)dRow.Children[0]).VerticalAlignment = VerticalAlignment.Center;
            ((FrameworkElement)dRow.Children[2]).VerticalAlignment = VerticalAlignment.Center;
            dRow.Margin = new Thickness(0, 2, 0, 10);
            daysBox = dRow;
            hint = U.Wrap("", 12.5, Th.Muted2);
            var cycStack = U.Col(pCyc, dRow, hint);
            body.Children.Add(Field(L.T("بيتكرر", "Repeats"), cycStack));

            DateTime due = S.Due == DateTime.MinValue ? DateTime.Today.AddDays(7).AddHours(10) : S.Due;
            var dueRow = U.Cols("*", 130);
            fDate = new DateField(due, null);
            tTime = U.Input(due.ToString("HH:mm", CultureInfo.InvariantCulture));
            tTime.FlowDirection = FlowDirection.LeftToRight;
            tTime.TextAlignment = TextAlignment.Center;
            tTime.Margin = new Thickness(12, 0, 0, 0);
            tTime.ToolTip = L.T("الساعة بنظام 24 ساعة، مثلاً 10:00 أو 21:30", "24-hour time, e.g. 10:00 or 21:30");
            U.At(dueRow, fDate, 0); U.At(dueRow, tTime, 1);
            body.Children.Add(Field(IsNew ? L.T("أول ميعاد دفع", "First due date") : L.T("ميعاد الدفع الجاي", "Next due date"), dueRow));

            tgAuto = new ToggleRow(L.T("بيتجدد تلقائي", "Auto-renews"), L.T("مش هتحتاج تدوس \"تم الدفع\" كل مرة — بيتسجل لوحده", "No need to click \"Paid\" each time — it is recorded automatically"), S.AutoRenew);
            tgAuto.Margin = new Thickness(0, 0, 0, 22);
            body.Children.Add(tgAuto);

            var rem = new[]
            {
                new KeyValuePair<string, string>("7", L.T("قبلها بأسبوع", "A week before")), new KeyValuePair<string, string>("3", L.T("قبلها بـ 3 أيام", "3 days before")),
                new KeyValuePair<string, string>("1", L.T("قبلها بيوم", "A day before")), new KeyValuePair<string, string>("0", L.T("في نفس الميعاد", "At due time")),
            };
            pRem = new PillGroup(rem, S.Reminders.Select(x => x.ToString()), true);
            body.Children.Add(Field(L.T("نبّهني", "Remind me"), pRem));

            tNotes = U.Input(S.Notes);
            tNotes.AcceptsReturn = true; tNotes.TextWrapping = TextWrapping.Wrap; tNotes.Height = 84;
            tNotes.VerticalContentAlignment = VerticalAlignment.Top;
            tNotes.Padding = new Thickness(11, 8, 11, 8);
            tNotes.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            body.Children.Add(Field(L.T("ملاحظات (اختياري)", "Notes (optional)"), tNotes));

            Add(In(card));
            UpdateCycle();
            if (IsNew) Dispatcher.BeginInvoke((Action)(() => tName.Focus()), System.Windows.Threading.DispatcherPriority.Input);
        }

        void UpdateCycle()
        {
            string c = pCyc.Value ?? "monthly";
            daysBox.Visibility = c == "days" ? Visibility.Visible : Visibility.Collapsed;
            if (c == "d28") hint.Text = L.T("الـ 28 يوم بتبدأ تتحسب من يوم ما تدوس \"تم الدفع\" — ولو نسيت تسجّل في نفس اليوم، تقدر تختار اليوم اللي دفعت فيه فعلاً.", "The 28 days start counting from when you click \"Paid\" — if you forgot to record it that day, you can pick the day you actually paid.");
            else if (c == "days") hint.Text = L.T("زي الـ 28 يوم: العدّ بيبدأ من يوم الدفع اللي بتسجله.", "Like the 28-day cycle: counting starts from the payment day you record.");
            else if (c == "monthly") hint.Text = L.T("بيتجدد في نفس اليوم من كل شهر.", "Renews on the same day every month.");
            else if (c == "once") hint.Text = L.T("بعد ما تدفع هيتشال من القايمة ويتسجل في سجل المدفوعات.", "Once paid, it is removed from the list and saved in the payment history.");
            else hint.Text = "";
            hint.Visibility = hint.Text == "" ? Visibility.Collapsed : Visibility.Visible;
            if (c == "once") { tgAuto.On = false; tgAuto.SetEnabled(false); }
            else tgAuto.SetEnabled(true);
        }

        static bool TryTime(string s, out TimeSpan t)
        {
            t = TimeSpan.Zero;
            DateTime d;
            string v = D.Latin(s).Replace('.', ':');
            if (!DateTime.TryParseExact(v, new[] { "H:mm", "HH:mm", "H", "HH" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return false;
            t = d.TimeOfDay;
            return true;
        }

        void Save()
        {
            var main = Ctl.I.Main;
            string name = tName.Text.Trim();
            if (name == "") { main.Toast(L.T("اكتب اسم الاشتراك الأول", "Enter a subscription name first"), true); tName.Focus(); return; }
            decimal amount;
            if (!D.TryAmount(tAmount.Text, out amount)) { main.Toast(L.T("المبلغ مش مظبوط — اكتب رقم بس", "Invalid amount — numbers only"), true); tAmount.Focus(); return; }
            string cyc = pCyc.Value ?? "monthly";
            int days = 28;
            if (cyc == "days" && (!int.TryParse(D.Latin(tDays.Text), out days) || days < 1 || days > 400))
            { main.Toast(L.T("عدد الأيام لازم يبقى رقم من 1 لـ 400", "Days must be a number from 1 to 400"), true); tDays.Focus(); return; }
            TimeSpan tod;
            if (!TryTime(tTime.Text, out tod)) { main.Toast(L.T("الساعة مش مظبوطة (مثال: 10:00 أو 21:30)", "Invalid time (e.g. 10:00 or 21:30)"), true); tTime.Focus(); return; }
            if (Store.G(dGroup.Value) == null) { main.Toast(L.T("اختار جروب للاشتراك", "Choose a group"), true); return; }

            DateTime due = fDate.Value.Date.Add(tod);
            string oldDue = S.NextDue;
            S.Name = name;
            S.Amount = amount;
            S.Currency = pCur.Value ?? D.Currencies[0];
            S.GroupId = dGroup.Value;
            if (cyc == "d28") { S.Recurrence = "days"; S.CycleDays = 28; }
            else if (cyc == "days") { S.Recurrence = "days"; S.CycleDays = days; }
            else S.Recurrence = cyc;
            S.AutoRenew = cyc != "once" && tgAuto.On;
            S.Reminders = pRem.Selected.Select(x => int.Parse(x)).OrderByDescending(x => x).ToList();
            S.Notes = tNotes.Text.Trim();
            S.NextDue = D.Str(due);
            S.AnchorDay = due.Day;
            if (IsNew || S.NextDue != oldDue) { S.Fired.Clear(); S.SnoozeUntil = null; S.LastOverdueNotice = null; }
            Ctl.I.SaveEdit(S, IsNew);
        }
    }

    // ===================================================================== Settings
    class SettingsPage : PageBase
    {
        public SettingsPage() : base(760) { NavKey = "settings"; }

        static Border Box(string title, params UIElement[] items)
        {
            var c = U.Card(18, new Thickness(24, 22, 24, 22), false);
            c.Margin = new Thickness(0, 0, 0, 16);
            var sp = new StackPanel();
            sp.Children.Add(U.M(U.T(title, 16, Th.Text, FontWeights.Bold), 0, 0, 0, 14));
            foreach (var i in items) sp.Children.Add(i);
            c.Child = sp;
            return c;
        }

        protected override void Build()
        {
            var st = Store.Data.Settings;
            var main = Ctl.I.Main;
            Add(U.M(U.T(L.T("الإعدادات", "Settings"), 28, Th.Text, FontWeights.Bold), 0, 0, 0, 22));

            // ---- language
            var lang = new PillGroup(new[]
            {
                new KeyValuePair<string, string>("ar", "العربية"),
                new KeyValuePair<string, string>("en", "English"),
            }, new[] { st.Lang }, false);
            lang.Changed += () =>
            {
                if (lang.Value == null || lang.Value == st.Lang) return;
                st.Lang = lang.Value;
                Store.Save();
                Dispatcher.BeginInvoke((Action)(() => Ctl.I.ApplyLanguage()));
            };
            Add(In(Box(L.T("اللغة", "Language"), lang)));

            // ---- sound
            var sounds = new List<KeyValuePair<string, string>>();
            string media = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media");
            try
            {
                foreach (var f in IO.Directory.GetFiles(media, "*.wav").OrderBy(x => x))
                    sounds.Add(new KeyValuePair<string, string>(f, IO.Path.GetFileNameWithoutExtension(f)));
            }
            catch { }
            string cur = string.IsNullOrEmpty(st.Sound) ? Sound.DefaultSound() : st.Sound;
            if (cur != null && !sounds.Any(x => string.Equals(x.Key, cur, StringComparison.OrdinalIgnoreCase)))
                sounds.Insert(0, new KeyValuePair<string, string>(cur, IO.Path.GetFileNameWithoutExtension(cur) + L.T(" (ملف خاص)", " (custom file)")));
            var dd = new Dropdown(sounds, sounds.Where(x => string.Equals(x.Key, cur, StringComparison.OrdinalIgnoreCase)).Select(x => x.Key).FirstOrDefault());
            dd.Changed += () => { st.Sound = dd.Value; Store.Save(); Sound.PlayFile(dd.Value, false); main.Toast(L.T("اتغير صوت التنبيه", "Alert sound changed"), false); };
            var test = U.Ghost(L.T("تجربة", "Test"));
            test.Click += () => Sound.PlayFile(dd.Value, false);
            var browse = U.Ghost(L.T("ملف...", "File..."));
            browse.Click += () =>
            {
                var d = new Microsoft.Win32.OpenFileDialog { Filter = L.T("ملفات صوت (*.wav)|*.wav", "Sound files (*.wav)|*.wav") };
                if (d.ShowDialog(Window.GetWindow(this)) == true) { st.Sound = d.FileName; Store.Save(); Render(false); main.Toast(L.T("اتغير صوت التنبيه", "Alert sound changed"), false); }
            };
            var sr = U.Cols("*", "auto", "auto");
            U.At(sr, dd, 0);
            test.Margin = new Thickness(10, 0, 0, 0); browse.Margin = new Thickness(8, 0, 0, 0);
            U.At(sr, test, 1); U.At(sr, browse, 2);
            var repeat = new ToggleRow(L.T("كرّر الصوت لحد ما ترد على التنبيه", "Repeat the sound until you respond"), L.T("لحد دقيقة بالكتير", "Up to one minute"), st.RepeatSound);
            repeat.Margin = new Thickness(0, 14, 0, 0);
            repeat.Changed += () => { st.RepeatSound = repeat.On; Store.Save(); };
            Add(In(Box(L.T("التنبيهات", "Alerts"), U.Label(L.T("صوت التنبيه", "Alert sound")), sr, repeat)));

            // ---- startup
            var auto = new ToggleRow(L.T("شغّل البرنامج مع الويندوز", "Start with Windows"), L.T("عشان ميفوتكش أي تنبيه حتى لو نسيت تفتحه", "So you never miss an alert, even if you forget to open it"), st.AutoStart);
            if (Store.TestMode) auto.SetEnabled(false);
            auto.Changed += () =>
            {
                try
                {
                    Installer.SetAutoStart(auto.On, Installer.IsInstalledCopy() || !IO.File.Exists(Installer.InstalledExe) ? Installer.SelfPath : Installer.InstalledExe);
                    st.AutoStart = auto.On; Store.Save();
                }
                catch (Exception ex) { main.Toast(L.T("مقدرتش أغير الإعداد: ", "Couldn't change the setting: ") + ex.Message, true); }
            };
            var startup = Box(L.T("التشغيل", "Startup"), auto);
            if (!Store.TestMode && !Installer.IsInstalledCopy())
            {
                var inst = U.Primary(L.T("تثبيت البرنامج على الجهاز", "Install on this computer"));
                inst.HorizontalAlignment = HorizontalAlignment.Left;
                inst.Margin = new Thickness(0, 14, 0, 0);
                inst.Click += () => Ctl.I.InstallNow();
                ((StackPanel)startup.Child).Children.Add(inst);
            }
            Add(In(startup));

            // ---- data
            var folder = U.Ghost(L.T("فتح مجلد البيانات", "Open data folder"));
            folder.Click += () => { try { System.Diagnostics.Process.Start("explorer.exe", "\"" + Store.Dir + "\""); } catch { } };
            var export = U.Ghost(L.T("نسخة احتياطية", "Backup"));
            export.Click += Export;
            var import = U.Ghost(L.T("استرجاع نسخة", "Restore backup"));
            import.Click += Import;
            export.Margin = new Thickness(8, 0, 0, 0); import.Margin = new Thickness(8, 0, 0, 0);
            var row = U.Row(folder, export, import);
            var note = U.M(U.Wrap(L.T("بياناتك متخزنة على جهازك بس، في: ", "Your data is stored only on this computer, in: ") + Store.Dir, 12.5, Th.Dim), 0, 12, 0, 0);
            Add(In(Box(L.T("البيانات", "Data"), row, note)));

            Add(In(U.M(U.T(L.T("مواعيد الدفع — الإصدار 3.3", "Payment Reminder — version 3.3"), 12.5, Th.Dim), 4, 6, 0, 0)));
        }

        void Export()
        {
            var d = new Microsoft.Win32.SaveFileDialog { Filter = "JSON (*.json)|*.json", FileName = "payment-reminder-backup-" + DateTime.Now.ToString("yyyy-MM-dd") + ".json" };
            if (d.ShowDialog(Window.GetWindow(this)) != true) return;
            try { Store.Save(); IO.File.Copy(Store.FilePath, d.FileName, true); Ctl.I.Main.Toast(L.T("اتعملت النسخة الاحتياطية ✓", "Backup saved ✓"), false); }
            catch (Exception ex) { Ctl.I.Main.Toast(L.T("حصلت مشكلة: ", "Something went wrong: ") + ex.Message, true); }
        }

        void Import()
        {
            var d = new Microsoft.Win32.OpenFileDialog { Filter = "JSON (*.json)|*.json" };
            if (d.ShowDialog(Window.GetWindow(this)) != true) return;
            AppData data;
            try
            {
                data = Store.Deserialize(IO.File.ReadAllText(d.FileName, System.Text.Encoding.UTF8));
                Store.Normalize(data);
            }
            catch (Exception ex) { Ctl.I.Main.Toast(L.T("الملف ده مش نسخة صالحة: ", "This file is not a valid backup: ") + ex.Message, true); return; }
            Dialogs.Confirm(L.T("استرجاع النسخة دي؟", "Restore this backup?"),
                L.T("هيتم استبدال كل الاشتراكات والجروبات الحالية باللي في النسخة (", "All current subscriptions and groups will be replaced by the ones in the backup (") + D.SubsText(data.Subs.Count(x => x.Active)) + ").", L.T("استرجع", "Restore"), false, () =>
                {
                    Store.Data.Groups = data.Groups;
                    Store.Data.Subs = data.Subs;
                    Store.Data.History = data.History;
                    Ctl.I.Main.GoHome();
                    Ctl.I.Changed();
                    Ctl.I.Main.Toast(L.T("تم الاسترجاع ✓", "Restored ✓"), false);
                });
        }
    }

    // ===================================================================== History
    class HistoryPage : PageBase
    {
        public HistoryPage() : base(0) { NavKey = "history"; }

        protected override void Build()
        {
            int year = DateTime.Now.Year;
            var totals = Store.Data.History.Where(x => D.Parse(x.PaidAt).Year == year)
                .GroupBy(x => x.Currency).Select(g => D.Money(g.Sum(x => x.Amount), g.Key)).ToList();
            Add(Header(null, L.T("سجل المدفوعات", "Payment history"), L.T("إجمالي المدفوع في ", "Total paid in ") + year + ": " + (totals.Count > 0 ? string.Join(" + ", totals) : L.T("لسه مفيش", "nothing yet"))));
            var items = Store.Data.History.OrderByDescending(x => x.PaidAt).Take(300).ToList();
            if (items.Count == 0) { Add(In(Empty(L.T("لسه مفيش مدفوعات متسجلة. لما تدوس \"تم الدفع\" على أي اشتراك هيظهر هنا.", "No payments recorded yet. When you click \"Paid\" on a subscription it shows up here.")))); return; }

            Add(PayHead());
            foreach (var p in items) Add(In(PayRow(p), 40));
        }

        public static Grid PayHead()
        {
            var head = Grid4(U.T(L.T("الاشتراك", "Subscription"), 12.5, Th.Dim), U.T(L.T("المبلغ", "Amount"), 12.5, Th.Dim), U.T(L.T("كان مستحق", "Was due"), 12.5, Th.Dim), U.T(L.T("اتدفع", "Paid on"), 12.5, Th.Dim));
            head.Margin = new Thickness(18, 0, 18, 8);
            return head;
        }

        public static Border PayRow(Payment p)
        {
            DateTime due = D.Parse(p.DueDate), paid = D.Parse(p.PaidAt);
            var sub = Store.Data.Subs.FirstOrDefault(x => x.Id == p.SubId);
            var grp = sub != null ? Store.GroupOf(sub) : null;
            var name = U.Col(U.Ell(U.T(p.Name, 14.5, Th.Text, FontWeights.SemiBold)));
            if (grp != null) name.Children.Add(U.Ell(U.T(Store.PathOf(grp), 12, Th.Dim)));
            UIElement paidEl = p.Auto
                ? (UIElement)new Border { Background = Th.B(Th.AutoChip), CornerRadius = new CornerRadius(99), Padding = new Thickness(10, 3, 10, 4), HorizontalAlignment = HorizontalAlignment.Left, Child = U.T(L.T("تجديد تلقائي", "Auto-renewed"), 12, Th.Auto) }
                : U.T(paid == DateTime.MinValue ? "" : D.Short(paid), 13.5, Th.SoftText);
            var row = Grid4(name, U.T(D.Money(p.Amount, p.Currency), 14.5, Th.Text, FontWeights.SemiBold),
                            U.T(due == DateTime.MinValue ? "" : D.Short(due), 13.5, Th.Muted), paidEl);
            var c = U.Card(12, new Thickness(18, 11, 18, 11), false);
            c.Margin = new Thickness(0, 0, 0, 8);
            c.Child = row;
            return c;
        }

        static Grid Grid4(UIElement a, UIElement b, UIElement c, UIElement d)
        {
            var g = U.Cols("*", 180, 170, 170);
            foreach (var e in new[] { a, b, c, d }) ((FrameworkElement)e).VerticalAlignment = VerticalAlignment.Center;
            U.At(g, a, 0); U.At(g, b, 1); U.At(g, c, 2); U.At(g, d, 3);
            return g;
        }
    }

    // ===================================================================== Search
    static class Finder
    {
        // Lower-case, drop Arabic diacritics/tatweel, unify alef/yaa/taa-marbuta forms, Arabic digits -> Latin.
        public static string Norm(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder(s.Length);
            foreach (char ch in s.ToLowerInvariant())
            {
                char c = ch;
                if ((c >= 'ً' && c <= 'ْ') || c == 'ـ' || c == 'ٰ') continue;
                if (c == 'أ' || c == 'إ' || c == 'آ' || c == 'ٱ') c = 'ا';
                else if (c == 'ة') c = 'ه';
                else if (c == 'ى' || c == 'ئ') c = 'ي';
                else if (c == 'ؤ') c = 'و';
                else if (c >= '٠' && c <= '٩') c = (char)('0' + (c - '٠'));
                else if (c >= '۰' && c <= '۹') c = (char)('0' + (c - '۰'));
                else if (c == '٫' || c == '٫') c = '.';
                sb.Append(c);
            }
            return sb.ToString();
        }

        public static string[] Tokens(string q)
        {
            return Norm(q).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }

        static bool All(string hay, string[] toks)
        {
            foreach (var t in toks) if (hay.IndexOf(t, StringComparison.Ordinal) < 0) return false;
            return toks.Length > 0;
        }

        static string Cur(string c)
        {
            bool en = L.En;
            L.En = true; string e = D.CurName(c); L.En = false; string a = D.CurName(c); L.En = en;
            return c + " " + e + " " + a;
        }

        static string Amt(decimal v)
        {
            return v.ToString("0.########", CultureInfo.InvariantCulture) + " " + v.ToString("#,0.########", CultureInfo.InvariantCulture);
        }

        public static bool Match(Subscription s, string[] toks)
        {
            var g = Store.GroupOf(s);
            string hay = Norm(s.Name + " " + s.Notes + " " + (g != null ? Store.PathOf(g) : "") + " " + Amt(s.Amount) + " " + Cur(s.Currency) + " " + D.CycleName(s));
            return All(hay, toks);
        }

        public static bool Match(Group g, string[] toks) { return All(Norm(Store.PathOf(g)), toks); }

        public static bool Match(Payment p, string[] toks)
        {
            return All(Norm(p.Name + " " + Amt(p.Amount) + " " + Cur(p.Currency)), toks);
        }
    }

    class SearchPage : PageBase
    {
        public string Query;
        public SearchPage(string q) : base(0) { Query = q ?? ""; NavKey = "search"; }

        protected override void Build()
        {
            DateTime now = DateTime.Now;
            var toks = Finder.Tokens(Query);
            var groups = Store.Data.Groups.Where(g => Finder.Match(g, toks)).OrderBy(g => Store.PathOf(g)).ToList();
            var subs = Store.Data.Subs.Where(s => s.Active && Finder.Match(s, toks)).OrderBy(s => s.Due).ToList();
            var pays = Store.Data.History.Where(p => Finder.Match(p, toks)).OrderByDescending(p => p.PaidAt).ToList();
            int total = groups.Count + subs.Count;

            string sub = total == 0 && pays.Count == 0
                ? L.T("مفيش نتايج", "No results")
                : (subs.Count > 0 ? D.SubsText(subs.Count) : "") +
                  (groups.Count > 0 ? (subs.Count > 0 ? " • " : "") + D.GroupsText(groups.Count) : "") +
                  (pays.Count > 0 ? (total > 0 ? " • " : "") + pays.Count + L.T(" في سجل المدفوعات", " in payment history") : "");
            Add(Header(L.T("بحث", "Search"), "“" + Query.Trim() + "”", sub));

            if (total == 0 && pays.Count == 0)
            {
                Add(In(Empty(L.T("مفيش حاجة بالاسم ده. جرّب كلمة تانية، أو جزء من الاسم، أو المبلغ.",
                                 "Nothing matches. Try another word, part of a name, or an amount."))));
                return;
            }

            if (groups.Count > 0)
            {
                Add(U.M(U.T(L.T("الجروبات", "Groups"), 14, Th.Muted2, FontWeights.SemiBold), 0, 0, 0, 10));
                var wp = new WrapPanel { Margin = new Thickness(0, 0, 0, 22) };
                foreach (var g in groups)
                {
                    var gs = Store.SubsIn(g, g.ParentId == null);
                    var c = U.Card(14, new Thickness(18, 14, 18, 14), true);
                    c.Width = 250; c.Margin = new Thickness(0, 0, 14, 14); c.Cursor = Cursors.Hand;
                    var nm = U.Row(U.M(U.Dot(Th.Hex(Store.ColorOf(g)), 10), 0, 0, 9, 0), U.Ell(U.T(Store.PathOf(g), 15, Th.Text, FontWeights.SemiBold)));
                    var kt = string.Join(" + ", D.Totals(gs));
                    c.Child = U.Col(nm, U.M(U.Ell(U.T(D.SubsText(gs.Count) + (kt != "" ? " • " + kt : ""), 13, Th.Muted2)), 19, 4, 0, 0));
                    string gid = g.Id;
                    c.MouseLeftButtonUp += (a, e) => Ctl.I.OpenGroup(gid);
                    wp.Children.Add(In(c));
                }
                Add(wp);
            }

            if (subs.Count > 0)
            {
                Add(Section(L.T("الاشتراكات", "Subscriptions")));
                foreach (var s in subs) Add(In(Cards.Sub(s, now, true, Animate)));
            }

            if (pays.Count > 0)
            {
                var sec = Section(L.T("في سجل المدفوعات", "In payment history"));
                sec.Margin = new Thickness(0, subs.Count > 0 ? 18 : 0, 0, 14);
                Add(sec);
                Add(HistoryPage.PayHead());
                foreach (var p in pays.Take(50)) Add(In(HistoryPage.PayRow(p), 40));
            }
        }
    }
}
