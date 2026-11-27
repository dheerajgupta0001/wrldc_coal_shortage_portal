using CoalShortagePortal.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoalShortagePortal.Data.Configurations
{
    public class UnitPartialOutageDataConfiguration : IEntityTypeConfiguration<UnitPartialOutageData>
    {
        public void Configure(EntityTypeBuilder<UnitPartialOutageData> builder)
        {
            builder.Property(x => x.PeakGenerationMw).HasPrecision(12, 3);
            builder.Property(x => x.DcAtPeakGenerationMw).HasPrecision(12, 3);
            builder.Property(x => x.NormativeCapacityMw).HasPrecision(12, 3);
            builder.Property(x => x.PartialOutageMw).HasPrecision(12, 3);
            builder.Property(x => x.UnitStatus).HasMaxLength(20).IsRequired();
            builder.Property(x => x.Reason).HasMaxLength(100);
            builder.Property(x => x.Remarks).HasMaxLength(1000);

            builder.HasIndex(x => new
            {
                x.ReportingDate,
                x.GeneratingStationId,
                x.UnitNumber
            }).IsUnique();
        }
    }
}
