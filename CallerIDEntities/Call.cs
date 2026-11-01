
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDEntities
{
    public partial class Call
    {
        public int Id { get; set; }
        string _CallingNumber;
        public string CallingNumber
        {
            get => _CallingNumber;
            set
            {
                string tmp = value;
                string tmmp = "";

                try
                {
                    // example: sip:1234@sipserver.com → 1234
                    int start = tmp.IndexOf("sip:") + 4;
                    int end = tmp.IndexOf("@");

                    if (start >= 0 && end > start)
                        tmmp = tmp.Substring(start, end - start);
                    else
                        tmmp = tmp; // fallback
                }
                catch
                {
                    tmmp = tmp;
                }


                if (_CallingNumber != tmmp)
                    _CallingNumber = tmmp;
            }
        }
        public int? CallingPersonId { get; set; }

        public bool? Answered { get; set; }

        public virtual User User { get; set; }
        public int ResultId { get; set; }

        public string Result_description { get; set; }
        public double Confidence { get; set; }
        public string Tome { get; set; }
        public bool CallBack { get; set; }

        public int totalDurationSec { get; set; }


        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        string _Notes;


        public event PropertyChangedEventHandler PropertyChanged;



        public string Notes
        {
            get => _Notes;
            set
            {
                if (_Notes != value)
                {
                    _Notes = value;

                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Notes)));

                }

            }
        }

        public string CallUID { get; set; }
        public int? PjSipCallId { get; set; }

        public void RefreshCallingPerson()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallingPerson)));
        }


        public DateTime CallDate { get; set; }


        public string SpeechRecognitionText { get; set; }
        public string SpeechRecognitionSummary { get; set; }


        [ForeignKey("CallingPersonId")]
        public virtual CallingPerson CallingPerson { get; set; }
    }
}
