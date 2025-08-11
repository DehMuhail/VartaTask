using System.ComponentModel.DataAnnotations.Schema;

namespace WebApi.Models
{

    [Table("department_room_access")]
    public class DepartmentRoomAccess
    {

        [Column("department_id")]
        public int DepartmentId { get; set; }
        public Department Department { get; set; }


        [Column("room_id")]
        public int RoomId { get; set; }
        public Room Room { get; set; }


        [Column("allowed")]
        public bool Allowed { get; set; }
    }
}
