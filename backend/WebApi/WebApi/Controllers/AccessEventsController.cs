using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApi.Data;
using WebApi.DTO;
using WebApi.Models;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccessEventsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<AccessEventsController> _logger;

        public AccessEventsController(AppDbContext context, ILogger<AccessEventsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        //Ai generated, count handle servives  
        //GET: api/accessevents?employeeId=&roomId=&status=&direction=&dateFrom=&dateTo=&page=1&pageSize=50
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AccessEventReadDTO>>> Get(
            [FromQuery] int? employeeId,
            [FromQuery] int? roomId,
            [FromQuery] AccessStatus? status,
            [FromQuery] AccessDirection? direction,
            [FromQuery] DateTime? dateFrom,
            [FromQuery] DateTime? dateTo,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50)
        {
            _logger.LogInformation("GET /accessevents called. Filters: employeeId={EmployeeId}, roomId={RoomId}, status={Status}, direction={Direction}, from={From}, to={To}, page={Page}, pageSize={PageSize}",
                employeeId, roomId, status, direction, dateFrom, dateTo, page, pageSize);

            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 50;
            if (pageSize > 200) pageSize = 200;

            var q = _context.AccessEvents
                .Include(a => a.Employee)
                .Include(a => a.Room)
                .AsQueryable();

            if (employeeId.HasValue) q = q.Where(a => a.EmployeeId == employeeId.Value);
            if (roomId.HasValue) q = q.Where(a => a.RoomId == roomId.Value);
            if (status.HasValue) q = q.Where(a => a.Status == status.Value);
            if (direction.HasValue) q = q.Where(a => a.Direction == direction.Value);
            if (dateFrom.HasValue) q = q.Where(a => a.EventTime >= dateFrom.Value);
            if (dateTo.HasValue) q = q.Where(a => a.EventTime <= dateTo.Value);

            var list = await q.OrderByDescending(a => a.EventTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new AccessEventReadDTO
                {
                    Id = a.Id,
                    EmployeeId = a.EmployeeId,
                    EmployeeName = a.Employee != null
                        ? $"{a.Employee.SecondName} {a.Employee.FirstName}"
                        : "(unknown)",
                    RoomId = a.RoomId,
                    RoomName = a.Room != null ? a.Room.Name : "(unknown)",
                    Direction = a.Direction,
                    Status = a.Status,
                    Reason = a.Reason,
                    EventTime = a.EventTime
                })
                .ToListAsync();

            _logger.LogInformation("GET /accessevents returned {Count} items.", list.Count);
            return Ok(list);
        }


        [HttpGet("{id:int}")]
        public async Task<ActionResult<AccessEventReadDTO>> GetOne(int id)
        {
            _logger.LogInformation("GET /accessevents/{Id} requested.", id);

            var a = await _context.AccessEvents
                .Include(x => x.Employee)
                .Include(x => x.Room)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (a == null)
            {
                _logger.LogWarning("Access event not found. Id={Id}", id);
                return NotFound();
            }

            var dto = new AccessEventReadDTO
            {
                Id = a.Id,
                EmployeeId = a.EmployeeId,
                EmployeeName = a.Employee != null
                    ? $"{a.Employee.SecondName} {a.Employee.FirstName}"
                    : "(unknown)",
                RoomId = a.RoomId,
                RoomName = a.Room?.Name ?? "(unknown)",
                Direction = a.Direction,
                Status = a.Status,
                Reason = a.Reason,
                EventTime = a.EventTime
            };

            _logger.LogInformation("Access event fetched. Id={Id}, Status={Status}", id, dto.Status);
            return Ok(dto);
        }


        [HttpPost]
        public async Task<ActionResult<AccessEventReadDTO>> Create(AccessEventCreateDTO dto)
        {
            _logger.LogInformation("POST /accessevents attempt. EmployeeId={EmployeeId}, RoomId={RoomId}, Direction={Direction}",
                dto.EmployeeId, dto.RoomId, dto.Direction);

            var employee = await _context.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == dto.EmployeeId);
            if (employee == null)
            {
                _logger.LogWarning("Create access event failed: employee not found. EmployeeId={EmployeeId}", dto.EmployeeId);
                return BadRequest(new { message = "Employee not found." });
            }

            var room = await _context.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == dto.RoomId);
            if (room == null)
            {
                _logger.LogWarning("Create access event failed: room not found. RoomId={RoomId}", dto.RoomId);
                return BadRequest(new { message = "Room not found." });
            }


            AccessStatus status;
            string? reason;

            if (room.IsMainGate)
            {
                status = AccessStatus.Allowed;
                reason = "OK";
                _logger.LogInformation("Main gate: allowed regardless of policy. Emp={EmployeeId}, GateRoom={RoomId}",
                    dto.EmployeeId, dto.RoomId);
            }

            else if (dto.Direction == AccessDirection.Out)
            {
                status = AccessStatus.Allowed;
                reason = "OK";
                _logger.LogInformation("Access decision: OUT is allowed. EmployeeId={EmployeeId}, RoomId={RoomId}", dto.EmployeeId, dto.RoomId);
            }
            else
            {
                if (employee.DepartmentId == null)
                {
                    status = AccessStatus.Denied;
                    reason = "NO_POLICY";
                    _logger.LogWarning("Access denied: employee has no department policy. EmployeeId={EmployeeId}, RoomId={RoomId}", dto.EmployeeId, dto.RoomId);
                }
                else
                {
                    var rule = await _context.DepartmentRoomAccess
                        .Where(x => x.DepartmentId == employee.DepartmentId && x.RoomId == dto.RoomId)
                        .Select(x => (bool?)x.Allowed)
                        .FirstOrDefaultAsync();

                    if (rule == true)
                    {
                        status = AccessStatus.Allowed;
                        reason = "OK";
                        _logger.LogInformation("Access allowed by department rule. EmployeeId={EmployeeId}, RoomId={RoomId}, DeptId={DeptId}",
                            dto.EmployeeId, dto.RoomId, employee.DepartmentId);
                    }
                    else
                    {
                        status = AccessStatus.Denied;
                        reason = (rule == null) ? "NO_POLICY" : "DEPARTMENT_POLICY";
                        _logger.LogWarning("Access denied by policy. EmployeeId={EmployeeId}, RoomId={RoomId}, DeptId={DeptId}, Reason={Reason}",
                            dto.EmployeeId, dto.RoomId, employee.DepartmentId, reason);
                    }
                }
            }

            var when = dto.EventTime ?? DateTime.UtcNow;

            var entity = new AccessEvent
            {
                EmployeeId = dto.EmployeeId,
                RoomId = dto.RoomId,
                Direction = dto.Direction,
                Status = status,
                Reason = reason,
                EventTime = when
            };

            _context.AccessEvents.Add(entity);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Access event created. Id={Id}, EmployeeId={EmployeeId}, RoomId={RoomId}, Status={Status}, Reason={Reason}",
                entity.Id, entity.EmployeeId, entity.RoomId, entity.Status, entity.Reason);

            var read = new AccessEventReadDTO
            {
                Id = entity.Id,
                EmployeeId = entity.EmployeeId,
                EmployeeName = $"{employee.SecondName} {employee.FirstName}",
                RoomId = entity.RoomId,
                RoomName = room.Name,
                Direction = entity.Direction,
                Status = entity.Status,
                Reason = entity.Reason,
                EventTime = entity.EventTime
            };

            return CreatedAtAction(nameof(GetOne), new { id = read.Id }, read);
        }


        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            _logger.LogInformation("DELETE /accessevents/{Id} requested.", id);

            var a = await _context.AccessEvents.FindAsync(id);
            if (a == null)
            {
                _logger.LogWarning("Delete failed: access event not found. Id={Id}", id);
                return NotFound();
            }

            _context.AccessEvents.Remove(a);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Access event deleted. Id={Id}", id);
            return NoContent();
        }
    }
}
