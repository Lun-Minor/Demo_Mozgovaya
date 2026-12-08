using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Demo_Mozgovaya
{
    public static class Core
    {

        public static Toys_selling_Entities NewContext()
        {
            return new Toys_selling_Entities();
        }
    }
}

