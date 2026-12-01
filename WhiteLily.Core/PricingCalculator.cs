using System;

namespace WhiteLily.Crm
{
    public sealed class PricingCalculator
    {
        private const decimal LargeOrderThreshold = 5000m;
        private const decimal StandardOrderThreshold = 2000m;
        private const decimal LargeDiscount = 0.10m;
        private const decimal StandardDiscount = 0.05m;
        public decimal Calculate(decimal amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            decimal rate = GetDiscountRate(amount);
            return Math.Round(amount * (1m - rate), 2, MidpointRounding.AwayFromZero);
        }

        private static decimal GetDiscountRate(decimal amount)
        {
            if (amount >= LargeOrderThreshold)
            {
                return LargeDiscount;
            }

            if (amount >= StandardOrderThreshold)
            {
                return StandardDiscount;
            }

            return 0m;
        }
    }
}
