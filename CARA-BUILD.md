# Cara Build APK di GitHub Actions

Workflow: `.github/workflows/build-android.yml`
Unity 6000.7.1f1, target Android, IL2CPP ARM64 (dari ProjectSettings),
signing keystore permanen Midnight Rush, hasil APK jadi artifact.

Keystore + password TIDAK ada di repo. Sumbernya Google Drive
folder **"Midnight Rush Keystore"** (`midnight-rush.keystore` + `password.txt`).

## 1. Isi secrets (sekali saja)

Repo GitHub > **Settings > Secrets and variables > Actions > New repository secret**.
Buat 6 secret ini:

| Secret | Isi |
|---|---|
| `KEYSTORE_BASE64` | Isi file `midnight-rush.keystore` dari Drive, diubah ke base64 satu baris |
| `KEYSTORE_PASSWORD` | Isi `password.txt` dari Drive |
| `KEY_ALIAS` | Nama alias di dalam keystore (lihat cara cek di bawah) |
| `UNITY_LICENSE` | Isi file lisensi Unity `.ulf` (aktivasi Personal) |
| `UNITY_EMAIL` | Email akun Unity |
| `UNITY_PASSWORD` | Password akun Unity |

Cara membuat `KEYSTORE_BASE64` dari HP/PC yang punya file keystore:

```bash
base64 -w0 midnight-rush.keystore
```

Salin hasilnya (satu baris panjang) ke secret `KEYSTORE_BASE64`.

Cara cek nama alias:

```bash
keytool -list -keystore midnight-rush.keystore
```

Nama yang muncul di daftar adalah aliasnya, masukkan ke `KEY_ALIAS`.
Password alias diasumsikan sama dengan password keystore
(workflow memakai `KEYSTORE_PASSWORD` untuk keduanya).

Cara mendapatkan `UNITY_LICENSE` (file `.ulf`):
ikuti panduan aktivasi manual game-ci
(https://game.ci/docs/github/activation) — buat file `.alf` lewat
workflow `game-ci/unity-request-activation-file`, unggah ke
https://license.unity3d.com/manual, unduh `.ulf`, salin seluruh
isinya ke secret `UNITY_LICENSE`.

## 2. Jalankan build manual

1. Buka repo > tab **Actions**.
2. Pilih **Build Android Midnight Rush** di kiri.
3. Klik **Run workflow**, isi versi bila mau (kosong = 0.9.1), klik **Run workflow**.
4. Tunggu job selesai (build pertama lebih lama karena Library Unity
   dibuat dari nol, berikutnya terbantu cache).
5. Buka run yang selesai > bagian **Artifacts** > unduh
   **MidnightRush-Android-APK**, di dalamnya file `.apk` siap install.
   Karena signing keystore sama, APK bisa menimpa instalasi lama
   dan save tetap aman.

## Catatan jujur

- Workflow ini belum pernah dijalankan; run pertama adalah pembuktiannya.
  Titik rawan: lisensi Unity (secret `UNITY_LICENSE`) dan nama alias keystore.
- `AndroidKeystoreName` di ProjectSettings masih menunjuk path lokal lama;
  workflow menimpanya lewat input signing game-ci, jadi tidak perlu diubah.
- APK hasil CI adalah artifact Actions, bukan file di repo.
