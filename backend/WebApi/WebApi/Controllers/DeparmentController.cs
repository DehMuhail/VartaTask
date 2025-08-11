using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApi.Data;
using WebApi.DTO;
using WebApi.Models;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DepartmentsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<DepartmentsController> _logger;

        public DepartmentsController(AppDbContext context, ILogger<DepartmentsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DepartmentReadDTO>>> GetDepartments()
        {
            _logger.LogInformation("GET /departments requested.");
            var list = await _context.Departments
                .Select(d => new DepartmentReadDTO
                {
                    Id = d.Id,
                    Name = d.Name,
                    EmployeesCount = _context.Employees.Count(e => e.DepartmentId == d.Id)
                })
                .ToListAsync();

            _logger.LogInformation("GET /departments returned {Count} items.", list.Count);
            return Ok(list);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<DepartmentReadDTO>> GetDepartment(int id)
        {
            _logger.LogInformation("GET /departments/{Id} requested.", id);
            var dep = await _context.Departments.FindAsync(id);
            if (dep == null)
            {
                _logger.LogWarning("Department not found. Id={Id}", id);
                return NotFound();
            }

            var dto = new DepartmentReadDTO
            {
                Id = dep.Id,
                Name = dep.Name,
                EmployeesCount = await _context.Employees.CountAsync(e => e.DepartmentId == dep.Id)
            };

            _logger.LogInformation("Department fetched. Id={Id}", id);
            return Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<DepartmentReadDTO>> CreateDepartment(DepartmentCreateDTO dto)
        {
            _logger.LogInformation("POST /departments attempt. Name={Name}", dto.Name);

            var exists = await _context.Departments.AnyAsync(d => d.Name == dto.Name);
            if (exists)
            {
                _logger.LogWarning("Create department conflict: name already exists. Name={Name}", dto.Name);
                return Conflict(new { message = "Department name must be unique." });
            }

            var dep = new Department { Name = dto.Name };
            _context.Departments.Add(dep);
            await _context.SaveChangesAsync();

            var read = new DepartmentReadDTO { Id = dep.Id, Name = dep.Name, EmployeesCount = 0 };
            _logger.LogInformation("Department created. Id={Id}, Name={Name}", dep.Id, dep.Name);
            return CreatedAtAction(nameof(GetDepartment), new { id = read.Id }, read);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateDepartment(int id, DepartmentCreateDTO dto)
        {
            _logger.LogInformation("PUT /departments/{Id} attempt. NewName={Name}", id, dto.Name);

            var dep = await _context.Departments.FindAsync(id);
            if (dep == null)
            {
                _logger.LogWarning("Update department failed: not found. Id={Id}", id);
                return NotFound();
            }

            if (!string.Equals(dep.Name, dto.Name, StringComparison.Ordinal))
            {
                var nameTaken = await _context.Departments.AnyAsync(d => d.Name == dto.Name && d.Id != id);
                if (nameTaken)
                {
                    _logger.LogWarning("Update department conflict: name already in use. Id={Id}, Name={Name}", id, dto.Name);
                    return Conflict(new { message = "Department name must be unique." });
                }
            }

            dep.Name = dto.Name;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Department updated. Id={Id}, Name={Name}", dep.Id, dep.Name);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteDepartment(int id)
        {
            _logger.LogInformation("DELETE /departments/{Id} requested.", id);

            var dep = await _context.Departments.FindAsync(id);
            if (dep == null)
            {
                _logger.LogWarning("Delete department failed: not found. Id={Id}", id);
                return NotFound();
            }

            _context.Departments.Remove(dep);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Department deleted. Id={Id}", id);
            return NoContent();
        }
    }
}
