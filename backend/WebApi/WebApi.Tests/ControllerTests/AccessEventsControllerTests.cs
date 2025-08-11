using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WebApi.Controllers;
using WebApi.Data;
using WebApi.DTO;
using WebApi.Models;
using Xunit;

namespace WebApi.Tests.ControllerTests
{
    public class AccessEventsControllerTests
    {

        private static AppDbContext CreateContext()
        {
            var dbName = "AccessEventsTests_" + Guid.NewGuid().ToString("N");
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .EnableSensitiveDataLogging()
                .Options;
            return new AppDbContext(options);
        }

        private static AccessEventsController CreateController(AppDbContext ctx)
        {
            var logger = NullLogger<AccessEventsController>.Instance;
            return new AccessEventsController(ctx, logger);
        }


        private static async Task<(Department dev, Department acc, Room main, Room server, Employee eDev, Employee eNoDept, Employee eAcc)>
            SeedBaseAsync(AppDbContext ctx)
        {
            var dev = new Department { Name = "Розробка" };
            var acc = new Department { Name = "Бухгалтерія" };
            await ctx.Departments.AddRangeAsync(dev, acc);

            var main = new Room { Name = "Main Gate", IsMainGate = true };
            var server = new Room { Name = "Server", IsMainGate = false };
            await ctx.Rooms.AddRangeAsync(main, server);

            var eDev = new Employee
            {
                FirstName = "Іван",
                SecondName = "Петренко",
                ThirdName = "Сергійович",
                Position = "Developer",
                Department = dev
            };
            var eNoDept = new Employee
            {
                FirstName = "Олег",
                SecondName = "Сидоренко",
                ThirdName = null,
                Position = "Intern",
                DepartmentId = null
            };
            var eAcc = new Employee
            {
                FirstName = "Марія",
                SecondName = "Іваненко",
                ThirdName = null,
                Position = "Accountant",
                Department = acc
            };
            await ctx.Employees.AddRangeAsync(eDev, eNoDept, eAcc);

            await ctx.SaveChangesAsync();
            return (dev, acc, main, server, eDev, eNoDept, eAcc);
        }


        private static async Task SeedRulesAsync(AppDbContext ctx, Department dev, Department acc, Room main, Room server)
        {
            await ctx.DepartmentRoomAccess.AddRangeAsync(
                new DepartmentRoomAccess { DepartmentId = dev.Id, RoomId = main.Id, Allowed = true },
                new DepartmentRoomAccess { DepartmentId = dev.Id, RoomId = server.Id, Allowed = false },
                new DepartmentRoomAccess { DepartmentId = acc.Id, RoomId = server.Id, Allowed = true } 
            );
            await ctx.SaveChangesAsync();
        }

        private static async Task<(AccessEvent a1, AccessEvent a2, AccessEvent a3)> SeedEventsAsync(
            AppDbContext ctx, Employee emp, Room room, DateTime baseTimeUtc)
        {
            var a1 = new AccessEvent
            {
                EmployeeId = emp.Id,
                RoomId = room.Id,
                Direction = AccessDirection.In,
                Status = AccessStatus.Allowed,
                Reason = "OK",
                EventTime = baseTimeUtc.AddMinutes(10)
            };
            var a2 = new AccessEvent
            {
                EmployeeId = emp.Id,
                RoomId = room.Id,
                Direction = AccessDirection.In,
                Status = AccessStatus.Denied,
                Reason = "X",
                EventTime = baseTimeUtc.AddMinutes(20)
            };
            var a3 = new AccessEvent
            {
                EmployeeId = emp.Id,
                RoomId = room.Id,
                Direction = AccessDirection.In,
                Status = AccessStatus.Allowed,
                Reason = "OK",
                EventTime = baseTimeUtc.AddMinutes(30)
            };
            await ctx.AccessEvents.AddRangeAsync(a1, a2, a3);
            await ctx.SaveChangesAsync();
            return (a1, a2, a3);
        }


        [Fact]
        public async Task Get_ReturnsOk_WithFilters_AndPaging()
        {
            using var ctx = CreateContext();
            var (_, _, main, _, eDev, _, _) = await SeedBaseAsync(ctx);
            var t0 = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
            var (_, _, a3) = await SeedEventsAsync(ctx, eDev, main, t0); 

            var sut = CreateController(ctx);

            var result = await sut.Get(
                employeeId: eDev.Id,
                roomId: main.Id,
                status: null,
                direction: AccessDirection.In,
                dateFrom: t0.AddMinutes(20),
                dateTo: t0.AddMinutes(30),
                page: 1,
                pageSize: 1
            );

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var list = Assert.IsAssignableFrom<IEnumerable<AccessEventReadDTO>>(ok.Value).ToList();

            Assert.Single(list);
            Assert.Equal(a3.EventTime, list[0].EventTime);
            Assert.Equal(eDev.Id, list[0].EmployeeId);
            Assert.Equal(main.Id, list[0].RoomId);
        }


        [Fact]
        public async Task GetOne_NotFound_WhenMissing()
        {
            using var ctx = CreateContext();
            await SeedBaseAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetOne(999999);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result.Result);
        }

