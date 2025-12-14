using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GearInventoryPacking.Core.Exceptions
{
    public class DuplicateLocationNameException : Exception
    {
        public DuplicateLocationNameException()
            : base("A location with this name already exists."){ }

        public DuplicateLocationNameException(string message)
            : base(message){ }

        public DuplicateLocationNameException(string message, Exception innerException)
            : base(message, innerException){ }
    }
}
