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

Requires the .NET 8 SDK.

```
cd BankManager
dotnet run
```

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
- Interfaces: `Interfaces/ITransactable.cs` and `Interfaces/IInterestBearing.cs`
- Polymorphism: each account type overrides `ValidateWithdrawal()` and
  implements `ProcessMonthEnd()`; screens in `UI/BankApp.cs` work through
  `ITransactable` and the abstract `Account` type
- UI: `UI/BankApp.cs` (menu and screens), `UI/ConsoleUI.cs`,
  `UI/InputHelper.cs`, `UI/Validators.cs`, `UI/TableFormatter.cs`
