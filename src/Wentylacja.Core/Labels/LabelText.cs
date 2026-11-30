using Wentylacja.Core.Calc;
using Wentylacja.Core.Model;
using Wentylacja.Core.Sizing;

namespace Wentylacja.Core.Labels;

public sealed class LabelOptions
{
    public bool IncludeSystem { get; init; } = true;

    public bool IncludeAirflow { get; init; } = true;

    public bool IncludeVelocity { get; init; } = true;
}

public static class LabelText
{
    public static string Build(DuctRecord record, LabelOptions? options = null)
    {
        options ??= new LabelOptions();
        var parts = new List<string>();
        if (options.IncludeSystem && !string.IsNullOrWhiteSpace(record.SystemTag))
            parts.Add(record.SystemTag);
        parts.Add(SizeLabel.For(record));
        if (options.IncludeAirflow && record.PositiveAirflow is double flow)
            parts.Add(NumberText.Flexible(flow) + " m³/h");
        if (options.IncludeVelocity && AirflowMath.TryVelocity(record, out var velocity))
            parts.Add(NumberText.Fixed(velocity, 2) + " m/s");
        return string.Join("  ", parts);
    }
}
