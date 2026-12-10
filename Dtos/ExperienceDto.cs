namespace EmployeeRegistrationForm.Dtos
{
    public class ExperienceDto
    {
        public int Id { get; set; }
        public int EmpId { get; set; }
        public string CompanyName { get; set; }
        public string Designation { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? JobDescription { get; set; }
    }
}
