/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    12/06/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 4
 *
 * Purpose: TransactionRecord is one row of an account's history, as stored
 *          in the Transactions table: a deposit, withdrawal, fee, interest
 *          posting, or opening deposit, with the balance it left behind.
 */

namespace BankManager.Models
{
    public class TransactionRecord
    {
        // ACCESS: every property is get-only. A posted transaction is a
        // permanent record, so nothing can change it after it is created.
        public int TransactionId { get; }
        public string AccountNumber { get; }
        public DateTime PostedAt { get; }
        public string Type { get; }

        // Signed change to the balance before any fee: positive for money in,
        // negative for money out. Balance after = previous + Amount - Fee.
        public decimal Amount { get; }
        public decimal Fee { get; }
        public decimal BalanceAfter { get; }

        // CONSTRUCTOR: the only way to set the values. TransactionId is 0 for
        // a record that has not been saved yet; SQLite assigns the real ID.
        public TransactionRecord(int transactionId, string accountNumber, DateTime postedAt,
                                 string type, decimal amount, decimal fee, decimal balanceAfter)
        {
            if (string.IsNullOrWhiteSpace(accountNumber))
            {
                throw new ArgumentException("An account number is required.", nameof(accountNumber));
            }

            TransactionId = transactionId;
            AccountNumber = accountNumber;
            PostedAt = postedAt;
            Type = type;
            Amount = amount;
            Fee = fee;
            BalanceAfter = balanceAfter;
        }
    }
}
