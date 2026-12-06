/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    12/06/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 4
 *
 * Purpose: CertificateOfDeposit is a concrete class derived from the abstract
 *          Account class, and it implements IInterestBearing. It locks the
 *          balance for a fixed term at a fixed rate. Withdrawing or closing
 *          before maturity costs three months' interest on the amount taken.
 */

using BankManager.Interfaces;

namespace BankManager.Models
{
    // INHERITANCE: CertificateOfDeposit "is an" Account
    // INTERFACE: CertificateOfDeposit implements IInterestBearing
    public class CertificateOfDeposit : Account, IInterestBearing
    {
        public const string NumberPrefix = "CD";
        public const decimal MinimumOpeningDeposit = 1000m;
        public const int PenaltyMonths = 3;

        // ACCESS: private. The rate sheet is internal to this class; the UI
        // reads it through the public AvailableTerms and RateForTerm members.
        private static readonly Dictionary<int, decimal> RateSheet = new Dictionary<int, decimal>
        {
            { 6, 0.0440m },
            { 12, 0.0480m },
            { 18, 0.0450m },
            { 24, 0.0465m },
        };

        public static IReadOnlyList<int> AvailableTerms => RateSheet.Keys.ToList();

        public static decimal RateForTerm(int termMonths)
        {
            if (!RateSheet.TryGetValue(termMonths, out decimal rate))
            {
                throw new ArgumentException($"{termMonths} months is not an available CD term.");
            }
            return rate;
        }

        public decimal InterestRate { get; }
        public int TermMonths { get; }

        public DateTime MaturityDate => DateOpened.AddMonths(TermMonths);
        public bool IsMatured => DateTime.Today >= MaturityDate;

        // CONSTRUCTOR 1 (full): every value. Used when loading an existing CD.
        public CertificateOfDeposit(string accountNumber, decimal balance, DateTime dateOpened,
                                    decimal interestRate, int termMonths)
            : base(accountNumber, balance, dateOpened)
        {
            InterestRate = interestRate;
            TermMonths = termMonths;
        }

        // CONSTRUCTOR 2 (new CD): only the number, deposit, and term. The
        // rate comes from the rate sheet and the open date is today.
        public CertificateOfDeposit(string accountNumber, decimal openingDeposit, int termMonths)
            : this(accountNumber, openingDeposit, DateTime.Today, RateForTerm(termMonths), termMonths)
        {
            if (openingDeposit < MinimumOpeningDeposit)
            {
                throw new ArgumentException($"A CD requires an opening deposit of at least {Money(MinimumOpeningDeposit)}.");
            }
        }

        // ABSTRACTION: implements the abstract members from Account
        public override string AccountType => "CD";

        public override string GetFeatureSummary()
        {
            string maturity = IsMatured ? $"matured {MaturityDate:MM/dd/yyyy}" : $"matures {MaturityDate:MM/dd/yyyy}";
            return $"{TermMonths}-mo term at {InterestRate.ToString("P2", Usd)}, {maturity}";
        }

        // ABSTRACTION: a CD's month-end adds a month of interest to the CD
        public override TransactionResult ProcessMonthEnd()
        {
            return PostMonthlyInterest();
        }

        // POLYMORPHISM: before maturity a withdrawal adds a penalty
        public override TransactionResult ValidateWithdrawal(decimal amount)
        {
            if (IsMatured)
            {
                return base.ValidateWithdrawal(amount);
            }

            if (amount <= 0)
            {
                return TransactionResult.Fail("Withdrawal amount must be greater than zero.");
            }

            decimal penalty = EarlyWithdrawalPenalty(amount);
            if (amount + penalty > Balance)
            {
                return TransactionResult.Fail(
                    $"Insufficient funds. {Money(amount)} plus a {Money(penalty)} penalty is more than the {FormattedBalance} balance.");
            }

            return TransactionResult.Ok(
                $"This CD matures {MaturityDate:MM/dd/yyyy}. Early withdrawal penalty: {Money(penalty)} ({PenaltyMonths} months' interest).",
                penalty, "early-withdrawal penalty");
        }

        // POLYMORPHISM: closing early pays out the balance minus the penalty
        public override decimal GetClosingPayout()
        {
            return Balance - EarlyWithdrawalPenalty(Balance);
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
            return TransactionResult.Ok($"Posted {Money(interest)} interest. New balance: {FormattedBalance}");
        }

        // ACCESS: private. Only this class's rules use the penalty math.
        private decimal EarlyWithdrawalPenalty(decimal amount)
        {
            return IsMatured ? 0m : Math.Round(amount * InterestRate * PenaltyMonths / 12m, 2);
        }
    }
}
