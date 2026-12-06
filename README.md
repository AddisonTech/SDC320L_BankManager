# Cedar Ledger Bank Account Manager

SDC320L Advanced Object-Oriented Programming Using C# Lab, course project.
Addison Smith (addsmi1720)

A C# console application for managing customers and their bank accounts
(Checking, Savings, and Certificate of Deposit). Built up over five weekly
phases, ending with SQLite storage.

## Phases

- Phase 1: user interaction design, inheritance, composition
- Phase 2: software design, interfaces, polymorphism
- Phase 3: abstraction, constructors, access specifiers
- Phase 4: SQLite database
- Phase 5: final submission

## Run

Requires the .NET 8 SDK. The Microsoft.Data.Sqlite package restores
automatically on the first build.

```
cd BankManager
dotnet run
```

The first run creates `cedar_ledger.db` in the `BankManager` folder and fills
it with the sample data. Every later run loads from that file. Delete the file
to start over with fresh sample data.

## Database (Phase 4)

`Data/SqliteBankRepository.cs` implements `Interfaces/IBankRepository.cs`.
`BankApp` only sees the interface, so it never touches SQL.

Tables:

- `Customers`: one row per customer, address columns included
- `Accounts`: one row per account, foreign key to `Customers`; type-specific
  columns (overdraft limit, interest rate, term) are NULL where they don't apply
- `Transactions`: account history, foreign key to `Accounts` with
  `ON DELETE CASCADE`

Money and rates are stored as TEXT so no cents are lost to floating point.
Every query uses parameters. Inserts and updates that touch two tables run
inside one SQLite transaction.

| CRUD   | Menu option                              | SQL |
|--------|------------------------------------------|-----|
| Create | 8 Add a new customer                     | INSERT INTO Customers |
| Create | 10 Open a new account                    | INSERT INTO Accounts, INSERT INTO Transactions |
| Read   | 1, 2, 3 View accounts and customers      | SELECT (loaded at startup) |
| Read   | 4 Transaction history, 13 Database info  | SELECT FROM Transactions, COUNT(*) |
| Update | 5 Deposit, 6 Withdrawal, 7 Month-end     | UPDATE Accounts, INSERT INTO Transactions |
| Update | 9 Update customer information            | UPDATE Customers |
| Delete | 11 Close an account                      | DELETE FROM Accounts (history cascades) |
| Delete | 12 Remove a customer                     | DELETE FROM Customers |

## Where the concepts are

- Abstraction: `Models/Account.cs` is an abstract class with three abstract
  members (`AccountType`, `GetFeatureSummary()`, `ProcessMonthEnd()`)
- Inheritance: `CheckingAccount.cs`, `SavingsAccount.cs`, and
  `CertificateOfDeposit.cs` derive from `Account`
- Constructors: each account type has a full constructor (loading existing
  accounts) and a new-account constructor that chains to it with `: this(...)`;
  `Bank` has two constructors; `Account`'s constructor is protected and
  `TransactionResult`'s is private
- Access specifiers: private setters on balances and customer details,
  protected `Credit()`/`Debit()` for derived classes only, private helpers
  throughout, and `BankApp.Run()` as the only public member of `BankApp`
- Composition: `Models/Customer.cs` (has an Address and a list of Accounts)
  and `Models/Bank.cs` (has Customers)
- Interfaces: `Interfaces/ITransactable.cs`, `Interfaces/IInterestBearing.cs`,
  and `Interfaces/IBankRepository.cs`
- Polymorphism: each account type overrides `ValidateWithdrawal()` and
  implements `ProcessMonthEnd()`; screens in `UI/BankApp.cs` work through
  `ITransactable` and the abstract `Account` type
- Data: `Data/SqliteBankRepository.cs` (SQLite CRUD) and
  `Data/SampleData.cs` (first-run seed data)
- UI: `UI/BankApp.cs` (menu and screens), `UI/ConsoleUI.cs`,
  `UI/InputHelper.cs`, `UI/Validators.cs`, `UI/TableFormatter.cs`
