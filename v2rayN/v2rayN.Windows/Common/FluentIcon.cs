using System.Windows.Documents;
using System.Windows.Media;

namespace v2rayN.Common;

public enum IconKind
{
    None,
    Grid,
    Folder,
    Route,
    Globe,
    Log,
    Reload,
    Sync,
    Update,
    Palette,
    Settings,
    Help,
    Diagnostics,
    Pulse,
    Speed,
    Scan,
    Clipboard,
    Add,
    Edit,
    Delete,
    Columns,
    ChevronDown,
    ChevronRight,
    Check,
    Close,
    Stop,
    Power,
    Link,
    File,
    Template,
    Copy,
    Signal,
    Pause,
    Share,
    Remove,
    Up,
    Down,
    Keyboard,
    Warning,
    Bottom,
    Top,
    Fit,
    External,
    Select,
    Import,
    CloseAll,
    Duplicates,
    Sort,
    MoveFolder,
    Group,
    Code,
    Server,
    Clean,
    Shield,
    Image,
    Workflow,
    Archive,
    Safety,
    Move,
}

/// <summary>Monochrome action icons on a 24-unit grid. No font fallback or glyph hinting.</summary>
public sealed class FluentIcon : FrameworkElement
{
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(IconKind), typeof(FluentIcon),
        new FrameworkPropertyMetadata(IconKind.None, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IconSizeProperty = DependencyProperty.Register(
        nameof(IconSize), typeof(double), typeof(FluentIcon),
        new FrameworkPropertyMetadata(16d, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        value => value is double size && double.IsFinite(size) && size > 0);

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
        typeof(FluentIcon), new FrameworkPropertyMetadata(SystemColors.ControlTextBrush,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public IconKind Kind
    {
        get => (IconKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize) => new(IconSize, IconSize);

    protected override void OnRender(DrawingContext context)
    {
        var kind = Kind;
        if (kind == IconKind.None || Foreground == null) return;
        var side = Math.Min(IconSize, Math.Min(RenderSize.Width, RenderSize.Height));
        if (side <= 0) return;

        // The small disclosure arrows need a stronger stroke than the 16–20 DIP tools.
        var weight = kind switch
        {
            IconKind.ChevronRight or IconKind.ChevronDown => 2.8,
            IconKind.Check => 2.55,
            IconKind.Scan or IconKind.Keyboard => 1.8,
            _ => 1.95
        };
        var pen = new Pen(Foreground, weight)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        if (Foreground.IsFrozen) pen.Freeze();
        var scale = side / 24;
        context.PushTransform(new MatrixTransform(scale, 0, 0, scale,
            (RenderSize.Width - side) / 2, (RenderSize.Height - side) / 2));
        context.DrawGeometry(null, pen, Shapes[kind]);
        context.Pop();
    }

    private static Geometry Shape(string path)
    {
        var shape = Geometry.Parse(path);
        shape.Freeze();
        return shape;
    }

    // Shared across all controls, menus and virtualized row headers.
    private static readonly Dictionary<IconKind, Geometry> Shapes = new()
    {
        [IconKind.Grid] = Shape("M5 3H8Q10 3 10 5V8Q10 10 8 10H5Q3 10 3 8V5Q3 3 5 3Z M16 3H19Q21 3 21 5V8Q21 10 19 10H16Q14 10 14 8V5Q14 3 16 3Z M5 14H8Q10 14 10 16V19Q10 21 8 21H5Q3 21 3 19V16Q3 14 5 14Z M16 14H19Q21 14 21 16V19Q21 21 19 21H16Q14 21 14 19V16Q14 14 16 14Z"),
        [IconKind.Folder] = Shape("M3 17.5V6.5Q3 4 5.5 4H9L12 7H18.5Q21 7 21 9.5V17.5Q21 20 18.5 20H5.5Q3 20 3 17.5Z M3 10H21"),
        [IconKind.Route] = Shape("M3 7H20M16 3L20 7 16 11M21 17H4M8 13L4 17 8 21"),
        [IconKind.Globe] = Shape("M21.5 12A9.5 9.5 0 1 1 2.5 12A9.5 9.5 0 1 1 21.5 12Z M2.5 12H21.5 M12 2.5C6.5 7 6.5 17 12 21.5C17.5 17 17.5 7 12 2.5Z"),
        [IconKind.Log] = Shape("M6 3H18Q20 3 20 5V19Q20 21 18 21H6Q4 21 4 19V5Q4 3 6 3Z M8 8H16M8 12H16M8 16H13"),
        [IconKind.Reload] = Shape("M20 9A8.7 8.7 0 1 0 20 15M20 3.5V9H14.5"),
        [IconKind.Sync] = Shape("M3 10A9.2 9.2 0 0 1 18.8 6L21 9M21 4V9H16M21 14A9.2 9.2 0 0 1 5.2 18L3 15M3 20V15H8"),
        [IconKind.Update] = Shape("M12 3V15M7 10L12 15 17 10M3.5 15.5V18Q3.5 21 6.5 21H17.5Q20.5 21 20.5 18V15.5"),
        [IconKind.Palette] = Shape("M12 2.5C6.6 2.5 2.5 6.8 2.5 12C2.5 17.4 6.5 21.5 12 21.5C14.6 21.5 15.2 19.4 13.9 17.8C12.7 16.1 13.6 14.5 15.6 14.5H17.7C20.6 14.5 21.7 12.5 21.3 10.1C20.6 5.7 16.6 2.5 12 2.5Z M7 12H7.45M9.3 7.8H9.75M14.3 7H14.75M17.4 10.5H17.85"),
        [IconKind.Settings] = Shape("M10.6 2.5H13.4L14.3 5L16.6 6.3L19.2 5.8L21 8.8L19.2 10.8V13.2L21 15.2L19.2 18.2L16.6 17.7L14.3 19L13.4 21.5H10.6L9.7 19L7.4 17.7L4.8 18.2L3 15.2L4.8 13.2V10.8L3 8.8L4.8 5.8L7.4 6.3L9.7 5Z M15.3 12A3.3 3.3 0 1 1 8.7 12A3.3 3.3 0 1 1 15.3 12Z"),
        [IconKind.Help] = Shape("M21.5 12A9.5 9.5 0 1 1 2.5 12A9.5 9.5 0 1 1 21.5 12Z M9.2 9C9.6 5.7 15.4 5.8 15.1 9.4C15 11.7 12 11.4 12 13.8M12 17V17.2"),
        [IconKind.Diagnostics] = Shape("M20.8 20.8L16.25 16.25M18.6 10.6A8 8 0 1 1 2.6 10.6A8 8 0 1 1 18.6 10.6Z M5.9 11H8.5L10 7.6L12 14L13.1 11H15.4"),
        [IconKind.Pulse] = Shape("M2 12H6.5L10 4L14.4 20L17.5 12H22"),
        [IconKind.Speed] = Shape("M4 19A10 10 0 1 1 20 19H4Z M12 14.5L17 9M7 10L6 9M12 7V6 M12.9 14.5A.9 .9 0 1 1 11.1 14.5A.9 .9 0 1 1 12.9 14.5Z"),
        [IconKind.Scan] = Shape("M3 8V5Q3 3 5 3H8 M16 3H19Q21 3 21 5V8 M21 16V19Q21 21 19 21H16 M8 21H5Q3 21 3 19V16 M7 7H10V10H7Z M14 7H17V10H14Z M7 14H10V17H7Z M14 14H17V17"),
        [IconKind.Clipboard] = Shape("M9 5H6Q4 5 4 7V19Q4 21 6 21H18Q20 21 20 19V7Q20 5 18 5H15M10 3H14Q15 3 15 4V6Q15 7 14 7H10Q9 7 9 6V4Q9 3 10 3Z M8 12H16M8 16H13"),
        [IconKind.Add] = Shape("M4 12H20 M12 4V20"),
        [IconKind.Edit] = Shape("M4 15L15.4 3.6Q16.9 2.1 18.4 3.6L20.4 5.6Q21.9 7.1 20.4 8.6L9 20L3 21Z M13.5 5.5L18.5 10.5"),
        [IconKind.Delete] = Shape("M3 6H21 M9 6V4Q9 2.5 10.5 2.5H13.5Q15 2.5 15 4V6 M5 6L6 19Q6.2 21 8.2 21H15.8Q17.8 21 18 19L19 6 M10 10V17M14 10V17"),
        [IconKind.Columns] = Shape("M5 4H19Q21.5 4 21.5 6.5V17.5Q21.5 20 19 20H5Q2.5 20 2.5 17.5V6.5Q2.5 4 5 4Z M2.5 9H21.5M9 9V20M15 9V20"),
        [IconKind.ChevronDown] = Shape("M5 9L12 16 19 9"),
        [IconKind.ChevronRight] = Shape("M9 5L16 12 9 19"),
        [IconKind.Check] = Shape("M4 12.5L9.3 17.8 20 6.7"),
        [IconKind.Close] = Shape("M5 5L19 19M19 5L5 19"),
        [IconKind.Stop] = Shape("M7 5H17Q19 5 19 7V17Q19 19 17 19H7Q5 19 5 17V7Q5 5 7 5Z"),
        [IconKind.Power] = Shape("M12 2.5V11M6.8 5.6A8.8 8.8 0 1 0 17.2 5.6"),
        [IconKind.Link] = Shape("M9 15L15 9M8.4 9L6 11.4L4.5 13A4.6 4.6 0 0 0 11 19.5L15 15.5 M15.6 15L19.5 11A4.6 4.6 0 0 0 13 4.5L9 8.5"),
        [IconKind.File] = Shape("M7 3H14L20 9V19Q20 21 18 21H7Q5 21 5 19V5Q5 3 7 3Z M14 3V9H20"),
        [IconKind.Template] = Shape("M7 3H14L20 9V19Q20 21 18 21H7Q5 21 5 19V5Q5 3 7 3Z M14 3V9H20 M9 12H15M9 16H15"),
        [IconKind.Copy] = Shape("M10 8H18.5Q21 8 21 10.5V18.5Q21 21 18.5 21H10.5Q8 21 8 18.5V10Q8 8 10 8Z M4.5 16Q3 15.6 3 13.5V5Q3 3 5 3H13.5Q15.5 3 16 4.5"),
        [IconKind.Signal] = Shape("M2 8Q12 0 22 8 M5 12Q12 6.5 19 12 M8.5 15.5Q12 12.8 15.5 15.5 M12 19V19.2"),
        [IconKind.Pause] = Shape("M8 5V19M16 5V19"),
        [IconKind.Share] = Shape("M12 15V3M7 8L12 3L17 8M6 11H5Q3 11 3 13V19Q3 21 5 21H19Q21 21 21 19V13Q21 11 19 11H18"),
        [IconKind.Remove] = Shape("M4 12H20"),
        [IconKind.Up] = Shape("M5 11L12 4 19 11M12 4V20"),
        [IconKind.Down] = Shape("M5 13L12 20 19 13M12 20V4"),
        [IconKind.Keyboard] = Shape("M4 5H20Q22 5 22 7V17Q22 19 20 19H4Q2 19 2 17V7Q2 5 4 5Z M6 9H6.3M10 9H10.3M14 9H14.3M18 9H18.3M6 12H6.3M10 12H10.3M14 12H14.3M18 12H18.3M8 15.5H16"),
        [IconKind.Warning] = Shape("M10.3 4Q12 1 13.7 4L21.3 17.5Q22.8 20.5 19.8 20.5H4.2Q1.2 20.5 2.7 17.5Z M12 9V13M12 16.5V16.8"),
        [IconKind.Bottom] = Shape("M4 21H20 M6 11L12 17 18 11 M12 3V17"),
        [IconKind.Top] = Shape("M4 3H20 M6 13L12 7 18 13 M12 21V7"),
        [IconKind.Fit] = Shape("M3 4V20 M21 4V20 M5.5 12H18.5 M9 8.5L5.5 12 9 15.5M15 8.5L18.5 12 15 15.5"),
        [IconKind.External] = Shape("M10 5H5Q3 5 3 7V19Q3 21 5 21H17Q19 21 19 19V14 M11 13L21 3 M13.5 3H21V10.5"),
        [IconKind.Select] = Shape("M10 3H5Q3 3 3 5V19Q3 21 5 21H19Q21 21 21 19V11 M8 11L12 15 21 5"),
        [IconKind.Import] = Shape("M9 7V5.5Q9 3.5 11 3.5H19Q21 3.5 21 5.5V18.5Q21 20.5 19 20.5H11Q9 20.5 9 18.5V17M2 12H16M12 8L16 12 12 16"),
        [IconKind.CloseAll] = Shape("M8 7H19Q21 7 21 9V19Q21 21 19 21H9Q7 21 7 19V9Q7 7 8 7Z M3 16V5Q3 3 5 3H16 M11 11L17 17M17 11L11 17"),
        [IconKind.Duplicates] = Shape("M4 16Q3 16 3 14V5Q3 3 5 3H14Q16 3 16 4 M10 8H19Q21 8 21 10V19Q21 21 19 21H10Q8 21 8 19V10Q8 8 10 8Z M12 14.5H17"),
        [IconKind.Sort] = Shape("M4 6H14M4 11H12M4 16H9M17 5V20M13 16L17 20 21 16"),
        [IconKind.MoveFolder] = Shape("M20 10V8Q20 6 18 6H12L9 3H5Q3 3 3 5V17Q3 19 5 19H10 M12 16H21M17 12L21 16 17 20"),
        [IconKind.Group] = Shape("M12 3L22 8 12 13 2 8Z M3 12L12 16.5 21 12 M3 16L12 20.5 21 16"),
        [IconKind.Code] = Shape("M7 7L2 12 7 17 M17 7L22 12 17 17 M14 4L10 20"),
        [IconKind.Server] = Shape("M5 3.5H19Q21 3.5 21 5.5V8.5Q21 10.5 19 10.5H5Q3 10.5 3 8.5V5.5Q3 3.5 5 3.5Z M5 13.5H19Q21 13.5 21 15.5V18.5Q21 20.5 19 20.5H5Q3 20.5 3 18.5V15.5Q3 13.5 5 13.5Z M7 7H7.6M7 17H7.6"),
        [IconKind.Clean] = Shape("M12 9L18 15 13 20Q11.5 21.5 10 21H3L7 14Z M10 11L16 17M15 12L22 4M7 20L9 17M5 3V8M2.5 5.5H7.5"),
        [IconKind.Shield] = Shape("M12 2.5Q16 5 20.5 5.5V11C20.5 16 16 20 12 21.5C8 20 3.5 16 3.5 11V5.5Q8 5 12 2.5Z M8 11.5L11 14.5 16.5 9"),
        [IconKind.Image] = Shape("M6 4H18Q21 4 21 7V17Q21 20 18 20H6Q3 20 3 17V7Q3 4 6 4Z M3.5 17L9 11.5 13 15.5 16.5 12 21 16.5 M15.5 8.4A1.1 1.1 0 1 1 13.3 8.4A1.1 1.1 0 1 1 15.5 8.4"),
        [IconKind.Workflow] = Shape("M8 6A2.5 2.5 0 1 1 3 6A2.5 2.5 0 1 1 8 6ZM21 18A2.5 2.5 0 1 1 16 18A2.5 2.5 0 1 1 21 18Z M8 6H15Q18 6 18 9Q18 12 15 12H9Q6 12 6 15Q6 18 9 18H16"),
        [IconKind.Archive] = Shape("M3 4H21V9H3Z M5 9V18Q5 20 7 20H17Q19 20 19 18V9 M10 13H14"),
        [IconKind.Safety] = Shape("M12 2.5Q16 5 20.5 5.5V11C20.5 16 16 20 12 21.5C8 20 3.5 16 3.5 11V5.5Q8 5 12 2.5Z M12 8V12M12 15V15.3"),
        [IconKind.Move] = Shape("M3 8L7 4 11 8M7 4V20M13 16L17 20 21 16M17 20V4"),
    };
}
