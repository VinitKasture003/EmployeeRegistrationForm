using EmployeeRegistrationForm.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeRegistrationForm
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<DepartmentModel> Departments => Set<DepartmentModel>();
        public DbSet<EmployeeModel> Employees => Set<EmployeeModel>();
        public DbSet<EmployeeExperienceModel> EmployeeExperiences => Set<EmployeeExperienceModel>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<EmployeeModel>()
                .HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentName)
                .HasPrincipalKey(d => d.Name)
                .HasConstraintName("FK_Employees_Departments_DepartmentName")
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<EmployeeExperienceModel>()
                .HasOne(exp => exp.Employee)
                .WithMany(emp => emp.Experiences)
                .HasForeignKey(exp => exp.EmployeeId)
                .HasPrincipalKey(emp => emp.Id)
                .HasConstraintName("FK_EmployeeExperiences_Employees_EmployeeId")
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
