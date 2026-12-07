namespace MDMS.Domain.Billing;

public sealed record TariffBreakdown(
    decimal Units,
    decimal EnergyCharge,
    decimal FixedCharge,
    decimal Tax,
    decimal LateFee,
    decimal Total);

public static class TariffCalculator
{
    public const decimal FixedMonthlyCharge = 50m;
    public const decimal LateFee = 25m;


    // Apply each rate only to the units in its band; higher usage does not reprice earlier units.
    public static TariffBreakdown Calculate(decimal units, DateOnly dueDate, DateOnly today)
    {
        if (units < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(units), "Units cannot be negative.");
        }

        var energyCharge = CalculateEnergyCharge(units);
        var tax = RoundMoney((energyCharge + FixedMonthlyCharge) * 0.05m);
        var lateFee = today > dueDate ? LateFee : 0m;
        var total = RoundMoney(energyCharge + FixedMonthlyCharge + tax + lateFee);

        return new TariffBreakdown(
            units,
            energyCharge,
            FixedMonthlyCharge,
            tax,
            lateFee,
            total);
    }

    public static decimal CalculateEnergyCharge(decimal units)
    {
        if (units < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(units), "Units cannot be negative.");
        }

        var firstTier = Math.Min(units, 100m) * 3.50m;
        var secondTier = Math.Min(Math.Max(units - 100m, 0m), 100m) * 4.80m;
        var thirdTier = Math.Max(units - 200m, 0m) * 6m;
        return RoundMoney(firstTier + secondTier + thirdTier);
    }

    private static decimal RoundMoney(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
}
