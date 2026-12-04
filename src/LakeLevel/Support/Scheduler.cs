
class Scheduler(TimeOnly triggerTime, int pollingInterval_s)
{
    private readonly TimeOnly TriggerT = triggerTime;
    private DateTime LastDT = DateTime.Now;
    private readonly int PollingInterval_s = pollingInterval_s;

    public bool CheckTrigger()
    {
        DateTime NowDT = DateTime.Now;
        DateTime TestDT = DateTime.Now.Date
                            .AddHours(TriggerT.Hour)
                            .AddMinutes(TriggerT.Minute)
                            .AddSeconds(TriggerT.Second);
        bool result = false;
        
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
}