using System;
namespace WhiteLily.Before
{
    public sealed class PricingCalculator
    {
        public double Calculate(double amount)
        {
            if (amount > 5000) { amount = amount - (amount * 0.10); }
            else if (amount > 2000) { amount = amount - (amount * 0.05); }
            return amount;
        }
    }
}
