using Microsoft.Extensions.Options;

using LakeLevel.Application.Settings;

/// <summary>
/// Defines the contract for checking scheduled triggers and waiting between polls.
/// </summary>
public interface IScheduler
{
    bool CheckTrigger();
    Task WaitAsync(CancellationToken cancellationToken);
}

/// <summary>Checks the configured reading time and controls polling delays.</summary>
class Scheduler(ISchedulerSettings settings,
                TimeProvider timeProviderRef): IScheduler
{
    private readonly TimeOnly TriggerT = TimeOnly.ParseExact(settings.GetReadingAt(), "HH:mm:ss");
    private readonly int PollingInterval_s = settings.GetSchedulerResolution_s();
    private readonly bool AlwaysTrigger = settings.GetAlwaysTrigger();
    private readonly TimeProvider timeProvider = timeProviderRef;
    private DateTime LastDT = timeProviderRef.GetLocalNow().DateTime;

    /// <summary>Checks whether the reading should trigger at the current time.</summary>
    public bool CheckTrigger()
    {
        DateTime NowDT = timeProvider.GetLocalNow().DateTime;
        DateTime TestDT = NowDT.Date
                            .AddHours(TriggerT.Hour)
                            .AddMinutes(TriggerT.Minute)
                            .AddSeconds(TriggerT.Second);
        bool result = false;

        if (AlwaysTrigger)
        {
            return true;
        }
        
        // Trigger when polling crosses today's configured time.
        if ((NowDT >= TestDT) && (LastDT < TestDT))
        {
            result = true;
        } 
        LastDT = NowDT;
        return result;
    } 

    /// <summary>Waits for the configured polling interval.</summary>
    public async Task WaitAsync(CancellationToken cancellationToken = default)
    {
        await Task.Delay(TimeSpan.FromSeconds(PollingInterval_s), timeProvider, cancellationToken);
    } 

    /// <summary>Describes the trigger and polling settings.</summary>
    public override string ToString()
    {
        return "Trigger: " 
            + TriggerT.ToString() 
            + " Scheduler Resolution: " 
            + PollingInterval_s.ToString()
            + "s AlwaysTrigger: "
            + AlwaysTrigger.ToString();
    }
}
