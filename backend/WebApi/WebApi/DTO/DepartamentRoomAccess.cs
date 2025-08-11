namespace WebApi.DTO
{
    public class DepartmentRoomAccessDTO
    {
        public int DepartmentId { get; set; }
        public int RoomId { get; set; }
        public bool Allowed { get; set; }

        public string? DepartmentName { get; set; }
        public string? RoomName { get; set; }
    }
}