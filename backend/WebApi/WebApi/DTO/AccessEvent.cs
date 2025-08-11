using WebApi.Models;

namespace WebApi.DTO
{
    public class AccessEventCreateDTO
    {
        public int EmployeeId { get; set; }
        public int RoomId { get; set; }
        public AccessDirection Direction { get; set; }
        public DateTime? EventTime { get; set; }
    }

    public class AccessEventReadDTO
    {
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }

        public int RoomId { get; set; }
        public string RoomName { get; set; }

        public AccessDirection Direction { get; set; }
        public AccessStatus Status { get; set; }
        public string? Reason { get; set; }

        public DateTime EventTime { get; set; }
    }
}
