using CallerIDExtensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutovisionExtension
{
    /// <MetaDataID>{b9ab1b50-cc93-44ac-a05a-b1668292a887}</MetaDataID>
    public static class AutovisionModelExtension
    {

        public static Customer GetCustomer(this CallerData callerData)
        {
            return callerData?.Tag as Customer;
        }

    }
}
