namespace EmployeeRegistrationForm.Dtos
{
    public class EmployeeWithExperiencesDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } 
        public string Email { get; set; }
        public string DepartmentName { get; set; }
        public string Pincode { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ExperienceDto> Experiences { get; set; } = new();
    }
}
