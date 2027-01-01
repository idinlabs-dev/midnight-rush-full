namespace MidnightRush
{
    // Aturan produk (perintah Idin): kerusakan mobil mati, modifikasi bodi tidak ada.
    // Data lama di save tidak dihapus; cukup tidak dipakai dan tidak ditampilkan.
    public static class MRAturan
    {
        public static readonly bool KerusakanMati = true;
        public static readonly bool ModifBodiMati = true;

        // velg & stiker/livery ikut dihapus total (keputusan lokal Idin);
        // patch Bukit menyisakannya, bagian itu DITOLAK. Cat warna tetap hidup.
        public static bool BagianBodi(string kategori) =>
            kategori == "bumperDepan" || kategori == "bumperBelakang" || kategori == "sideSkirt" ||
            kategori == "kapMesin" || kategori == "spoiler" || kategori == "diffuser" || kategori == "bodykit" ||
            kategori == "velg" || kategori == "stiker" || kategori == "livery" || kategori == "neon" ||
            kategori == "knalpot" || kategori == "kacaFilm" || kategori == "stance" || kategori == "lampu";
    }
}
