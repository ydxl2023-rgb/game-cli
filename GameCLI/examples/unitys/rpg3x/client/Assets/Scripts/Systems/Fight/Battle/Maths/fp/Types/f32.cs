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
    /// Signed 16.16 fixed point value struct.
    /// </summary>
    [Serializable]
    public struct f32 : IComparable<f32>, IEquatable<f32>, IComparable
    {
        // Constants
        public static f32 Neg1      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed32.Neg1); } }
        public static f32 Zero      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed32.Zero); } }
        public static f32 Half      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed32.Half); } }
        public static f32 One       { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed32.One); } }
        public static f32 Two       { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed32.Two); } }
        public static f32 Pi        { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed32.Pi); } }
        public static f32 Pi2       { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed32.Pi2); } }
        public static f32 PiHalf    { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed32.PiHalf); } }
        public static f32 E         { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed32.E); } }

        public static f32 MinValue  { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed32.MinValue); } }
        public static f32 MaxValue  { [MethodImpl(FixedUtil.AggressiveInlining)] get { return FromRaw(Fixed32.MaxValue); } }

        // Raw fixed point value
        public int Raw;

        // Construction
        [MethodImpl(FixedUtil.AggressiveInlining)] public static f32 FromRaw(int raw) { f32 v; v.Raw = raw; return v; }
        [MethodImpl(FixedUtil.AggressiveInlining)] public static f32 FromInt(int v) { return FromRaw(Fixed32.FromInt(v)); }
        [MethodImpl(FixedUtil.AggressiveInlining)] public static f32 FromFloat(float v) { return FromRaw(Fixed32.FromFloat(v)); }
        [MethodImpl(FixedUtil.AggressiveInlining)] public static f32 FromDouble(double v) { return FromRaw(Fixed32.FromDouble(v)); }
        [MethodImpl(FixedUtil.AggressiveInlining)] public static f32 FromFix64(f64 v) { return FromRaw((int)(v.Raw >> 16)); }

        // Conversions
        public static int FloorToInt(f32 a) { return Fixed32.FloorToInt(a.Raw); }
        public static int CeilToInt(f32 a) { return Fixed32.CeilToInt(a.Raw); }
        public static int RoundToInt(f32 a) { return Fixed32.RoundToInt(a.Raw); }
        public float Float { get { return Fixed32.ToFloat(Raw); } }
        public double Double { get { return Fixed32.ToDouble(Raw); } }

        // Creates the fixed point number that's a divided by b.
        public static f32 Ratio(int a, int b) { return f32.FromRaw((int)(((long)a << 16) / b)); }
        // Creates the fixed point number that's a divided by 10.
        public static f32 Ratio10(int a) { return f32.FromRaw((int)(((long)a << 16) / 10)); }
        // Creates the fixed point number that's a divided by 100.
        public static f32 Ratio100(int a) { return f32.FromRaw((int)(((long)a << 16) / 100)); }
        // Creates the fixed point number that's a divided by 1000.
        public static f32 Ratio1000(int a) { return f32.FromRaw((int)(((long)a << 16) / 1000)); }

        // Operators
        public static f32 operator -(f32 v1) { return FromRaw(-v1.Raw); }

        //public static f32 operator +(f32 v1, f32 v2) { f32 r; r.raw = v1.raw + v2.raw; return r; }
        public static f32 operator +(f32 v1, f32 v2) { return FromRaw(v1.Raw + v2.Raw); }
        public static f32 operator -(f32 v1, f32 v2) { return FromRaw(v1.Raw - v2.Raw); }
        public static f32 operator *(f32 v1, f32 v2) { return FromRaw(Fixed32.Mul(v1.Raw, v2.Raw)); }
        public static f32 operator /(f32 v1, f32 v2) { return FromRaw(Fixed32.DivPrecise(v1.Raw, v2.Raw)); }
        public static f32 operator %(f32 v1, f32 v2) { return FromRaw(Fixed32.Mod(v1.Raw, v2.Raw)); }

        public static f32 operator +(f32 v1, int v2) { return FromRaw(v1.Raw + Fixed32.FromInt(v2)); }
        public static f32 operator +(int v1, f32 v2) { return FromRaw(Fixed32.FromInt(v1) + v2.Raw); }
        public static f32 operator -(f32 v1, int v2) { return FromRaw(v1.Raw - Fixed32.FromInt(v2)); }
        public static f32 operator -(int v1, f32 v2) { return FromRaw(Fixed32.FromInt(v1) - v2.Raw); }
        public static f32 operator *(f32 v1, int v2) { return FromRaw(v1.Raw * (int)v2); }
        public static f32 operator *(int v1, f32 v2) { return FromRaw((int)v1 * v2.Raw); }
        public static f32 operator /(f32 v1, int v2) { return FromRaw(v1.Raw / (int)v2); }
        public static f32 operator /(int v1, f32 v2) { return FromRaw(Fixed32.DivPrecise(Fixed32.FromInt(v1), v2.Raw)); }
        public static f32 operator %(f32 v1, int v2) { return FromRaw(Fixed32.Mod(v1.Raw, Fixed32.FromInt(v2))); }
        public static f32 operator %(int v1, f32 v2) { return FromRaw(Fixed32.Mod(Fixed32.FromInt(v1), v2.Raw)); }

        public static f32 operator ++(f32 v1) { return FromRaw(v1.Raw + Fixed32.One); }
        public static f32 operator --(f32 v1) { return FromRaw(v1.Raw - Fixed32.One); }

        public static bool operator ==(f32 v1, f32 v2) { return v1.Raw == v2.Raw; }
        public static bool operator !=(f32 v1, f32 v2) { return v1.Raw != v2.Raw; }
        public static bool operator <(f32 v1, f32 v2) { return v1.Raw < v2.Raw; }
        public static bool operator <=(f32 v1, f32 v2) { return v1.Raw <= v2.Raw; }
        public static bool operator >(f32 v1, f32 v2) { return v1.Raw > v2.Raw; }
        public static bool operator >=(f32 v1, f32 v2) { return v1.Raw >= v2.Raw; }

        public static bool operator ==(int v1, f32 v2) { return Fixed32.FromInt(v1) == v2.Raw; }
        public static bool operator ==(f32 v1, int v2) { return v1.Raw == Fixed32.FromInt(v2); }
        public static bool operator !=(int v1, f32 v2) { return Fixed32.FromInt(v1) != v2.Raw; }
        public static bool operator !=(f32 v1, int v2) { return v1.Raw != Fixed32.FromInt(v2); }
        public static bool operator <(int v1, f32 v2) { return Fixed32.FromInt(v1) < v2.Raw; }
        public static bool operator <(f32 v1, int v2) { return v1.Raw < Fixed32.FromInt(v2); }
        public static bool operator <=(int v1, f32 v2) { return Fixed32.FromInt(v1) <= v2.Raw; }
        public static bool operator <=(f32 v1, int v2) { return v1.Raw <= Fixed32.FromInt(v2); }
        public static bool operator >(int v1, f32 v2) { return Fixed32.FromInt(v1) > v2.Raw; }
        public static bool operator >(f32 v1, int v2) { return v1.Raw > Fixed32.FromInt(v2); }
        public static bool operator >=(int v1, f32 v2) { return Fixed32.FromInt(v1) >= v2.Raw; }
        public static bool operator >=(f32 v1, int v2) { return v1.Raw >= Fixed32.FromInt(v2); }

        public static f32 RadToDeg(f32 a) { return FromRaw(Fixed32.Mul(a.Raw, 3754943)); }  // 180 / f32.Pi
        public static f32 DegToRad(f32 a) { return FromRaw(Fixed32.Mul(a.Raw, 1143)); }     // f32.Pi / 180

        public static f32 Div2(f32 a) { return FromRaw(a.Raw >> 1); }
        public static f32 Abs(f32 a) { return FromRaw(Fixed32.Abs(a.Raw)); }
        public static f32 Nabs(f32 a) { return FromRaw(Fixed32.Nabs(a.Raw)); }
        public static int Sign(f32 a) { return Fixed32.Sign(a.Raw); }
        public static f32 Ceil(f32 a) { return FromRaw(Fixed32.Ceil(a.Raw)); }
        public static f32 Floor(f32 a) { return FromRaw(Fixed32.Floor(a.Raw)); }
        public static f32 Round(f32 a) { return FromRaw(Fixed32.Round(a.Raw)); }
        public static f32 Fract(f32 a) { return FromRaw(Fixed32.Fract(a.Raw)); }
        public static f32 Div(f32 a, f32 b) { return FromRaw(Fixed32.Div(a.Raw, b.Raw)); }
        public static f32 DivFast(f32 a, f32 b) { return FromRaw(Fixed32.DivFast(a.Raw, b.Raw)); }
        public static f32 DivFastest(f32 a, f32 b) { return FromRaw(Fixed32.DivFastest(a.Raw, b.Raw)); }
        public static f32 SqrtPrecise(f32 a) { return FromRaw(Fixed32.SqrtPrecise(a.Raw)); }
        public static f32 Sqrt(f32 a) { return FromRaw(Fixed32.Sqrt(a.Raw)); }
        public static f32 SqrtFast(f32 a) { return FromRaw(Fixed32.SqrtFast(a.Raw)); }
        public static f32 SqrtFastest(f32 a) { return FromRaw(Fixed32.SqrtFastest(a.Raw)); }
        public static f32 RSqrt(f32 a) { return FromRaw(Fixed32.RSqrt(a.Raw)); }
        public static f32 RSqrtFast(f32 a) { return FromRaw(Fixed32.RSqrtFast(a.Raw)); }
        public static f32 RSqrtFastest(f32 a) { return FromRaw(Fixed32.RSqrtFastest(a.Raw)); }
        public static f32 Rcp(f32 a) { return FromRaw(Fixed32.Rcp(a.Raw)); }
        public static f32 RcpFast(f32 a) { return FromRaw(Fixed32.RcpFast(a.Raw)); }
        public static f32 RcpFastest(f32 a) { return FromRaw(Fixed32.RcpFastest(a.Raw)); }
        public static f32 Exp(f32 a) { return FromRaw(Fixed32.Exp(a.Raw)); }
        public static f32 ExpFast(f32 a) { return FromRaw(Fixed32.ExpFast(a.Raw)); }
        public static f32 ExpFastest(f32 a) { return FromRaw(Fixed32.ExpFastest(a.Raw)); }
        public static f32 Exp2(f32 a) { return FromRaw(Fixed32.Exp2(a.Raw)); }
        public static f32 Exp2Fast(f32 a) { return FromRaw(Fixed32.Exp2Fast(a.Raw)); }
        public static f32 Exp2Fastest(f32 a) { return FromRaw(Fixed32.Exp2Fastest(a.Raw)); }
        public static f32 Log(f32 a) { return FromRaw(Fixed32.Log(a.Raw)); }
        public static f32 LogFast(f32 a) { return FromRaw(Fixed32.LogFast(a.Raw)); }
        public static f32 LogFastest(f32 a) { return FromRaw(Fixed32.LogFastest(a.Raw)); }
        public static f32 Log2(f32 a) { return FromRaw(Fixed32.Log2(a.Raw)); }
        public static f32 Log2Fast(f32 a) { return FromRaw(Fixed32.Log2Fast(a.Raw)); }
        public static f32 Log2Fastest(f32 a) { return FromRaw(Fixed32.Log2Fastest(a.Raw)); }

        public static f32 Sin(f32 a) { return FromRaw(Fixed32.Sin(a.Raw)); }
        public static f32 SinFast(f32 a) { return FromRaw(Fixed32.SinFast(a.Raw)); }
        public static f32 SinFastest(f32 a) { return FromRaw(Fixed32.SinFastest(a.Raw)); }
        public static f32 Cos(f32 a) { return FromRaw(Fixed32.Cos(a.Raw)); }
        public static f32 CosFast(f32 a) { return FromRaw(Fixed32.CosFast(a.Raw)); }
        public static f32 CosFastest(f32 a) { return FromRaw(Fixed32.CosFastest(a.Raw)); }
        public static f32 Tan(f32 a) { return FromRaw(Fixed32.Tan(a.Raw)); }
        public static f32 TanFast(f32 a) { return FromRaw(Fixed32.TanFast(a.Raw)); }
        public static f32 TanFastest(f32 a) { return FromRaw(Fixed32.TanFastest(a.Raw)); }
        public static f32 Asin(f32 a) { return FromRaw(Fixed32.Asin(a.Raw)); }
        public static f32 AsinFast(f32 a) { return FromRaw(Fixed32.AsinFast(a.Raw)); }
        public static f32 AsinFastest(f32 a) { return FromRaw(Fixed32.AsinFastest(a.Raw)); }
        public static f32 Acos(f32 a) { return FromRaw(Fixed32.Acos(a.Raw)); }
        public static f32 AcosFast(f32 a) { return FromRaw(Fixed32.AcosFast(a.Raw)); }
        public static f32 AcosFastest(f32 a) { return FromRaw(Fixed32.AcosFastest(a.Raw)); }
        public static f32 Atan(f32 a) { return FromRaw(Fixed32.Atan(a.Raw)); }
        public static f32 AtanFast(f32 a) { return FromRaw(Fixed32.AtanFast(a.Raw)); }
        public static f32 AtanFastest(f32 a) { return FromRaw(Fixed32.AtanFastest(a.Raw)); }
        public static f32 Atan2(f32 y, f32 x) { return FromRaw(Fixed32.Atan2(y.Raw, x.Raw)); }
        public static f32 Atan2Fast(f32 y, f32 x) { return FromRaw(Fixed32.Atan2Fast(y.Raw, x.Raw)); }
        public static f32 Atan2Fastest(f32 y, f32 x) { return FromRaw(Fixed32.Atan2Fastest(y.Raw, x.Raw)); }
        public static f32 Pow(f32 a, f32 b) { return FromRaw(Fixed32.Pow(a.Raw, b.Raw)); }
        public static f32 PowFast(f32 a, f32 b) { return FromRaw(Fixed32.PowFast(a.Raw, b.Raw)); }
        public static f32 PowFastest(f32 a, f32 b) { return FromRaw(Fixed32.PowFastest(a.Raw, b.Raw)); }

        public static f32 Min(f32 a, f32 b) { return FromRaw(Fixed32.Min(a.Raw, b.Raw)); }
        public static f32 Max(f32 a, f32 b) { return FromRaw(Fixed32.Max(a.Raw, b.Raw)); }
        public static f32 Clamp(f32 a, f32 min, f32 max) { return FromRaw(Fixed32.Clamp(a.Raw, min.Raw, max.Raw)); }
        public static f32 Clamp01(f32 a) { return FromRaw(Fixed32.Clamp(a.Raw, Fixed32.Zero, Fixed32.One)); }

        public static f32 Lerp(f32 a, f32 b, f32 t)
        {
            int tb = t.Raw;
            int ta = Fixed32.One - tb;
            return FromRaw(Fixed32.Mul(a.Raw, ta) + Fixed32.Mul(b.Raw, tb));
        }

        public bool Equals(f32 other)
        {
            return (Raw == other.Raw);
        }

        public override bool Equals(object obj)
        {
            if (!(obj is f32))
                return false;
            return ((f32)obj).Raw == Raw;
        }

        public int CompareTo(f32 other)
        {
            if (Raw < other.Raw) return -1;
            if (Raw > other.Raw) return +1;
            return 0;
        }

        public override string ToString()
        {
            return Fixed32.ToString(Raw);
        }

        public override int GetHashCode()
        {
            return Raw;
        }

        int IComparable.CompareTo(object obj)
        {
            if (obj is f32 other)
                return CompareTo(other);
            else if (obj is null)
                return 1;
            // don't allow comparisons with other numeric or non-numeric types.
            throw new ArgumentException("f32 can only be compared against another f32.");
        }
    }
}
