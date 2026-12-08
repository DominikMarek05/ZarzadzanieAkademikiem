using AkademikAPI.Controllers;
using AkademikAPI.Data;
using AkademikAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AkademikAPI.Tests;
public class FaultReportsControllerTest : IDisposable{
	private readonly AkademikDbContext _context;
	private readonly FaultReportsController _controller;
	public FaultReportsControllerTest()
	{
		var opcje = new DbContextOptionsBuilder<AkademikDbContext>().UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString()).Options;
		_context = new AkademikDbContext(opcje);
		_context.Students.Add(new Student { Id = 1, UserId = 1, FieldOfStudy = "Informatyka Techniczna", RoomId = 5, StudentNumber = "123123", YearOfStudy = 2 });
		_context.Students.Add(new Student { Id = 2, UserId = 2, FieldOfStudy = "Informatyka", RoomId = null, StudentNumber = "123321", YearOfStudy = 3 });
		_context.SaveChanges();
		_controller = new FaultReportsController(_context);
	}

	public void Dispose()
	{
		_context.Dispose();
	}
	[Fact]
	public async Task poprawneUtworzenieZgloszenia(){
		var wynik = await _controller.CreateReport(new CreateFaultReportRequest { StudentId = 1, Description = "Zepsute krzesło", LocationType = "Room", Photo = null, Title = "Tytuł", Location = "" });
		Assert.IsType<CreatedAtActionResult>(wynik);
		Assert.Equal(1, await _context.FaultReports.CountAsync());
	}

	[Fact]
	public async Task zgloszenieUsterkiBezPrzydzielonegoPokoju(){
		var wynik = await _controller.CreateReport(new CreateFaultReportRequest { StudentId = 2});
		Assert.IsType<ObjectResult>(wynik);	
	}

	[Fact]
	public async Task wyslanieZBrakiemOpisu(){
		var wynik = await _controller.CreateReport(new CreateFaultReportRequest{ StudentId = 1, Description=""});
		Assert.IsType<BadRequestObjectResult>(wynik);
	}

	[Fact]
	public async Task pobranieListyZgloszen(){
		_context.FaultReports.Add(new FaultReport{ StudentId = 1});
		await _context.SaveChangesAsync();
		var wynik = await _controller.GetMyReports(1);
		Assert.IsType<OkObjectResult>(wynik);
	}
}