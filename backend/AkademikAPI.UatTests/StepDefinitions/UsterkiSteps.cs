using Microsoft.Playwright;
using Npgsql;
using Reqnroll;

namespace AkademikAPI.UatTests.StepDefinitions;

[Binding]
public class UsterkiSteps{
	private IPage _page;
	private const string ConnectionString = "Host=localhost;Port=5432;Database=akademiki;Username=postgres;Password=admin123";
	private const string opis = "Wczoraj chcąc zawiesić kurtkę odpadł wieszak.";
	public UsterkiSteps(IPage page){
		_page = page;
	}

	[AfterScenario]
	public async Task DisposeAsync(){
		if(!string.IsNullOrEmpty(opis)){
			await using var conn = new NpgsqlConnection(ConnectionString);
			await conn.OpenAsync();

			var sql = "DELETE FROM fault_report WHERE description = @opis;";
			await using var cmd = new NpgsqlCommand(sql, conn);
			cmd.Parameters.AddWithValue("opis", opis);
			await cmd.ExecuteNonQueryAsync();
		}
	}

	[Given(@"Aktywny mieszkaniec akademika u ktorego pojawila się usterka lub awaria.")]
	public async Task GivenAktywnyMieszkaniecJestZalogowany()
	{
		await _page.GotoAsync("http://localhost:5173/");
		await _page.GetByRole(AriaRole.Textbox, new() { Name = "Numer indeksu (tabela" }).FillAsync("123123");
		await _page.GetByRole(AriaRole.Button, new() { Name = "Zaloguj się" }).ClickAsync();
	}
	
	[When(@"Zglasza usterke, uzupelnia opis problemu, opcjonalnie zalacza zdjecie.")]
	public async Task WhenWysylaZgloszenieUsterki(){
		await _page.GetByRole(AriaRole.Button, new() { Name = "Zgłoszenia usterek" }).ClickAsync();
		await _page.GetByRole(AriaRole.Textbox, new() { Name = "Tytuł zgłoszenia (opcjonalnie)" }).FillAsync("Urwany wieszak.");
		await _page.GetByRole(AriaRole.Textbox, new() { Name = "Opis problemu *" }).FillAsync(opis);
		await _page.GetByRole(AriaRole.Button, new() { Name = "Wyślij zgłoszenie cyfrowo" }).ClickAsync();
	}

	[Then(@"Zgloszenie trafia do kolejki personelu technicznego, student moze sledzic status naprawy.")]
	public async Task ThenZgloszenieZostajePrzyjete()
	{
		await _page.WaitForTimeoutAsync(800);
		var tekstStrony = await _page.InnerTextAsync("body");

		Assert.Contains("Urwany wieszak.", tekstStrony);
		Assert.Contains("Oczekujące", tekstStrony);
	}
}
