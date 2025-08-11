namespace WebApi.DTO
{
    public class DepartmentCreateDTO
    {
        public string Name { get; set; }
    }

    public class DepartmentReadDTO : DepartmentCreateDTO
    {
        public int Id { get; set; }
        public int EmployeesCount { get; set; }
    }
}
