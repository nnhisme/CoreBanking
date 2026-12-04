using CoreBanking.API.Models;
using CoreBanking.API.Services;
using CoreBanking.Infrastructure.Entities;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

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
        v1.MapGet("/customers/{id:guid}", GetCustomerById);
        v1.MapPost("/customers", CreateCustomer);

        v1.MapGet("/accounts/{customerId:guid?}", GetAccounts);
        v1.MapPost("/accounts", CreateAccount);
        v1.MapPut("/accounts/{id:guid}/deposit", DepositToAccount);
        v1.MapPut("/accounts/{id:guid}/withdraw", WithdrawFromAccount);
        v1.MapPut("/accounts/{id:guid}/transfer", TransferFunds);

        return builder;
    }



    #region Transaction Endpoints
    public static async Task<Results<Ok<TransferRequest>, BadRequest>> TransferFunds(
        [AsParameters] CoreBankingServices coreBakingServices,
        [AsParameters] TransferRequest request,
        Guid id)
    {
        if (request.Amount <= 0)
        {
            coreBakingServices.Logger.LogWarning("Attempted to transfer a non-positive amount: {Amount}", request.Amount);
            return TypedResults.BadRequest();
        }

        if (id == Guid.Empty || request.TargetAccountId == Guid.Empty)
        {
            coreBakingServices.Logger.LogWarning("Attempted to transfer funds with an empty source or target account ID.");
            return TypedResults.BadRequest();
        }

        if (id == request.TargetAccountId)
        {
            coreBakingServices.Logger.LogWarning("Attempted to transfer funds to the same account with ID: {AccountId}", id);
            return TypedResults.BadRequest();
        }

        try
        {
            var sourceAccount = await coreBakingServices.DbContext.Accounts.FindAsync(id);

            if (sourceAccount == null)
            {
                coreBakingServices.Logger.LogWarning("Attempted to transfer funds from a non-existent source account with ID: {SourceId}", id);
                return TypedResults.BadRequest();
            }

            if (sourceAccount.Balance < request.Amount)
            {
                coreBakingServices.Logger.LogWarning("Attempted to transfer {Amount} from account with ID: {SourceId}, but the balance is insufficient: {Balance}", request.Amount, id, sourceAccount.Balance);
                return TypedResults.BadRequest();
            }

            var targetAccount = await coreBakingServices.DbContext.Accounts.FindAsync(request.TargetAccountId);

            if (targetAccount == null)
            {
                coreBakingServices.Logger.LogWarning("Attempted to transfer funds to a non-existent target account with ID: {TargetId}", request.TargetAccountId);
                return TypedResults.BadRequest();
            }

            sourceAccount.Balance -= request.Amount;
            targetAccount.Balance += request.Amount;

            await coreBakingServices.DbContext.Transactions.AddAsync(new Transaction
            {
                Id = Guid.CreateVersion7(),
                Amount = request.Amount,
                DateUtc = DateTime.UtcNow,
                Description = $"Transfer to account {targetAccount.AccountNumber}",
                AccountId = sourceAccount.Id,
                Type = TransactionType.Withdraw
            });

            await coreBakingServices.DbContext.Transactions.AddAsync(new Transaction
            {
                Id = Guid.CreateVersion7(),
                Amount = request.Amount,
                DateUtc = DateTime.UtcNow,
                Description = $"Transfer from account {sourceAccount.AccountNumber}",
                AccountId = targetAccount.Id,
                Type = TransactionType.Deposit
            });

            await coreBakingServices.DbContext.SaveChangesAsync();
            return TypedResults.Ok(request);
        }
        catch (Exception ex)
        {
            coreBakingServices.Logger.LogError(ex, "Error occurred while transferring {Amount} from account with ID: {SourceId} to account with ID: {TargetId}", request.Amount, id, request.TargetAccountId);
            return TypedResults.BadRequest();
        }
    }

    public static async Task<Results<Ok<Account>, BadRequest>> DepositToAccount(
        [AsParameters] CoreBankingServices coreBakingServices,
        [AsParameters] DepositionRequest request,
        Guid id)
    {
        if (request.Amount <= 0)
        {
            coreBakingServices.Logger.LogWarning("Attempted to deposit a non-positive amount: {Amount}", request.Amount);
            return TypedResults.BadRequest();
        }

        if (id == Guid.Empty)
        {
            coreBakingServices.Logger.LogWarning("Attempted to deposit to an account with an empty ID.");
            return TypedResults.BadRequest();
        }

        var account = await coreBakingServices.DbContext.Accounts.FindAsync(id);
        if (account == null)
        {
            coreBakingServices.Logger.LogWarning("Attempted to deposit to a non-existent account with ID: {AccountId}", id);
            return TypedResults.BadRequest();
        }

        account.Balance += request.Amount;
        try
        {
            await coreBakingServices.DbContext.Transactions.AddAsync(new Transaction
            {
                Id = Guid.CreateVersion7(),
                Amount = request.Amount,
                DateUtc = DateTime.UtcNow,
                Description = "Deposit",
                AccountId = account.Id,
                Type = TransactionType.Deposit
            });
            await coreBakingServices.DbContext.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            coreBakingServices.Logger.LogError(ex, "Error occurred while depositing {Amount} to account with ID: {AccountId}", request.Amount, id);
            return TypedResults.BadRequest();
        }

        coreBakingServices.Logger.LogInformation("Deposited {Amount} to account with ID: {AccountId}. New balance: {NewBalance}", request.Amount, id, account.Balance);
        return TypedResults.Ok(account);
    }

    public static async Task<Results<Ok<Account>, BadRequest>> WithdrawFromAccount(
        [AsParameters] CoreBankingServices coreBakingServices,
        [AsParameters] WithdrawalRequest request,
        Guid id)
    {
        if (request.Amount <= 0)
        {
            coreBakingServices.Logger.LogWarning("Attempted to deposit a non-positive amount: {Amount}", request.Amount);
            return TypedResults.BadRequest();
        }

        if (id == Guid.Empty)
        {
            coreBakingServices.Logger.LogWarning("Attempted to deposit to an account with an empty ID.");
            return TypedResults.BadRequest();
        }

        var account = await coreBakingServices.DbContext.Accounts.FindAsync(id);
        if (account == null)
        {
            coreBakingServices.Logger.LogWarning("Attempted to deposit to a non-existent account with ID: {AccountId}", id);
            return TypedResults.BadRequest();
        }

        if (account.Balance < request.Amount)
        {
            coreBakingServices.Logger.LogWarning("Attempted to withdraw {Amount} from account with ID: {AccountId}, but the balance is insufficient: {Balance}", request.Amount, id, account.Balance);
            return TypedResults.BadRequest();
        }

        try
        {
            account.Balance -= request.Amount;
            await coreBakingServices.DbContext.Transactions.AddAsync(new Transaction
            {
                Id = Guid.CreateVersion7(),
                Amount = request.Amount,
                DateUtc = DateTime.UtcNow,
                Description = "Withdrawal",
                AccountId = account.Id,
                Type = TransactionType.Withdraw
            });
            await coreBakingServices.DbContext.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            coreBakingServices.Logger.LogError(ex, "Error occurred while withdrawing {Amount} from account with ID: {AccountId}", request.Amount, id);
            return TypedResults.BadRequest();
        }

        coreBakingServices.Logger.LogInformation("Withdrew {Amount} from account with ID: {AccountId}. New balance: {NewBalance}", request.Amount, id, account.Balance);
        return TypedResults.Ok(account);
    }
    #endregion

    #region Account Endpoints
    public static async Task<Results<Ok<Account>, BadRequest>> CreateAccount(
        [AsParameters] CoreBankingServices coreBakingServices,
        Account account)
    {
        if (account.CustomerId == Guid.Empty)
        {
            coreBakingServices.Logger.LogWarning("Attempted to create an account with an empty CustomerId.");
            return TypedResults.BadRequest();
        }

        account.Id = account.Id == Guid.Empty ? Guid.CreateVersion7() : account.Id;
        account.Balance = account.Balance < 0 ? 0 : account.Balance;
        account.AccountNumber = string.IsNullOrEmpty(account.AccountNumber) ? GenerateAccountNumber() : account.AccountNumber;

        var existingAccount = await coreBakingServices.DbContext.Accounts.FindAsync(account.Id);
        if (existingAccount != null)
        {
            coreBakingServices.Logger.LogWarning("Attempted to create an account with an existing ID: {AccountId}", account.Id);
            return TypedResults.BadRequest();
        }

        coreBakingServices.DbContext.Accounts.Add(account);
        await coreBakingServices.DbContext.SaveChangesAsync();

        coreBakingServices.Logger.LogInformation("Created new account with ID: {AccountId}", account.Id);
        return TypedResults.Ok(account);
    }

    public static string GenerateAccountNumber()
    {
        // Generate a random 10-digit account number
        var random = new Random();
        return random.Next(1000000000, int.MaxValue).ToString("D10");
    }

    public static async Task<Ok<PaginationResponse<Account>>> GetAccounts(
        [AsParameters] CoreBankingServices coreBakingServices,
        [AsParameters] PaginationRequest paginationRequest,
        Guid? customerId = null
        )
    {
        IQueryable<Account> accounts = coreBakingServices.DbContext.Accounts
            .Skip((paginationRequest.PageIndex - 1) * paginationRequest.PageSize)
            .Take(paginationRequest.PageSize);

        var totalCount = await coreBakingServices.DbContext.Accounts.CountAsync();

        if (customerId.HasValue)
        {
            accounts = accounts.Where(a => a.CustomerId == customerId.Value);
            totalCount = await coreBakingServices.DbContext.Accounts
                .Where(a => a.CustomerId == customerId.Value)
                .CountAsync();
        }

        return TypedResults.Ok(new PaginationResponse<Account>(
            paginationRequest.PageIndex,
            paginationRequest.PageSize,
            totalCount,
            await accounts.ToListAsync()));
    }
    #endregion

    #region Customer Endpoints
    public static async Task<Results<Ok<Customer>, BadRequest>> CreateCustomer([AsParameters] CoreBankingServices coreBakingServices, Customer customer)
    {
        if (string.IsNullOrEmpty(customer.Name))
        {
            coreBakingServices.Logger.LogWarning("Attempted to create a customer with an empty name.");
            return TypedResults.BadRequest();
        }

        customer.Address ??= "";

        if (customer.Id == Guid.Empty)
        {
            customer.Id = Guid.CreateVersion7();
        }

        var existingCustomer = await coreBakingServices.DbContext.Customers.FindAsync(customer.Id);
        if (existingCustomer != null)
        {
            coreBakingServices.Logger.LogWarning("Attempted to create a customer with an existing ID: {CustomerId}", customer.Id);
            return TypedResults.BadRequest();
        }

        coreBakingServices.DbContext.Customers.Add(customer);
        await coreBakingServices.DbContext.SaveChangesAsync();

        coreBakingServices.Logger.LogInformation("Created new customer with ID: {CustomerId}", customer.Id);
        return TypedResults.Ok(customer);
    }

    public static async Task<Ok<PaginationResponse<Customer>>> GetCustomers(
        [AsParameters] CoreBankingServices coreBakingServices,
        [AsParameters] PaginationRequest paginationRequest)
    {
        var customers = await coreBakingServices.DbContext.Customers
            .Skip((paginationRequest.PageIndex - 1) * paginationRequest.PageSize)
            .Take(paginationRequest.PageSize)
            .ToListAsync();

        var totalCount = await coreBakingServices.DbContext.Customers.CountAsync();

        return TypedResults.Ok(new PaginationResponse<Customer>(
            paginationRequest.PageIndex,
            paginationRequest.PageSize,
            totalCount,
            customers));
    }

    private static async Task<Results<Ok<Customer>, NotFound>> GetCustomerById(Guid id, [AsParameters] CoreBankingServices coreBakingServices)
    {
        var customer = await coreBakingServices.DbContext.Customers.FindAsync(id);
        if (customer == null)
        {
            coreBakingServices.Logger.LogWarning("Customer with ID: {CustomerId} not found.", id);
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(customer);
    }
    #endregion
}

