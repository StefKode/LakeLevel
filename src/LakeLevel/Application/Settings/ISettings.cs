
namespace LakeLevel.Application.Settings;

/// <summary>Configuration for reading times and polling.</summary>
interface ISchedulerSettings
{
    /// <summary>Local reading time in HH:mm:ss format.</summary>
    string GetReadingAt();

    /// <summary>Polling interval in seconds.</summary>
    int GetSchedulerResolution_s();

    /// <summary>Whether every polling check should trigger a reading.</summary>
    bool GetAlwaysTrigger();
}

interface IWaterLevelSourceSettings
{
    float GetBaseLevelNN();
}