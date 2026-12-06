/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    12/06/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 4
 *
 * Purpose: SqliteBankRepository stores the bank in a SQLite database file
 *          (cedar_ledger.db) and performs every CRUD operation:
 *            Create  INSERT a customer, an account, or a transaction row
 *            Read    SELECT the whole bank, an account's history, row counts
 *            Update  UPDATE customer details and account balances
 *            Delete  DELETE an account (its history goes with it) or a
 *                    customer with no open accounts
 *          The first run creates the three tables and fills them with the
 *          sample data. Every query uses parameters ($name), never string
 *          building, so user input can't change the SQL.
 */

using System.Globalization;
using BankManager.Interfaces;
using BankManager.Models;
using Microsoft.Data.Sqlite;

namespace BankManager.Data
{
    // INTERFACE: implements IBankRepository, so BankApp can use it without
    // knowing anything about SQLite.
    public class SqliteBankRepository : IBankRepository
    {
        private const string BankName = "Cedar Ledger Bank";
        private const string DateFormat = "yyyy-MM-dd";
        private const string TimestampFormat = "yyyy-MM-dd HH:mm:ss";

        // ACCESS: private and readonly. Only this class opens connections,
        // and the database it points at can't change after construction.
        private readonly string _connectionString;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        // Money and rates are stored as TEXT (for example "2847.16" and
        // "0.0425"). SQLite has no decimal type, and a REAL column would
        // round some cents, so TEXT keeps every value exact.
        // Foreign keys: an account must belong to a real customer, a
        // customer with accounts can't be deleted, and deleting an account
        // deletes its transaction history (ON DELETE CASCADE).
        private const string SchemaSql = @"
            CREATE TABLE IF NOT EXISTS Customers (
                CustomerId  INTEGER PRIMARY KEY,
                FirstName   TEXT NOT NULL,
                LastName    TEXT NOT NULL,
                Phone       TEXT NOT NULL,
                Email       TEXT NOT NULL,
                Street      TEXT NOT NULL,
                City        TEXT NOT NULL,
                State       TEXT NOT NULL,
                ZipCode     TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Accounts (
                AccountNumber           TEXT PRIMARY KEY,
                CustomerId              INTEGER NOT NULL REFERENCES Customers(CustomerId),
                AccountType             TEXT NOT NULL CHECK (AccountType IN ('Checking', 'Savings', 'CD')),
                Balance                 TEXT NOT NULL,
                DateOpened              TEXT NOT NULL,
                OverdraftLimit          TEXT,
                MonthlyFee              TEXT,
                FeeWaiverBalance        TEXT,
                InterestRate            TEXT,
                MonthlyWithdrawalLimit  INTEGER,
                WithdrawalsThisMonth    INTEGER,
                TermMonths              INTEGER
            );

            CREATE TABLE IF NOT EXISTS Transactions (
                TransactionId  INTEGER PRIMARY KEY AUTOINCREMENT,
                AccountNumber  TEXT NOT NULL REFERENCES Accounts(AccountNumber) ON DELETE CASCADE,
                PostedAt       TEXT NOT NULL,
                Type           TEXT NOT NULL,
                Amount         TEXT NOT NULL,
                Fee            TEXT NOT NULL,
                BalanceAfter   TEXT NOT NULL
            );";

        // CONSTRUCTOR: takes the database file name. "Foreign Keys=True"
        // turns on SQLite's foreign key checks for every connection.
        public SqliteBankRepository(string databaseFile)
        {
            if (string.IsNullOrWhiteSpace(databaseFile))
            {
                throw new ArgumentException("A database file name is required.", nameof(databaseFile));
            }

            DatabasePath = Path.GetFullPath(databaseFile);
            _connectionString = $"Data Source={DatabasePath};Foreign Keys=True";
        }

        // ACCESS: public to read, private to set. Only this class decides
        // where the file is and whether it was just created.
        public string DatabasePath { get; }
        public bool CreatedNewDatabase { get; private set; }

        // ---------------------------------------------------------------- READ

        // Creates the tables if needed, seeds the sample data on the first
        // run, then rebuilds every Customer and Account object from the rows.
        public Bank LoadBank()
        {
            using SqliteConnection connection = OpenConnection();
            Execute(connection, null, SchemaSql);

            if (CountRows(connection, "Customers") == 0)
            {
                SeedSampleData(connection);
                CreatedNewDatabase = true;
            }

            List<Customer> customers = new List<Customer>();
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = @"
                    SELECT CustomerId, FirstName, LastName, Phone, Email, Street, City, State, ZipCode
                    FROM Customers
                    ORDER BY CustomerId";

                using SqliteDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    // COMPOSITION: each Customer is rebuilt with its Address
                    Address address = new Address(reader.GetString(5), reader.GetString(6), reader.GetString(7), reader.GetString(8));
                    customers.Add(new Customer(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                                               reader.GetString(3), reader.GetString(4), address));
                }
            }

