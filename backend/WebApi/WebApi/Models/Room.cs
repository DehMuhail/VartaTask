using System.ComponentModel.DataAnnotations.Schema;

namespace WebApi.Models
{
    public class Room
    {
        public int Id { get; set; }
        public string Name { get; set; }

        [Column("is_main_gate")]
        public bool IsMainGate { get; set; } = false;

        public ICollection<AccessEvent> AccessEvents { get; set; }
    }
}
