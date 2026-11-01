using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;



namespace AutovisionExtension
{

    /// <summary>
    /// Represents a customer with personal details and associated vehicles.
    /// </summary>
    /// <MetaDataID>{ec58b4d0-d176-457a-8344-e17d7396dcfe}</MetaDataID>
    public class Customer
    {
        /// <summary>
        /// Το όνομα του πελάτη (π.χ. ΙΩΑΝΝΗΣ).
        /// </summary>
        public string name { get; set; }

        /// <summary>
        /// Το επώνυμο του πελάτη (π.χ. ΒΛΑΧΑΚΗΣ).
        /// </summary>
        public string surname { get; set; }

        /// <summary>
        /// Ο αριθμός τηλεφώνου του πελάτη (π.χ. 6944202022).
        /// </summary>
        public string phone { get; set; }

        /// <summary>
        /// Το URL για το ραντεβού του πελάτη στο σύστημα AUTOVISION.
        /// </summary>
        public string url { get; set; }

        /// <summary>
        /// Λίστα με τα οχήματα που ανήκουν στον πελάτη.
        /// </summary>
        public List<Vehicle> vehicles { get; set; }
    }

    /// <summary>
    /// Περιγράφει ένα όχημα που ανήκει στον πελάτη.
    /// </summary>
    /// <MetaDataID>{98a66b8d-49f6-4dfa-8199-1cf7bf1d683a}</MetaDataID>
    public class Vehicle
    {
        internal int checkKind;

        /// <summary>
        /// Αριθμός κυκλοφορίας (π.χ. ΗΖΒ5201).
        /// </summary>
        public string plate { get; set; }

        /// <summary>
        /// Τύπος οχήματος (π.χ. Επιβατικό).
        /// </summary>
        public string oxhmatype { get; set; }

        /// <summary>
        /// Μάρκα οχήματος (π.χ. TOYOTA).
        /// </summary>
        public string brand { get; set; }

        /// <summary>
        /// Μοντέλο οχήματος (π.χ. TOYOTA YARIS).
        /// </summary>
        public string model { get; set; }

        /// <summary>
        /// Ημερομηνία λήξης ΚΤΕΟ (π.χ. 23/11/2025).
        /// </summary>
        public string kteo_expires_at { get; set; }

        /// <summary>
        /// Ημερομηνία λήξης ΚΕΚ (π.χ. 22/11/2025).
        /// </summary>
        public string kek_expires_at { get; set; }
    }
}
