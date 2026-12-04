using System.Net.Http.Json;
using CoreBanking.API.Models;
using CoreBanking.Infrastructure.Entities;
using Microsoft.Extensions.Logging;

namespace CoreBanking.IntegrationTests.Tests;

public class IntegrationTest1
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);

    // Instructions:
    // 1. Add a project reference to the target AppHost project, e.g.:
    //
    //    <ItemGroup>
    //        <ProjectReference Include="../MyAspireApp.AppHost/MyAspireApp.AppHost.csproj" />
    //    </ItemGroup>
    //
    // 2. Uncomment the following example test and update 'Projects.MyAspireApp_AppHost' to match your AppHost project:
    //
    [Fact]
    public async Task GetWebResourceRootReturnsOkStatusCode()
    {
        // Arrange
        var cancellationToken = CancellationToken.None;
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.CoreBanking_AppHost>(cancellationToken);
        appHost.Services.AddLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Debug);
            // Override the logging filters from the app's configuration
            logging.AddFilter(appHost.Environment.ApplicationName, LogLevel.Debug);
            logging.AddFilter("Aspire.", LogLevel.Debug);
            // To output logs to the xUnit.net ITestOutputHelper, consider adding a package from https://www.nuget.org/packages?q=xunit+logging
        });
        appHost.Services.ConfigureHttpClientDefaults(clientBuilder =>
        {
            clientBuilder.AddStandardResilienceHandler();
        });

        await using var app = await appHost.BuildAsync(cancellationToken).WaitAsync(DefaultTimeout, cancellationToken);
        await app.StartAsync(cancellationToken).WaitAsync(DefaultTimeout, cancellationToken);

        // Act
        using var httpClient = app.CreateHttpClient("corebanking-api");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("corebanking-api", cancellationToken).WaitAsync(DefaultTimeout, cancellationToken);

        // Start testing
        var customer1 = new Customer
        {
            Id = Guid.NewGuid(),
            Name = "John Doe",
            Address = "123 Main St"
        };

        var customer2 = new Customer
        {
            Id = Guid.NewGuid(),
            Name = "Jane Smith",
            Address = "456 Elm St"
        };

        using var response = await httpClient.PostAsJsonAsync("api/v1/core-banking/customers", customer1);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Act
        using var response2 = await httpClient.PostAsJsonAsync("api/v1/core-banking/customers", customer2);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response2.StatusCode);

        // Arrange accounts for the customers
        var account1 = new Account
        {
            Id = Guid.NewGuid(),
            CustomerId = customer1.Id,
            AccountNumber = "ACC123456",
            Balance = 1000
        };

        var account2 = new Account
        {
            Id = Guid.NewGuid(),
            CustomerId = customer2.Id,
            AccountNumber = "ACC654321",
            Balance = 2000
        };

        // Act
        using var response3 = await httpClient.PostAsJsonAsync("api/v1/core-banking/accounts", account1);
        using var response4 = await httpClient.PostAsJsonAsync("api/v1/core-banking/accounts", account2);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response3.StatusCode);
        Assert.Equal(HttpStatusCode.OK, response4.StatusCode);

        // Act
        using var response5 = await httpClient.GetAsync($"api/v1/core-banking/customers/{customer1.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response5.StatusCode);

        // Act
        using var response6 = await httpClient.GetAsync($"api/v1/core-banking/customers/{customer2.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response6.StatusCode);

        // Act
        using var response7 = await httpClient.GetAsync($"api/v1/core-banking/accounts/{account1.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response7.StatusCode);

        // Act
        using var response8 = await httpClient.GetAsync($"api/v1/core-banking/accounts/{account2.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response8.StatusCode);

        // Act
        using var response9 = await httpClient.PutAsJsonAsync($"api/v1/core-banking/accounts/{account1.Id}/deposit",
         new DepositionRequest { Amount = 500 });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response9.StatusCode);

        // Act
        using var response10 = await httpClient.PutAsJsonAsync($"api/v1/core-banking/accounts/{account2.Id}/withdraw",
         new WithdrawalRequest { Amount = 300 });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response10.StatusCode);

        // Act - Transfer funds from account1 to account2
        using var response11 = await httpClient.PutAsJsonAsync($"api/v1/core-banking/accounts/{account1.Id}/transfer",
         new TransferRequest { TargetAccountId = account2.Id, Amount = 200 });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response11.StatusCode);

        // Act - Get updated account balances
        using var response12 = await httpClient.GetAsync($"api/v1/core-banking/accounts/{account1.Id}");
        using var response13 = await httpClient.GetAsync($"api/v1/core-banking/accounts/{account2.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response12.StatusCode);
        Assert.Equal(HttpStatusCode.OK, response13.StatusCode);
        // Assert the updated balances
        var updatedAccount1 = await response12.Content.ReadFromJsonAsync<Account>();
        var updatedAccount2 = await response13.Content.ReadFromJsonAsync<Account>();
        Assert.Equal(800, updatedAccount1.Balance);
        Assert.Equal(2200, updatedAccount2.Balance);

    }
}
