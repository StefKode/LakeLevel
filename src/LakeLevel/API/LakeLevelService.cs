
namespace LakeLevel.API;

public sealed record LakeLevelMeasurement (
    float Level,
    DateTimeOffset Time
);

class LakeLevelService
{
    private LakeLevelMeasurement? measurement;
    public LakeLevelMeasurement? Measurement
    {
        get => Volatile.Read(ref measurement);
        private set => Volatile.Write(ref measurement, value);
    }

    public void Update(float Level, DateTimeOffset Time)
    {
        Measurement = new LakeLevelMeasurement(Level:Level, Time:Time);
    }
}

class LakeLevelAPI
{
    public LakeLevelAPI(WebApplication app, LakeLevelService service)
    {
        app.MapGet(Uri("lakelevel"), () => {return service.Measurement;});
    }

    private static string Uri(string uri)
    {
        return "/api/" + uri;
    }
}