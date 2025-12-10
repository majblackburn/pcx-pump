using Microsoft.Xrm.Sdk;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dhs.BOOST
{
    public static class EntityExtensions
    {
        public static void Disable(this Entity e)
        {
            e["statecode"] = new OptionSetValue(1);
            e["statuscode"] = new OptionSetValue(2);
        }
        public static void Enable(this Entity e)
        {
            e["statecode"] = new OptionSetValue(0);
            e["statuscode"] = new OptionSetValue(1);
        }

        public static Entity ForUpdate(this Entity e)
        {
            return new Entity(e.LogicalName, e.Id);
        }
    }
}
