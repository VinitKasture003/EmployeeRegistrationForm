using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EmployeeRegistrationForm.Models;

[Index(nameof(Email), IsUnique = true, Name = "UQ_Employees_Email")]
public class EmployeeModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department is required.")]
    [StringLength(100)]
    [ForeignKey(nameof(Department))]
    public string DepartmentName { get; set; } = string.Empty;

    public DepartmentModel? Department { get; set; }

    [Required]
    [StringLength(20)]
    public string Pincode { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string State { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Country { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public ICollection<EmployeeExperienceModel> Experiences { get; set; } = new List<EmployeeExperienceModel>();
}