
using CallerIDEntities.Migrations;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDEntities
{
    /// <MetaDataID>{d16def93-be42-48d4-a0eb-99e2023a7466}</MetaDataID>
    [DbConfigurationType(typeof(EF6CodeConfig))]
    public class CallerID_DB : DbContext, ICallerIDContext
    {
       public CallerID_DB() : base("CallerID")
        {
            Database.SetInitializer(new MigrateDatabaseToLatestVersion<CallerID_DB, Configuration>());
        }



        public virtual DbSet<CallingPerson> CallingPersonSet { get; set; }
        public virtual DbSet<Call> CallSet { get; set; }
        public virtual DbSet<PhoneNumber> PhoneNumberSet { get; set; }
        public virtual DbSet<Tag> TagSet { get; set; }

        public virtual DbSet<CallerTask> CallerTask { get; set; }


        public virtual DbSet<User> Users { get; set; }
        public void DeleteCallingPerson(CallingPerson person)
        {


            foreach (var call in person.Calls.ToList())
            {
                //  call.Notes=string.Empty;

                //person.Calls.Remove(call);

                CallSet.Remove(call);

            }

            foreach (var number in person.PhoneNumbers.ToList())
            {
                PhoneNumberSet.Remove(number);
            }
            CallingPersonSet.Remove(person);
            SaveChanges();
            CallingPersonDeleted?.Invoke(this, person);

        }
        public event EventHandler<CallingPerson> CallingPersonDeleted;

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {

            base.OnModelCreating(modelBuilder);


        }

        public ICallerIDContext NewDBContext()
        {
            return new CallerID_DB();
        }

       
    }

    /// <MetaDataID>{812591cd-a280-4e0a-9cd4-328136172984}</MetaDataID>
    public class EF6CodeConfig : DbConfiguration
    {
        public static string SQLServer = "192.168.2.6\\Commerce";
        public static string SQLServerUserName = "sa";
        public static string SQLServerPassword = "arionsapwd";
        public static string SqlDatabaseName = "CallerID";

        public EF6CodeConfig()
        {
            this.SetDefaultConnectionFactory(new System.Data.Entity.Infrastructure.SqlConnectionFactory($"Data Source={SQLServer};User ID={SQLServerUserName};Password={SQLServerPassword};Connect Timeout=30;Encrypt=False;"));
            Instance = this;
        }


        public static EF6CodeConfig Instance;

        public void SetDefaultConnectionFactoryAgain()
        {
            this.SetDefaultConnectionFactory(new System.Data.Entity.Infrastructure.SqlConnectionFactory($"Data Source={SQLServer};User ID={SQLServerUserName};Password={SQLServerPassword};Connect Timeout=30;Encrypt=False;"));
        }




    }
}


// nuget package manager console Enable-Migration   -- for the first time
// Add-Migration  -- Every other time
