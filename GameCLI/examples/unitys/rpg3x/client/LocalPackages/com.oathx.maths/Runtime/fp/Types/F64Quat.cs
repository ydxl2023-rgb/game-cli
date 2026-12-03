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

namespace Oathx.Battle.Maths
{
    /// <summary>
    /// Quaternion struct with signed 32.32 fixed point components.
    /// </summary>
    [Serializable]
    public struct F64Quat : IEquatable<F64Quat>
    {
        // Constants
        public static F64Quat Identity { get { return new F64Quat(Fixed64.Zero, Fixed64.Zero, Fixed64.Zero, Fixed64.One); } }

        public long RawX;
        public long RawY;
        public long RawZ;
        public long RawW;

        public f64 X { get { return f64.FromRaw(RawX); } set { RawX = value.Raw; } }
        public f64 Y { get { return f64.FromRaw(RawY); } set { RawY = value.Raw; } }
        public f64 Z { get { return f64.FromRaw(RawZ); } set { RawZ = value.Raw; } }
        public f64 W { get { return f64.FromRaw(RawW); } set { RawW = value.Raw; } }

        public F64Quat(f64 x, f64 y, f64 z, f64 w)
        {
            RawX = x.Raw;
            RawY = y.Raw;
            RawZ = z.Raw;
            RawW = w.Raw;
        }

        public F64Quat(F64Vector3D v, f64 w)
        {
            RawX = v.RawX;
            RawY = v.RawY;
            RawZ = v.RawZ;
            RawW = w.Raw;
        }

        private F64Quat(long x, long y, long z, long w)
        {
            RawX = x;
            RawY = y;
            RawZ = z;
            RawW = w;
        }

        public static F64Quat FromAxisAngle(F64Vector3D axis, f64 angle)
        {
            f64 half_angle = f64.Div2(angle);
            return new F64Quat(axis * f64.SinFastest(half_angle), f64.CosFastest(half_angle));
        }

        public static F64Quat FromYawPitchRoll(f64 yaw_y, f64 pitch_x, f64 roll_z)
        {
            //  Roll first, about axis the object is facing, then
            //  pitch upward, then yaw to face into the new heading
            f64 half_roll = f64.Div2(roll_z);
            f64 sr = f64.SinFastest(half_roll);
            f64 cr = f64.CosFastest(half_roll);

            f64 half_pitch = f64.Div2(pitch_x);
            f64 sp = f64.SinFastest(half_pitch);
            f64 cp = f64.CosFastest(half_pitch);

            f64 half_yaw = f64.Div2(yaw_y);
            f64 sy = f64.SinFastest(half_yaw);
            f64 cy = f64.CosFastest(half_yaw);

            return new F64Quat(
                cy * sp * cr + sy * cp * sr,
                sy * cp * cr - cy * sp * sr,
                cy * cp * sr - sy * sp * cr,
                cy * cp * cr + sy * sp * sr);
        }

        // Creates a unit quaternion that represents the rotation from a to b. a and b do not need to be normalized.
        public static F64Quat FromTwoVectors(F64Vector3D a, F64Vector3D b)
        { // From: http://lolengine.net/blog/2014/02/24/quaternion-from-two-vectors-final
            f64 epsilon = f64.Ratio(1, 1000000);

            f64 norm_a_norm_b = f64.SqrtFastest(F64Vector3D.LengthSqr(a) * F64Vector3D.LengthSqr(b));
            f64 real_part = norm_a_norm_b + F64Vector3D.Dot(a, b);

            F64Vector3D v;

            if (real_part < (epsilon * norm_a_norm_b))
            {
                /* If u and v are exactly opposite, rotate 180 degrees
                 * around an arbitrary orthogonal axis. Axis normalization
                 * can happen later, when we normalize the quaternion. */
                real_part = f64.Zero;
                bool cond = f64.Abs(a.X) > f64.Abs(a.Z);
                v = cond ? new F64Vector3D(-a.Y, a.X, f64.Zero)
                         : new F64Vector3D(f64.Zero, -a.Z, a.Y);
            }
            else
            {
                /* Otherwise, build quaternion the standard way. */
                v = F64Vector3D.Cross(a, b);
            }

            return NormalizeFastest(new F64Quat(v, real_part));
        }

