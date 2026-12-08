using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using AkademikAPI.Data;
using AkademikAPI.Models;
using AkademikAPI.Controllers;

namespace AkademikAPI.Tests;
public class AuthControllerTest : IDisposable{
	private readonly AkademikDbContext _context;
	private readonly AuthController _controller;
	// Wzorzec współdzielonego kontekstu dla pojedynczego testu, zamiast tworzyć dla paru testów każdego połączenia
	// z bazą od nowa i dodawania tych samych danych tzw. zasada DRY, wykonuje się to raz w konstruktorze,
	// a następnie czyści się w Dispose(). (Constructor & Dispose w xUnit).
	public AuthControllerTest(){ 
		var opcje = new DbContextOptionsBuilder<AkademikDbContext>().UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString()).Options;
		_context = new AkademikDbContext(opcje);
		_context.Users.Add(new Users { Id = 1, FirstName = "Dominik", LastName = "Marek", Email = "dmarek@student.agh.edu.pl", PasswordHash = "", Role = UserRole.Student });
		_context.Students.Add(new Student { Id = 1, UserId = 1, FieldOfStudy = "Informatyka Techniczna", RoomId = 1, StudentNumber = "123123", YearOfStudy = 2 });
		_context.SaveChangesAsync();
		_controller = new AuthController(_context);
	}
	public void Dispose()
	{
		_context.Dispose();
	}
	[Fact]
	public async Task poprawneLogowanie(){
		var wynik = await _controller.Login(new LoginRequest{ StudentNumber = "123123"});
		Assert.IsType<OkObjectResult>(wynik); // 200
	}
	[Fact]
	public async Task pobranieNieistniejacegoIndeksu(){
		var wynik = await _controller.Login(new LoginRequest { StudentNumber = "999999" });
		Assert.IsType<UnauthorizedObjectResult>(wynik); // 401
	}

	[Fact]
	public async Task LogowanieZPustymIndeksem()
	{
		var wynik = await _controller.Login(new LoginRequest { StudentNumber = "" });
		Assert.IsType<BadRequestObjectResult>(wynik); // 400
	}

	[Fact]
	public async Task PobranieNieistniejacegoStudenta() {
		var wynik = await _controller.GetStudent(999);
		Assert.IsType<NotFoundObjectResult>(wynik); // 404
	}

}