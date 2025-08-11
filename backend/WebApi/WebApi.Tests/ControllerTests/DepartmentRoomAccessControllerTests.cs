using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WebApi.Controllers;
using WebApi.Data;
using WebApi.DTO;
using WebApi.Models;
using Xunit;

namespace WebApi.Tests.ControllerTests
{
    public class DepartmentRoomAccessControllerTests
    {
        private static AppDbContext CreateContext()
        {
            var dbName = "DRA_Tests_" + Guid.NewGuid().ToString("N");
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .EnableSensitiveDataLogging()
                .Options;
            return new AppDbContext(options);
        }

        private static DepartmentRoomAccessController CreateController(AppDbContext ctx)
        {
            var logger = NullLogger<DepartmentRoomAccessController>.Instance;
            return new DepartmentRoomAccessController(ctx, logger);
        }

        private static async Task<(Department dep1, Department dep2, Room r1, Room r2)> SeedBaseAsync(AppDbContext ctx)
        {
            var dep1 = new Department { Name = "Розробка" };
            var dep2 = new Department { Name = "Бухгалтерія" };
            var r1 = new Room { Name = "Main Gate", IsMainGate = true };
            var r2 = new Room { Name = "Server", IsMainGate = false };

            await ctx.Departments.AddRangeAsync(dep1, dep2);
            await ctx.Rooms.AddRangeAsync(r1, r2);
            await ctx.SaveChangesAsync();

            return (dep1, dep2, r1, r2);
        }

        private static async Task SeedRulesAsync(AppDbContext ctx)
        {
            var (dep1, dep2, r1, r2) = await SeedBaseAsync(ctx);

            await ctx.DepartmentRoomAccess.AddRangeAsync(
                new DepartmentRoomAccess { DepartmentId = dep1.Id, RoomId = r1.Id, Allowed = true },
                new DepartmentRoomAccess { DepartmentId = dep1.Id, RoomId = r2.Id, Allowed = false },
                new DepartmentRoomAccess { DepartmentId = dep2.Id, RoomId = r2.Id, Allowed = true }
            );

            await ctx.SaveChangesAsync();
        }


        [Fact]
        public async Task GetAll_ReturnsEmpty_WhenNoRules()
        {
            using var ctx = CreateContext();
            await SeedBaseAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetAll();

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var list = Assert.IsAssignableFrom<IEnumerable<DepartmentRoomAccessDTO>>(ok.Value);
            Assert.Empty(list);
        }

        [Fact]
        public async Task GetAll_ReturnsOk_WithNamesAndFlags()
        {
            using var ctx = CreateContext();
            await SeedRulesAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetAll();

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var list = Assert.IsAssignableFrom<IEnumerable<DepartmentRoomAccessDTO>>(ok.Value).ToList();

            Assert.Equal(3, list.Count);

            var devMain = list.Single(x => x.DepartmentName == "Розробка" && x.RoomName == "Main Gate");
            Assert.True(devMain.Allowed);

            var devServer = list.Single(x => x.DepartmentName == "Розробка" && x.RoomName == "Server");
            Assert.False(devServer.Allowed);

            var accServer = list.Single(x => x.DepartmentName == "Бухгалтерія" && x.RoomName == "Server");
            Assert.True(accServer.Allowed);
        }


