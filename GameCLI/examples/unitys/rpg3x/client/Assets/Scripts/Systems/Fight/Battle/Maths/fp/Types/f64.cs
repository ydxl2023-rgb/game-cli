//
// FixPointCS
//
// Copyright(c) Jere Sanisalo, Petri Kero
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.
//
using FixPointCS;
using System;
using System.Runtime.CompilerServices;

namespace Oathx.Battle.Maths
{
    /// <summary>
    /// Signed 32.32 fixed point value struct.
    /// </summary>
    [Serializable]
    public struct f64 : IComparable<f64>, IEquatable<f64>, IComparable
    {
        // Constants
        public static f64 Neg1      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed64.Neg1); } }
        public static f64 Zero      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed64.Zero); } }
        public static f64 Half      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed64.Half); } }
        public static f64 One       { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed64.One); } }
        public static f64 Two       { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed64.Two); } }
        public static f64 Pi        { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed64.Pi); } }
        public static f64 Pi2       { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed64.Pi2); } }
        public static f64 PiHalf    { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed64.PiHalf); } }
        public static f64 E         { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed64.E); } }

        public static f64 MinValue  { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed64.MinValue); } }
        public static f64 MaxValue  { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed64.MaxValue); } }

        // Raw fixed point value
        public long Raw;

        // Construction
        [MethodImpl(FixedUtil.AggressiveInlining)] public static f64 FromRaw(long raw) { f64 v; v.Raw = raw; return v; }
        [MethodImpl(FixedUtil.AggressiveInlining)] public static f64 FromInt(int v) { return FromRaw(Fixed64.FromInt(v)); }
        [MethodImpl(FixedUtil.AggressiveInlining)] public static f64 FromFloat(float v) { return FromRaw(Fixed64.FromFloat(v)); }
        [MethodImpl(FixedUtil.AggressiveInlining)] public static f64 FromDouble(double v) { return FromRaw(Fixed64.FromDouble(v)); }
        [MethodImpl(FixedUtil.AggressiveInlining)] public static f64 FromFix32(f32 v) { return FromRaw((long)v.Raw << 16); }

        // Conversions
        public static int FloorToInt(f64 a) { return Fixed64.FloorToInt(a.Raw); }
        public static int CeilToInt(f64 a) { return Fixed64.CeilToInt(a.Raw); }
        public static int RoundToInt(f64 a) { return Fixed64.RoundToInt(a.Raw); }
        public float Float { get { return Fixed64.ToFloat(Raw); } }
        public double Double { get { return Fixed64.ToDouble(Raw); } }
        public f32 f32 { get { return f32.FromRaw((int)(Raw >> 16)); } }

        // Creates the fixed point number that's a divided by b.
        public static f64 Ratio(int a, int b) { return f64.FromRaw(((long)a << 32) / b); }
        // Creates the fixed point number that's a divided by 10.
        public static f64 Ratio10(int a) { return f64.FromRaw(((long)a << 32) / 10); }
        // Creates the fixed point number that's a divided by 100.
        public static f64 Ratio100(int a) { return f64.FromRaw(((long)a << 32) / 100); }
        // Creates the fixed point number that's a divided by 1000.
        public static f64 Ratio1000(int a) { return f64.FromRaw(((long)a << 32) / 1000); }

        // Operators
        public static f64 operator -(f64 v1) { return FromRaw(-v1.Raw); }

        public static f64 operator +(f64 v1, f64 v2) { return FromRaw(v1.Raw + v2.Raw); }
        public static f64 operator -(f64 v1, f64 v2) { return FromRaw(v1.Raw - v2.Raw); }
        public static f64 operator *(f64 v1, f64 v2) { return FromRaw(Fixed64.Mul(v1.Raw, v2.Raw)); }
        public static f64 operator /(f64 v1, f64 v2) { return FromRaw(Fixed64.DivPrecise(v1.Raw, v2.Raw)); }
        public static f64 operator %(f64 v1, f64 v2) { return FromRaw(Fixed64.Mod(v1.Raw, v2.Raw)); }

        public static f64 operator +(f64 v1, int v2) { return FromRaw(v1.Raw + Fixed64.FromInt(v2)); }
        public static f64 operator +(int v1, f64 v2) { return FromRaw(Fixed64.FromInt(v1) + v2.Raw); }
        public static f64 operator -(f64 v1, int v2) { return FromRaw(v1.Raw - Fixed64.FromInt(v2)); }
        public static f64 operator -(int v1, f64 v2) { return FromRaw(Fixed64.FromInt(v1) - v2.Raw); }
        public static f64 operator *(f64 v1, int v2) { return FromRaw(v1.Raw * (long)v2); }
        public static f64 operator *(int v1, f64 v2) { return FromRaw((long)v1 * v2.Raw); }
        public static f64 operator /(f64 v1, int v2) { return FromRaw(v1.Raw / (long)v2); }
        public static f64 operator /(int v1, f64 v2) { return FromRaw(Fixed64.DivPrecise(Fixed64.FromInt(v1), v2.Raw)); }
        public static f64 operator %(f64 v1, int v2) { return FromRaw(Fixed64.Mod(v1.Raw, Fixed64.FromInt(v2))); }
        public static f64 operator %(int v1, f64 v2) { return FromRaw(Fixed64.Mod(Fixed64.FromInt(v1), v2.Raw)); }

        public static f64 operator ++(f64 v1) { return FromRaw(v1.Raw + Fixed64.One); }
        public static f64 operator --(f64 v1) { return FromRaw(v1.Raw - Fixed64.One); }

        public static bool operator ==(f64 v1, f64 v2) { return v1.Raw == v2.Raw; }
        public static bool operator !=(f64 v1, f64 v2) { return v1.Raw != v2.Raw; }
        public static bool operator <(f64 v1, f64 v2) { return v1.Raw < v2.Raw; }
        public static bool operator <=(f64 v1, f64 v2) { return v1.Raw <= v2.Raw; }
        public static bool operator >(f64 v1, f64 v2) { return v1.Raw > v2.Raw; }
        public static bool operator >=(f64 v1, f64 v2) { return v1.Raw >= v2.Raw; }

        public static bool operator ==(int v1, f64 v2) { return Fixed64.FromInt(v1) == v2.Raw; }
        public static bool operator ==(f64 v1, int v2) { return v1.Raw == Fixed64.FromInt(v2); }
        public static bool operator !=(int v1, f64 v2) { return Fixed64.FromInt(v1) != v2.Raw; }
        public static bool operator !=(f64 v1, int v2) { return v1.Raw != Fixed64.FromInt(v2); }
        public static bool operator <(int v1, f64 v2) { return Fixed64.FromInt(v1) < v2.Raw; }
        public static bool operator <(f64 v1, int v2) { return v1.Raw < Fixed64.FromInt(v2); }
        public static bool operator <=(int v1, f64 v2) { return Fixed64.FromInt(v1) <= v2.Raw; }
        public static bool operator <=(f64 v1, int v2) { return v1.Raw <= Fixed64.FromInt(v2); }
        public static bool operator >(int v1, f64 v2) { return Fixed64.FromInt(v1) > v2.Raw; }
        public static bool operator >(f64 v1, int v2) { return v1.Raw > Fixed64.FromInt(v2); }
        public static bool operator >=(int v1, f64 v2) { return Fixed64.FromInt(v1) >= v2.Raw; }
        public static bool operator >=(f64 v1, int v2) { return v1.Raw >= Fixed64.FromInt(v2); }

        public static bool operator ==(f32 a, f64 b) { return f64.FromFix32(a) == b; }
        public static bool operator ==(f64 a, f32 b) { return a == f64.FromFix32(b); }
        public static bool operator !=(f32 a, f64 b) { return f64.FromFix32(a) != b; }
        public static bool operator !=(f64 a, f32 b) { return a != f64.FromFix32(b); }
        public static bool operator <(f32 a, f64 b) { return f64.FromFix32(a) < b; }
        public static bool operator <(f64 a, f32 b) { return a < f64.FromFix32(b); }
        public static bool operator <=(f32 a, f64 b) { return f64.FromFix32(a) <= b; }
        public static bool operator <=(f64 a, f32 b) { return a <= f64.FromFix32(b); }
        public static bool operator >(f32 a, f64 b) { return f64.FromFix32(a) > b; }
        public static bool operator >(f64 a, f32 b) { return a > f64.FromFix32(b); }
        public static bool operator >=(f32 a, f64 b) { return f64.FromFix32(a) >= b; }
        public static bool operator >=(f64 a, f32 b) { return a >= f64.FromFix32(b); }

        public static f64 RadToDeg(f64 a) { return FromRaw(Fixed64.Mul(a.Raw, 246083499198)); } // 180 / f64.Pi
        public static f64 DegToRad(f64 a) { return FromRaw(Fixed64.Mul(a.Raw, 74961320)); }     // f64.Pi / 180

        public static f64 Div2(f64 a) { return FromRaw(a.Raw >> 1); }
        public static f64 Abs(f64 a) { return FromRaw(Fixed64.Abs(a.Raw)); }
        public static f64 Nabs(f64 a) { return FromRaw(Fixed64.Nabs(a.Raw)); }
        public static int Sign(f64 a) { return Fixed64.Sign(a.Raw); }
        public static f64 Ceil(f64 a) { return FromRaw(Fixed64.Ceil(a.Raw)); }
        public static f64 Floor(f64 a) { return FromRaw(Fixed64.Floor(a.Raw)); }
        public static f64 Round(f64 a) { return FromRaw(Fixed64.Round(a.Raw)); }
        public static f64 Fract(f64 a) { return FromRaw(Fixed64.Fract(a.Raw)); }
        public static f64 Div(f64 a, f64 b) { return FromRaw(Fixed64.Div(a.Raw, b.Raw)); }
        public static f64 DivFast(f64 a, f64 b) { return FromRaw(Fixed64.DivFast(a.Raw, b.Raw)); }
        public static f64 DivFastest(f64 a, f64 b) { return FromRaw(Fixed64.DivFastest(a.Raw, b.Raw)); }
        public static f64 SqrtPrecise(f64 a) { return FromRaw(Fixed64.SqrtPrecise(a.Raw)); }
        public static f64 Sqrt(f64 a) { return FromRaw(Fixed64.Sqrt(a.Raw)); }
        public static f64 SqrtFast(f64 a) { return FromRaw(Fixed64.SqrtFast(a.Raw)); }
        public static f64 SqrtFastest(f64 a) { return FromRaw(Fixed64.SqrtFastest(a.Raw)); }
        public static f64 RSqrt(f64 a) { return FromRaw(Fixed64.RSqrt(a.Raw)); }
        public static f64 RSqrtFast(f64 a) { return FromRaw(Fixed64.RSqrtFast(a.Raw)); }
        public static f64 RSqrtFastest(f64 a) { return FromRaw(Fixed64.RSqrtFastest(a.Raw)); }
        public static f64 Rcp(f64 a) { return FromRaw(Fixed64.Rcp(a.Raw)); }
        public static f64 RcpFast(f64 a) { return FromRaw(Fixed64.RcpFast(a.Raw)); }
        public static f64 RcpFastest(f64 a) { return FromRaw(Fixed64.RcpFastest(a.Raw)); }
        public static f64 Exp(f64 a) { return FromRaw(Fixed64.Exp(a.Raw)); }
        public static f64 ExpFast(f64 a) { return FromRaw(Fixed64.ExpFast(a.Raw)); }
        public static f64 ExpFastest(f64 a) { return FromRaw(Fixed64.ExpFastest(a.Raw)); }
        public static f64 Exp2(f64 a) { return FromRaw(Fixed64.Exp2(a.Raw)); }
        public static f64 Exp2Fast(f64 a) { return FromRaw(Fixed64.Exp2Fast(a.Raw)); }
        public static f64 Exp2Fastest(f64 a) { return FromRaw(Fixed64.Exp2Fastest(a.Raw)); }
        public static f64 Log(f64 a) { return FromRaw(Fixed64.Log(a.Raw)); }
        public static f64 LogFast(f64 a) { return FromRaw(Fixed64.LogFast(a.Raw)); }
        public static f64 LogFastest(f64 a) { return FromRaw(Fixed64.LogFastest(a.Raw)); }
        public static f64 Log2(f64 a) { return FromRaw(Fixed64.Log2(a.Raw)); }
        public static f64 Log2Fast(f64 a) { return FromRaw(Fixed64.Log2Fast(a.Raw)); }
        public static f64 Log2Fastest(f64 a) { return FromRaw(Fixed64.Log2Fastest(a.Raw)); }

        public static f64 Sin(f64 a) { return FromRaw(Fixed64.Sin(a.Raw)); }
        public static f64 SinFast(f64 a) { return FromRaw(Fixed64.SinFast(a.Raw)); }
        public static f64 SinFastest(f64 a) { return FromRaw(Fixed64.SinFastest(a.Raw)); }
        public static f64 Cos(f64 a) { return FromRaw(Fixed64.Cos(a.Raw)); }
        public static f64 CosFast(f64 a) { return FromRaw(Fixed64.CosFast(a.Raw)); }
        public static f64 CosFastest(f64 a) { return FromRaw(Fixed64.CosFastest(a.Raw)); }
        public static f64 Tan(f64 a) { return FromRaw(Fixed64.Tan(a.Raw)); }
        public static f64 TanFast(f64 a) { return FromRaw(Fixed64.TanFast(a.Raw)); }
        public static f64 TanFastest(f64 a) { return FromRaw(Fixed64.TanFastest(a.Raw)); }
        public static f64 Asin(f64 a) { return FromRaw(Fixed64.Asin(a.Raw)); }
        public static f64 AsinFast(f64 a) { return FromRaw(Fixed64.AsinFast(a.Raw)); }
        public static f64 AsinFastest(f64 a) { return FromRaw(Fixed64.AsinFastest(a.Raw)); }
        public static f64 Acos(f64 a) { return FromRaw(Fixed64.Acos(a.Raw)); }
        public static f64 AcosFast(f64 a) { return FromRaw(Fixed64.AcosFast(a.Raw)); }
        public static f64 AcosFastest(f64 a) { return FromRaw(Fixed64.AcosFastest(a.Raw)); }
        public static f64 Atan(f64 a) { return FromRaw(Fixed64.Atan(a.Raw)); }
        public static f64 AtanFast(f64 a) { return FromRaw(Fixed64.AtanFast(a.Raw)); }
        public static f64 AtanFastest(f64 a) { return FromRaw(Fixed64.AtanFastest(a.Raw)); }
        public static f64 Atan2(f64 y, f64 x) { return FromRaw(Fixed64.Atan2(y.Raw, x.Raw)); }
        public static f64 Atan2Fast(f64 y, f64 x) { return FromRaw(Fixed64.Atan2Fast(y.Raw, x.Raw)); }
        public static f64 Atan2Fastest(f64 y, f64 x) { return FromRaw(Fixed64.Atan2Fastest(y.Raw, x.Raw)); }
        public static f64 Pow(f64 a, f64 b) { return FromRaw(Fixed64.Pow(a.Raw, b.Raw)); }
        public static f64 PowFast(f64 a, f64 b) { return FromRaw(Fixed64.PowFast(a.Raw, b.Raw)); }
        public static f64 PowFastest(f64 a, f64 b) { return FromRaw(Fixed64.PowFastest(a.Raw, b.Raw)); }

        public static f64 Min(f64 a, f64 b) { return FromRaw(Fixed64.Min(a.Raw, b.Raw)); }
        public static f64 Max(f64 a, f64 b) { return FromRaw(Fixed64.Max(a.Raw, b.Raw)); }
        public static f64 Clamp(f64 a, f64 min, f64 max) { return FromRaw(Fixed64.Clamp(a.Raw, min.Raw, max.Raw)); }
        public static f64 Clamp01(f64 a) { return FromRaw(Fixed64.Clamp(a.Raw, Fixed64.Zero, Fixed64.One)); }

        public static f64 Lerp(f64 a, f64 b, f64 t)
        {
            long tb = t.Raw;
            long ta = Fixed64.One - tb;
            return FromRaw(Fixed64.Mul(a.Raw, ta) + Fixed64.Mul(b.Raw, tb));
        }

        public bool Equals(f64 other)
        {
            return (Raw == other.Raw);
        }

        public override bool Equals(object obj)
        {
            if (!(obj is f64))
                return false;
            return ((f64)obj).Raw == Raw;
        }

        public int CompareTo(f64 other)
        {
            if (Raw < other.Raw) return -1;
            if (Raw > other.Raw) return +1;
            return 0;
        }

        public override string ToString()
        {
            return Fixed64.ToString(Raw);
        }

        public override int GetHashCode()
        {
            return Raw.GetHashCode();
        }

        int IComparable.CompareTo(object obj)
        {
            if (obj is f64 other)
                return CompareTo(other);
            else if (obj is null)
                return 1;
            // don't allow comparisons with other numeric or non-numeric types.
            throw new ArgumentException("f64 can only be compared against another f64.");
        }
    }
}
