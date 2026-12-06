/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    12/06/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 4
 *
 * Purpose: BankApp runs the application: the menu loop and one screen per
 *          menu option. It changes the Bank through the account and customer
 *          methods that own the rules, then saves each change through the
 *          IBankRepository it was given (SQLite). Every screen maps to one
 *          CRUD operation, shown as a tag beside it on the menu.
 */

using BankManager.Interfaces;
using BankManager.Models;

namespace BankManager.UI
{
    public class BankApp
    {
        // ACCESS: private and readonly. Only BankApp's own screens use the
        // bank and the repository, and neither can be swapped out after
        // construction.
        private readonly Bank _bank;
        private readonly IBankRepository _repository;

        // CONSTRUCTOR: both objects are passed in instead of created here.
        // INTERFACE + ABSTRACTION: the parameter is IBankRepository, not
        // SqliteBankRepository, so this class never touches SQL.
        public BankApp(Bank bank, IBankRepository repository)
        {
            _bank = bank ?? throw new ArgumentNullException(nameof(bank));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        // ACCESS: Run is the only public member. Everything below is private
        // because nothing outside BankApp should open a screen directly.
        public void Run()
        {
            ConsoleUI.ClearScreen();
            ConsoleUI.ShowHeader();
            ConsoleUI.ShowWelcome();
            ShowStartupStatus();
            Console.WriteLine();

            bool running = true;
            while (running)
            {
                ConsoleUI.ShowMainMenu();
                string choice = InputHelper.ReadMenuChoice("Select an option",
                    "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13");

                switch (choice)
                {
                    case "1": ShowScreen("All accounts for all customers", () => TableFormatter.PrintAllAccounts(_bank)); break;
                    case "2": ShowScreen("Accounts for one customer", ShowOneCustomer); break;
                    case "3": ShowScreen("Customer directory", () => TableFormatter.PrintCustomerDirectory(_bank)); break;
                    case "4": ShowScreen("Transaction history", ShowTransactionHistory); break;
                    case "5": ShowScreen("Make a deposit", MakeDeposit); break;
                    case "6": ShowScreen("Make a withdrawal", MakeWithdrawal); break;
                    case "7": ShowScreen("Month-end interest and processing", RunMonthEnd); break;
                    case "8": ShowScreen("Add a new customer", AddCustomer); break;
                    case "9": ShowScreen("Update customer information", UpdateCustomer); break;
                    case "10": ShowScreen("Open a new account", OpenAccount); break;
                    case "11": ShowScreen("Close an account", CloseAccount); break;
                    case "12": ShowScreen("Remove a customer", RemoveCustomer); break;
                    case "13": ShowScreen("Database information", ShowDatabaseInfo); break;
                    case "Q": running = false; break;
                }
            }

            ConsoleUI.ShowGoodbye();
        }

        // Shows one screen, waits for Enter, then redraws the header for the menu
        private void ShowScreen(string title, Action body)
        {
            ConsoleUI.ClearScreen();
            ConsoleUI.ShowHeader();
            ConsoleUI.ShowSectionTitle(title);
            body();
            ConsoleUI.Pause();
            ConsoleUI.ClearScreen();
            ConsoleUI.ShowHeader();
        }

        // Tells the user whether this run created the database or loaded it
        private void ShowStartupStatus()
        {
            string file = Path.GetFileName(_repository.DatabasePath);
            int accounts = _bank.Customers.Sum(c => c.Accounts.Count);

            if (_repository.CreatedNewDatabase)
            {
                ConsoleUI.ShowSuccess($"Created a new SQLite database ({file}) and loaded the sample data.");
            }
            ConsoleUI.ShowDatabase($"Loaded {_bank.Customers.Count} customers and {accounts} accounts from {file}.");
        }

        private void ShowOneCustomer()
        {
            Customer? customer = PickCustomer();
            if (customer != null)
            {
                ConsoleUI.ShowSectionTitle($"Accounts for {customer.FullName}");
                TableFormatter.PrintCustomerAccounts(customer);
            }
        }

        private void MakeDeposit()
        {
            (Customer, Account)? pick = PickCustomerAndAccount();
            if (pick == null)
            {
                return;
            }
            Account account = pick.Value.Item2;

            decimal? amount = InputHelper.ReadAmount("Deposit amount");
            if (amount == null)
            {
                return;
            }

            if (!InputHelper.ReadYesNo($"Deposit {amount.Value:C} into {account.AccountNumber}?"))
            {
                ConsoleUI.ShowWarning("Deposit cancelled. No changes made.");
                return;
            }

            // INTERFACE: the screen works through ITransactable
            ITransactable target = account;
            TransactionResult result = target.Deposit(amount.Value);
            ShowResult(result);

            // UPDATE: save the new balance and log the deposit
            if (result.Success)
            {
                Save(() => _repository.RecordTransaction(account, "Deposit", amount.Value, 0m),
                     "UPDATE Accounts (new balance), INSERT Transactions (deposit).");
            }
        }

        private void MakeWithdrawal()
        {
            (Customer, Account)? pick = PickCustomerAndAccount();
            if (pick == null)
            {
                return;
            }
            Account account = pick.Value.Item2;

            decimal? amount = InputHelper.ReadAmount("Withdrawal amount");
            if (amount == null)
            {
                return;
            }

            // INTERFACE + POLYMORPHISM: the Checking, Savings, or CD rules run
            // depending on which account was picked. No type checks here.
            ITransactable target = account;

            TransactionResult check = target.ValidateWithdrawal(amount.Value);
            if (!check.Success)
            {
                ShowResult(check);
                return;
            }
            if (check.Message.Length > 0)
            {
                ConsoleUI.ShowWarning(check.Message);
            }

            if (!InputHelper.ReadYesNo($"Withdraw {amount.Value:C} from {target.AccountNumber}?"))
            {
                ConsoleUI.ShowWarning("Withdrawal cancelled. No changes made.");
                return;
            }

            TransactionResult result = target.Withdraw(amount.Value);
            ShowResult(result);

            // UPDATE: save the new balance (and the Savings withdrawal count)
            // and log the withdrawal with any fee or penalty
            if (result.Success)
            {
                Save(() => _repository.RecordTransaction(account, "Withdrawal", -amount.Value, result.FeeCharged),
                     "UPDATE Accounts (new balance), INSERT Transactions (withdrawal).");
            }
        }

        private void RunMonthEnd()
        {
            TableFormatter.PrintInterestPreview(_bank);
            Console.WriteLine();

            if (!InputHelper.ReadYesNo("Run month-end processing for every account now?"))
            {
                ConsoleUI.ShowWarning("Month-end not run. No changes made.");
                return;
            }

            ConsoleUI.ShowSectionTitle("Month-end results");
            string row = "  {0,-18} {1,-11} {2,-9} {3}";
            Console.WriteLine(string.Format(row, "Customer", "Account #", "Type", "Result"));
            ConsoleUI.Line('-');

            int processed = 0;
            int saved = 0;
            decimal fees = 0m;
            foreach (Customer customer in _bank.Customers)
            {
                foreach (Account account in customer.Accounts)
                {
                    // ABSTRACTION: ProcessMonthEnd() is abstract in Account.
                    // Each account type supplies its own version (fee for
                    // Checking, interest for Savings and CD), and this loop
                    // runs them all without knowing which type each one is.
                    decimal before = account.Balance;
                    TransactionResult result = account.ProcessMonthEnd();
                    fees += result.FeeCharged;
                    processed++;
                    Console.WriteLine(string.Format(row, customer.FullName, account.AccountNumber, account.AccountType, result.Message));

                    // UPDATE: save each account's new balance and log it
                    decimal change = account.Balance - before;
                    string type = change > 0 ? "Interest" : change < 0 ? "Monthly fee" : "Fee waived";
                    if (Save(() => _repository.RecordTransaction(account, type, change, 0m), null))
                    {
                        saved++;
                    }
                }
            }

            ConsoleUI.Line('-');
            ConsoleUI.ShowSuccess($"Month-end complete for {processed} accounts. Monthly fees charged: {fees:C}");
            ConsoleUI.ShowDatabase($"UPDATE Accounts and INSERT Transactions for {saved} of {processed} accounts.");
        }

        private void AddCustomer()
        {
            Console.WriteLine("  Enter the new customer's details.");
            Console.WriteLine();

            string? first = InputHelper.ReadText("First name", Validators.Name, "Use letters only (spaces, hyphens, and apostrophes are fine).");
            if (first == null) return;
            string? last = InputHelper.ReadText("Last name", Validators.Name, "Use letters only (spaces, hyphens, and apostrophes are fine).");
            if (last == null) return;
            string? phone = InputHelper.ReadText("Phone", Validators.Phone, "Enter a 10-digit phone number, like 864-555-0142.");
            if (phone == null) return;
            string? email = InputHelper.ReadText("Email", Validators.Email, "Enter an email address, like name@example.com.");
            if (email == null) return;
            string? street = InputHelper.ReadText("Street", Validators.Street, "Keep the street under 60 characters.");
            if (street == null) return;
            string? city = InputHelper.ReadText("City", Validators.City, "Use letters only for the city.");
            if (city == null) return;
            string? state = InputHelper.ReadText("State (2 letters)", Validators.State, "Use the 2-letter state code, like SC.");
            if (state == null) return;
            string? zip = InputHelper.ReadText("ZIP code", Validators.Zip, "Enter a 5-digit ZIP code.");
            if (zip == null) return;

            // CONSTRUCTOR: a new Address object built from the input
            Address address = new Address(street, city, state, zip);

            Console.WriteLine();
            Console.WriteLine($"  New customer: {first} {last}, {phone}, {email}");
            Console.WriteLine($"  Address:      {address}");
            if (!InputHelper.ReadYesNo("Add this customer?"))
            {
                ConsoleUI.ShowWarning("Customer not added.");
                return;
            }

            Customer customer = _bank.AddNewCustomer(first, last, phone, email, address);

            // CREATE: insert the customer row. If the save fails, take the
            // customer back out so the screen and the database still match.
            Console.WriteLine();
            if (!Save(() => _repository.AddCustomer(customer), null))
            {
                _bank.RemoveCustomer(customer.CustomerId);
                return;
            }
            ConsoleUI.ShowSuccess($"Added customer #{customer.CustomerId} {customer.FullName}.");
            ConsoleUI.ShowDatabase("INSERT INTO Customers.");
            Console.WriteLine();

            if (InputHelper.ReadYesNo($"Open an account for {customer.FirstName} now?"))
            {
                OpenAccountFor(customer);
            }
        }

        private void UpdateCustomer()
        {
            Customer? customer = PickCustomer();
            if (customer == null)
            {
                return;
            }

            Console.WriteLine();
            TableFormatter.PrintCustomerCard(customer);
            Console.WriteLine("  Type a new value, or press Enter to keep the value in [brackets].");
            Console.WriteLine();

            Address current = customer.MailingAddress;
            string first = InputHelper.ReadText("First name", Validators.Name, "Use letters only.", customer.FirstName)!;
            string last = InputHelper.ReadText("Last name", Validators.Name, "Use letters only.", customer.LastName)!;
            string phone = InputHelper.ReadText("Phone", Validators.Phone, "Enter a 10-digit phone number.", customer.Phone)!;
            string email = InputHelper.ReadText("Email", Validators.Email, "Enter an email address, like name@example.com.", customer.Email)!;
            string street = InputHelper.ReadText("Street", Validators.Street, "Keep the street under 60 characters.", current.Street)!;
            string city = InputHelper.ReadText("City", Validators.City, "Use letters only for the city.", current.City)!;
            string state = InputHelper.ReadText("State", Validators.State, "Use the 2-letter state code, like SC.", current.State)!;
            string zip = InputHelper.ReadText("ZIP code", Validators.Zip, "Enter a 5-digit ZIP code.", current.ZipCode)!;

            // CONSTRUCTOR: Address has no setters, so a move means a new Address
            Address updated = new Address(street, city, state, zip);

            Console.WriteLine();
            if (!InputHelper.ReadYesNo($"Save these changes for customer #{customer.CustomerId}?"))
            {
                ConsoleUI.ShowWarning("No changes made.");
                return;
            }

            // ACCESS: the customer's properties have private setters, so this
            // method is the only way to change them
            // Kept so the change can be undone if the database save fails
            (string, string, string, string, Address) previous =
                (customer.FirstName, customer.LastName, customer.Phone, customer.Email, customer.MailingAddress);
            customer.UpdateDetails(first, last, phone, email, updated);

            // UPDATE: write the changed details to the Customers row
            Console.WriteLine();
            if (!Save(() => _repository.UpdateCustomer(customer), null))
            {
                customer.UpdateDetails(previous.Item1, previous.Item2, previous.Item3, previous.Item4, previous.Item5);
                return;
            }
            ConsoleUI.ShowSuccess($"Customer #{customer.CustomerId} updated.");
            ConsoleUI.ShowDatabase("UPDATE Customers.");
            Console.WriteLine();
            TableFormatter.PrintCustomerCard(customer);
        }

        private void OpenAccount()
        {
            Customer? customer = PickCustomer();
            if (customer != null)
            {
                Console.WriteLine();
                OpenAccountFor(customer);
            }
        }

        private void OpenAccountFor(Customer customer)
        {
            Console.WriteLine($"  Account types for {customer.FullName}:");
            Console.WriteLine($"    [1]  Checking   minimum opening deposit {CheckingAccount.MinimumOpeningDeposit,9:C}   $500 overdraft, $12/mo fee waived at $1,500");
            Console.WriteLine($"    [2]  Savings    minimum opening deposit {SavingsAccount.MinimumOpeningDeposit,9:C}   4.25% APY, 6 withdrawals per month");
            Console.WriteLine($"    [3]  CD         minimum opening deposit {CertificateOfDeposit.MinimumOpeningDeposit,9:C}   fixed term and rate");
            Console.WriteLine();

            int? type = InputHelper.ReadIntInRange("Pick an account type", 1, 3);
            if (type == null)
            {
                return;
            }

            int term = 0;
            if (type == 3)
            {
                IReadOnlyList<int> terms = CertificateOfDeposit.AvailableTerms;
                Console.WriteLine();
                for (int i = 0; i < terms.Count; i++)
                {
                    Console.WriteLine($"    [{i + 1}]  {terms[i],2}-month term at {CertificateOfDeposit.RateForTerm(terms[i]):P2}");
                }
                Console.WriteLine();
                int? termPick = InputHelper.ReadIntInRange("Pick a term", 1, terms.Count);
                if (termPick == null)
                {
                    return;
                }
                term = terms[termPick.Value - 1];
            }

            decimal minimum = type switch
            {
                1 => CheckingAccount.MinimumOpeningDeposit,
                2 => SavingsAccount.MinimumOpeningDeposit,
                _ => CertificateOfDeposit.MinimumOpeningDeposit,
            };

            decimal? deposit;
            while (true)
            {
                deposit = InputHelper.ReadAmount("Opening deposit");
                if (deposit == null)
                {
                    return;
                }
                if (deposit >= minimum)
                {
                    break;
                }
                ConsoleUI.ShowError($"This account type needs at least {minimum:C} to open.");
            }

            string prefix = type switch
            {
                1 => CheckingAccount.NumberPrefix,
                2 => SavingsAccount.NumberPrefix,
                _ => CertificateOfDeposit.NumberPrefix,
            };
            string number = _bank.NextAccountNumber(prefix);

            if (!InputHelper.ReadYesNo($"Open account {number} for {customer.FullName} with {deposit.Value:C}?"))
            {
                ConsoleUI.ShowWarning("Account not opened.");
                return;
            }

            // CONSTRUCTORS: the short "new account" constructor of each type.
            // It chains to the full constructor with today's date and the
            // bank's standard terms for that account type.
            // ABSTRACTION: the variable is the abstract type Account; the
            // object is always one of the concrete types.
            Account account = type switch
            {
                1 => new CheckingAccount(number, deposit.Value),
                2 => new SavingsAccount(number, deposit.Value),
                _ => new CertificateOfDeposit(number, deposit.Value, term),
            };

            customer.AddAccount(account);

            // CREATE: insert the account row and its opening deposit row
            Console.WriteLine();
            if (!Save(() => _repository.AddAccount(account, customer.CustomerId), null))
            {
                customer.RemoveAccount(account.AccountNumber);
                return;
            }
            ConsoleUI.ShowSuccess($"Opened {account.AccountType} account {account.AccountNumber} for {customer.FullName}. Balance: {account.FormattedBalance}");
            Console.WriteLine($"    Terms: {account.GetFeatureSummary()}");
            ConsoleUI.ShowDatabase("INSERT INTO Accounts, INSERT INTO Transactions (opening deposit).");
        }

        private void CloseAccount()
        {
            (Customer, Account)? pick = PickCustomerAndAccount();
            if (pick == null)
            {
                return;
            }
            Customer customer = pick.Value.Item1;
            Account account = pick.Value.Item2;

            if (account.Balance < 0)
            {
                ConsoleUI.ShowError($"{account.AccountNumber} is overdrawn ({account.FormattedBalance}). Bring it to $0.00 before closing.");
                return;
            }

            // POLYMORPHISM: the CD's version takes out its early-withdrawal
            // penalty; every other account pays out the full balance
            decimal payout = account.GetClosingPayout();
            if (payout < account.Balance)
            {
                ConsoleUI.ShowWarning($"Closing before maturity costs a {account.Balance - payout:C} early-withdrawal penalty.");
            }
            Console.WriteLine($"  Closing {account.AccountNumber} pays out {payout:C} to {customer.FullName} by check.");

            if (!InputHelper.ReadYesNo($"Close {account.AccountNumber} permanently?"))
            {
                ConsoleUI.ShowWarning("Account not closed.");
                return;
            }

            // DELETE: remove the row from the database first, then from the
            // customer, so a failed delete leaves both unchanged
            Console.WriteLine();
            if (!Save(() => _repository.DeleteAccount(account.AccountNumber), null))
            {
                return;
            }
            customer.RemoveAccount(account.AccountNumber);
            ConsoleUI.ShowSuccess($"Closed {account.AccountNumber}. {payout:C} paid out. {customer.FullName} now has {customer.Accounts.Count} account(s).");
            ConsoleUI.ShowDatabase("DELETE FROM Accounts. Its transaction history was removed by ON DELETE CASCADE.");
        }

        private void RemoveCustomer()
        {
            Customer? customer = PickCustomer();
            if (customer == null)
            {
                return;
            }

            Console.WriteLine();
            TableFormatter.PrintCustomerCard(customer);

            // A customer with open accounts can't be removed. The database
            // enforces this too through the Accounts foreign key.
            if (customer.Accounts.Count > 0)
            {
                ConsoleUI.ShowError($"{customer.FullName} still has {customer.Accounts.Count} open account(s). Close them first with option 11.");
                return;
            }

            if (!InputHelper.ReadYesNo($"Remove customer #{customer.CustomerId} {customer.FullName} permanently?"))
            {
                ConsoleUI.ShowWarning("Customer not removed.");
                return;
            }

            // DELETE: database first, then the in-memory bank
            Console.WriteLine();
            if (!Save(() => _repository.DeleteCustomer(customer.CustomerId), null))
            {
                return;
            }
            _bank.RemoveCustomer(customer.CustomerId);
            ConsoleUI.ShowSuccess($"Removed customer #{customer.CustomerId} {customer.FullName}.");
            ConsoleUI.ShowDatabase("DELETE FROM Customers.");
        }

        // READ: an account's full history, straight from the Transactions table
        private void ShowTransactionHistory()
        {
            (Customer, Account)? pick = PickCustomerAndAccount();
            if (pick == null)
            {
                return;
            }
            Account account = pick.Value.Item2;

            IReadOnlyList<TransactionRecord> records = _repository.GetTransactions(account.AccountNumber);
            ConsoleUI.ShowSectionTitle($"History for {account.AccountNumber} ({account.AccountType}, {pick.Value.Item1.FullName})");
            TableFormatter.PrintTransactions(records);
            ConsoleUI.Line('-');
            Console.WriteLine($"  {records.Count} transactions. Current balance: {account.FormattedBalance}");
            ConsoleUI.ShowDatabase($"SELECT FROM Transactions WHERE AccountNumber = '{account.AccountNumber}'.");
        }

        // READ: where the data lives, how much is in each table, and the
        // latest activity across every account
        private void ShowDatabaseInfo()
        {
            FileInfo file = new FileInfo(_repository.DatabasePath);
            Console.WriteLine($"  Database file:   {file.FullName}");
            Console.WriteLine($"  File size:       {file.Length / 1024.0:N1} KB");
            Console.WriteLine($"  SQLite version:  {_repository.GetSqliteVersion()}");
            Console.WriteLine("  Tables:          Customers, Accounts, Transactions (foreign keys on)");
            Console.WriteLine();
            TableFormatter.PrintTableCounts(_repository.GetTableCounts());

            ConsoleUI.ShowSectionTitle("Most recent activity (last 8 transactions)");
            TableFormatter.PrintTransactions(_repository.GetRecentTransactions(8));
        }

        // Asks for a customer ID until it matches a customer or the user cancels
        private Customer? PickCustomer()
        {
            TableFormatter.PrintCustomerDirectory(_bank);
            Console.WriteLine();

            while (true)
            {
                int? id = InputHelper.ReadInt("Enter a customer ID");
                if (id == null)
                {
                    return null;
                }

                Customer? customer = _bank.FindCustomer(id.Value);
                if (customer != null)
                {
                    return customer;
                }

                ConsoleUI.ShowError($"No customer with ID {id}. Pick an ID from the list above.");
            }
        }

        private (Customer, Account)? PickCustomerAndAccount()
        {
            Customer? customer = PickCustomer();
            if (customer == null)
            {
                return null;
            }

            if (customer.Accounts.Count == 0)
            {
                ConsoleUI.ShowError($"{customer.FullName} has no open accounts.");
                return null;
            }

            Console.WriteLine();
            Console.WriteLine($"  Accounts for {customer.FullName}:");
            TableFormatter.PrintAccountPicker(customer);

            int? pick = InputHelper.ReadIntInRange("Pick an account", 1, customer.Accounts.Count);
            return pick == null ? null : (customer, customer.Accounts[pick.Value - 1]);
        }

        // Runs one repository call. On success it shows which SQL ran; on any
        // database error it shows the reason and returns false so the screen
        // can undo its in-memory change. This is the one place the app
        // catches database errors, so a failed save never crashes the menu.
        private static bool Save(Action save, string? databaseMessage)
        {
            try
            {
                save();
                if (databaseMessage != null)
                {
                    ConsoleUI.ShowDatabase(databaseMessage);
                }
                return true;
            }
            catch (Exception ex)
            {
                ConsoleUI.ShowError($"Database error: {ex.Message} The change was not saved.");
                return false;
            }
        }

        // ACCESS: private static. It doesn't use any BankApp data.
        private static void ShowResult(TransactionResult result)
        {
            Console.WriteLine();
            if (result.Success)
            {
                ConsoleUI.ShowSuccess(result.Message);
            }
            else
            {
                ConsoleUI.ShowError(result.Message);
            }
        }
    }
}