        public static F64Quat LookRotation(F64Vector3D dir, F64Vector3D up)
        { // From: https://answers.unity.com/questions/819699/calculate-quaternionlookrotation-manually.html
            if (dir == F64Vector3D.Zero)
                return Identity;

            if (up != dir)
            {
                up = F64Vector3D.NormalizeFastest(up);
                F64Vector3D v = dir + up * -F64Vector3D.Dot(up, dir);
                F64Quat q = FromTwoVectors(F64Vector3D.AxisZ, v);
                return FromTwoVectors(v, dir) * q;
            }
            else
                return FromTwoVectors(F64Vector3D.AxisZ, dir);
        }

        public static F64Quat LookAtRotation(F64Vector3D from, F64Vector3D to, F64Vector3D up)
        {
            F64Vector3D dir = F64Vector3D.NormalizeFastest(to - from);
            return LookRotation(dir, up);
        }

        // Operators
        public static F64Quat operator *(F64Quat a, F64Quat b) { return Multiply(a, b); }

        public static bool operator ==(F64Quat a, F64Quat b) { return a.RawX == b.RawX && a.RawY == b.RawY && a.RawZ == b.RawZ && a.RawW == b.RawW; }
        public static bool operator !=(F64Quat a, F64Quat b) { return a.RawX != b.RawX || a.RawY != b.RawY || a.RawZ != b.RawZ || a.RawW != b.RawW; }

        public static F64Quat Negate(F64Quat a) { return new F64Quat(-a.RawX, -a.RawY, -a.RawZ, -a.RawW); }
        public static F64Quat Conjugate(F64Quat a) { return new F64Quat(-a.RawX, -a.RawY, -a.RawZ, a.RawW); }
        public static F64Quat Inverse(F64Quat a)
        {
            long inv_norm = f64.Rcp(LengthSqr(a)).Raw;
            return new F64Quat(
                -Fixed64.Mul(a.RawX, inv_norm),
                -Fixed64.Mul(a.RawY, inv_norm),
                -Fixed64.Mul(a.RawZ, inv_norm),
                Fixed64.Mul(a.RawW, inv_norm));
        }
        // Inverse for unit quaternions
        public static F64Quat InverseUnit(F64Quat a) { return new F64Quat(-a.RawX, -a.RawY, -a.RawZ, a.RawW); }

        public static F64Quat Multiply(F64Quat value1, F64Quat value2)
        {
            f64 q1x = value1.X;
            f64 q1y = value1.Y;
            f64 q1z = value1.Z;
            f64 q1w = value1.W;

            f64 q2x = value2.X;
            f64 q2y = value2.Y;
            f64 q2z = value2.Z;
            f64 q2w = value2.W;

            // cross(av, bv)
            f64 cx = q1y * q2z - q1z * q2y;
            f64 cy = q1z * q2x - q1x * q2z;
            f64 cz = q1x * q2y - q1y * q2x;

            f64 dot = q1x * q2x + q1y * q2y + q1z * q2z;

            return new F64Quat(
                q1x * q2w + q2x * q1w + cx,
                q1y * q2w + q2y * q1w + cy,
                q1z * q2w + q2z * q1w + cz,
                q1w * q2w - dot);
        }

        public static f64 Length(F64Quat a) { return f64.Sqrt(LengthSqr(a)); }
        public static f64 LengthFast(F64Quat a) { return f64.SqrtFast(LengthSqr(a)); }
        public static f64 LengthFastest(F64Quat a) { return f64.SqrtFastest(LengthSqr(a)); }
        public static f64 LengthSqr(F64Quat a) { return f64.FromRaw(Fixed64.Mul(a.RawX, a.RawX) + Fixed64.Mul(a.RawY, a.RawY) + Fixed64.Mul(a.RawZ, a.RawZ) + Fixed64.Mul(a.RawW, a.RawW)); }
        public static F64Quat Normalize(F64Quat a)
        {
            long inv_norm = f64.Rcp(Length(a)).Raw;
            return new F64Quat(
                Fixed64.Mul(a.RawX, inv_norm),
                Fixed64.Mul(a.RawY, inv_norm),
                Fixed64.Mul(a.RawZ, inv_norm),
                Fixed64.Mul(a.RawW, inv_norm));
        }
        public static F64Quat NormalizeFast(F64Quat a)
        {
            long inv_norm = f64.RcpFast(LengthFast(a)).Raw;
            return new F64Quat(
                Fixed64.Mul(a.RawX, inv_norm),
                Fixed64.Mul(a.RawY, inv_norm),
                Fixed64.Mul(a.RawZ, inv_norm),
                Fixed64.Mul(a.RawW, inv_norm));
        }
        public static F64Quat NormalizeFastest(F64Quat a)
        {
            long inv_norm = f64.RcpFastest(LengthFastest(a)).Raw;
            return new F64Quat(
                Fixed64.Mul(a.RawX, inv_norm),
                Fixed64.Mul(a.RawY, inv_norm),
                Fixed64.Mul(a.RawZ, inv_norm),
                Fixed64.Mul(a.RawW, inv_norm));
        }

