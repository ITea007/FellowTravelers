
namespace FellowTravelers.Core.Exceptions
{

    internal class ScenarioNotFoundException : Exception
    {
        public ScenarioNotFoundException(string scenario) : base($"Сценарий {scenario} не найден")
        {
        }
    }
    internal class UserNotFoundException : Exception
    {
        public UserNotFoundException(long id) : base($"Пользователь с id:{id} не найден")
        {
        }
    }

    internal class DuplicateTripException : Exception
    {
        public DuplicateTripException(string trip) : base($"Поездка ‘{trip}’ уже существует")
        {
        }
    }

}
