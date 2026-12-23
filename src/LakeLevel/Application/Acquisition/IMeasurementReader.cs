
namespace LakeLevel.Application.Acquisition;

interface IMeasurementReader
{
    Task<float?> GetMeasurementAsync(CancellationToken cancellationToken);
}