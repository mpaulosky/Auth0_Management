// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     WebAppResourceTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  UI.Tests.E2E
// =============================================

using System.Net;

using UI.Tests.E2E.Fixtures;

namespace UI.Tests.E2E;

[Collection(WebAppCollectionDefinition.Name)]
public class WebAppResourceTests(WebAppFixture fixture)
{
	[Fact]
	public async Task GetRoot_WebAppResource_ReturnsOk()
	{
		// Arrange
		// WebAppFixture has already waited for the WebApp resource to become healthy before handing out BaseAddress.
		CancellationToken cancellationToken = TestContext.Current.CancellationToken;
		using HttpClient client = new() { BaseAddress = fixture.BaseAddress };

		// Act
		using HttpResponseMessage response = await client.GetAsync(new Uri("/", UriKind.Relative), cancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
	}
}
