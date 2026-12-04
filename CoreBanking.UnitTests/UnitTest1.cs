namespace CoreBanking.UnitTests;

public class CoreBankingUnitTests
{
    private SqliteConnection _connection = default!;
    private DbContextOptions<CoreBankingDbContext> _contextOptions = default!;

    [Fact]
    public void Create_Customer_UnitTest()
    {
        // Arrange
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _dbContextOptions = new DbContextOptionsBuilder<CoreBankingDbContext>()
            .UseSqlite(_connection)
            .Options;

        using (var context = new CoreBankingDbContext(_dbContextOptions))
        {
            context.Database.EnsureCreated();

            var services = new CoreBankingServices(context, NullLogger<CoreBankingServices>.Instance);
            var customer = new Customer
            {
                Id = Guid.NewGuid(),
                Name = "John Doe",
                Address = "123 Main St"
            };

            // Act
            var result = CoreBankingApi.CreateCustomer(services, customer);

            // Assert
            Assert.IsType<Ok<Customer>>(result);

            // Verify that the customer was added to the database
            var addedCustomer = context.Customers.Find(customer.Id);
            Assert.NotNull(addedCustomer);
            Assert.Equal(customer.Name, addedCustomer.Name);
            Assert.Equal(customer.Address, addedCustomer.Address);
            Assert.Equal(customer.Id, addedCustomer.Id);
        }
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(500)]
    [InlineData(250)]
    public void Create_Customer_And_Deposit_UnitTest(decimal depositAmount)
    {
        // Arrange
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _dbContextOptions = new DbContextOptionsBuilder<CoreBankingDbContext>()
            .UseSqlite(_connection)
            .Options;

        using (var context = new CoreBankingDbContext(_dbContextOptions))
        {
            context.Database.EnsureCreated();

            var services = new CoreBankingServices(context, NullLogger<CoreBankingServices>.Instance);
            var customer = new Customer
            {
                Id = Guid.NewGuid(),
                Name = "John Doe",
                Address = "123 Main St"
            };

            // Act
            var result = CoreBankingApi.CreateCustomer(services, customer);

            // Assert
            Assert.IsType<Ok<Customer>>(result);

            // Verify that the customer was added to the database
            var addedCustomer = context.Customers.Find(customer.Id);
            Assert.NotNull(addedCustomer);
            Assert.Equal(customer.Name, addedCustomer.Name);
            Assert.Equal(customer.Address, addedCustomer.Address);
            Assert.Equal(customer.Id, addedCustomer.Id);

            // Act - Account
            var account = new Account
            {
                Id = Guid.NewGuid(),
                CustomerId = customer.Id,
                Balance = 0
            };
            var accountResult = CoreBankingApi.CreateAccount(services, account);

            // Assert - Account
            Assert.IsType<Ok<Account>>(accountResult);

            // Verify that the account was added to the database
            var addedAccount = context.Accounts.Find(account.Id);
            Assert.NotNull(addedAccount);
            Assert.Equal(account.CustomerId, addedAccount.CustomerId);
            Assert.Equal(account.Balance, addedAccount.Balance);

            // Act - Deposit
            var depositResult = CoreBankingApi.Deposit(services, new DepositRequest { Amount = depositAmount }, account.Id);

            // Assert - Deposit
            Assert.IsType<Ok<Transaction>>(depositResult);

            // Verify that the transaction was added to the database
            var addedTransaction = context.Transactions.FirstOrDefault(t => t.AccountId == account.Id && t.Amount == depositAmount);
            Assert.NotNull(addedTransaction);
            Assert.Equal(depositAmount, addedTransaction.Amount);
            Assert.Equal(TransactionType.Deposit, addedTransaction.Type);

            // Action - Transaction
            var transactionsResult = context.Transactions.Where(t => t.AccountId == account.Id).ToList();

            // Assert - Transaction
            Assert.NotNull(transactionsResult);
            Assert.Single(transactionsResult);
            Assert.Equal(1, transactionsResult.Count);
            Assert.Equal(depositAmount, transactionsResult[0].Amount);
            Assert.Equal(TransactionType.Deposit, transactionsResult[0].Type);
        }
    }
}
