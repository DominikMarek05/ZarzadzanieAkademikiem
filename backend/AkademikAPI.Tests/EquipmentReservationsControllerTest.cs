using AkademikAPI.Controllers;
using AkademikAPI.Data;
using AkademikAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AkademikAPI.Tests;

public class EquipmentReservationsControllerTest : IDisposable
{
	private readonly AkademikDbContext _context;
	private readonly EquipmentReservationsController _controller;
	public EquipmentReservationsControllerTest(){
		var opcje = new DbContextOptionsBuilder<AkademikDbContext>().UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString()).ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options;
		_context = new AkademikDbContext(opcje);
		_context.Equipment.Add(new Equipment { Id = 1, DormitoryId = 1, Floor = 2, Type = "Washing Machine", EquipmentNumber = "PR-02", Status = "Available" });
		_context.Equipment.Add(new Equipment { Id = 2, DormitoryId = 1, Floor = 1, Type = "Dryer", EquipmentNumber = "SU-01", Status = "Maintenance" });
		_context.SaveChanges();
		_controller = new EquipmentReservationsController(_context);
	}
	public void Dispose(){
		_context.Dispose();
	}

	[Fact]
	public async Task sprawdzDostepnoscUrzadzen(){
		var wynik = await _controller.GetAvailability(DateTime.Today, 2, "Washing Machine");
		Assert.IsType<OkObjectResult>(wynik);
	}

	[Fact]
	public async Task rezerwacjaWolnegoObiektu(){
		EquipmentReservationRequest rezerwacja = new EquipmentReservationRequest { EquipmentId = 1, ReservationDate = new DateTime(2026, 12, 15), StartTime = "10:00", EndTime = "12:00", StudentId = 1 };
		var wynik = await _controller.Reserve(rezerwacja);
		Assert.IsType<OkObjectResult>(wynik);
		Assert.Equal(1, await _context.EquipmentReservations.CountAsync());
	}
	[Fact]
	public async Task sprawdzanieKolizjiTerminow(){
		EquipmentReservationRequest rezerwacja1 = new EquipmentReservationRequest { EquipmentId = 1, ReservationDate = new DateTime(2026, 12, 15), StartTime = "10:00", EndTime = "12:00", StudentId = 1 };
		EquipmentReservationRequest rezerwacja2 = new EquipmentReservationRequest { EquipmentId = 1, ReservationDate = new DateTime(2026, 12, 15), StartTime = "10:00", EndTime = "12:00", StudentId = 2 };
		var wynik1 = await _controller.Reserve(rezerwacja1);
		var wynik2 = await _controller.Reserve(rezerwacja2);
		Assert.IsType<ConflictObjectResult>(wynik2);
		Assert.Equal(1, await _context.EquipmentReservations.CountAsync());
	}

	[Fact]
	public async Task probaRezerwacjiNiesprawnegoObiektu(){
		EquipmentReservationRequest rezerwacja = new EquipmentReservationRequest { EquipmentId = 2, ReservationDate = new DateTime(2026, 12, 15), StartTime = "10:00", EndTime = "12:00", StudentId = 1 };
		var wynik = await _controller.Reserve(rezerwacja);
		Assert.IsType<ConflictObjectResult>(wynik);
	}
}
