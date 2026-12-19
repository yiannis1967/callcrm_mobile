using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace SoftwareLockNet
{
    /// <MetaDataID>{5df0300c-0061-41c3-b066-de503342bc4a}</MetaDataID>
    [System.Runtime.InteropServices.Guid("CA5CDE6C-2BC1-48AA-879B-01F84886401C")]
    [ComVisible(true)]
    public interface IAppLocks
    {

        bool IsLocked(string nativeLockID);

    }
    /// <MetaDataID>{3f1f7dee-2951-484f-93ca-b91e1d4edc7b}</MetaDataID>
    [System.Runtime.InteropServices.Guid("3210B9D7-C890-445D-9857-0E7C551912F4"), ClassInterface(ClassInterfaceType.None), ComSourceInterfaces(typeof(IAppLocks))]
    [ComVisible(true)]
    public class AppLocks : IAppLocks
    {
        public bool IsLocked(string nativeLockID)
        {
            if (Locker.CurrentAppLocker == null)
                return true;
            bool isLocked =  Locker.CurrentAppLocker.IsLocked();
            if (isLocked)
                return true;


            var nativLocks = (from nativeLock in Locker.CurrentAppLocker.NativeLocks
                              where nativeLock.LockID == nativeLockID
                              select nativeLock).ToArray();

            foreach (var nativeLock in Locker.CurrentAppLocker.NativeLocks)
            {
                if (nativeLock.LockID.ToLower() == nativeLockID.ToLower())
                    return false;
            }
            return true;
        }
    }
}
