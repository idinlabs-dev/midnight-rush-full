// DIBUAT OTOMATIS oleh tools/karawang_foto/susun_foto.py dari siluet foto mobil.
namespace MidnightRush.Karawang
{
    public static class MRKwFoto
    {
        // tinggi atap per 1/24 panjang mobil (0 = bemper depan), relatif tinggi foto
        public static readonly float[][] Profil = {
            new[] { 0.4027f, 0.5638f, 0.6107f, 0.6376f, 0.6644f, 0.6846f, 0.7248f, 0.7919f, 0.8523f, 0.9060f, 0.9463f, 0.9664f, 0.9799f, 0.9866f, 0.9933f, 0.9933f, 0.9933f, 0.9933f, 0.9933f, 0.9866f, 0.9866f, 0.9732f, 0.8993f, 0.7785f, 0.4497f },
            new[] { 0.3946f, 0.5646f, 0.6122f, 0.6395f, 0.6599f, 0.6871f, 0.7279f, 0.7959f, 0.8503f, 0.9048f, 0.9456f, 0.9728f, 0.9864f, 0.9932f, 1.0000f, 1.0000f, 1.0000f, 1.0000f, 1.0000f, 0.9932f, 0.9932f, 0.9864f, 0.9728f, 0.7891f, 0.4490f },
            new[] { 0.4504f, 0.5802f, 0.6183f, 0.6489f, 0.6718f, 0.6870f, 0.7099f, 0.7786f, 0.8397f, 0.8931f, 0.9466f, 0.9771f, 0.9924f, 0.9924f, 1.0000f, 0.9924f, 0.9847f, 0.9771f, 0.9466f, 0.9008f, 0.8473f, 0.7939f, 0.7481f, 0.7328f, 0.4656f },
        };
        public static readonly MRUv[] Depan = {
            new MRUv(0.00049f, 0.00293f, 0.04639f, 0.09473f),
            new MRUv(0.04932f, 0.00293f, 0.09521f, 0.09473f),
            new MRUv(0.09814f, 0.00293f, 0.14404f, 0.09473f),
        };
    }
}
