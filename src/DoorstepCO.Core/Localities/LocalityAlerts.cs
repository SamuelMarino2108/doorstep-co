namespace DoorstepCO.Core.Localities;

/// <summary>
/// The only texts written in the ALERTAS column. They stay in Spanish, like the headers of the files.
/// </summary>
public static class LocalityAlerts
{
    /// <summary>The address is blank, unreadable, or has no crossing road or known crossing.</summary>
    public const string IncompleteAddress = "Dirección incompleta";

    /// <summary>The row names a municipality other than Bogotá.</summary>
    public const string OtherMunicipality = "Otro municipio";

    /// <summary>The address seems to lack Sur or Este, or the written locality fits another version.</summary>
    public const string CheckQuadrant = "Revisar Sur o Este";

    /// <summary>The address text names a locality other than the one of its plate.</summary>
    public const string LocalityMismatch = "Localidad no coincide";

    /// <summary>The same plate, or the crossing of an address without plate, is in two localities.</summary>
    public const string LocalityBoundary = "Límite de localidad";

    /// <summary>The written locality was replaced by the one of the plate.</summary>
    public const string DifferentLocality = "Otra localidad";

    /// <summary>The plate is unknown; the locality comes from the nearest plate on the same block.</summary>
    public const string PlateNotFound = "Placa no encontrada";

    /// <summary>
    /// Neither the plate nor its block is known; the locality, if any, is estimated from the closest block.
    /// </summary>
    public const string AddressNotFound = "Dirección no encontrada";

    /// <summary>The postal code belongs to a locality other than the one of the address.</summary>
    public const string CheckPostalCode = "Revisar código postal";
}
