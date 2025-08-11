using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApi.Data;
using WebApi.DTO;
using WebApi.Models;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EmployeesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<EmployeesController> _logger;

        public EmployeesController(AppDbContext context, ILogger<EmployeesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<EmployeeReadDTO>>> GetEmployees()
        {
            _logger.LogInformation("GET /employees requested.");
            var employees = await _context.Employees
                .Include(e => e.Department)
                .Select(e => new EmployeeReadDTO
                {
                    Id = e.Id,
                    FirstName = e.FirstName,
                    SecondName = e.SecondName,
                    ThirdName = e.ThirdName,
                    Position = e.Position,
                    DepartmentId = e.DepartmentId,
                    DepartmentName = e.Department != null ? e.Department.Name : null
                })
                .ToListAsync();

            _logger.LogInformation("GET /employees returned {Count} items.", employees.Count);
            return Ok(employees);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<EmployeeReadDTO>> GetEmployee(int id)
        {
            _logger.LogInformation("GET /employees/{Id} requested.", id);

            var employee = await _context.Employees
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                _logger.LogWarning("Employee not found. Id={Id}", id);
                return NotFound();
            }

            var dto = new EmployeeReadDTO
            {
                Id = employee.Id,
                FirstName = employee.FirstName,
                SecondName = employee.SecondName,
                ThirdName = employee.ThirdName,
                Position = employee.Position,
                DepartmentId = employee.DepartmentId,
                DepartmentName = employee.Department?.Name
            };

            _logger.LogInformation("Employee fetched. Id={Id}", id);
            return Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<EmployeeReadDTO>> CreateEmployee(EmployeeCreateDTO dto)
        {
            _logger.LogInformation("POST /employees attempt. SecondName={SecondName}, FirstName={FirstName}, DeptId={DeptId}",
                dto.SecondName, dto.FirstName, dto.DepartmentId);

            var employee = new Employee
            {
                FirstName = dto.FirstName,
                SecondName = dto.SecondName,
                ThirdName = dto.ThirdName,
                Position = dto.Position,
                DepartmentId = dto.DepartmentId
            };

            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();

            await _context.Entry(employee).Reference(e => e.Department).LoadAsync();

            var readDto = new EmployeeReadDTO
            {
                Id = employee.Id,
                FirstName = employee.FirstName,
                SecondName = employee.SecondName,
                ThirdName = employee.ThirdName,
                Position = employee.Position,
                DepartmentId = employee.DepartmentId,
                DepartmentName = employee.Department?.Name
            };

            _logger.LogInformation("Employee created. Id={Id}, DeptId={DeptId}", employee.Id, employee.DepartmentId);
            return CreatedAtAction(nameof(GetEmployee), new { id = readDto.Id }, readDto);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateEmployee(int id, EmployeeCreateDTO dto)
        {
            _logger.LogInformation("PUT /employees/{Id} attempt.", id);

            var employee = await _context.Employees.FindAsync(id);
            if (employee == null)
            {
                _logger.LogWarning("Update employee failed: not found. Id={Id}", id);
                return NotFound();
            }

            employee.FirstName = dto.FirstName;
            employee.SecondName = dto.SecondName;
            employee.ThirdName = dto.ThirdName;
            employee.Position = dto.Position;
            employee.DepartmentId = dto.DepartmentId;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Employee updated. Id={Id}", id);
            }
            catch (DbUpdateConcurrencyException)
            {
                _logger.LogError("Concurrency exception while updating employee. Id={Id}", id);
                if (!_context.Employees.Any(e => e.Id == id)) return NotFound();
                throw;
            }

            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteEmployee(int id)
        {
            _logger.LogInformation("DELETE /employees/{Id} requested.", id);

            var employee = await _context.Employees.FindAsync(id);
            if (employee == null)
            {
                _logger.LogWarning("Delete employee failed: not found. Id={Id}", id);
                return NotFound();
            }

            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Employee deleted. Id={Id}", id);
            return NoContent();
        }
    }
}
