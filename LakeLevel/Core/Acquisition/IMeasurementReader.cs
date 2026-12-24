
namespace LakeLevel.Core.Acquisition;

public interface IMeasurementReader
{
    Task<float?> GetMeasurementAsync(CancellationToken cancellationToken);
}