using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDEntities
{
    public partial class PhoneNumber
    {
        public int Id { get; set; }
        public string Number { get; set; }
        public int CallingPersonId { get; set; }
        public virtual CallingPerson CallingPerson { get; set; }
    }
}
