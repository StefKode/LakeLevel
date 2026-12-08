
namespace LakeLevel.Storage;

/// <summary>Placeholder for a PostgreSQL storage backend.</summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
class PostgresStore : IValueStoreBackEnd
{
    /// <summary>Placeholder for storing a timestamped value.</summary>
    public void SetValue(DateTimeOffset time, float value)
    {
        string sql = BuildSQL(time, value);
        try
        {
            //
        } catch
        {

        }
    }

    /// <summary>Placeholder for connecting to PostgreSQL.</summary>
    private bool Connect()
    {
        return true;
    }

    /// <summary>Placeholder for building a statement for a measurement.</summary>
    private string BuildSQL(DateTimeOffset time, float value)
    {
        return "todo";
    }
}