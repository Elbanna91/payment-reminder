// Shell: dialogs, main window, alert window, controller, entry point
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Shp = System.Windows.Shapes;
using WF = System.Windows.Forms;

namespace PaymentReminder
{
    // ===================================================================== In-window dialogs
    static class Dialogs
    {
        static Border Box(double width, string borderHex, out StackPanel body)
        {
            body = new StackPanel();
            return new Border
            {
                Width = width, Background = Th.B(Th.Modal), BorderBrush = Th.B(borderHex), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(20), Padding = new Thickness(26), Child = body,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 70, ShadowDepth = 24, Direction = 270, Opacity = 0.6 }
            };
        }

        static Grid Buttons(Btn main, Btn cancel)
        {
            var g = U.Cols("*", "auto");
            g.Margin = new Thickness(0, 20, 0, 0);
            U.At(g, main, 0);
            cancel.Margin = new Thickness(10, 0, 0, 0);
            U.At(g, cancel, 1);
            cancel.Click += () => Ctl.I.Main.CloseModal();
            return g;
        }

        static Btn Option(string text)
        {
            return new Btn(U.T(text, 14.5, Th.Text), Th.Input, Th.NavHover)
            {
                Padding = new Thickness(14, 13, 14, 13), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 8)
            };
        }
        static void PaintOption(Btn b, bool on)
        {
            b.SetColors(on ? Th.PillOn : Th.Input, on ? "#2C3E8C" : Th.NavHover);
            b.BorderBrush = Th.B(on ? Th.PillOnBorder : Th.InputBorder);
        }

        public static void Pay(Subscription s)
        {
            StackPanel body;
            var box = Box(470, Th.ModalBorder, out body);
            body.Children.Add(U.T(L.T("تأكيد الدفع", "Confirm payment"), 21, Th.Text, FontWeights.Bold));
            body.Children.Add(U.M(U.Ell(U.T(s.Name + (L.En ? "‎ • " : "‏ • ") + D.Money(s.Amount, s.Currency), 14, Th.Muted)), 0, 6, 0, 18));

            DateTime today = DateTime.Today;
            bool other = false;
            var bToday = Option(L.T("دفعت النهارده (", "I paid today (") + D.DayMonth(today) + ")");
            var bOther = Option(L.T("دفعت في يوم تاني ونسيت أسجّل", "I paid on another day and forgot to record it"));
            var date = new DateField(today.AddDays(-1), today);
            var dateBox = U.Col(U.M(U.T(L.T("دفعت يوم كام؟", "Which day did you pay?"), 13, Th.Muted), 0, 2, 0, 8), date);
            dateBox.Margin = new Thickness(0, 0, 0, 4);
            var infoT = U.Wrap("", 14, Th.InfoText);
            var info = new Border { Background = Th.B(Th.InfoBg), BorderBrush = Th.B(Th.InfoBorder), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 11, 14, 11), Margin = new Thickness(0, 12, 0, 0), Child = infoT };

            Action upd = () =>
            {
                PaintOption(bToday, !other);
                PaintOption(bOther, other);
                dateBox.Visibility = other ? Visibility.Visible : Visibility.Collapsed;
                DateTime paid = other ? date.Value : today;
                DateTime next = D.NextAfterPay(s, paid);
                if (s.Recurrence == "once") infoT.Text = L.T("ده دفع لمرة واحدة، فهيتشال من القايمة ويتسجل في سجل المدفوعات.", "This is a one-time payment, so it will be removed from the list and saved in the history.");
                else if (s.Recurrence == "days")
                    infoT.Text = L.T("الـ ", "The ") + s.CycleDays + L.T(" يوم هتتحسب من يوم الدفع (", " days are counted from the payment day (") + D.DayMonth(paid) + L.T(")، فالميعاد الجاي: ", "), so the next due date is: ") + D.Pretty(next);
                else infoT.Text = L.T("الميعاد الجاي: ", "Next due date: ") + D.Pretty(next);
            };
            bToday.Click += () => { other = false; upd(); };
            bOther.Click += () => { other = true; upd(); Anim.FadeUp(dateBox, 0); };
            date.Changed += upd;
            body.Children.Add(bToday);
            body.Children.Add(bOther);
            body.Children.Add(dateBox);
            body.Children.Add(info);
            var ok = U.GreenBtn(L.T("تأكيد", "Confirm"));
            ok.Padding = new Thickness(14, 13, 14, 13);
            ok.Click += () =>
            {
                DateTime paid = other ? date.Value.Date.Add(DateTime.Now.TimeOfDay) : DateTime.Now;
                Ctl.I.MarkPaid(s, paid);
            };
            body.Children.Add(Buttons(ok, U.Ghost(L.T("إلغاء", "Cancel"))));
            upd();
            Ctl.I.Main.ShowModal(box, ok);
        }

        public static void Confirm(string title, string text, string okText, bool danger, Action act)
        {
            StackPanel body;
            var box = Box(440, danger ? "#4A2A36" : Th.ModalBorder, out body);
            var t = U.T(title, 21, Th.Text, FontWeights.Bold);
            t.TextWrapping = TextWrapping.Wrap;
            body.Children.Add(t);
            body.Children.Add(U.M(U.Wrap(text, 14.5, danger ? "#C9A3AE" : Th.Muted), 0, 10, 0, 0));
            var ok = danger ? U.DangerBtn(okText) : U.Primary(okText);
            ok.Click += () => { Ctl.I.Main.CloseModal(); act(); };
            body.Children.Add(Buttons(ok, U.Ghost(L.T("إلغاء", "Cancel"))));
            Ctl.I.Main.ShowModal(box, ok);
        }

        public static void GroupEdit(Group g, string parentId)
        {
            bool isNew = g == null;
            Group parent = isNew ? Store.G(parentId) : Store.G(g.ParentId);
            bool kid = parent != null;
            string title = isNew ? (kid ? L.T("جروب فرعي جوّه \"", "Sub-group in \"") + parent.Name + "\"" : L.T("جروب جديد", "New group")) : L.T("تعديل الجروب", "Edit group");
            StackPanel body;
            var box = Box(460, Th.ModalBorder, out body);
            var tt = U.T(title, 21, Th.Text, FontWeights.Bold);
            tt.TextWrapping = TextWrapping.Wrap;
            body.Children.Add(U.M(tt, 0, 0, 0, 18));

            body.Children.Add(U.Label(L.T("الاسم", "Name")));
            var name = U.Input(isNew ? "" : g.Name);
            body.Children.Add(name);
            body.Children.Add(U.M(U.T(kid ? L.T("مثلاً: حساب Hetzner، حساب Contabo", "e.g. Hetzner account, Contabo account") : L.T("مثلاً: التليفون، السيرفرات، الاشتراكات", "e.g. Phone, Servers, Subscriptions"), 12.5, Th.Dim), 0, 6, 0, 0));

            int color = isNew ? Pal.Colors[Store.Tops().Count % Pal.Colors.Length] : g.ColorArgb;
            PillGroup cyc = null;
            if (!kid)
            {
                body.Children.Add(U.M(U.Label(L.T("اللون", "Color")), 0, 18, 0, 8));
                var sw = new WrapPanel();
                var rings = new List<Border>();
                foreach (int c in Pal.Colors)
                {
                    int cc = c;
                    var dot = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = Th.B(Th.Hex(c)) };
                    var ring = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(2), Child = dot, Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand, Background = Brushes.Transparent, Tag = c };
                    rings.Add(ring);
                    ring.MouseLeftButtonUp += (a, e) =>
                    {
                        color = cc;
                        foreach (var r in rings) r.BorderBrush = (int)r.Tag == color ? Brushes.White : Brushes.Transparent;
                    };
                    ring.BorderBrush = c == color ? Brushes.White : Brushes.Transparent;
                    sw.Children.Add(ring);
                }
                body.Children.Add(sw);
                body.Children.Add(U.M(U.Label(L.T("الاشتراكات الجديدة فيه بتبقى", "New subscriptions here are")), 0, 18, 0, 8));
                cyc = new PillGroup(new[]
                {
                    new KeyValuePair<string, string>("", L.T("شهرية", "Monthly")),
                    new KeyValuePair<string, string>("d28", L.T("كل 28 يوم (زي خطوط التليفون)", "Every 28 days (like phone lines)")),
                }, new[] { isNew ? "" : (g.DefaultCycle ?? "") }, false);
                body.Children.Add(cyc);
            }
            else body.Children.Add(U.M(U.T(L.T("الجروب الفرعي بياخد لون ونوع تجديد الجروب الأساسي.", "A sub-group uses the main group's color and renewal type."), 12.5, Th.Muted2), 0, 14, 0, 0));

            var ok = U.Primary(isNew ? L.T("إنشاء", "Create") : L.T("حفظ", "Save"));
            var cycRef = cyc;
            Action save = () =>
            {
                string n = name.Text.Trim();
                if (n == "") { Ctl.I.Main.Toast(L.T("اكتب اسم الجروب", "Enter a group name"), true); name.Focus(); return; }
                Group target = g;
                if (isNew)
                {
                    target = new Group { Name = n, ParentId = kid ? parent.Id : null, ColorArgb = kid ? parent.ColorArgb : color };
                    Store.Data.Groups.Add(target);
                    if (kid) parent.Expanded = true;
                }
                target.Name = n;
                if (!kid) { target.ColorArgb = color; target.DefaultCycle = cycRef != null ? (cycRef.Value ?? "") : ""; }
                Ctl.I.Main.CloseModal();
                Ctl.I.Changed();
                Ctl.I.Main.Toast(isNew ? L.T("اتعمل الجروب \"", "Created group \"") + n + "\" ✓" : L.T("اتحفظ ✓", "Saved ✓"), false);
            };
            ok.Click += save;
            name.KeyDown += (a, e) => { if (e.Key == Key.Enter) save(); };
            body.Children.Add(Buttons(ok, U.Ghost(L.T("إلغاء", "Cancel"))));
            Ctl.I.Main.ShowModal(box, ok);
            name.Dispatcher.BeginInvoke((Action)(() => { name.Focus(); name.SelectAll(); }), DispatcherPriority.Input);
        }
    }

    // ===================================================================== Main window
    class MainWindow : Window
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);

        readonly Grid root, host, overlay, toastLayer;
        readonly StackPanel tree = new StackPanel();
        Btn navHome, navHistory, navSettings, eye;
        TextBox searchBox;
        bool searchQuiet;
        readonly List<PageBase> stack = new List<PageBase>();
        public PageBase Current;
        int modalSeq, toastSeq;
        Btn modalDefault;

        public bool ForceClose;
        public bool ModalOpen { get { return overlay.Visibility == Visibility.Visible; } }

        public MainWindow()
        {
            Title = L.T("مواعيد الدفع", "Payment Reminder");
            Width = 1240; Height = 800; MinWidth = 1000; MinHeight = 640;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Th.B(Th.Bg);
            Icon = Ctl.AppIcon;
            root = new Grid { FlowDirection = L.Dir, UseLayoutRounding = true, Background = Th.B(Th.Bg) };
            TextElement.SetFontFamily(root, Th.Font);
            TextElement.SetForeground(root, Th.B(Th.Text));
            TextOptions.SetTextFormattingMode(root, TextFormattingMode.Ideal);
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(272) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var side = BuildSidebar();
            Grid.SetColumn(side, 0);
            root.Children.Add(side);
            host = new Grid { ClipToBounds = true };
            Grid.SetColumn(host, 1);
            root.Children.Add(host);
            overlay = new Grid { Visibility = Visibility.Collapsed, Background = Th.B("#B3050812") };
            Grid.SetColumnSpan(overlay, 2);
            overlay.MouseLeftButtonUp += (a, e) => { if (e.OriginalSource == overlay) CloseModal(); };
            root.Children.Add(overlay);
            toastLayer = new Grid { IsHitTestVisible = false };
            Grid.SetColumnSpan(toastLayer, 2);
            root.Children.Add(toastLayer);
            Content = root;

            SourceInitialized += (a, e) => DarkTitle();
            Closing += (a, e) => { if (!Ctl.I.Exiting && !ForceClose) { e.Cancel = true; Hide(); Ctl.I.TrayHint(); } };
            PreviewKeyDown += (a, e) =>
            {
                if (e.Key == Key.Escape && ModalOpen) { CloseModal(); e.Handled = true; }
                else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control && !ModalOpen) { FocusSearch(null); e.Handled = true; }
                else if (e.Key == Key.Enter && ModalOpen && modalDefault != null && !(Keyboard.FocusedElement is TextBox)) { modalDefault.Fire(); e.Handled = true; }
            };
            GoHome();
        }

        void DarkTitle()
        {
            try
            {
                IntPtr h = new WindowInteropHelper(this).Handle;
                int on = 1;
                DwmSetWindowAttribute(h, 20, ref on, 4);
                int cap = 0x0029160F;   // #0F1629 as COLORREF
                DwmSetWindowAttribute(h, 35, ref cap, 4);
            }
            catch { }
        }

        // ---------------- sidebar
        static void Recolor(FrameworkElement icon, string hex)
        {
            var vb = icon as Viewbox;
            if (vb == null) return;
            var c = vb.Child as Canvas;
            if (c != null && c.Children.Count > 0) ((Shp.Path)c.Children[0]).Stroke = Th.B(hex);
        }

        Btn Nav(string icon, string text, double size, Action click)
        {
            var ic = U.Icon(icon, 18, Th.SoftText, 2);
            var t = U.T(text, size, Th.SoftText, FontWeights.SemiBold);
            t.VerticalAlignment = VerticalAlignment.Center;
            var b = new Btn(U.Row(ic, U.M(t, 10, 0, 0, 0)), null, Th.NavHover) { Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 2) };
            b.Tag = new object[] { ic, t };
            b.Click += click;
            return b;
        }
        static void SetNav(Btn b, bool sel, string normalText)
        {
            var parts = (object[])b.Tag;
            string fg = sel ? Th.AccentText : normalText;
            Recolor((FrameworkElement)parts[0], fg);
            ((TextBlock)parts[1]).Foreground = Th.B(fg);
            b.SetColors(sel ? Th.Sel : null, sel ? Th.Sel : Th.NavHover);
        }

        Border BuildSidebar()
        {
            var side = new Border { Background = Th.B(Th.Side), BorderBrush = Th.B(Th.SideBorder), BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(14, 22, 14, 14) };
            var dock = new DockPanel();

            var logoIcon = new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(11), Background = Th.B(Th.Accent), Child = U.Icon(Ico.Clock, 20, "#FFFFFF", 2.2) };
            var logoT = U.T(L.T("مواعيد الدفع", "Payment Reminder"), 18, Th.Text, FontWeights.Bold);
            logoT.VerticalAlignment = VerticalAlignment.Center;
            var logo = U.Row(logoIcon, U.M(logoT, 10, 0, 0, 0));
            logo.Margin = new Thickness(10, 4, 10, 22);
            DockPanel.SetDock(logo, Dock.Top);
            dock.Children.Add(logo);

            navHome = Nav(Ico.Home, L.T("الرئيسية", "Home"), 15, () => GoHome());
            DockPanel.SetDock(navHome, Dock.Top);
            dock.Children.Add(navHome);
            var search = BuildSearch();
            DockPanel.SetDock(search, Dock.Top);
            dock.Children.Add(search);

            var head = U.Cols("*", "auto", "auto");
            head.Margin = new Thickness(12, 20, 2, 8);
            var ht = U.T(L.T("الجروبات", "Groups"), 13, Th.Muted2, FontWeights.SemiBold);
            ht.VerticalAlignment = VerticalAlignment.Center;
            U.At(head, ht, 0);
            var eyeIc = U.Icon(Ico.Eye, 14, Th.Muted2, 2);
            var eyeT = U.T(L.T("الإجمالي", "Totals"), 12, Th.Muted2, FontWeights.SemiBold);
            eyeT.VerticalAlignment = VerticalAlignment.Center;
            eye = new Btn(U.Row(eyeIc, U.M(eyeT, 5, 0, 0, 0)), Th.NavHover, Th.SoftHover) { Height = 28, Padding = new Thickness(9, 0, 9, 0), CornerRadius = new CornerRadius(8), ToolTip = L.T("إظهار الإجمالي الشهري لكل جروب", "Show the monthly total for each group") };
            ((FrameworkElement)eye.Child).VerticalAlignment = VerticalAlignment.Center;
            eye.Tag = new object[] { eyeIc, eyeT };
            eye.Click += () =>
            {
                Store.Data.Settings.ShowTotals = !Store.Data.Settings.ShowTotals;
                Store.Save();
                RefreshSidebar(true);
            };
            U.At(head, eye, 1);
            var plus = new Btn(U.Icon(Ico.Plus, 15, Th.AccentText, 2.4), Th.NavHover, Th.SoftHover) { Width = 28, Height = 28, CornerRadius = new CornerRadius(8), Margin = new Thickness(6, 0, 0, 0), ToolTip = L.T("جروب جديد", "New group") };
            ((FrameworkElement)plus.Child).HorizontalAlignment = HorizontalAlignment.Center;
            plus.Click += () => Ctl.I.AddGroup(null);
            U.At(head, plus, 2);
            DockPanel.SetDock(head, Dock.Top);
            dock.Children.Add(head);

            var bottom = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
            navHistory = Nav(Ico.List, L.T("سجل المدفوعات", "Payment history"), 14, () => Ctl.I.ShowHistory());
            navSettings = Nav(Ico.Gear, L.T("الإعدادات", "Settings"), 14, () => Ctl.I.ShowSettings());
            bottom.Children.Add(navHistory);
            bottom.Children.Add(navSettings);
            DockPanel.SetDock(bottom, Dock.Bottom);
            dock.Children.Add(bottom);

            var sv = new ScrollViewer { Content = tree, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
            dock.Children.Add(sv);
            side.Child = dock;
            return side;
        }

        Grid BuildSearch()
        {
            var g = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            searchBox = new TextBox { FlowDirection = L.Dir, Height = 40, FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(17, 0, 15, 0) };  // template applies padding twice
            var ic = U.Icon(Ico.Search, 16, Th.Muted2, 2.2);
            ic.HorizontalAlignment = HorizontalAlignment.Left; ic.VerticalAlignment = VerticalAlignment.Center;
            ic.Margin = new Thickness(13, 0, 0, 0); ic.IsHitTestVisible = false;
            var hint = U.T(L.T("بحث…  (Ctrl+F)", "Search…  (Ctrl+F)"), 14, Th.Dim);
            hint.VerticalAlignment = VerticalAlignment.Center; hint.Margin = new Thickness(38, 0, 0, 0); hint.IsHitTestVisible = false;
            var clear = U.IconBtn(Ico.Close, Th.Muted2, 11, L.T("مسح البحث", "Clear search"));
            clear.Padding = new Thickness(7); clear.HorizontalAlignment = HorizontalAlignment.Right; clear.VerticalAlignment = VerticalAlignment.Center;
            clear.Margin = new Thickness(0, 0, 5, 0); clear.Visibility = Visibility.Collapsed;
            clear.Click += () => { searchBox.Text = ""; searchBox.Focus(); };
            g.Children.Add(searchBox); g.Children.Add(ic); g.Children.Add(hint); g.Children.Add(clear);
            searchBox.TextChanged += (a, e) =>
            {
                bool empty = searchBox.Text.Length == 0;
                hint.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
                clear.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
                if (searchQuiet) return;
                string q = searchBox.Text.Trim();
                var sp = Current as SearchPage;
                if (q.Length == 0) { if (sp != null) GoHome(); return; }
                if (sp != null) { sp.Query = q; sp.Render(false); sp.ScrollTop(); }
                else OpenSingle(new SearchPage(q));
            };
            searchBox.PreviewKeyDown += (a, e) =>
            {
                if (e.Key == Key.Escape && !ModalOpen) { searchBox.Text = ""; e.Handled = true; }
            };
            return g;
        }

        public void FocusSearch(string text)
        {
            if (text != null) searchBox.Text = text;
            searchBox.Focus();
            searchBox.SelectAll();
        }

        public void RefreshSidebar() { RefreshSidebar(false); }
        public void RefreshSidebar(bool animTotals)
        {
            string key = Current != null ? Current.NavKey : "home";
            if (Current is EditPage)
            {
                var ep = (EditPage)Current;
                key = ep.S.GroupId ?? "";
            }
            SetNav(navHome, key == "home", Th.SoftText);
            SetNav(navHistory, key == "history", "#9AA6BF");
            SetNav(navSettings, key == "settings", "#9AA6BF");
            bool totals = Store.Data.Settings.ShowTotals;
            var ep2 = (object[])eye.Tag;
            string efg = totals ? "#C9D5FF" : Th.Muted2;
            Recolor((FrameworkElement)ep2[0], efg);
            ((TextBlock)ep2[1]).Foreground = Th.B(efg);
            eye.SetColors(totals ? Th.PillOn : Th.NavHover, totals ? "#2C3E8C" : Th.SoftHover);

            tree.Children.Clear();
            var tops = Store.Tops();
            foreach (var g in tops) tree.Children.Add(GroupNode(g, key, totals, animTotals));
            if (tops.Count == 0)
            {
                var t = U.Wrap(L.T("مفيش جروبات. دوس + عشان تعمل أول جروب.", "No groups. Click + to create your first group."), 13, Th.Dim);
                t.Margin = new Thickness(12, 4, 12, 0);
                tree.Children.Add(t);
            }
        }

        FrameworkElement GroupNode(Group g, string key, bool totals, bool animTotals)
        {
            var wrap = new StackPanel { Margin = new Thickness(0, 0, 0, 2) };
            var kids = Store.Kids(g.Id);
            var subs = Store.SubsIn(g, true);
            bool sel = key == g.Id;

            var grid = U.Cols(30, "*", "auto", 30);
            var chevIc = U.Icon(Ico.Chevron, 14, Th.Muted2, 2.5);
            var rot = new RotateTransform(g.Expanded ? 0 : 90);
            chevIc.RenderTransform = rot;
            chevIc.RenderTransformOrigin = new Point(0.5, 0.5);
            chevIc.HorizontalAlignment = HorizontalAlignment.Center;
            var chev = new Btn(chevIc, null, Th.SoftHover) { Width = 26, Height = 26, CornerRadius = new CornerRadius(7), VerticalAlignment = VerticalAlignment.Center, ToolTip = L.T("فتح وقفل", "Expand / collapse") };
            if (kids.Count == 0) chev.Visibility = Visibility.Hidden;
            U.At(grid, chev, 0);

            var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var nameRow = U.Row(U.M(U.Dot(Th.Hex(g.ColorArgb), 10), 0, 0, 9, 0), U.Ell(U.T(g.Name, 15, Th.Text, FontWeights.SemiBold)));
            names.Children.Add(nameRow);
            if (totals)
            {
                var tt = U.Ell(U.T(D.TotalsText(subs) + L.T(" / شهرياً", " / month"), 12, "#8FA8FF", FontWeights.Medium));
                tt.Margin = new Thickness(19, 2, 0, 0);
                names.Children.Add(tt);
                if (animTotals) Anim.FadeUp(tt, 0);
            }
            U.At(grid, names, 1);
            var cnt = U.T(subs.Count.ToString(), 12, Th.Dim, FontWeights.Medium);
            cnt.VerticalAlignment = VerticalAlignment.Center; cnt.Margin = new Thickness(6, 0, 4, 0);
            U.At(grid, cnt, 2);
            var menuT = U.T("⋯", 18, Th.Muted2);
            menuT.HorizontalAlignment = HorizontalAlignment.Center;
            var menu = new Btn(menuT, null, Th.SoftHover) { Width = 28, Height = 30, CornerRadius = new CornerRadius(7), VerticalAlignment = VerticalAlignment.Center, ToolTip = L.T("خيارات الجروب", "Group options") };
            menu.Click += () => GroupMenu(g, menu);
            U.At(grid, menu, 3);

            var row = new Btn(grid, sel ? Th.Sel : null, sel ? Th.Sel : Th.NavHover) { Padding = new Thickness(2, 6, 2, 6), CornerRadius = new CornerRadius(10) };
            string gid = g.Id;
            row.Click += () => Ctl.I.OpenGroup(gid);
            wrap.Children.Add(row);

            if (kids.Count > 0)
            {
                var ks = new StackPanel();
                foreach (var k in kids) ks.Children.Add(KidNode(k, key, totals, animTotals));
                var kidsBox = new Border
                {
                    Margin = new Thickness(22, 0, 0, 4), BorderBrush = Th.B("#22304F"), BorderThickness = new Thickness(1, 0, 0, 0),
                    Padding = new Thickness(6, 0, 0, 0), Child = ks, Visibility = g.Expanded ? Visibility.Visible : Visibility.Collapsed
                };
                wrap.Children.Add(kidsBox);
                chev.Click += () =>
                {
                    g.Expanded = !g.Expanded;
                    Store.Save();
                    Anim.To(rot, RotateTransform.AngleProperty, g.Expanded ? 0 : 90, 250);
                    kidsBox.Visibility = g.Expanded ? Visibility.Visible : Visibility.Collapsed;
                    if (g.Expanded) Anim.FadeUp(kidsBox, 0);
                };
            }
            return wrap;
        }

        FrameworkElement KidNode(Group k, string key, bool totals, bool animTotals)
        {
            var subs = Store.SubsIn(k, false);
            var grid = U.Cols("*", "auto", 28);
            var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            names.Children.Add(U.Ell(U.T(k.Name, 14, "#C9D1E3")));
            if (totals)
            {
                var tt = U.Ell(U.T(D.TotalsText(subs) + L.T(" / شهرياً", " / month"), 11.5, "#7F95D6"));
                tt.Margin = new Thickness(0, 2, 0, 0);
                names.Children.Add(tt);
                if (animTotals) Anim.FadeUp(tt, 0);
            }
            U.At(grid, names, 0);
            var cnt = U.T(subs.Count.ToString(), 12, Th.Dim);
            cnt.VerticalAlignment = VerticalAlignment.Center; cnt.Margin = new Thickness(6, 0, 4, 0);
            U.At(grid, cnt, 1);
            var x = U.IconBtn(Ico.Close, Th.Dim, 12, L.T("حذف الجروب الفرعي", "Delete sub-group"));
            x.Padding = new Thickness(7);
            x.VerticalAlignment = VerticalAlignment.Center;
            x.Click += () => Ctl.I.DeleteGroup(k);
            U.At(grid, x, 2);
            bool sel = key == k.Id;
            var row = new Btn(grid, sel ? Th.Sel : null, sel ? Th.Sel : Th.NavHover) { Padding = new Thickness(10, 6, 2, 6), CornerRadius = new CornerRadius(9) };
            string kid = k.Id;
            row.Click += () => Ctl.I.OpenGroup(kid);
            return row;
        }

        void GroupMenu(Group g, Btn anchor)
        {
            var holder = new Popup[1];
            var sp = new StackPanel { Width = 210 };
            if (g.ParentId == null) sp.Children.Add(Pop.Item(L.T("+ جروب فرعي جوّاه", "+ Sub-group inside"), Th.Text, () => Ctl.I.AddGroup(g.Id), holder));
            sp.Children.Add(Pop.Item(L.T("+ اشتراك جديد هنا", "+ New subscription here"), Th.Text, () => Ctl.I.AddNew(g.Id), holder));
            sp.Children.Add(Pop.Item(L.T("تعديل الجروب", "Edit group"), Th.Text, () => Ctl.I.EditGroup(g), holder));
            sp.Children.Add(Pop.Item(L.T("حذف الجروب", "Delete group"), Th.Red, () => Ctl.I.DeleteGroup(g), holder));
            holder[0] = Pop.Open(anchor, sp, PlacementMode.Bottom);
        }

        // ---------------- navigation
        void Show(PageBase p)
        {
            if (!(p is SearchPage) && searchBox != null && searchBox.Text.Length > 0) { searchQuiet = true; searchBox.Text = ""; searchQuiet = false; }
            host.Children.Clear();
            host.Children.Add(p);
            Current = p;
            p.Render(true);
            Anim.SlideIn(p);
            RefreshSidebar();
        }
        public void Navigate(PageBase p) { stack.Add(p); Show(p); }
        public void Back()
        {
            if (stack.Count > 1) { stack.RemoveAt(stack.Count - 1); var p = stack[stack.Count - 1]; host.Children.Clear(); host.Children.Add(p); Current = p; p.Render(true); Anim.SlideIn(p); RefreshSidebar(); }
            else GoHome();
        }
        public void GoHome() { stack.Clear(); Navigate(new HomePage()); }
        public void OpenGroup(string id)
        {
            if (Current is GroupPage && ((GroupPage)Current).Gid == id) { Current.Render(true); return; }
            stack.Clear();
            stack.Add(new HomePage());
            Navigate(new GroupPage(id));
        }
        public void OpenSingle(PageBase p) { stack.Clear(); stack.Add(new HomePage()); Navigate(p); }

        public void RefreshAll()
        {
            RefreshSidebar();
            if (Current != null && Current.AutoRefresh) Current.Render(false);
        }
        public bool StackHas(Func<PageBase, bool> f) { return stack.Any(f); }
        public void DropPages(Func<PageBase, bool> f)
        {
            bool cur = Current != null && f(Current);
            stack.RemoveAll(p => f(p));
            if (cur || stack.Count == 0) GoHome();
        }

        // ---------------- modal & toast
        public void ShowModal(FrameworkElement box, Btn defaultBtn)
        {
            modalSeq++;
            modalDefault = defaultBtn;
            overlay.BeginAnimation(UIElement.OpacityProperty, null);
            overlay.Children.Clear();
            box.HorizontalAlignment = HorizontalAlignment.Center;
            box.VerticalAlignment = VerticalAlignment.Top;
            box.Margin = new Thickness(0, 110, 0, 20);
            overlay.Children.Add(box);
            overlay.Visibility = Visibility.Visible;
            Anim.Fade(overlay, 220);
            Anim.Pop(box);
        }
        public void CloseModal()
        {
            if (overlay.Visibility != Visibility.Visible) return;
            int seq = ++modalSeq;
            modalDefault = null;
            var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(160));
            a.Completed += (s, e) => { if (seq == modalSeq) { overlay.Visibility = Visibility.Collapsed; overlay.Children.Clear(); } };
            overlay.BeginAnimation(UIElement.OpacityProperty, a);
        }

        public void Toast(string msg, bool error)
        {
            int seq = ++toastSeq;
            toastLayer.Children.Clear();
            var t = U.T(msg, 14.5, "#FFFFFF", FontWeights.SemiBold);
            t.TextWrapping = TextWrapping.Wrap;
            t.TextAlignment = TextAlignment.Center;
            var b = new Border
            {
                Background = Th.B(error ? Th.Danger : Th.Green), CornerRadius = new CornerRadius(14), Padding = new Thickness(20, 13, 20, 14),
                MinWidth = 320, MaxWidth = 520, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 28), Child = t,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 36, ShadowDepth = 12, Direction = 270, Opacity = 0.45 }
            };
            toastLayer.Children.Add(b);
            Anim.FadeUp(b, 0);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(error ? 3600 : 2800) };
            timer.Tick += (a, e) => { timer.Stop(); if (seq == toastSeq) Anim.To(b, UIElement.OpacityProperty, 0, 350); };
            timer.Start();
        }
    }

    // ===================================================================== Alert popup (bottom corner)
    class AlertWindow : Window
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);

        public readonly Subscription Sub;
        readonly Border card;
        readonly ContentControl buttons = new ContentControl();

        public AlertWindow(Subscription s)
        {
            Sub = s;
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize;
            Width = 470; SizeToContent = SizeToContent.Height;
            Left = -20000; Top = -20000;
            Title = L.T("تنبيه", "Alert");

            DateTime now = DateTime.Now, due = s.Due;
            string color = D.StatusHex(s, now);
            var grp = Store.GroupOf(s);
            string head = s.AutoRenew ? L.T("اشتراك هيتجدد", "Renewing soon") : (due <= now ? L.T("ميعاد دفع!", "Payment due!") : L.T("ميعاد دفع قرّب", "Payment coming up"));

            var body = new StackPanel();
            var hg = U.Cols("auto", "*", "auto");
            var bell = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(9), Background = Th.B(Th.Alpha(color, 0x2A)), Child = U.Icon(Ico.Bell, 16, color, 2) };
            U.At(hg, bell, 0);
            var ht = new TextBlock { FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            ht.Inlines.Add(new Run(head) { Foreground = Th.B(color), FontWeight = FontWeights.SemiBold });
            if (grp != null) ht.Inlines.Add(new Run("   •   " + Store.PathOf(grp)) { Foreground = Th.B(Th.Muted) });
            U.At(hg, ht, 1);
            var close = U.IconBtn(Ico.Close, Th.Muted, 14, L.T("قفل", "Close"));
            close.Click += () => Close();
            U.At(hg, close, 2);
            body.Children.Add(hg);

            body.Children.Add(U.M(U.Ell(U.T(s.Name, 20, Th.Text, FontWeights.Bold)), 0, 12, 0, 2));
            body.Children.Add(U.Ell(U.T(D.Money(s.Amount, s.Currency) + "   •   " + D.Pretty(due) + " - " + D.Time12(due), 13.5, Th.Muted)));
            body.Children.Add(U.M(U.T(s.AutoRenew ? D.RenewText(due, now) + L.T(" (تلقائي)", " (auto)") : D.Status(due, now), 14, color, FontWeights.SemiBold), 0, 6, 0, 14));
            body.Children.Add(buttons);
            MainButtons();

            card = new Border
            {
                Margin = new Thickness(14), Background = Th.B(Th.Modal), BorderBrush = Th.B(Th.Alpha(color, 0x88)), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(18), Padding = new Thickness(20, 16, 20, 18), Child = body,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 24, ShadowDepth = 6, Direction = 270, Opacity = 0.55 }
            };
            var root = new Grid { FlowDirection = L.Dir, UseLayoutRounding = true };
            TextElement.SetFontFamily(root, Th.Font);
            root.Children.Add(card);
            Content = root;

            SourceInitialized += (a, e) =>
            {
                try
                {
                    IntPtr h = new WindowInteropHelper(this).Handle;
                    SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x80 | 0x08000000);   // TOOLWINDOW | NOACTIVATE
                }
                catch { }
            };
            Loaded += (a, e) =>
            {
                var t = Anim.Tx(card)[0];
                card.Opacity = 0; t.X = -60;
                Anim.To(card, UIElement.OpacityProperty, 1, 450);
                Anim.To(t, TranslateTransform.XProperty, 0, 500);
            };
        }

        void MainButtons()
        {
            var row = new WrapPanel();
            Btn main;
            if (Sub.AutoRenew)
            {
                main = U.Primary(L.T("تمام", "OK"));
                main.Click += () => Close();
            }
            else
            {
                main = U.GreenBtn(L.T("تم الدفع", "Paid"));
                main.Click += () => { Ctl.I.ShowMain(); Ctl.I.AskPay(Sub); Close(); };
            }
            main.Padding = new Thickness(18, 9, 18, 9);
            var snooze = U.Ghost(L.T("ذكّرني بعدين", "Remind me later"));
            snooze.Padding = new Thickness(14, 9, 14, 9);
            snooze.Click += SnoozeButtons;
            var open = U.Ghost(L.T("فتح البرنامج", "Open app"));
            open.Padding = new Thickness(14, 9, 14, 9);
            open.Click += () => { Ctl.I.ShowMain(); Close(); };
            snooze.Margin = new Thickness(8, 0, 0, 0); open.Margin = new Thickness(8, 0, 0, 0);
            row.Children.Add(main); row.Children.Add(snooze); row.Children.Add(open);
            buttons.Content = row;
        }

        void SnoozeButtons()
        {
            var row = new WrapPanel();
            row.Children.Add(U.M(U.T(L.T("فكّرني:", "Remind me:"), 13, Th.Muted), 0, 8, 8, 0));
            Action<string, DateTime> add = (text, when) =>
            {
                var b = U.Ghost(text);
                b.Padding = new Thickness(11, 7, 11, 7);
                b.Margin = new Thickness(0, 0, 6, 6);
                ((TextBlock)b.Child).FontSize = 13;
                b.Click += () => Ctl.I.Snooze(Sub, when);
                row.Children.Add(b);
            };
            add(L.T("بعد 10 دقايق", "In 10 min"), DateTime.Now.AddMinutes(10));
            add(L.T("بعد ساعة", "In 1 hour"), DateTime.Now.AddHours(1));
            add(L.T("بعد 3 ساعات", "In 3 hours"), DateTime.Now.AddHours(3));
            add(L.T("بكرة 10 الصبح", "Tomorrow 10 AM"), DateTime.Today.AddDays(1).AddHours(10));
            buttons.Content = row;
            Anim.FadeUp(row, 0);
        }
    }

    // ===================================================================== Controller
    class Ctl
    {
        public static Ctl I;
        public static ImageSource AppIcon;
        public MainWindow Main;
        public bool Exiting;
        public readonly bool SnapMode;
        readonly WF.NotifyIcon tray;
        readonly List<AlertWindow> alerts = new List<AlertWindow>();

        public Ctl(bool hidden, bool snap, EventWaitHandle showEvt, EventWaitHandle exitEvt)
        {
            I = this;
            SnapMode = snap;
            AppIcon = BitmapFrame.Create(new MemoryStream(IconMaker.Png(256)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            Main = new MainWindow();

            tray = new WF.NotifyIcon { Icon = IconMaker.Make(WF.SystemInformation.SmallIconSize.Width), Text = L.T("مواعيد الدفع", "Payment Reminder"), ContextMenuStrip = BuildMenu(), Visible = !snap };
            tray.MouseClick += (a, e) => { if (e.Button == WF.MouseButtons.Left) ShowMain(); };

            var check = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            check.Tick += (a, e) => CheckReminders();
            check.Start();
            if (!snap)
            {
                var first = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
                first.Tick += (a, e) => { first.Stop(); CheckReminders(); };
                first.Start();
            }
            var refresh = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
            refresh.Tick += (a, e) =>
            {
                if (Main.IsVisible && !Main.ModalOpen && Mouse.LeftButton != MouseButtonState.Pressed) Main.RefreshAll();
                UpdateTray();
            };
            refresh.Start();

            if (showEvt != null && exitEvt != null)
            {
                var disp = Dispatcher.CurrentDispatcher;
                var t = new Thread(() =>
                {
                    var handles = new WaitHandle[] { showEvt, exitEvt };
                    while (true)
                    {
                        int i = WaitHandle.WaitAny(handles);
                        try
                        {
                            if (i == 0) disp.BeginInvoke((Action)ShowMain);
                            else { disp.BeginInvoke((Action)ExitApp); return; }
                        }
                        catch { }
                    }
                });
                t.IsBackground = true;
                t.Start();
            }

            if (!hidden) ShowMain();
            UpdateTray();
        }

        WF.ContextMenuStrip BuildMenu()
        {
            var m = new WF.ContextMenuStrip { RightToLeft = L.En ? WF.RightToLeft.No : WF.RightToLeft.Yes, Font = new System.Drawing.Font("Segoe UI", 10f) };
            var open = m.Items.Add(L.T("فتح مواعيد الدفع", "Open Payment Reminder"), null, (a, e) => ShowMain());
            open.Font = new System.Drawing.Font("Segoe UI", 10f, System.Drawing.FontStyle.Bold);
            m.Items.Add(L.T("+ اشتراك جديد", "+ New subscription"), null, (a, e) => AddNew(null));
            m.Items.Add(new WF.ToolStripSeparator());
            m.Items.Add(L.T("خروج", "Exit"), null, (a, e) => ExitApp());
            return m;
        }

        public void ShowMain()
        {
            if (Exiting || SnapMode) return;
            if (!Main.IsVisible) Main.Show();
            if (Main.WindowState == WindowState.Minimized) Main.WindowState = WindowState.Normal;
            Main.Activate();
            Main.Topmost = true; Main.Topmost = false;
            Main.Focus();
        }

        public void Changed()
        {
            Store.Save();
            Main.RefreshAll();
            UpdateTray();
        }

        void UpdateTray()
        {
            var next = Store.Data.Subs.Where(x => x.Active).OrderBy(x => x.Due).FirstOrDefault();
            string t = L.T("مواعيد الدفع", "Payment Reminder");
            if (next != null) t += L.T("\nاللي جاي: ", "\nNext: ") + next.Name + " - " + D.ShortStatus(next, DateTime.Now);
            if (t.Length > 63) t = t.Substring(0, 62) + "…";
            try { tray.Text = t; } catch { }
        }

        public void TrayHint()
        {
            if (Store.Data.Settings.TrayHintShown) return;
            Store.Data.Settings.TrayHintShown = true;
            Store.Save();
            tray.ShowBalloonTip(6000, L.T("البرنامج لسه شغال", "Still running"), L.T("هيفضل شغال هنا جنب الساعة عشان ينبهك في المواعيد. لو عايز تقفله خالص: كليك يمين على الأيقونة ثم خروج.", "It keeps running next to the clock to alert you. To quit completely: right-click the icon, then Exit."), WF.ToolTipIcon.Info);
        }

        // ---------------- reminders & auto-renew
        public void CheckReminders()
        {
            DateTime now = DateTime.Now;
            string today = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            bool changed = false, renewed = false;
            var toAlert = new List<Subscription>();
            foreach (var s in Store.Data.Subs.Where(x => x.Active).ToList())
            {
                DateTime due = s.Due;
                if (due == DateTime.MinValue) continue;

                if (s.AutoRenew && s.Recurrence != "once" && now >= due)
                {
                    int guard = 0;
                    while (now >= due && guard++ < 500)
                    {
                        Store.Data.History.Add(new Payment { SubId = s.Id, Name = s.Name, Amount = s.Amount, Currency = s.Currency, DueDate = s.NextDue, PaidAt = s.NextDue, Auto = true });
                        due = D.AdvanceAuto(s, due);
                        s.NextDue = D.Str(due);
                    }
                    s.Fired.Clear(); s.SnoozeUntil = null; s.LastOverdueNotice = null;
                    CloseAlertFor(s);
                    changed = true; renewed = true;
                }

                bool alert = false;
                if (!string.IsNullOrEmpty(s.SnoozeUntil))
                {
                    if (now < D.Parse(s.SnoozeUntil)) continue;
                    s.SnoozeUntil = null; changed = true; alert = true;
                }
                foreach (int r in s.Reminders)
                {
                    string key = s.NextDue + "|" + r;
                    if (s.Fired.Contains(key)) continue;
                    if (now >= due.AddDays(-r))
                    {
                        s.Fired.Add(key); changed = true;
                        if (now < due) alert = true;
                    }
                }
                if (!s.AutoRenew && now >= due && s.LastOverdueNotice != today)
                {
                    s.LastOverdueNotice = today; changed = true; alert = true;
                }
                if (alert) toAlert.Add(s);
            }
            if (changed) Store.Save();
            if (toAlert.Count > 0)
            {
                foreach (var s in toAlert) ShowAlert(s);
                if (!SnapMode) Sound.Play(true);
            }
            if (toAlert.Count > 0 || renewed) Main.RefreshAll();
            UpdateTray();
        }

        void ShowAlert(Subscription s)
        {
            CloseAlertFor(s);
            var w = new AlertWindow(s);
            w.Closed += (a, e) =>
            {
                if (alerts.Remove(w))
                {
                    if (alerts.Count == 0) Sound.Stop();
                    PositionAlerts();
                }
            };
            alerts.Add(w);
            w.SizeChanged += (a, e) => PositionAlerts();
            w.Show();
            PositionAlerts();
        }

        void CloseAlertFor(Subscription s)
        {
            foreach (var a in alerts.Where(x => x.Sub.Id == s.Id).ToList())
            {
                alerts.Remove(a);
                a.Close();
            }
            if (alerts.Count == 0) Sound.Stop();
            PositionAlerts();
        }

        void PositionAlerts()
        {
            Rect wa = SystemParameters.WorkArea;
            double y = wa.Bottom, x = wa.Right;
            for (int i = 0; i < alerts.Count; i++)
            {
                var a = alerts[i];
                if (SnapMode) { a.Left = -20000; a.Top = -20000 + i * 400; continue; }
                double h = a.ActualHeight > 0 ? a.ActualHeight : 240;
                if (y - h < wa.Top) { y = wa.Bottom; x -= a.Width; }
                a.Left = x - a.Width;
                a.Top = y - h;
                y -= h - 8;
            }
        }

        // ---------------- subscription actions
        public void AskPay(Subscription s) { Dialogs.Pay(s); }

        public void MarkPaid(Subscription s, DateTime paid)
        {
            DateTime next = D.NextAfterPay(s, paid);
            Store.Data.History.Add(new Payment { SubId = s.Id, Name = s.Name, Amount = s.Amount, Currency = s.Currency, DueDate = s.NextDue, PaidAt = D.Str(paid) });
            bool once = s.Recurrence == "once";
            if (once) s.Active = false;
            else s.NextDue = D.Str(next);
            s.Fired.Clear();
            s.SnoozeUntil = null;
            s.LastOverdueNotice = null;
            CloseAlertFor(s);
            Main.CloseModal();
            Changed();
            Main.Toast(once ? L.T("اتسجل الدفع ✓", "Payment recorded ✓") : L.T("اتسجل الدفع ✓  الميعاد الجاي: ", "Payment recorded ✓  Next due: ") + D.DayMonth(next), false);
        }

        public void Snooze(Subscription s, DateTime until)
        {
            s.SnoozeUntil = D.Str(until);
            CloseAlertFor(s);
            Changed();
        }

        public void AddNew(string groupId)
        {
            ShowMain();
            if (Store.Data.Groups.Count == 0)
            {
                Store.Data.Groups.Add(new Group { Name = "عام", ColorArgb = Pal.Colors[0] });
                Store.Save();
            }
            if (groupId == null && Main.Current is GroupPage) groupId = ((GroupPage)Main.Current).Gid;
            if (Store.G(groupId) == null) groupId = Store.Tops().Count > 0 ? Store.Tops()[0].Id : Store.Data.Groups[0].Id;
            var s = new Subscription { GroupId = groupId };
            if (Store.DefaultCycleFor(groupId) == "d28") { s.Recurrence = "days"; s.CycleDays = 28; }
            Main.CloseModal();
            Main.Navigate(new EditPage(s, true));
        }

        public void Edit(Subscription s)
        {
            ShowMain();
            Main.Navigate(new EditPage(s, false));
        }

        public void SaveEdit(Subscription s, bool isNew)
        {
            if (isNew) Store.Data.Subs.Add(s);
            CloseAlertFor(s);
            Main.Back();
            Changed();
            CheckReminders();
            Main.Toast(isNew ? L.T("اتضاف \"", "Added \"") + s.Name + "\" ✓" : L.T("اتحفظت التعديلات ✓", "Changes saved ✓"), false);
        }

        public void DeleteSub(Subscription s)
        {
            Dialogs.Confirm(L.T("حذف \"", "Delete \"") + s.Name + L.T("\"؟", "\"?"), L.T("الاشتراك هيتشال من القايمة. سجل المدفوعات القديم بتاعه هيفضل موجود.", "The subscription will be removed. Its past payment history is kept."), L.T("احذف", "Delete"), true, () =>
            {
                Store.Data.Subs.Remove(s);
                CloseAlertFor(s);
                Main.DropPages(p => p is EditPage && ((EditPage)p).S == s);
                Changed();
                Main.Toast(L.T("اتحذف \"", "Deleted \"") + s.Name + "\"", false);
            });
        }

        // ---------------- groups
        public void OpenGroup(string id) { Main.CloseModal(); Main.OpenGroup(id); }
        public void AddGroup(string parentId) { Dialogs.GroupEdit(null, parentId); }
        public void EditGroup(Group g) { Dialogs.GroupEdit(g, null); }

        public void DeleteGroup(Group g)
        {
            var kids = Store.Kids(g.Id);
            var ids = Store.GroupIdsDeep(g);
            var subs = Store.Data.Subs.Where(s => ids.Contains(s.GroupId)).ToList();
            int active = subs.Count(x => x.Active);
            var parts = new List<string>();
            if (active > 0) parts.Add(D.SubsText(active));
            if (kids.Count > 0) parts.Add(D.GroupsText(kids.Count));
            string text = parts.Count == 0
                ? L.T("الجروب فاضي، هيتحذف على طول.", "The group is empty and will be deleted right away.")
                : L.T("هيتحذف الجروب ومعاه ", "This deletes the group along with ") + string.Join(L.T(" و", " and "), parts) + L.T(". الحاجة دي مش هترجع تاني.", ". This cannot be undone.");
            Dialogs.Confirm(L.T("حذف \"", "Delete \"") + g.Name + L.T("\"؟", "\"?"), text, L.T("احذف", "Delete"), true, () =>
            {
                foreach (var s in subs) { CloseAlertFor(s); Store.Data.Subs.Remove(s); }
                Store.Data.Groups.RemoveAll(x => ids.Contains(x.Id));
                Main.DropPages(p => ids.Contains(p.NavKey) || (p is EditPage && ids.Contains(((EditPage)p).S.GroupId)));
                Changed();
                Main.Toast(L.T("اتحذف الجروب \"", "Deleted group \"") + g.Name + "\"", false);
            });
        }

        public void ApplyLanguage()
        {
            L.En = Store.Data.Settings.Lang == "en";
            var old = Main;
            bool vis = old.IsVisible;
            var nw = new MainWindow();
            nw.WindowStartupLocation = WindowStartupLocation.Manual;
            nw.Left = old.Left; nw.Top = old.Top; nw.Width = old.Width; nw.Height = old.Height;
            Main = nw;
            Main.OpenSingle(new SettingsPage());
            if (vis) { Main.Show(); if (old.WindowState == WindowState.Maximized) Main.WindowState = WindowState.Maximized; Main.Activate(); }
            old.ForceClose = true;
            old.Close();
            var oldMenu = tray.ContextMenuStrip;
            tray.ContextMenuStrip = BuildMenu();
            if (oldMenu != null) oldMenu.Dispose();
            UpdateTray();
            Main.Toast(L.T("اتغيرت اللغة للعربي ✓", "Language changed to English ✓"), false);
        }

        public void ShowSettings() { Main.OpenSingle(new SettingsPage()); }
        public void ShowHistory() { Main.OpenSingle(new HistoryPage()); }

        public void InstallNow()
        {
            try
            {
                Installer.Install();
                Store.Data.Settings.AutoStart = true;
                Store.Save();
                Program.RelaunchInstalled();
            }
            catch (Exception ex) { Main.Toast(L.T("مقدرتش أثبت البرنامج: ", "Couldn't install: ") + ex.Message, true); }
        }

        public void ExitApp()
        {
            if (Exiting) return;
            Exiting = true;
            foreach (var a in alerts.ToList()) a.Close();
            Sound.Stop();
            tray.Visible = false;
            tray.Dispose();
            try { Main.Close(); } catch { }
            Application.Current.Shutdown();
        }

        // ---------------- self-test screenshots (dev only)
        public void StartSnap(string dir)
        {
            Directory.CreateDirectory(dir);
            Main.ShowActivated = false;
            Main.ShowInTaskbar = false;
            Main.WindowStartupLocation = WindowStartupLocation.Manual;
            Main.Left = -12000; Main.Top = 0;
            Main.Show();
            var tops = Store.Tops();
            var phone = tops.FirstOrDefault(g => g.DefaultCycle == "d28") ?? tops.First();
            var withKids = tops.FirstOrDefault(g => Store.Kids(g.Id).Count > 0) ?? tops.Last();
            var steps = new List<Action>();
            Action<string> cap = n => SavePng(Main, Path.Combine(dir, n + ".png"));
            steps.Add(() => CheckReminders());
            steps.Add(() => cap("01-home"));
            steps.Add(() => { Main.Height = 1900; });
            steps.Add(() => { cap("01b-home-tall"); Main.Current.ScrollTo(900); });
            steps.Add(() => { cap("01d-home-scrolled"); Store.Data.Settings.HomeView = "date"; Main.GoHome(); });
            steps.Add(() => { cap("01c-home-bydate"); Store.Data.Settings.HomeView = null; Main.Height = 800; Main.GoHome(); });
            steps.Add(() => OpenGroup(phone.Id));
            steps.Add(() => cap("02-phone"));
            steps.Add(() => { var s = Store.SubsIn(phone, true).FirstOrDefault(x => !x.AutoRenew); if (s != null) AskPay(s); });
            steps.Add(() => cap("03-pay"));
            steps.Add(() => { Main.CloseModal(); OpenGroup(withKids.Id); });
            steps.Add(() => cap("04-servers"));
            steps.Add(() => { var s = Store.SubsIn(withKids, true).FirstOrDefault(); if (s != null) Edit(s); });
            steps.Add(() => cap("05-edit"));
            steps.Add(() => { Main.Back(); AddNew(phone.Id); });
            steps.Add(() => cap("06-new"));
            steps.Add(() => { Main.Back(); DeleteGroup(withKids); });
            steps.Add(() => cap("07-delete"));
            steps.Add(() => { Main.CloseModal(); AddGroup(withKids.Id); });
            steps.Add(() => cap("08-groupdlg"));
            steps.Add(() => { Main.CloseModal(); Store.Data.Settings.ShowTotals = false; Main.GoHome(); });
            steps.Add(() => { cap("09-totals-off"); Store.Data.Settings.ShowTotals = true; ShowSettings(); });
            steps.Add(() => cap("10-settings"));
            steps.Add(() => ShowHistory());
            steps.Add(() => cap("11-history"));
            steps.Add(() => Main.FocusSearch(Store.Data.Subs.First(x => x.Active).Name.Split(' ')[0]));
            steps.Add(() => cap("11b-search"));
            steps.Add(() => Main.FocusSearch("هتزنر"));
            steps.Add(() => cap("11c-search-none"));
            steps.Add(() => Main.FocusSearch("دولار"));
            steps.Add(() => cap("11d-search-usd"));
            steps.Add(() => { Store.Data.Settings.Lang = "en"; ApplyLanguage(); });
            steps.Add(() => cap("12-en-settings"));
            steps.Add(() => Main.GoHome());
            steps.Add(() => cap("13-en-home"));
            steps.Add(() => { Main.Height = 1900; });
            steps.Add(() => { cap("13b-en-home-tall"); Main.Height = 800; });
            steps.Add(() => OpenGroup(withKids.Id));
            steps.Add(() => cap("14-en-servers"));
            steps.Add(() => { var s = Store.SubsIn(phone, true).FirstOrDefault(x => !x.AutoRenew && x.Recurrence == "days"); if (s != null) AskPay(s); });
            steps.Add(() => cap("15-en-pay"));
            steps.Add(() => { Main.CloseModal(); AddNew(phone.Id); });
            steps.Add(() => cap("16-en-new"));
            steps.Add(() => Main.FocusSearch("hetz"));
            steps.Add(() => cap("17-en-search"));
            steps.Add(() => { Main.Back(); Store.Data.Settings.Lang = "ar"; ApplyLanguage(); Store.Save(); });
            steps.Add(() =>
            {
                int i = 0;
                foreach (var a in alerts.ToList()) SavePng(a, Path.Combine(dir, "alert" + (i++) + ".png"));
                File.WriteAllText(Path.Combine(dir, "info.txt"), "alerts=" + alerts.Count + "\ngroups=" + Store.Data.Groups.Count + "\nsubs=" + Store.Data.Subs.Count);
            });
            steps.Add(() => ExitApp());
            int k = 0;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1400) };
            timer.Tick += (a, e) =>
            {
                if (k >= steps.Count) { timer.Stop(); return; }
                try { steps[k++](); }
                catch (Exception ex) { File.AppendAllText(Path.Combine(dir, "errors.txt"), "step " + (k - 1) + ": " + ex + "\n"); }
            };
            timer.Start();
        }

        static void SavePng(Window w, string path)
        {
            w.UpdateLayout();
            var el = (FrameworkElement)w.Content;
            double width = el.ActualWidth, height = el.ActualHeight;
            var rtb = new RenderTargetBitmap((int)(width * 1.5), (int)(height * 1.5), 144, 144, PixelFormats.Pbgra32);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                if (w is MainWindow) dc.DrawRectangle(Th.B(Th.Bg), null, new Rect(0, 0, width, height));
                else dc.DrawRectangle(Th.B("#30343C"), null, new Rect(0, 0, width, height));
                dc.DrawRectangle(new VisualBrush(el) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, width, height));
            }
            rtb.Render(dv);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Create(path)) enc.Save(fs);
        }
    }

    // ===================================================================== Entry point
    static class Program
    {
        static Mutex mutex;

        public static void RelaunchInstalled()
        {
            try { mutex.ReleaseMutex(); } catch { }
            mutex.Dispose(); mutex = null;
            Process.Start(Installer.InstalledExe);
            Ctl.I.ExitApp();
        }

        static void Log(Exception ex)
        {
            try { File.AppendAllText(Path.Combine(Store.Dir ?? Path.GetTempPath(), "error.log"), DateTime.Now.ToString("s") + "  " + ex + "\r\n\r\n"); } catch { }
        }

        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--make-icon") { IconMaker.WriteIco(args[1]); return; }

            WF.Application.EnableVisualStyles();
            bool snap = args.Length == 2 && args[0] == "--snap";
            bool test = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PR_DATA_DIR"));
            string name = test ? "PaymentReminder_Test" : "PaymentReminder_v1";
            string exitName = "Local\\" + name + "_exit";

            // Running a copy that isn't the installed one while an installed copy exists: open it or update it.
            if (!test && !Installer.IsInstalledCopy() && File.Exists(Installer.InstalledExe))
            {
                if (Installer.SameAsInstalled()) { Process.Start(Installer.InstalledExe); return; }
                if (Msg.Ask(L.T("فيه نسخة تانية من \"مواعيد الدفع\" متثبتة على الجهاز.\nتحب أحدّثها بالنسخة دي؟\n\nاشتراكاتك وإعداداتك هتفضل زي ما هي.", "Another copy of \"Payment Reminder\" is installed on this computer.\nUpdate it with this version?\n\nYour subscriptions and settings stay as they are.")))
                {
                    if (Installer.UpdateInstalled(exitName)) { Process.Start(Installer.InstalledExe); return; }
                    Msg.Warn(L.T("مقدرتش أحدّث النسخة المتثبتة. اقفل البرنامج من أيقونته جنب الساعة (كليك يمين ← خروج) وجرب تاني.", "Couldn't update the installed copy. Close the app from its icon next to the clock (right-click → Exit) and try again."));
                    return;
                }
            }

            bool created;
            mutex = new Mutex(true, "Local\\" + name + "_mutex", out created);
            var showEvt = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\" + name + "_show");
            var exitEvt = new EventWaitHandle(false, EventResetMode.AutoReset, exitName);
            if (!created && !snap) { showEvt.Set(); return; }

            Store.Load();

            if (!test && Installer.IsInstalledCopy()) { Installer.RepairAutoStart(); Store.Save(); }

            if (!test && !Installer.IsInstalledCopy() && !Store.Data.Settings.InstallAsked)
            {
                Store.Data.Settings.InstallAsked = true;
                Store.Save();
                if (Msg.Ask(L.T("أهلاً بيك في \"مواعيد الدفع\"!\n\nتحب أثبت البرنامج على جهازك؟\n• هيتعمل اختصار على سطح المكتب وفي قائمة ابدأ\n• وهيشتغل لوحده مع الويندوز عشان ميفوتكش أي تنبيه", "Welcome to \"Payment Reminder\"!\n\nInstall it on this computer?\n• Adds a shortcut on the desktop and in the Start menu\n• Starts with Windows so you never miss an alert")))
                {
                    try
                    {
                        Installer.Install();
                        Store.Data.Settings.AutoStart = true;
                        Store.Save();
                        mutex.ReleaseMutex(); mutex.Dispose();
                        Process.Start(Installer.InstalledExe);
                        return;
                    }
                    catch (Exception ex) { Msg.Warn(L.T("مقدرتش أثبت البرنامج، هيشتغل من مكانه الحالي.\n", "Couldn't install; it will run from its current location.\n") + ex.Message); }
                }
            }

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources = Res.Load();
            app.DispatcherUnhandledException += (a, e) => { Log(e.Exception); e.Handled = true; };
            bool hidden = snap || args.Contains("--tray");
            new Ctl(hidden, snap, snap ? null : showEvt, snap ? null : exitEvt);
            if (snap) Ctl.I.StartSnap(args[1]);
            app.Run();
            GC.KeepAlive(mutex);
        }
    }
}
