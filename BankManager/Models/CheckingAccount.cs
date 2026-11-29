/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    11/29/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 3
 *
 * Purpose: CheckingAccount is a concrete class derived from the abstract
 *          Account class. It adds an overdraft limit, an overdraft fee, and
 *          a monthly fee that is waived above a minimum balance.
 */

namespace BankManager.Models
{
    // INHERITANCE: CheckingAccount "is an" Account
    public class CheckingAccount : Account
    {
        // ACCESS: public constants because the UI shows them to the user
        public const string NumberPrefix = "CHK";
        public const decimal MinimumOpeningDeposit = 25m;
        public const decimal OverdraftFee = 35m;

        // ACCESS: private constants. The standard terms for a new account
        // are only used inside this class.
        private const decimal StandardOverdraftLimit = 500m;
        private const decimal StandardMonthlyFee = 12m;
        private const decimal StandardFeeWaiverBalance = 1500m;

        // ACCESS: public read-only. Terms are set once by the constructor.
        public decimal OverdraftLimit { get; }
        public decimal MonthlyFee { get; }
        public decimal FeeWaiverBalance { get; }

        // CONSTRUCTOR 1 (full): sets every value. Used when an existing
        // account is loaded (sample data now, the database in Week 4).
        // ": base(...)" passes the shared values up to Account's constructor.
        public CheckingAccount(string accountNumber, decimal balance, DateTime dateOpened,
                               decimal overdraftLimit, decimal monthlyFee, decimal feeWaiverBalance)
            : base(accountNumber, balance, dateOpened)
        {
            OverdraftLimit = overdraftLimit;
            MonthlyFee = monthlyFee;
            FeeWaiverBalance = feeWaiverBalance;
        }

        // CONSTRUCTOR 2 (new account): only needs a number and the opening
        // deposit. ": this(...)" chains to constructor 1 with today's date
        // and the bank's standard checking terms, so the setup code lives in
        // one place.
        public CheckingAccount(string accountNumber, decimal openingDeposit)
            : this(accountNumber, openingDeposit, DateTime.Today,
                   StandardOverdraftLimit, StandardMonthlyFee, StandardFeeWaiverBalance)
        {
            if (openingDeposit < MinimumOpeningDeposit)
            {
                throw new ArgumentException($"Checking requires an opening deposit of at least {Money(MinimumOpeningDeposit)}.");
            }
        }

        // ABSTRACTION: implements the abstract members from Account
        public override string AccountType => "Checking";

        public override string GetFeatureSummary()
        {
            string fee = Balance >= FeeWaiverBalance
                ? "fee waived"
                : $"{Money(MonthlyFee)}/mo fee";
            return $"Overdraft {OverdraftLimit.ToString("C0", Usd)}, {fee}";
        }

        // ABSTRACTION: Checking's month-end charges the monthly fee unless the
        // balance is at or above the waiver amount.
        public override TransactionResult ProcessMonthEnd()
        {
            if (Balance >= FeeWaiverBalance)
            {
                return TransactionResult.Ok($"Monthly fee waived (balance at or above {Money(FeeWaiverBalance)}).");
            }

            Debit(MonthlyFee);
            return TransactionResult.Ok($"Charged {Money(MonthlyFee)} monthly fee. New balance: {FormattedBalance}", MonthlyFee, "monthly fee");
        }

        // POLYMORPHISM: Checking's withdrawal rules. The balance may go
        // negative down to the overdraft limit, with an overdraft fee.
        public override TransactionResult ValidateWithdrawal(decimal amount)
        {
            if (amount <= 0)
            {
                return TransactionResult.Fail("Withdrawal amount must be greater than zero.");
            }

            if (amount <= Balance)
            {
                return TransactionResult.Ok(string.Empty);
            }

            if (Balance - amount - OverdraftFee < -OverdraftLimit)
            {
                return TransactionResult.Fail(
                    $"That would pass the {Money(OverdraftLimit)} overdraft limit. Most you can withdraw: {Money(MaxWithdrawal())}");
            }

            return TransactionResult.Ok(
                $"This overdraws the account. A {Money(OverdraftFee)} overdraft fee will be charged.",
                OverdraftFee, "overdraft fee");
        }

        // ACCESS: private. Only this class's own withdrawal rule needs it.
        private decimal MaxWithdrawal()
        {
            decimal withoutFee = Math.Max(0m, Balance);
            decimal withFee = Balance + OverdraftLimit - OverdraftFee;
            return Math.Max(withoutFee, withFee);
        }
    }
}
