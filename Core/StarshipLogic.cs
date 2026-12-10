using System.Globalization;
using System.IO.Compression;
using NMSE.Core.Utilities;
using NMSE.Data;
using NMSE.Models;

namespace NMSE.Core;

/// <summary>
/// Handles starship data operations including loading, saving, type lookups, and inventory management.
/// </summary>
internal static class StarshipLogic
{
    /// <summary>
    /// Available ship class grades, ordered from lowest to highest.
    /// </summary>
    internal static readonly string[] ShipClasses = { "C", "B", "A", "S" };

    /// <summary>
    /// Maps English ship type display names to their UI localisation keys.
    /// </summary>
    private static readonly Dictionary<string, string> ShipTypeLocKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Hauler"] = "starship.type_hauler",
        ["Explorer"] = "starship.type_explorer",
        ["Shuttle"] = "starship.type_shuttle",
        ["Fighter"] = "starship.type_fighter",
        ["Exotic"] = "starship.type_exotic",
        ["Living Ship"] = "starship.type_living_ship",
        ["Solar"] = "starship.type_solar",
        ["Utopia Speeder"] = "starship.type_utopia_speeder",
        ["Golden Vector"] = "starship.type_golden_vector",
        ["Golden Rasamama S36"] = "starship.type_golden_rasamama",
        ["Horizon Vector NX (Switch)"] = "starship.type_horizon_vector",
        ["Sentinel"] = "starship.type_sentinel",
        ["Starborn Runner"] = "starship.type_starborn_runner",
        ["Starborn Phoenix"] = "starship.type_starborn_phoenix",
        ["Corvette"] = "starship.type_corvette",
        ["Boundary Herald"] = "starship.type_boundary_herald",
        ["The Wraith"] = "starship.type_the_wraith",
        ["Interceptor"] = "starship.type_interceptor",
        ["Vintage Interceptor"] = "starship.type_vintage_interceptor",
    };

    /// <summary>
    /// Gets the localised display name for a ship type given its English display name.
    /// Falls back to the English name if no localisation key is found.
    /// </summary>
    internal static string GetLocalisedShipTypeName(string englishName)
    {
        return ShipTypeLocKeys.TryGetValue(englishName, out var key) ? UiStrings.Get(key) : englishName;
    }

    /// <summary>
    /// Gets an array of ShipTypeItem wrappers for populating combo boxes.
    /// Each item displays a localised name but carries the English name for data lookups.
    /// </summary>
    internal static ShipTypeItem[] GetShipTypeItems()
    {
        return ShipInfo.Values
            .Select(info => info.DisplayName)
            .Distinct()
            .OrderBy(n => GetLocalisedShipTypeName(n))
            .Select(n => new ShipTypeItem(n, GetLocalisedShipTypeName(n)))
            .ToArray();
    }

    /// <summary>
    /// Maps ship model resource filenames to their display info (name, keywords, cargo dimensions, tech dimensions).
    /// </summary>
    internal static readonly Dictionary<string, (string DisplayName, string[] Keywords, string CargoDimensions, string TechDimensions)> ShipInfo =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["MODELS/COMMON/SPACECRAFT/DROPSHIPS/DROPSHIP_PROC.SCENE.MBIN"] = ("Hauler", new[] { "DROPSHIP" }, "10x12", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/SCIENTIFIC/SCIENTIFIC_PROC.SCENE.MBIN"] = ("Explorer", new[] { "SCIENTIFIC" }, "10x11", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/SHUTTLE/SHUTTLE_PROC.SCENE.MBIN"] = ("Shuttle", new[] { "SHUTTLE" }, "10x11", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/FIGHTERS/FIGHTER_PROC.SCENE.MBIN"] = ("Fighter", new[] { "FIGHTER" }, "10x10", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/S-CLASS/S-CLASS_PROC.SCENE.MBIN"] = ("Exotic", new[] { "EXOTIC" }, "10x10 + 5", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/S-CLASS/BIOPARTS/BIOSHIP_PROC.SCENE.MBIN"] = ("Living Ship", new[] { "BIOSHIP" }, "10x12", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/SAILSHIP/SAILSHIP_PROC.SCENE.MBIN"] = ("Solar", new[] { "SAILSHIP" }, "10x11", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/FIGHTERS/VRSPEEDER.SCENE.MBIN"] = ("Utopia Speeder", new[] { "VRSPEEDER" }, "10x10", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/FIGHTERS/FIGHTERCLASSICGOLD.SCENE.MBIN"] = ("Golden Vector", new[] { "FIGHTERCLASSICGOLD" }, "10x10", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/FIGHTERS/FIGHTERSPECIALSWITCH.SCENE.MBIN"] = ("Horizon Vector NX (Switch)", new[] { "FIGHTERSPECIALSWITCH" }, "10x10", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/SENTINELSHIP/SENTINELSHIP_PROC.SCENE.MBIN"] = ("Sentinel", new[] { "SENTINEL" }, "10x12", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/FIGHTERS/WRACER.SCENE.MBIN"] = ("Starborn Runner", new[] { "WRACER.SCENE" }, "10x10 + 5", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/FIGHTERS/WRACERSE.SCENE.MBIN"] = ("Starborn Phoenix", new[] { "WRACERSE" }, "10x10 + 5", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/BIGGS/BIGGS.SCENE.MBIN"] = ("Corvette", new[] { "BIGGS" }, "10x12", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/FIGHTERS/SPOOKSHIP.SCENE.MBIN"] = ("Boundary Herald", new[] { "SPOOKSHIP" }, "10x10", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/S-CLASS/BIOPARTS/BIOFIGHTER.SCENE.MBIN"] = ("The Wraith", new[] { "BIOFIGHTER" }, "10x12", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/FIGHTERS/RASAMAMAGOLD.SCENE.MBIN"] = ("Golden Rasamama S36", new[] { "RASAMAMAGOLD" }, "10x10", "10x6"),
            ["MODELS/COMMON/SPACECRAFT/FIGHTERS/VINTAGEINTERCEPTOR.SCENE.MBIN"] = ("Vintage Interceptor", new[] { "VINTAGEINTERCEPTOR" }, "10x12", "10x6"),
        };

    /// <summary>
    /// Retrieves the display name, cargo label, and tech label for a ship given its resource filename.
    /// Falls back to keyword matching if an exact filename match is not found.
    /// </summary>
    /// <param name="filename">The ship model resource filename.</param>
    /// <returns>A tuple containing the display name, cargo max label, and tech max label.</returns>
    internal static (string DisplayName, string CargoLabel, string TechLabel) GetShipInfo(string filename)
    {
        if (!string.IsNullOrEmpty(filename) && ShipInfo.TryGetValue(filename, out var info))
            return (info.DisplayName, UiStrings.Format("common.max_supported", info.CargoDimensions), UiStrings.Format("common.max_supported", info.TechDimensions));

        if (!string.IsNullOrEmpty(filename))
        {
            foreach (var entry in ShipInfo.Values)
            {
                if (entry.Keywords.Any(k => filename.Contains(k, StringComparison.OrdinalIgnoreCase)))
                    return (entry.DisplayName, UiStrings.Format("common.max_supported", entry.CargoDimensions), UiStrings.Format("common.max_supported", entry.TechDimensions));
            }
        }
        return (UiStrings.Get("common.unknown"), UiStrings.Format("common.max_supported", "?"), UiStrings.Format("common.max_supported", "10x6"));
    }

    /// <summary>
    /// Gets the display name for a ship type given its resource filename.
    /// </summary>
    /// <param name="filename">The ship model resource filename.</param>
    /// <returns>The ship type display name, or "Unknown" if not found.</returns>
    internal static string LookupShipTypeName(string filename)
    {
        var (displayName, _, _) = GetShipInfo(filename);
        return displayName;
    }

    /// <summary>
    /// Gets a sorted, distinct list of all known ship type display names.
    /// </summary>
    /// <returns>An array of unique ship type names in alphabetical order.</returns>
    internal static string[] GetShipTypeNames()
    {
        return ShipInfo.Values.Select(info => info.DisplayName).Distinct().OrderBy(n => n).ToArray();
    }

    /// <summary>
    /// Gets the resource filename for a given ship type display name.
    /// </summary>
    /// <param name="displayName">The ship type display name to look up.</param>
    /// <returns>The corresponding resource filename, or an empty string if not found.</returns>
    internal static string LookupFilenameForType(string displayName)
    {
        return ShipInfo.FirstOrDefault(
            kvp => kvp.Value.DisplayName.Equals(displayName, StringComparison.OrdinalIgnoreCase)
        ).Key ?? "";
    }

    /// <summary>
    /// Determines whether a ship's resource filename differs from the canonical filename
    /// for its resolved type. A modified filename indicates the user intentionally changed
    /// the resource path outside of the normal ship type defaults.
    /// </summary>
    /// <param name="filename">The actual resource filename from the ship data.</param>
    /// <returns><c>true</c> if the filename is non-empty and does not match the canonical filename for its resolved type.</returns>
    internal static bool IsFilenameModified(string filename)
    {
        if (string.IsNullOrEmpty(filename)) return false;
        // Exact match against a known canonical filename means it's not modified
        if (ShipInfo.ContainsKey(filename)) return false;
        // The filename matched via keywords (non-canonical path) - it's modified
        return true;
    }



    /// <summary>
    /// Builds a list of owned ships from the ship ownership JSON array, skipping empty slots.
    /// </summary>
    /// <param name="shipOwnership">The JSON array of ship ownership entries.</param>
    /// <returns>A list of ship items with display names and data indices.</returns>
    internal static List<ShipListItem> BuildShipList(JsonArray shipOwnership)
    {
        var list = new List<ShipListItem>();
        for (int i = 0; i < shipOwnership.Length; i++)
        {
            try
            {
                var ship = shipOwnership.GetObject(i);
                var resource = ship.GetObject("Resource");
                bool hasSeed = false;
                try
                {
                    var seedArr = resource?.GetArray("Seed");
                    if (seedArr != null && seedArr.Length > 0)
                        hasSeed = seedArr.GetBool(0);
                }
                catch { }

                if (!hasSeed) continue;

                string name = ship.GetString("Name") ?? "";

                // Resolve ship type from resource filename
                string filename = "";
                try { filename = resource?.GetString("Filename") ?? ""; } catch { }
                string shipType = LookupShipTypeName(filename);

                // Resolve class from inventory
                string cls = "";
                try
                {
                    var inv = ship.GetObject("Inventory");
                    var classObj = inv?.GetObject("Class");
                    cls = classObj?.GetString("InventoryClass") ?? "";
                }
                catch { }

                string displayName;
                if (string.IsNullOrEmpty(name))
                {
                    // No custom name: show slot, type, class: "[1] Hauler - C"
                    string typeLabel = string.IsNullOrEmpty(shipType) ? "Ship" : shipType;
                    string clsLabel = string.IsNullOrEmpty(cls) ? "?" : cls;
                    displayName = $"[{i + 1}] {typeLabel} - {clsLabel}";
                }
                else
                {
                    // Named ship: show slot, name, class: "[5] VCF Blackbird - S"
                    string clsLabel = string.IsNullOrEmpty(cls) ? "?" : cls;
                    displayName = $"[{i + 1}] {name} - {clsLabel}";
                }
                list.Add(new ShipListItem(displayName, i));
            }
            catch
            {
                list.Add(new ShipListItem($"[{i + 1}] Ship - ?", i));
            }
        }
        return list;
    }

    /// <summary>
    /// Loads ship data from a JSON ship object and optional player state for display and editing.
    /// </summary>
    /// <param name="ship">The JSON object representing the ship.</param>
    /// <param name="playerState">The player state JSON object, used for legacy colour settings.</param>
    /// <returns>A populated <see cref="ShipData"/> instance.</returns>
    internal static ShipData LoadShipData(JsonObject ship, JsonObject? playerState, int shipIndex = -1)
    {
        string name = ship.GetString("Name") ?? "";

        string filename = "";
        string seed = "";
        try
        {
            var resource = ship.GetObject("Resource");
            filename = resource?.GetString("Filename") ?? "";
            seed = resource?.GetArray("Seed")?.Get(1)?.ToString() ?? "";
        }
        catch { }

        string shipTypeName = LookupShipTypeName(filename);
        var (_, cargoLabel, techLabel) = GetShipInfo(filename);

        string cls = "";
        try
        {
            var inv = ship.GetObject("Inventory");
            var classObj = inv?.GetObject("Class");
            cls = classObj?.GetString("InventoryClass") ?? "";
        }
        catch { }
        int classIndex = Array.IndexOf(ShipClasses, cls);

        // ShipUsesLegacyColours is an array indexed per-ship
        bool useOldColours = GetShipUsesLegacyColours(playerState, shipIndex);

        var shipInv = ship.GetObject("Inventory");
        double damage = 0, shield = 0, hyperdrive = 0, maneuver = 0;
        string damageText = "0", shieldText = "0", hyperdriveText = "0", maneuverText = "0";
        try { damage = StatHelper.ReadBaseStatValue(shipInv, "^SHIP_DAMAGE"); damageText = StatHelper.ReadBaseStatText(shipInv, "^SHIP_DAMAGE"); } catch { }
        try { shield = StatHelper.ReadBaseStatValue(shipInv, "^SHIP_SHIELD"); shieldText = StatHelper.ReadBaseStatText(shipInv, "^SHIP_SHIELD"); } catch { }
        try { hyperdrive = StatHelper.ReadBaseStatValue(shipInv, "^SHIP_HYPERDRIVE"); hyperdriveText = StatHelper.ReadBaseStatText(shipInv, "^SHIP_HYPERDRIVE"); } catch { }
        try { maneuver = StatHelper.ReadBaseStatValue(shipInv, "^SHIP_AGILE"); maneuverText = StatHelper.ReadBaseStatText(shipInv, "^SHIP_AGILE"); } catch { }

        string safeName = StringHelper.SanitizeFileName(name);
        string safeTypeName = StringHelper.SanitizeFileName(shipTypeName);
        string cls2 = classIndex >= 0 ? ShipClasses[classIndex] : "C";

        var cfg = ExportConfig.Instance;
        var invVars = new Dictionary<string, string> { ["ship_name"] = safeName, ["type"] = safeTypeName, ["class"] = cls2 };

        return new ShipData
        {
            Name = name,
            Filename = filename,
            ShipTypeName = shipTypeName,
            IsResourceModified = IsFilenameModified(filename),
            Seed = seed,
            ClassIndex = classIndex,
            UseOldColours = useOldColours,
            Damage = damage,
            Shield = shield,
            Hyperdrive = hyperdrive,
            Maneuver = maneuver,
            DamageText = damageText,
            ShieldText = shieldText,
            HyperdriveText = hyperdriveText,
            ManeuverText = maneuverText,
            Inventory = shipInv,
            TechInventory = ship.GetObject("Inventory_TechOnly"),
            CargoMaxLabel = cargoLabel,
            TechMaxLabel = techLabel,
            InvExportFileName = ExportConfig.BuildFileName(cfg.StarshipCargoTemplate, cfg.StarshipCargoExt, invVars),
            TechExportFileName = ExportConfig.BuildFileName(cfg.StarshipTechTemplate, cfg.StarshipTechExt, invVars)
        };
    }

    /// <summary>
    /// Saves ship data back to the JSON ship and player state objects.
    /// </summary>
    /// <param name="ship">The JSON object representing the ship.</param>
    /// <param name="playerState">The player state JSON object.</param>
    /// <param name="values">The values to write.</param>
    internal static void SaveShipData(JsonObject ship, JsonObject playerState, ShipSaveValues values)
    {
        // Always write name (allow empty string to clear a ship name)
        ship.Set("Name", values.Name ?? "");

        if (!string.IsNullOrEmpty(values.SelectedTypeName))
        {
            // When a custom (modified) filename is set, preserve it instead of
            // overwriting with the canonical filename for the selected type.
            // This allows imported ships with intentionally modified resource
            // paths to retain their custom values.
            if (!string.IsNullOrEmpty(values.CustomFilename))
            {
                var resource = ship.GetObject("Resource");
                resource?.Set("Filename", values.CustomFilename);
            }
            else
            {
                string filename = LookupFilenameForType(values.SelectedTypeName);
                var resource = ship.GetObject("Resource");
                if (resource != null && !string.IsNullOrEmpty(filename))
                    resource.Set("Filename", filename);
            }
        }

        if (values.ClassIndex >= 0 && values.ClassIndex != values.OriginalClassIndex)
        {
            string cls = ShipClasses[values.ClassIndex];
            // Set class on all ship inventories (Inventory, Inventory_TechOnly, Inventory_Cargo)
            // Sets class on all inventory objects.
            foreach (string invKey in new[] { "Inventory", "Inventory_TechOnly", "Inventory_Cargo" })
            {
                var inventory = ship.GetObject(invKey);
                var classObj = inventory?.GetObject("Class");
                classObj?.Set("InventoryClass", cls);
            }
        }

        try
        {
            var resource = ship.GetObject("Resource");
            var seedArr = resource?.GetArray("Seed");
            var normalizedSeed = SeedHelper.NormalizeSeed(values.Seed);
            if (seedArr != null && seedArr.Length > 1 && normalizedSeed != null)
                seedArr.Set(1, normalizedSeed);
        }
        catch { }

        // Write base stats to Inventory and Inventory_TechOnly.
        // For ships on v400+ Waypoint the game uses these two inventories;
        // Inventory_Cargo is NOT included for modern saves.
        string shipCategory = (values.SelectedTypeName ?? "").Contains("Alien", StringComparison.OrdinalIgnoreCase) ? "Alien" : "Normal";

        double writeDamage = Data.BaseStatLimits.ConditionalClampStatValue(shipCategory, "^SHIP_DAMAGE", values.Damage, Data.StatCategory.Ship, values.RawStatValues);
        double writeShield = Data.BaseStatLimits.ConditionalClampStatValue(shipCategory, "^SHIP_SHIELD", values.Shield, Data.StatCategory.Ship, values.RawStatValues);
        double writeHyperdrive = Data.BaseStatLimits.ConditionalClampStatValue(shipCategory, "^SHIP_HYPERDRIVE", values.Hyperdrive, Data.StatCategory.Ship, values.RawStatValues);
        double writeManeuver = Data.BaseStatLimits.ConditionalClampStatValue(shipCategory, "^SHIP_AGILE", values.Maneuver, Data.StatCategory.Ship, values.RawStatValues);

        // Only preserve the display text when clamping did not alter the value;
        // a clamped value would no longer match its original text.
        string? damageText = values.Damage == writeDamage ? values.DamageText : null;
        string? shieldText = values.Shield == writeShield ? values.ShieldText : null;
        string? hyperdriveText = values.Hyperdrive == writeHyperdrive ? values.HyperdriveText : null;
        string? maneuverText = values.Maneuver == writeManeuver ? values.ManeuverText : null;

        foreach (string invKey in new[] { "Inventory", "Inventory_TechOnly" })
        {
            var inv = ship.GetObject(invKey);
            if (inv == null) continue;
            StatHelper.WriteBaseStatValue(inv, "^SHIP_DAMAGE", writeDamage, damageText);
            StatHelper.WriteBaseStatValue(inv, "^SHIP_SHIELD", writeShield, shieldText);
            StatHelper.WriteBaseStatValue(inv, "^SHIP_HYPERDRIVE", writeHyperdrive, hyperdriveText);
            StatHelper.WriteBaseStatValue(inv, "^SHIP_AGILE", writeManeuver, maneuverText);
        }

        // ShipUsesLegacyColours is an array indexed per-ship; update the correct element
        SetShipUsesLegacyColours(playerState, values.ShipIndex, values.UseOldColours);

        try { RawNumberGuard.SetInt(playerState, "PrimaryShip", values.PrimaryShipIndex); }
        catch { }
    }

    /// <summary>
    /// Fully resets a ship slot by clearing its resource, name, inventories,
    /// and all associated data. The entry remains in the ShipOwnership array to
    /// preserve index alignment with parallel arrays such as ShipUsesLegacyColours.
    /// The slot is filtered out by BuildShipList() because Seed[0] becomes false.
    /// </summary>
    /// <param name="ship">The JSON object representing the ship to delete.</param>
    internal static void DeleteShipData(JsonObject ship)
    {
        // Clear the resource (filename + seed) - this is what marks the slot as empty
        var resource = ship.GetObject("Resource");
        if (resource != null)
        {
            resource.Set("Filename", "");
            var seedArr = resource.GetArray("Seed");
            if (seedArr != null && seedArr.Length > 1)
            {
                seedArr.Set(0, false);
                seedArr.Set(1, "0x0");
            }
        }

        // Clear the ship name
        ship.Set("Name", "");

        // Clear all three inventory types (Slots, BaseStatValues, ValidSlotIndices)
        ResetInventoryObject(ship.GetObject("Inventory"));
        ResetInventoryObject(ship.GetObject("Inventory_TechOnly"));
        ResetInventoryObject(ship.GetObject("Inventory_Cargo"));
    }

    /// <summary>
    /// Resets an inventory JSON object by clearing its Slots, ValidSlotIndices,
    /// BaseStatValues, and SpecialSlots arrays while preserving the object structure.
    /// </summary>
    private static void ResetInventoryObject(JsonObject? inventory)
    {
        if (inventory == null) return;

        ClearJsonArray(inventory.GetArray("Slots"));
        ClearJsonArray(inventory.GetArray("ValidSlotIndices"));
        ClearJsonArray(inventory.GetArray("BaseStatValues"));
        ClearJsonArray(inventory.GetArray("SpecialSlots"));
    }

    /// <summary>
    /// Invalidates a corvette's PlayerShipBase entry in PersistentPlayerBases
    /// by clearing its Objects array, preventing orphaned base data from
    /// persisting after the corvette ship is deleted.
    /// </summary>
    /// <param name="bases">The PersistentPlayerBases JSON array.</param>
    /// <param name="shipIndex">The ship's index in the ShipOwnership array.</param>
    internal static void InvalidateCorvetteBase(JsonArray? bases, int shipIndex)
    {
        if (bases == null) return;
        int baseIdx = FindCorvetteBaseIndex(bases, shipIndex);
        if (baseIdx < 0) return;

        var baseObj = bases.GetObject(baseIdx);
        ClearJsonArray(baseObj.GetArray("Objects"));
    }

    // --- Ship Customisation Data (CharacterCustomisationData) --------

    /// <summary>
    /// The CharacterCustomisationData array contains 26 entries. Entries at indices
    /// 3-8 correspond to ship slots 0-5 and entries at indices 17-22 correspond to
    /// ship slots 6-11. This method converts a ShipOwnership index to the matching
    /// CharacterCustomisationData index.
    /// </summary>
    /// <param name="shipIndex">Zero-based index in the ShipOwnership array (0-11).</param>
    /// <returns>The corresponding CharacterCustomisationData index, or -1 if out of range.</returns>
    internal static int ShipIndexToCcdIndex(int shipIndex)
    {
        if (shipIndex < 0 || shipIndex > 11) return -1;
        return shipIndex < 6 ? shipIndex + 3 : shipIndex - 6 + 17;
    }

    /// <summary>
    /// Resets the CharacterCustomisationData entry for a specific ship slot
    /// by clearing its DescriptorGroups, Colours, TextureOptions, and BoneScales
    /// arrays, resetting PaletteID/FCx to "^" and Scale to 1.0.
    /// </summary>
    /// <param name="ccdArray">The CharacterCustomisationData JSON array (expected 26 entries).</param>
    /// <param name="shipIndex">Zero-based index in the ShipOwnership array (0-11).</param>
    internal static void ResetShipCustomisation(JsonArray? ccdArray, int shipIndex)
    {
        if (ccdArray == null) return;
        int ccdIdx = ShipIndexToCcdIndex(shipIndex);
        if (ccdIdx < 0 || ccdIdx >= ccdArray.Length) return;

        try
        {
            var entry = ccdArray.GetObject(ccdIdx);
            entry.Set("SelectedPreset", "^");
            var cd = entry.GetObject("CustomData");
            if (cd != null)
                ResetCustomDataObject(cd);
        }
        catch { }
    }

    /// <summary>
    /// Resets a CustomData object to its empty/default state.
    /// </summary>
    private static void ResetCustomDataObject(JsonObject cd)
    {
        ClearJsonArray(cd.GetArray("DescriptorGroups"));
        cd.Set("PaletteID", "^");
        ClearJsonArray(cd.GetArray("Colours"));
        ClearJsonArray(cd.GetArray("TextureOptions"));
        ClearJsonArray(cd.GetArray("BoneScales"));
        cd.Set("Scale", 1.0);
    }

    /// <summary>
    /// Removes all elements from a JSON array (if it exists).
    /// </summary>
    private static void ClearJsonArray(JsonArray? arr)
    {
        if (arr == null) return;
        for (int i = arr.Length - 1; i >= 0; i--)
            arr.RemoveAt(i);
    }

    /// <summary>
    /// Retrieves the CharacterCustomisationData entry for a specific ship slot.
    /// Returns <c>null</c> if the array is missing or the index is out of range.
    /// </summary>
    /// <param name="ccdArray">The CharacterCustomisationData JSON array.</param>
    /// <param name="shipIndex">Zero-based index in the ShipOwnership array (0-11).</param>
    /// <returns>A deep-clone of the CCD entry, or <c>null</c>.</returns>
    internal static JsonObject? GetShipCustomisation(JsonArray? ccdArray, int shipIndex)
    {
        if (ccdArray == null) return null;
        int ccdIdx = ShipIndexToCcdIndex(shipIndex);
        if (ccdIdx < 0 || ccdIdx >= ccdArray.Length) return null;
        try
        {
            return ccdArray.GetObject(ccdIdx).DeepClone();
        }
        catch { return null; }
    }

    /// <summary>
    /// Writes a CharacterCustomisationData entry into the CCD array for a specific
    /// ship slot. All properties from <paramref name="ccdEntry"/> are copied into
    /// the target slot. If <paramref name="ccdEntry"/> is <c>null</c>, the slot is
    /// reset to default values instead.
    /// </summary>
    /// <param name="ccdArray">The CharacterCustomisationData JSON array.</param>
    /// <param name="shipIndex">Zero-based index in the ShipOwnership array (0-11).</param>
    /// <param name="ccdEntry">The CCD entry to write, or <c>null</c> to reset.</param>
    internal static void SetShipCustomisation(JsonArray? ccdArray, int shipIndex, JsonObject? ccdEntry)
    {
        if (ccdArray == null) return;
        int ccdIdx = ShipIndexToCcdIndex(shipIndex);
        if (ccdIdx < 0 || ccdIdx >= ccdArray.Length) return;

        if (ccdEntry == null)
        {
            ResetShipCustomisation(ccdArray, shipIndex);
            return;
        }

        try
        {
            var target = ccdArray.GetObject(ccdIdx);
            foreach (var name in ccdEntry.Names())
                target.Set(name, ccdEntry.Get(name));
        }
        catch { }
    }

    // --- Ship legacy colours (ShipUsesLegacyColours) ------------------

    /// <summary>
    /// Upper bound used when growing a short ShipUsesLegacyColours array.
    /// The game ships 12 slots; this is a runaway guard, not the slot count,
    /// so saves with a larger ShipOwnership array are still handled.
    /// </summary>
    private const int MaxLegacyColourSlots = 64;

    /// <summary>
    /// Reads the legacy-colour flag for a ship slot. The flag is not stored on the
    /// ship itself - it lives in <c>PlayerStateData.ShipUsesLegacyColours</c>, a bool
    /// array indexed in parallel with <c>ShipOwnership</c>.
    /// </summary>
    /// <param name="playerState">The player state JSON object (may be <c>null</c>).</param>
    /// <param name="shipIndex">Zero-based index in the ShipOwnership array.</param>
    /// <returns>The stored flag, or <c>false</c> when it cannot be read.</returns>
    internal static bool GetShipUsesLegacyColours(JsonObject? playerState, int shipIndex)
    {
        if (playerState == null || shipIndex < 0) return false;
        try
        {
            var legacyArr = playerState.GetArray("ShipUsesLegacyColours");
            if (legacyArr == null || shipIndex >= legacyArr.Length) return false;
            return legacyArr.Get(shipIndex) is bool b && b;
        }
        catch { return false; }
    }

    /// <summary>
    /// Writes the legacy-colour flag for a ship slot into
    /// <c>PlayerStateData.ShipUsesLegacyColours</c>.
    /// <para>
    /// Does nothing when the array is absent - a save without the key predates the
    /// flag and inventing a PlayerStateData member would be unsafe. When the array
    /// exists but is shorter than <paramref name="shipIndex"/> it is padded with
    /// <c>false</c>, which matches what <see cref="GetShipUsesLegacyColours"/>
    /// reports for those indices (and therefore what the UI displayed).
    /// </para>
    /// </summary>
    /// <param name="playerState">The player state JSON object (may be <c>null</c>).</param>
    /// <param name="shipIndex">Zero-based index in the ShipOwnership array.</param>
    /// <param name="value">The flag value to write.</param>
    internal static void SetShipUsesLegacyColours(JsonObject? playerState, int shipIndex, bool value)
    {
        if (playerState == null || shipIndex < 0 || shipIndex >= MaxLegacyColourSlots) return;
        try
        {
            var legacyArr = playerState.GetArray("ShipUsesLegacyColours");
            if (legacyArr == null) return;

            while (legacyArr.Length < shipIndex)
                legacyArr.Add(false);

            if (shipIndex < legacyArr.Length)
                legacyArr.Set(shipIndex, value);
            else
                legacyArr.Add(value);
        }
        catch { }
    }

    /// <summary>
    /// Reads the <c>UsesLegacyColours</c> flag from an exported ship wrapper
    /// (<c>{ Ship, Base?, CharacterCustomisationData?, UsesLegacyColours? }</c>).
    /// </summary>
    /// <param name="exportWrapper">The parsed export wrapper (may be <c>null</c>).</param>
    /// <returns>
    /// The flag, or <c>null</c> when the wrapper is null, the key is absent, or the
    /// value is not a bool. A <c>null</c> result means "the file does not say" and
    /// callers must leave the destination slot's existing flag untouched.
    /// </returns>
    internal static bool? TryGetExportedLegacyColours(JsonObject? exportWrapper)
    {
        if (exportWrapper == null) return null;
        try
        {
            return exportWrapper.Get("UsesLegacyColours") is bool b ? b : null;
        }
        catch { return null; }
    }

    /// <summary>
    /// Counts the number of valid (non-invalidated) ships in the ownership array.
    /// A ship is valid when its Resource.Seed[0] is true.
    /// </summary>
    internal static int CountValidShips(JsonArray shipOwnership)
    {
        int count = 0;
        for (int i = 0; i < shipOwnership.Length; i++)
        {
            try
            {
                var ship = shipOwnership.GetObject(i);
                var resource = ship.GetObject("Resource");
                var seedArr = resource?.GetArray("Seed");
                if (seedArr != null && seedArr.Length > 0 && seedArr.GetBool(0))
                    count++;
            }
            catch { }
        }
        return count;
    }

    /// <summary>
    /// Finds the first empty (invalidated) ship slot in the ownership array.
    /// A slot is empty when its Seed[0] is false.
    /// </summary>
    /// <param name="shipOwnership">The JSON array of ship ownership entries.</param>
    /// <returns>The index of the first empty slot, or -1 if all slots are occupied.</returns>
    internal static int FindEmptySlot(JsonArray shipOwnership)
    {
        for (int i = 0; i < shipOwnership.Length; i++)
        {
            try
            {
                var ship = shipOwnership.GetObject(i);
                var resource = ship.GetObject("Resource");
                var seedArr = resource?.GetArray("Seed");
                bool hasSeed = false;
                try { hasSeed = seedArr != null && seedArr.Length > 0 && seedArr.GetBool(0); }
                catch { }
                if (!hasSeed) return i;
            }
            catch { }
        }
        return -1;
    }

    /// <summary>
    /// Creates the default template ship in the given empty slot and resets that
    /// slot's customisation data.
    /// </summary>
    /// <param name="shipOwnership">The <c>ShipOwnership</c> array.</param>
    /// <param name="slotIndex">The zero-based index of an empty ship slot.</param>
    /// <param name="playerState">Player state used to reset customisation, or null.</param>
    /// <returns>The newly created ship object.</returns>
    internal static JsonObject AddDefaultShip(
        JsonArray shipOwnership,
        int slotIndex,
        JsonObject? playerState = null)
    {
        if (slotIndex < 0 || slotIndex >= shipOwnership.Length)
            throw new ArgumentOutOfRangeException(nameof(slotIndex));

        var ship = DefaultShipTemplate.Create();
        shipOwnership.Set(slotIndex, ship);

        if (playerState != null)
        {
            ResetShipCustomisation(playerState.GetArray("CharacterCustomisationData"), slotIndex);
            SetShipUsesLegacyColours(playerState, slotIndex, false);
        }

        return ship;
    }

    /// <summary>
    /// Returns the array index of the first valid (non-invalidated) ship, or -1 if none.
    /// </summary>
    internal static int FindFirstValidShipIndex(JsonArray shipOwnership)
    {
        for (int i = 0; i < shipOwnership.Length; i++)
        {
            try
            {
                var ship = shipOwnership.GetObject(i);
                var resource = ship.GetObject("Resource");
                var seedArr = resource?.GetArray("Seed");
                if (seedArr != null && seedArr.Length > 0 && seedArr.GetBool(0))
                    return i;
            }
            catch { }
        }
        return -1;
    }

    // --- Archive (ArchivedShipOwnership) helpers ---

    /// <summary>
    /// Determines whether an archived ship slot is occupied.
    /// A slot is occupied when its Ownership.Resource.Seed[0] is true.
    /// </summary>
    internal static bool IsArchivedShipSlotOccupied(JsonObject archivedSlot)
    {
        try
        {
            var ownership = archivedSlot.GetObject("Ownership");
            var resource = ownership?.GetObject("Resource");
            var seed = resource?.GetArray("Seed");
            if (seed != null && seed.Length > 0)
                return seed.GetBool(0);
        }
        catch { }
        return false;
    }

    /// <summary>
    /// Finds the first empty slot in the ArchivedShipOwnership array.
    /// Returns -1 if all slots are occupied.
    /// </summary>
    internal static int FindEmptyArchivedShipSlot(JsonArray archivedShips)
    {
        for (int i = 0; i < archivedShips.Length; i++)
        {
            try
            {
                var slot = archivedShips.GetObject(i);
                if (!IsArchivedShipSlotOccupied(slot))
                    return i;
            }
            catch { }
        }
        return -1;
    }

    /// <summary>
    /// Builds a display list of occupied archived ships for the import dialog.
    /// </summary>
    internal static List<ArchivedShipListItem> BuildArchivedShipList(JsonArray archivedShips)
    {
        var list = new List<ArchivedShipListItem>();
        for (int i = 0; i < archivedShips.Length; i++)
        {
            try
            {
                var slot = archivedShips.GetObject(i);
                if (!IsArchivedShipSlotOccupied(slot)) continue;

                string name = slot.GetString("ArchivedName") ?? "";
                string cls = "";
                try { cls = slot.GetObject("ArchivedInventoryClass")?.GetString("InventoryClass") ?? ""; } catch { }

                string filename = "";
                try { filename = slot.GetObject("Ownership")?.GetObject("Resource")?.GetString("Filename") ?? ""; } catch { }
                string typeName = LookupShipTypeName(filename);

                string display;
                if (string.IsNullOrEmpty(name))
                    display = string.IsNullOrEmpty(typeName) ? $"[{i + 1}] Ship - {cls}" : $"[{i + 1}] {typeName} - {cls}";
                else
                    display = $"[{i + 1}] {name} - {cls}";

                list.Add(new ArchivedShipListItem(display, i));
            }
            catch { }
        }
        return list;
    }

    /// <summary>
    /// Moves a ship from ShipOwnership into an ArchivedShipOwnership slot.
    /// Copies the ship data into the archive slot and resets the source slot.
    /// </summary>
    /// <param name="ship">The source ship JSON object from ShipOwnership.</param>
    /// <param name="shipIndex">The index of the ship in the ShipOwnership array.</param>
    /// <param name="archivedSlot">The target empty archive slot JSON object.</param>
    /// <param name="ccdArray">The CharacterCustomisationData array (may be null).</param>
    /// <param name="usesLegacyColours">Whether this ship uses legacy colours, from ShipUsesLegacyColours[shipIndex].</param>
    internal static void MoveShipToArchive(JsonObject ship, int shipIndex, JsonObject archivedSlot, JsonArray? ccdArray, bool usesLegacyColours)
    {
        // Copy full ship data into Ownership.
        // DeepClone is required so that the subsequent DeleteShipData call on the source ship
        // does not corrupt the shared nested objects (Resource, Inventory, etc.) in the archive slot.
        var ownership = archivedSlot.GetObject("Ownership");
        if (ownership != null)
        {
            var shipClone = ship.DeepClone();
            foreach (var key in shipClone.Names())
                ownership.Set(key, shipClone.Get(key));
        }

        // Copy CCD into Customisation.
        // DeepClone for the same reason: ResetShipCustomisation modifies the original ccdEntry in place.
        var ccdEntry = GetShipCustomisation(ccdArray, shipIndex);
        var customisation = archivedSlot.GetObject("Customisation");
        if (customisation != null && ccdEntry != null)
        {
            var ccdClone = ccdEntry.DeepClone();
            foreach (var key in ccdClone.Names())
                customisation.Set(key, ccdClone.Get(key));
        }

        // Set archive metadata
        archivedSlot.Set("UsesLegacyColours", usesLegacyColours);
        archivedSlot.Set("ArchivedName", ship.GetString("Name") ?? "");

        // ArchivedClass: ship class from Resource filename
        try
        {
            string filename = ship.GetObject("Resource")?.GetString("Filename") ?? "";
            string shipTypeName = LookupShipTypeName(filename);
            var archivedClass = archivedSlot.GetObject("ArchivedClass");
            archivedClass?.Set("ShipClass", string.IsNullOrEmpty(shipTypeName) ? "Fighter" : shipTypeName);
        }
        catch { }

        // ArchivedInventoryClass: inventory class from Inventory.Class
        try
        {
            string cls = ship.GetObject("Inventory")?.GetObject("Class")?.GetString("InventoryClass") ?? "C";
            var archivedInvClass = archivedSlot.GetObject("ArchivedInventoryClass");
            archivedInvClass?.Set("InventoryClass", cls);
        }
        catch { }

        // Reset the source ship slot in ShipOwnership
        DeleteShipData(ship);
        ResetShipCustomisation(ccdArray, shipIndex);
    }

    /// <summary>
    /// Imports an archived ship into a target ShipOwnership slot.
    /// Copies ship data from the archive into the target slot and clears the archive slot.
    /// </summary>
    /// <param name="archivedSlot">The source archive slot JSON object.</param>
    /// <param name="targetShip">The target empty ship slot in ShipOwnership.</param>
    /// <param name="targetIndex">The index in the ShipOwnership array.</param>
    /// <param name="ccdArray">The CharacterCustomisationData array (may be null).</param>
    /// <param name="playerState">
    /// The player state JSON object, used to restore <c>ShipUsesLegacyColours[targetIndex]</c>
    /// from the archive slot's <c>UsesLegacyColours</c>. When <c>null</c> the flag is left alone.
    /// This is the counterpart to the <c>usesLegacyColours</c> argument of
    /// <see cref="MoveShipToArchive"/>.
    /// </param>
    internal static void ImportShipFromArchive(JsonObject archivedSlot, JsonObject targetShip, int targetIndex, JsonArray? ccdArray, JsonObject? playerState = null)
    {
        // Read the archived legacy-colour flag BEFORE the archive metadata is reset
        // below (which clears UsesLegacyColours back to false).
        bool? archivedLegacyColours = null;
        try
        {
            if (archivedSlot.Get("UsesLegacyColours") is bool archivedFlag)
                archivedLegacyColours = archivedFlag;
        }
        catch { }

        // Copy ship data from Ownership to target ship slot.
        // DeepClone is required so that the subsequent DeleteShipData call on the archive slot
        // does not corrupt the shared nested objects (Resource, Inventory, etc.) in targetShip.
        var ownership = archivedSlot.GetObject("Ownership");
        if (ownership != null)
        {
            var ownershipClone = ownership.DeepClone();
            foreach (var key in ownershipClone.Names())
                targetShip.Set(key, ownershipClone.Get(key));
        }

        // Copy Customisation into CCD
        var customisation = archivedSlot.GetObject("Customisation");
        if (customisation != null)
            SetShipCustomisation(ccdArray, targetIndex, customisation);

        // Restore the legacy-colour flag into the live parallel array
        if (archivedLegacyColours.HasValue)
            SetShipUsesLegacyColours(playerState, targetIndex, archivedLegacyColours.Value);

        // Clear the archive slot
        var archivedOwnership = archivedSlot.GetObject("Ownership");
        if (archivedOwnership != null)
            DeleteShipData(archivedOwnership);

        // Reset archive metadata
        archivedSlot.Set("ArchivedName", "");
        archivedSlot.Set("UsesLegacyColours", false);
        var archCustomisation = archivedSlot.GetObject("Customisation");
        if (archCustomisation != null)
        {
            archCustomisation.Set("SelectedPreset", "^");
            var cd = archCustomisation.GetObject("CustomData");
            if (cd != null)
                ResetCustomDataObject(cd);
        }
        try { archivedSlot.GetObject("ArchivedInventoryClass")?.Set("InventoryClass", "C"); } catch { }
        try { archivedSlot.GetObject("ArchivedClass")?.Set("ShipClass", "Freighter"); } catch { }
    }

    /// <summary>
    /// Represents an item in the archived ship selection list for the import dialog.
    /// </summary>
    internal sealed class ArchivedShipListItem
    {
        public string DisplayName { get; }
        public int ArchiveIndex { get; }
        public ArchivedShipListItem(string displayName, int archiveIndex)
        {
            DisplayName = displayName;
            ArchiveIndex = archiveIndex;
        }
        public override string ToString() => DisplayName;
    }

    /// <summary>
    /// Determines whether a ship filename corresponds to a Corvette type.
    /// </summary>
    /// <param name="filename">The ship model resource filename.</param>
    /// <returns><c>true</c> if the filename indicates a Corvette; otherwise <c>false</c>.</returns>
    internal static bool IsCorvette(string filename)
    {
        return !string.IsNullOrEmpty(filename) &&
               filename.Contains("BIGGS", StringComparison.OrdinalIgnoreCase);
    }

    // Per ship type:
    //   Normal ships   -> [Ship, AllShips, AllShipsExceptAlien]
    //   Living Ship    -> [AlienShip, AllShips]
    //   Robot/Sentinel -> [RobotShip, Ship, AllShips, AllShipsExceptAlien]
    //   Corvette       -> [Corvette, Ship, AllShips, AllShipsExceptAlien]
    /// <summary>
    /// Maps a ship type display name to the Technology Category owner type
    /// used for inventory tech filtering. This determines which technology items
    /// can be installed in the ship's tech inventory.
    /// </summary>
    /// <param name="shipTypeName">The ship type display name (e.g. "Fighter", "Living Ship", "Corvette").</param>
    /// <returns>The Technology Category owner string for inventory filtering.</returns>
    internal static string GetOwnerTypeForShip(string shipTypeName)
    {
        return shipTypeName switch
        {
            "Living Ship" or "The Wraith" => "AlienShip",
            "Sentinel" or "Vintage Interceptor" => "RobotShip",
            "Corvette" => "Corvette",
            _ => "Ship" // Fighter, Hauler, Explorer, Shuttle, Exotic, Solar, etc.
        };
    }

    /// <summary>
    /// Converts a hexadecimal seed string (e.g. "0x1A2B..") to its decimal representation.
    /// </summary>
    /// <param name="hexSeed">The hex seed string, optionally prefixed with "0x".</param>
    /// <returns>The decimal value, or 0 if the string is empty or invalid.</returns>
    internal static long SeedToDecimal(string hexSeed)
    {
        if (string.IsNullOrEmpty(hexSeed)) return 0;
        var s = hexSeed.Trim();
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            s = s[2..];
        if (long.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out long result))
            return result;
        return 0;
    }

	/// <summary>
	/// Constructs a new, fully-structured <c>PlayerShipBase</c> entry for
	/// <c>PersistentPlayerBases</c> without relying on an existing entry in the
	/// save file as a template. All player-specific fields (GalacticAddress,
	/// Position, Forward, Owner, timestamps) are initialised to safe empty/zero
	/// defaults; the game will overwrite them the next time the player accesses
	/// the corvette in-game.
	/// This method exists for use with .nmsship ZIP format imports from NMS
	/// Model IO Tool which neglects to include the full base entry structure.
	/// </summary>
	/// <param name="userDataSlot">
	/// The zero-based <c>ShipOwnership</c> index of the corvette, written to
	/// the <c>UserData</c> field so the game and editor can match the base to
	/// its ship.
	/// </param>
	/// <param name="objects">
	/// The building-objects array to embed in the <c>Objects</c> field. Pass
	/// an empty <see cref="JsonArray"/> (not <c>null</c>) when no objects are
	/// available.
	/// </param>
	/// <returns>A new <see cref="JsonObject"/> representing the base entry.</returns>
	internal static JsonObject CreatePlayerShipBase(int userDataSlot, JsonArray objects)
    {
        // Position / Forward default to zero-vector
        var zeroVec = new JsonArray();
        zeroVec.Add(0.0); zeroVec.Add(0.0); zeroVec.Add(0.0);

        var forwardVec = new JsonArray();
        forwardVec.Add(0.0); forwardVec.Add(0.0); forwardVec.Add(1.0);

        var screenshotVec = new JsonArray();
        screenshotVec.Add(0.0); screenshotVec.Add(0.0); screenshotVec.Add(0.0);

        var screenshotPos = new JsonArray();
        screenshotPos.Add(0.0); screenshotPos.Add(0.0); screenshotPos.Add(0.0);

        // Owner block - all strings empty
        var owner = new JsonObject();
        owner.Set("LID", "");
        owner.Set("UID", "");
        owner.Set("USN", "");
        owner.Set("PTK", "");
        owner.Set("TS", 0.0);

        // BaseType discriminator required so FindCorvetteBaseIndex can match it.
        var baseType = new JsonObject();
        baseType.Set("PersistentBaseTypes", "PlayerShipBase");

        // GameMode and Difficulty blocks match the defaults seen in live saves.
        var gameMode = new JsonObject();
        gameMode.Set("PresetGameMode", "Normal");

        var diffPreset = new JsonObject();
        diffPreset.Set("DifficultyPresetType", "Normal");

        var difficulty = new JsonObject();
        difficulty.Set("DifficultyPreset", diffPreset);
        difficulty.Set("PersistentBaseDifficultyFlags", 0.0);

        var autoPower = new JsonObject();
        autoPower.Set("BaseAutoPowerSetting", "UseDefault");

        // Assemble the full entry in the same field order as live saves.
        var entry = new JsonObject();
        entry.Set("BaseVersion", 8.0);
        entry.Set("OriginalBaseVersion", 8.0);
        entry.Set("GalacticAddress", 0.0);
        entry.Set("Position", zeroVec);
        entry.Set("Forward", forwardVec);
        entry.Set("UserData", (double)userDataSlot);
        entry.Set("LastUpdateTimestamp", 0.0);
        entry.Set("Objects", objects);
        entry.Set("RID", "");
        entry.Set("Owner", owner);
        entry.Set("Name", "Default");
        entry.Set("BaseType", baseType);
        entry.Set("LastEditedById", "");
        entry.Set("LastEditedByUsername", "");
        entry.Set("ScreenshotAt", screenshotVec);
        entry.Set("ScreenshotPos", screenshotPos);
        entry.Set("GameMode", gameMode);
        entry.Set("Difficulty", difficulty);
        entry.Set("PlatformToken", "");
        entry.Set("IsReported", false);
        entry.Set("IsFeatured", false);
        entry.Set("AutoPowerSetting", autoPower);

        return entry;
    }

    /// <summary>
    /// Finds the index of a corvette's player ship base entry in the PersistentPlayerBases array.
    /// Matches by the base's UserData field, which stores the ShipOwnership index directly.
    /// Only bases with BaseType "PlayerShipBase" are considered.
    /// </summary>
    /// <param name="bases">The persistent player bases JSON array.</param>
    /// <param name="shipIndex">The ship's index in the ShipOwnership array.</param>
    /// <returns>The base index, or -1 if not found.</returns>
    internal static int FindCorvetteBaseIndex(JsonArray? bases, int shipIndex)
    {
        if (bases == null) return -1;

        for (int i = 0; i < bases.Length; i++)
        {
            try
            {
                var b = bases.GetObject(i);
                var baseType = b.GetObject("BaseType");
                if (baseType == null) continue;
                string bt = baseType.GetString("PersistentBaseTypes") ?? "";
                if (!bt.Equals("PlayerShipBase", StringComparison.OrdinalIgnoreCase))
                    continue;

                long ud = 0;
                try { ud = (long)b.GetDouble("UserData"); } catch { }
                if (ud == shipIndex)
                    return i;
            }
            catch { }
        }

        return -1;
    }

    /// <summary>
    /// Gets the display name of the primary ship from the ship ownership array.
    /// </summary>
    /// <param name="shipOwnership">The JSON array of ship ownership entries.</param>
    /// <param name="primaryIndex">The index of the primary ship.</param>
    /// <returns>The ship name, or "Unknown" if unavailable.</returns>
    internal static string GetPrimaryShipName(JsonArray? shipOwnership, int primaryIndex)
    {
        if (shipOwnership == null || primaryIndex < 0 || primaryIndex >= shipOwnership.Length)
            return "Unknown";
        try
        {
            var ship = shipOwnership.GetObject(primaryIndex);
            string name = ship.GetString("Name") ?? "";
            return string.IsNullOrEmpty(name) ? $"Ship {primaryIndex + 1}" : name;
        }
        catch { return "Unknown"; }
    }

    /// <summary>
    /// Checks whether the CCD entry represents the default/blank customisation
    /// (all empty collections, Scale 1.0, SelectedPreset "^", PaletteID "^").
    /// </summary>
    internal static bool IsCcdDefault(JsonObject ccd)
    {
        try
        {
            string preset = ccd.GetString("SelectedPreset") ?? "";
            if (preset != "^" && preset != "") return false;

            var custom = ccd.GetObject("CustomData");
            if (custom == null) return true;

            string palette = custom.GetString("PaletteID") ?? "";
            if (palette != "^" && palette != "") return false;

            foreach (var name in new[] { "DescriptorGroups", "Colours", "TextureOptions", "BoneScales" })
            {
                var arr = custom.GetArray(name);
                if (arr != null && arr.Length > 0) return false;
            }

            return true;
        }
        catch
        {
            return true;
        }
    }

    /// <summary>
    /// Attempts to read a .nmsship file as a ZIP archive containing so.json, ccd.json, and objects.json.
    /// Returns null if the file is not a ZIP or does not contain so.json.
    /// This is to support IO Tool exports which are ZIPs containing the ship data in JSON files within.
    /// </summary>
    internal static (JsonObject ship, JsonObject? ccd, JsonArray? objects)? TryReadNmsshipZip(string filePath)
    {
        try
        {
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            byte[] header = new byte[4];
            if (fs.Read(header, 0, 4) < 4) return null;
            // PK header check (ZIP magic: 0x50 0x4B 0x03 0x04)
            // WHO'S TOES ARE THOSE???
            if (header[0] != 0x50 || header[1] != 0x4B || header[2] != 0x03 || header[3] != 0x04)
                return null;

            fs.Position = 0;
            using var archive = new ZipArchive(fs, ZipArchiveMode.Read);

            var soEntry = archive.GetEntry("so.json");
            if (soEntry == null) return null;

            JsonObject ship;
            using (var reader = new StreamReader(soEntry.Open()))
            {
                string json = reader.ReadToEnd();
                ship = JsonObject.Parse(json);
            }

            JsonObject? ccd = null;
            var ccdEntry = archive.GetEntry("ccd.json");
            if (ccdEntry != null)
            {
                using var reader = new StreamReader(ccdEntry.Open());
                string json = reader.ReadToEnd();
                ccd = JsonObject.Parse(json);
            }

            JsonArray? objects = null;
            var objectsEntry = archive.GetEntry("objects.json");
            if (objectsEntry != null)
            {
                using var reader = new StreamReader(objectsEntry.Open());
                string json = reader.ReadToEnd();
                objects = JsonArray.Parse(json);
            }

            return (ship, ccd, objects);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Represents an item in the ship selection list.
    /// </summary>
    internal sealed class ShipListItem
    {
        /// <summary>The display name shown for this ship.</summary>
        public string DisplayName { get; set; }
        /// <summary>The index of this ship in the ship ownership array.</summary>
        public int DataIndex { get; }

        /// <summary>
        /// Initializes a new ship list item.
        /// </summary>
        /// <param name="displayName">The display name for the ship.</param>
        /// <param name="dataIndex">The index in the ownership array.</param>
        public ShipListItem(string displayName, int dataIndex)
        {
            DisplayName = displayName;
            DataIndex = dataIndex;
        }

        /// <inheritdoc/>
        public override string ToString() => DisplayName;
    }

    /// <summary>
    /// Represents a ship type in the type selection combo box.
    /// Carries the English internal name for data lookups while displaying a localised name.
    /// When <see cref="CustomFilename"/> is set, the item represents a ship whose resource
    /// filename was intentionally modified from the default for that type.
    /// </summary>
    internal sealed class ShipTypeItem
    {
        /// <summary>The English ship type name used for data lookups via LookupFilenameForType.</summary>
        public string InternalName { get; }
        /// <summary>The localised display name shown in the combo box.</summary>
        public string DisplayName { get; }
        /// <summary>
        /// When non-null, this item represents a ship with a modified (non-canonical)
        /// resource filename. The value is the actual custom filename that should be
        /// preserved on save instead of the canonical filename for the type.
        /// </summary>
        public string? CustomFilename { get; }

        public ShipTypeItem(string internalName, string displayName, string? customFilename = null)
        {
            InternalName = internalName;
            DisplayName = displayName;
            CustomFilename = customFilename;
        }

        /// <inheritdoc/>
        public override string ToString() => DisplayName;
    }

    /// <summary>
    /// Holds loaded ship data for display and editing in the UI.
    /// </summary>
    internal sealed class ShipData
    {
        /// <summary>The player-assigned ship name.</summary>
        public string Name { get; set; } = "";
        /// <summary>The ship model resource filename.</summary>
        public string Filename { get; set; } = "";
        /// <summary>The resolved ship type display name (e.g. "Fighter", "Hauler").</summary>
        public string ShipTypeName { get; set; } = "";
        /// <summary>
        /// Whether the ship's resource filename differs from the canonical filename
        /// for its resolved type, indicating an intentional modification.
        /// </summary>
        public bool IsResourceModified { get; set; }
        /// <summary>The ship's procedural generation seed as a hex string.</summary>
        public string Seed { get; set; } = "";
        /// <summary>Index into <see cref="ShipClasses"/> for the ship's class grade.</summary>
        public int ClassIndex { get; set; } = -1;
        /// <summary>Whether the ship uses legacy colour rendering.</summary>
        public bool UseOldColours { get; set; }
        /// <summary>The ship's base damage stat.</summary>
        public double Damage { get; set; }
        /// <summary>The ship's base shield stat.</summary>
        public double Shield { get; set; }
        /// <summary>The ship's base hyperdrive stat.</summary>
        public double Hyperdrive { get; set; }
        /// <summary>The ship's base maneuverability stat.</summary>
        public double Maneuver { get; set; }
        /// <summary>The original text representation of the damage stat from the save file.</summary>
        public string DamageText { get; set; } = "0";
        /// <summary>The original text representation of the shield stat from the save file.</summary>
        public string ShieldText { get; set; } = "0";
        /// <summary>The original text representation of the hyperdrive stat from the save file.</summary>
        public string HyperdriveText { get; set; } = "0";
        /// <summary>The original text representation of the maneuver stat from the save file.</summary>
        public string ManeuverText { get; set; } = "0";
        /// <summary>The ship's cargo inventory JSON object.</summary>
        public JsonObject? Inventory { get; set; }
        /// <summary>The ship's tech-only inventory JSON object.</summary>
        public JsonObject? TechInventory { get; set; }
        /// <summary>Label describing the maximum supported cargo inventory size.</summary>
        public string CargoMaxLabel { get; set; } = "";
        /// <summary>Label describing the maximum supported tech inventory size.</summary>
        public string TechMaxLabel { get; set; } = "";
        /// <summary>Suggested filename for exporting the cargo inventory.</summary>
        public string InvExportFileName { get; set; } = "";
        /// <summary>Suggested filename for exporting the tech inventory.</summary>
        public string TechExportFileName { get; set; } = "";
    }

    /// <summary>
    /// Holds values to be saved back to a ship's JSON data.
    /// </summary>
    internal sealed class ShipSaveValues
    {
        /// <summary>The ship name to set.</summary>
        public string Name { get; set; } = "";
        /// <summary>The selected ship type display name, or <c>null</c> to leave unchanged.</summary>
        public string? SelectedTypeName { get; set; }
        /// <summary>
        /// When non-null, this is a custom (modified) resource filename that should be
        /// preserved on save instead of looking up the canonical filename from the type name.
        /// </summary>
        public string? CustomFilename { get; set; }
        /// <summary>Index into <see cref="ShipClasses"/> for the desired class grade.</summary>
        public int ClassIndex { get; set; } = -1;
        /// <summary>Original class index loaded from save; used to skip class writes when unchanged.</summary>
        public int OriginalClassIndex { get; set; } = -1;
        /// <summary>The seed hex string to set.</summary>
        public string Seed { get; set; } = "";
        /// <summary>The damage stat value to write.</summary>
        public double Damage { get; set; }
        /// <summary>The shield stat value to write.</summary>
        public double Shield { get; set; }
        /// <summary>The hyperdrive stat value to write.</summary>
        public double Hyperdrive { get; set; }
        /// <summary>The maneuverability stat value to write.</summary>
        public double Maneuver { get; set; }
        /// <summary>Display text for the damage stat, used to create a RawDouble on save.</summary>
        public string? DamageText { get; set; }
        /// <summary>Display text for the shield stat, used to create a RawDouble on save.</summary>
        public string? ShieldText { get; set; }
        /// <summary>Display text for the hyperdrive stat, used to create a RawDouble on save.</summary>
        public string? HyperdriveText { get; set; }
        /// <summary>Display text for the maneuver stat, used to create a RawDouble on save.</summary>
        public string? ManeuverText { get; set; }
        /// <summary>Whether to use legacy colour rendering.</summary>
        public bool UseOldColours { get; set; }
        /// <summary>The zero-based index of this ship in the ShipOwnership array.</summary>
        public int ShipIndex { get; set; } = -1;
        /// <summary>The index of the ship to set as primary.</summary>
        public int PrimaryShipIndex { get; set; }

        /// <summary>Raw (unclamped) stat values read from JSON at load time.
        /// When set, each stat is only written if the UI value differs from
        /// the clamped raw value - preserving externally-edited values.</summary>
        public Dictionary<string, double>? RawStatValues { get; set; }
    }

    // --- Corvette optimisation ---

    /// <summary>Minimum scale for the beam-up landing bay.</summary>
    private const double MinBeamUpScale = 0.058;

    /// <summary>
    /// Returns the optimiser sort priority for a corvette building object.
    ///
    /// Uses the game's own <c>CorvettePartCategory</c> data (loaded from
    /// <c>Corvette.json</c> via <see cref="Data.StarshipDatabase"/>) to
    /// determine the correct category.  Only five functional categories
    /// are sorted; everything else is left unsorted at the end.
    ///
    /// The priority order is:
    /// Reactors -> Engines -> Landing Gears -> Landing Bays -> Cockpit -> Other
    /// </summary>
    internal static int GetPartPriority(string objectId)
        => Data.StarshipDatabase.GetOptimizerPriority(objectId);

    /// <summary>
    /// Optimises a corvette's base building objects by reordering them to improve
    /// the ships stats/handling in game.
    ///
    /// The priority order is determined by the game's own CorvettePartCategory data:
    /// Reactors -> Engines (Thrusters + Wings) -> Landing Gears -> Landing Bays -> Cockpit -> Other
    ///
    /// Only functional parts (Reactor, Engine, Gear, Access, Cockpit) are sorted.
    /// Non-functional parts (Wing, Shield, Hull, Connector, Interior, Decor, Gun,
    /// Hab, etc.) are left unsorted at the end, preserving original save order.
    ///
    /// Within categories 1-4 a fixed sub-order is used; landing bays and cockpits
    /// keep their original relative order; the Other group sorts alphabetically by
    /// display name (falling back to ObjectID).
    ///
    /// The optimisation also enforces these Corvette game rules:
    ///   - The first cockpit becomes the camera cockpit
    ///   - The second cockpit becomes the boarding cockpit
    ///   - The highest landing bay becomes the active beam-up destination
    ///   - The beam-up landing bay must be at least 0.058 in scale
    ///   
    /// Enforcements are derived from community testing and input.
    /// 
    /// </summary>
    /// <param name="bases">The PersistentPlayerBases array from the save.</param>
    /// <param name="shipIndex">The ship's index in the ShipOwnership array.</param>
    /// <returns>The number of objects whose position changed, or -1 if the base was not found.</returns>
    internal static int OptimiseCorvetteBase(JsonArray? bases, int shipIndex)
    {
        if (bases == null) return -1;

        int baseIdx = FindCorvetteBaseIndex(bases, shipIndex);
        if (baseIdx < 0) return -1;

        var baseObj = bases.GetObject(baseIdx);
        var objectsArr = baseObj.GetArray("Objects");
        if (objectsArr == null || objectsArr.Length <= 1) return 0;

        return ReorderBuildingObjects(objectsArr);
    }

    /// <summary>
    /// Checks whether a corvette's building objects are already in the order
    /// that <see cref="OptimiseCorvetteBase"/> would produce. This is a
    /// non-destructive read-only check used to display an indicator dot.
    /// </summary>
    /// <param name="bases">The PersistentPlayerBases array.</param>
    /// <param name="shipIndex">The ship's slot index in ShipOwnership.</param>
    /// <returns>
    /// <c>true</c> if the objects are already in optimised order (or the base
    /// has 0-1 objects); <c>false</c> if they would be reordered; also
    /// <c>true</c> if the base cannot be found (nothing to optimise).
    /// </returns>
    internal static bool IsCorvetteOptimised(JsonArray? bases, int shipIndex)
    {
        if (bases == null) return true;

        int baseIdx = FindCorvetteBaseIndex(bases, shipIndex);
        if (baseIdx < 0) return true;

        var baseObj = bases.GetObject(baseIdx);
        var objectsArr = baseObj.GetArray("Objects");
        if (objectsArr == null || objectsArr.Length <= 1) return true;

        // Build the expected order by extracting priorities and sort keys,
        // then comparing against the current order without mutating anything.
        int count = objectsArr.Length;
        var items = new List<(int origIndex, int priority, string objectId)>(count);
        for (int i = 0; i < count; i++)
        {
            var obj = objectsArr.GetObject(i);
            string objectId = "";
            try { objectId = obj.GetString("ObjectID") ?? ""; } catch { }
            int priority = GetPartPriority(objectId);
            items.Add((i, priority, objectId));
        }

        // Create a sorted copy of indices using the same comparator as ReorderBuildingObjects
        var sortedIndices = new List<int>(count);
        for (int i = 0; i < count; i++) sortedIndices.Add(i);

        sortedIndices.Sort((a, b) =>
        {
            var ia = items[a];
            var ib = items[b];

            int cmp = ia.priority.CompareTo(ib.priority);
            if (cmp != 0) return cmp;

            string keyA = GetSortKey(ia.priority, ia.objectId, ia.origIndex);
            string keyB = GetSortKey(ib.priority, ib.objectId, ib.origIndex);
            cmp = string.Compare(keyA, keyB, StringComparison.OrdinalIgnoreCase);
            if (cmp != 0) return cmp;

            return ia.origIndex.CompareTo(ib.origIndex);
        });

        // If the sorted order matches the original order, the array is already optimised
        for (int i = 0; i < count; i++)
        {
            if (sortedIndices[i] != i) return false;
        }

        return true;
    }

    /// <summary>
    /// Reads the Scale value from an object.
    /// Returns 1.0 if Scale is missing or malformed.
    /// </summary>
    private static double GetScale(JsonObject obj)
    {
        try { return obj.GetDouble("Scale"); }
        catch { return 1.0; }
    }

    /// <summary>
    /// Reorders a building objects array in place by part category priority.
    /// The priority order is driven by the game's own CorvettePartCategory data:
    /// Reactors -> Engines -> Landing Gears -> Landing Bays -> Cockpit -> Other
    ///
    /// Within categories 1-4 (reactors, thrusters, wings, gears) a fixed sub-order
    /// from the priority map is used. Landing bays and cockpits preserve their
    /// original relative order, and the Other group sorts alphabetically by display
    /// name (falling back to ObjectID).
    ///
    /// Corvette rules enforced:
    /// The last landing bay in the reordered array is the beam-up destination and
    /// must have Scale >= 0.058f - if below, it is clamped up.
    /// </summary>
    /// <param name="objects">The Objects array from a PersistentPlayerBase entry.</param>
    /// <returns>The number of objects whose position changed.</returns>
    internal static int ReorderBuildingObjects(JsonArray objects)
    {
        int count = objects.Length;
        if (count <= 1) return 0;

        // Extract all objects with their original indices and priority
        var items = new List<(int origIndex, int priority, string objectId, JsonObject obj)>(count);
        for (int i = 0; i < count; i++)
        {
            var obj = objects.GetObject(i);
            string objectId = "";
            try { objectId = obj.GetString("ObjectID") ?? ""; } catch { }
            int priority = GetPartPriority(objectId);
            items.Add((i, priority, objectId, obj));
        }

        // Snapshot the original object IDs so the number of moved objects can be reported
        var originalIds = new string[count];
        for (int i = 0; i < count; i++)
            originalIds[i] = items[i].objectId;

        // Sort matching algorithm:
        //   Primary: by category priority (Reactor -> Engine -> Gear -> Access -> Cockpit -> Other)
        //   Secondary (then by with StringComparison.OrdinalIgnoreCase):
        //     - Categories 1->4 (Reactor, Thruster, Wing, Gear) by fixed sub-order from priority map
        //     - Categories 5->6 (Access, Cockpit) preserve original array index
        //     - Other (int.MaxValue): alphabetically by object list display name, fallback to ObjectID
        //   Tertiary: origIndex tiebreaker (in place of LINQ)
        items.Sort((a, b) =>
        {
            int cmp = a.priority.CompareTo(b.priority);
            if (cmp != 0) return cmp;

            string keyA = GetSortKey(a.priority, a.objectId, a.origIndex);
            string keyB = GetSortKey(b.priority, b.objectId, b.origIndex);
            cmp = string.Compare(keyA, keyB, StringComparison.OrdinalIgnoreCase);
            if (cmp != 0) return cmp;

            // Stable tiebreaker: preserve original array order for equal keys
            return a.origIndex.CompareTo(b.origIndex);
        });

        // Enforce the beam-up landing bay scale >= 0.058f.
        // The last Access category object is the beam-up destination
        int lastAccessIdx = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].priority == Data.StarshipDatabase.AccessPriority)
                lastAccessIdx = i;
        }
        if (lastAccessIdx >= 0)
        {
            var bayObj = items[lastAccessIdx].obj;
            double scale = GetScale(bayObj);
            if (scale < MinBeamUpScale)
            {
                bayObj.Set("Scale", MinBeamUpScale);
            }
        }

        // Rebuild the array in sorted order and report how many positions changed
        int moved = 0;
        for (int i = 0; i < count; i++)
        {
            if (!string.Equals(items[i].objectId, originalIds[i], StringComparison.Ordinal))
                moved++;
        }

        objects.Clear();
        foreach (var (_, _, _, obj) in items)
            objects.Add(obj);

        return moved;
    }

    /// <summary>
    /// Computes the secondary sort key for a corvette building object.
    /// </summary>
    private static string GetSortKey(int priority, string objectId, int origIndex)
    {
        // Access (5) and Cockpit (6) preserve original index
        if (priority == Data.StarshipDatabase.AccessPriority ||
            priority == Data.StarshipDatabase.CockpitPriority)
        {
            return origIndex.ToString("D6", CultureInfo.InvariantCulture);
        }

        // Other (int.MaxValue): alphabetical by object list display name, fallback to ObjectID
        if (priority == Data.StarshipDatabase.OtherPriority)
        {
            string displayName = Data.StarshipDatabase.GetDisplayName(objectId);
            return !string.IsNullOrEmpty(displayName) ? displayName : objectId;
        }

        // Categories 1 -> 4 (Reactor, Thruster, Wing, Gear) by fixed sub-order
        return Data.StarshipDatabase.GetSubOrder(objectId).ToString("D6", CultureInfo.InvariantCulture);
    }
}
