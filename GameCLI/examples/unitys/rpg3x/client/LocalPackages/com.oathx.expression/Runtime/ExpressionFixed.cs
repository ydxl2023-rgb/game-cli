using System;
using System.Numerics;
using System.Globalization;
using Oathx.Battle.Maths;
namespace Oathx.Expression
{
    /// <summary>Exact fixed-point decimal interchange.</summary>
    public static class ExpressionFixed
    {
        /// <summary>Multiply Q32.32 values with checked result range and arithmetic-shift rounding.</summary>
        /// <param name="left">First operand.</param>
        /// <param name="right">Second operand.</param>
        /// <returns>Checked fixed-point product.</returns>
        public static f64 Multiply(f64 left, f64 right)
        {
            BigInteger raw = (new BigInteger(left.Raw) * right.Raw) >> 32;

            return f64.FromRaw(checked((long)raw));
        }

        /// <summary>Divide Q32.32 values with checked range and truncation toward zero.</summary>
        /// <param name="left">Dividend.</param>
        /// <param name="right">Nonzero divisor.</param>
        /// <returns>Checked fixed-point quotient.</returns>
        public static f64 Divide(f64 left, f64 right)
        {
            if (right.Raw == 0)
                throw new DivideByZeroException();
            BigInteger raw = (new BigInteger(left.Raw) << 32) / right.Raw;

            return f64.FromRaw(checked((long)raw));
        }

        /// <summary>Parse decimal fixed-point text without floating point, truncating toward zero.</summary>
        /// <param name="text">Signed decimal text, at most 128 characters; decimal exponents are bounded to -64..64.</param>
        /// <returns>Q32.32 value, or an exception for malformed or out-of-range input.</returns>
        public static f64 Parse(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 128)
                throw new FormatException("Expected bounded fixed-point decimal text.");
            int exponentIndex = text.IndexOfAny(new char[] { 'e', 'E' });
            if (exponentIndex >= 0)
            {
                int exponent = int.Parse(text.Substring(exponentIndex + 1),
                    NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
                if (exponent < -64 || exponent > 64)
                    throw new OverflowException("Exponent must be within -64..64.");
                string mantissa = text.Substring(0, exponentIndex);
                int dot = mantissa.IndexOf('.');
                int fractionCount = dot < 0 ? 0 : mantissa.Length - dot - 1;
                string digitsText = mantissa.Replace(".", "");
                if (dot >= 0 && mantissa.IndexOf('.', dot + 1) >= 0)
                    throw new FormatException("Multiple decimal points.");
                BigInteger integer = BigInteger.Parse(digitsText, NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture);
                int scale = exponent - fractionCount;
                BigInteger scaled = integer * (BigInteger.One << 32);
                scaled = scale >= 0 ? scaled * BigInteger.Pow(10, scale) : scaled / BigInteger.Pow(10, -scale);

                return f64.FromRaw(checked((long)scaled));
            }
            int offset = text[0] == '-' || text[0] == '+' ? 1 : 0;
            bool negative = text[0] == '-';
            bool point = false;
            int decimals = 0;
            int digits = 0;
            BigInteger value = BigInteger.Zero;
            for (int index = offset; index < text.Length; index++)
            {
                char symbol = text[index];
                if (symbol == '.' && !point)
                {
                    point = true;
                    continue;
                }
                if (symbol < '0' || symbol > '9')
                    throw new FormatException("Expected decimal digits with at most one point.");
                value = value * 10 + symbol - '0';
                digits++;
                if (point)
                    decimals++;
            }
            if (digits == 0)
                throw new FormatException("Expected decimal digits.");
            BigInteger raw = value * (BigInteger.One << 32) / BigInteger.Pow(10, decimals);
            if (negative)
                raw = -raw;

            return f64.FromRaw(checked((long)raw));
        }

        /// <summary>Format all 64 raw bits exactly as a terminating decimal string.</summary>
        /// <param name="value">Fixed-point value.</param>
        /// <returns>Culture-independent text whose parsed raw value is identical.</returns>
        public static string Format(f64 value)
        {
            BigInteger magnitude = BigInteger.Abs(new BigInteger(value.Raw));
            BigInteger whole = magnitude >> 32;
            BigInteger fraction = magnitude & ((BigInteger.One << 32) - 1);
            string text = whole.ToString(CultureInfo.InvariantCulture);
            if (fraction != 0)
            {
                string tail = (fraction * BigInteger.Pow(5, 32)).ToString(CultureInfo.InvariantCulture);
                text += "." + tail.PadLeft(32, '0').TrimEnd('0');
            }

            return value.Raw < 0 ? "-" + text : text;
        }

    }
}
