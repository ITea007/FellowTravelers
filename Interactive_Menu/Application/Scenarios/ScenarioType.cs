
namespace FellowTravelers.Application.Scenarios
{
    //для получения результата выполнения сценария
    enum ScenarioResult
    {
        Transition, // - Переход к следующему шагу. Сообщение обработано, но сценарий еще не завершен
        Completed   // - Сценарий завершен
    }


    //В нем будем хранить все поддерживаемые сценарии
    enum ScenarioType
    {
        None,
        CreateTrip,   
        StartTrip,    
        FinishTrip,    
        JoinTrip,
        LeaveTrip
    }
}
