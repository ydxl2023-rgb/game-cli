namespace Oathx.Battle
{
    /// <summary>Signed Q16.16. Products and quotients truncate toward zero. Overflow throws.</summary>
    public readonly struct Fix
    {
        /// <summary>Units per whole number.</summary>
        public const int scale = 1 << 16;

        /// <summary>Signed Q16.16 representation.</summary>
        public int raw
        { get; }

        /// <summary>Wrap a raw integer.</summary>
        /// <param name="rawValue">Scaled signed integer.</param>
        private Fix(int rawValue)
        {
            raw = rawValue;
        }

        /// <summary>Restore a raw value.</summary>
        /// <param name="raw">Scaled signed integer.</param>
        /// <returns>Result at Q16.16 precision.</returns>
        public static Fix FromRaw(int raw)
        {
            return new Fix(raw);
        }

        /// <summary>Convert a rational number to Q16.16.</summary>
        /// <param name="numerator">Unscaled dividend.</param>
        /// <param name="denominator">Nonzero divisor.</param>
        /// <returns>Result at Q16.16 precision.</returns>
        public static Fix FromRatio(int numerator, int denominator)
        {
            return FromRaw(checked((int)((long)numerator * scale / denominator)));
        }

        /// <summary>Add with checked overflow.</summary>
        /// <param name="a">Left operand.</param>
        /// <param name="b">Right operand.</param>
        public static Fix operator +(Fix a, Fix b)
        {
            return FromRaw(checked(a.raw + b.raw));
        }

        /// <summary>Subtract with checked overflow.</summary>
        /// <param name="a">Left operand.</param>
        /// <param name="b">Right operand.</param>
        public static Fix operator -(Fix a, Fix b)
        {
            return FromRaw(checked(a.raw - b.raw));
        }

        /// <summary>Multiply and rescale the product.</summary>
        /// <param name="a">Left operand.</param>
        /// <param name="b">Right operand.</param>
        public static Fix operator *(Fix a, Fix b)
        {
            return FromRaw(checked((int)((long)a.raw * b.raw / scale)));
        }

        /// <summary>Divide and truncate toward zero.</summary>
        /// <param name="a">Left operand.</param>
        /// <param name="b">Right operand.</param>
        public static Fix operator /(Fix a, Fix b)
        {
            return FromRatio(a.raw, b.raw);
        }
    }
}
