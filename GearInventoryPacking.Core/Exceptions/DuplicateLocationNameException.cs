using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GearInventoryPacking.Core.Exceptions
{
    public class DuplicateLocationNameException(string message) : Exception(message)
    {
    }
}
