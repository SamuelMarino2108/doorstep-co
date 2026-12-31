namespace DoorstepCO.Core.Localities;

/// <summary>
/// Reason why a row is left out of the list of verified addresses.
/// </summary>
public enum SkipReason
{
    /// <summary>The row still has an alert, so nobody has reviewed it.</summary>
    PendingAlert,

    /// <summary>The row has no locality, only the city, or an unknown name.</summary>
    UnknownLocality,

    /// <summary>The same address appears with different localities.</summary>
    ConflictingLocalities,

    /// <summary>The postal code is not one of Bogotá.</summary>
    InvalidPostalCode,

    /// <summary>The same address appears with different postal codes.</summary>
    ConflictingPostalCodes,
}
