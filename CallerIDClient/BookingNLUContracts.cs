
using System;
using System.Collections.Generic;

namespace RealtimeBooking
{
    public sealed class RequestedTime
    {
        public string iso_start { get; set; }
        //public string iso_end { get; set; }
        //public string granularity { get; set; } // exact | day | part_of_day | unknown
        //public List<string> constraints { get; set; }
    }

    public sealed class Entities
    {
        public string vehicle_plate { get; set; }
        public string vehicle_type { get; set; }
        public string vehicle_make { get; set; }
        public string customer_name { get; set; }
        public string inspection_type { get; set; }
        public string vehicle_model { get; set; }
        public string booking_date { get; set; }
        public string booking_time { get; set; }
        public string result_intent { get; set; }
    }

    public sealed class BookingNLUResult
    {
        public string intent_stage { get; set; } = "none"; // none|emerging|active|confirmation|decline|reschedule_request
        public double confidence { get; set; }
        public RequestedTime requested_time { get; set; } = new RequestedTime();
        public Entities entities { get; set; } = new Entities();
        public string recommended_ui_action { get; set; } = "none"; // none|show_first_available_slot|show_alternatives|ask_clarifying_question
        public string rationale { get; set; } = "";
        public string language { get; set; } = "en";
        public string speaker { get; set; }  // customer|agent
        public string daypart { get; set; }
        public string polarity { get; set; }
        
        public bool booking_intent { get; set; }
        public bool booking_confirmed { get; set; }
        public bool decline_proposal { get; set; }
        public bool reschedule_request { get; set; }
        public bool earlier_request { get; set; }
        public bool later_request { get; set; }
        public string topic_relevance { get; set; }
    }
}