        public static F64Quat Slerp(F64Quat q1, F64Quat q2, f64 t)
        {
            f64 epsilon = f64.Ratio(1, 1000000);
            f64 cos_omega = q1.X * q2.X + q1.Y * q2.Y + q1.Z * q2.Z + q1.W * q2.W;

            bool flip = false;

            if (cos_omega < 0)
            {
                flip = true;
                cos_omega = -cos_omega;
            }

            f64 s1, s2;
            if (cos_omega > (f64.One - epsilon))
            {
                // Too close, do straight linear interpolation.
                s1 = f64.One - t;
                s2 = (flip) ? -t : t;
            }
            else
            {
                f64 omega = f64.AcosFastest(cos_omega);
                f64 inv_sin_omega = f64.RcpFastest(f64.SinFastest(omega));

                s1 = f64.SinFastest((f64.One - t) * omega) * inv_sin_omega;
                s2 = (flip)
                    ? -f64.SinFastest(t * omega) * inv_sin_omega
                    : f64.SinFastest(t * omega) * inv_sin_omega;
            }

            return new F64Quat(
                s1 * q1.X + s2 * q2.X,
                s1 * q1.Y + s2 * q2.Y,
                s1 * q1.Z + s2 * q2.Z,
                s1 * q1.W + s2 * q2.W);
        }

        public static F64Quat Lerp(F64Quat q1, F64Quat q2, f64 t)
        {
            f64 t1 = f64.One - t;
            f64 dot = q1.X * q2.X + q1.Y * q2.Y + q1.Z * q2.Z + q1.W * q2.W;

            F64Quat r;
            if (dot >= 0)
                r = new F64Quat(
                    t1 * q1.X + t * q2.X,
                    t1 * q1.Y + t * q2.Y,
                    t1 * q1.Z + t * q2.Z,
                    t1 * q1.W + t * q2.W);
            else
                r = new F64Quat(
                    t1 * q1.X - t * q2.X,
                    t1 * q1.Y - t * q2.Y,
                    t1 * q1.Z - t * q2.Z,
                    t1 * q1.W - t * q2.W);

            return NormalizeFastest(r);
        }

        // Concatenates two Quaternions; the result represents the value1 rotation followed by the value2 rotation.
        public static F64Quat Concatenate(F64Quat value1, F64Quat value2)
        {
            // Concatenate rotation is actually q2 * q1 instead of q1 * q2.
            // So that's why value2 goes q1 and value1 goes q2.
            return Multiply(value2, value1);
        }

        // Rotates a vector by the unit quaternion.
        public static F64Vector3D RotateVector(F64Quat rot, F64Vector3D v)
        { // From https://gamedev.stackexchange.com/questions/28395/rotating-vector3-by-a-quaternion
            F64Vector3D u = new F64Vector3D(rot.X, rot.Y, rot.Z);
            f64 s = rot.W;

            return
                (f64.Two * F64Vector3D.Dot(u, v)) * u +
                (s * s - F64Vector3D.Dot(u, u)) * v +
                (f64.Two * s) * F64Vector3D.Cross(u, v);
        }

        public bool Equals(F64Quat other)
        {
            return (this == other);
        }

        public override bool Equals(object obj)
        {
            if (!(obj is F64Quat))
                return false;
            return ((F64Quat)obj) == this;
        }

        public override string ToString()
        {
            return "(" + Fixed64.ToString(RawX) + ", " + Fixed64.ToString(RawY) + ", " + Fixed64.ToString(RawZ) + ", " + Fixed64.ToString(RawW) + ")";
        }

        public override int GetHashCode()
        {
            return X.GetHashCode() ^ (Y.GetHashCode() * 7919) ^ (Z.GetHashCode() * 4513) ^ (W.GetHashCode() * 8923);
        }
    }
}
