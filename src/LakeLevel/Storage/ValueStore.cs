using LakeLevel.API;

namespace LakeLevel.Storage;

/// <summary>Accepts timestamped water-level values for storage.</summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public interface IValueStoreBackEnd
{
    /// <summary>Stores a value with its measurement time.</summary>
    void SetValue(DateTimeOffset time, float value);
}

/// <summary>Passes measurements to a storage backend.</summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
class ValueStore(IValueStoreBackEnd storeBackEnd)
{
    private readonly IValueStoreBackEnd Store = storeBackEnd;

    /// <summary>Passes a measurement to the backend.</summary>
    public void Update(LakeLevelMeasurement measurement)
    {
        Store.SetValue(measurement.Time, measurement.Level);
    }
}