using System.ComponentModel.DataAnnotations.Schema;

namespace WebApi.Models
{
    public class Employee
    {
        public int Id { get; set; }

        [Column("first_name")]
        public string FirstName { get; set; }

        [Column("second_name")]
        public string SecondName { get; set; }

        [Column("third_name")]
        public string? ThirdName { get; set; }

        [Column("position")]
        public string Position { get; set; }

        [Column("department_id")]
        public int? DepartmentId { get; set; } 

        public Department? Department { get; set; }

        public ICollection<AccessEvent> AccessEvents { get; set; }
    }
}