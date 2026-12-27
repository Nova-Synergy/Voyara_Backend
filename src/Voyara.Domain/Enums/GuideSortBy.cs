namespace Voyara.Domain.Enums;

/// <summary>Orderings offered by the public guide directory.</summary>
public enum GuideSortBy
{
    /// <summary>Highest rating weighted by the number of reviews.</summary>
    Recommended,

    /// <summary>Highest average rating.</summary>
    Rating,

    /// <summary>Cheapest session first.</summary>
    PriceLow,

    /// <summary>Most expensive session first.</summary>
    PriceHigh
}
