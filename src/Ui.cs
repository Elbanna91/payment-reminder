// UI toolkit: theme, icons, animation, buttons, cards, pills, toggle, dropdown, calendar
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using Shp = System.Windows.Shapes;

namespace PaymentReminder
{
    // ===================================================================== Theme
    static class Th
    {
        public const string Bg = "#0B1020", Side = "#0F1629", SideBorder = "#1E2A44";
        public const string Card = "#131B30", CardBorder = "#1F2B47", CardHover = "#3D4F7A";
        public const string Text = "#E6EAF2", Muted = "#8A96AD", Muted2 = "#7F8BA6", Dim = "#6B7894", Soft = "#1C2540", SoftHover = "#273256", SoftText = "#C9D1E3";
        public const string Accent = "#4F6BFF", AccentHover = "#6A82FF", AccentText = "#9DB2FF", Link = "#8FA8FF";
        public const string Sel = "#1B2646", NavHover = "#18213B";
        public const string Input = "#0F1629", InputBorder = "#26345A", PillOn = "#26357A", PillOnBorder = "#5B78FF";
        public const string Green = "#1F9D6B", GreenHover = "#25B47B";
        public const string Red = "#F87171", Orange = "#FB923C", Amber = "#FBBF24", Ok = "#34D399", Auto = "#7DA2FF";
        public const string Modal = "#141D33", ModalBorder = "#2A3756", Menu = "#1A2440", MenuBorder = "#2C3A5E";
        public const string InfoBg = "#10253F", InfoBorder = "#1E4170", InfoText = "#A9C4FF";
        public const string Danger = "#DC4B5C", DangerHover = "#E8677A";
        public const string Badge = "#1A2440", Chip = "#1C2744", ChipText = "#A9B8DA", AutoChip = "#16284A", Track = "#1C2540";

        public static readonly FontFamily Font = new FontFamily("Segoe UI");
        static readonly Dictionary<string, SolidColorBrush> cache = new Dictionary<string, SolidColorBrush>();

        public static Color C(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
        public static SolidColorBrush B(string hex)
        {
            SolidColorBrush b;
            if (!cache.TryGetValue(hex, out b)) { b = new SolidColorBrush(C(hex)); b.Freeze(); cache[hex] = b; }
            return b;
        }
        public static string Hex(int argb) { return "#" + ((uint)argb).ToString("X8").Substring(2); }
        public static string Alpha(string hex6, int a) { return "#" + a.ToString("X2") + hex6.TrimStart('#').Substring(hex6.TrimStart('#').Length - 6); }
    }

    // ===================================================================== Icons (24x24 stroke paths)
    static class Ico
    {
        public const string Clock = "M 20,13 A 8,8 0 1 1 4,13 A 8,8 0 1 1 20,13 Z M 12,9 V 13 L 14.5,15";
        public const string Home = "M 3,11 L 12,4 L 21,11 V 20 A 1,1 0 0 1 20,21 H 15 V 15 H 9 V 21 H 4 A 1,1 0 0 1 3,20 Z";
        public const string Eye = "M 2,12 C 2,12 5.5,5 12,5 C 18.5,5 22,12 22,12 C 22,12 18.5,19 12,19 C 5.5,19 2,12 2,12 Z M 15,12 A 3,3 0 1 1 9,12 A 3,3 0 1 1 15,12 Z";
        public const string Chevron = "M 6,9 L 12,15 L 18,9";
        public const string Next = "M 9,6 L 15,12 L 9,18";
        public const string Prev = "M 15,6 L 9,12 L 15,18";
        public const string Plus = "M 12,5 V 19 M 5,12 H 19";
        public const string Edit = "M 4,20 H 8 L 19,9 L 15,5 L 4,16 Z M 13.5,6.5 L 17.5,10.5";
        public const string Trash = "M 4,7 H 20 M 9,7 V 4 H 15 V 7 M 6,7 L 7,20 H 17 L 18,7 M 10,11 V 16 M 14,11 V 16";
        public const string List = "M 8,6 H 20 M 8,12 H 20 M 8,18 H 20 M 4,6 H 4.5 M 4,12 H 4.5 M 4,18 H 4.5";
        public const string Gear = "M 15,12 A 3,3 0 1 1 9,12 A 3,3 0 1 1 15,12 Z M 12,2 V 5 M 12,19 V 22 M 2,12 H 5 M 19,12 H 22 M 4.9,4.9 L 7,7 M 17,17 L 19.1,19.1 M 4.9,19.1 L 7,17 M 17,7 L 19.1,4.9";
        public const string Calendar = "M 4,6 H 20 V 20 H 4 Z M 4,10 H 20 M 8,3 V 7 M 16,3 V 7";
        public const string Check = "M 5,12 L 10,17 L 19,7";
        public const string Close = "M 6,6 L 18,18 M 18,6 L 6,18";
        public const string Search = "M 17,11 A 6,6 0 1 1 5,11 A 6,6 0 1 1 17,11 Z M 15.5,15.5 L 20,20";
        public const string Bell = "M 6,16 V 11 A 6,6 0 0 1 18,11 V 16 L 20,18 H 4 Z M 10,21 H 14";
    }

