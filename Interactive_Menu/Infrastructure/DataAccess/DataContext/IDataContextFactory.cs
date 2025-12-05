using LinqToDB.Data;

namespace FellowTravelers.Infrastructure.DataAccess.DataContext
{
    public interface IDataContextFactory<TDataContext> where TDataContext : DataConnection
    {
        TDataContext CreateDataContext();
    }
}
