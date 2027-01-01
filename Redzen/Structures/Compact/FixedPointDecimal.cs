// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
namespace Redzen.Structures.Compact;

/// <summary>
/// Represents a nullable fixed-point number with six decimal places.
/// Each instance occupies four bytes.
/// </summary>
/// <remarks>
/// <para>
/// Values range from <c>-1073.741823</c> to <c>1073.741823</c>, inclusive.
/// This type can represent every SQL <c>decimal(9,6)</c> value exactly.
/// The default value is <see cref="Null"/>.
/// </para>
/// <para>
/// One bit indicates whether a value is present and one bit stores the sign.
/// The remaining 30 bits store the magnitude in millionths. The largest 30-bit
/// unsigned integer is 1,073,741,823, which represents <c>1073.741823</c>.
/// </para>
/// </remarks>
public readonly struct FixedPointDecimal
{
    const uint MaxSignificand = 1_073_741_823u;
    const string __RangeScaleExceptionMsg = "decimal is outside the range and/or scale of a FixedPointDecimal.";

    // Indexed by decimal scale. Each factor converts the significand to millionths.
    static readonly ulong[] __scaleFactors = [1_000_000, 100_000, 10_000, 1_000, 100, 10, 1];

    /// <summary>
    /// Public static instance of a null FixedPointDecimal.
    /// </summary>
    public static readonly FixedPointDecimal Null = new(null);

    /// <summary>
    /// Bit 31; 'Has value' flag.
    /// Bit 30; Sign bit (0 = positive)
    /// Bits 29 to 0; Significand with range 0 to 2^30-1.
    /// </summary>
    readonly UInt32 _data;

    /// <summary>
    /// Constructs a fixed-point number from a nullable decimal.
    /// </summary>
    /// <param name="val">The value to convert.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The magnitude of <paramref name="val"/> exceeds 1073.741823 or its scale exceeds six,
    /// including any trailing fractional zeros.
    /// </exception>
    public FixedPointDecimal(decimal? val)
    {
        if(!val.HasValue)
        {
            _data = 0;
            return;
        }

        decimal value = val.Value;
        Span<int> bits = stackalloc int[4];
        decimal.GetBits(value, bits);

        // The significand must fit in the low 32 bits before rescaling.
        int scale = value.Scale;
        if(bits[1] != 0 || bits[2] != 0 || scale >= __scaleFactors.Length)
            throw new ArgumentOutOfRangeException(nameof(val), __RangeScaleExceptionMsg);

        // Multiply in 64 bits so an out-of-range value cannot wrap before the check.
        ulong significand = (uint)bits[0] * __scaleFactors[scale];
        if(significand > MaxSignificand)
            throw new ArgumentOutOfRangeException(nameof(val), __RangeScaleExceptionMsg);

        // Set the HasValue bit and store the sign only for nonzero values.
        _data = 0x80000000u | (uint)significand;
        if(decimal.IsNegative(value) && significand != 0)
            _data |= 0x40000000;
    }

    private FixedPointDecimal(uint significand, bool isNegative)
    {
        if(significand > MaxSignificand)
            throw new ArgumentOutOfRangeException(nameof(significand), __RangeScaleExceptionMsg);

        // Store significand and HasValue bit.
        _data = 0x80000000 | significand;

        // Store sign bit (we explicitly convert -0 to +0).
        if(isNegative && significand !=0)
            _data |= 0x40000000;
    }

    /// <summary>
    /// Gets the value as a native decimal data type.
    /// </summary>
    public decimal? Value
    {
        get
        {
            // Test HasValue bit.
            if((_data & 0x80000000u) == 0)
                return null;

            // Extract significand.
            uint significand = _data & 0x3FFFFFFFu;

            // Extract sign bit.
            bool isNegative = (_data & 0x40000000u) != 0u;

            // Reconstruct internal representation bits for System.Decimal.
            Decimal val = new((int)significand, 0, 0, isNegative, 6);
            return val;
        }
    }

    /// <summary>
    /// Gets a boolean that indicates if the FixedPointDecimal contains a value.
    /// </summary>
    public bool HasValue
    {
        get
        {   // Test HasValue bit.
            return (_data & 0x80000000u) != 0;
        }
    }

    #region Overrides

    /// <summary>
    /// Gets the hash code for the object.
    /// </summary>
    /// <returns>A hash code for the current object.</returns>
    public override int GetHashCode()
    {
        return (int)_data;
    }

    /// <summary>
    /// Determines whether the specified Object is equal to the current Object.
    /// </summary>
    /// <param name="obj">The object to compare with the current object.</param>
    /// <returns><c>true</c> if the specified object is equal to the current object; otherwise, <c>false</c>.</returns>
    public override bool Equals(object? obj)
    {
        if(obj is not FixedPointDecimal)
            return false;

        return Equals((FixedPointDecimal)obj, this);
    }

    #endregion

    #region Operators

    /// <summary>
    /// Determines if two <see cref="FixedPointDecimal"/> objects are not equal.
    /// </summary>
    /// <param name="d1">The first <see cref="FixedPointDecimal"/> to compare.</param>
    /// <param name="d2">The second <see cref="FixedPointDecimal"/> to compare.</param>
    /// <returns><c>true</c> if the objects are not equal, <c>false</c> otherwise.</returns>
    public static bool operator !=(in FixedPointDecimal d1, in FixedPointDecimal d2)
    {
        return !Equals(d1, d2);
    }

    /// <summary>
    /// Determines if two <see cref="FixedPointDecimal"/> objects are equal.
    /// </summary>
    /// <param name="d1">The first <see cref="FixedPointDecimal"/> to compare.</param>
    /// <param name="d2">The second <see cref="FixedPointDecimal"/> to compare.</param>
    /// <returns><c>true</c> if the objects are equal, <c>false</c> otherwise.</returns>
    public static bool operator ==(in FixedPointDecimal d1, in FixedPointDecimal d2)
    {
        return Equals(d1, d2);
    }

    /// <summary>
    /// Determines if the value of one <see cref="FixedPointDecimal"/> object is greater than the value of another.
    /// </summary>
    /// <param name="d1">The first <see cref="FixedPointDecimal"/> to compare.</param>
    /// <param name="d2">The second <see cref="FixedPointDecimal"/> to compare.</param>
    /// <returns><c>true</c> if the value of <paramref name="d1"/> is greater than the value of <paramref name="d2"/>, <c>false</c> otherwise.</returns>
    public static bool operator >(in FixedPointDecimal d1, in FixedPointDecimal d2)
    {
        return Compare(d1, d2) > 0;
    }

    /// <summary>
    /// Determines if the value of one <see cref="FixedPointDecimal"/> object is greater than or equal to the value of another.
    /// </summary>
    /// <param name="d1">The first <see cref="FixedPointDecimal"/> to compare.</param>
    /// <param name="d2">The second <see cref="FixedPointDecimal"/> to compare.</param>
    /// <returns><c>true</c> if the value of <paramref name="d1"/> is greater than or equal to the value of <paramref name="d2"/>, <c>false</c> otherwise.</returns>
    public static bool operator >=(in FixedPointDecimal d1, in FixedPointDecimal d2)
    {
        return Compare(d1, d2) >= 0;
    }

    /// <summary>
    /// Determines if the value of one <see cref="FixedPointDecimal"/> object is less than the value of another.
    /// </summary>
    /// <param name="d1">The first <see cref="FixedPointDecimal"/> to compare.</param>
    /// <param name="d2">The second <see cref="FixedPointDecimal"/> to compare.</param>
    /// <returns><c>true</c> if the value of <paramref name="d1"/> is less than the value of <paramref name="d2"/>, <c>false</c> otherwise.</returns>
    public static bool operator <(in FixedPointDecimal d1, in FixedPointDecimal d2)
    {
        return Compare(d1, d2) < 0;
    }

    /// <summary>
    /// Determines if the value of one <see cref="FixedPointDecimal"/> object is less than or equal to the value of another.
    /// </summary>
    /// <param name="d1">The first <see cref="FixedPointDecimal"/> to compare.</param>
    /// <param name="d2">The second <see cref="FixedPointDecimal"/> to compare.</param>
    /// <returns><c>true</c> if the value of <paramref name="d1"/> is less than or equal to the value of <paramref name="d2"/>, <c>false</c> otherwise.</returns>
    public static bool operator <=(in FixedPointDecimal d1, in FixedPointDecimal d2)
    {
        return Compare(d1, d2) <= 0;
    }

    #endregion

    /// <summary>
    /// Static factory method to create a FixedDecimal.
    /// </summary>
    /// <param name="d">The value to create the object from.</param>
    /// <returns>The newly created <see cref="FixedPointDecimal"/> instance.</returns>
    public static FixedPointDecimal Create(decimal? d)
    {
        return new FixedPointDecimal(d);
    }

    /// <summary>
    /// Attempts to parse a string as a <see cref="FixedPointDecimal"/>.
    /// </summary>
    /// <param name="s">The string representation of the number to parse.</param>
    /// <param name="result">The parsed value on success, or <see cref="Null"/> on failure.</param>
    /// <returns><c>true</c> if the conversion succeeds, otherwise <c>false</c>.</returns>
    /// <remarks>
    /// The input must contain at least one ASCII digit. A leading sign and surrounding whitespace
    /// are permitted. The decimal separator is always a period, regardless of the current culture.
    /// The conversion fails if the number is outside the supported range or has more than six
    /// fractional digits.
    /// </remarks>
    public static bool TryParse(string s, out FixedPointDecimal result)
    {
        return InternalTryParse(s, out result, false);
    }

    /// <summary>
    /// Attempts to parse a string as a <see cref="FixedPointDecimal"/>, truncating excess
    /// fractional digits and clamping out-of-range values.
    /// </summary>
    /// <param name="s">The string representation of the number to parse.</param>
    /// <param name="result">The parsed value on success, or <see cref="Null"/> on failure.</param>
    /// <returns><c>true</c> if the conversion succeeds, otherwise <c>false</c>.</returns>
    /// <remarks>
    /// The input must contain at least one ASCII digit. A leading sign and surrounding whitespace
    /// are permitted. The decimal separator is always a period, regardless of the current culture.
    /// The entire string must be valid. The method truncates towards zero after six fractional
    /// digits and clamps the result to the nearest value in the supported range.
    /// </remarks>
    public static bool TryParseTruncate(string s, out FixedPointDecimal result)
    {
        return InternalTryParse(s, out result, true);
    }

    private static bool InternalTryParse(string s, out FixedPointDecimal result, bool truncateRange)
    {
        result = Null;
        ReadOnlySpan<char> text = s.AsSpan().Trim();
        if(text.IsEmpty)
            return false;

        bool isNegative = text[0] == '-';
        if(isNegative || text[0] == '+')
            text = text.Slice(1);

        bool hasDigit = false;
        bool hasPoint = false;
        int fractionalDigits = 0;
        ulong significand = 0;
        foreach(char c in text)
        {
            if(c == '.' && !hasPoint)
            {
                hasPoint = true;
                continue;
            }

            if(!char.IsAsciiDigit(c))
                return false;

            hasDigit = true;
            if(hasPoint)
            {
                if(fractionalDigits == 6)
                {
                    if(!truncateRange)
                        return false;

                    continue;
                }

                fractionalDigits++;
            }

            // Once outside the range, keep validating digits without growing the value.
            if(significand <= MaxSignificand)
                significand = (significand * 10) + (uint)(c - '0');
        }

        if(!hasDigit)
            return false;

        // At most one extra digit beyond the 30-bit magnitude was accumulated above.
        for(int i=fractionalDigits; i < 6; i++)
            significand *= 10;

        if(significand > MaxSignificand)
        {
            if(!truncateRange)
                return false;

            significand = MaxSignificand;
        }

        result = new FixedPointDecimal((uint)significand, isNegative);
        return true;
    }

    /// <summary>
    /// Determines whether the specified FixedPointDecimal is equal to the current FixedPointDecimal.
    /// </summary>
    /// <param name="d1">The first <see cref="FixedPointDecimal"/> to compare.</param>
    /// <param name="d2">The second <see cref="FixedPointDecimal"/> to compare.</param>
    /// <returns><c>true</c> if the objects are equal, <c>false</c> otherwise.</returns>
    public static bool Equals(in FixedPointDecimal d1, in FixedPointDecimal d2)
    {
        // We can calculate value equality by testing bitwise equality. This is possible because we
        // are using a fixed point representation *and* we convert -0 to +0 (the only other possible ambiguity).
        return d1._data == d2._data;
    }

    /// <summary>
    /// Compares two specified FixedPointDecimal values. Null sorts before every present value.
    /// </summary>
    /// <param name="d1">The first <see cref="FixedPointDecimal"/> to compare.</param>
    /// <param name="d2">The second <see cref="FixedPointDecimal"/> to compare.</param>
    /// <returns>A signed integer that indicates the relative values of <paramref name="d1"/> and <paramref name="d2"/>.</returns>
    public static int Compare(in FixedPointDecimal d1, in FixedPointDecimal d2)
    {
        if(!d1.HasValue || !d2.HasValue)
            return d1.HasValue.CompareTo(d2.HasValue);

        return d1.SignedSignificand().CompareTo(d2.SignedSignificand());
    }

    private int SignedSignificand()
    {
        // The stored sign and magnitude are separate. Negate the magnitude for comparison.
        int magnitude = (int)(_data & 0x3FFFFFFFu);
        return (_data & 0x40000000u) == 0 ? magnitude : -magnitude;
    }
}
