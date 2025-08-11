using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WebApi.Controllers;
using WebApi.Data;
using WebApi.DTO;
using WebApi.Models;
using Xunit;

namespace WebApi.Tests.ControllerTests
{
    public class DepartmentsControllerTests
    {
        private static AppDbContext CreateContext()
        {
            var dbName = "DepartmentsTests_" + Guid.NewGuid().ToString("N");
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .EnableSensitiveDataLogging()
                .Options;

            return new AppDbContext(options);
        }

        private static DepartmentsController CreateController(AppDbContext ctx)
        {
            var logger = NullLogger<DepartmentsController>.Instance;
            return new DepartmentsController(ctx, logger);
        }

        private static async Task SeedDepartmentsAsync(AppDbContext ctx)
        {
            var dep1 = new Department { Name = "Відділ розробки" };
            var dep2 = new Department { Name = "Бухгалтерія" };

            await ctx.Departments.AddRangeAsync(dep1, dep2);

            await ctx.Employees.AddRangeAsync(
                new Employee { FirstName = "Іван", SecondName = "Петренко", Position = "Dev", Department = dep1 },
                new Employee { FirstName = "Марія", SecondName = "Іваненко", Position = "Accountant", Department = dep2 }
            );

            await ctx.SaveChangesAsync();
        }

        [Fact]
        public async Task GetDepartments_ReturnsOk_WithList()
        {
            using var ctx = CreateContext();
            await SeedDepartmentsAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetDepartments();

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var list = Assert.IsAssignableFrom<IEnumerable<DepartmentReadDTO>>(ok.Value);
            Assert.Equal(2, list.Count());
            Assert.Contains(list, d => d.Name == "Відділ розробки" && d.EmployeesCount == 1);
            Assert.Contains(list, d => d.Name == "Бухгалтерія" && d.EmployeesCount == 1);
        }

        [Fact]
        public async Task GetDepartment_ReturnsNotFound_WhenMissing()
        {
            using var ctx = CreateContext();
            await SeedDepartmentsAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetDepartment(999);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result.Result);
        }

        [Fact]
        public async Task GetDepartment_ReturnsOk_WithDto()
        {
            using var ctx = CreateContext();
            await SeedDepartmentsAsync(ctx);
            var id = await ctx.Departments.Select(d => d.Id).FirstAsync();
            var sut = CreateController(ctx);

            var result = await sut.GetDepartment(id);

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var dto = Assert.IsType<DepartmentReadDTO>(ok.Value);
            Assert.Equal(id, dto.Id);
            Assert.False(string.IsNullOrWhiteSpace(dto.Name));
            Assert.True(dto.EmployeesCount >= 0);
        }

        [Fact]
        public async Task CreateDepartment_ReturnsCreated_AndPersists()
        {
            using var ctx = CreateContext();
            var sut = CreateController(ctx);

            var createDto = new DepartmentCreateDTO { Name = "HR" };

            var action = await sut.CreateDepartment(createDto);

            var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(action.Result);
            Assert.Equal(nameof(DepartmentsController.GetDepartment), created.ActionName);
            var dto = Assert.IsType<DepartmentReadDTO>(created.Value);
            Assert.True(dto.Id > 0);
            Assert.Equal("HR", dto.Name);
            Assert.Equal(0, dto.EmployeesCount);

            var inDb = await ctx.Departments.FindAsync(dto.Id);
            Assert.NotNull(inDb);
        }

        [Fact]
        public async Task CreateDepartment_ReturnsConflict_WhenNameExists()
        {
            using var ctx = CreateContext();
            await ctx.Departments.AddAsync(new Department { Name = "HR" });
            await ctx.SaveChangesAsync();
            var sut = CreateController(ctx);

            var createDto = new DepartmentCreateDTO { Name = "HR" };

            var result = await sut.CreateDepartment(createDto);

            var conflict = Assert.IsType<Microsoft.AspNetCore.Mvc.ConflictObjectResult>(result.Result);
            Assert.Contains("unique", conflict.Value!.ToString()!, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task UpdateDepartment_ReturnsNotFound_WhenMissing()
        {
            using var ctx = CreateContext();
            var sut = CreateController(ctx);

            var dto = new DepartmentCreateDTO { Name = "NewName" };

            var result = await sut.UpdateDepartment(555, dto);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
        }

        [Fact]
        public async Task UpdateDepartment_ReturnsConflict_WhenNameTaken()
        {
            using var ctx = CreateContext();
            var dep1 = new Department { Name = "Dev" };
            var dep2 = new Department { Name = "Accounting" };
            await ctx.Departments.AddRangeAsync(dep1, dep2);
            await ctx.SaveChangesAsync();
            var sut = CreateController(ctx);

            var dto = new DepartmentCreateDTO { Name = "Accounting" };

            var result = await sut.UpdateDepartment(dep1.Id, dto);

            var conflict = Assert.IsType<Microsoft.AspNetCore.Mvc.ConflictObjectResult>(result);
            Assert.Contains("unique", conflict.Value!.ToString()!, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task UpdateDepartment_ChangesName_AndReturnsNoContent()
        {
            using var ctx = CreateContext();
            var dep = new Department { Name = "OldName" };
            await ctx.Departments.AddAsync(dep);
            await ctx.SaveChangesAsync();
            var sut = CreateController(ctx);

            var dto = new DepartmentCreateDTO { Name = "NewName" };

            var result = await sut.UpdateDepartment(dep.Id, dto);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);

            var updated = await ctx.Departments.FindAsync(dep.Id);
            Assert.Equal("NewName", updated!.Name);
        }

        [Fact]
        public async Task DeleteDepartment_ReturnsNotFound_WhenMissing()
        {
            using var ctx = CreateContext();
            await SeedDepartmentsAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.DeleteDepartment(123456);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
        }
        
        [Fact]
        public async Task DeleteDepartment_RemovesEntity_AndReturnsNoContent()
        {
            using var ctx = CreateContext();
            await SeedDepartmentsAsync(ctx);
            var id = await ctx.Departments.Select(d => d.Id).FirstAsync();
            var sut = CreateController(ctx);

            var result = await sut.DeleteDepartment(id);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);
            Assert.False(await ctx.Departments.AnyAsync(d => d.Id == id));
        }
    }
}
