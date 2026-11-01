using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDEntities
{
    public class ImportDataAttribute : System.Attribute
    {
        public readonly bool Ignore = false;

        public ImportDataAttribute(bool ignore)
        {
            Ignore = ignore;
        }
        public readonly string ImageResourceName;
        public readonly string Label;
        public ImportDataAttribute(string label, string imageResourceName = null)
        {
            Label = label;
            ImageResourceName = imageResourceName;
        }


    }
}
