using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDClient
{
    public sealed class DateIntent
    {
        public string Weekday { get; set; }

        public string Date { get; set; }

        public string Time { get; set; }

        public string Daypart { get; set; }

        public string RelativeDate { get; set; }

        public bool HasAnySignal =>
            !string.IsNullOrWhiteSpace(Weekday) ||
            !string.IsNullOrWhiteSpace(Date) ||
            !string.IsNullOrWhiteSpace(Time) ||
            !string.IsNullOrWhiteSpace(Daypart) ||
            !string.IsNullOrWhiteSpace(RelativeDate);
    }
    public sealed class ConversationIntent
    {
        public string Domain { get; set; }
        public string Intent { get; set; }
        public string Polarity { get; set; }
        public int Confidence { get; set; }
        public string Weekday { get; set; }
        public string RelativePeriod { get; set; }
        public string Duration { get; set; }

        public string Date { get; set; }
        public string Time { get; set; }
    }
}
