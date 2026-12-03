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
    /// Vector3 struct with signed 32.32 fixed point components.
    /// </summary>
    [Serializable]
    public struct F64Vector3D : IEquatable<F64Vector3D>
    {
        public static F64Vector3D Zero      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector3D(Fixed64.Zero, Fixed64.Zero, Fixed64.Zero); } }
        public static F64Vector3D One       { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector3D(Fixed64.One, Fixed64.One, Fixed64.One); } }
        public static F64Vector3D Down      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector3D(Fixed64.Zero, Fixed64.Neg1, Fixed64.Zero); } }
        public static F64Vector3D Up        { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector3D(Fixed64.Zero, Fixed64.One, Fixed64.Zero); } }
        public static F64Vector3D Left      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector3D(Fixed64.Neg1, Fixed64.Zero, Fixed64.Zero); } }
        public static F64Vector3D Right     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector3D(Fixed64.One, Fixed64.Zero, Fixed64.Zero); } }
        public static F64Vector3D Forward   { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector3D(Fixed64.Zero, Fixed64.Zero, Fixed64.One); } }
        public static F64Vector3D Back      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector3D(Fixed64.Zero, Fixed64.Zero, Fixed64.Neg1); } }
        public static F64Vector3D AxisX     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector3D(Fixed64.One, Fixed64.Zero, Fixed64.Zero); } }
        public static F64Vector3D AxisY     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector3D(Fixed64.Zero, Fixed64.One, Fixed64.Zero); } }
        public static F64Vector3D AxisZ     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F64Vector3D(Fixed64.Zero, Fixed64.Zero, Fixed64.One); } }

        // Raw components
        public long RawX;
        public long RawY;
        public long RawZ;

        public f64 X { get { return f64.FromRaw(RawX); } set { RawX = value.Raw; } }
        public f64 Y { get { return f64.FromRaw(RawY); } set { RawY = value.Raw; } }
        public f64 Z { get { return f64.FromRaw(RawZ); } set { RawZ = value.Raw; } }

        public F64Vector3D(f64 x, f64 y, f64 z)
        {
            RawX = x.Raw;
            RawY = y.Raw;
            RawZ = z.Raw;
        }

        public F64Vector3D(F32Vector3D src)
        {
            RawX = src.RawX << 16;
            RawY = src.RawY << 16;
            RawZ = src.RawZ << 16;
        }

        // raw ctor for internal use only
        private F64Vector3D(long x, long y, long z)
        {
            RawX = x;
            RawY = y;
            RawZ = z;
        }

        public static F64Vector3D FromRaw(long rawX, long rawY, long rawZ) { return new F64Vector3D(rawX, rawY, rawZ); }
        public static F64Vector3D FromInt(int x, int y, int z) { return new F64Vector3D(Fixed64.FromInt(x), Fixed64.FromInt(y), Fixed64.FromInt(z)); }
        public static F64Vector3D FromFloat(float x, float y, float z) { return new F64Vector3D(Fixed64.FromFloat(x), Fixed64.FromFloat(y), Fixed64.FromFloat(z)); }
        public static F64Vector3D FromDouble(double x, double y, double z) { return new F64Vector3D(Fixed64.FromDouble(x), Fixed64.FromDouble(y), Fixed64.FromDouble(z)); }

        public static F64Vector3D operator -(F64Vector3D a) { return new F64Vector3D(-a.RawX, -a.RawY, -a.RawZ); }
        public static F64Vector3D operator +(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(a.RawX + b.RawX, a.RawY + b.RawY, a.RawZ + b.RawZ); }
        public static F64Vector3D operator -(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(a.RawX - b.RawX, a.RawY - b.RawY, a.RawZ - b.RawZ); }
        public static F64Vector3D operator *(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(Fixed64.Mul(a.RawX, b.RawX), Fixed64.Mul(a.RawY, b.RawY), Fixed64.Mul(a.RawZ, b.RawZ)); }
        public static F64Vector3D operator /(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(Fixed64.DivPrecise(a.RawX, b.RawX), Fixed64.DivPrecise(a.RawY, b.RawY), Fixed64.DivPrecise(a.RawZ, b.RawZ)); }
        public static F64Vector3D operator %(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(a.RawX % b.RawX, a.RawY % b.RawY, a.RawZ % b.RawZ); }

        public static F64Vector3D operator +(f64 a, F64Vector3D b) { return new F64Vector3D(a.Raw + b.RawX, a.Raw + b.RawY, a.Raw + b.RawZ); }
        public static F64Vector3D operator +(F64Vector3D a, f64 b) { return new F64Vector3D(a.RawX + b.Raw, a.RawY + b.Raw, a.RawZ + b.Raw); }
        public static F64Vector3D operator -(f64 a, F64Vector3D b) { return new F64Vector3D(a.Raw - b.RawX, a.Raw - b.RawY, a.Raw - b.RawZ); }
        public static F64Vector3D operator -(F64Vector3D a, f64 b) { return new F64Vector3D(a.RawX - b.Raw, a.RawY - b.Raw, a.RawZ - b.Raw); }
        public static F64Vector3D operator *(f64 a, F64Vector3D b) { return new F64Vector3D(Fixed64.Mul(a.Raw, b.RawX), Fixed64.Mul(a.Raw, b.RawY), Fixed64.Mul(a.Raw, b.RawZ)); }
        public static F64Vector3D operator *(F64Vector3D a, f64 b) { return new F64Vector3D(Fixed64.Mul(a.RawX, b.Raw), Fixed64.Mul(a.RawY, b.Raw), Fixed64.Mul(a.RawZ, b.Raw)); }
        public static F64Vector3D operator /(f64 a, F64Vector3D b) { return new F64Vector3D(Fixed64.DivPrecise(a.Raw, b.RawX), Fixed64.DivPrecise(a.Raw, b.RawY), Fixed64.DivPrecise(a.Raw, b.RawZ)); }
        public static F64Vector3D operator /(F64Vector3D a, f64 b) { return new F64Vector3D(Fixed64.DivPrecise(a.RawX, b.Raw), Fixed64.DivPrecise(a.RawY, b.Raw), Fixed64.DivPrecise(a.RawZ, b.Raw)); }
        public static F64Vector3D operator %(f64 a, F64Vector3D b) { return new F64Vector3D(a.Raw % b.RawX, a.Raw % b.RawY, a.Raw % b.RawZ); }
        public static F64Vector3D operator %(F64Vector3D a, f64 b) { return new F64Vector3D(a.RawX % b.Raw, a.RawY % b.Raw, a.RawZ % b.Raw); }

        public static bool operator ==(F64Vector3D a, F64Vector3D b) { return a.RawX == b.RawX && a.RawY == b.RawY && a.RawZ == b.RawZ; }
        public static bool operator !=(F64Vector3D a, F64Vector3D b) { return a.RawX != b.RawX || a.RawY != b.RawY || a.RawZ != b.RawZ; }

        public static F64Vector3D Div(F64Vector3D a, f64 b) { long oob = Fixed64.Rcp(b.Raw); return new F64Vector3D(Fixed64.Mul(a.RawX, oob), Fixed64.Mul(a.RawY, oob), Fixed64.Mul(a.RawZ, oob)); }
        public static F64Vector3D DivFast(F64Vector3D a, f64 b) { long oob = Fixed64.RcpFast(b.Raw); return new F64Vector3D(Fixed64.Mul(a.RawX, oob), Fixed64.Mul(a.RawY, oob), Fixed64.Mul(a.RawZ, oob)); }
        public static F64Vector3D DivFastest(F64Vector3D a, f64 b) { long oob = Fixed64.RcpFastest(b.Raw); return new F64Vector3D(Fixed64.Mul(a.RawX, oob), Fixed64.Mul(a.RawY, oob), Fixed64.Mul(a.RawZ, oob)); }
        public static F64Vector3D Div(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(Fixed64.Div(a.RawX, b.RawX), Fixed64.Div(a.RawY, b.RawY), Fixed64.Div(a.RawZ, b.RawZ)); }
        public static F64Vector3D DivFast(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(Fixed64.DivFast(a.RawX, b.RawX), Fixed64.DivFast(a.RawY, b.RawY), Fixed64.DivFast(a.RawZ, b.RawZ)); }
        public static F64Vector3D DivFastest(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(Fixed64.DivFastest(a.RawX, b.RawX), Fixed64.DivFastest(a.RawY, b.RawY), Fixed64.DivFastest(a.RawZ, b.RawZ)); }
        public static F64Vector3D SqrtPrecise(F64Vector3D a) { return new F64Vector3D(Fixed64.SqrtPrecise(a.RawX), Fixed64.SqrtPrecise(a.RawY), Fixed64.SqrtPrecise(a.RawZ)); }
        public static F64Vector3D Sqrt(F64Vector3D a) { return new F64Vector3D(Fixed64.Sqrt(a.RawX), Fixed64.Sqrt(a.RawY), Fixed64.Sqrt(a.RawZ)); }
        public static F64Vector3D SqrtFast(F64Vector3D a) { return new F64Vector3D(Fixed64.SqrtFast(a.RawX), Fixed64.SqrtFast(a.RawY), Fixed64.SqrtFast(a.RawZ)); }
        public static F64Vector3D SqrtFastest(F64Vector3D a) { return new F64Vector3D(Fixed64.SqrtFastest(a.RawX), Fixed64.SqrtFastest(a.RawY), Fixed64.SqrtFastest(a.RawZ)); }
        public static F64Vector3D RSqrt(F64Vector3D a) { return new F64Vector3D(Fixed64.RSqrt(a.RawX), Fixed64.RSqrt(a.RawY), Fixed64.RSqrt(a.RawZ)); }
        public static F64Vector3D RSqrtFast(F64Vector3D a) { return new F64Vector3D(Fixed64.RSqrtFast(a.RawX), Fixed64.RSqrtFast(a.RawY), Fixed64.RSqrtFast(a.RawZ)); }
        public static F64Vector3D RSqrtFastest(F64Vector3D a) { return new F64Vector3D(Fixed64.RSqrtFastest(a.RawX), Fixed64.RSqrtFastest(a.RawY), Fixed64.RSqrtFastest(a.RawZ)); }
        public static F64Vector3D Rcp(F64Vector3D a) { return new F64Vector3D(Fixed64.Rcp(a.RawX), Fixed64.Rcp(a.RawY), Fixed64.Rcp(a.RawZ)); }
        public static F64Vector3D RcpFast(F64Vector3D a) { return new F64Vector3D(Fixed64.RcpFast(a.RawX), Fixed64.RcpFast(a.RawY), Fixed64.RcpFast(a.RawZ)); }
        public static F64Vector3D RcpFastest(F64Vector3D a) { return new F64Vector3D(Fixed64.RcpFastest(a.RawX), Fixed64.RcpFastest(a.RawY), Fixed64.RcpFastest(a.RawZ)); }
        public static F64Vector3D Exp(F64Vector3D a) { return new F64Vector3D(Fixed64.Exp(a.RawX), Fixed64.Exp(a.RawY), Fixed64.Exp(a.RawZ)); }
        public static F64Vector3D ExpFast(F64Vector3D a) { return new F64Vector3D(Fixed64.ExpFast(a.RawX), Fixed64.ExpFast(a.RawY), Fixed64.ExpFast(a.RawZ)); }
        public static F64Vector3D ExpFastest(F64Vector3D a) { return new F64Vector3D(Fixed64.ExpFastest(a.RawX), Fixed64.ExpFastest(a.RawY), Fixed64.ExpFastest(a.RawZ)); }
        public static F64Vector3D Exp2(F64Vector3D a) { return new F64Vector3D(Fixed64.Exp2(a.RawX), Fixed64.Exp2(a.RawY), Fixed64.Exp2(a.RawZ)); }
        public static F64Vector3D Exp2Fast(F64Vector3D a) { return new F64Vector3D(Fixed64.Exp2Fast(a.RawX), Fixed64.Exp2Fast(a.RawY), Fixed64.Exp2Fast(a.RawZ)); }
        public static F64Vector3D Exp2Fastest(F64Vector3D a) { return new F64Vector3D(Fixed64.Exp2Fastest(a.RawX), Fixed64.Exp2Fastest(a.RawY), Fixed64.Exp2Fastest(a.RawZ)); }
        public static F64Vector3D Log(F64Vector3D a) { return new F64Vector3D(Fixed64.Log(a.RawX), Fixed64.Log(a.RawY), Fixed64.Log(a.RawZ)); }
        public static F64Vector3D LogFast(F64Vector3D a) { return new F64Vector3D(Fixed64.LogFast(a.RawX), Fixed64.LogFast(a.RawY), Fixed64.LogFast(a.RawZ)); }
        public static F64Vector3D LogFastest(F64Vector3D a) { return new F64Vector3D(Fixed64.LogFastest(a.RawX), Fixed64.LogFastest(a.RawY), Fixed64.LogFastest(a.RawZ)); }
        public static F64Vector3D Log2(F64Vector3D a) { return new F64Vector3D(Fixed64.Log2(a.RawX), Fixed64.Log2(a.RawY), Fixed64.Log2(a.RawZ)); }
        public static F64Vector3D Log2Fast(F64Vector3D a) { return new F64Vector3D(Fixed64.Log2Fast(a.RawX), Fixed64.Log2Fast(a.RawY), Fixed64.Log2Fast(a.RawZ)); }
        public static F64Vector3D Log2Fastest(F64Vector3D a) { return new F64Vector3D(Fixed64.Log2Fastest(a.RawX), Fixed64.Log2Fastest(a.RawY), Fixed64.Log2Fastest(a.RawZ)); }
        public static F64Vector3D Sin(F64Vector3D a) { return new F64Vector3D(Fixed64.Sin(a.RawX), Fixed64.Sin(a.RawY), Fixed64.Sin(a.RawZ)); }
        public static F64Vector3D SinFast(F64Vector3D a) { return new F64Vector3D(Fixed64.SinFast(a.RawX), Fixed64.SinFast(a.RawY), Fixed64.SinFast(a.RawZ)); }
        public static F64Vector3D SinFastest(F64Vector3D a) { return new F64Vector3D(Fixed64.SinFastest(a.RawX), Fixed64.SinFastest(a.RawY), Fixed64.SinFastest(a.RawZ)); }
        public static F64Vector3D Cos(F64Vector3D a) { return new F64Vector3D(Fixed64.Cos(a.RawX), Fixed64.Cos(a.RawY), Fixed64.Cos(a.RawZ)); }
        public static F64Vector3D CosFast(F64Vector3D a) { return new F64Vector3D(Fixed64.CosFast(a.RawX), Fixed64.CosFast(a.RawY), Fixed64.CosFast(a.RawZ)); }
        public static F64Vector3D CosFastest(F64Vector3D a) { return new F64Vector3D(Fixed64.CosFastest(a.RawX), Fixed64.CosFastest(a.RawY), Fixed64.CosFastest(a.RawZ)); }

        public static F64Vector3D Pow(F64Vector3D a, f64 b) { return new F64Vector3D(Fixed64.Pow(a.RawX, b.Raw), Fixed64.Pow(a.RawY, b.Raw), Fixed64.Pow(a.RawZ, b.Raw)); }
        public static F64Vector3D PowFast(F64Vector3D a, f64 b) { return new F64Vector3D(Fixed64.PowFast(a.RawX, b.Raw), Fixed64.PowFast(a.RawY, b.Raw), Fixed64.PowFast(a.RawZ, b.Raw)); }
        public static F64Vector3D PowFastest(F64Vector3D a, f64 b) { return new F64Vector3D(Fixed64.PowFastest(a.RawX, b.Raw), Fixed64.PowFastest(a.RawY, b.Raw), Fixed64.PowFastest(a.RawZ, b.Raw)); }
        public static F64Vector3D Pow(f64 a, F64Vector3D b) { return new F64Vector3D(Fixed64.Pow(a.Raw, b.RawX), Fixed64.Pow(a.Raw, b.RawY), Fixed64.Pow(a.Raw, b.RawZ)); }
        public static F64Vector3D PowFast(f64 a, F64Vector3D b) { return new F64Vector3D(Fixed64.PowFast(a.Raw, b.RawX), Fixed64.PowFast(a.Raw, b.RawY), Fixed64.PowFast(a.Raw, b.RawZ)); }
        public static F64Vector3D PowFastest(f64 a, F64Vector3D b) { return new F64Vector3D(Fixed64.PowFastest(a.Raw, b.RawX), Fixed64.PowFastest(a.Raw, b.RawY), Fixed64.PowFastest(a.Raw, b.RawZ)); }
        public static F64Vector3D Pow(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(Fixed64.Pow(a.RawX, b.RawX), Fixed64.Pow(a.RawY, b.RawY), Fixed64.Pow(a.RawZ, b.RawZ)); }
        public static F64Vector3D PowFast(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(Fixed64.PowFast(a.RawX, b.RawX), Fixed64.PowFast(a.RawY, b.RawY), Fixed64.PowFast(a.RawZ, b.RawZ)); }
        public static F64Vector3D PowFastest(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(Fixed64.PowFastest(a.RawX, b.RawX), Fixed64.PowFastest(a.RawY, b.RawY), Fixed64.PowFastest(a.RawZ, b.RawZ)); }

        public static f64 Length(F64Vector3D a) { return f64.FromRaw(Fixed64.Sqrt(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY) + Fixed64.Mul(a.RawZ, a.RawZ))); }
        public static f64 LengthFast(F64Vector3D a) { return f64.FromRaw(Fixed64.SqrtFast(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY) + Fixed64.Mul(a.RawZ, a.RawZ))); }
        public static f64 LengthFastest(F64Vector3D a) { return f64.FromRaw(Fixed64.SqrtFastest(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY) + Fixed64.Mul(a.RawZ, a.RawZ))); }
        public static f64 LengthSqr(F64Vector3D a) { return f64.FromRaw(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY) + Fixed64.Mul(a.RawZ, a.RawZ)); }
        public static F64Vector3D Normalize(F64Vector3D a) { f64 ooLen = f64.FromRaw(Fixed64.RSqrt(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY) + Fixed64.Mul(a.RawZ, a.RawZ))); return ooLen * a; }
        public static F64Vector3D NormalizeFast(F64Vector3D a) { f64 ooLen = f64.FromRaw(Fixed64.RSqrtFast(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY) + Fixed64.Mul(a.RawZ, a.RawZ))); return ooLen * a; }
        public static F64Vector3D NormalizeFastest(F64Vector3D a) { f64 ooLen = f64.FromRaw(Fixed64.RSqrtFastest(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY) + Fixed64.Mul(a.RawZ, a.RawZ))); return ooLen * a; }

        public static f64 Dot(F64Vector3D a, F64Vector3D b) { return f64.FromRaw(Fixed64.Mul(a.RawX, b.RawX) + Fixed64.Mul(a.RawY, b.RawY) + Fixed64.Mul(a.RawZ, b.RawZ)); }
        public static f64 Distance(F64Vector3D a, F64Vector3D b) { return Length(a - b); }
        public static f64 DistanceFast(F64Vector3D a, F64Vector3D b) { return LengthFast(a - b); }
        public static f64 DistanceFastest(F64Vector3D a, F64Vector3D b) { return LengthFastest(a - b); }

        public static F64Vector3D Min(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(Fixed64.Min(a.RawX, b.RawX), Fixed64.Min(a.RawY, b.RawY), Fixed64.Min(a.RawZ, b.RawZ)); }
        public static F64Vector3D Max(F64Vector3D a, F64Vector3D b) { return new F64Vector3D(Fixed64.Max(a.RawX, b.RawX), Fixed64.Max(a.RawY, b.RawY), Fixed64.Max(a.RawZ, b.RawZ)); }

        public static F64Vector3D Clamp(F64Vector3D a, f64 min, f64 max)
        {
            return new F64Vector3D(
                Fixed64.Clamp(a.RawX, min.Raw, max.Raw),
                Fixed64.Clamp(a.RawY, min.Raw, max.Raw),
                Fixed64.Clamp(a.RawZ, min.Raw, max.Raw));
        }

        public static F64Vector3D Clamp(F64Vector3D a, F64Vector3D min, F64Vector3D max)
        {
            return new F64Vector3D(
                Fixed64.Clamp(a.RawX, min.RawX, max.RawX),
                Fixed64.Clamp(a.RawY, min.RawY, max.RawY),
                Fixed64.Clamp(a.RawZ, min.RawZ, max.RawZ));
        }

        public static F64Vector3D Lerp(F64Vector3D a, F64Vector3D b, f64 t)
        {
            long tb = t.Raw;
            long ta = Fixed64.One - tb;
            return new F64Vector3D(
                Fixed64.Mul(a.RawX, ta) + Fixed64.Mul(b.RawX, tb),
                Fixed64.Mul(a.RawY, ta) + Fixed64.Mul(b.RawY, tb),
                Fixed64.Mul(a.RawZ, ta) + Fixed64.Mul(b.RawZ, tb));
        }

        public static F64Vector3D Cross(F64Vector3D a, F64Vector3D b)
        {
            return new F64Vector3D(
                Fixed64.Mul(a.RawY, b.RawZ) - Fixed64.Mul(a.RawZ, b.RawY),
                Fixed64.Mul(a.RawZ, b.RawX) - Fixed64.Mul(a.RawX, b.RawZ),
                Fixed64.Mul(a.RawX, b.RawY) - Fixed64.Mul(a.RawY, b.RawX));
        }

        public bool Equals(F64Vector3D other)
        {
            return (this == other);
        }

        public override bool Equals(object obj)
        {
            if (!(obj is F64Vector3D))
                return false;
            return ((F64Vector3D)obj) == this;
        }

        public override string ToString()
        {
            return "(" + Fixed64.ToString(RawX) + ", " + Fixed64.ToString(RawY) + ", " + Fixed64.ToString(RawZ) + ")";
        }

        public override int GetHashCode()
        {
            return RawX.GetHashCode() ^ RawY.GetHashCode() * 7919 ^ RawZ.GetHashCode() * 4513;
        }
    }
}
