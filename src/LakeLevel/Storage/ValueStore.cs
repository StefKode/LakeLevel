using LakeLevel.API;
namespace LakeLevel.Storage;

public interface IValueStoreBackEnd
{
    void SetValue(DateTimeOffset time, float value);
}

class ValueStore(IValueStoreBackEnd storeBackEnd)
{
    private readonly IValueStoreBackEnd Store = storeBackEnd;

    public void Update(LakeLevelMeasurement measurement)
    {
        Store.SetValue(measurement.Time, measurement.Level);
    }
}