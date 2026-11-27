using System.Collections.Generic;

namespace CoalShortagePortal.WebApp.Models
{
    public class UnitDataPageVM
    {
        public string SearchTerm { get; set; }
        public int? UnitNumber { get; set; }
        public string SortBy { get; set; } = "station";
        public bool Descending { get; set; }
        public string Message { get; set; }
        public bool CanViewAll { get; set; }
        public IReadOnlyList<UnitAuxiliaryConsumptionListItemVM> Items { get; set; } = new List<UnitAuxiliaryConsumptionListItemVM>();
    }
}
