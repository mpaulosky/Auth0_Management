// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     HomeDiagnosticsTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  UI.Tests.E2E
// =============================================

using UI.Tests.E2E.Fixtures;

namespace UI.Tests.E2E;

[Collection(WebAppCollectionDefinition.Name)]
public class HomeDiagnosticsTests(WebAppFixture fixture)
{
	[Fact]
	public async Task Home_Loaded_HasNoConsoleErrors()
	{
		// Arrange
		CancellationToken cancellationToken = TestContext.Current.CancellationToken;
		await using WebAppPage webAppPage = await fixture.CreatePageAsync(cancellationToken);
		IPage page = webAppPage.Page;

		// Act
		// NetworkIdle waits past the `load` event until no request has been in flight for 500 ms, so errors from
		// script work that runs after `load`, such as Blazor's JS initializers and the fetches they start, have
		// reached the page before the assertions below run.
		await page.GotoAsync(fixture.BaseAddress.ToString(), new() { WaitUntil = WaitUntilState.NetworkIdle });
		IReadOnlyList<IConsoleMessage> consoleMessages = await page.ConsoleMessagesAsync();
		IReadOnlyList<string> pageErrors = await page.PageErrorsAsync();

		// Assert
		consoleMessages.Where(message => message.Type == "error").Should().BeEmpty();
		pageErrors.Should().BeEmpty();
	}

	[Fact]
	public async Task Home_Loaded_HidesReconnectModal()
	{
		// Arrange
		CancellationToken cancellationToken = TestContext.Current.CancellationToken;
		await using WebAppPage webAppPage = await fixture.CreatePageAsync(cancellationToken);
		IPage page = webAppPage.Page;
		await page.GotoAsync(fixture.BaseAddress.ToString(), new() { WaitUntil = WaitUntilState.NetworkIdle });
		ILocator reconnectModal = page.Locator("#components-reconnect-modal");

		// Act
		// Assert
		await Expect(reconnectModal).ToBeAttachedAsync();
		await Expect(reconnectModal).ToBeHiddenAsync();
	}
}
