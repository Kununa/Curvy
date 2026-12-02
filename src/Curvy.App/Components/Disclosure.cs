using System.Diagnostics;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using static Microsoft.UI.Reactor.Factories;

namespace Curvy.App.Components;

/// <param name="Header">Text on the toggle button.</param>
/// <param name="ContentHeight">Height of <paramref name="Content"/> in DIPs (it must not change while shown).</param>
public record DisclosureProps(string Header, double ContentHeight, Element Content, double Width = 360);

/// <summary>
/// A collapsible section, like WinUI's Expander, but its height opens and closes smoothly. The
/// Expander only slides its content: the space it takes in the layout changes in one step, so the
/// card around it (and everything below) jumps. Here the clip box's height is animated frame by
/// frame, so the surrounding layout follows along. Collapsed by default.
/// </summary>
public sealed class Disclosure : Component<DisclosureProps>
{
    const double DurationMs = 250;
    const double PadX = 16, PadY = 12;

    public override Element Render()
    {
        var props = Props;
        var (open, setOpen) = UseState(false);
        var (progress, setProgress) = UseState(0.0); // 0 = closed, 1 = open
        var reducedMotion = UseReducedMotion();

        // Animate progress towards the new state on every render frame (UI thread), ease-out cubic.
        UseEffect(() =>
        {
            var target = open ? 1.0 : 0.0;
            if (reducedMotion)
            {
                setProgress(target);
                return () => { };
            }
            var from = progress;
            if (from == target) return () => { };
            var clock = Stopwatch.StartNew();
            EventHandler<object>? onFrame = null;
            onFrame = (_, _) =>
            {
                var t = Math.Min(1, clock.Elapsed.TotalMilliseconds / DurationMs);
                setProgress(from + (target - from) * (1 - Math.Pow(1 - t, 3)));
                if (t >= 1) CompositionTarget.Rendering -= onFrame;
            };
            CompositionTarget.Rendering += onFrame;
            return () => CompositionTarget.Rendering -= onFrame;
        }, open);

        var header = Button(
                Grid([GridSize.Star(), GridSize.Auto], [GridSize.Auto],
                    TextBlock(props.Header).VAlign(VerticalAlignment.Center).Grid(row: 0, column: 0),
                    TextBlock(open ? "" : "") // ChevronUp / ChevronDown
                        .FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets")
                        .FontSize(12)
                        .VAlign(VerticalAlignment.Center)
                        .Grid(row: 0, column: 1)),
                () => setOpen(!open))
            .Set(b => b.HorizontalContentAlignment = HorizontalAlignment.Stretch)
            .Padding(PadX, 10, PadX, 10)
            .HAlign(HorizontalAlignment.Stretch)
            .AutomationName($"{props.Header}, {(open ? "expanded" : "collapsed")}");

        // The content sits in a box of the animated height; the box clips what doesn't fit yet.
        // Fully closed: not rendered at all (no hidden tab stops or screen-reader entries).
        var fullHeight = props.ContentHeight + 2 * PadY;
        var body = progress <= 0
            ? null
            : Border(Border(props.Content).Padding(PadX, PadY, PadX, PadY).VAlign(VerticalAlignment.Top))
                .Height(Math.Round(fullHeight * progress, 1))
                .Background(Theme.CardBackground)
                .BorderBrush(Theme.CardStroke)
                .BorderThickness(1, 0, 1, 1)
                .CornerRadius(0, 0, 4, 4)
                .Margin(1, 0, 1, 0); // XAML clips the content to the fixed height (layout clip)

        return VStack(0, header, body).Width(props.Width).HAlign(HorizontalAlignment.Left);
    }
}
