using Microsoft.Playwright;
using Reqnroll;
using Reqnroll.BoDi;

namespace AkademikAPI.UatTests.StepDefinitions;

[Binding]
public class BrowserHooks
{
	private readonly IObjectContainer _container;
	private IPlaywright _playwright = null!;
	private IBrowser _browser = null!;

	public BrowserHooks(IObjectContainer container)
	{
		_container = container;
	}

	[BeforeScenario]
	public async Task StartBrowser()
	{
		_playwright = await Playwright.CreateAsync();
		_browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = false, SlowMo = 1000 });
		var page = await _browser.NewPageAsync();

		// Rejestrujemy obiekt IPage w kontenerze Reqnrolla, aby każda klasa *Steps mogła go odebrać w konstruktorze!
		_container.RegisterInstanceAs(page);
	}

	[AfterScenario]
	public async Task StopBrowser()
	{
		if (_browser != null) await _browser.CloseAsync();
		_playwright?.Dispose();
	}
}
