using CallerIDEntities;
using Microsoft.EntityFrameworkCore;

namespace CallCRM_Data
{
    public class CallCRMDbContext : DbContext
    {
        private readonly string _schema;

        public CallCRMDbContext(DbContextOptions<CallCRMDbContext> options, string schema = "dbo") : base(options)
        {
            _schema = schema;
        }

        public DbSet<CallingPerson> CallingPersons { get; set; }
        public DbSet<CallerTask> CallerTasks { get; set; }
        public DbSet<Call> Calls { get; set; }
        public DbSet<PhoneNumber> PhoneNumbers { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.HasDefaultSchema(_schema);

            modelBuilder.Entity<CallingPerson>()
                .Ignore(p => p.Events);
        }

    }
}