
namespace LakeLevel.Application;

/// <summary>Configuration for reading times and polling.</summary>
record SchedulerConfig (
    string ReadingAt,
    int SchedulerResolution_s,
    bool AlwaysTrigger
);


record WaterLevelSourceConfig (
    float BaseLevelNN
);