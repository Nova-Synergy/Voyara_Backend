namespace Voyara.Application.Places;

/// <summary>The place categories the nearby search understands.</summary>
public static class PlaceCategories
{
    public const string Police = "police";
    public const string Pharmacy = "pharmacy";
    public const string Hospital = "hospital";
    public const string Clinic = "clinic";
    public const string Dining = "dining";
    public const string Hotel = "hotel";
    public const string Landmark = "landmark";
    public const string Transit = "transit";
    public const string Money = "money";

    /// <summary>Every supported category.</summary>
    public static IReadOnlyList<string> All { get; } =
        [Police, Pharmacy, Hospital, Clinic, Dining, Hotel, Landmark, Transit, Money];

    /// <summary>Splits a comma-separated list. An empty value means every category.</summary>
    public static IReadOnlyList<string> Parse(string? value)
        => string.IsNullOrWhiteSpace(value)
            ? All
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(category => category.ToLowerInvariant())
                .Distinct()
                .ToArray();
}
