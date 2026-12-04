using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UP02._01_Stepanets
{
    internal class Core
    {
        public static DB_Stepanets_MaterialsEntities Context = new DB_Stepanets_MaterialsEntities();
        public static Users CurrentUser { get; set; }
    }
}
