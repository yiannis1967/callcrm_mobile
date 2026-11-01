using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDEntities
{
    /// <MetaDataID>{71bb897e-0352-454b-bcba-f77f2452eff4}</MetaDataID>
    public interface IDynamic
    {
        Dictionary<string, object> PropertiesEx { get; }

        void SetPropertyValue(string propertyName, object value);
        object GetPropertyValue(string propertyName);
    }
}
