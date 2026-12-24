namespace TR.Export.ArcGis.Models;

/// <summary>
/// What is sent to ArcGIS for one CAD entity: the attributes every entity has.
/// Entity-type specific models (with their geometry) derive from this record.
/// </summary>
public record EntityFeature
{
    public const int ContentHashMaxLength = 32;

    /// <summary>Stable id: the same entity gets the same uid on every run.</summary>
    public required Guid Uid { get; init; }

    /// <summary>The source entity's handle.</summary>
    public required long Handle { get; init; }

    /// <summary>Drawing name.</summary>
    public required string Origin { get; init; }

    /// <summary>Model name.</summary>
    public required string Model { get; init; }

    /// <summary>Layer name.</summary>
    public required string Level { get; init; }

    /// <summary>Linetype name.</summary>
    public required string LineStyle { get; init; }

    /// <summary>Color, ByLayer resolved to the layer's color.</summary>
    public required string Color { get; init; }

    /// <summary>Lineweight.</summary>
    public required int Weight { get; init; }

    /// <summary>The geometry in the layer's format; null when the entity has none.</summary>
    public Geometry? Geometry { get; init; }

    /// <summary>Hash of geometry + attributes, at most <see cref="ContentHashMaxLength"/> characters.</summary>
    public required string ContentHash
    {
        get;
        init => field = value.Length <= ContentHashMaxLength
            ? value
            : throw new ArgumentException($"ContentHash must be at most {ContentHashMaxLength} characters.", nameof(ContentHash));
    }

    /// <summary>The attribute values keyed by the feature layer's field names.</summary>
    public virtual IReadOnlyDictionary<string, object?> ToAttributes() => new Dictionary<string, object?>
    {
        [Fields.Uid] = Uid.ToString("B").ToUpperInvariant(), // ArcGIS GUID format: {XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX}
        [Fields.Handle] = Handle,
        [Fields.Origin] = Origin,
        [Fields.Model] = Model,
        [Fields.Level] = Level,
        [Fields.LineStyle] = LineStyle,
        [Fields.Color] = Color,
        [Fields.Weight] = Weight,
        [Fields.ContentHash] = ContentHash,
    };

    /// <summary>The feature layer's field names.</summary>
    public static class Fields
    {
        public const string Uid = "uid";
        public const string Handle = "handle";
        public const string Origin = "origin";
        public const string Model = "model";
        public const string Level = "level_";
        public const string LineStyle = "line_style";
        public const string Color = "color";
        public const string Weight = "weight";
        public const string ContentHash = "content_hash";
    }
}
