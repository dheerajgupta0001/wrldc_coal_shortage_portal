using System;
using System.ComponentModel.DataAnnotations.Schema;
using CoalShortagePortal.Core.Interfaces;

namespace CoalShortagePortal.Core.Entities
{
    public class UnitPartialOutageData : AuditableEntity, IAggregateRoot
    {
        [Column(TypeName = "date")]
        public DateTime ReportingDate { get; set; }

        public int GeneratingStationId { get; set; }
        public int UnitNumber { get; set; }
        public string UnitStatus { get; set; }
        public decimal PeakGenerationMw { get; set; }
        public TimeSpan? PeakGenerationTime { get; set; }
        public decimal DcAtPeakGenerationMw { get; set; }
        public decimal NormativeCapacityMw { get; set; }
        public decimal PartialOutageMw { get; set; }
        public string Reason { get; set; }
        public string Remarks { get; set; }
    }
}
