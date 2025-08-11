using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApi.Data;
using WebApi.DTO;
using WebApi.Models;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RoomsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<RoomsController> _logger;

        public RoomsController(AppDbContext context, ILogger<RoomsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<RoomReadDTO>>> GetRooms()
        {
            _logger.LogInformation("GET /rooms requested.");
            var list = await _context.Rooms
                .Select(r => new RoomReadDTO
                {
                    Id = r.Id,
                    Name = r.Name,
                    IsMainGate = r.IsMainGate,
                    EventsCount = _context.AccessEvents.Count(a => a.RoomId == r.Id)
                })
                .ToListAsync();

            _logger.LogInformation("GET /rooms returned {Count} items.", list.Count);
            return Ok(list);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<RoomReadDTO>> GetRoom(int id)
        {
            _logger.LogInformation("GET /rooms/{Id} requested.", id);

            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                _logger.LogWarning("Room not found. Id={Id}", id);
                return NotFound();
            }

            var dto = new RoomReadDTO
            {
                Id = room.Id,
                Name = room.Name,
                IsMainGate = room.IsMainGate,
                EventsCount = await _context.AccessEvents.CountAsync(a => a.RoomId == room.Id)
            };

            _logger.LogInformation("Room fetched. Id={Id}", id);
            return Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<RoomReadDTO>> CreateRoom(RoomCreateDTO dto)
        {
            _logger.LogInformation("POST /rooms attempt. Name={Name}, IsMainGate={IsMainGate}", dto.Name, dto.IsMainGate);

            var nameTaken = await _context.Rooms.AnyAsync(r => r.Name == dto.Name);
            if (nameTaken)
            {
                _logger.LogWarning("Create room conflict: name already exists. Name={Name}", dto.Name);
                return Conflict(new { message = "Room name must be unique." });
            }

            var room = new Room { Name = dto.Name, IsMainGate = dto.IsMainGate };
            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();

            var read = new RoomReadDTO
            {
                Id = room.Id,
                Name = room.Name,
                IsMainGate = room.IsMainGate,
                EventsCount = 0
            };

            _logger.LogInformation("Room created. Id={Id}, Name={Name}, IsMainGate={IsMainGate}", room.Id, room.Name, room.IsMainGate);
            return CreatedAtAction(nameof(GetRoom), new { id = read.Id }, read);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateRoom(int id, RoomCreateDTO dto)
        {
            _logger.LogInformation("PUT /rooms/{Id} attempt.", id);

            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                _logger.LogWarning("Update room failed: not found. Id={Id}", id);
                return NotFound();
            }

            if (!string.Equals(room.Name, dto.Name, StringComparison.Ordinal))
            {
                var nameTaken = await _context.Rooms.AnyAsync(r => r.Name == dto.Name && r.Id != id);
                if (nameTaken)
                {
                    _logger.LogWarning("Update room conflict: name already in use. Id={Id}, Name={Name}", id, dto.Name);
                    return Conflict(new { message = "Room name must be unique." });
                }
            }

            room.Name = dto.Name;
            room.IsMainGate = dto.IsMainGate;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Room updated. Id={Id}, Name={Name}, IsMainGate={IsMainGate}", id, room.Name, room.IsMainGate);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteRoom(int id)
        {
            _logger.LogInformation("DELETE /rooms/{Id} requested.", id);

            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                _logger.LogWarning("Delete room failed: not found. Id={Id}", id);
                return NotFound();
            }

            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Room deleted. Id={Id}", id);
            return NoContent();
        }
    }
}
