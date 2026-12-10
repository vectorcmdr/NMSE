using NMSE.Models;

namespace NMSE.Core;

/// <summary>
/// Loads the default ship object used when creating a ship in an empty
/// <c>ShipOwnership</c> slot.
/// </summary>
internal static class DefaultShipTemplate
{
    private const string ResourceSuffix = "Resources.json.DefaultShipTemplate.json";

    /// <summary>Creates a new default ship object for an empty slot.</summary>
    internal static JsonObject Create() => JsonObject.Parse(LoadJson());

    private static string LoadJson()
    {
        var assembly = typeof(DefaultShipTemplate).Assembly;
        string? resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith(ResourceSuffix, StringComparison.Ordinal));
        if (resourceName == null)
            throw new InvalidOperationException("The default ship template resource is missing.");

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException("The default ship template resource could not be opened.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
