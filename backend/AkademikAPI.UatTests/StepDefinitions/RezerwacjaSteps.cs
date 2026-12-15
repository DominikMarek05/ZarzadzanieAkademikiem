using Microsoft.Playwright;
using Reqnroll;

namespace AkademikAPI.UatTests.StepDefinitions;

[Binding]
public class RezerwacjaSteps{

	private IPage _page;
	public RezerwacjaSteps(IPage page){
		_page = page;
	}

	[Given(@"Student z numerem indeksu ""(.*)"" posiadajacy aktywny status mieszkanca akademika jest zalogowany.")]
	public async Task GivenStudentJestZalogowany(string indeks){
		await _page.GotoAsync("http://localhost:5173/");
		await _page.GetByRole(AriaRole.Textbox, new() { Name = "Numer indeksu (tabela" }).FillAsync(indeks);
		await _page.GetByRole(AriaRole.Button, new() { Name = "Zaloguj się" }).ClickAsync();
	}

	[When(@"Przechodzi do rezerwacji pralek i rezerwuje dostepny termin dla wybranego urzadzenia.")]
	public async Task WhenRezerwujeDostepnyTermin(){
		await _page.GetByRole(AriaRole.Button, new() { Name = "Pralnie i suszarnie", Exact = true }).ClickAsync();
		await _page.GetByRole(AriaRole.Textbox, new() { Name = "Data" }).FillAsync("2026-12-16");
		await _page.Locator("button.time-slot:not([disabled])").First.ClickAsync();
		await _page.GetByRole(AriaRole.Button, new() { Name = "Zarezerwuj" }).ClickAsync();
	}

	[Then(@"Termin zostaje zablokowany, a obiekt zostaje przypisany do mieszkanca.")]
	public async Task ThenTerminZostajeZablokowany(){
		await _page.WaitForTimeoutAsync(800);
		var tekstStrony = await _page.InnerTextAsync("body");
		Assert.Contains("10:00", tekstStrony);
	}
}