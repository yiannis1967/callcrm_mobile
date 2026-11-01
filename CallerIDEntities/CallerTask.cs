using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDEntities
{
    /// <MetaDataID>{40f5ca17-4036-4cb6-a4ac-d58b5b2ea3c4}</MetaDataID>
    public class CallerTask : IDynamic
    {


        public CallerTask()
        {

        }

        public CallerTask(CallerTask callerTask)
        {
            if (callerTask == null)
                return; // throw new ArgumentNullException(nameof(callerTask));

            // Identifiers / status
            Id = callerTask.Id;
            TaskUID = callerTask.TaskUID;
            CallUID = callerTask.CallUID;
            IsCompleted = callerTask.IsCompleted;

            // Basic info
            Description = callerTask.Description;
            Identity = callerTask.Identity;
            Type = callerTask.Type;
            tag = callerTask.tag;

            // Contact info
            Phone = callerTask.Phone;
            MobilePhone = callerTask.MobilePhone;
            ExtraPhone = callerTask.ExtraPhone;
            ContactName = callerTask.ContactName;

            // Dates
            ImportDate = callerTask.ImportDate;
            TaskDate = callerTask.TaskDate;
            DueDate = callerTask.DueDate;

            // User (shallow copy of reference)
            User = callerTask.User;

            // PropertiesEx handling: prefer existing dictionary, fallback to JSON
            if (callerTask.PropertiesEx != null)
            {
                PropertiesEx = new Dictionary<string, object>(callerTask.PropertiesEx);
                try
                {
                    PropertiesExJson = JsonConvert.SerializeObject(PropertiesEx, Formatting.Indented);
                }
                catch
                {
                    // If serialization fails, fall back to copying provided JSON if any
                    PropertiesExJson = callerTask.PropertiesExJson;
                }
            }
            else if (!string.IsNullOrEmpty(callerTask.PropertiesExJson))
            {
                PropertiesExJson = callerTask.PropertiesExJson;
                try
                {
                    PropertiesEx = JsonConvert.DeserializeObject<Dictionary<string, object>>(callerTask.PropertiesExJson)
                                   ?? new Dictionary<string, object>();
                }
                catch
                {
                    // If deserialization fails, create an empty dictionary
                    PropertiesEx = new Dictionary<string, object>();
                }
            }
            else
            {
                PropertiesEx = new Dictionary<string, object>();
                PropertiesExJson = callerTask.PropertiesExJson;
            }
        }
        public object tag;

        [ImportData(ignore: true)]
        public int Id { get; set; }

        //[ImportData("CallerIDEntities.Properties.Resources.DescriptionPropertyLabel",  "CallerIDEntities.Resources.description.png")]
        public string Description { get; set; }

        [ImportData(ignore: true)]
        public bool IsCompleted { get; set; }

        [ImportData(ignore: true)]
        [NotMapped]
        public Dictionary<string, object> PropertiesEx { get; set; } = new Dictionary<string, object>();

        public void SetPropertyValue(string propertyName, object value)
        {
            if (PropertiesEx == null)
                PropertiesEx = new Dictionary<string, object>();

            PropertiesEx[propertyName] = value;
            PropertiesExJson= JsonConvert.SerializeObject(PropertiesEx, Formatting.Indented);
        }

        [ImportData(ignore: true)]
        public string PropertiesExJson { get; set; }
        
        [ImportData(ignore: true)]
        public string TaskUID { get; set; }

        [ImportData(ignore: true)]
        public string CallUID { get; set; }

        //[ImportData("CallerIDEntities.Properties.Resources.IdentityLabel", "CallerIDEntities.Resources.id_resized.png")]
        public string Identity { get; set; }

        //public string Type{ get; set; }



        public string Type { get; set; }

        public object GetPropertyValue(string propertyName)
        {
            if (PropertiesEx == null && !string.IsNullOrEmpty(PropertiesExJson))
                PropertiesEx = JsonConvert.DeserializeObject<Dictionary<string, object>>(PropertiesExJson);

            object value;
            if (PropertiesEx.TryGetValue(propertyName, out value))
            {
                return value;
            }
            return null;
        }

        public override string ToString()
        {
            return $"{(IsCompleted ? "Completed" : "Pending")}";
        }

        [ImportData(ignore: true)]
        public int? User_Id { get; set; }
        
        
        [ImportData(ignore: true)]
        [ForeignKey("User_Id")]
        //[ImportData(ignore: true)]
        //[ImportData("CallerIDEntities.Properties.Resources.UserLabel", "CallerIDEntities.Resources.user.png")]
        public virtual User User { get; set; }

        [ImportData(ignore: true)]
        public DateTime ImportDate { get; set; }= DateTime.Now;

        //[ImportData("CallerIDEntities.Properties.Resources.TaskDateLabel", "CallerIDEntities.Resources.calendar.png")]
        public DateTime TaskDate { get; set; } = DateTime.Now;

        [ImportData(ignore: true)]
        public DateTime? DueDate { get; set; }= DateTime.Now;

        //ImportDate

        [ImportData(ignore: true)]
        public string TaskDateText { get => TaskDate.ToString("dd/MM/yyyy"); }

        //[ImportData("CallerIDEntities.Properties.Resources.PhoneLabel", "CallerIDEntities.Resources.phone.png")]
        public string Phone { get; set; }

        //[ImportData("CallerIDEntities.Properties.Resources.MobilePhoneLabel", "CallerIDEntities.Resources.mobile.png")]
        public string MobilePhone { get; set; }
        
        //[ImportData("CallerIDEntities.Properties.Resources.ExtraPhoneLabel", "CallerIDEntities.Resources.phone-4.png")]
        public string ExtraPhone { get; set; }


        //[ImportData("CallerIDEntities.Properties.Resources.ContactNameLabel", "CallerIDEntities.Resources.contact.png")] 
        public string ContactName { get; set; }
    }
}
