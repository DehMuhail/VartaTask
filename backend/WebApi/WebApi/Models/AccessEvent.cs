using System.ComponentModel.DataAnnotations.Schema;

namespace WebApi.Models
{
    public enum AccessDirection { In, Out }
    public enum AccessStatus { Allowed, Denied }

    [Table("access_events")]
    public class AccessEvent
    {
        public int Id { get; set; }

        [Column("employee_id")]

        public int EmployeeId { get; set; }
        public Employee Employee { get; set; }

        [Column("room_id")]
        public int RoomId { get; set; }
        public Room Room { get; set; }

        [Column("direction")]
        public AccessDirection Direction { get; set; }

        [Column("status")]
        public AccessStatus Status { get; set; }
        
        [Column("reason")]
        public string? Reason { get; set; }

        [Column("event_time")]
        public DateTime EventTime { get; set; }
    }
}