// =============================================================================
//  Midnight Rush - data lingkungan per ubin 1 km: jalan kecil, sungai/rel, POI,
//  pilar flyover, tata guna lahan. Data: (c) OpenStreetMap contributors, ODbL.
// =============================================================================
using System.IO;
using System.Text;
using UnityEngine;

namespace MidnightRush.Karawang
{
    public struct MRKwRuas
    {
        public float ax, az, bx, bz, setengah;   // koordinat global (m)
        public byte tipe;                        // 0 lingkungan, 1 gang, 2 servis, 3 tanah, 4 setapak (air: 0 air, 1 rel)
        public byte nama;
    }
    public struct MRKwPoi { public float x, z; public byte tipe; }

    public class MRKwUbinData
    {
        public int i, j;
        public string[] nama = { "" };
        public MRKwRuas[] ruas = new MRKwRuas[0], air = new MRKwRuas[0];
        public MRKwPoi[] poi = new MRKwPoi[0];
        public Vector2[] pilar = new Vector2[0];
        public byte[] lahan = new byte[1600];   // 40x40 sel 25 m: 1 permukiman, 2 niaga, 3 industri, 4 sawah, 5 air

        public byte Lahan(float x, float z)
        {
            int gx = (int)((x - i * 1000f) / 25f), gz = (int)((z - j * 1000f) / 25f);
            if (gx < 0 || gx > 39 || gz < 0 || gz > 39) return 0;
            return lahan[gz * 40 + gx];
        }

        public static MRKwUbinData Baca(int i, int j, byte[] data)
        {
            var u = new MRKwUbinData { i = i, j = j };
            if (data == null) return u;
            using (var r = new BinaryReader(new MemoryStream(data)))
            {
                if (r.ReadByte() != 'K' || r.ReadByte() != 'W' || r.ReadByte() != 'L' || r.ReadByte() != '1')
                    throw new InvalidDataException("lingkungan rusak");
                float ox = i * 1000f, oz = j * 1000f;
                u.nama = new string[r.ReadByte()];
                for (int n = 0; n < u.nama.Length; n++) u.nama[n] = Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
                u.ruas = new MRKwRuas[r.ReadUInt16()];
                for (int n = 0; n < u.ruas.Length; n++)
                {
                    var s = new MRKwRuas { ax = ox + r.ReadInt16() / 10f, az = oz + r.ReadInt16() / 10f, bx = ox + r.ReadInt16() / 10f, bz = oz + r.ReadInt16() / 10f };
                    s.setengah = r.ReadByte() / 10f; s.tipe = r.ReadByte(); s.nama = r.ReadByte();
                    u.ruas[n] = s;
                }
                u.air = new MRKwRuas[r.ReadUInt16()];
                for (int n = 0; n < u.air.Length; n++)
                {
                    var s = new MRKwRuas { ax = ox + r.ReadInt16() / 10f, az = oz + r.ReadInt16() / 10f, bx = ox + r.ReadInt16() / 10f, bz = oz + r.ReadInt16() / 10f };
                    s.setengah = r.ReadByte(); s.tipe = r.ReadByte();
                    u.air[n] = s;
                }
                u.poi = new MRKwPoi[r.ReadUInt16()];
                for (int n = 0; n < u.poi.Length; n++) u.poi[n] = new MRKwPoi { x = ox + r.ReadInt16() / 10f, z = oz + r.ReadInt16() / 10f, tipe = r.ReadByte() };
                u.pilar = new Vector2[r.ReadUInt16()];
                for (int n = 0; n < u.pilar.Length; n++) { float x = ox + r.ReadInt16() / 10f, z = oz + r.ReadInt16() / 10f; u.pilar[n] = new Vector2(x, z); }
                u.lahan = r.ReadBytes(1600);
            }
            return u;
        }
    }
}
