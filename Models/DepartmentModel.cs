using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace EmployeeRegistrationForm.Models;

[Index(nameof(Name), IsUnique = true)]
public class DepartmentModel
{
    [Key]
    [Required(ErrorMessage = "Department name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public bool isActive { get; set; }
    public ICollection<EmployeeModel> Employees { get; set; } = new List<EmployeeModel>();
}