        [Fact]
        public async Task GetByDepartment_NotFound_WhenDepartmentMissing()
        {
            using var ctx = CreateContext();
            await SeedRulesAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetByDepartment(999999);

            var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result.Result);
            Assert.Contains("Department not found", notFound.Value!.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task GetByDepartment_ReturnsOk_Filtered_WithRoomNames()
        {
            using var ctx = CreateContext();
            await SeedRulesAsync(ctx);
            var depId = await ctx.Departments.Where(d => d.Name == "Розробка").Select(d => d.Id).FirstAsync();
            var sut = CreateController(ctx);

            var result = await sut.GetByDepartment(depId);

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var list = Assert.IsAssignableFrom<IEnumerable<DepartmentRoomAccessDTO>>(ok.Value).ToList();

            Assert.All(list, x => Assert.Equal(depId, x.DepartmentId));
            Assert.All(list, x => Assert.Equal("Розробка", x.DepartmentName));
            Assert.Contains(list, x => x.RoomName == "Main Gate" && x.Allowed);
            Assert.Contains(list, x => x.RoomName == "Server" && !x.Allowed);
        }


        [Fact]
        public async Task GetByRoom_NotFound_WhenRoomMissing()
        {
            using var ctx = CreateContext();
            await SeedRulesAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetByRoom(888888);

            var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result.Result);
            Assert.Contains("Room not found", notFound.Value!.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task GetByRoom_ReturnsOk_Filtered_WithDepartmentNames()
        {
            using var ctx = CreateContext();
            await SeedRulesAsync(ctx);
            var roomId = await ctx.Rooms.Where(r => r.Name == "Server").Select(r => r.Id).FirstAsync();
            var sut = CreateController(ctx);

            var result = await sut.GetByRoom(roomId);

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var list = Assert.IsAssignableFrom<IEnumerable<DepartmentRoomAccessDTO>>(ok.Value).ToList();

            Assert.All(list, x => Assert.Equal(roomId, x.RoomId));
            Assert.All(list, x => Assert.Equal("Server", x.RoomName));
            Assert.Contains(list, x => x.DepartmentName == "Розробка" && !x.Allowed);
            Assert.Contains(list, x => x.DepartmentName == "Бухгалтерія" && x.Allowed);
        }


        
        [Fact]
        public async Task GetOne_NotFound_WhenRuleMissing()
        {
            using var ctx = CreateContext();
            await SeedRulesAsync(ctx);
            var (dep1, _, r1, _) = await SeedBaseAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.GetOne(dep1.Id, r1.Id);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result.Result);
        }

        [Fact]
        public async Task GetOne_ReturnsOk_WithNames_AndAllowed()
        {
            using var ctx = CreateContext();
            await SeedRulesAsync(ctx);
            var devId = await ctx.Departments.Where(d => d.Name == "Розробка").Select(d => d.Id).FirstAsync();
            var mainId = await ctx.Rooms.Where(r => r.Name == "Main Gate").Select(r => r.Id).FirstAsync();
            var sut = CreateController(ctx);

            var result = await sut.GetOne(devId, mainId);

            var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
            var dto = Assert.IsType<DepartmentRoomAccessDTO>(ok.Value);
            Assert.Equal(devId, dto.DepartmentId);
            Assert.Equal(mainId, dto.RoomId);
            Assert.Equal("Розробка", dto.DepartmentName);
            Assert.Equal("Main Gate", dto.RoomName);
            Assert.True(dto.Allowed);
        }


        [Fact]
        public async Task Create_BadRequest_WhenInvalidForeignKeys()
        {
            using var ctx = CreateContext();
            await SeedBaseAsync(ctx);
            var sut = CreateController(ctx);

            var dto = new DepartmentRoomAccessDTO
            {
                DepartmentId = 111,
                RoomId = 222,      
                Allowed = true
            };

            var result = await sut.Create(dto);

            var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result.Result);
            Assert.Contains("Invalid departmentId or roomId", bad.Value!.ToString()!, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Create_Conflict_WhenRuleAlreadyExists()
        {
            using var ctx = CreateContext();
            await SeedRulesAsync(ctx);
            var devId = await ctx.Departments.Where(d => d.Name == "Розробка").Select(d => d.Id).FirstAsync();
            var mainId = await ctx.Rooms.Where(r => r.Name == "Main Gate").Select(r => r.Id).FirstAsync();
            var sut = CreateController(ctx);

            var dto = new DepartmentRoomAccessDTO { DepartmentId = devId, RoomId = mainId, Allowed = true };

            var result = await sut.Create(dto);

            var conflict = Assert.IsType<Microsoft.AspNetCore.Mvc.ConflictObjectResult>(result.Result);
            Assert.Contains("already exists", conflict.Value!.ToString()!, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Create_Created_AndPersists_WithJoinedNames()
        {
            using var ctx = CreateContext();
            var (dep1, _, _, r2) = await SeedBaseAsync(ctx);
            var sut = CreateController(ctx);

            var dto = new DepartmentRoomAccessDTO
            {
                DepartmentId = dep1.Id,
                RoomId = r2.Id,
                Allowed = false
            };

            var action = await sut.Create(dto);

            var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(action.Result);
            Assert.Equal(nameof(DepartmentRoomAccessController.GetOne), created.ActionName);
            var outDto = Assert.IsType<DepartmentRoomAccessDTO>(created.Value);

            Assert.Equal(dep1.Id, outDto.DepartmentId);
            Assert.Equal(r2.Id, outDto.RoomId);
            Assert.False(outDto.Allowed);
            Assert.Equal("Розробка", outDto.DepartmentName);
            Assert.Equal("Server", outDto.RoomName);

            var exists = await ctx.DepartmentRoomAccess.AnyAsync(x => x.DepartmentId == dep1.Id && x.RoomId == r2.Id);
            Assert.True(exists);
        }

        [Fact]
        public async Task Update_NotFound_WhenRuleMissing()
        {
            using var ctx = CreateContext();
            await SeedBaseAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.Update(1, 1, allowed: true);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
        }

        [Fact]
        public async Task Update_ChangesAllowed_AndReturnsNoContent()
        {
            using var ctx = CreateContext();
            await SeedRulesAsync(ctx);
            var devId = await ctx.Departments.Where(d => d.Name == "Розробка").Select(d => d.Id).FirstAsync();
            var serverId = await ctx.Rooms.Where(r => r.Name == "Server").Select(r => r.Id).FirstAsync();
            var sut = CreateController(ctx);

            var before = await ctx.DepartmentRoomAccess.FirstAsync(x => x.DepartmentId == devId && x.RoomId == serverId);
            Assert.False(before.Allowed);

            var result = await sut.Update(devId, serverId, allowed: true);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);

            var after = await ctx.DepartmentRoomAccess.FirstAsync(x => x.DepartmentId == devId && x.RoomId == serverId);
            Assert.True(after.Allowed);
        }


        [Fact]
        public async Task Delete_NotFound_WhenRuleMissing()
        {
            using var ctx = CreateContext();
            await SeedRulesAsync(ctx);
            var sut = CreateController(ctx);

            var result = await sut.Delete(123, 456);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
        }

        [Fact]
        public async Task Delete_RemovesEntity_AndReturnsNoContent()
        {
            using var ctx = CreateContext();
            await SeedRulesAsync(ctx);
            var devId = await ctx.Departments.Where(d => d.Name == "Розробка").Select(d => d.Id).FirstAsync();
            var mainId = await ctx.Rooms.Where(r => r.Name == "Main Gate").Select(r => r.Id).FirstAsync();
            var sut = CreateController(ctx);

            var result = await sut.Delete(devId, mainId);

            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);
            Assert.False(await ctx.DepartmentRoomAccess.AnyAsync(x => x.DepartmentId == devId && x.RoomId == mainId));
        }
    }
}
