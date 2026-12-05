using Microsoft.Extensions.Options;

using LakeLevel.Support;

class Scheduler(IOptions<SchedulerSettings> settings,
                TimeProvider timeProvider)
{
    private readonly TimeOnly TriggerT = TimeOnly.ParseExact(settings.Value.ReadingAt, "HH:mm:ss");
    private readonly int PollingInterval_s = settings.Value.SchedulerResolution_s;
    private readonly bool AlwaysTrigger = settings.Value.AlwaysTrigger;
    private readonly TimeProvider time = timeProvider;
    private DateTime LastDT = timeProvider.DateTimeNow;

    public bool CheckTrigger()
    {
        DateTime NowDT = time.DateTimeNow;
        DateTime TestDT = time.DateTimeNow.Date
                            .AddHours(TriggerT.Hour)
                            .AddMinutes(TriggerT.Minute)
                            .AddSeconds(TriggerT.Second);
        bool result = false;

        if (AlwaysTrigger)
        {
            return true;
        }
        
        if ((NowDT > TestDT) && (LastDT < TestDT))
        {
            result = true;
        } 
        LastDT = NowDT;
        return result;
    } 

    public async Task WaitAsync()
    {
        await Task.Delay(TimeSpan.FromSeconds(PollingInterval_s));
    } 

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

class TimeProvider
{
    public DateTime DateTimeNow => DateTime.Now;
}