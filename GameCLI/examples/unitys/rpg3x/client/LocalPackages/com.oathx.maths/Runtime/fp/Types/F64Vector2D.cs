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
    /// Vector2 struct with signed 32.32 fixed point components.
    /// </summary>
    [Serializable]
    public struct F64Vector2D : IEquatable<F64Vector2D>
    {
        // Constants
        public static F64Vector2D Zero     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector2D(Fixed64.Zero, Fixed64.Zero); } }
        public static F64Vector2D One      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector2D(Fixed64.One, Fixed64.One); } }
        public static F64Vector2D Down     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector2D(Fixed64.Zero, Fixed64.Neg1); } }
        public static F64Vector2D Up       { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector2D(Fixed64.Zero, Fixed64.One); } }
        public static F64Vector2D Left     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector2D(Fixed64.Neg1, Fixed64.Zero); } }
        public static F64Vector2D Right    { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector2D(Fixed64.One, Fixed64.Zero); } }
        public static F64Vector2D AxisX    { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector2D(Fixed64.One, Fixed64.Zero); } }
        public static F64Vector2D AxisY    { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector2D(Fixed64.Zero, Fixed64.One); } }

        // Raw components
        public long RawX;
        public long RawY;

        // f64 accessors
        public f64 X { get { return f64.FromRaw(RawX); } set { RawX = value.Raw; } }
        public f64 Y { get { return f64.FromRaw(RawY); } set { RawY = value.Raw; } }

        public F64Vector2D(f64 x, f64 y)
        {
            RawX = x.Raw;
            RawY = y.Raw;
        }

        // raw ctor only for internal usage
        private F64Vector2D(long x, long y)
        {
            RawX = x;
            RawY = y;
        }

        public static F64Vector2D FromRaw(long rawX, long rawY) { return new F64Vector2D(rawX, rawY); }
        public static F64Vector2D FromInt(int x, int y) { return new F64Vector2D(Fixed64.FromInt(x), Fixed64.FromInt(y)); }
        public static F64Vector2D FromFloat(float x, float y) { return new F64Vector2D(Fixed64.FromFloat(x), Fixed64.FromFloat(y)); }
        public static F64Vector2D FromDouble(double x, double y) { return new F64Vector2D(Fixed64.FromDouble(x), Fixed64.FromDouble(y)); }

        public static F64Vector2D operator -(F64Vector2D a) { return new F64Vector2D(-a.RawX, -a.RawY); }
        public static F64Vector2D operator +(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(a.RawX + b.RawX, a.RawY + b.RawY); }
        public static F64Vector2D operator -(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(a.RawX - b.RawX, a.RawY - b.RawY); }
        public static F64Vector2D operator *(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(Fixed64.Mul(a.RawX, b.RawX), Fixed64.Mul(a.RawY, b.RawY)); }
        public static F64Vector2D operator /(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(Fixed64.DivPrecise(a.RawX, b.RawX), Fixed64.DivPrecise(a.RawY, b.RawY)); }
        public static F64Vector2D operator %(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(a.RawX % b.RawX, a.RawY % b.RawY); }

        public static F64Vector2D operator +(f64 a, F64Vector2D b) { return new F64Vector2D(a.Raw + b.RawX, a.Raw + b.RawY); }
        public static F64Vector2D operator +(F64Vector2D a, f64 b) { return new F64Vector2D(a.RawX + b.Raw, a.RawY + b.Raw); }
        public static F64Vector2D operator -(f64 a, F64Vector2D b) { return new F64Vector2D(a.Raw - b.RawX, a.Raw - b.RawY); }
        public static F64Vector2D operator -(F64Vector2D a, f64 b) { return new F64Vector2D(a.RawX - b.Raw, a.RawY - b.Raw); }
        public static F64Vector2D operator *(f64 a, F64Vector2D b) { return new F64Vector2D(Fixed64.Mul(a.Raw, b.RawX), Fixed64.Mul(a.Raw, b.RawY)); }
        public static F64Vector2D operator *(F64Vector2D a, f64 b) { return new F64Vector2D(Fixed64.Mul(a.RawX, b.Raw), Fixed64.Mul(a.RawY, b.Raw)); }
        public static F64Vector2D operator /(f64 a, F64Vector2D b) { return new F64Vector2D(Fixed64.DivPrecise(a.Raw, b.RawX), Fixed64.DivPrecise(a.Raw, b.RawY)); }
        public static F64Vector2D operator /(F64Vector2D a, f64 b) { return new F64Vector2D(Fixed64.DivPrecise(a.RawX, b.Raw), Fixed64.DivPrecise(a.RawY, b.Raw)); }
        public static F64Vector2D operator %(f64 a, F64Vector2D b) { return new F64Vector2D(a.Raw % b.RawX, a.Raw % b.RawY); }
        public static F64Vector2D operator %(F64Vector2D a, f64 b) { return new F64Vector2D(a.RawX % b.Raw, a.RawY % b.Raw); }

        public static bool operator ==(F64Vector2D a, F64Vector2D b) { return a.RawX == b.RawX && a.RawY == b.RawY; }
        public static bool operator !=(F64Vector2D a, F64Vector2D b) { return a.RawX != b.RawX || a.RawY != b.RawY; }

        public static F64Vector2D Div(F64Vector2D a, f64 b) { long oob = Fixed64.Rcp(b.Raw); return new F64Vector2D(Fixed64.Mul(a.RawX, oob), Fixed64.Mul(a.RawY, oob)); }
        public static F64Vector2D DivFast(F64Vector2D a, f64 b) { long oob = Fixed64.RcpFast(b.Raw); return new F64Vector2D(Fixed64.Mul(a.RawX, oob), Fixed64.Mul(a.RawY, oob)); }
        public static F64Vector2D DivFastest(F64Vector2D a, f64 b) { long oob = Fixed64.RcpFastest(b.Raw); return new F64Vector2D(Fixed64.Mul(a.RawX, oob), Fixed64.Mul(a.RawY, oob)); }
        public static F64Vector2D Div(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(Fixed64.Div(a.RawX, b.RawX), Fixed64.Div(a.RawY, b.RawY)); }
        public static F64Vector2D DivFast(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(Fixed64.DivFast(a.RawX, b.RawX), Fixed64.DivFast(a.RawY, b.RawY)); }
        public static F64Vector2D DivFastest(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(Fixed64.DivFastest(a.RawX, b.RawX), Fixed64.DivFastest(a.RawY, b.RawY)); }
        public static F64Vector2D SqrtPrecise(F64Vector2D a) { return new F64Vector2D(Fixed64.SqrtPrecise(a.RawX), Fixed64.SqrtPrecise(a.RawY)); }
        public static F64Vector2D Sqrt(F64Vector2D a) { return new F64Vector2D(Fixed64.Sqrt(a.RawX), Fixed64.Sqrt(a.RawY)); }
        public static F64Vector2D SqrtFast(F64Vector2D a) { return new F64Vector2D(Fixed64.SqrtFast(a.RawX), Fixed64.SqrtFast(a.RawY)); }
        public static F64Vector2D SqrtFastest(F64Vector2D a) { return new F64Vector2D(Fixed64.SqrtFastest(a.RawX), Fixed64.SqrtFastest(a.RawY)); }
        public static F64Vector2D RSqrt(F64Vector2D a) { return new F64Vector2D(Fixed64.RSqrt(a.RawX), Fixed64.RSqrt(a.RawY)); }
        public static F64Vector2D RSqrtFast(F64Vector2D a) { return new F64Vector2D(Fixed64.RSqrtFast(a.RawX), Fixed64.RSqrtFast(a.RawY)); }
        public static F64Vector2D RSqrtFastest(F64Vector2D a) { return new F64Vector2D(Fixed64.RSqrtFastest(a.RawX), Fixed64.RSqrtFastest(a.RawY)); }
        public static F64Vector2D Rcp(F64Vector2D a) { return new F64Vector2D(Fixed64.Rcp(a.RawX), Fixed64.Rcp(a.RawY)); }
        public static F64Vector2D RcpFast(F64Vector2D a) { return new F64Vector2D(Fixed64.RcpFast(a.RawX), Fixed64.RcpFast(a.RawY)); }
        public static F64Vector2D RcpFastest(F64Vector2D a) { return new F64Vector2D(Fixed64.RcpFastest(a.RawX), Fixed64.RcpFastest(a.RawY)); }
        public static F64Vector2D Exp(F64Vector2D a) { return new F64Vector2D(Fixed64.Exp(a.RawX), Fixed64.Exp(a.RawY)); }
        public static F64Vector2D ExpFast(F64Vector2D a) { return new F64Vector2D(Fixed64.ExpFast(a.RawX), Fixed64.ExpFast(a.RawY)); }
        public static F64Vector2D ExpFastest(F64Vector2D a) { return new F64Vector2D(Fixed64.ExpFastest(a.RawX), Fixed64.ExpFastest(a.RawY)); }
        public static F64Vector2D Exp2(F64Vector2D a) { return new F64Vector2D(Fixed64.Exp2(a.RawX), Fixed64.Exp2(a.RawY)); }
        public static F64Vector2D Exp2Fast(F64Vector2D a) { return new F64Vector2D(Fixed64.Exp2Fast(a.RawX), Fixed64.Exp2Fast(a.RawY)); }
        public static F64Vector2D Exp2Fastest(F64Vector2D a) { return new F64Vector2D(Fixed64.Exp2Fastest(a.RawX), Fixed64.Exp2Fastest(a.RawY)); }
        public static F64Vector2D Log(F64Vector2D a) { return new F64Vector2D(Fixed64.Log(a.RawX), Fixed64.Log(a.RawY)); }
        public static F64Vector2D LogFast(F64Vector2D a) { return new F64Vector2D(Fixed64.LogFast(a.RawX), Fixed64.LogFast(a.RawY)); }
        public static F64Vector2D LogFastest(F64Vector2D a) { return new F64Vector2D(Fixed64.LogFastest(a.RawX), Fixed64.LogFastest(a.RawY)); }
        public static F64Vector2D Log2(F64Vector2D a) { return new F64Vector2D(Fixed64.Log2(a.RawX), Fixed64.Log2(a.RawY)); }
        public static F64Vector2D Log2Fast(F64Vector2D a) { return new F64Vector2D(Fixed64.Log2Fast(a.RawX), Fixed64.Log2Fast(a.RawY)); }
        public static F64Vector2D Log2Fastest(F64Vector2D a) { return new F64Vector2D(Fixed64.Log2Fastest(a.RawX), Fixed64.Log2Fastest(a.RawY)); }
        public static F64Vector2D Sin(F64Vector2D a) { return new F64Vector2D(Fixed64.Sin(a.RawX), Fixed64.Sin(a.RawY)); }
        public static F64Vector2D SinFast(F64Vector2D a) { return new F64Vector2D(Fixed64.SinFast(a.RawX), Fixed64.SinFast(a.RawY)); }
        public static F64Vector2D SinFastest(F64Vector2D a) { return new F64Vector2D(Fixed64.SinFastest(a.RawX), Fixed64.SinFastest(a.RawY)); }
        public static F64Vector2D Cos(F64Vector2D a) { return new F64Vector2D(Fixed64.Cos(a.RawX), Fixed64.Cos(a.RawY)); }
        public static F64Vector2D CosFast(F64Vector2D a) { return new F64Vector2D(Fixed64.CosFast(a.RawX), Fixed64.CosFast(a.RawY)); }
        public static F64Vector2D CosFastest(F64Vector2D a) { return new F64Vector2D(Fixed64.CosFastest(a.RawX), Fixed64.CosFastest(a.RawY)); }

        public static F64Vector2D Pow(F64Vector2D a, f64 b) { return new F64Vector2D(Fixed64.Pow(a.RawX, b.Raw), Fixed64.Pow(a.RawY, b.Raw)); }
        public static F64Vector2D PowFast(F64Vector2D a, f64 b) { return new F64Vector2D(Fixed64.PowFast(a.RawX, b.Raw), Fixed64.PowFast(a.RawY, b.Raw)); }
        public static F64Vector2D PowFastest(F64Vector2D a, f64 b) { return new F64Vector2D(Fixed64.PowFastest(a.RawX, b.Raw), Fixed64.PowFastest(a.RawY, b.Raw)); }
        public static F64Vector2D Pow(f64 a, F64Vector2D b) { return new F64Vector2D(Fixed64.Pow(a.Raw, b.RawX), Fixed64.Pow(a.Raw, b.RawY)); }
        public static F64Vector2D PowFast(f64 a, F64Vector2D b) { return new F64Vector2D(Fixed64.PowFast(a.Raw, b.RawX), Fixed64.PowFast(a.Raw, b.RawY)); }
        public static F64Vector2D PowFastest(f64 a, F64Vector2D b) { return new F64Vector2D(Fixed64.PowFastest(a.Raw, b.RawX), Fixed64.PowFastest(a.Raw, b.RawY)); }
        public static F64Vector2D Pow(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(Fixed64.Pow(a.RawX, b.RawX), Fixed64.Pow(a.RawY, b.RawY)); }
        public static F64Vector2D PowFast(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(Fixed64.PowFast(a.RawX, b.RawX), Fixed64.PowFast(a.RawY, b.RawY)); }
        public static F64Vector2D PowFastest(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(Fixed64.PowFastest(a.RawX, b.RawX), Fixed64.PowFastest(a.RawY, b.RawY)); }

        public static f64 Length(F64Vector2D a) { return f64.FromRaw(Fixed64.Sqrt(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY))); }
        public static f64 LengthFast(F64Vector2D a) { return f64.FromRaw(Fixed64.SqrtFast(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY))); }
        public static f64 LengthFastest(F64Vector2D a) { return f64.FromRaw(Fixed64.SqrtFastest(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY))); }
        public static f64 LengthSqr(F64Vector2D a) { return f64.FromRaw(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY)); }
        public static F64Vector2D Normalize(F64Vector2D a) { f64 ooLen = f64.FromRaw(Fixed64.RSqrt(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY))); return ooLen * a; }
        public static F64Vector2D NormalizeFast(F64Vector2D a) { f64 ooLen = f64.FromRaw(Fixed64.RSqrtFast(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY))); return ooLen * a; }
        public static F64Vector2D NormalizeFastest(F64Vector2D a) { f64 ooLen = f64.FromRaw(Fixed64.RSqrtFastest(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY))); return ooLen * a; }

        public static f64 Dot(F64Vector2D a, F64Vector2D b) { return f64.FromRaw(Fixed64.Mul(a.RawX, b.RawX) + Fixed64.Mul(a.RawY, b.RawY)); }
        public static f64 Cross(F64Vector2D a, F64Vector2D b) { return f64.FromRaw(Fixed64.Mul(a.RawX, b.RawY) - Fixed64.Mul(a.RawY, b.RawX)); }
        public static f64 Distance(F64Vector2D a, F64Vector2D b) { return Length(a - b); }
        public static f64 DistanceFast(F64Vector2D a, F64Vector2D b) { return LengthFast(a - b); }
        public static f64 DistanceFastest(F64Vector2D a, F64Vector2D b) { return LengthFastest(a - b); }

        public static F64Vector2D Min(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(Fixed64.Min(a.RawX, b.RawX), Fixed64.Min(a.RawY, b.RawY)); }
        public static F64Vector2D Max(F64Vector2D a, F64Vector2D b) { return new F64Vector2D(Fixed64.Max(a.RawX, b.RawX), Fixed64.Max(a.RawY, b.RawY)); }

        public static F64Vector2D Clamp(F64Vector2D a, f64 min, f64 max)
        {
            return new F64Vector2D(
                Fixed64.Clamp(a.RawX, min.Raw, max.Raw),
                Fixed64.Clamp(a.RawY, min.Raw, max.Raw));
        }

        public static F64Vector2D Clamp(F64Vector2D a, F64Vector2D min, F64Vector2D max)
        {
            return new F64Vector2D(
                Fixed64.Clamp(a.RawX, min.RawX, max.RawX),
                Fixed64.Clamp(a.RawY, min.RawY, max.RawY));
        }

        public static F64Vector2D Lerp(F64Vector2D a, F64Vector2D b, f64 t)
        {
            long tb = t.Raw;
            long ta = Fixed64.One - tb;
            return new F64Vector2D(
                Fixed64.Mul(a.RawX, ta) + Fixed64.Mul(b.RawX, tb),
                Fixed64.Mul(a.RawY, ta) + Fixed64.Mul(b.RawY, tb));
        }

        public bool Equals(F64Vector2D other)
        {
            return (this == other);
        }

        public override bool Equals(object obj)
        {
            if (!(obj is F64Vector2D))
                return false;
            return ((F64Vector2D)obj) == this;
        }

        public override string ToString()
        {
            return "(" + Fixed64.ToString(RawX) + ", " + Fixed64.ToString(RawY) + ")";
        }

        public override int GetHashCode()
        {
            return RawX.GetHashCode() ^ RawY.GetHashCode() * 7919;
        }
    }
}
