using Curvy.Core.Filters;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml;
using static Microsoft.UI.Reactor.Factories;

namespace Curvy.App.Components;

public record AutoEqFilterTableProps(IReadOnlyList<Filter> Filters);

/// <summary>
/// Read-only table of an AutoEQ correction's filters (#, type, Hz, gain, Q). The correction itself
/// isn't edited here: it is replaced by searching again; changes belong in the profile preference.
/// </summary>
public sealed class AutoEqFilterTable : Component<AutoEqFilterTableProps>
{
    static readonly GridSize[] Columns =
        [GridSize.Px(28), GridSize.Px(84), GridSize.Px(72), GridSize.Px(72), GridSize.Px(56)]; // fits a 360-wide disclosure

    // Fixed row height, so the table's height is known up front (the Disclosure animates to it).
    const double RowHeight = 22, RowGap = 2;
    static readonly GridSize[] Row = [GridSize.Px(RowHeight)];

    /// <summary>Height of the table for <paramref name="filterCount"/> filters (header row included).</summary>
    public static double HeightFor(int filterCount) => (filterCount + 1) * RowHeight + filterCount * RowGap;

    public override Element Render()
    {
        static Element Cell(Element e, int column) =>
            e.Margin(0, 0, 8, 0).VAlign(VerticalAlignment.Center).Grid(row: 0, column: column);

        // Numbers right-aligned so the digits line up.
        static Element Num(string text, int column) =>
            Cell(TextBlock(text).HAlign(HorizontalAlignment.Right), column);

        var header = Grid(Columns, Row,
            Cell(Caption("#"), 0),
            Cell(Caption("Type"), 1),
            Cell(Caption("Hz").HAlign(HorizontalAlignment.Right), 2),
            Cell(Caption("Gain dB").HAlign(HorizontalAlignment.Right), 3),
            Cell(Caption("Q").HAlign(HorizontalAlignment.Right), 4));

        var rows = Props.Filters.Select((f, i) =>
                Grid(Columns, Row,
                        Cell(TextBlock($"{i + 1}").Opacity(0.7), 0),
                        Cell(TextBlock(TypeName(f.Type)), 1),
                        Num($"{f.FrequencyHz:0.#}", 2),
                        Num($"{f.GainDb:+0.0;-0.0;0.0}", 3),
                        Num($"{f.Q:0.00}", 4))
                    .Opacity(f.Enabled ? 1 : 0.5)
                    .AutomationName($"Filter {i + 1}: {TypeName(f.Type)}, {f.FrequencyHz:0.#} hertz, {f.GainDb:+0.0;-0.0;0.0} dB, Q {f.Q:0.00}")
                    .WithKey($"f{i}"))
            .ToArray<Element>();

        return VStack(RowGap, [header, .. rows]).HAlign(HorizontalAlignment.Left);
    }

    static string TypeName(FilterType t) => t switch
    {
        FilterType.Peaking => "Peak",
        FilterType.LowShelf => "Low shelf",
        FilterType.HighShelf => "High shelf",
        _ => t.ToString(),
    };
}