    // ===================================================================== XAML resources (implicit styles)
    static class Res
    {
        const string Xaml = @"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style TargetType='TextBox'>
    <Setter Property='Background' Value='#0F1629'/>
    <Setter Property='Foreground' Value='#E6EAF2'/>
    <Setter Property='BorderBrush' Value='#26345A'/>
    <Setter Property='CaretBrush' Value='#E6EAF2'/>
    <Setter Property='SelectionBrush' Value='#5B78FF'/>
    <Setter Property='FontSize' Value='15'/>
    <Setter Property='Padding' Value='11,0'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='TextBox'>
          <Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='10'>
            <ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}' VerticalAlignment='{TemplateBinding VerticalContentAlignment}' Focusable='False'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#5B78FF'/></Trigger>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#121B33'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.5'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='10'/>
    <Setter Property='MinWidth' Value='10'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Grid Background='Transparent'>
            <Track x:Name='PART_Track' IsDirectionReversed='True'>
              <Track.Thumb>
                <Thumb>
                  <Thumb.Template>
                    <ControlTemplate TargetType='Thumb'>
                      <Border x:Name='t' Background='#2A3756' CornerRadius='4' Margin='2,2,2,2'/>
                      <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='t' Property='Background' Value='#3D4F7A'/></Trigger>
                      </ControlTemplate.Triggers>
                    </ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style TargetType='ToolTip'>
    <Setter Property='Background' Value='#1A2440'/>
    <Setter Property='Foreground' Value='#E6EAF2'/>
    <Setter Property='BorderBrush' Value='#2C3A5E'/>
    <Setter Property='FontSize' Value='13'/>
    <Setter Property='Padding' Value='10,6'/>
  </Style>
</ResourceDictionary>";

        public static ResourceDictionary Load() { return (ResourceDictionary)XamlReader.Parse(Xaml); }
    }

    // ===================================================================== Animation helpers
    static class Anim
    {
        public static readonly IEasingFunction Ease = new QuarticEase { EasingMode = EasingMode.EaseOut };

