using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace AutovisionExtension
{
    /// <summary>
    /// Αναπαριστά τα δεδομένα ενός ραντεβού ΚΤΕΟ.
    /// </summary>
    /// <MetaDataID>{4376153d-b294-406a-8156-e694cbf8d50b}</MetaDataID>
    public class KteoAppointment
    {
        /// <summary>
        /// Αναγνωριστικό του ΚΤΕΟ (π.χ. "293").
        /// </summary>
        [JsonProperty("ikteoid")]
        public string Ikteoid { get; set; }

        /// <summary>
        /// Τύπος οχήματος (π.χ. "C" για επιβατικό).
        /// </summary>
        [JsonProperty("oxhmatype")]
        public string Oxhmatype { get; set; }

        /// <summary>
        /// Ημερομηνία που επιλέχθηκε για το ραντεβού (μορφή: "dd/MM/yyyy").
        /// </summary>
        [JsonProperty("dateselected")]
        public string Dateselected { get; set; }

        /// <summary>
        /// Ώρα του ραντεβού (μορφή: "+00 HH:mm:ss").
        /// </summary>
        [JsonProperty("timevalue")]
        public string Timevalue { get; set; }

        /// <summary>
        /// Αριθμός κυκλοφορίας του οχήματος (π.χ. "ΒΚΙ7189").
        /// </summary>
        [JsonProperty("plateno")]
        public string Plateno { get; set; }

        /// <summary>
        /// Μάρκα του οχήματος (π.χ. "FORD").
        /// </summary>
        [JsonProperty("brandname")]
        public string Brandname { get; set; }

        /// <summary>
        /// Μοντέλο του οχήματος (π.χ. "PUMA").
        /// </summary>
        [JsonProperty("modelname")]
        public string Modelname { get; set; }

        /// <summary>
        /// Αριθμός κινητού τηλεφώνου του πελάτη.
        /// </summary>
        [JsonProperty("cellphone")]
        public string Cellphone { get; set; }

        /// <summary>
        /// Όνομα του πελάτη.
        /// </summary>
        [JsonProperty("firstname")]
        public string Firstname { get; set; }

        /// <summary>
        /// Επώνυμο του πελάτη.
        /// </summary>
        [JsonProperty("lastname")]
        public string Lastname { get; set; }

        /// <summary>
        /// Σχόλια σχετικά με το ραντεβού (μέχρι 300 χαρακτήρες).
        /// </summary>
        [JsonProperty("comments")]
        public string Comments { get; set; }

        [JsonProperty("checkind")]
        public string Checkind { get; set; }


    }







    /// <summary>
    /// Αντιπροσωπεύει τα δεδομένα ενός ραντεβού τεχνικού ελέγχου οχήματος.
    /// </summary>
    /// <MetaDataID>{1800e9be-5689-4e9d-9ea2-cbbac81210d7}</MetaDataID>
    public class RantevouData
    {

        public int checkind { get; set; }

        /// <summary>
        /// Μοναδικός αριθμός ταυτοποίησης του ραντεβού.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int rantevouid { get; set; }

        /// <summary>
        /// Κωδικός του ΚΤΕΟ όπου έχει προγραμματιστεί το ραντεβού.
        /// </summary>
        public string ikteoid { get; set; }

        /// <summary>
        /// Τύπος οχήματος (π.χ. C για επιβατικό).
        /// </summary>
        public string oxhmatype { get; set; }

        /// <summary>
        /// Ημερομηνία που έχει επιλεγεί για το ραντεβού (μορφή: dd/MM/yyyy).
        /// </summary>
        public string dateselected { get; set; }

        /// <summary>
        /// Ώρα του ραντεβού (π.χ. "+00 9:00:00").
        /// </summary>
        public string timevalue { get; set; }

        /// <summary>
        /// Αριθμός κυκλοφορίας του οχήματος.
        /// </summary>
        public string plateno { get; set; }

        /// <summary>
        /// Μάρκα του οχήματος.
        /// </summary>
        public string brandname { get; set; }

        /// <summary>
        /// Μοντέλο του οχήματος.
        /// </summary>
        public string modelname { get; set; }



        [JsonIgnore]
        string _cellphone;

        /// <summary>
        /// Αριθμός κινητού τηλεφώνου του ιδιοκτήτη.
        /// </summary>
        public string cellphone
        {
            get => _cellphone;
            set
            {
                if (IsGreekMobileNumber(value))
                    _cellphone = value;
                else
                    landline = value;
            }
        }

        public static bool IsGreekMobileNumber(string phoneNumber)
        {

            if (string.IsNullOrEmpty(phoneNumber))
                return false;

            // Greek mobile number patterns
            var internationalPattern = @"^\+3069\d{8}$";
            var localPattern = @"^69\d{8}$";

            return Regex.IsMatch(phoneNumber, internationalPattern) || Regex.IsMatch(phoneNumber, localPattern);
        }

        internal DateTime GetDate()
        {
            DateTime.TryParse(dateselected, out DateTime result);
            return result;
        }

        public string landline { get; set; }

        /// <summary>
        /// Όνομα του ιδιοκτήτη.
        /// </summary>
        public string firstname { get; set; }

        /// <summary>
        /// Επώνυμο του ιδιοκτήτη.
        /// </summary>
        public string lastname { get; set; }

        /// <summary>
        /// Σχόλια σχετικά με το ραντεβού (μέχρι 300 χαρακτήρες).
        /// </summary>
        public string comments { get; set; }
    }

    /// <summary>
    /// Περιέχει βασικές πληροφορίες για ένα ραντεβού τεχνικού ελέγχου.
    /// </summary>
    /// <MetaDataID>{1e9330a5-940f-4b63-af33-65efc3a81c09}</MetaDataID>
    public class RantevouIdentity
    {
        /// <summary>
        /// Μοναδικός αριθμός ταυτοποίησης του ραντεβού.
        /// </summary>
        public int rantevouid { get; set; }

        /// <summary>
        /// Κωδικός του ΚΤΕΟ όπου έχει προγραμματιστεί το ραντεβού.
        /// </summary>
        public string ikteoid { get; set; }
    }


    /// <summary>
    /// Αντιπροσωπεύει την απόκριση από ενημέρωση ραντεβού.
    /// </summary>
    /// <MetaDataID>{3799d204-1be2-4830-b0da-15e54bae3b05}</MetaDataID>
    public class RantevouResponse
    {
        /// <summary>
        /// Κωδικός κατάστασης της απόκρισης (π.χ. "200" για επιτυχία).
        /// </summary>
        public string status { get; set; }

        /// <summary>
        /// Μήνυμα που περιγράφει το αποτέλεσμα της ενέργειας.
        /// </summary>
        public string message { get; set; }

        /// <summary>
        /// Ο μοναδικός αριθμός του ραντεβού που ενημερώθηκε.
        /// </summary>
        public string rantevouid { get; set; }
    }


}