            using (SqliteCommand command = connection.CreateCommand())
            {
                // rowid keeps accounts in the order they were opened
                command.CommandText = @"
                    SELECT AccountNumber, CustomerId, AccountType, Balance, DateOpened,
                           OverdraftLimit, MonthlyFee, FeeWaiverBalance, InterestRate,
                           MonthlyWithdrawalLimit, WithdrawalsThisMonth, TermMonths
                    FROM Accounts
                    ORDER BY CustomerId, rowid";

                using SqliteDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    Customer owner = customers.First(c => c.CustomerId == reader.GetInt32(1));
                    owner.AddAccount(BuildAccount(reader));
                }
            }

            // CONSTRUCTOR: the Bank constructor that takes existing customers
            return new Bank(BankName, customers);
        }

        public IReadOnlyList<TransactionRecord> GetTransactions(string accountNumber)
        {
            using SqliteConnection connection = OpenConnection();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = @"
                SELECT TransactionId, AccountNumber, PostedAt, Type, Amount, Fee, BalanceAfter
                FROM Transactions
                WHERE AccountNumber = $number
                ORDER BY TransactionId";
            AddParameter(command, "$number", accountNumber);
            return ReadTransactions(command);
        }

        public IReadOnlyList<TransactionRecord> GetRecentTransactions(int count)
        {
            using SqliteConnection connection = OpenConnection();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = @"
                SELECT TransactionId, AccountNumber, PostedAt, Type, Amount, Fee, BalanceAfter
                FROM Transactions
                ORDER BY TransactionId DESC
                LIMIT $count";
            AddParameter(command, "$count", count);
            return ReadTransactions(command);
        }

        public IReadOnlyList<(string Table, int Rows)> GetTableCounts()
        {
            using SqliteConnection connection = OpenConnection();
            return new List<(string, int)>
            {
                ("Customers", CountRows(connection, "Customers")),
                ("Accounts", CountRows(connection, "Accounts")),
                ("Transactions", CountRows(connection, "Transactions")),
            };
        }

        public string GetSqliteVersion()
        {
            using SqliteConnection connection = OpenConnection();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT sqlite_version()";
            return Convert.ToString(command.ExecuteScalar(), Invariant) ?? "unknown";
        }

        // -------------------------------------------------------------- CREATE

        public void AddCustomer(Customer customer)
        {
            using SqliteConnection connection = OpenConnection();
            InsertCustomer(connection, null, customer);
        }

        // Inserts the account and its "Opening deposit" history row together.
        // The SQLite transaction means both rows are saved, or neither is.
        public void AddAccount(Account account, int customerId)
        {
            using SqliteConnection connection = OpenConnection();
            using SqliteTransaction transaction = connection.BeginTransaction();

            InsertAccount(connection, transaction, account, customerId);
            InsertTransaction(connection, transaction, new TransactionRecord(
                0, account.AccountNumber, DateTime.Now, "Opening deposit", account.Balance, 0m, account.Balance));

            transaction.Commit();
        }

        // -------------------------------------------------------------- UPDATE

        public void UpdateCustomer(Customer customer)
        {
            using SqliteConnection connection = OpenConnection();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = @"
                UPDATE Customers
                SET FirstName = $first, LastName = $last, Phone = $phone, Email = $email,
                    Street = $street, City = $city, State = $state, ZipCode = $zip
                WHERE CustomerId = $id";
            AddCustomerParameters(command, customer);
            command.ExecuteNonQuery();
        }

        // Saves the account's new balance (and the Savings withdrawal count)
        // and logs the transaction, inside one SQLite transaction.
        public void RecordTransaction(Account account, string type, decimal amount, decimal fee)
        {
            using SqliteConnection connection = OpenConnection();
            using SqliteTransaction transaction = connection.BeginTransaction();

            using (SqliteCommand command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"
                    UPDATE Accounts
                    SET Balance = $balance, WithdrawalsThisMonth = $withdrawals
                    WHERE AccountNumber = $number";
                AddParameter(command, "$balance", ToText(account.Balance));
                AddParameter(command, "$withdrawals", (account as SavingsAccount)?.WithdrawalsThisMonth);
                AddParameter(command, "$number", account.AccountNumber);

                if (command.ExecuteNonQuery() != 1)
                {
                    throw new InvalidOperationException($"Account {account.AccountNumber} is not in the database.");
                }
            }

            InsertTransaction(connection, transaction, new TransactionRecord(
                0, account.AccountNumber, DateTime.Now, type, amount, fee, account.Balance));

            transaction.Commit();
        }

        // -------------------------------------------------------------- DELETE

        // ON DELETE CASCADE removes the account's transaction rows too
        public void DeleteAccount(string accountNumber)
        {
            using SqliteConnection connection = OpenConnection();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Accounts WHERE AccountNumber = $number";
            AddParameter(command, "$number", accountNumber);
            command.ExecuteNonQuery();
        }

        // The foreign key blocks this if the customer still has accounts
        public void DeleteCustomer(int customerId)
        {
            using SqliteConnection connection = OpenConnection();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Customers WHERE CustomerId = $id";
            AddParameter(command, "$id", customerId);
            command.ExecuteNonQuery();
        }

        // ----------------------------------------------------- private helpers
        // ACCESS: everything below is private. It is the SQL detail that the
        // IBankRepository interface keeps hidden from the rest of the app.

        private SqliteConnection OpenConnection()
        {
            SqliteConnection connection = new SqliteConnection(_connectionString);
            connection.Open();
            return connection;
        }

        // First run only: the sample customers, accounts, and history go in
        // as one SQLite transaction.
        private static void SeedSampleData(SqliteConnection connection)
        {
            Bank sample = SampleData.CreateBank();
            using SqliteTransaction transaction = connection.BeginTransaction();

            foreach (Customer customer in sample.Customers)
            {
                InsertCustomer(connection, transaction, customer);
                foreach (Account account in customer.Accounts)
                {
                    InsertAccount(connection, transaction, account, customer.CustomerId);
                }
            }

            foreach (TransactionRecord record in SampleData.CreateHistory(sample))
            {
                InsertTransaction(connection, transaction, record);
            }

            transaction.Commit();
        }

        private static void InsertCustomer(SqliteConnection connection, SqliteTransaction? transaction, Customer customer)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"
                INSERT INTO Customers (CustomerId, FirstName, LastName, Phone, Email, Street, City, State, ZipCode)
                VALUES ($id, $first, $last, $phone, $email, $street, $city, $state, $zip)";
            AddCustomerParameters(command, customer);
            command.ExecuteNonQuery();
        }

        private static void AddCustomerParameters(SqliteCommand command, Customer customer)
        {
            AddParameter(command, "$id", customer.CustomerId);
            AddParameter(command, "$first", customer.FirstName);
            AddParameter(command, "$last", customer.LastName);
            AddParameter(command, "$phone", customer.Phone);
            AddParameter(command, "$email", customer.Email);
            AddParameter(command, "$street", customer.MailingAddress.Street);
            AddParameter(command, "$city", customer.MailingAddress.City);
            AddParameter(command, "$state", customer.MailingAddress.State);
            AddParameter(command, "$zip", customer.MailingAddress.ZipCode);
        }

        // Each account type has its own columns. Columns that don't apply to
        // a type stay NULL (a CD has no overdraft limit, for example).
        private static void InsertAccount(SqliteConnection connection, SqliteTransaction? transaction, Account account, int customerId)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"
                INSERT INTO Accounts (AccountNumber, CustomerId, AccountType, Balance, DateOpened,
                                      OverdraftLimit, MonthlyFee, FeeWaiverBalance, InterestRate,
                                      MonthlyWithdrawalLimit, WithdrawalsThisMonth, TermMonths)
                VALUES ($number, $customer, $type, $balance, $opened,
                        $overdraft, $fee, $waiver, $rate, $limit, $withdrawals, $term)";

            AddParameter(command, "$number", account.AccountNumber);
            AddParameter(command, "$customer", customerId);
            AddParameter(command, "$type", account.AccountType);
            AddParameter(command, "$balance", ToText(account.Balance));
            AddParameter(command, "$opened", account.DateOpened.ToString(DateFormat, Invariant));

            CheckingAccount? checking = account as CheckingAccount;
            SavingsAccount? savings = account as SavingsAccount;
            CertificateOfDeposit? cd = account as CertificateOfDeposit;

            AddParameter(command, "$overdraft", checking == null ? null : ToText(checking.OverdraftLimit));
            AddParameter(command, "$fee", checking == null ? null : ToText(checking.MonthlyFee));
            AddParameter(command, "$waiver", checking == null ? null : ToText(checking.FeeWaiverBalance));
            AddParameter(command, "$rate", savings != null ? ToText(savings.InterestRate)
                                          : cd != null ? ToText(cd.InterestRate) : null);
            AddParameter(command, "$limit", savings?.MonthlyWithdrawalLimit);
            AddParameter(command, "$withdrawals", savings?.WithdrawalsThisMonth);
            AddParameter(command, "$term", cd?.TermMonths);

            command.ExecuteNonQuery();
        }

        private static void InsertTransaction(SqliteConnection connection, SqliteTransaction? transaction, TransactionRecord record)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"
                INSERT INTO Transactions (AccountNumber, PostedAt, Type, Amount, Fee, BalanceAfter)
                VALUES ($number, $posted, $type, $amount, $fee, $after)";
            AddParameter(command, "$number", record.AccountNumber);
            AddParameter(command, "$posted", record.PostedAt.ToString(TimestampFormat, Invariant));
            AddParameter(command, "$type", record.Type);
            AddParameter(command, "$amount", ToText(record.Amount));
            AddParameter(command, "$fee", ToText(record.Fee));
            AddParameter(command, "$after", ToText(record.BalanceAfter));
            command.ExecuteNonQuery();
        }

        // CONSTRUCTORS + ABSTRACTION: turns one Accounts row back into the
        // right concrete class through its full constructor. The return type
        // is the abstract Account, so callers never need to know which type
        // came back.
        private static Account BuildAccount(SqliteDataReader reader)
        {
            string number = reader.GetString(0);
            string type = reader.GetString(2);
            decimal balance = ToDecimal(reader.GetString(3));
            DateTime opened = DateTime.ParseExact(reader.GetString(4), DateFormat, Invariant);

            return type switch
            {
                "Checking" => new CheckingAccount(number, balance, opened,
                    ToDecimal(reader.GetString(5)), ToDecimal(reader.GetString(6)), ToDecimal(reader.GetString(7))),
                "Savings" => new SavingsAccount(number, balance, opened,
                    ToDecimal(reader.GetString(8)), reader.GetInt32(9), reader.GetInt32(10)),
                "CD" => new CertificateOfDeposit(number, balance, opened,
                    ToDecimal(reader.GetString(8)), reader.GetInt32(11)),
                _ => throw new InvalidDataException($"Unknown account type '{type}' for {number}."),
            };
        }

        private static IReadOnlyList<TransactionRecord> ReadTransactions(SqliteCommand command)
        {
            List<TransactionRecord> records = new List<TransactionRecord>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                records.Add(new TransactionRecord(
                    reader.GetInt32(0),
                    reader.GetString(1),
                    DateTime.ParseExact(reader.GetString(2), TimestampFormat, Invariant),
                    reader.GetString(3),
                    ToDecimal(reader.GetString(4)),
                    ToDecimal(reader.GetString(5)),
                    ToDecimal(reader.GetString(6))));
            }
            return records;
        }

        // Table names come from this class only, never from user input
        private static int CountRows(SqliteConnection connection, string table)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = $"SELECT COUNT(*) FROM {table}";
            return Convert.ToInt32(command.ExecuteScalar(), Invariant);
        }

        private static void Execute(SqliteConnection connection, SqliteTransaction? transaction, string sql)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        // C# null becomes SQL NULL
        private static void AddParameter(SqliteCommand command, string name, object? value)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        private static string ToText(decimal value) => value.ToString(Invariant);

        private static decimal ToDecimal(string text) => decimal.Parse(text, NumberStyles.Number, Invariant);
    }
}
