using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FellowTravelers.Presentation.TelegramBot.Dto
{
    internal class CallbackDto
    {
        public string Action { get; set; } = string.Empty;

        public static CallbackDto FromString(string input)
        {
            if (string.IsNullOrEmpty(input))
                return new CallbackDto { Action = string.Empty };

            var parts = input.Split('|', 2);
            return new CallbackDto { Action = parts[0] };
        }

        public override string ToString()
        {
            return Action;
        }
    }
}
