
namespace FellowTravelers.Presentation.TelegramBot.Dto
{
    internal class TripListCallbackDto : CallbackDto
    {
        public Guid? TripListId { get; set; }

        public static new TripListCallbackDto FromString(string input)
        {
            if (string.IsNullOrEmpty(input))
                return new TripListCallbackDto { Action = string.Empty };

            var parts = input.Split('|');
            var dto = new TripListCallbackDto { Action = parts[0] };

            if (parts.Length > 1 && Guid.TryParse(parts[1], out Guid listId))
            {
                dto.TripListId = listId;
            }

            return dto;
        }

        public override string ToString()
        {
            return TripListId.HasValue ? $"{base.ToString()}|{TripListId}" : base.ToString();
        }
    }
}
