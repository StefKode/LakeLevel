
namespace LakeLevel.Application;

/// <summary>Configuration for reading times and polling.</summary>
public record SchedulerConfig (
    string ReadingAt,
    int SchedulerResolution_s,
    bool AlwaysTrigger
);


public record WaterLevelSourceConfig (
    float BaseLevelNN
);