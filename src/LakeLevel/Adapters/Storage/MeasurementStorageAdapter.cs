using Microsoft.Extensions.Options;

using LakeLevel.Adapters.Settings;
using LakeLevel.Application.Storage;
using LakeLevel.Application;

namespace LakeLevel.Adapters.Storage;

class MeasurementStoreAdapter(IOptions<WaterLevelSource> options,
                              MeasurementStorage store):
                              IMeasurementStorage
{
    private readonly float BaseLevel_NN = options.Value.BaseLevel_NN;
    private readonly MeasurementStorage Store = store;
    
    public async Task StoreMeasurementAsync(LakeLevelMeasurement measurement, 
                                            CancellationToken cancellationToken = default)
    {
        await Store.StoreMeasurementAsync(measurement, BaseLevel_NN, cancellationToken);
    }

}