using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApi.Data;
using WebApi.DTO;
using WebApi.Models;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DepartmentRoomAccessController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<DepartmentRoomAccessController> _logger;

        public DepartmentRoomAccessController(AppDbContext context, ILogger<DepartmentRoomAccessController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DepartmentRoomAccessDTO>>> GetAll()
        {
            _logger.LogInformation("GET /departmentroomaccess requested.");

            var rules = await _context.DepartmentRoomAccess
                .AsNoTracking()
                .Select(drm => new { drm.DepartmentId, drm.RoomId, drm.Allowed })
                .ToListAsync();

            if (rules.Count == 0)
            {
                _logger.LogInformation("GET /departmentroomaccess returned 0 items.");
                return Ok(Array.Empty<DepartmentRoomAccessDTO>());
            }

            var depIds = rules.Select(r => r.DepartmentId).Distinct().ToList();
            var roomIds = rules.Select(r => r.RoomId).Distinct().ToList();

            var depNames = await _context.Departments.AsNoTracking()
                .Where(d => depIds.Contains(d.Id))
                .Select(d => new { d.Id, d.Name })
                .ToDictionaryAsync(x => x.Id, x => x.Name);

            var roomNames = await _context.Rooms.AsNoTracking()
                .Where(r => roomIds.Contains(r.Id))
                .Select(r => new { r.Id, r.Name })
                .ToDictionaryAsync(x => x.Id, x => x.Name);

            var result = rules.Select(r => new DepartmentRoomAccessDTO
            {
                DepartmentId = r.DepartmentId,
                RoomId = r.RoomId,
                Allowed = r.Allowed,
                DepartmentName = depNames.TryGetValue(r.DepartmentId, out var dn) ? dn : null,
                RoomName = roomNames.TryGetValue(r.RoomId, out var rn) ? rn : null
            });

            _logger.LogInformation("GET /departmentroomaccess returned {Count} items.", rules.Count);
            return Ok(result);
        }

        [HttpGet("by-department/{departmentId:int}")]
        public async Task<ActionResult<IEnumerable<DepartmentRoomAccessDTO>>> GetByDepartment(int departmentId)
        {
            _logger.LogInformation("GET rules by department. DepartmentId={DepartmentId}", departmentId);

            var dep = await _context.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == departmentId);
            if (dep == null)
            {
                _logger.LogWarning("Department not found for rules. DepartmentId={DepartmentId}", departmentId);
                return NotFound(new { message = "Department not found." });
            }

            var rules = await _context.DepartmentRoomAccess.AsNoTracking()
                .Where(drm => drm.DepartmentId == departmentId)
                .Select(drm => new { drm.DepartmentId, drm.RoomId, drm.Allowed })
                .ToListAsync();

            _logger.LogInformation("Rules by department fetched. DepartmentId={DepartmentId}, Count={Count}",
                departmentId, rules.Count);

            if (rules.Count == 0) return Ok(Array.Empty<DepartmentRoomAccessDTO>());

            var roomIds = rules.Select(r => r.RoomId).Distinct().ToList();
            var roomNames = await _context.Rooms.AsNoTracking()
                .Where(r => roomIds.Contains(r.Id))
                .Select(r => new { r.Id, r.Name })
                .ToDictionaryAsync(x => x.Id, x => x.Name);

            var result = rules.Select(r => new DepartmentRoomAccessDTO
            {
                DepartmentId = r.DepartmentId,
                RoomId = r.RoomId,
                Allowed = r.Allowed,
                DepartmentName = dep.Name,
                RoomName = roomNames.TryGetValue(r.RoomId, out var rn) ? rn : null
            });

            return Ok(result);
        }

        [HttpGet("by-room/{roomId:int}")]
        public async Task<ActionResult<IEnumerable<DepartmentRoomAccessDTO>>> GetByRoom(int roomId)
        {
            _logger.LogInformation("GET rules by room. RoomId={RoomId}", roomId);

            var room = await _context.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == roomId);
            if (room == null)
            {
                _logger.LogWarning("Room not found for rules. RoomId={RoomId}", roomId);
                return NotFound(new { message = "Room not found." });
            }

            var rules = await _context.DepartmentRoomAccess.AsNoTracking()
                .Where(drm => drm.RoomId == roomId)
                .Select(drm => new { drm.DepartmentId, drm.RoomId, drm.Allowed })
                .ToListAsync();

            _logger.LogInformation("Rules by room fetched. RoomId={RoomId}, Count={Count}", roomId, rules.Count);

            if (rules.Count == 0) return Ok(Array.Empty<DepartmentRoomAccessDTO>());

            var depIds = rules.Select(r => r.DepartmentId).Distinct().ToList();
            var depNames = await _context.Departments.AsNoTracking()
                .Where(d => depIds.Contains(d.Id))
                .Select(d => new { d.Id, d.Name })
                .ToDictionaryAsync(x => x.Id, x => x.Name);

            var result = rules.Select(r => new DepartmentRoomAccessDTO
            {
                DepartmentId = r.DepartmentId,
                RoomId = r.RoomId,
                Allowed = r.Allowed,
                DepartmentName = depNames.TryGetValue(r.DepartmentId, out var dn) ? dn : null,
                RoomName = room.Name
            });

            return Ok(result);
        }

        [HttpGet("{departmentId:int}/{roomId:int}")]
        public async Task<ActionResult<DepartmentRoomAccessDTO>> GetOne(int departmentId, int roomId)
        {
            _logger.LogInformation("GET rule. DepartmentId={DepartmentId}, RoomId={RoomId}", departmentId, roomId);

            var rule = await _context.DepartmentRoomAccess.AsNoTracking()
                .FirstOrDefaultAsync(x => x.DepartmentId == departmentId && x.RoomId == roomId);

            if (rule == null)
            {
                _logger.LogWarning("Rule not found. DepartmentId={DepartmentId}, RoomId={RoomId}", departmentId, roomId);
                return NotFound();
            }

            var depName = await _context.Departments.AsNoTracking()
                .Where(d => d.Id == departmentId).Select(d => d.Name).FirstOrDefaultAsync();

            var roomName = await _context.Rooms.AsNoTracking()
                .Where(r => r.Id == roomId).Select(r => r.Name).FirstOrDefaultAsync();

            return Ok(new DepartmentRoomAccessDTO
            {
                DepartmentId = departmentId,
                RoomId = roomId,
                Allowed = rule.Allowed,
                DepartmentName = depName,
                RoomName = roomName
            });
        }

        [HttpPost]
        public async Task<ActionResult<DepartmentRoomAccessDTO>> Create(DepartmentRoomAccessDTO dto)
        {
            _logger.LogInformation("POST rule attempt. DepartmentId={DepartmentId}, RoomId={RoomId}, Allowed={Allowed}",
                dto.DepartmentId, dto.RoomId, dto.Allowed);

            var depExists = await _context.Departments.AnyAsync(d => d.Id == dto.DepartmentId);
            var roomExists = await _context.Rooms.AnyAsync(r => r.Id == dto.RoomId);
            if (!depExists || !roomExists)
            {
                _logger.LogWarning("Create rule failed: invalid FK. DepartmentId={DepartmentId}, RoomId={RoomId}",
                    dto.DepartmentId, dto.RoomId);
                return BadRequest(new { message = "Invalid departmentId or roomId." });
            }

            var exists = await _context.DepartmentRoomAccess
                .AnyAsync(x => x.DepartmentId == dto.DepartmentId && x.RoomId == dto.RoomId);
            if (exists)
            {
                _logger.LogWarning("Create rule conflict: already exists. DepartmentId={DepartmentId}, RoomId={RoomId}",
                    dto.DepartmentId, dto.RoomId);
                return Conflict(new { message = "Rule already exists." });
            }

            _context.DepartmentRoomAccess.Add(new DepartmentRoomAccess
            {
                DepartmentId = dto.DepartmentId,
                RoomId = dto.RoomId,
                Allowed = dto.Allowed
            });

            await _context.SaveChangesAsync();

            var depName = await _context.Departments.AsNoTracking()
                .Where(d => d.Id == dto.DepartmentId).Select(d => d.Name).FirstOrDefaultAsync();
            var roomName = await _context.Rooms.AsNoTracking()
                .Where(r => r.Id == dto.RoomId).Select(r => r.Name).FirstOrDefaultAsync();

            dto.DepartmentName = depName;
            dto.RoomName = roomName;

            _logger.LogInformation("Rule created. DepartmentId={DepartmentId}, RoomId={RoomId}, Allowed={Allowed}",
                dto.DepartmentId, dto.RoomId, dto.Allowed);

            return CreatedAtAction(nameof(GetOne),
                new { departmentId = dto.DepartmentId, roomId = dto.RoomId },
                dto);
        }

        [HttpPut("{departmentId:int}/{roomId:int}")]
        public async Task<IActionResult> Update(int departmentId, int roomId, [FromBody] bool allowed)
        {
            _logger.LogInformation("PUT rule attempt. DepartmentId={DepartmentId}, RoomId={RoomId}, Allowed={Allowed}",
                departmentId, roomId, allowed);

            var entity = await _context.DepartmentRoomAccess
                .FirstOrDefaultAsync(x => x.DepartmentId == departmentId && x.RoomId == roomId);
            if (entity == null)
            {
                _logger.LogWarning("Update rule failed: not found. DepartmentId={DepartmentId}, RoomId={RoomId}",
                    departmentId, roomId);
                return NotFound();
            }

            entity.Allowed = allowed;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Rule updated. DepartmentId={DepartmentId}, RoomId={RoomId}, Allowed={Allowed}",
                departmentId, roomId, allowed);
            return NoContent();
        }

        [HttpDelete("{departmentId:int}/{roomId:int}")]
        public async Task<IActionResult> Delete(int departmentId, int roomId)
        {
            _logger.LogInformation("DELETE rule requested. DepartmentId={DepartmentId}, RoomId={RoomId}",
                departmentId, roomId);

            var entity = await _context.DepartmentRoomAccess
                .FirstOrDefaultAsync(x => x.DepartmentId == departmentId && x.RoomId == roomId);
            if (entity == null)
            {
                _logger.LogWarning("Delete rule failed: not found. DepartmentId={DepartmentId}, RoomId={RoomId}",
                    departmentId, roomId);
                return NotFound();
            }

            _context.DepartmentRoomAccess.Remove(entity);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Rule deleted. DepartmentId={DepartmentId}, RoomId={RoomId}",
                departmentId, roomId);
            return NoContent();
        }
    }
}
