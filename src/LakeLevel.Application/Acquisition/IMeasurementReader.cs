
namespace LakeLevel.Application.Acquisition;

public interface IMeasurementReader
{
    Task<float?> GetMeasurementAsync(CancellationToken cancellationToken);
}