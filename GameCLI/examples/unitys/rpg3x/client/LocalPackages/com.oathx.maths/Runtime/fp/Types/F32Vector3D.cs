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
    /// Vector3 struct with signed 16.16 fixed point components.
    /// </summary>
    [Serializable]
    public struct F32Vector3D : IEquatable<F32Vector3D>
    {
        // Constants
        public static F32Vector3D Zero      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector3D(Fixed32.Zero, Fixed32.Zero, Fixed32.Zero); } }
        public static F32Vector3D One       { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector3D(Fixed32.One, Fixed32.One, Fixed32.One); } }
        public static F32Vector3D Down      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector3D(Fixed32.Zero, Fixed32.Neg1, Fixed32.Zero); } }
        public static F32Vector3D Up        { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector3D(Fixed32.Zero, Fixed32.One, Fixed32.Zero); } }
        public static F32Vector3D Left      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector3D(Fixed32.Neg1, Fixed32.Zero, Fixed32.Zero); } }
        public static F32Vector3D Right     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector3D(Fixed32.One, Fixed32.Zero, Fixed32.Zero); } }
        public static F32Vector3D Forward   { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector3D(Fixed32.Zero, Fixed32.Zero, Fixed32.One); } }
        public static F32Vector3D Back      { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector3D(Fixed32.Zero, Fixed32.Zero, Fixed32.Neg1); } }
        public static F32Vector3D AxisX     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector3D(Fixed32.One, Fixed32.Zero, Fixed32.Zero); } }
        public static F32Vector3D AxisY     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector3D(Fixed32.Zero, Fixed32.One, Fixed32.Zero); } }
        public static F32Vector3D AxisZ     { [MethodImpl(FixedUtil.AggressiveInlining)] get { return new F32Vector3D(Fixed32.Zero, Fixed32.Zero, Fixed32.One); } }

        // Raw components
        public int RawX;
        public int RawY;
        public int RawZ;

        // f32 accessors
        public f32 X { get { return f32.FromRaw(RawX); } set { RawX = value.Raw; } }
        public f32 Y { get { return f32.FromRaw(RawY); } set { RawY = value.Raw; } }
        public f32 Z { get { return f32.FromRaw(RawZ); } set { RawZ = value.Raw; } }

        public F32Vector3D(f32 x, f32 y, f32 z)
        {
            RawX = x.Raw;
            RawY = y.Raw;
            RawZ = z.Raw;
        }

        // raw ctor only for internal usage
        private F32Vector3D(int x, int y, int z)
        {
            RawX = x;
            RawY = y;
            RawZ = z;
        }

        public static F32Vector3D FromRaw(int rawX, int rawY, int rawZ) { return new F32Vector3D(rawX, rawY, rawZ); }
        public static F32Vector3D FromInt(int x, int y, int z) { return new F32Vector3D(f32.FromInt(x), f32.FromInt(y), f32.FromInt(z)); }
        public static F32Vector3D FromFloat(float x, float y, float z) { return new F32Vector3D(f32.FromFloat(x), f32.FromFloat(y), f32.FromFloat(z)); }
        public static F32Vector3D FromDouble(double x, double y, double z) { return new F32Vector3D(f32.FromDouble(x), f32.FromDouble(y), f32.FromDouble(z)); }

        public static F32Vector3D operator -(F32Vector3D a) { return new F32Vector3D(-a.RawX, -a.RawY, -a.RawZ); }
        public static F32Vector3D operator +(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(a.RawX + b.RawX, a.RawY + b.RawY, a.RawZ + b.RawZ); }
        public static F32Vector3D operator -(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(a.RawX - b.RawX, a.RawY - b.RawY, a.RawZ - b.RawZ); }
        public static F32Vector3D operator *(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(Fixed32.Mul(a.RawX, b.RawX), Fixed32.Mul(a.RawY, b.RawY), Fixed32.Mul(a.RawZ, b.RawZ)); }
        public static F32Vector3D operator /(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(Fixed32.DivPrecise(a.RawX, b.RawX), Fixed32.DivPrecise(a.RawY, b.RawY), Fixed32.DivPrecise(a.RawZ, b.RawZ)); }
        public static F32Vector3D operator %(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(a.RawX % b.RawX, a.RawY % b.RawY, a.RawZ % b.RawZ); }

        public static F32Vector3D operator +(f32 a, F32Vector3D b) { return new F32Vector3D(a.Raw + b.RawX, a.Raw + b.RawY, a.Raw + b.RawZ); }
        public static F32Vector3D operator +(F32Vector3D a, f32 b) { return new F32Vector3D(a.RawX + b.Raw, a.RawY + b.Raw, a.RawZ + b.Raw); }
        public static F32Vector3D operator -(f32 a, F32Vector3D b) { return new F32Vector3D(a.Raw - b.RawX, a.Raw - b.RawY, a.Raw - b.RawZ); }
        public static F32Vector3D operator -(F32Vector3D a, f32 b) { return new F32Vector3D(a.RawX - b.Raw, a.RawY - b.Raw, a.RawZ - b.Raw); }
        public static F32Vector3D operator *(f32 a, F32Vector3D b) { return new F32Vector3D(Fixed32.Mul(a.Raw, b.RawX), Fixed32.Mul(a.Raw, b.RawY), Fixed32.Mul(a.Raw, b.RawZ)); }
        public static F32Vector3D operator *(F32Vector3D a, f32 b) { return new F32Vector3D(Fixed32.Mul(a.RawX, b.Raw), Fixed32.Mul(a.RawY, b.Raw), Fixed32.Mul(a.RawZ, b.Raw)); }
        public static F32Vector3D operator /(f32 a, F32Vector3D b) { return new F32Vector3D(Fixed32.DivPrecise(a.Raw, b.RawX), Fixed32.DivPrecise(a.Raw, b.RawY), Fixed32.DivPrecise(a.Raw, b.RawZ)); }
        public static F32Vector3D operator /(F32Vector3D a, f32 b) { return new F32Vector3D(Fixed32.DivPrecise(a.RawX, b.Raw), Fixed32.DivPrecise(a.RawY, b.Raw), Fixed32.DivPrecise(a.RawZ, b.Raw)); }
        public static F32Vector3D operator %(f32 a, F32Vector3D b) { return new F32Vector3D(a.Raw % b.RawX, a.Raw % b.RawY, a.Raw % b.RawZ); }
        public static F32Vector3D operator %(F32Vector3D a, f32 b) { return new F32Vector3D(a.RawX % b.Raw, a.RawY % b.Raw, a.RawZ % b.Raw); }

        public static bool operator ==(F32Vector3D a, F32Vector3D b) { return a.RawX == b.RawX && a.RawY == b.RawY && a.RawZ == b.RawZ; }
        public static bool operator !=(F32Vector3D a, F32Vector3D b) { return a.RawX != b.RawX || a.RawY != b.RawY || a.RawZ != b.RawZ; }

        public static F32Vector3D Div(F32Vector3D a, f32 b) { int oob = Fixed32.Rcp(b.Raw); return new F32Vector3D(Fixed32.Mul(a.RawX, oob), Fixed32.Mul(a.RawY, oob), Fixed32.Mul(a.RawZ, oob)); }
        public static F32Vector3D DivFast(F32Vector3D a, f32 b) { int oob = Fixed32.RcpFast(b.Raw); return new F32Vector3D(Fixed32.Mul(a.RawX, oob), Fixed32.Mul(a.RawY, oob), Fixed32.Mul(a.RawZ, oob)); }
        public static F32Vector3D DivFastest(F32Vector3D a, f32 b) { int oob = Fixed32.RcpFastest(b.Raw); return new F32Vector3D(Fixed32.Mul(a.RawX, oob), Fixed32.Mul(a.RawY, oob), Fixed32.Mul(a.RawZ, oob)); }
        public static F32Vector3D Div(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(Fixed32.Div(a.RawX, b.RawX), Fixed32.Div(a.RawY, b.RawY), Fixed32.Div(a.RawZ, b.RawZ)); }
        public static F32Vector3D DivFast(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(Fixed32.DivFast(a.RawX, b.RawX), Fixed32.DivFast(a.RawY, b.RawY), Fixed32.DivFast(a.RawZ, b.RawZ)); }
        public static F32Vector3D DivFastest(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(Fixed32.DivFastest(a.RawX, b.RawX), Fixed32.DivFastest(a.RawY, b.RawY), Fixed32.DivFastest(a.RawZ, b.RawZ)); }
        public static F32Vector3D SqrtPrecise(F32Vector3D a) { return new F32Vector3D(Fixed32.SqrtPrecise(a.RawX), Fixed32.SqrtPrecise(a.RawY), Fixed32.SqrtPrecise(a.RawZ)); }
        public static F32Vector3D Sqrt(F32Vector3D a) { return new F32Vector3D(Fixed32.Sqrt(a.RawX), Fixed32.Sqrt(a.RawY), Fixed32.Sqrt(a.RawZ)); }
        public static F32Vector3D SqrtFast(F32Vector3D a) { return new F32Vector3D(Fixed32.SqrtFast(a.RawX), Fixed32.SqrtFast(a.RawY), Fixed32.SqrtFast(a.RawZ)); }
        public static F32Vector3D SqrtFastest(F32Vector3D a) { return new F32Vector3D(Fixed32.SqrtFastest(a.RawX), Fixed32.SqrtFastest(a.RawY), Fixed32.SqrtFastest(a.RawZ)); }
        public static F32Vector3D RSqrt(F32Vector3D a) { return new F32Vector3D(Fixed32.RSqrt(a.RawX), Fixed32.RSqrt(a.RawY), Fixed32.RSqrt(a.RawZ)); }
        public static F32Vector3D RSqrtFast(F32Vector3D a) { return new F32Vector3D(Fixed32.RSqrtFast(a.RawX), Fixed32.RSqrtFast(a.RawY), Fixed32.RSqrtFast(a.RawZ)); }
        public static F32Vector3D RSqrtFastest(F32Vector3D a) { return new F32Vector3D(Fixed32.RSqrtFastest(a.RawX), Fixed32.RSqrtFastest(a.RawY), Fixed32.RSqrtFastest(a.RawZ)); }
        public static F32Vector3D Rcp(F32Vector3D a) { return new F32Vector3D(Fixed32.Rcp(a.RawX), Fixed32.Rcp(a.RawY), Fixed32.Rcp(a.RawZ)); }
        public static F32Vector3D RcpFast(F32Vector3D a) { return new F32Vector3D(Fixed32.RcpFast(a.RawX), Fixed32.RcpFast(a.RawY), Fixed32.RcpFast(a.RawZ)); }
        public static F32Vector3D RcpFastest(F32Vector3D a) { return new F32Vector3D(Fixed32.RcpFastest(a.RawX), Fixed32.RcpFastest(a.RawY), Fixed32.RcpFastest(a.RawZ)); }
        public static F32Vector3D Exp(F32Vector3D a) { return new F32Vector3D(Fixed32.Exp(a.RawX), Fixed32.Exp(a.RawY), Fixed32.Exp(a.RawZ)); }
        public static F32Vector3D ExpFast(F32Vector3D a) { return new F32Vector3D(Fixed32.ExpFast(a.RawX), Fixed32.ExpFast(a.RawY), Fixed32.ExpFast(a.RawZ)); }
        public static F32Vector3D ExpFastest(F32Vector3D a) { return new F32Vector3D(Fixed32.ExpFastest(a.RawX), Fixed32.ExpFastest(a.RawY), Fixed32.ExpFastest(a.RawZ)); }
        public static F32Vector3D Exp2(F32Vector3D a) { return new F32Vector3D(Fixed32.Exp2(a.RawX), Fixed32.Exp2(a.RawY), Fixed32.Exp2(a.RawZ)); }
        public static F32Vector3D Exp2Fast(F32Vector3D a) { return new F32Vector3D(Fixed32.Exp2Fast(a.RawX), Fixed32.Exp2Fast(a.RawY), Fixed32.Exp2Fast(a.RawZ)); }
        public static F32Vector3D Exp2Fastest(F32Vector3D a) { return new F32Vector3D(Fixed32.Exp2Fastest(a.RawX), Fixed32.Exp2Fastest(a.RawY), Fixed32.Exp2Fastest(a.RawZ)); }
        public static F32Vector3D Log(F32Vector3D a) { return new F32Vector3D(Fixed32.Log(a.RawX), Fixed32.Log(a.RawY), Fixed32.Log(a.RawZ)); }
        public static F32Vector3D LogFast(F32Vector3D a) { return new F32Vector3D(Fixed32.LogFast(a.RawX), Fixed32.LogFast(a.RawY), Fixed32.LogFast(a.RawZ)); }
        public static F32Vector3D LogFastest(F32Vector3D a) { return new F32Vector3D(Fixed32.LogFastest(a.RawX), Fixed32.LogFastest(a.RawY), Fixed32.LogFastest(a.RawZ)); }
        public static F32Vector3D Log2(F32Vector3D a) { return new F32Vector3D(Fixed32.Log2(a.RawX), Fixed32.Log2(a.RawY), Fixed32.Log2(a.RawZ)); }
        public static F32Vector3D Log2Fast(F32Vector3D a) { return new F32Vector3D(Fixed32.Log2Fast(a.RawX), Fixed32.Log2Fast(a.RawY), Fixed32.Log2Fast(a.RawZ)); }
        public static F32Vector3D Log2Fastest(F32Vector3D a) { return new F32Vector3D(Fixed32.Log2Fastest(a.RawX), Fixed32.Log2Fastest(a.RawY), Fixed32.Log2Fastest(a.RawZ)); }
        public static F32Vector3D Sin(F32Vector3D a) { return new F32Vector3D(Fixed32.Sin(a.RawX), Fixed32.Sin(a.RawY), Fixed32.Sin(a.RawZ)); }
        public static F32Vector3D SinFast(F32Vector3D a) { return new F32Vector3D(Fixed32.SinFast(a.RawX), Fixed32.SinFast(a.RawY), Fixed32.SinFast(a.RawZ)); }
        public static F32Vector3D SinFastest(F32Vector3D a) { return new F32Vector3D(Fixed32.SinFastest(a.RawX), Fixed32.SinFastest(a.RawY), Fixed32.SinFastest(a.RawZ)); }
        public static F32Vector3D Cos(F32Vector3D a) { return new F32Vector3D(Fixed32.Cos(a.RawX), Fixed32.Cos(a.RawY), Fixed32.Cos(a.RawZ)); }
        public static F32Vector3D CosFast(F32Vector3D a) { return new F32Vector3D(Fixed32.CosFast(a.RawX), Fixed32.CosFast(a.RawY), Fixed32.CosFast(a.RawZ)); }
        public static F32Vector3D CosFastest(F32Vector3D a) { return new F32Vector3D(Fixed32.CosFastest(a.RawX), Fixed32.CosFastest(a.RawY), Fixed32.CosFastest(a.RawZ)); }

        public static F32Vector3D Pow(F32Vector3D a, f32 b) { return new F32Vector3D(Fixed32.Pow(a.RawX, b.Raw), Fixed32.Pow(a.RawY, b.Raw), Fixed32.Pow(a.RawZ, b.Raw)); }
        public static F32Vector3D PowFast(F32Vector3D a, f32 b) { return new F32Vector3D(Fixed32.PowFast(a.RawX, b.Raw), Fixed32.PowFast(a.RawY, b.Raw), Fixed32.PowFast(a.RawZ, b.Raw)); }
        public static F32Vector3D PowFastest(F32Vector3D a, f32 b) { return new F32Vector3D(Fixed32.PowFastest(a.RawX, b.Raw), Fixed32.PowFastest(a.RawY, b.Raw), Fixed32.PowFastest(a.RawZ, b.Raw)); }
        public static F32Vector3D Pow(f32 a, F32Vector3D b) { return new F32Vector3D(Fixed32.Pow(a.Raw, b.RawX), Fixed32.Pow(a.Raw, b.RawY), Fixed32.Pow(a.Raw, b.RawZ)); }
        public static F32Vector3D PowFast(f32 a, F32Vector3D b) { return new F32Vector3D(Fixed32.PowFast(a.Raw, b.RawX), Fixed32.PowFast(a.Raw, b.RawY), Fixed32.PowFast(a.Raw, b.RawZ)); }
        public static F32Vector3D PowFastest(f32 a, F32Vector3D b) { return new F32Vector3D(Fixed32.PowFastest(a.Raw, b.RawX), Fixed32.PowFastest(a.Raw, b.RawY), Fixed32.PowFastest(a.Raw, b.RawZ)); }
        public static F32Vector3D Pow(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(Fixed32.Pow(a.RawX, b.RawX), Fixed32.Pow(a.RawY, b.RawY), Fixed32.Pow(a.RawZ, b.RawZ)); }
        public static F32Vector3D PowFast(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(Fixed32.PowFast(a.RawX, b.RawX), Fixed32.PowFast(a.RawY, b.RawY), Fixed32.PowFast(a.RawZ, b.RawZ)); }
        public static F32Vector3D PowFastest(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(Fixed32.PowFastest(a.RawX, b.RawX), Fixed32.PowFastest(a.RawY, b.RawY), Fixed32.PowFastest(a.RawZ, b.RawZ)); }

        public static f32 Length(F32Vector3D a) { return f32.FromRaw((int)(Fixed64.Sqrt((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY + (long)a.RawZ * (long)a.RawZ) >> 16)); }
        public static f32 LengthFast(F32Vector3D a) { return f32.FromRaw((int)(Fixed64.SqrtFast((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY + (long)a.RawZ * (long)a.RawZ) >> 16)); }
        public static f32 LengthFastest(F32Vector3D a) { return f32.FromRaw((int)(Fixed64.SqrtFastest((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY + (long)a.RawZ * (long)a.RawZ) >> 16)); }
        public static f64 LengthSqr(F32Vector3D a) { return f64.FromRaw((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY + (long)a.RawZ * (long)a.RawZ); }
        public static F32Vector3D Normalize(F32Vector3D a) { f32 ooLen = f32.FromRaw((int)(Fixed64.RSqrt((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY + (long)a.RawZ * (long)a.RawZ) >> 16)); return ooLen * a; }
        public static F32Vector3D NormalizeFast(F32Vector3D a) { f32 ooLen = f32.FromRaw((int)(Fixed64.RSqrtFast((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY + (long)a.RawZ * (long)a.RawZ) >> 16)); return ooLen * a; }
        public static F32Vector3D NormalizeFastest(F32Vector3D a) { f32 ooLen = f32.FromRaw((int)(Fixed64.RSqrtFastest((long)a.RawX * (long)a.RawX + (long)a.RawY * (long)a.RawY + (long)a.RawZ * (long)a.RawZ) >> 16)); return ooLen * a; }

        public static f32 Dot(F32Vector3D a, F32Vector3D b) { return f32.FromRaw(Fixed32.Mul(a.RawX, b.RawX) + Fixed32.Mul(a.RawY, b.RawY) + Fixed32.Mul(a.RawZ, b.RawZ)); }
        public static f32 Distance(F32Vector3D a, F32Vector3D b) { return Length(a - b); }
        public static f32 DistanceFast(F32Vector3D a, F32Vector3D b) { return LengthFast(a - b); }
        public static f32 DistanceFastest(F32Vector3D a, F32Vector3D b) { return LengthFastest(a - b); }

        public static F32Vector3D Min(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(Fixed32.Min(a.RawX, b.RawX), Fixed32.Min(a.RawY, b.RawY), Fixed32.Min(a.RawZ, b.RawZ)); }
        public static F32Vector3D Max(F32Vector3D a, F32Vector3D b) { return new F32Vector3D(Fixed32.Max(a.RawX, b.RawX), Fixed32.Max(a.RawY, b.RawY), Fixed32.Max(a.RawZ, b.RawZ)); }

        public static F32Vector3D Clamp(F32Vector3D a, f32 min, f32 max)
        {
            return new F32Vector3D(
                Fixed32.Clamp(a.RawX, min.Raw, max.Raw),
                Fixed32.Clamp(a.RawY, min.Raw, max.Raw),
                Fixed32.Clamp(a.RawZ, min.Raw, max.Raw));
        }

        public static F32Vector3D Clamp(F32Vector3D a, F32Vector3D min, F32Vector3D max)
        {
            return new F32Vector3D(
                Fixed32.Clamp(a.RawX, min.RawX, max.RawX),
                Fixed32.Clamp(a.RawY, min.RawY, max.RawY),
                Fixed32.Clamp(a.RawZ, min.RawZ, max.RawZ));
        }

        public static F32Vector3D Lerp(F32Vector3D a, F32Vector3D b, f32 t)
        {
            int tb = t.Raw;
            int ta = Fixed32.One - tb;
            return new F32Vector3D(
                Fixed32.Mul(a.RawX, ta) + Fixed32.Mul(b.RawX, tb),
                Fixed32.Mul(a.RawY, ta) + Fixed32.Mul(b.RawY, tb),
                Fixed32.Mul(a.RawZ, ta) + Fixed32.Mul(b.RawZ, tb));
        }

        public static F32Vector3D Cross(F32Vector3D a, F32Vector3D b)
        {
            return new F32Vector3D(
                Fixed32.Mul(a.RawY, b.RawZ) - Fixed32.Mul(a.RawZ, b.RawY),
                Fixed32.Mul(a.RawZ, b.RawX) - Fixed32.Mul(a.RawX, b.RawZ),
                Fixed32.Mul(a.RawX, b.RawY) - Fixed32.Mul(a.RawY, b.RawX));
        }

        public bool Equals(F32Vector3D other)
        {
            return (this == other);
        }

        public override bool Equals(object obj)
        {
            if (!(obj is F32Vector3D))
                return false;
            return ((F32Vector3D)obj) == this;
        }

        public override string ToString()
        {
            return "(" + Fixed32.ToString(RawX) + ", " + Fixed32.ToString(RawY) + ", " + Fixed32.ToString(RawZ) + ")";
        }

        public override int GetHashCode()
        {
            return RawX.GetHashCode() ^ RawY.GetHashCode() * 7919 ^ RawZ.GetHashCode() * 4513;
        }
    }
}
