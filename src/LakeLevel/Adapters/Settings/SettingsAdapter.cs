using Microsoft.Extensions.Options;

using LakeLevel.Application.Settings;

namespace LakeLevel.Adapters.Settings;

class SchedulerSettingsAdapter(IOptions<SchedulerSettings> schedSettings)
                                : ISchedulerSettings
{
    private readonly string ReadingAt = schedSettings.Value.ReadingAt;
    private readonly int SchedResolution_s = schedSettings.Value.SchedulerResolution_s;
    private readonly bool AlwaysTrigger = schedSettings.Value.AlwaysTrigger;

    public string GetReadingAt() => ReadingAt;
    public int GetSchedulerResolution_s() => SchedResolution_s;
    public bool GetAlwaysTrigger() => AlwaysTrigger;
}

class WaterLevelSourceSettingsAdapter(IOptions<WaterLevelSource> settings)
                                      : IWaterLevelSourceSettings
{
    private readonly float BaseLevel_NN = settings.Value.BaseLevel_NN;

    public float GetBaseLevelNN() => BaseLevel_NN;
}