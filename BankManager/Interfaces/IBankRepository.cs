/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    12/06/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 4
 *
 * Purpose: IBankRepository is the contract for saving and loading the bank.
 *          It lists every CRUD operation the application needs. BankApp
 *          only talks to this interface, so it never sees SQL and would
 *          work the same with any other storage behind it.
 */

using BankManager.Models;

namespace BankManager.Interfaces
{
    // INTERFACE + ABSTRACTION: says WHAT can be stored and loaded, not HOW.
    // SqliteBankRepository supplies the "how" with SQLite.
    public interface IBankRepository
    {
        // Full path of the database file, shown on the database screen
        string DatabasePath { get; }

        // True when this run created the database and loaded the sample data
        bool CreatedNewDatabase { get; }

        // READ: builds the whole bank (customers, addresses, accounts)
        Bank LoadBank();

        // CREATE
        void AddCustomer(Customer customer);
        void AddAccount(Account account, int customerId);

        // UPDATE: customer details, and an account's balance after a
        // deposit, withdrawal, fee, or interest posting (logged as history)
        void UpdateCustomer(Customer customer);
        void RecordTransaction(Account account, string type, decimal amount, decimal fee);

        // DELETE
        void DeleteAccount(string accountNumber);
        void DeleteCustomer(int customerId);

        // READ: history and database details for the display screens
        IReadOnlyList<TransactionRecord> GetTransactions(string accountNumber);
        IReadOnlyList<TransactionRecord> GetRecentTransactions(int count);
        IReadOnlyList<(string Table, int Rows)> GetTableCounts();
        string GetSqliteVersion();
    }
}
