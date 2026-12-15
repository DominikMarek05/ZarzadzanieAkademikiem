using Microsoft.Playwright;
using Reqnroll;
using Npgsql;

namespace AkademikAPI.UatTests.StepDefinitions;

[Binding]
public class ZakwaterowanieSteps{

	private IPage _page;
	private string _indeks = "";
	private const string ConnectionString = "Host=localhost;Port=5432;Database=akademiki;Username=postgres;Password=admin123";

	public ZakwaterowanieSteps(IPage page){
		_page = page;
	}

	[AfterScenario]
	public async Task DisposeAsync(){
		if(!string.IsNullOrEmpty(_indeks)){
			await using var conn = new NpgsqlConnection(ConnectionString);
			await conn.OpenAsync();

			var sql = @"DELETE FROM accommodation_applications WHERE student_id IN (SELECT id FROM students WHERE student_number = @nr);
				DELETE FROM students WHERE student_number = @nr;
				DELETE FROM users WHERE email = 'jan.kowalski.' || @nr || '@gmail.com';";
			await using var cmd = new NpgsqlCommand(sql, conn);
			cmd.Parameters.AddWithValue("nr", _indeks);
			await cmd.ExecuteNonQueryAsync();
		}
	}

	[Given(@"Student z zaakceptowanym wnioskiem o przydzial miejsca.")]
	public async Task GivenKandydatSieRejestruje(){
			await _page.GotoAsync("http://localhost:5173/");
			await _page.GetByRole(AriaRole.Button, new() { Name = "Rejestracja" }).ClickAsync();
		}

	[When(@"Wybiera preferowany akademik oraz wolne lozko i pokoj.")]
	public async Task WhenWybieraPreferowanyAkademikOrazWolneLozkoIPokoj(){
		_indeks = "99" + Random.Shared.Next(1000, 9999);
		var unikalnyEmail = $"jan.kowalski.{_indeks}@gmail.com";

		await _page.GetByRole(AriaRole.Textbox, new() { Name = "Imię" }).FillAsync("Jan");
		await _page.GetByRole(AriaRole.Textbox, new() { Name = "Nazwisko" }).FillAsync("Kowalski");
		await _page.GetByRole(AriaRole.Textbox, new() { Name = "E-mail" }).FillAsync(unikalnyEmail);
		await _page.GetByRole(AriaRole.Textbox, new() { Name = "Numer indeksu (6 cyfr)" }).FillAsync(_indeks);
		await _page.GetByRole(AriaRole.Spinbutton, new() { Name = "Rok studiów" }).FillAsync("2");
		await _page.GetByRole(AriaRole.Textbox, new() { Name = "Kierunek studiów" }).FillAsync("Elektronika i telekomunikacja");

		await _page.GetByRole(AriaRole.Button, new() { Name = "Zarejestruj kandydata" }).ClickAsync();
		await _page.GetByText("Akademik Alfaul. Akademicka 1").ClickAsync();
		await _page.GetByRole(AriaRole.Button, new() { Name = "Pokój 3/A" }).ClickAsync();
	}

	[Then(@"Student otrzymuje podsumowanie przydzialu wraz z informacjami kwaterunkowymi.")]
	public async Task ThenPrzejscieDoPaneluUzytkownika(){
		await _page.WaitForTimeoutAsync(800);
		var tekstStrony = await _page.InnerTextAsync("body");

		// Weryfikujemy, że użytkownik widzi w panelu swoje dane oraz przydzielony pokój
		Assert.Contains("Jan", tekstStrony);
		Assert.Contains("3/A", tekstStrony);
	}
}