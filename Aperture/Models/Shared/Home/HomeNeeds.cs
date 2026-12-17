using System.Collections.Generic;

namespace Aperture_CRM.Models.Rows
{
    /// <summary>Home's "Needs you today" card: the rows shown, how many there are in all, and the sort and "more" lines.</summary>
    public sealed class HomeNeeds
    {
        public List<HomeNeedRow> Rows { get; set; }
        public int Total { get; set; }
        public string Sort { get; set; }
        public string More { get; set; }
    }
}
