namespace FellowTravelers.Infrastructure.DataAccess.DataContext
{
    public class DataContextFactory : IDataContextFactory<TripDataContext>
    {
        private readonly string _connectionString;

        public DataContextFactory(string connectionString)
        {
            _connectionString = connectionString;
        }

        public TripDataContext CreateDataContext()
        {
            return new TripDataContext(_connectionString);
        }
    }
}
