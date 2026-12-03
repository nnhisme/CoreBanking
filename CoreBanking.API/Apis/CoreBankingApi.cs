
using CoreBanking.API.Models;
using CoreBanking.API.Services;

namespace CoreBanking.API.Apis;

public static class CoreBankingApi
{
    public static IEndpointRouteBuilder MapCoreBankingApi(this IEndpointRouteBuilder builder)
    {
        var vApi = builder.NewVersionedApi("Core Banking API");
        var v1 = vApi
            .MapGroup("api/v{version:apiVersion}/core-banking")
            .HasApiVersion(1, 0);

        v1.MapGet("/customers", GetCustomers);
        v1.MapPost("/customers", CreateCustomer);

        v1.MapGet("/accounts", GetAccounts);
        v1.MapPost("/accounts", CreateAccount);
        v1.MapPut("/accounts/{id:guid}/deposit", DepositToAccount);
        v1.MapPut("/accounts/{id:guid}/withdraw", WithdrawFromAccount);
        v1.MapPut("/accounts/{id:guid}/transfer", TransferFunds);

        return builder;
    }

    private static async Task TransferFunds(HttpContext context, Guid id)
    {
        throw new NotImplementedException();
    }

    private static async Task DepositToAccount(HttpContext context, Guid id)
    {
        throw new NotImplementedException();
    }

    private static async Task WithdrawFromAccount(HttpContext context, Guid id)
    {
        throw new NotImplementedException();
    }

    private static async Task CreateAccount(HttpContext context)
    {
        throw new NotImplementedException();
    }

    private static async Task GetAccounts([AsParameters] PaginationRequest paginationRequest, HttpContext context)
    {
        throw new NotImplementedException();
    }

    private static async Task CreateCustomer(HttpContext context)
    {
        throw new NotImplementedException();
    }

    private static async Task GetCustomers(
        [AsParameters] CoreBankingServices coreBakingServices,
        [AsParameters] PaginationRequest paginationRequest,
        HttpContext context)
    {
        throw new NotImplementedException();
    }
}