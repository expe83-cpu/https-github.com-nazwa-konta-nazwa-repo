using Wentylacja.Core.Sizing;

namespace Wentylacja.Core.Boq;

public static class BoqTextFormatter
{
    public static string Format(IReadOnlyList<BoqItem> items)
    {
        var builder = new System.Text.StringBuilder();
        builder.AppendLine("Zestawienie kanałów wentylacyjnych");
        builder.AppendLine("Długość w metrach wzdłuż osi. Powierzchnia: obwód nominalny × długość (do przedmiaru KNR).");
        builder.AppendLine("System | Element | Kształt | Wymiar | Długość [m] | Powierzchnia [m²] | Szt. | Przepływ [m³/h] | Prędkość [m/s]");
        foreach (var item in items)
        {
            builder.Append(item.SystemTag).Append(" | ")
                .Append(item.ElementName).Append(" | ")
                .Append(item.ShapeName).Append(" | ")
                .Append(item.SizeLabel).Append(" | ")
                .Append(NumberText.Fixed(item.LengthM, 2)).Append(" | ")
                .Append(NumberText.Fixed(item.AreaM2, 2)).Append(" | ")
                .Append(item.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(" | ")
                .Append(item.AirflowM3h is double flow ? NumberText.Flexible(flow) : "").Append(" | ")
                .Append(item.VelocityMs is double velocity ? NumberText.Fixed(velocity, 2) : "")
                .AppendLine();
        }

        if (items.Count == 0)
        {
            builder.AppendLine("Brak elementów narysowanych tą wtyczką w modelu i na arkuszach.");
            return builder.ToString();
        }

        builder.Append("RAZEM | | | | ")
            .Append(NumberText.Fixed(items.Sum(item => item.LengthM), 2))
            .Append(" | ")
            .Append(NumberText.Fixed(items.Sum(item => item.AreaM2), 2))
            .Append(" | ")
            .Append(items.Sum(item => item.Count).ToString(System.Globalization.CultureInfo.InvariantCulture))
            .AppendLine(" | |");
        return builder.ToString();
    }
}
