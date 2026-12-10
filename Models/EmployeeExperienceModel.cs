using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeRegistrationForm.Models;

public class EmployeeExperienceModel
{
    public int Id { get; set; }

    [Required]
    [ForeignKey(nameof(Employee))]
    public int EmployeeId { get; set; }

    public EmployeeModel? Employee { get; set; }

    [Required(ErrorMessage = "Company name is required.")]
    [StringLength(50)]
    public string CompanyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Designation is required.")]
    [StringLength(50)]
    public string Designation { get; set; } = string.Empty;

    [Required(ErrorMessage = "Start date is required.")]
    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    [StringLength(1000)]
    public string? JobDescription { get; set; }
}