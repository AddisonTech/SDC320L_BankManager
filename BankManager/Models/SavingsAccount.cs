/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    11/29/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 3
 *
 * Purpose: SavingsAccount is a concrete class derived from the abstract
 *          Account class, and it implements IInterestBearing. It earns
 *          interest monthly, does not allow overdrafts, and caps the number
 *          of withdrawals per month.
 */

using BankManager.Interfaces;

namespace BankManager.Models
{
    // INHERITANCE: SavingsAccount "is an" Account
    // INTERFACE: SavingsAccount implements IInterestBearing
    public class SavingsAccount : Account, IInterestBearing
    {
        public const string NumberPrefix = "SAV";
        public const decimal MinimumOpeningDeposit = 100m;

        // ACCESS: private constants, only used to set up a new account
        private const decimal StandardInterestRate = 0.0425m;
        private const int StandardWithdrawalLimit = 6;

        public decimal InterestRate { get; }          // annual rate, 0.0425 = 4.25%
        public int MonthlyWithdrawalLimit { get; }

        // ACCESS: anyone can read the count, only this class changes it
        public int WithdrawalsThisMonth { get; private set; }

        // CONSTRUCTOR 1 (full): every value, including how many withdrawals
        // have been made this month. Used when loading an existing account.
        public SavingsAccount(string accountNumber, decimal balance, DateTime dateOpened,
                              decimal interestRate, int monthlyWithdrawalLimit, int withdrawalsThisMonth)
            : base(accountNumber, balance, dateOpened)
        {
            InterestRate = interestRate;
            MonthlyWithdrawalLimit = monthlyWithdrawalLimit;
            WithdrawalsThisMonth = withdrawalsThisMonth;
        }

        // CONSTRUCTOR 2 (new account): chains to constructor 1 with today's
        // date, the standard rate and limit, and zero withdrawals used.
        public SavingsAccount(string accountNumber, decimal openingDeposit)
            : this(accountNumber, openingDeposit, DateTime.Today,
                   StandardInterestRate, StandardWithdrawalLimit, 0)
        {
            if (openingDeposit < MinimumOpeningDeposit)
            {
                throw new ArgumentException($"Savings requires an opening deposit of at least {Money(MinimumOpeningDeposit)}.");
            }
        }

        // ABSTRACTION: implements the abstract members from Account
        public override string AccountType => "Savings";

        public override string GetFeatureSummary()
        {
            return $"{InterestRate.ToString("P2", Usd)} APY, {WithdrawalsThisMonth} of {MonthlyWithdrawalLimit} withdrawals used";
        }

        // ABSTRACTION: Savings' month-end posts interest and starts a new
        // withdrawal count.
        public override TransactionResult ProcessMonthEnd()
        {
            return PostMonthlyInterest();
        }

        // POLYMORPHISM: Savings' withdrawal rules. Blocked once the monthly
        // limit is used up, then the base no-overdraft rule applies.
        public override TransactionResult ValidateWithdrawal(decimal amount)
        {
            if (WithdrawalsThisMonth >= MonthlyWithdrawalLimit)
            {
                return TransactionResult.Fail(
                    $"Monthly withdrawal limit reached ({MonthlyWithdrawalLimit} of {MonthlyWithdrawalLimit} used). Try again next month.");
            }

            TransactionResult baseCheck = base.ValidateWithdrawal(amount);
            if (!baseCheck.Success)
            {
                return baseCheck;
            }

            int left = MonthlyWithdrawalLimit - WithdrawalsThisMonth;
            return TransactionResult.Ok($"This uses 1 of your {left} remaining withdrawal(s) this month.");
        }

        // POLYMORPHISM: extends the base Withdraw to count the withdrawal
        public override TransactionResult Withdraw(decimal amount)
        {
            TransactionResult result = base.Withdraw(amount);
            if (result.Success)
            {
                WithdrawalsThisMonth++;
            }
            return result;
        }

        // INTERFACE: IInterestBearing members
        public decimal CalculateMonthlyInterest()
        {
            return Math.Round(Balance * InterestRate / 12m, 2);
        }

        public TransactionResult PostMonthlyInterest()
        {
            decimal interest = CalculateMonthlyInterest();
            Credit(interest);
            WithdrawalsThisMonth = 0; // new month resets the withdrawal count
            return TransactionResult.Ok($"Posted {Money(interest)} interest. New balance: {FormattedBalance}. Withdrawals reset.");
        }
    }
}
