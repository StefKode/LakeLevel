using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Defines configuration models for notifications, water-level acquisition, scheduling, and storage.
/// </summary>
namespace LakeLevel.Adapters.Settings;

/// <summary>Configuration for Pushover notifications.</summary>
[ExcludeFromCodeCoverage]
public class PushoverSettings
{
    /// <summary>Pushover user key.</summary>
    public required string UserKey {get;set;} = "";
    /// <summary>Pushover application token.</summary>
    public required string ApiToken {get;set;} = "";
}

/// <summary>Configuration for the water-level source and reference elevation.</summary>
[ExcludeFromCodeCoverage]
public class WaterLevelSource
{
    /// <summary>URL of the source page.</summary>
    public required string Url {get;set;} = "";
    /// <summary>Reference elevation used to calculate the relative water level.</summary>
    public required float BaseLevel_NN {get;set;} = default;
}

/// <summary>Configuration for reading times and polling.</summary>
public class SchedulerSettings
{
    /// <summary>Local reading time in HH:mm:ss format.</summary>
    public required string ReadingAt {get;set;} = "";
    /// <summary>Polling interval in seconds.</summary>
    public required int SchedulerResolution_s {get;set;} = 60;
    /// <summary>Whether every polling check should trigger a reading.</summary>
    public required bool AlwaysTrigger {get;set;} = false;
}

/// <summary>Configuration for storage / database type</summary>
[ExcludeFromCodeCoverage]
public class StorageSettings
{
    public bool UseTestingBackEnd{get;set;} = false; 
}