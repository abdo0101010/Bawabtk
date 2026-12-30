using CleanArchitecture.Core.Entites;
using CleanArchitecture.Core.Entites.AttendanceRecord;
using CleanArchitecture.Core.Entites.CourseLessons;
using CleanArchitecture.Core.Entites.CourseModules;
using CleanArchitecture.Core.Entites.Courses;
using CleanArchitecture.Core.Entites.Enrollment;
using CleanArchitecture.Core.Entites.ExamResults;
using CleanArchitecture.Core.Entites.Exams;
using CleanArchitecture.Core.Entites.OfflineSession;
using CleanArchitecture.Core.Entites.ParentsProfile;
using CleanArchitecture.Core.Entites.Question;
using CleanArchitecture.Core.Entites.QuestionOption;
using CleanArchitecture.Core.Entites.Student;
using CleanArchitecture.Core.Entites.StudentAnswers;
using CleanArchitecture.Core.Entites.Users;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
namespace CleanArchitecture.Infrastructre.Data
{
    public class BawabtkDbContext:DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<ParentProfile> ParentProfiles { get; set; }
        public DbSet<StudentProfile> StudentProfiles { get; set; }

        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseModule> CourseModules { get; set; }
        public DbSet<CourseLesson> CourseLessons { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }

        public DbSet<OfflineSession> OfflineSessions { get; set; }
        public DbSet<AttendanceRecord> AttendanceRecords { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<QuestionOption> QuestionOptions { get; set; }
        public DbSet<StudentAnswer> StudentAnswers { get; set; }

        public DbSet<Exam> Exams { get; set; }
        public DbSet<ExamResult> ExamResults { get; set; }
        public DbSet<AutomatedNotificationLog> AutomatedNotificationLogs { get; set; }

        public DbSet<CleanArchitecture.Core.Entites.Subscriptions.SubscriptionPeriod> SubscriptionPeriods { get; set; }
        public DbSet<CleanArchitecture.Core.Entites.Payments.Payment> Payments { get; set; }
        public DbSet<CleanArchitecture.Core.Entites.Progress.LessonProgress> LessonProgresses { get; set; }
        public DbSet<LessonAttachment> LessonAttachments { get; set; }
        public DbSet<CleanArchitecture.Core.Entites.Exams.ExamAttempt> ExamAttempts { get; set; }
        public DbSet<CleanArchitecture.Core.Entites.Users.PasswordResetToken> PasswordResetTokens { get; set; }
        public DbSet<CleanArchitecture.Core.Entites.Users.RefreshToken> RefreshTokens { get; set; }
        public DbSet<CleanArchitecture.Core.Entites.Centers.Center> Centers { get; set; }
        public DbSet<CleanArchitecture.Core.Entites.Centers.Room> Rooms { get; set; }
        public DbSet<CleanArchitecture.Core.Entites.TeacherAssistants.TeacherAssistant> TeacherAssistants { get; set; }

        // Team screen: who may do what, plus the history of every change.
        public DbSet<CleanArchitecture.Core.Entites.Staff.StaffPermission> StaffPermissions { get; set; }
        public DbSet<CleanArchitecture.Core.Entites.Staff.StaffAudit> StaffAudits { get; set; }

        // Platform-wide settings the admin may change (never secrets).
        public DbSet<CleanArchitecture.Core.Entites.Platform.PlatformSetting> PlatformSettings { get; set; }
        public BawabtkDbContext(DbContextOptions<BawabtkDbContext> options) : base(options)
        {
        }

        public BawabtkDbContext()
        {
        }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

            modelBuilder.Entity<StudentAnswer>()
                .HasOne(answer => answer.Question)
                .WithMany()
                .HasForeignKey(answer => answer.QuestionId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
