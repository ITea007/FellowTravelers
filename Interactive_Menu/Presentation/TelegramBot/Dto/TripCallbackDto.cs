
namespace FellowTravelers.Presentation.TelegramBot.Dto
{
    internal class TripCallbackDto : CallbackDto
    {
        public Guid TripId { get; set; }
        public int Page { get; set; }

        public static new TripCallbackDto FromString(string input)
        {
            if (string.IsNullOrEmpty(input))
                return new TripCallbackDto { Action = string.Empty };

            var parts = input.Split('|');
            var dto = new TripCallbackDto { Action = parts[0] };

            if (parts.Length > 1 && Guid.TryParse(parts[1], out Guid tripId))
                dto.TripId = tripId;

            if (parts.Length > 2 && int.TryParse(parts[2], out int page))
                dto.Page = page;

            return dto;
        }

        public override string ToString()
        {
            return $"{Action}|{TripId}|{Page}";
        }
    }
}