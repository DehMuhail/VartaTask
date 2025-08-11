using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WebApi.Controllers;
using WebApi.Data;
using WebApi.DTO;
using WebApi.Models;
using Xunit;

namespace WebApi.Tests.ControllerTests
{
    public class RoomsControllerTests
    {
        private static AppDbContext CreateContext()
        {
            var dbName = "RoomsTests_" + Guid.NewGuid().ToString("N");
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .EnableSensitiveDataLogging()
                .Options;
            return new AppDbContext(options);
        }

        private static RoomsController CreateController(AppDbContext ctx)
        {
            var logger = NullLogger<RoomsController>.Instance;
            return new RoomsController(ctx, logger);
        }

        private static async Task SeedRoomsAsync(AppDbContext ctx)
        {
            var r1 = new Room { Name = "Main Gate", IsMainGate = true };
            var r2 = new Room { Name = "Server", IsMainGate = false };
            await ctx.Rooms.AddRangeAsync(r1, r2);

            var emp = new Employee
            {
                FirstName = "Іван",
                SecondName = "Петренко",
                Position = "Dev",
                DepartmentId = null
            };
            await ctx.Employees.AddAsync(emp);
            await ctx.SaveChangesAsync();

            await ctx.AccessEvents.AddRangeAsync(
                new AccessEvent
                {
                    EmployeeId = emp.Id,
                    RoomId = r1.Id,
                    Direction = AccessDirection.In,
                    Status = AccessStatus.Allowed,
                    EventTime = DateTime.UtcNow
                },
                new AccessEvent
                {
                    EmployeeId = emp.Id,
                    RoomId = r1.Id,
                    Direction = AccessDirection.Out,
                    Status = AccessStatus.Allowed,
                    EventTime = DateTime.UtcNow.AddMinutes(1)
                },
                new AccessEvent
                {
                    EmployeeId = emp.Id,
                    RoomId = r2.Id,
                    Direction = AccessDirection.In,
                    Status = AccessStatus.Denied,
                    EventTime = DateTime.UtcNow.AddMinutes(2)
                }
            );

            await ctx.SaveChangesAsync();
        }

        [Fact]
        public async Task GetRooms_ReturnsOk_WithList_AndCounts()
        {
            using var ctx = CreateContext();
            await SeedRoomsAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetRooms();

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var list = Assert.IsAssignableFrom<IEnumerable<RoomReadDTO>>(ok.Value);
            Assert.Equal(2, list.Count());

            var mainGate = list.Single(r => r.Name == "Main Gate");
            var server = list.Single(r => r.Name == "Server");

            Assert.True(mainGate.IsMainGate);
            Assert.Equal(2, mainGate.EventsCount); 
            Assert.False(server.IsMainGate);
            Assert.Equal(1, server.EventsCount);
        }

        [Fact]
        public async Task GetRoom_ReturnsNotFound_WhenMissing()
        {
            using var ctx = CreateContext();
            await SeedRoomsAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetRoom(999999);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result.Result);
        }

        [Fact]
        public async Task GetRoom_ReturnsOk_WithDto_AndCount()
        {
            using var ctx = CreateContext();
            await SeedRoomsAsync(ctx);
            var id = await ctx.Rooms.Where(r => r.Name == "Main Gate").Select(r => r.Id).FirstAsync();
            var sut = CreateController(ctx);

            var result = await sut.GetRoom(id);

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var dto = Assert.IsType<RoomReadDTO>(ok.Value);
            Assert.Equal(id, dto.Id);
            Assert.Equal("Main Gate", dto.Name);
            Assert.True(dto.IsMainGate);
            Assert.Equal(2, dto.EventsCount);
        }

        [Fact]
        public async Task CreateRoom_ReturnsCreated_AndPersists()
        {
            using var ctx = CreateContext();
            var sut = CreateController(ctx);

            var createDto = new RoomCreateDTO { Name = "HR Office", IsMainGate = false };

            var action = await sut.CreateRoom(createDto);

            var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(action.Result);
            Assert.Equal(nameof(RoomsController.GetRoom), created.ActionName);
            var dto = Assert.IsType<RoomReadDTO>(created.Value);
            Assert.True(dto.Id > 0);
            Assert.Equal("HR Office", dto.Name);
            Assert.False(dto.IsMainGate);
            Assert.Equal(0, dto.EventsCount);

            var inDb = await ctx.Rooms.FindAsync(dto.Id);
            Assert.NotNull(inDb);
            Assert.Equal("HR Office", inDb!.Name);
        }

        [Fact]
        public async Task CreateRoom_ReturnsConflict_WhenNameExists()
        {
            using var ctx = CreateContext();
            await ctx.Rooms.AddAsync(new Room { Name = "Conference", IsMainGate = false });
            await ctx.SaveChangesAsync();
            var sut = CreateController(ctx);

            var createDto = new RoomCreateDTO { Name = "Conference", IsMainGate = true };

            var result = await sut.CreateRoom(createDto);

            var conflict = Assert.IsType<Microsoft.AspNetCore.Mvc.ConflictObjectResult>(result.Result);
            Assert.Contains("unique", conflict.Value!.ToString()!, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task UpdateRoom_ReturnsNotFound_WhenMissing()
        {
            using var ctx = CreateContext();
            var sut = CreateController(ctx);

            var dto = new RoomCreateDTO { Name = "NewName", IsMainGate = true };

            var result = await sut.UpdateRoom(123456, dto);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
        }

        [Fact]
        public async Task UpdateRoom_ReturnsConflict_WhenNameTaken()
        {
            using var ctx = CreateContext();
            var r1 = new Room { Name = "A", IsMainGate = false };
            var r2 = new Room { Name = "B", IsMainGate = true };
            await ctx.Rooms.AddRangeAsync(r1, r2);
            await ctx.SaveChangesAsync();
            var sut = CreateController(ctx);

            var dto = new RoomCreateDTO { Name = "B", IsMainGate = false };

            var result = await sut.UpdateRoom(r1.Id, dto);

            var conflict = Assert.IsType<Microsoft.AspNetCore.Mvc.ConflictObjectResult>(result);
            Assert.Contains("unique", conflict.Value!.ToString()!, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task UpdateRoom_ChangesFields_AndReturnsNoContent()
        {
            using var ctx = CreateContext();
            var room = new Room { Name = "Old", IsMainGate = false };
            await ctx.Rooms.AddAsync(room);
            await ctx.SaveChangesAsync();
            var sut = CreateController(ctx);

            var dto = new RoomCreateDTO { Name = "New", IsMainGate = true };

            var result = await sut.UpdateRoom(room.Id, dto);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);

            var updated = await ctx.Rooms.FindAsync(room.Id);
            Assert.Equal("New", updated!.Name);
            Assert.True(updated.IsMainGate);
        }

        [Fact]
        public async Task DeleteRoom_ReturnsNotFound_WhenMissing()
        {
            using var ctx = CreateContext();
            await SeedRoomsAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.DeleteRoom(987654);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
        }

        [Fact]
        public async Task DeleteRoom_RemovesEntity_AndReturnsNoContent()
        {
            using var ctx = CreateContext();
            await SeedRoomsAsync(ctx);
            var id = await ctx.Rooms.Select(r => r.Id).FirstAsync();
            var sut = CreateController(ctx);

            var result = await sut.DeleteRoom(id);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);
            Assert.False(await ctx.Rooms.AnyAsync(r => r.Id == id));
        }
    }
}
