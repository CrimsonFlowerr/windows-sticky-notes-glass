using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;

internal sealed class NoteShape
{
    private const double WindowScale = 1.08;
    public readonly string Name;
    public readonly Geometry Outline;
    public readonly Thickness Inset;
    public readonly double Width;
    public readonly double Height;

    private NoteShape(string name, Geometry outline, Thickness inset, double width = 360, double height = 340)
    {
        Name = name;
        Outline = outline.Clone();
        Outline.Transform = new ScaleTransform(WindowScale, WindowScale);
        Outline.Freeze();
        Inset = new Thickness(Math.Round(inset.Left * WindowScale), Math.Round(inset.Top * WindowScale),
            Math.Round(inset.Right * WindowScale), Math.Round(inset.Bottom * WindowScale));
        Width = Math.Ceiling(width * WindowScale);
        Height = Math.Ceiling(height * WindowScale);
    }

    private static Geometry Curve(string path) { return Geometry.Parse(path); }

    public static readonly NoteShape[] All =
    {
        new NoteShape("Rounded", new RectangleGeometry(new Rect(3, 3, 354, 334), 32, 32), new Thickness(27, 18, 27, 24)),
        new NoteShape("Heart", Curve("M208,72 C168,-13 29,-12 10,84 C-18,246 75,350 208,448 C341,350 434,246 406,84 C387,-12 248,-13 208,72 Z"), new Thickness(104, 84, 104, 116), 416, 454),
        new NoteShape("Cloud", Curve("M54,285 C-9,269 -9,176 28,147 C8,89 56,44 96,52 C113,3 182,-10 214,29 C264,5 313,39 314,86 C357,106 367,168 344,202 C358,244 337,281 306,294 C244,318 110,318 54,285 Z"), new Thickness(50, 70, 50, 56)),
        new NoteShape("Flower", Curve("M180,29 C229,-15 288,21 284,70 C343,69 374,124 340,170 C374,216 343,271 284,270 C288,319 229,355 180,311 C131,355 72,319 76,270 C17,271 -14,216 20,170 C-14,124 17,69 76,70 C72,21 131,-15 180,29 Z"), new Thickness(81, 51, 81, 51)),
        new NoteShape("Pebble", Curve("M177,16 C275,-2 350,43 355,137 C361,244 306,322 198,332 C94,345 9,311 5,218 C0,124 73,35 177,16 Z"), new Thickness(89, 58, 43, 56))
    };

    public static NoteShape Find(string name)
    {
        foreach (var shape in All)
            if (shape.Name == name)
                return shape;
        return All[0];
    }
}

internal static class Glass
{
    public const string CloseSymbol = "M 3,3 L 9,9 M 9,3 L 3,9";
    public const string PlusSymbol = "M 2,6 L 10,6 M 6,2 L 6,10";

    public static readonly string[] Modes = { "Note", "Checklist", "Daily plan" };
    internal sealed class Shade
    {
        public readonly string Name;
        public readonly Color Color;

        public Shade(string name, string hex)
        {
            Name = name;
            Color = (Color)ColorConverter.ConvertFromString(hex);
        }
    }

    // Keep the original five slots stable for saved notes.
    public static readonly Shade[] Palette =
    {
        new Shade("Rose", "#F0BEC1"), new Shade("Lilac", "#513559"), new Shade("Mint", "#628A7A"),
        new Shade("Butter", "#F0E99E"), new Shade("Sky", "#8EABC4"),
        new Shade("Mulberry", "#63405C"), new Shade("Apricot", "#FFD297"), new Shade("Marigold", "#E79041"),
        new Shade("Burnt orange", "#C65A11"), new Shade("Brick", "#6D1703"),
        new Shade("Orchid", "#78436D"), new Shade("Dusty rose", "#A15D5C"), new Shade("Caramel", "#C28753"),
        new Shade("Honey", "#DDBB6A"), new Shade("Sage", "#A3B87B"),
        new Shade("Coral", "#EF7572"), new Shade("Raspberry", "#E6819F"), new Shade("Petal", "#F4A0C2"),
        new Shade("Biscuit", "#E9C6A6"), new Shade("Vanilla", "#FEE4C1")
    };
    public static readonly Brush Ink = Brush("#332940");
    public static readonly Brush Muted = Brush("#64566F");
    public static readonly Brush Wash = Brush("#75FFFFFF");
    public static readonly Brush Selected = Brush("#FFE9E0FA");

