using System;
using System.Globalization;

// 가수(1~10) x 10^지수. double 범위를 넘는 공격력/체력용
[Serializable]
public struct BigDouble
{
    public double Mantissa;
    public int Exponent;

    public static BigDouble Zero => new BigDouble(0);

    public BigDouble(double _value)
    {
        Mantissa = _value;
        Exponent = 0;
        Normalize();
    }

    public BigDouble(double _mantissa, int _exponent)
    {
        Mantissa = _mantissa;
        Exponent = _exponent;
        Normalize();
    }

    void Normalize()
    {
        if (Mantissa == 0)
        {
            Exponent = 0;
            return;
        }

        if (double.IsNaN(Mantissa) || double.IsInfinity(Mantissa))
            return;

        int moveExponent = (int)Math.Floor(Math.Log10(Math.Abs(Mantissa)));
        Mantissa /= Math.Pow(10, moveExponent);
        Exponent += moveExponent;
    }

    public static implicit operator BigDouble(double _value) => new BigDouble(_value);

    public static BigDouble operator *(BigDouble _value, double _multiplier)
    {
        if (_value.Mantissa == 0 || _multiplier == 0)
            return Zero;

        int multiplierExponent = (int)Math.Floor(Math.Log10(Math.Abs(_multiplier)));
        double multiplierMantissa = _multiplier / Math.Pow(10, multiplierExponent);
        return new BigDouble(_value.Mantissa * multiplierMantissa, _value.Exponent + multiplierExponent);
    }

    public static BigDouble operator +(BigDouble _left, BigDouble _right)
    {
        if (_left.Mantissa == 0)
            return _right;
        if (_right.Mantissa == 0)
            return _left;

        // 자릿수 차이가 double 정밀도(16자리)를 넘으면 작은 쪽은 무시
        int exponentDifference = _left.Exponent - _right.Exponent;
        if (exponentDifference >= 16)
            return _left;
        if (exponentDifference <= -16)
            return _right;

        if (_left.Exponent >= _right.Exponent)
            return new BigDouble(_left.Mantissa + _right.Mantissa * Math.Pow(10, -exponentDifference), _left.Exponent);

        return new BigDouble(_left.Mantissa * Math.Pow(10, exponentDifference) + _right.Mantissa, _right.Exponent);
    }

    public static BigDouble operator -(BigDouble _left, BigDouble _right) => _left + (-_right);
    public static BigDouble operator -(BigDouble _value) => new BigDouble(-_value.Mantissa, _value.Exponent);

    public static bool operator >(BigDouble _left, BigDouble _right) => Compare(_left, _right) > 0;
    public static bool operator <(BigDouble _left, BigDouble _right) => Compare(_left, _right) < 0;
    public static bool operator >=(BigDouble _left, BigDouble _right) => Compare(_left, _right) >= 0;
    public static bool operator <=(BigDouble _left, BigDouble _right) => Compare(_left, _right) <= 0;
    public static bool operator ==(BigDouble _left, BigDouble _right) => _left.Mantissa == _right.Mantissa && _left.Exponent == _right.Exponent;
    public static bool operator !=(BigDouble _left, BigDouble _right) => !(_left == _right);

    static int Compare(BigDouble _left, BigDouble _right)
    {
        if (_left.Mantissa >= 0 && _right.Mantissa < 0)
            return 1;
        if (_left.Mantissa < 0 && _right.Mantissa >= 0)
            return -1;
        if (_left.Mantissa == 0 && _right.Mantissa == 0)
            return 0;

        if (_left.Exponent != _right.Exponent)
        {
            int result = _left.Exponent.CompareTo(_right.Exponent);
            return _left.Mantissa < 0 ? -result : result;
        }
        return _left.Mantissa.CompareTo(_right.Mantissa);
    }

    public static BigDouble Truncate(BigDouble _value)
    {
        return _value.Mantissa == 0 ? Zero : new BigDouble(Math.Truncate(_value.Mantissa), _value.Exponent);
    }

    // 비율 계산용 (HP 게이지 등)
    public static double DivideToDouble(BigDouble _left, BigDouble _right)
    {
        if (_left.Mantissa == 0 || _right.Mantissa == 0)
            return 0;

        int exp = _left.Exponent - _right.Exponent;
        if (exp > 15)
            return 1;
        if (exp < -15)
            return 0;

        return _left.Mantissa / _right.Mantissa * Math.Pow(10, exp);
    }

    public double ToDouble() => Mantissa * Math.Pow(10, Exponent);

    public override bool Equals(object _obj) => _obj is BigDouble value && this == value;
    public override int GetHashCode() => HashCode.Combine(Mantissa, Exponent);

    // 저장 포맷 : "1.234e56"
    public override string ToString() => Mantissa == 0 ? "0" : $"{Mantissa.ToString("0.###", CultureInfo.InvariantCulture)}e{Exponent}";

    public static BigDouble Parse(string _value)
    {
        if (string.IsNullOrWhiteSpace(_value))
            return Zero;

        int eIndex = _value.IndexOfAny(new[] { 'e', 'E' });
        if (eIndex >= 0)
            return new BigDouble(double.Parse(_value.Substring(0, eIndex), CultureInfo.InvariantCulture),
                int.Parse(_value.Substring(eIndex + 1), CultureInfo.InvariantCulture));

        return new BigDouble(double.Parse(_value, CultureInfo.InvariantCulture));
    }
}
