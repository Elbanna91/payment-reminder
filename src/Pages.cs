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
            w.Children.Add(U.Link("الرئيسية", () => Ctl.I.Main.GoHome()));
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
            if (s.AutoRenew) chips.Children.Add(U.Chip("بيتجدد تلقائي", Th.AutoChip, Th.Auto));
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
                var pay = U.GreenBtn("تم الدفع");
                pay.Margin = new Thickness(0, 0, 8, 0);
                pay.Click += () => Ctl.I.AskPay(s);
                actions.Children.Add(pay);
            }
            var ed = U.IconBtn(Ico.Edit, Th.Muted, 17, "تعديل");
            ed.Click += () => Ctl.I.Edit(s);
            var del = U.IconBtn(Ico.Trash, Th.Muted, 17, "حذف");
            del.Click += () => Ctl.I.DeleteSub(s);
            actions.Children.Add(ed); actions.Children.Add(del);
            U.At(top, actions, 2);

            var body = new StackPanel();
            body.Children.Add(top);
            if (s.Recurrence != "once") body.Children.Add(U.Bar(D.Progress(s, now), color, animate));
            var bottom = U.Cols("*", "auto");
            bottom.Margin = new Thickness(0, s.Recurrence != "once" ? 7 : 12, 0, 0);
            U.At(bottom, U.T(D.LeftText(s, now), 12, Th.Dim), 0);
            U.At(bottom, U.T("الميعاد: " + D.DayMonth(due) + " • " + D.Time12(due), 12, Th.Dim), 1);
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
            var add = U.Primary("+ اشتراك جديد");
            add.Click += () => Ctl.I.AddNew(null);
            string h = soon == 0 ? "أهلاً بيك، مفيش مواعيد الأسبوع ده" : "أهلاً بيك، عندك " + D.DatesText(soon) + " الأسبوع ده";
            Add(Header(D.Pretty(now), h, null, add));

            var manual = subs.Where(s => !s.AutoRenew).ToList();
            int week = manual.Count(s => s.Due > now && s.Due <= now.AddDays(7));
            int late = manual.Count(s => s.Due <= now);
            int auto = subs.Count(s => s.AutoRenew);
            var totals = D.Totals(subs);

            var grid = new UniformGrid { Columns = 4, Margin = new Thickness(-8, 0, -8, 30) };
            grid.Children.Add(Stat("الالتزامات الشهرية", totals.Count == 0 ? "0" : string.Join("\n", totals), Th.Text, "تقريباً، لكل الاشتراكات المتكررة", totals.Count > 1));
            grid.Children.Add(Stat("مستحق خلال أسبوع", week.ToString(), Th.Amber, week == 0 ? "مفيش حاجة قريبة" : "محتاج تدفعهم قريب", false));
            grid.Children.Add(Stat("متأخر", late.ToString(), late > 0 ? Th.Red : Th.Ok, late > 0 ? "عدّى ميعادهم ولسه متدفعوش" : "كله متدفع في ميعاده", false));
            grid.Children.Add(Stat("بيتجدد تلقائي", auto.ToString(), Th.Auto, "مش محتاج تعمل حاجة", false));
            Add(grid);

            Add(Section("اللي جاي قريب"));
            var list = subs.OrderBy(s => s.Due).Take(10).ToList();
            if (list.Count == 0) Add(In(Empty("لسه مفيش اشتراكات. دوس \"+ اشتراك جديد\" وابدأ.")));
            foreach (var s in list) Add(In(Row(s, now)));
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
            var mon = U.T(D.Months[due.Month - 1], 11, Th.Muted); mon.HorizontalAlignment = HorizontalAlignment.Center;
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
                var pay = U.GreenBtn("تم الدفع");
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
            if (g == null) { Add(Empty("الجروب ده مبقاش موجود.")); return; }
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
            if (totals.Count > 0) stats += " • " + string.Join(" + ", totals) + " / شهرياً";
            if (g.DefaultCycle == "d28") stats += " • الجديد هنا كل 28 يوم";
            tt.Children.Add(U.T(stats, 14, Th.Muted));
            U.At(head, U.Row(tile, tt), 0);
            var add = U.Primary("+ اشتراك هنا");
            add.Click += () => Ctl.I.AddNew(Gid);
            var edit = U.Ghost("تعديل", Ico.Edit);
            edit.Click += () => Ctl.I.EditGroup(g);
            var del = U.DangerGhost("حذف", Ico.Trash);
            del.Click += () => Ctl.I.DeleteGroup(g);
            edit.Margin = new Thickness(0, 0, 8, 0); del.Margin = new Thickness(0, 0, 10, 0);
            var acts = U.Row(edit, del, add);
            acts.VerticalAlignment = VerticalAlignment.Center;
            U.At(head, acts, 1);
            Add(head);

            if (g.ParentId == null)
            {
                var kids = Store.Kids(g.Id);
                if (kids.Count > 0) Add(U.M(U.T("الجروبات الفرعية", 14, Th.Muted2, FontWeights.SemiBold), 0, 0, 0, 10));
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
                var addKidText = U.Row(U.Icon(Ico.Plus, 15, Th.AccentText, 2.2), U.M(U.T("جروب فرعي جوّه " + g.Name, 14, Th.AccentText), 8, 0, 0, 0));
                var addKid = new Btn(addKidText, null, Th.NavHover) { Padding = new Thickness(18, 0, 18, 0), CornerRadius = new CornerRadius(14), BorderBrush = Th.B(Th.ModalBorder), BorderThickness = new Thickness(1), Height = kids.Count > 0 ? 74 : 48, Margin = new Thickness(0, 0, 14, 14) };
                addKidText.VerticalAlignment = VerticalAlignment.Center;
                addKid.Click += () => Ctl.I.AddGroup(Gid);
                wp.Children.Add(In(addKid));
                Add(wp);
            }

            var list = (g.ParentId == null ? deep : Store.SubsIn(g, false)).OrderBy(s => s.Due).ToList();
            Add(Section("الاشتراكات"));
            if (list.Count == 0) Add(In(Empty("مفيش اشتراكات هنا لسه.")));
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
            var save = U.Primary("حفظ");
            save.Padding = new Thickness(34, 12, 34, 12);
            save.Click += Save;
            var cancel = U.Ghost("إلغاء");
            cancel.Margin = new Thickness(10, 0, 0, 0);
            cancel.Click += () => Ctl.I.Main.Back();
            U.At(fg, save, 0); U.At(fg, cancel, 1);
            if (!isNew)
            {
                var del = U.DangerGhost("حذف الاشتراك", Ico.Trash);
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

        static readonly KeyValuePair<string, string>[] Cycles =
        {
            new KeyValuePair<string, string>("monthly", "شهري"),
            new KeyValuePair<string, string>("d28", "كل 28 يوم"),
            new KeyValuePair<string, string>("yearly", "سنوي"),
            new KeyValuePair<string, string>("days", "كل X يوم"),
            new KeyValuePair<string, string>("weekly", "أسبوعي"),
            new KeyValuePair<string, string>("quarterly", "كل 3 شهور"),
            new KeyValuePair<string, string>("semiannual", "كل 6 شهور"),
            new KeyValuePair<string, string>("once", "مرة واحدة"),
        };

        protected override void Build()
        {
            var g = Store.GroupOf(S);
            string title = IsNew ? "اشتراك جديد" : "تعديل: " + S.Name;
            Add(Crumbs(IsNew ? "اشتراك جديد" : "تعديل", null));
            var h = U.T(title, 28, Th.Text, FontWeights.Bold);
            h.TextTrimming = TextTrimming.CharacterEllipsis;
            Add(U.M(h, 0, 0, 0, 22));

            var card = U.Card(18, new Thickness(26, 26, 26, 6), false);
            var body = new StackPanel();
            card.Child = body;

            tName = U.Input(S.Name);
            body.Children.Add(Field("الاسم", tName));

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
            body.Children.Add(Field("الجروب", dGroup));

            var amountRow = U.Cols(200, "*");
            tAmount = U.Input(S.Amount == 0 && IsNew ? "" : S.Amount.ToString(S.Currency == D.BTC ? "0.########" : "0.##", CultureInfo.InvariantCulture));
            tAmount.VerticalAlignment = VerticalAlignment.Top;
            U.At(amountRow, Field("المبلغ", tAmount), 0);
            pCur = new PillGroup(D.Currencies.Select(c => new KeyValuePair<string, string>(c, c)).ToList(), new[] { S.Currency }, false);
            var curF = Field("العملة", pCur);
            curF.Margin = new Thickness(18, 0, 0, 14);
            U.At(amountRow, curF, 1);
            body.Children.Add(amountRow);

            string code = S.Recurrence == "days" ? (S.CycleDays == 28 ? "d28" : "days") : S.Recurrence;
            pCyc = new PillGroup(Cycles, new[] { code }, false);
            pCyc.Changed += () => { cycleTouched = true; UpdateCycle(); };
            tDays = U.Input(S.Recurrence == "days" && S.CycleDays != 28 ? S.CycleDays.ToString() : "30");
            tDays.Width = 90;
            var dRow = U.Row(U.M(U.T("كل", 14, Th.SoftText), 0, 0, 10, 0), tDays, U.M(U.T("يوم (بتتحسب من يوم الدفع)", 14, Th.SoftText), 10, 0, 0, 0));
            ((FrameworkElement)dRow.Children[0]).VerticalAlignment = VerticalAlignment.Center;
            ((FrameworkElement)dRow.Children[2]).VerticalAlignment = VerticalAlignment.Center;
            dRow.Margin = new Thickness(0, 2, 0, 10);
            daysBox = dRow;
            hint = U.Wrap("", 12.5, Th.Muted2);
            var cycStack = U.Col(pCyc, dRow, hint);
            body.Children.Add(Field("بيتكرر", cycStack));

            DateTime due = S.Due == DateTime.MinValue ? DateTime.Today.AddDays(7).AddHours(10) : S.Due;
            var dueRow = U.Cols("*", 130);
            fDate = new DateField(due, null);
            tTime = U.Input(due.ToString("HH:mm", CultureInfo.InvariantCulture));
            tTime.FlowDirection = FlowDirection.LeftToRight;
            tTime.TextAlignment = TextAlignment.Center;
            tTime.Margin = new Thickness(12, 0, 0, 0);
            tTime.ToolTip = "الساعة بنظام 24 ساعة، مثلاً 10:00 أو 21:30";
            U.At(dueRow, fDate, 0); U.At(dueRow, tTime, 1);
            body.Children.Add(Field(IsNew ? "أول ميعاد دفع" : "ميعاد الدفع الجاي", dueRow));

            tgAuto = new ToggleRow("بيتجدد تلقائي", "مش هتحتاج تدوس \"تم الدفع\" كل مرة — بيتسجل لوحده", S.AutoRenew);
            tgAuto.Margin = new Thickness(0, 0, 0, 22);
            body.Children.Add(tgAuto);

            var rem = new[]
            {
                new KeyValuePair<string, string>("7", "قبلها بأسبوع"), new KeyValuePair<string, string>("3", "قبلها بـ 3 أيام"),
                new KeyValuePair<string, string>("1", "قبلها بيوم"), new KeyValuePair<string, string>("0", "في نفس الميعاد"),
            };
            pRem = new PillGroup(rem, S.Reminders.Select(x => x.ToString()), true);
            body.Children.Add(Field("نبّهني", pRem));

            tNotes = U.Input(S.Notes);
            tNotes.AcceptsReturn = true; tNotes.TextWrapping = TextWrapping.Wrap; tNotes.Height = 84;
            tNotes.VerticalContentAlignment = VerticalAlignment.Top;
            tNotes.Padding = new Thickness(11, 8, 11, 8);
            tNotes.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            body.Children.Add(Field("ملاحظات (اختياري)", tNotes));

            Add(In(card));
            UpdateCycle();
            if (IsNew) Dispatcher.BeginInvoke((Action)(() => tName.Focus()), System.Windows.Threading.DispatcherPriority.Input);
        }

        void UpdateCycle()
        {
            string c = pCyc.Value ?? "monthly";
            daysBox.Visibility = c == "days" ? Visibility.Visible : Visibility.Collapsed;
            if (c == "d28") hint.Text = "الـ 28 يوم بتبدأ تتحسب من يوم ما تدوس \"تم الدفع\" — ولو نسيت تسجّل في نفس اليوم، تقدر تختار اليوم اللي دفعت فيه فعلاً.";
            else if (c == "days") hint.Text = "زي الـ 28 يوم: العدّ بيبدأ من يوم الدفع اللي بتسجله.";
            else if (c == "monthly") hint.Text = "بيتجدد في نفس اليوم من كل شهر.";
            else if (c == "once") hint.Text = "بعد ما تدفع هيتشال من القايمة ويتسجل في سجل المدفوعات.";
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
            if (name == "") { main.Toast("اكتب اسم الاشتراك الأول", true); tName.Focus(); return; }
            decimal amount;
            if (!D.TryAmount(tAmount.Text, out amount)) { main.Toast("المبلغ مش مظبوط — اكتب رقم بس", true); tAmount.Focus(); return; }
            string cyc = pCyc.Value ?? "monthly";
            int days = 28;
            if (cyc == "days" && (!int.TryParse(D.Latin(tDays.Text), out days) || days < 1 || days > 400))
            { main.Toast("عدد الأيام لازم يبقى رقم من 1 لـ 400", true); tDays.Focus(); return; }
            TimeSpan tod;
            if (!TryTime(tTime.Text, out tod)) { main.Toast("الساعة مش مظبوطة (مثال: 10:00 أو 21:30)", true); tTime.Focus(); return; }
            if (Store.G(dGroup.Value) == null) { main.Toast("اختار جروب للاشتراك", true); return; }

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
            Add(U.M(U.T("الإعدادات", 28, Th.Text, FontWeights.Bold), 0, 0, 0, 22));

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
                sounds.Insert(0, new KeyValuePair<string, string>(cur, IO.Path.GetFileNameWithoutExtension(cur) + " (ملف خاص)"));
            var dd = new Dropdown(sounds, sounds.Where(x => string.Equals(x.Key, cur, StringComparison.OrdinalIgnoreCase)).Select(x => x.Key).FirstOrDefault());
            dd.Changed += () => { st.Sound = dd.Value; Store.Save(); Sound.PlayFile(dd.Value, false); main.Toast("اتغير صوت التنبيه", false); };
            var test = U.Ghost("تجربة");
            test.Click += () => Sound.PlayFile(dd.Value, false);
            var browse = U.Ghost("ملف...");
            browse.Click += () =>
            {
                var d = new Microsoft.Win32.OpenFileDialog { Filter = "ملفات صوت (*.wav)|*.wav" };
                if (d.ShowDialog(Window.GetWindow(this)) == true) { st.Sound = d.FileName; Store.Save(); Render(false); main.Toast("اتغير صوت التنبيه", false); }
            };
            var sr = U.Cols("*", "auto", "auto");
            U.At(sr, dd, 0);
            test.Margin = new Thickness(10, 0, 0, 0); browse.Margin = new Thickness(8, 0, 0, 0);
            U.At(sr, test, 1); U.At(sr, browse, 2);
            var repeat = new ToggleRow("كرّر الصوت لحد ما ترد على التنبيه", "لحد دقيقة بالكتير", st.RepeatSound);
            repeat.Margin = new Thickness(0, 14, 0, 0);
            repeat.Changed += () => { st.RepeatSound = repeat.On; Store.Save(); };
            Add(In(Box("التنبيهات", U.Label("صوت التنبيه"), sr, repeat)));

            // ---- startup
            var auto = new ToggleRow("شغّل البرنامج مع الويندوز", "عشان ميفوتكش أي تنبيه حتى لو نسيت تفتحه", st.AutoStart);
            if (Store.TestMode) auto.SetEnabled(false);
            auto.Changed += () =>
            {
                try
                {
                    Installer.SetAutoStart(auto.On, Installer.IsInstalledCopy() || !IO.File.Exists(Installer.InstalledExe) ? Installer.SelfPath : Installer.InstalledExe);
                    st.AutoStart = auto.On; Store.Save();
                }
                catch (Exception ex) { main.Toast("مقدرتش أغير الإعداد: " + ex.Message, true); }
            };
            var startup = Box("التشغيل", auto);
            if (!Store.TestMode && !Installer.IsInstalledCopy())
            {
                var inst = U.Primary("تثبيت البرنامج على الجهاز");
                inst.HorizontalAlignment = HorizontalAlignment.Left;
                inst.Margin = new Thickness(0, 14, 0, 0);
                inst.Click += () => Ctl.I.InstallNow();
                ((StackPanel)startup.Child).Children.Add(inst);
            }
            Add(In(startup));

            // ---- data
            var folder = U.Ghost("فتح مجلد البيانات");
            folder.Click += () => { try { System.Diagnostics.Process.Start("explorer.exe", "\"" + Store.Dir + "\""); } catch { } };
            var export = U.Ghost("نسخة احتياطية");
            export.Click += Export;
            var import = U.Ghost("استرجاع نسخة");
            import.Click += Import;
            export.Margin = new Thickness(8, 0, 0, 0); import.Margin = new Thickness(8, 0, 0, 0);
            var row = U.Row(folder, export, import);
            var note = U.M(U.Wrap("بياناتك متخزنة على جهازك بس، في: " + Store.Dir, 12.5, Th.Dim), 0, 12, 0, 0);
            Add(In(Box("البيانات", row, note)));

            Add(In(U.M(U.T("مواعيد الدفع — الإصدار 3.0", 12.5, Th.Dim), 4, 6, 0, 0)));
        }

        void Export()
        {
            var d = new Microsoft.Win32.SaveFileDialog { Filter = "JSON (*.json)|*.json", FileName = "payment-reminder-backup-" + DateTime.Now.ToString("yyyy-MM-dd") + ".json" };
            if (d.ShowDialog(Window.GetWindow(this)) != true) return;
            try { Store.Save(); IO.File.Copy(Store.FilePath, d.FileName, true); Ctl.I.Main.Toast("اتعملت النسخة الاحتياطية ✓", false); }
            catch (Exception ex) { Ctl.I.Main.Toast("حصلت مشكلة: " + ex.Message, true); }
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
            catch (Exception ex) { Ctl.I.Main.Toast("الملف ده مش نسخة صالحة: " + ex.Message, true); return; }
            Dialogs.Confirm("استرجاع النسخة دي؟",
                "هيتم استبدال كل الاشتراكات والجروبات الحالية باللي في النسخة (" + D.SubsText(data.Subs.Count(x => x.Active)) + ").", "استرجع", false, () =>
                {
                    Store.Data.Groups = data.Groups;
                    Store.Data.Subs = data.Subs;
                    Store.Data.History = data.History;
                    Ctl.I.Main.GoHome();
                    Ctl.I.Changed();
                    Ctl.I.Main.Toast("تم الاسترجاع ✓", false);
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
            Add(Header(null, "سجل المدفوعات", "إجمالي المدفوع في " + year + ": " + (totals.Count > 0 ? string.Join(" + ", totals) : "لسه مفيش")));
            var items = Store.Data.History.OrderByDescending(x => x.PaidAt).Take(300).ToList();
            if (items.Count == 0) { Add(In(Empty("لسه مفيش مدفوعات متسجلة. لما تدوس \"تم الدفع\" على أي اشتراك هيظهر هنا."))); return; }

            var head = Grid4(U.T("الاشتراك", 12.5, Th.Dim), U.T("المبلغ", 12.5, Th.Dim), U.T("كان مستحق", 12.5, Th.Dim), U.T("اتدفع", 12.5, Th.Dim));
            head.Margin = new Thickness(18, 0, 18, 8);
            Add(head);
            foreach (var p in items)
            {
                DateTime due = D.Parse(p.DueDate), paid = D.Parse(p.PaidAt);
                var sub = Store.Data.Subs.FirstOrDefault(x => x.Id == p.SubId);
                var grp = sub != null ? Store.GroupOf(sub) : null;
                var name = U.Col(U.Ell(U.T(p.Name, 14.5, Th.Text, FontWeights.SemiBold)));
                if (grp != null) name.Children.Add(U.Ell(U.T(Store.PathOf(grp), 12, Th.Dim)));
                UIElement paidEl = p.Auto
                    ? (UIElement)new Border { Background = Th.B(Th.AutoChip), CornerRadius = new CornerRadius(99), Padding = new Thickness(10, 3, 10, 4), HorizontalAlignment = HorizontalAlignment.Left, Child = U.T("تجديد تلقائي", 12, Th.Auto) }
                    : U.T(paid == DateTime.MinValue ? "" : D.Short(paid), 13.5, Th.SoftText);
                var row = Grid4(name, U.T(D.Money(p.Amount, p.Currency), 14.5, Th.Text, FontWeights.SemiBold),
                                U.T(due == DateTime.MinValue ? "" : D.Short(due), 13.5, Th.Muted), paidEl);
                var c = U.Card(12, new Thickness(18, 11, 18, 11), false);
                c.Margin = new Thickness(0, 0, 0, 8);
                c.Child = row;
                Add(In(c, 40));
            }
        }

        static Grid Grid4(UIElement a, UIElement b, UIElement c, UIElement d)
        {
            var g = U.Cols("*", 180, 170, 170);
            foreach (var e in new[] { a, b, c, d }) ((FrameworkElement)e).VerticalAlignment = VerticalAlignment.Center;
            U.At(g, a, 0); U.At(g, b, 1); U.At(g, c, 2); U.At(g, d, 3);
            return g;
        }
    }
}
