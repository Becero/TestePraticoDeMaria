using System.Collections.Generic;

namespace DeMaria.OsManager.Entities
{
    public class PagedResult<T>
    {
        public PagedResult()
        {
            Items = new List<T>();
        }

        public int TotalRecords { get; set; }
        public List<T> Items { get; set; }
    }
}
