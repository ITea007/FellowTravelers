using FellowTravelers.Core.DataAccess.Models;
using LinqToDB;
using LinqToDB.Data;

namespace FellowTravelers.Infrastructure.DataAccess.DataContext
{
    public class TripDataContext : DataConnection
    {
        public TripDataContext(string connectionString) : base(ProviderName.PostgreSQL, connectionString)
        {
        }

        public ITable<TripUserModel> TripUsers => this.GetTable<TripUserModel>();
        public ITable<TripItemModel> TripItems => this.GetTable<TripItemModel>();
        public ITable<TripItemTravelerModel> TripItemTravelers => this.GetTable<TripItemTravelerModel>();
        public ITable<NotificationModel> Notifications => this.GetTable<NotificationModel>();
    }
}