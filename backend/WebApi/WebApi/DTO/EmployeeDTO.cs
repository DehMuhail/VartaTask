using System.Text.Json.Serialization;

namespace WebApi.DTO

{
    public class EmployeeCreateDTO
    {
        public string FirstName { get; set; }
        public string SecondName { get; set; }
        public string? ThirdName { get; set; }
        public string Position { get; set; }
        public int? DepartmentId { get; set; } 
    }

    public class EmployeeReadDTO : EmployeeCreateDTO
    {
        public int Id { get; set; }
        public string? DepartmentName { get; set; } 
    }


}