
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WebApi.Controllers;
using WebApi.Data;
using WebApi.DTO;
using WebApi.Models;
using Xunit;

namespace WebApi.Tests.ControllerTests
{
    public class EmployeesControllerTests
    {
        private static AppDbContext CreateContext()
        {
            var dbName = "EmployeesTests_" + Guid.NewGuid().ToString("N");
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .EnableSensitiveDataLogging()
                .Options;

            var ctx = new AppDbContext(options);
            return ctx;
        }

        private static EmployeesController CreateController(AppDbContext ctx)
        {
            var logger = NullLogger<EmployeesController>.Instance;
            return new EmployeesController(ctx, logger);
        }

        private static async Task SeedBasicAsync(AppDbContext ctx)
        {
            var dep1 = new Department { Name = "Відділ розробки" };
            var dep2 = new Department { Name = "Бухгалтерія" };

            await ctx.Departments.AddRangeAsync(dep1, dep2);

            var e1 = new Employee
            {
                FirstName = "Іван",
                SecondName = "Петренко",
                ThirdName = "Сергійович",
                Position = "Junior Developer",
                Department = dep1
            };

            var e2 = new Employee
            {
                FirstName = "Марія",
                SecondName = "Іваненко",
                ThirdName = null,
                Position = "Accountant",
                Department = dep2
            };

            await ctx.Employees.AddRangeAsync(e1, e2);
            await ctx.SaveChangesAsync();
        }

        [Fact]
        public async Task GetEmployees_ReturnsOk_WithList()
        {
            using var ctx = CreateContext();
            await SeedBasicAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetEmployees();

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var list = Assert.IsAssignableFrom<IEnumerable<EmployeeReadDTO>>(ok.Value);
            Assert.Equal(2, list.Count());
            Assert.Contains(list, e => e.SecondName == "Петренко" && e.DepartmentName == "Відділ розробки");
            Assert.Contains(list, e => e.SecondName == "Іваненко" && e.DepartmentName == "Бухгалтерія");
        }

        [Fact]
        public async Task GetEmployee_ReturnsNotFound_WhenMissing()
        {
            using var ctx = CreateContext();
            await SeedBasicAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetEmployee(999);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result.Result);
        }

        [Fact]
        public async Task GetEmployee_ReturnsOk_WithDto()
        {
            using var ctx = CreateContext();
            await SeedBasicAsync(ctx);
            var id = await ctx.Employees.Select(e => e.Id).FirstAsync();
            var sut = CreateController(ctx);

            var result = await sut.GetEmployee(id);

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var dto = Assert.IsType<EmployeeReadDTO>(ok.Value);
            Assert.Equal(id, dto.Id);
            Assert.False(string.IsNullOrWhiteSpace(dto.DepartmentName));
        }

        [Fact]
        public async Task CreateEmployee_ReturnsCreated_AndPersists()
        {
            using var ctx = CreateContext();
            var dep = new Department { Name = "HR" };
            await ctx.Departments.AddAsync(dep);
            await ctx.SaveChangesAsync();

            var sut = CreateController(ctx);

            var createDto = new EmployeeCreateDTO
            {
                FirstName = "Олег",
                SecondName = "Сидоренко",
                ThirdName = "Петрович",
                Position = "HR Manager",
                DepartmentId = dep.Id
            };

            var action = await sut.CreateEmployee(createDto);

            var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(action.Result);
            Assert.Equal(nameof(EmployeesController.GetEmployee), created.ActionName);
            var dto = Assert.IsType<EmployeeReadDTO>(created.Value);
            Assert.True(dto.Id > 0);
            Assert.Equal("Олег", dto.FirstName);
            Assert.Equal(dep.Id, dto.DepartmentId);

            var inDb = await ctx.Employees.Include(e => e.Department).FirstOrDefaultAsync(e => e.Id == dto.Id);
            Assert.NotNull(inDb);
            Assert.Equal("HR", inDb!.Department!.Name);
        }

        [Fact]
        public async Task UpdateEmployee_ReturnsNotFound_WhenEmployeeDoesNotExist()
        {
            using var ctx = CreateContext();
            var sut = CreateController(ctx);

            var dto = new EmployeeCreateDTO
            {
                FirstName = "Немає",
                SecondName = "Користувача",
                ThirdName = null,
                Position = "X",
                DepartmentId = null
            };

            var result = await sut.UpdateEmployee(555, dto);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
        }

        [Fact]
        public async Task UpdateEmployee_UpdatesFields_AndReturnsNoContent()
        {
            using var ctx = CreateContext();
            await SeedBasicAsync(ctx);

            var emp = await ctx.Employees.FirstAsync();
            var newDep = new Department { Name = "Аналітика" };
            await ctx.Departments.AddAsync(newDep);
            await ctx.SaveChangesAsync();

            var sut = CreateController(ctx);

            var dto = new EmployeeCreateDTO
            {
                FirstName = "Іван-Оновлений",
                SecondName = emp.SecondName,
                ThirdName = emp.ThirdName,
                Position = "Middle Developer",
                DepartmentId = newDep.Id
            };

            var result = await sut.UpdateEmployee(emp.Id, dto);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);

            var updated = await ctx.Employees.Include(e => e.Department).FirstAsync(e => e.Id == emp.Id);
            Assert.Equal("Іван-Оновлений", updated.FirstName);
            Assert.Equal("Middle Developer", updated.Position);
            Assert.Equal("Аналітика", updated.Department!.Name);
        }

        [Fact]
        public async Task DeleteEmployee_ReturnsNotFound_WhenMissing()
        {
            using var ctx = CreateContext();
            await SeedBasicAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.DeleteEmployee(123456);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
        }

        [Fact]
        public async Task DeleteEmployee_RemovesEntity_AndReturnsNoContent()
        {
            using var ctx = CreateContext();
            await SeedBasicAsync(ctx);

            var id = await ctx.Employees.Select(e => e.Id).FirstAsync();
            var sut = CreateController(ctx);

            var result = await sut.DeleteEmployee(id);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);
            Assert.False(await ctx.Employees.AnyAsync(e => e.Id == id));
        }
    }
}
