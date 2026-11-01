using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDEntities
{
    /// <MetaDataID>{36ce779b-50b7-4461-bf91-b2b05c5c0052}</MetaDataID>
    public class CallingPerson
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA2214:DoNotCallOverridableMethodsInConstructors")]
        public CallingPerson()
        {
            this.Calls = new HashSet<Call>();
            this.PhoneNumbers = new HashSet<PhoneNumber>();
        }

        [ImportData(ignore: true)]
        public int Id { get; set; }

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        string _Name;



        public event PropertyChangedEventHandler PropertyChanged;


        public string Name
        {
            get => _Name;
            set
            {
                if (_Name != value)
                {
                    _Name = value;

                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));

                }

            }
        }

        public string Address { get; set; }


        public string Email { get; set; }
        public string Company { get; set; }


        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA2227:CollectionPropertiesShouldBeReadOnly")]
        public virtual ICollection<Call> Calls { get; set; }
        public virtual ICollection<PhoneNumber> PhoneNumbers { get; set; }


        public string Phone { get; set; }
        public string MobilePhone { get; set; }
        public string ExtraPhone { get; set; }
        public object Events { get; set; }
        
    }
}
