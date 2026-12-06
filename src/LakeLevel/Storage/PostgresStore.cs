
namespace LakeLevel.Storage;

class PostgresStore : IValueStoreBackEnd
{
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

    private bool Connect()
    {
        return true;
    }

    private string BuildSQL(DateTimeOffset time, float value)
    {
        return "todo";
    }
}