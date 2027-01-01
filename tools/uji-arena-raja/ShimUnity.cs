// Pengganti mini UnityEngine HANYA untuk menjalankan logika murni di luar Unity.
namespace UnityEngine
{
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => a * k;
        public static Vector3 operator /(Vector3 a, float k) => a * (1f / k);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { var m = magnitude; return m > 1e-5f ? this / m : new Vector3(0, 0, 0); } }
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Angle(Vector3 a, Vector3 b) => (float)System.Math.Acos(Mathf.Clamp(Dot(a.normalized, b.normalized), -1f, 1f)) * 57.29578f;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) => Lerp(a, b, t).normalized;
    }
    public static class Mathf
    {
        public const float Deg2Rad = 0.0174532924f, Rad2Deg = 57.29578f;
        public static float Sqrt(float v) => (float)System.Math.Sqrt(v);
        public static float Pow(float a, float b) => (float)System.Math.Pow(a, b);
        public static float Abs(float v) => System.Math.Abs(v);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int CeilToInt(float v) => (int)System.Math.Ceiling(v);
        public static int FloorToInt(float v) => (int)System.Math.Floor(v);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + System.Math.Sign(b - a) * d;
        public static float Repeat(float t, float l) => t - (float)System.Math.Floor(t / l) * l;
        public static float Exp(float v) => (float)System.Math.Exp(v);
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return b * t + a * (1 - t); }
        public static float InverseLerp(float a, float b, float v) => a != b ? Clamp01((v - a) / (b - a)) : 0f;
        public static float Sign(float v) => v >= 0 ? 1f : -1f;
    }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public class TextAsset { public string text; public byte[] bytes; }
    public static class Resources { public static T Load<T>(string p) where T : class => null; }
}
namespace MidnightRush.Arenas
{
    public enum ArenaId { CikampekPurwakarta = 4, BukitHalimun = 5 }
    public class ArenaDef
    {
        public ArenaId id; public string key, displayName, subtitle; public int laps, lanes; public bool centerYellow;
        public float halfWidth, shoulder, aiMaxSpeed, aiLatAcc; public UnityEngine.Color thumbTop, thumbBottom;
        public System.Func<UnityEngine.Vector3[]> controlPoints;
    }
}
