
namespace LakeLevel.Application.Aquisition;

enum MeaurementReaderResult
{
    READING_OK,
    READING_ERROR
}

interface IMeasurementReader
{
    Task<(MeaurementReaderResult, float? level)> GetMeasurementAsync();
}