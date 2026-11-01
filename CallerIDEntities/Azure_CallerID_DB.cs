using CallerIDEntities.Migrations;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Data.Entity.Migrations.Model.UpdateDatabaseOperation;

namespace CallerIDEntities
{


    [DbConfigurationType(typeof(Azure_EF6CodeConfig))]
    public class Azure_CallerID_DB : DbContext, ICallerIDContext
    {
        public Azure_CallerID_DB() : base(Azure_EF6CodeConfig.SqlDatabaseName)
        {
            //Database.Log = s => System.Diagnostics.Debug.WriteLine(s);

            Database.SetInitializer(new MigrateDatabaseToLatestVersion<Azure_CallerID_DB, Migrations.Azure.Configuration>());
        }

        public ICallerIDContext NewDBContext()
        {
            return new Azure_CallerID_DB();
        }


        //public CallerID_DB(string connectionString) : base(connectionString)
        //{
        //    if (connectionString.IndexOf("database.windows.net", StringComparison.OrdinalIgnoreCase) >= 0)
        //        Database.SetInitializer<CallerID_DB>(null); // prevents EF trying to create DB on master
        //    else
        //        Database.SetInitializer(new MigrateDatabaseToLatestVersion<CallerID_DB, Configuration>());
        //}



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
            modelBuilder.HasDefaultSchema(Azure_EF6CodeConfig.SqlSchemaName);
            base.OnModelCreating(modelBuilder);
        }

    }



    /// <MetaDataID>{812591cd-a280-4e0a-9cd4-328136172984}</MetaDataID>
    public class Azure_EF6CodeConfig : DbConfiguration
    {





        public static string SQLServer = @"arion2017.database.windows.net"; //192.168.2.6
        public static string SQLServerUserName = "infokteone"; // sa
        public static string SQLServerPassword = "1Arionsapwd"; // arion2222222sapwd
        public static string SqlDatabaseName = "orderserver"; // CallerID
        public static string SqlSchemaName = "db_infokteone"; // dbo


        //public static string SQLServer = "192.168.2.6\\Commerce";
        //public static string SQLServerUserName = "sa";
        //public static string SQLServerPassword = "arionsapwd";
        //public static string SqlDatabaseName = "CallerID";
        //public static string SqlSchemaName = null;



        public Azure_EF6CodeConfig()
        {

            //string connectionString = "Data Source=arion2017.database.windows.net;Initial Catalog=orderserver;Integrated Security=False;User ID=infokteone;Password=1Arionsapwd;Connect Timeout=350;Encrypt=True;TrustServerCertificate=False;ApplicationIntent=ReadWrite;MultiSubnetFailover=False";

            //            connectionString = "Server=tcp:arion2017.database.windows.net,1433;Initial Catalog=callerid;Persist Security Info=False;User ID=infokteone;Password=1Arionsapwd;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=350;";



            string connectionString = $"Data Source=tcp:{SQLServer},1433;User ID={SQLServerUserName};Password={SQLServerPassword};Persist Security Info=False;Initial Catalog={SqlDatabaseName};Connect Timeout=350;Encrypt=True; TrustServerCertificate=False; ApplicationIntent=ReadWrite; MultiSubnetFailover=False ";
            this.SetDefaultConnectionFactory(new System.Data.Entity.Infrastructure.SqlConnectionFactory(connectionString));




            //            this.SetDefaultConnectionFactory(new System.Data.Entity.Infrastructure.SqlConnectionFactory($"Data Source={SQLServer};User ID={SQLServerUserName};Password={SQLServerPassword};Initial Catalog={SqlDatabaseName};Connect Timeout=30;Encrypt=False;"));

            //             this.SetDefaultConnectionFactory(new System.Data.Entity.Infrastructure.SqlConnectionFactory());

        }


    }
}
