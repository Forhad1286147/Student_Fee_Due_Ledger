using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence.Configurations;

public sealed class BranchReceiptCounterConfiguration : IEntityTypeConfiguration<BranchReceiptCounter>
{
    public void Configure(EntityTypeBuilder<BranchReceiptCounter> builder)
    {
        builder.ToTable("branch_receipt_counters");

        builder.HasKey(x => x.BranchId);
        builder.Property(x => x.BranchId).HasColumnName("branch_id").ValueGeneratedNever();
        builder.Property(x => x.LastSequence).HasColumnName("last_sequence").IsRequired();
    }
}
