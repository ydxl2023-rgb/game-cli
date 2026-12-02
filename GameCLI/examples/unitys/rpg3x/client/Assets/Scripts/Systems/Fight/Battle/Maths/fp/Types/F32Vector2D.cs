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
    /// Vector2 struct with signed 16.16 fixed point components.
    /// </summary>
    [Serializable]
    public struct F32Vector2D : IEquatable<F32Vector2D>
    {
        // Constants
        public static F32Vector2D Zero     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector2D(Fixed32.Zero, Fixed32.Zero); } }
        public static F32Vector2D One      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector2D(Fixed32.One, Fixed32.One); } }
        public static F32Vector2D Half     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector2D(Fixed32.Half, Fixed32.Half); } }
        public static F32Vector2D Down     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector2D(Fixed32.Zero, Fixed32.Neg1); } }
        public static F32Vector2D Up       { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector2D(Fixed32.Zero, Fixed32.One); } }
        public static F32Vector2D Left     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector2D(Fixed32.Neg1, Fixed32.Zero); } }
        public static F32Vector2D Right    { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector2D(Fixed32.One, Fixed32.Zero); } }
        public static F32Vector2D AxisX    { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector2D(Fixed32.One, Fixed32.Zero); } }
        public static F32Vector2D AxisY    { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector2D(Fixed32.Zero, Fixed32.One); } }

        // Raw components
        public int RawX;
        public int RawY;

        // f32 accessors
        public f32 X { get { return f32.FromRaw(RawX); } set { RawX = value.Raw; } }
        public f32 Y { get { return f32.FromRaw(RawY); } set { RawY = value.Raw; } }

        public F32Vector2D(f32 x, f32 y)
        {
            RawX = x.Raw;
            RawY = y.Raw;
        }

        // raw ctor only for internal usage
        private F32Vector2D(int x, int y)
        {
            RawX = x;
            RawY = y;
        }

        public static F32Vector2D FromRaw(int rawX, int rawY) { return new F32Vector2D(rawX, rawY); }
        public static F32Vector2D FromInt(int x, int y) { return new F32Vector2D(Fixed32.FromInt(x), Fixed32.FromInt(y)); }
        public static F32Vector2D FromFloat(float x, float y) { return new F32Vector2D(Fixed32.FromFloat(x), Fixed32.FromFloat(y)); }
        public static F32Vector2D FromDouble(double x, double y) { return new F32Vector2D(Fixed32.FromDouble(x), Fixed32.FromDouble(y)); }

        public static F32Vector2D operator -(F32Vector2D a) { return new F32Vector2D(-a.RawX, -a.RawY); }
        public static F32Vector2D operator +(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(a.RawX + b.RawX, a.RawY + b.RawY); }
        public static F32Vector2D operator -(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(a.RawX - b.RawX, a.RawY - b.RawY); }
        public static F32Vector2D operator *(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(Fixed32.Mul(a.RawX, b.RawX), Fixed32.Mul(a.RawY, b.RawY)); }
        public static F32Vector2D operator /(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(Fixed32.DivPrecise(a.RawX, b.RawX), Fixed32.DivPrecise(a.RawY, b.RawY)); }
        public static F32Vector2D operator %(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(a.RawX % b.RawX, a.RawY % b.RawY); }

        public static F32Vector2D operator +(f32 a, F32Vector2D b) { return new F32Vector2D(a.Raw + b.RawX, a.Raw + b.RawY); }
        public static F32Vector2D operator +(F32Vector2D a, f32 b) { return new F32Vector2D(a.RawX + b.Raw, a.RawY + b.Raw); }
        public static F32Vector2D operator -(f32 a, F32Vector2D b) { return new F32Vector2D(a.Raw - b.RawX, a.Raw - b.RawY); }
        public static F32Vector2D operator -(F32Vector2D a, f32 b) { return new F32Vector2D(a.RawX - b.Raw, a.RawY - b.Raw); }
        public static F32Vector2D operator *(f32 a, F32Vector2D b) { return new F32Vector2D(Fixed32.Mul(a.Raw, b.RawX), Fixed32.Mul(a.Raw, b.RawY)); }
        public static F32Vector2D operator *(F32Vector2D a, f32 b) { return new F32Vector2D(Fixed32.Mul(a.RawX, b.Raw), Fixed32.Mul(a.RawY, b.Raw)); }
        public static F32Vector2D operator /(f32 a, F32Vector2D b) { return new F32Vector2D(Fixed32.DivPrecise(a.Raw, b.RawX), Fixed32.DivPrecise(a.Raw, b.RawY)); }
        public static F32Vector2D operator /(F32Vector2D a, f32 b) { return new F32Vector2D(Fixed32.DivPrecise(a.RawX, b.Raw), Fixed32.DivPrecise(a.RawY, b.Raw)); }
        public static F32Vector2D operator %(f32 a, F32Vector2D b) { return new F32Vector2D(a.Raw % b.RawX, a.Raw % b.RawY); }
        public static F32Vector2D operator %(F32Vector2D a, f32 b) { return new F32Vector2D(a.RawX % b.Raw, a.RawY % b.Raw); }

        public static bool operator ==(F32Vector2D a, F32Vector2D b) { return a.RawX == b.RawX && a.RawY == b.RawY; }
        public static bool operator !=(F32Vector2D a, F32Vector2D b) { return a.RawX != b.RawX || a.RawY != b.RawY; }

        public static F32Vector2D Div(F32Vector2D a, f32 b) { int oob = Fixed32.Rcp(b.Raw); return new F32Vector2D(Fixed32.Mul(a.RawX, oob), Fixed32.Mul(a.RawY, oob)); }
        public static F32Vector2D DivFast(F32Vector2D a, f32 b) { int oob = Fixed32.RcpFast(b.Raw); return new F32Vector2D(Fixed32.Mul(a.RawX, oob), Fixed32.Mul(a.RawY, oob)); }
        public static F32Vector2D DivFastest(F32Vector2D a, f32 b) { int oob = Fixed32.RcpFastest(b.Raw); return new F32Vector2D(Fixed32.Mul(a.RawX, oob), Fixed32.Mul(a.RawY, oob)); }
        public static F32Vector2D Div(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(Fixed32.Div(a.RawX, b.RawX), Fixed32.Div(a.RawY, b.RawY)); }
        public static F32Vector2D DivFast(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(Fixed32.DivFast(a.RawX, b.RawX), Fixed32.DivFast(a.RawY, b.RawY)); }
        public static F32Vector2D DivFastest(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(Fixed32.DivFastest(a.RawX, b.RawX), Fixed32.DivFastest(a.RawY, b.RawY)); }
        public static F32Vector2D SqrtPrecise(F32Vector2D a) { return new F32Vector2D(Fixed32.SqrtPrecise(a.RawX), Fixed32.SqrtPrecise(a.RawY)); }
        public static F32Vector2D Sqrt(F32Vector2D a) { return new F32Vector2D(Fixed32.Sqrt(a.RawX), Fixed32.Sqrt(a.RawY)); }
        public static F32Vector2D SqrtFast(F32Vector2D a) { return new F32Vector2D(Fixed32.SqrtFast(a.RawX), Fixed32.SqrtFast(a.RawY)); }
        public static F32Vector2D SqrtFastest(F32Vector2D a) { return new F32Vector2D(Fixed32.SqrtFastest(a.RawX), Fixed32.SqrtFastest(a.RawY)); }
        public static F32Vector2D RSqrt(F32Vector2D a) { return new F32Vector2D(Fixed32.RSqrt(a.RawX), Fixed32.RSqrt(a.RawY)); }
        public static F32Vector2D RSqrtFast(F32Vector2D a) { return new F32Vector2D(Fixed32.RSqrtFast(a.RawX), Fixed32.RSqrtFast(a.RawY)); }
        public static F32Vector2D RSqrtFastest(F32Vector2D a) { return new F32Vector2D(Fixed32.RSqrtFastest(a.RawX), Fixed32.RSqrtFastest(a.RawY)); }
        public static F32Vector2D Rcp(F32Vector2D a) { return new F32Vector2D(Fixed32.Rcp(a.RawX), Fixed32.Rcp(a.RawY)); }
        public static F32Vector2D RcpFast(F32Vector2D a) { return new F32Vector2D(Fixed32.RcpFast(a.RawX), Fixed32.RcpFast(a.RawY)); }
        public static F32Vector2D RcpFastest(F32Vector2D a) { return new F32Vector2D(Fixed32.RcpFastest(a.RawX), Fixed32.RcpFastest(a.RawY)); }
        public static F32Vector2D Exp(F32Vector2D a) { return new F32Vector2D(Fixed32.Exp(a.RawX), Fixed32.Exp(a.RawY)); }
        public static F32Vector2D ExpFast(F32Vector2D a) { return new F32Vector2D(Fixed32.ExpFast(a.RawX), Fixed32.ExpFast(a.RawY)); }
        public static F32Vector2D ExpFastest(F32Vector2D a) { return new F32Vector2D(Fixed32.ExpFastest(a.RawX), Fixed32.ExpFastest(a.RawY)); }
        public static F32Vector2D Exp2(F32Vector2D a) { return new F32Vector2D(Fixed32.Exp2(a.RawX), Fixed32.Exp2(a.RawY)); }
        public static F32Vector2D Exp2Fast(F32Vector2D a) { return new F32Vector2D(Fixed32.Exp2Fast(a.RawX), Fixed32.Exp2Fast(a.RawY)); }
        public static F32Vector2D Exp2Fastest(F32Vector2D a) { return new F32Vector2D(Fixed32.Exp2Fastest(a.RawX), Fixed32.Exp2Fastest(a.RawY)); }
        public static F32Vector2D Log(F32Vector2D a) { return new F32Vector2D(Fixed32.Log(a.RawX), Fixed32.Log(a.RawY)); }
        public static F32Vector2D LogFast(F32Vector2D a) { return new F32Vector2D(Fixed32.LogFast(a.RawX), Fixed32.LogFast(a.RawY)); }
        public static F32Vector2D LogFastest(F32Vector2D a) { return new F32Vector2D(Fixed32.LogFastest(a.RawX), Fixed32.LogFastest(a.RawY)); }
        public static F32Vector2D Log2(F32Vector2D a) { return new F32Vector2D(Fixed32.Log2(a.RawX), Fixed32.Log2(a.RawY)); }
        public static F32Vector2D Log2Fast(F32Vector2D a) { return new F32Vector2D(Fixed32.Log2Fast(a.RawX), Fixed32.Log2Fast(a.RawY)); }
        public static F32Vector2D Log2Fastest(F32Vector2D a) { return new F32Vector2D(Fixed32.Log2Fastest(a.RawX), Fixed32.Log2Fastest(a.RawY)); }
        public static F32Vector2D Sin(F32Vector2D a) { return new F32Vector2D(Fixed32.Sin(a.RawX), Fixed32.Sin(a.RawY)); }
        public static F32Vector2D SinFast(F32Vector2D a) { return new F32Vector2D(Fixed32.SinFast(a.RawX), Fixed32.SinFast(a.RawY)); }
        public static F32Vector2D SinFastest(F32Vector2D a) { return new F32Vector2D(Fixed32.SinFastest(a.RawX), Fixed32.SinFastest(a.RawY)); }
        public static F32Vector2D Cos(F32Vector2D a) { return new F32Vector2D(Fixed32.Cos(a.RawX), Fixed32.Cos(a.RawY)); }
        public static F32Vector2D CosFast(F32Vector2D a) { return new F32Vector2D(Fixed32.CosFast(a.RawX), Fixed32.CosFast(a.RawY)); }
        public static F32Vector2D CosFastest(F32Vector2D a) { return new F32Vector2D(Fixed32.CosFastest(a.RawX), Fixed32.CosFastest(a.RawY)); }

        public static F32Vector2D Pow(F32Vector2D a, f32 b) { return new F32Vector2D(Fixed32.Pow(a.RawX, b.Raw), Fixed32.Pow(a.RawY, b.Raw)); }
        public static F32Vector2D PowFast(F32Vector2D a, f32 b) { return new F32Vector2D(Fixed32.PowFast(a.RawX, b.Raw), Fixed32.PowFast(a.RawY, b.Raw)); }
        public static F32Vector2D PowFastest(F32Vector2D a, f32 b) { return new F32Vector2D(Fixed32.PowFastest(a.RawX, b.Raw), Fixed32.PowFastest(a.RawY, b.Raw)); }
        public static F32Vector2D Pow(f32 a, F32Vector2D b) { return new F32Vector2D(Fixed32.Pow(a.Raw, b.RawX), Fixed32.Pow(a.Raw, b.RawY)); }
        public static F32Vector2D PowFast(f32 a, F32Vector2D b) { return new F32Vector2D(Fixed32.PowFast(a.Raw, b.RawX), Fixed32.PowFast(a.Raw, b.RawY)); }
        public static F32Vector2D PowFastest(f32 a, F32Vector2D b) { return new F32Vector2D(Fixed32.PowFastest(a.Raw, b.RawX), Fixed32.PowFastest(a.Raw, b.RawY)); }
        public static F32Vector2D Pow(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(Fixed32.Pow(a.RawX, b.RawX), Fixed32.Pow(a.RawY, b.RawY)); }
        public static F32Vector2D PowFast(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(Fixed32.PowFast(a.RawX, b.RawX), Fixed32.PowFast(a.RawY, b.RawY)); }
        public static F32Vector2D PowFastest(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(Fixed32.PowFastest(a.RawX, b.RawX), Fixed32.PowFastest(a.RawY, b.RawY)); }

        public static f32 Length(F32Vector2D a) { return f32.FromRaw((int)(Fixed64.Sqrt((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY) >> 16)); }
        public static f32 LengthFast(F32Vector2D a) { return f32.FromRaw((int)(Fixed64.SqrtFast((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY) >> 16)); }
        public static f32 LengthFastest(F32Vector2D a) { return f32.FromRaw((int)(Fixed64.SqrtFastest((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY) >> 16)); }
        public static f64 LengthSqr(F32Vector2D a) { return f64.FromRaw((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY); }
        public static F32Vector2D Normalize(F32Vector2D a) { f32 ooLen = f32.FromRaw((int)(Fixed64.RSqrt((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY) >> 16)); return ooLen * a; }
        public static F32Vector2D NormalizeFast(F32Vector2D a) { f32 ooLen = f32.FromRaw((int)(Fixed64.RSqrtFast((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY) >> 16)); return ooLen * a; }
        public static F32Vector2D NormalizeFastest(F32Vector2D a) { f32 ooLen = f32.FromRaw((int)(Fixed64.RSqrtFastest((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY) >> 16)); return ooLen * a; }

        public static f32 Dot(F32Vector2D a, F32Vector2D b) { return f32.FromRaw(Fixed32.Mul(a.RawX, b.RawX) + Fixed32.Mul(a.RawY, b.RawY)); }
        public static f32 Cross(F32Vector2D a, F32Vector2D b) { return f32.FromRaw(Fixed32.Mul(a.RawX, b.RawY) - Fixed32.Mul(a.RawY, b.RawX)); }
        public static f32 Distance(F32Vector2D a, F32Vector2D b) { return Length(a - b); }
        public static f32 DistanceFast(F32Vector2D a, F32Vector2D b) { return LengthFast(a - b); }
        public static f32 DistanceFastest(F32Vector2D a, F32Vector2D b) { return LengthFastest(a - b); }

        public static F32Vector2D Min(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(Fixed32.Min(a.RawX, b.RawX), Fixed32.Min(a.RawY, b.RawY)); }
        public static F32Vector2D Max(F32Vector2D a, F32Vector2D b) { return new F32Vector2D(Fixed32.Max(a.RawX, b.RawX), Fixed32.Max(a.RawY, b.RawY)); }

        public static F32Vector2D Clamp(F32Vector2D a, f32 min, f32 max)
        {
            return new F32Vector2D(
                Fixed32.Clamp(a.RawX, min.Raw, max.Raw),
                Fixed32.Clamp(a.RawY, min.Raw, max.Raw));
        }

        public static F32Vector2D Clamp(F32Vector2D a, F32Vector2D min, F32Vector2D max)
        {
            return new F32Vector2D(
                Fixed32.Clamp(a.RawX, min.RawX, max.RawX),
                Fixed32.Clamp(a.RawY, min.RawY, max.RawY));
        }

        public static F32Vector2D Lerp(F32Vector2D a, F32Vector2D b, f32 t)
        {
            int tb = t.Raw;
            int ta = Fixed32.One - tb;
            return new F32Vector2D(
                Fixed32.Mul(a.RawX, ta) + Fixed32.Mul(b.RawX, tb),
                Fixed32.Mul(a.RawY, ta) + Fixed32.Mul(b.RawY, tb));
        }

        public bool Equals(F32Vector2D other)
        {
            return (this == other);
        }

        public override bool Equals(object obj)
        {
            if (!(obj is F32Vector2D))
                return false;
            return ((F32Vector2D)obj) == this;
        }

        public override string ToString()
        {
            return "(" + Fixed32.ToString(RawX) + ", " + Fixed32.ToString(RawY) + ")";
        }

        public override int GetHashCode()
        {
            return RawX.GetHashCode() ^ RawY.GetHashCode() * 7919;
        }
    }
}
