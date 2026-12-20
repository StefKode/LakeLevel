
namespace LakeLevel.Application.Acquisition;

enum MeaurementReaderResult
{
    READING_OK,
    READING_ERROR
}

interface IMeasurementReader
{
    Task<(MeaurementReaderResult, float? level)> GetMeasurementAsync();
}