    public static SolidColorBrush Brush(string hex)
    {
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    }

    private static Color Pastel(Color color, double strength, byte opacity)
    {
        double red = 249 + (color.R - 249) * strength;
        double green = 246 + (color.G - 246) * strength;
        double blue = 244 + (color.B - 244) * strength;
        double luminance = .213 * red + .715 * green + .072 * blue;
        // Increase chroma independently of lightness and keep dark shades readable.
        double baseLevel = Math.Max(162, luminance);
        return Color.FromArgb(opacity,
            VibrantChannel(red, luminance, baseLevel),
            VibrantChannel(green, luminance, baseLevel),
            VibrantChannel(blue, luminance, baseLevel));
    }
    private static byte VibrantChannel(double channel, double luminance, double baseLevel)
    {
        return (byte)Math.Max(0, Math.Min(255, Math.Round(baseLevel + 1.45 * (channel - luminance))));
    }
    public static Brush Surface(int tone)
    {
        var color = Palette[Math.Max(0, Math.Min(Palette.Length - 1, tone))].Color;
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(.85, 1) };
        brush.GradientStops.Add(new GradientStop(Pastel(color, .30, 249), 0));
        brush.GradientStops.Add(new GradientStop(Pastel(color, .66, 244), .78));
        brush.GradientStops.Add(new GradientStop(Pastel(color, .77, 237), 1));
        return brush;
    }
    public static void SetWindow(Window window, Notebook notebook, double width, double height)
    {
        window.Icon = notebook.Icon;
        window.Width = width;
        window.Height = height;
        window.WindowStyle = WindowStyle.None;
        window.AllowsTransparency = true;
        window.Background = Brushes.Transparent;
        window.ResizeMode = ResizeMode.NoResize;
        window.ShowInTaskbar = false;
        window.FontFamily = new FontFamily("Segoe UI");
        ConfigureText(window);
    }

    public static TextBlock Text(string text, double size, Brush foreground)
    {
        return new TextBlock { Text = text, FontSize = size, Foreground = foreground,
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    }

    public static Button Button(object content, string label, double width, double height)
    {
        var button = new Button
        {
            Content = content, Width = width, Height = height, ToolTip = label, Foreground = Ink,
            Background = Wash, BorderBrush = Brush("#7FFFFFFF"), HorizontalContentAlignment = HorizontalAlignment.Center, FontSize = 13, Padding = new Thickness(5, 0, 5, 0), Cursor = Cursors.Hand
        };
        AutomationProperties.SetName(button, label);
        var surface = new FrameworkElementFactory(typeof(Border));
        surface.Name = "Surface";
        surface.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
        surface.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        surface.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush")
        {
            RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent
        });
        surface.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background")
        {
            RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent
        });
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(FrameworkElement.HorizontalAlignmentProperty, new System.Windows.Data.Binding("HorizontalContentAlignment")
        {
            RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent
        });
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetBinding(FrameworkElement.MarginProperty, new System.Windows.Data.Binding("Padding")
        {
            RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent
        });
        surface.AppendChild(presenter);
        var template = new ControlTemplate(typeof(Button)) { VisualTree = surface };
        foreach (var state in new[] { UIElement.IsMouseOverProperty, UIElement.IsKeyboardFocusedProperty, ButtonBase.IsPressedProperty })
        {
            var trigger = new Trigger { Property = state, Value = true };
            trigger.Setters.Add(new Setter(Border.BorderBrushProperty, Brush("#A688C2"), "Surface"));
            template.Triggers.Add(trigger);
        }
        button.Template = template;
        return button;
    }

    public static void ConfigureText(FrameworkElement element)
    {
        element.UseLayoutRounding = true;
        element.SnapsToDevicePixels = true;
        TextOptions.SetTextFormattingMode(element, TextFormattingMode.Display);
        TextOptions.SetTextRenderingMode(element, TextRenderingMode.Grayscale);
    }

    private static Geometry CenteredGeometry(Geometry geometry, double size, double stroke, bool fit)
    {
        var bounds = geometry.Bounds;
        double scale = fit ? (size - stroke) / Math.Max(bounds.Width, bounds.Height) : 1;
        return new GeometryGroup
        {
            Children = { geometry },
            Transform = new MatrixTransform(scale, 0, 0, scale,
                (size - scale * (bounds.Left + bounds.Right)) / 2,
                (size - scale * (bounds.Top + bounds.Bottom)) / 2)
        };
    }

    private static Path Icon(string geometry)
    {
        return new Path
        {
            Data = CenteredGeometry(Geometry.Parse(geometry), 12, 1.35, false),
            Width = 12, Height = 12, Stroke = Ink, StrokeThickness = 1.35,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round, IsHitTestVisible = false
        };
    }

    public static Button IconButton(string label, string geometry, double width = 24, double height = 22)
    {
        var button = Button(Icon(geometry), label, width, height);
        button.Padding = new Thickness(0);
        button.UseLayoutRounding = false;
        button.SnapsToDevicePixels = false;
        button.Background = Brushes.Transparent;
        button.BorderBrush = Brushes.Transparent;
        return button;
    }

    public static StackPanel IconLabel(string geometry, string text)
    {
        var label = new StackPanel { Orientation = Orientation.Horizontal };
        var icon = Icon(geometry);
        icon.Margin = new Thickness(0, 0, 5, 0);
        icon.VerticalAlignment = VerticalAlignment.Center;
        label.Children.Add(icon);
        label.Children.Add(Text(text, 13, Ink));
        return label;
    }
    public static ControlTemplate CheckTemplate(int tone)
    {
        var layout = new FrameworkElementFactory(typeof(DockPanel));
        layout.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        var frame = new FrameworkElementFactory(typeof(Border));
        frame.Name = "Frame";
        frame.SetValue(DockPanel.DockProperty, Dock.Left);
        frame.SetValue(FrameworkElement.WidthProperty, 16.0);
        frame.SetValue(FrameworkElement.HeightProperty, 16.0);
        frame.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        frame.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 6, 0));
        frame.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
        frame.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        frame.SetValue(Border.BorderBrushProperty, Glass.Brush("#B096C2"));
        frame.SetValue(Border.BackgroundProperty, new LinearGradientBrush(System.Windows.Media.Colors.White, Glass.Brush("#4EDECFEC").Color, 65));
        var tick = new FrameworkElementFactory(typeof(Path));
        tick.Name = "Tick";
        tick.SetValue(Path.DataProperty, CenteredGeometry(Geometry.Parse("M 1,6 L 4,9 L 10,2"), 12, 1.8, false));
        tick.SetValue(FrameworkElement.WidthProperty, 12.0);
        tick.SetValue(FrameworkElement.HeightProperty, 12.0);
        tick.SetValue(Path.StrokeLineJoinProperty, PenLineJoin.Round);
        tick.SetValue(Path.StrokeProperty, new LinearGradientBrush(Glass.Brush("#9469AF").Color, Glass.Brush("#4A325D").Color, 90));
        tick.SetValue(Path.StrokeThicknessProperty, 1.8);
        tick.SetValue(Path.StrokeStartLineCapProperty, PenLineCap.Round);
        tick.SetValue(Path.StrokeEndLineCapProperty, PenLineCap.Round);
        tick.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        tick.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        tick.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        frame.AppendChild(tick);
        layout.AppendChild(frame);
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        layout.AppendChild(content);
        var template = new ControlTemplate(typeof(CheckBox)) { VisualTree = layout };
        var selected = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        selected.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "Tick"));
        selected.Setters.Add(new Setter(Border.BackgroundProperty, Glass.Surface(tone), "Frame"));
        template.Triggers.Add(selected);
        var focus = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focus.Setters.Add(new Setter(Border.BorderBrushProperty, Glass.Ink, "Frame"));
        template.Triggers.Add(focus);
        return template;
    }

    public static void Drag(Window window, UIElement surface)
    {
        surface.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs args)
        {
            if (args.ButtonState == MouseButtonState.Pressed)
                window.DragMove();
        };
    }

    public static Path Preview(NoteShape shape, int tone, double size)
    {
        return new Path { Data = CenteredGeometry(shape.Outline, size, 1, true), Fill = Surface(tone),
            Width = size, Height = size, StrokeThickness = 1, Stroke = Brush("#D8BDE4"), IsHitTestVisible = false };
    }
}

