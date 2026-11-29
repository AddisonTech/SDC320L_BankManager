/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    11/29/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 3
 *
 * Purpose: Address holds a customer's mailing address. It exists as a part
 *          of a Customer (composition). An Address never changes once it is
 *          built; when a customer moves, they get a new Address object.
 */

namespace BankManager.Models
{
    public class Address
    {
        // ACCESS: public read-only properties. No setters, so an Address
        // can't be changed after it is created.
        public string Street { get; }
        public string City { get; }
        public string State { get; }
        public string ZipCode { get; }

        // CONSTRUCTOR: validates and cleans up every part of the address
        public Address(string street, string city, string state, string zipCode)
        {
            Street = Required(street, "Street");
            City = Required(city, "City");
            State = Required(state, "State").ToUpperInvariant();
            ZipCode = Required(zipCode, "ZIP code");
        }

        // Single-line form used in tables and detail views
        public override string ToString()
        {
            return $"{Street}, {City}, {State} {ZipCode}";
        }

        // ACCESS: private helper used only by the constructor
        private static string Required(string value, string field)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"{field} is required.");
            }
            return value.Trim();
        }
    }
}