        [Fact]
        public async Task GetOne_ReturnsOk_WithNames()
        {
            using var ctx = CreateContext();
            var (_, _, main, _, eDev, _, _) = await SeedBaseAsync(ctx);

            var ev = new AccessEvent
            {
                EmployeeId = eDev.Id,
                RoomId = main.Id,
                Direction = AccessDirection.In,
                Status = AccessStatus.Allowed,
                Reason = "OK",
                EventTime = DateTime.UtcNow
            };
            ctx.AccessEvents.Add(ev);
            await ctx.SaveChangesAsync();

            var sut = CreateController(ctx);
            var result = await sut.GetOne(ev.Id);

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var dto = Assert.IsType<AccessEventReadDTO>(ok.Value);

            Assert.Equal(ev.Id, dto.Id);
            Assert.Equal($"{eDev.SecondName} {eDev.FirstName}", dto.EmployeeName);
            Assert.Equal(main.Name, dto.RoomName);
        }


        [Fact]
        public async Task Create_BadRequest_WhenEmployeeMissing()
        {
            using var ctx = CreateContext();
            var (_, _, main, _, _, _, _) = await SeedBaseAsync(ctx);
            var sut = CreateController(ctx);

            var dto = new AccessEventCreateDTO
            {
                EmployeeId = 12345,
                RoomId = main.Id,
                Direction = AccessDirection.In,
                EventTime = null
            };

            var result = await sut.Create(dto);

            var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result.Result);
            Assert.Contains("Employee not found", bad.Value!.ToString()!, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Create_BadRequest_WhenRoomMissing()
        {
            using var ctx = CreateContext();
            var (_, _, _, _, eDev, _, _) = await SeedBaseAsync(ctx);
            var sut = CreateController(ctx);

            var dto = new AccessEventCreateDTO
            {
                EmployeeId = eDev.Id,
                RoomId = 77777, 
                Direction = AccessDirection.In
            };

            var result = await sut.Create(dto);

            var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result.Result);
            Assert.Contains("Room not found", bad.Value!.ToString()!, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Create_Allows_WhenDirectionOut()
        {
            using var ctx = CreateContext();
            var (_, _, main, _, eDev, _, _) = await SeedBaseAsync(ctx);
            var sut = CreateController(ctx);

            var dto = new AccessEventCreateDTO
            {
                EmployeeId = eDev.Id,
                RoomId = main.Id,
                Direction = AccessDirection.Out
            };

            var action = await sut.Create(dto);

            var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(action.Result);
            var read = Assert.IsType<AccessEventReadDTO>(created.Value);
            Assert.Equal(AccessStatus.Allowed, read.Status);
            Assert.Equal("OK", read.Reason);
        }

        [Fact]
        public async Task Create_Denied_WhenNoDepartment()
        {
            using var ctx = CreateContext();
            var (_, _, main, _, _, eNoDept, _) = await SeedBaseAsync(ctx);
            var sut = CreateController(ctx);

            var dto = new AccessEventCreateDTO
            {
                EmployeeId = eNoDept.Id,
                RoomId = main.Id,
                Direction = AccessDirection.In
            };

            var action = await sut.Create(dto);

            var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(action.Result);
            var read = Assert.IsType<AccessEventReadDTO>(created.Value);
            Assert.Equal(AccessStatus.Denied, read.Status);
            Assert.Equal("NO_POLICY", read.Reason);
        }

        [Fact]
        public async Task Create_Denied_WhenDepartmentPolicyFalse()
        {
            using var ctx = CreateContext();
            var (dev, acc, main, server, eDev, _, _) = await SeedBaseAsync(ctx);
            await SeedRulesAsync(ctx, dev, acc, main, server);

            var sut = CreateController(ctx);

            var dto = new AccessEventCreateDTO
            {
                EmployeeId = eDev.Id,
                RoomId = server.Id,
                Direction = AccessDirection.In
            };

            var action = await sut.Create(dto);

            var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(action.Result);
            var read = Assert.IsType<AccessEventReadDTO>(created.Value);
            Assert.Equal(AccessStatus.Denied, read.Status);
            Assert.Equal("DEPARTMENT_POLICY", read.Reason);
        }

        [Fact]
        public async Task Create_Allowed_WhenDepartmentPolicyTrue()
        {
            using var ctx = CreateContext();
            var (dev, acc, main, server, eDev, _, _) = await SeedBaseAsync(ctx);
            await SeedRulesAsync(ctx, dev, acc, main, server);

            var sut = CreateController(ctx);

            var dto = new AccessEventCreateDTO
            {
                EmployeeId = eDev.Id,
                RoomId = main.Id,
                Direction = AccessDirection.In
            };

            var action = await sut.Create(dto);

            var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(action.Result);
            var read = Assert.IsType<AccessEventReadDTO>(created.Value);
            Assert.Equal(AccessStatus.Allowed, read.Status);
            Assert.Equal("OK", read.Reason);
            Assert.Equal($"{eDev.SecondName} {eDev.FirstName}", read.EmployeeName);
            Assert.Equal(main.Name, read.RoomName);
        }


        [Fact]
        public async Task Delete_NotFound_WhenMissing()
        {
            using var ctx = CreateContext();
            await SeedBaseAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.Delete(123456);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
        }

        [Fact]
        public async Task Delete_RemovesEntity_AndReturnsNoContent()
        {
            using var ctx = CreateContext();
            var (_, _, main, _, eDev, _, _) = await SeedBaseAsync(ctx);

            var ev = new AccessEvent
            {
                EmployeeId = eDev.Id,
                RoomId = main.Id,
                Direction = AccessDirection.In,
                Status = AccessStatus.Allowed,
                Reason = "OK",
                EventTime = DateTime.UtcNow
            };
            ctx.AccessEvents.Add(ev);
            await ctx.SaveChangesAsync();

            var sut = CreateController(ctx);

            var result = await sut.Delete(ev.Id);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);
            Assert.False(await ctx.AccessEvents.AnyAsync(x => x.Id == ev.Id));
        }
    }
}