        public static void To(IAnimatable t, DependencyProperty dp, double to, double ms, double delay)
        {
            var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = Ease, BeginTime = TimeSpan.FromMilliseconds(delay) };
            t.BeginAnimation(dp, a);
        }
        public static void To(IAnimatable t, DependencyProperty dp, double to, double ms) { To(t, dp, to, ms, 0); }
        public static void Color(SolidColorBrush b, Color to, double ms)
        {
            b.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = Ease });
        }

        // [0] = entrance transform, [1] = hover transform
        public static TranslateTransform[] Tx(UIElement e)
        {
            var g = e.RenderTransform as TransformGroup;
            if (g == null || g.Children.Count < 2 || !(g.Children[0] is TranslateTransform))
            {
                g = new TransformGroup();
                g.Children.Add(new TranslateTransform());
                g.Children.Add(new TranslateTransform());
                e.RenderTransform = g;
            }
            return new[] { (TranslateTransform)g.Children[0], (TranslateTransform)g.Children[1] };
        }

        public static void FadeUp(UIElement e, double delay)
        {
            var t = Tx(e)[0];
            e.Opacity = 0; t.Y = 16;
            To(e, UIElement.OpacityProperty, 1, 550, delay);
            To(t, TranslateTransform.YProperty, 0, 550, delay);
        }
        public static void Fade(UIElement e, double ms)
        {
            e.Opacity = 0;
            To(e, UIElement.OpacityProperty, 1, ms, 0);
        }
        public static void SlideIn(UIElement e)
        {
            var t = Tx(e)[0];
            e.Opacity = 0; t.X = 28;
            To(e, UIElement.OpacityProperty, 1, 450, 0);
            To(t, TranslateTransform.XProperty, 0, 450, 0);
        }
        public static void Pop(FrameworkElement e)
        {
            var s = new ScaleTransform(0.92, 0.92);
            e.RenderTransformOrigin = new Point(0.5, 0.3);
            e.RenderTransform = s;
            e.Opacity = 0;
            To(e, UIElement.OpacityProperty, 1, 300, 0);
            To(s, ScaleTransform.ScaleXProperty, 1, 300, 0);
            To(s, ScaleTransform.ScaleYProperty, 1, 300, 0);
        }

        // hover lift: translate -4, shadow, border color
        public static void Lift(Border b)
        {
            var hover = Tx(b)[1];
            var fx = new DropShadowEffect { Color = Colors.Black, BlurRadius = 34, ShadowDepth = 12, Direction = 270, Opacity = 0 };
            b.Effect = fx;
            var bb = b.BorderBrush as SolidColorBrush;
            if (bb == null || bb.IsFrozen) { bb = new SolidColorBrush(bb != null ? bb.Color : Th.C(Th.CardBorder)); b.BorderBrush = bb; }
            Color normal = bb.Color, hot = Th.C(Th.CardHover);
            b.MouseEnter += (a, e) =>
            {
                To(hover, TranslateTransform.YProperty, -4, 200);
                To(fx, DropShadowEffect.OpacityProperty, 0.4, 200);
                Color(bb, hot, 200);
            };
            b.MouseLeave += (a, e) =>
            {
                To(hover, TranslateTransform.YProperty, 0, 250);
                To(fx, DropShadowEffect.OpacityProperty, 0, 250);
                Color(bb, normal, 250);
            };
        }
    }

    // ===================================================================== Clickable border with hover + press animation
    class Btn : Border
    {
        public event Action Click;
        readonly SolidColorBrush bg;
        Color normal, hover;
        readonly ScaleTransform press = new ScaleTransform(1, 1);
        bool down;

        public Btn(UIElement content, string bgHex, string hoverHex)
        {
            Color h = hoverHex != null ? Th.C(hoverHex) : (bgHex != null ? Th.C(bgHex) : Colors.Transparent);
            normal = bgHex != null ? Th.C(bgHex) : System.Windows.Media.Color.FromArgb(0, h.R, h.G, h.B);
            hover = h;
            bg = new SolidColorBrush(normal);
            Background = bg;
            Child = content;
            Cursor = Cursors.Hand;
            CornerRadius = new CornerRadius(10);
            Focusable = false;
            var tg = new TransformGroup();
            tg.Children.Add(new TranslateTransform()); tg.Children.Add(new TranslateTransform()); tg.Children.Add(press);
            RenderTransform = tg;
            RenderTransformOrigin = new Point(0.5, 0.5);
            MouseEnter += (a, e) => Anim.Color(bg, hover, 150);
            MouseLeave += (a, e) => { Anim.Color(bg, normal, 200); if (down) { down = false; Anim.To(press, ScaleTransform.ScaleXProperty, 1, 120); Anim.To(press, ScaleTransform.ScaleYProperty, 1, 120); } };
            MouseLeftButtonDown += (a, e) =>
            {
                down = true;
                Anim.To(press, ScaleTransform.ScaleXProperty, 0.97, 90);
                Anim.To(press, ScaleTransform.ScaleYProperty, 0.97, 90);
                e.Handled = true;
            };
            MouseLeftButtonUp += (a, e) =>
            {
                if (!down) return;
                down = false;
                Anim.To(press, ScaleTransform.ScaleXProperty, 1, 140);
                Anim.To(press, ScaleTransform.ScaleYProperty, 1, 140);
                e.Handled = true;
                if (Click != null) Click();
            };
        }

        public void SetColors(string bgHex, string hoverHex)
        {
            Color h = Th.C(hoverHex ?? bgHex);
            normal = bgHex != null ? Th.C(bgHex) : System.Windows.Media.Color.FromArgb(0, h.R, h.G, h.B);
            hover = h;
            Anim.Color(bg, IsMouseOver ? hover : normal, 200);
        }
        public void Fire() { if (Click != null) Click(); }
    }

    // ===================================================================== Factory helpers
    static class U
    {
        public static TextBlock T(string text, double size, string color, FontWeight w)
        {
            return new TextBlock { Text = text, FontSize = size, Foreground = Th.B(color), FontWeight = w, TextWrapping = TextWrapping.NoWrap };
        }
        public static TextBlock T(string text, double size, string color) { return T(text, size, color, FontWeights.Normal); }
        public static TextBlock Wrap(string text, double size, string color)
        {
            var t = T(text, size, color); t.TextWrapping = TextWrapping.Wrap; t.LineHeight = size * 1.6; return t;
        }
        public static TextBlock Ell(TextBlock t) { t.TextTrimming = TextTrimming.CharacterEllipsis; return t; }

        public static FrameworkElement Icon(string data, double size, string color, double stroke)
        {
            var p = new Shp.Path
            {
                Data = Geometry.Parse(data), Stroke = Th.B(color), StrokeThickness = stroke,
                StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            };
            var c = new Canvas { Width = 24, Height = 24 };
            c.Children.Add(p);
            return new Viewbox { Width = size, Height = size, Child = c, VerticalAlignment = VerticalAlignment.Center };
        }

        public static StackPanel Row(params UIElement[] items)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var i in items) sp.Children.Add(i);
            return sp;
        }
        public static StackPanel Col(params UIElement[] items)
        {
            var sp = new StackPanel();
            foreach (var i in items) sp.Children.Add(i);
            return sp;
        }
        public static T M<T>(T e, double l, double t, double r, double b) where T : FrameworkElement
        {
            e.Margin = new Thickness(l, t, r, b); return e;
        }

        static Btn TextBtn(string text, string bg, string hover, string fg, double size, FontWeight w, Thickness pad, string icon)
        {
            UIElement content;
            var tb = T(text, size, fg, w);
            tb.VerticalAlignment = VerticalAlignment.Center;
            if (icon != null)
            {
                var r = Row(M(Icon(icon, size + 1, fg, 2.2), 0, 0, 0, 0), M(tb, 8, 0, 0, 0));
                content = r;
            }
            else content = tb;
            var b = new Btn(content, bg, hover) { Padding = pad, CornerRadius = new CornerRadius(12) };
            ((FrameworkElement)content).HorizontalAlignment = HorizontalAlignment.Center;
            return b;
        }
        public static Btn Primary(string text, string icon)
        {
            var b = TextBtn(text, Th.Accent, Th.AccentHover, "#FFFFFF", 15, FontWeights.SemiBold, new Thickness(22, 12, 22, 12), icon);
            b.Effect = new DropShadowEffect { Color = Th.C(Th.Accent), BlurRadius = 24, ShadowDepth = 6, Direction = 270, Opacity = 0.35 };
            return b;
        }
        public static Btn Primary(string text) { return Primary(text, null); }
        public static Btn GreenBtn(string text) { return TextBtn(text, Th.Green, Th.GreenHover, "#FFFFFF", 14.5, FontWeights.SemiBold, new Thickness(18, 10, 18, 10), null); }
        public static Btn Ghost(string text) { return TextBtn(text, Th.Soft, Th.SoftHover, Th.SoftText, 14.5, FontWeights.Normal, new Thickness(18, 10, 18, 10), null); }
        public static Btn Ghost(string text, string icon) { return TextBtn(text, Th.Soft, Th.SoftHover, Th.SoftText, 14, FontWeights.Normal, new Thickness(14, 9, 14, 9), icon); }
        public static Btn DangerBtn(string text) { return TextBtn(text, Th.Danger, Th.DangerHover, "#FFFFFF", 15, FontWeights.SemiBold, new Thickness(18, 12, 18, 12), null); }
        public static Btn DangerGhost(string text, string icon) { return TextBtn(text, null, "#3A1E2A", Th.Red, 14, FontWeights.Normal, new Thickness(14, 9, 14, 9), icon); }
        public static Btn IconBtn(string icon, string color, double size, string tip)
        {
            var b = new Btn(Icon(icon, size, color, 2), null, Th.SoftHover) { Padding = new Thickness(8), CornerRadius = new CornerRadius(9) };
            if (tip != null) b.ToolTip = tip;
            return b;
        }

        public static Border Card(double radius, Thickness pad, bool lift)
        {
            var b = new Border
            {
                Background = Th.B(Th.Card), BorderBrush = new SolidColorBrush(Th.C(Th.CardBorder)), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(radius), Padding = pad
            };
            if (lift) Anim.Lift(b);
            return b;
        }

        public static Border Chip(string text, string bg, string fg)
        {
            return new Border
            {
                Background = Th.B(bg), CornerRadius = new CornerRadius(99), Padding = new Thickness(10, 3, 10, 4), Margin = new Thickness(0, 0, 6, 4),
                Child = T(text, 12, fg)
            };
        }

        public static Border Dot(string hex, double size)
        {
            return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size / 2), Background = Th.B(hex), VerticalAlignment = VerticalAlignment.Center };
        }

        public static TextBlock Label(string text)
        {
            return M(T(text, 14, Th.Text, FontWeights.SemiBold), 0, 0, 0, 8);
        }

        public static TextBox Input(string text)
        {
            return new TextBox { Text = text ?? "", FlowDirection = L.Dir, Height = 44, VerticalContentAlignment = VerticalAlignment.Center };
        }

        public static void LinkClick(Border link, Action click)
        {
            link.MouseLeftButtonUp += (a, e) => { e.Handled = true; click(); };
        }

        public static Border Link(string text, Action click)
        {
            var t = T(text, 13.5, Th.Link);
            var b = new Border { Child = t, Cursor = Cursors.Hand, Background = Brushes.Transparent };
            b.MouseEnter += (a, e) => t.TextDecorations = TextDecorations.Underline;
            b.MouseLeave += (a, e) => t.TextDecorations = null;
            b.MouseLeftButtonUp += (a, e) => { e.Handled = true; if (click != null) click(); };
            return b;
        }

        public static Grid Cols(params object[] defs)   // "*", "auto", or a number
        {
            var g = new Grid();
            foreach (var d in defs)
            {
                GridLength len;
                string s = d as string;
                if (s == "*") len = new GridLength(1, GridUnitType.Star);
                else if (s == "auto") len = GridLength.Auto;
                else len = new GridLength(Convert.ToDouble(d));
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = len });
            }
            return g;
        }
        public static T At<T>(Grid g, T e, int col) where T : UIElement
        {
            Grid.SetColumn(e, col); g.Children.Add(e); return e;
        }

        // progress bar that grows from the start side
        public static Grid Bar(double pct, string color, bool animate)
        {
            var g = new Grid { Height = 6, Margin = new Thickness(0, 14, 0, 0) };
            g.Children.Add(new Border { Background = Th.B(Th.Track), CornerRadius = new CornerRadius(3) });
            var inner = Cols("*", "*");
            inner.ColumnDefinitions[0].Width = new GridLength(Math.Max(0.0001, pct), GridUnitType.Star);
            inner.ColumnDefinitions[1].Width = new GridLength(Math.Max(0.0001, 1 - pct), GridUnitType.Star);
            var fill = new Border { Background = Th.B(color), CornerRadius = new CornerRadius(3) };
            var sc = new ScaleTransform(animate ? 0 : 1, 1);
            fill.RenderTransform = sc;
            fill.RenderTransformOrigin = new Point(0, 0.5);
            if (animate) fill.Loaded += (a, e) => Anim.To(sc, ScaleTransform.ScaleXProperty, 1, 1100, 120);
            At(inner, fill, 0);
            g.Children.Add(inner);
            return g;
        }

        public static Border Dashed(UIElement content, double radius)
        {
            var b = new Border { CornerRadius = new CornerRadius(radius), Child = content, Padding = new Thickness(30) };
            var rect = new Shp.Rectangle { Stroke = Th.B(Th.ModalBorder), StrokeDashArray = new DoubleCollection { 5, 4 }, StrokeThickness = 1.2, RadiusX = radius, RadiusY = radius };
            var vb = new VisualBrush(rect) { Stretch = Stretch.Fill };
            b.BorderBrush = vb; b.BorderThickness = new Thickness(1.2);
            rect.SetBinding(FrameworkElement.WidthProperty, new System.Windows.Data.Binding("ActualWidth") { Source = b });
            rect.SetBinding(FrameworkElement.HeightProperty, new System.Windows.Data.Binding("ActualHeight") { Source = b });
            return b;
        }
    }

    // ===================================================================== Pills (single or multi select)
    class PillGroup : WrapPanel
    {
        public event Action Changed;
        public readonly List<string> Selected = new List<string>();
        readonly bool multi;
        readonly Dictionary<string, Btn> btns = new Dictionary<string, Btn>();

        public PillGroup(IList<KeyValuePair<string, string>> items, IEnumerable<string> selected, bool multi)
        {
            this.multi = multi;
            Selected.AddRange(selected.Where(x => x != null));
            foreach (var kv in items)
            {
                string code = kv.Key;
                var b = new Btn(U.T(kv.Value, 14, Th.Text), Th.Input, Th.NavHover)
                {
                    Padding = new Thickness(16, 9, 16, 10), Margin = new Thickness(0, 0, 8, 8), BorderThickness = new Thickness(1)
                };
                b.Click += () =>
                {
                    if (this.multi) { if (Selected.Contains(code)) Selected.Remove(code); else Selected.Add(code); }
                    else { Selected.Clear(); Selected.Add(code); }
                    Paint();
                    if (Changed != null) Changed();
                };
                btns[code] = b;
                Children.Add(b);
            }
            Paint();
        }
        public string Value { get { return Selected.Count > 0 ? Selected[0] : null; } }
        public void Set(string code) { Selected.Clear(); if (code != null) Selected.Add(code); Paint(); }
        void Paint()
        {
            foreach (var kv in btns)
            {
                bool on = Selected.Contains(kv.Key);
                kv.Value.SetColors(on ? Th.PillOn : Th.Input, on ? "#2C3E8C" : Th.NavHover);
                kv.Value.BorderBrush = Th.B(on ? Th.PillOnBorder : Th.InputBorder);
            }
        }
    }

    // ===================================================================== Toggle switch
    class Toggle : Border
    {
        public bool On;
        readonly SolidColorBrush track;
        readonly Shp.Ellipse knob;
        public Toggle(bool on)
        {
            On = on;
            Width = 46; Height = 26; CornerRadius = new CornerRadius(13);
            track = new SolidColorBrush(Th.C(on ? Th.Accent : "#2A3756"));
            Background = track;
            knob = new Shp.Ellipse { Width = 20, Height = 20, Fill = Brushes.White };
            var c = new Canvas();
            c.Children.Add(knob);
            Canvas.SetTop(knob, 3);
            Canvas.SetLeft(knob, on ? 23 : 3);
            Child = c;
            VerticalAlignment = VerticalAlignment.Center;
        }
        public void Set(bool on)
        {
            On = on;
            Anim.Color(track, Th.C(on ? Th.Accent : "#2A3756"), 200);
            Anim.To(knob, Canvas.LeftProperty, on ? 23 : 3, 220);
        }
    }

    // A full-width row: title + hint, with a toggle at the end
    class ToggleRow : Btn
    {
        public readonly Toggle Sw;
        public event Action Changed;
        bool enabled = true;
        public ToggleRow(string title, string hint, bool on) : base(null, Th.Input, Th.NavHover)
        {
            Sw = new Toggle(on);
            var g = U.Cols("*", "auto");
            var txt = U.Col(U.T(title, 14.5, Th.Text, FontWeights.SemiBold));
            if (hint != null) txt.Children.Add(U.M(U.T(hint, 12.5, Th.Muted2), 0, 2, 0, 0));
            U.At(g, txt, 0);
            U.At(g, Sw, 1);
            Child = g;
            Padding = new Thickness(16, 13, 16, 13);
            CornerRadius = new CornerRadius(12);
            BorderBrush = Th.B(Th.InputBorder);
            BorderThickness = new Thickness(1);
            Click += () => { if (!enabled) return; Sw.Set(!Sw.On); if (Changed != null) Changed(); };
        }
        public bool On { get { return Sw.On; } set { Sw.Set(value); } }
        public void SetEnabled(bool e) { enabled = e; Opacity = e ? 1 : 0.45; Cursor = e ? Cursors.Hand : Cursors.Arrow; }
    }

    // ===================================================================== Popup menu helper
    static class Pop
    {
        public static Popup Open(UIElement target, FrameworkElement content, PlacementMode placement)
        {
            var box = new Border
            {
                Background = Th.B(Th.Menu), BorderBrush = Th.B(Th.MenuBorder), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12), Padding = new Thickness(6), Child = content, Margin = new Thickness(0, 4, 0, 24),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 30, ShadowDepth = 10, Direction = 270, Opacity = 0.5 },
                FlowDirection = L.Dir
            };
            TextElement.SetFontFamily(box, Th.Font);
            var p = new Popup { PlacementTarget = target, Placement = placement, StaysOpen = false, AllowsTransparency = true, Child = box };
            p.IsOpen = true;
            Anim.Pop(box);
            return p;
        }
        public static Btn Item(string text, string color, Action click, Popup[] holder)
        {
            var b = new Btn(U.T(text, 14, color), null, Th.SoftHover) { Padding = new Thickness(12, 9, 12, 9), CornerRadius = new CornerRadius(8) };
            b.Click += () => { if (holder[0] != null) holder[0].IsOpen = false; click(); };
            return b;
        }
    }

    // ===================================================================== Dropdown (custom, dark)
    class Dropdown : Btn
    {
        public event Action Changed;
        public string Value;
        readonly List<KeyValuePair<string, string>> items;
        readonly TextBlock label;
        Popup pop;

        public Dropdown(List<KeyValuePair<string, string>> items, string value) : base(null, Th.Input, "#121B33")
        {
            this.items = items;
            Value = value;
            label = U.Ell(U.T("", 15, Th.Text));
            label.VerticalAlignment = VerticalAlignment.Center;
            var g = U.Cols("*", "auto");
            U.At(g, label, 0);
            U.At(g, U.Icon(Ico.Chevron, 14, Th.Muted2, 2.5), 1);
            Child = g;
            Padding = new Thickness(14, 11, 14, 11);
            BorderBrush = Th.B(Th.InputBorder);
            BorderThickness = new Thickness(1);
            Paint();
            Click += Open;
        }
        void Paint()
        {
            var it = items.FirstOrDefault(x => x.Key == Value);
            label.Text = it.Value ?? "—";
        }
        public void SetValue(string v) { Value = v; Paint(); }
        void Open()
        {
            var list = new StackPanel { Width = Math.Max(160, ActualWidth - 14) };
            var holder = new Popup[1];
            foreach (var kv in items)
            {
                string k = kv.Key;
                bool sel = k == Value;
                var b = Pop.Item(kv.Value, sel ? Th.AccentText : Th.Text, () => { Value = k; Paint(); if (Changed != null) Changed(); }, holder);
                if (sel) b.SetColors(Th.Sel, Th.SoftHover);
                list.Children.Add(b);
            }
            var sv = new ScrollViewer { Content = list, MaxHeight = 330, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            pop = Pop.Open(this, sv, PlacementMode.Bottom);
            holder[0] = pop;
        }
    }

    // ===================================================================== Calendar (week starts Saturday)
    class CalendarView : StackPanel
    {
        public event Action Picked;
        public DateTime Selected;
        DateTime month;
        readonly DateTime? max;
        readonly TextBlock title;
        readonly UniformGrid days;
        static string[] DayNames
        {
            get
            {
                return L.En ? new[] { "Sat", "Sun", "Mon", "Tue", "Wed", "Thu", "Fri" }
                            : new[] { "سبت", "حد", "اتنين", "تلات", "أربع", "خميس", "جمعة" };
            }
        }

        public CalendarView(DateTime selected, DateTime? max)
        {
            Selected = selected.Date;
            this.max = max;
            month = new DateTime(Selected.Year, Selected.Month, 1);
            var head = U.Cols("auto", "*", "auto");
            var prev = U.IconBtn(Ico.Prev, Th.SoftText, 16, L.T("الشهر اللي فات", "Previous month"));
            var next = U.IconBtn(Ico.Next, Th.SoftText, 16, L.T("الشهر الجاي", "Next month"));
            prev.Click += () => { month = month.AddMonths(-1); Render(); };
            next.Click += () => { month = month.AddMonths(1); Render(); };
            title = U.T("", 15, Th.Text, FontWeights.SemiBold);
            title.HorizontalAlignment = HorizontalAlignment.Center; title.VerticalAlignment = VerticalAlignment.Center;
            U.At(head, prev, 0); U.At(head, title, 1); U.At(head, next, 2);
            Children.Add(head);
            var names = new UniformGrid { Columns = 7, Margin = new Thickness(0, 8, 0, 4) };
            foreach (var n in DayNames) { var t = U.T(n, 12, Th.Dim); t.HorizontalAlignment = HorizontalAlignment.Center; names.Children.Add(t); }
            Children.Add(names);
            days = new UniformGrid { Columns = 7 };
            Children.Add(days);
            Render();
        }

        void Render()
        {
            title.Text = D.MonthName(month.Month) + " " + month.Year;
            days.Children.Clear();
            int offset = ((int)month.DayOfWeek + 1) % 7;   // Saturday = 0
            for (int i = 0; i < offset; i++) days.Children.Add(new Border());
            int dim = DateTime.DaysInMonth(month.Year, month.Month);
            DateTime today = DateTime.Today;
            for (int d = 1; d <= dim; d++)
            {
                DateTime day = new DateTime(month.Year, month.Month, d);
                bool disabled = max.HasValue && day > max.Value;
                bool sel = day == Selected;
                string fg = disabled ? "#3A4562" : (sel ? "#FFFFFF" : (day == today ? Th.AccentText : Th.Text));
                var t = U.T(d.ToString(), 14, fg, sel || day == today ? FontWeights.SemiBold : FontWeights.Normal);
                t.HorizontalAlignment = HorizontalAlignment.Center;
                var b = new Btn(t, sel ? Th.Accent : null, disabled ? null : (sel ? Th.AccentHover : Th.SoftHover))
                {
                    Height = 36, Margin = new Thickness(2), CornerRadius = new CornerRadius(9), Padding = new Thickness(0, 8, 0, 0)
                };
                if (day == today && !sel) { b.BorderBrush = Th.B("#34437A"); b.BorderThickness = new Thickness(1); }
                if (disabled) b.Cursor = Cursors.Arrow;
                else b.Click += () => { Selected = day; Render(); if (Picked != null) Picked(); };
                days.Children.Add(b);
            }
        }
    }

    // A field that shows a date and opens a calendar popup
    class DateField : Btn
    {
        public event Action Changed;
        public DateTime Value;
        readonly DateTime? max;
        readonly TextBlock label;
        public DateField(DateTime value, DateTime? max) : base(null, Th.Input, "#121B33")
        {
            Value = value.Date;
            this.max = max;
            label = U.T("", 15, Th.Text);
            label.VerticalAlignment = VerticalAlignment.Center;
            var g = U.Cols("*", "auto");
            U.At(g, label, 0);
            U.At(g, U.Icon(Ico.Calendar, 16, Th.Muted2, 2), 1);
            Child = g;
            Padding = new Thickness(14, 11, 14, 11);
            BorderBrush = Th.B(Th.InputBorder);
            BorderThickness = new Thickness(1);
            Paint();
            Click += Open;
        }
        void Paint() { label.Text = D.Pretty(Value); }
        void Open()
        {
            var cal = new CalendarView(Value, max) { Width = 300 };
            var p = Pop.Open(this, cal, PlacementMode.Bottom);
            cal.Picked += () => { Value = cal.Selected; Paint(); p.IsOpen = false; if (Changed != null) Changed(); };
        }
    }
}
