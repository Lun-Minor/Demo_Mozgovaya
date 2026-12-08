using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Demo_Mozgovaya
{
    public static class Core
    {

        public static Bicycle_sellingEntities NewContext()
        {
            return new Bicycle_sellingEntities();
        }
    }
}

