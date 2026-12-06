/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    12/06/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 4
 *
 * Purpose: Account is the ABSTRACT BASE CLASS for every account type the
 *          bank offers. It holds what all accounts share (number, balance,
 *          open date), implements ITransactable, and declares the abstract
 *          members every account type must supply. Nobody opens a "general"
 *          account, so Account itself can never be created; only
 *          CheckingAccount, SavingsAccount, and CertificateOfDeposit can.
 */

using System.Globalization;
using BankManager.Interfaces;

namespace BankManager.Models
{
    // ABSTRACTION: "abstract" means Account cannot be instantiated with
    // "new Account(...)". It exists only to be inherited.
    // INHERITANCE: Checking, Savings, and CD derive from this class.
    // INTERFACE: Account implements ITransactable for every account type.
    public abstract class Account : ITransactable
    {
        // ACCESS: protected so derived classes can format money the same way;
        // nothing outside the account classes needs it.
        protected static readonly CultureInfo Usd = CultureInfo.GetCultureInfo("en-US");

        // ACCESS: public read-only. The number and open date never change
        // after the account is created, so there is no setter at all.
        public string AccountNumber { get; }
        public DateTime DateOpened { get; }

        // ACCESS: anyone can read the balance, but the setter is private.
        // Even derived classes must go through Credit() and Debit() below,
        // so every balance change passes through one checked path.
        public decimal Balance { get; private set; }

        // CONSTRUCTOR: protected, so only derived classes can call it through
        // ": base(...)". It validates the values every account needs.
        protected Account(string accountNumber, decimal openingBalance, DateTime dateOpened)
        {
            if (string.IsNullOrWhiteSpace(accountNumber))
            {
                throw new ArgumentException("An account number is required.", nameof(accountNumber));
            }

            AccountNumber = accountNumber;
            Balance = openingBalance;
            DateOpened = dateOpened;
        }

        // ABSTRACTION: every account type must name itself.
        public abstract string AccountType { get; }

        // ABSTRACTION: every account type must describe its own terms for the
        // Details column of the account tables.
        public abstract string GetFeatureSummary();

        // ABSTRACTION: every account type must define what happens to it at
        // the end of the month (fees for Checking, interest for Savings and
        // CD). The compiler refuses to build a new account type that forgets
        // this, and the month-end screen can process every account in one
        // loop without knowing which type each one is.
        public abstract TransactionResult ProcessMonthEnd();

        // INTERFACE: ITransactable.Deposit. Deposits follow the same rule for
        // every account type, so this one is not virtual.
        public TransactionResult Deposit(decimal amount)
        {
            if (amount <= 0)
            {
                return TransactionResult.Fail("Deposit amount must be greater than zero.");
            }

            Credit(amount);
            return TransactionResult.Ok($"Deposited {Money(amount)} into {AccountNumber}. New balance: {FormattedBalance}");
        }

        // INTERFACE: ITransactable.ValidateWithdrawal.
        // POLYMORPHISM: virtual, so each derived class can replace these rules.
        // The base rule is "no overdrafts", which Savings reuses through base.
        public virtual TransactionResult ValidateWithdrawal(decimal amount)
        {
            if (amount <= 0)
            {
                return TransactionResult.Fail("Withdrawal amount must be greater than zero.");
            }

            if (amount > Balance)
            {
                return TransactionResult.Fail($"Insufficient funds. Available balance: {FormattedBalance}");
            }

            return TransactionResult.Ok(string.Empty);
        }

        // INTERFACE: ITransactable.Withdraw.
        // POLYMORPHISM: ValidateWithdrawal() is a virtual call, so this one
        // method applies Checking, Savings, or CD rules automatically.
        public virtual TransactionResult Withdraw(decimal amount)
        {
            TransactionResult check = ValidateWithdrawal(amount);
            if (!check.Success)
            {
                return check;
            }

            Debit(amount + check.FeeCharged);
            string message = $"Withdrew {Money(amount)} from {AccountNumber}. New balance: {FormattedBalance}";
            if (check.FeeCharged > 0)
            {
                message += $" (includes {Money(check.FeeCharged)} {check.FeeName})";
            }
            return TransactionResult.Ok(message, check.FeeCharged, check.FeeName);
        }

        // What the customer receives if the account is closed today.
        // POLYMORPHISM: virtual; the CD overrides it to take out the
        // early-withdrawal penalty before maturity.
        public virtual decimal GetClosingPayout()
        {
            return Balance;
        }

        public string FormattedBalance => Money(Balance);

        // ACCESS: protected. Only account classes may add or remove money,
        // and only through these two methods.
        protected void Credit(decimal amount)
        {
            Balance += amount;
        }

        protected void Debit(decimal amount)
        {
            Balance -= amount;
        }

        // ACCESS: protected helper shared by the derived classes
        protected static string Money(decimal value) => value.ToString("C", Usd);
    }
}