internal static class NotePicker
{
    public static void Show(FrameworkElement anchor, Note note, Action<string, string, int> commit)
    {
        string shape = note == null ? "Rounded" : note.Shape;
        string mode = note == null ? "Note" : note.Mode;
        int tone = note == null ? 0 : note.Tone;
        var panel = new StackPanel { Width = 352, Margin = new Thickness(16) };
        Glass.ConfigureText(panel);
        var popup = new Popup { PlacementTarget = anchor, Placement = PlacementMode.Bottom,
            StaysOpen = false, AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade };
        popup.Child = new Border
        {
            Child = panel, Background = Glass.Brush("#FFF9FDFE"), CornerRadius = new CornerRadius(18),
            BorderBrush = Glass.Brush("#DFD3E9"), BorderThickness = new Thickness(1)
        };
        popup.Child.PreviewKeyDown += delegate(object sender, KeyEventArgs args)
        {
            if (args.Key == Key.Escape)
            {
                popup.IsOpen = false;
                args.Handled = true;
            }
        };

        Caption(panel, "Shape");
        var shapes = new UniformGrid { Columns = 5, Margin = new Thickness(0, 0, 0, 12) };
        panel.Children.Add(shapes);
        var shapeButtons = new Button[NoteShape.All.Length];
        var previews = new Path[shapeButtons.Length];
        for (int i = 0; i < shapeButtons.Length; i++)
        {
            int index = i;
            var candidate = NoteShape.All[i];
            var card = new StackPanel();
            previews[i] = Glass.Preview(candidate, tone, 34);
            card.Children.Add(previews[i]);
            var name = Glass.Text(candidate.Name, 11, Glass.Ink);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            card.Children.Add(name);
            var button = Glass.Button(card, candidate.Name, 66, 63);
            shapeButtons[i] = button;
            button.Click += delegate { shape = NoteShape.All[index].Name; Select(shapeButtons, index); };
            shapes.Children.Add(button);
            if (candidate.Name == shape)
                button.Background = Glass.Selected;
        }

        Caption(panel, "Template");
        var modes = new UniformGrid { Columns = Glass.Modes.Length, Margin = new Thickness(0, 0, 0, 12) };
        panel.Children.Add(modes);
        var modeButtons = new Button[Glass.Modes.Length];
        for (int i = 0; i < modeButtons.Length; i++)
        {
            int index = i;
            var button = Glass.Button(Glass.Modes[i], Glass.Modes[i], 109, 31);
            modeButtons[i] = button;
            button.Click += delegate { mode = Glass.Modes[index]; Select(modeButtons, index); };
            modes.Children.Add(button);
            if (Glass.Modes[i] == mode)
                button.Background = Glass.Selected;
        }

        Caption(panel, "Color");
        var palette = new UniformGrid { Columns = 5, Margin = new Thickness(0, 0, 0, 14) };
        panel.Children.Add(palette);
        var colorButtons = new Button[Glass.Palette.Length];
        for (int i = 0; i < colorButtons.Length; i++)
        {
            int index = i;
            var swatch = new Border { Width = 24, Height = 16, CornerRadius = new CornerRadius(7),
                Background = Glass.Surface(i), BorderThickness = new Thickness(1), BorderBrush = Glass.Brush("#D8BDE4") };
            var label = Glass.Text(Glass.Palette[i].Name, 9, Glass.Ink);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            var chip = new StackPanel();
            swatch.HorizontalAlignment = HorizontalAlignment.Center;
            chip.Children.Add(swatch);
            chip.Children.Add(label);
            var button = Glass.Button(chip, Glass.Palette[i].Name, 67, 34);
            button.Margin = new Thickness(0, 0, 0, 3);
            colorButtons[i] = button;
            palette.Children.Add(button);
            button.Click += delegate
            {
                tone = index;
                Select(colorButtons, tone);
                foreach (var preview in previews)
                    preview.Fill = Glass.Surface(tone);
            };
            if (tone == i)
                button.Background = Glass.Selected;
        }

        string action = note == null ? "Create note" : "Apply changes";
        var apply = Glass.Button(action, action, 128, 34);
        apply.HorizontalAlignment = HorizontalAlignment.Right;
        apply.Background = Glass.Selected;
        apply.Click += delegate { popup.IsOpen = false; commit(shape, mode, tone); };
        panel.Children.Add(apply);
        popup.IsOpen = true;
        shapeButtons[Array.IndexOf(NoteShape.All, NoteShape.Find(shape))].Focus();
    }

    private static void Caption(Panel panel, string text)
    {
        var label = Glass.Text(text, 12, Glass.Muted);
        label.FontWeight = FontWeights.SemiBold;
        label.Margin = new Thickness(3, 0, 0, 5);
        panel.Children.Add(label);
    }

    private static void Select(Button[] buttons, int index)
    {
        for (int i = 0; i < buttons.Length; i++)
            buttons[i].Background = i == index ? Glass.Selected : Glass.Wash;
    }
}










