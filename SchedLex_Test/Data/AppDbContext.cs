using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Models;

namespace SchedLex_Test.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Participant> Participants => Set<Participant>();
    public DbSet<CourtCase> CourtCases => Set<CourtCase>();
    public DbSet<CaseDefender> CaseDefenders => Set<CaseDefender>();
    public DbSet<Courtroom> Courtrooms => Set<Courtroom>();
    public DbSet<CourtroomAvailability> CourtroomAvailabilities => Set<CourtroomAvailability>();
    public DbSet<AvailabilityBlock> AvailabilityBlocks => Set<AvailabilityBlock>();
    public DbSet<Hearing> Hearings => Set<Hearing>();
    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CourtCase>()
            .HasIndex(c => c.CaseNumber)
            .IsUnique();

        modelBuilder.Entity<AppUser>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<AppUser>()
            .HasOne(u => u.Participant)
            .WithMany()
            .HasForeignKey(u => u.ParticipantId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<CourtCase>()
            .HasOne(c => c.Judge)
            .WithMany()
            .HasForeignKey(c => c.JudgeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CourtCase>()
            .HasOne(c => c.Prosecutor)
            .WithMany()
            .HasForeignKey(c => c.ProsecutorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Hearing>()
            .HasOne(h => h.Case)
            .WithMany(c => c.Hearings)
            .HasForeignKey(h => h.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Hearing>()
            .HasOne(h => h.Courtroom)
            .WithMany(r => r.Hearings)
            .HasForeignKey(h => h.CourtroomId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<AvailabilityBlock>()
            .HasOne(a => a.User)
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AvailabilityBlock>()
            .HasOne(a => a.Participant)
            .WithMany(p => p.AvailabilityBlocks)
            .HasForeignKey(a => a.ParticipantId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CourtroomAvailability>()
            .HasOne(a => a.Courtroom)
            .WithMany(c => c.AvailabilityBlocks)
            .HasForeignKey(a => a.CourtroomId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CaseDefender>()
            .HasIndex(x => new { x.CaseId, x.DefenderId })
            .IsUnique();

        modelBuilder.Entity<CaseDefender>()
            .HasOne(x => x.Case)
            .WithMany(x => x.CaseDefenders)
            .HasForeignKey(x => x.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CaseDefender>()
            .HasOne(x => x.Defender)
            .WithMany()
            .HasForeignKey(x => x.DefenderId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Hearing>()
            .HasOne(h => h.ScheduledByUser)
            .WithMany()
            .HasForeignKey(h => h.ScheduledByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Hearing>()
            .HasOne(h => h.ReviewedByUser)
            .WithMany()
            .HasForeignKey(h => h.ReviewedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
