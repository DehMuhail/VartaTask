namespace WebApi.DTO
{
    public class RoomCreateDTO
    {
        public string Name { get; set; }

        public bool IsMainGate { get; set; } = false;
    }

    public class RoomReadDTO : RoomCreateDTO
    {
        public int Id { get; set; }
        public int EventsCount { get; set; }
    }
}