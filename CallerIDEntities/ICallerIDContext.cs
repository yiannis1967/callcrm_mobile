using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDEntities
{
    public interface ICallerIDContext : IDisposable
    {
        DbSet<CallingPerson> CallingPersonSet { get; set; }
        DbSet<Call> CallSet { get; set; }
        DbSet<PhoneNumber> PhoneNumberSet { get; set; }
        DbSet<Tag> TagSet { get; set; }
        DbSet<CallerTask> CallerTask { get; set; }
        DbSet<User> Users { get; set; }

        void DeleteCallingPerson(CallingPerson person);

        event EventHandler<CallingPerson> CallingPersonDeleted;

        int SaveChanges();
        Task<int> SaveChangesAsync();
        ICallerIDContext NewDBContext();

    }
}
