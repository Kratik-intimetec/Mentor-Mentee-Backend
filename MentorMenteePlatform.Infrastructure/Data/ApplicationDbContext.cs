using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Infrastructure.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<MenteeSkill> MenteeSkills => Set<MenteeSkill>();
    public DbSet<MentorSkill> MentorSkills => Set<MentorSkill>();
    public DbSet<MentorCertificate> MentorCertificates => Set<MentorCertificate>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<QuizQuestion> QuizQuestions => Set<QuizQuestion>();
    public DbSet<Mentorship> Mentorships => Set<Mentorship>();
    public DbSet<MentorshipSession> MentorshipSessions => Set<MentorshipSession>();
    public DbSet<MenteeRequest> MenteeRequests => Set<MenteeRequest>();
    public DbSet<SessionFeedback> SessionFeedbacks => Set<SessionFeedback>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<SessionParticipant> SessionParticipants => Set<SessionParticipant>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();

    public override int SaveChanges() => SaveChanges(acceptAllChangesOnSuccess: true);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        NormalizeTrackedUserEmails();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken);

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        NormalizeTrackedUserEmails();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void NormalizeTrackedUserEmails()
    {
        foreach (var entry in ChangeTracker.Entries<User>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.Email = EmailNormalizer.Normalize(entry.Entity.Email);
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Email).HasMaxLength(256).IsRequired();
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(u => u.LastName).HasMaxLength(100).IsRequired();
            entity.Property(u => u.ContactNumber).HasMaxLength(AppStrings.ContactNumberLength);
            entity.Property(u => u.Skills).HasMaxLength(500).IsRequired();
            entity.Property(u => u.YearsOfExperience);
            // Always persist Status on insert. HasDefaultValue + enum 0 (PendingQuiz)
            // made EF omit the column, so SQL applied Active and broke mentor quiz.
            entity.Property(u => u.Status)
                .HasConversion<string>()
                .HasMaxLength(32)
                .HasDefaultValue(UserStatus.Active)
                .ValueGeneratedNever()
                .IsRequired();
            entity.Property(u => u.CreatedAtUtc).IsRequired();
            entity.HasIndex(u => new { u.Status, u.CreatedAtUtc });
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Name).HasMaxLength(50).IsRequired();
            entity.HasIndex(r => r.Name).IsUnique();
        });

        modelBuilder.Entity<MenteeSkill>(entity =>
        {
            entity.ToTable("MenteeSkills");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(s => s.Name).IsUnique();
        });

        modelBuilder.Entity<MentorSkill>(entity =>
        {
            entity.ToTable("MentorSkills");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(s => s.Name).IsUnique();
        });

        modelBuilder.Entity<MentorCertificate>(entity =>
        {
            entity.ToTable("MentorCertificates");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.SkillName).HasMaxLength(100).IsRequired();
            entity.Property(c => c.FileName).HasMaxLength(255).IsRequired();
            entity.Property(c => c.FilePath).HasMaxLength(500).IsRequired();
            entity.Property(c => c.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(c => c.UploadedAt).IsRequired();
            entity.HasOne(c => c.User)
                .WithMany(u => u.MentorCertificates)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRoles");
            entity.HasKey(ur => new { ur.UserId, ur.RoleId });
            entity.HasOne(ur => ur.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QuizAttempt>(entity =>
        {
            entity.ToTable("QuizAttempts");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.CreatedAt).IsRequired();
            entity.HasOne(a => a.User)
                .WithMany(u => u.QuizAttempts)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(a => new { a.UserId, a.SubmittedAt });
            entity.HasIndex(a => a.UserId)
                .IsUnique()
                .HasFilter("[SubmittedAt] IS NULL")
                .HasDatabaseName("IX_QuizAttempts_UserId_Open");
        });

        modelBuilder.Entity<QuizQuestion>(entity =>
        {
            entity.ToTable("QuizQuestions");
            entity.HasKey(q => q.Id);
            entity.Property(q => q.SkillName).HasMaxLength(100).IsRequired();
            entity.Property(q => q.QuestionText).HasMaxLength(1000).IsRequired();
            entity.Property(q => q.Options).HasMaxLength(2000).IsRequired();
            entity.Property(q => q.CorrectOption).HasMaxLength(500).IsRequired();
            entity.HasOne(q => q.QuizAttempt)
                .WithMany(a => a.Questions)
                .HasForeignKey(q => q.QuizAttemptId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Mentorship>(entity =>
        {
            entity.ToTable("Mentorships");
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Status)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();
            entity.Property(m => m.CreatedAtUtc).IsRequired();
            entity.HasOne(m => m.Mentee)
                .WithMany()
                .HasForeignKey(m => m.MenteeUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(m => m.Mentor)
                .WithMany()
                .HasForeignKey(m => m.MentorUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(m => new { m.MenteeUserId, m.Status, m.CreatedAtUtc });
            entity.HasIndex(m => m.MentorUserId);
            entity.HasIndex(m => m.MenteeUserId)
                .IsUnique()
                .HasFilter("[Status] = 'Active'")
                .HasDatabaseName("IX_Mentorships_OneActiveMentorPerMentee");
        });

        modelBuilder.Entity<MentorshipSession>(entity =>
        {
            entity.ToTable("MentorshipSessions");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Title).HasMaxLength(200).IsRequired();
            entity.Property(s => s.StartsAtUtc).IsRequired();
            entity.Property(s => s.DurationMinutes).IsRequired();
            entity.Property(s => s.MeetingLink).HasMaxLength(1000);
            entity.Property(s => s.CreatedAtUtc).IsRequired();
            entity.HasOne(s => s.Mentorship)
                .WithMany(m => m.Sessions)
                .HasForeignKey(s => s.MentorshipId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(s => new { s.MentorshipId, s.StartsAtUtc });
        });

        modelBuilder.Entity<MenteeRequest>(entity =>
        {
            entity.ToTable("MenteeRequests");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.RequestedSkills).HasMaxLength(500).IsRequired();
            entity.Property(r => r.Status)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();
            entity.Property(r => r.CreatedAtUtc).IsRequired();
            entity.HasOne(r => r.Mentor)
                .WithMany()
                .HasForeignKey(r => r.MentorUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Mentee)
                .WithMany()
                .HasForeignKey(r => r.MenteeUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(r => new { r.MentorUserId, r.Status, r.CreatedAtUtc });
            entity.HasIndex(r => new { r.MenteeUserId, r.MentorUserId })
                .IsUnique()
                .HasFilter("[Status] = 'Pending'")
                .HasDatabaseName("IX_MenteeRequests_OnePendingPerPair");
        });

        modelBuilder.Entity<SessionFeedback>(entity =>
        {
            entity.ToTable("SessionFeedbacks");
            entity.HasKey(f => f.Id);
            entity.Property(f => f.CreatedAtUtc).IsRequired();
            entity.HasOne(f => f.Session)
                .WithMany()
                .HasForeignKey(f => f.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(f => f.Mentor)
                .WithMany()
                .HasForeignKey(f => f.MentorUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(f => f.SessionId).IsUnique();
            entity.HasIndex(f => f.MentorUserId);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Message).HasMaxLength(500).IsRequired();
            entity.Property(n => n.IsRead).IsRequired();
            entity.Property(n => n.CreatedAtUtc).IsRequired();
            entity.HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(n => new { n.UserId, n.CreatedAtUtc });
        });

        modelBuilder.Entity<Session>(entity =>
        {
            entity.ToTable("Sessions");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Topic).HasMaxLength(200).IsRequired();
            entity.Property(s => s.StartTimeUtc).IsRequired();
            entity.Property(s => s.DurationMinutes).IsRequired();
            entity.Property(s => s.MeetingType)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();
            entity.Property(s => s.MeetingLink).HasMaxLength(1000);
            entity.Property(s => s.CreatedAt).IsRequired();
            entity.HasOne(s => s.Mentor)
                .WithMany()
                .HasForeignKey(s => s.MentorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(s => new { s.MentorId, s.StartTimeUtc });
        });

        modelBuilder.Entity<SessionParticipant>(entity =>
        {
            entity.ToTable("SessionParticipants");
            entity.HasKey(p => new { p.SessionId, p.MenteeId });
            entity.HasOne(p => p.Session)
                .WithMany(s => s.Participants)
                .HasForeignKey(p => p.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.Mentee)
                .WithMany()
                .HasForeignKey(p => p.MenteeId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(p => p.MenteeId);
        });

        modelBuilder.Entity<Feedback>(entity =>
        {
            entity.ToTable("Feedback");
            entity.HasKey(f => f.Id);
            entity.Property(f => f.Comment).HasMaxLength(2000).IsRequired();
            entity.Property(f => f.Rating).IsRequired();
            entity.Property(f => f.CreatedAt).IsRequired();
            entity.HasOne(f => f.Session)
                .WithMany()
                .HasForeignKey(f => f.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(f => f.FromUser)
                .WithMany()
                .HasForeignKey(f => f.FromUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(f => f.ToUser)
                .WithMany()
                .HasForeignKey(f => f.ToUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(f => new { f.FromUserId, f.CreatedAt });
            entity.HasIndex(f => f.SessionId);
            entity.HasIndex(f => new { f.SessionId, f.FromUserId, f.ToUserId }).IsUnique();
        });
    }
}
