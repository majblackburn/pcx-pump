using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DHS.BOOST.SetName
{
    internal class ConfigFormat
    {
        public string TargetFieldName { get; set; }

        public string Format { get; set; }

        public bool OverrideIfSet { get; set; }

        public bool RequireAll { get; set; }
    }
}