# Panduan Migrasi ke NusaStarter v2

Dokumen ini untuk branch `feat/v2`. Versi 2.0.0 belum di-merge ke `main` dan belum dirilis. Rilis stabil yang sudah terbit tetap v1.0.0.

## Ringkasan perubahan

- Provider database dipilih lewat `Database:Provider`: `SqlServer` (default) atau `PostgreSql`.
- Auth bertambah: konfirmasi email, kirim ulang konfirmasi, lupa password, reset password, dan deteksi pemakaian ulang refresh token.
- Modul produksi bertambah: upload file lokal, background job ringan, dan caching memory atau Redis.
- Observability bertambah: OpenTelemetry, health check database, dan architecture test.

Di luar cakupan v2: multi-tenancy, frontend admin, dan microservices.

## Konfigurasi baru

Semua konfigurasi baru punya default aman, jadi aplikasi v1 yang di-upgrade tidak langsung berubah perilaku.

| Konfigurasi | Default | Keterangan |
| --- | --- | --- |
| `Database:Provider` | `SqlServer` | Isi `PostgreSql` untuk PostgreSQL. |
| `ConnectionStrings:DefaultConnection` | Sesuai provider | Format connection string harus mengikuti provider yang dipilih. |
| `ConnectionStrings:Redis` | Kosong | Kosong berarti memory cache. Isi misalnya `localhost:6379` untuk Redis. |
| `App:BaseUrl` | Kosong | Alamat frontend untuk tautan email. Kosong berarti email berisi token. |
| `Auth:RequireEmailConfirmation` | `false` | Bila `true`, login ditolak sampai email terkonfirmasi. |
| `Email:Host` | Kosong | Kosong berarti email hanya dicatat di log. |
| `Email:Port` | `587` | Port SMTP. |
| `Email:Username` | Kosong | Username SMTP bila diperlukan. |
| `Email:Password` | Kosong | Isi lewat environment `Email__Password`, jangan commit. |
| `Email:From` | `no-reply@nusastarter.local` | Alamat pengirim. |
| `Email:UseSsl` | `true` | Aktifkan TLS SMTP. |
| `Storage:LocalPath` | `uploads` | Folder upload lokal. |
| `Storage:MaxSizeMb` | `5` | Batas ukuran file dalam MB. |
| `Storage:AllowedExtensions` | jpg, jpeg, png, webp, pdf, txt | Ekstensi yang diizinkan. |
| `Storage:S3:*` | Kosong | Contoh konfigurasi S3-compatible. Implementasi S3 belum disertakan. |
| `OpenTelemetry:OtlpEndpoint` | Kosong | Isi misalnya `http://localhost:4317` untuk mengirim trace ke collector. |

## Migrasi database

Migrasi EF Core terpisah per provider. File migrasi SQL Server tidak dipakai untuk PostgreSQL, dan sebaliknya.

Untuk SQL Server, buat atau perbarui migrasi seperti biasa setelah checkout branch `feat/v2`, lalu jalankan update database.

Untuk PostgreSQL:

1. Set `Database__Provider=PostgreSql`.
2. Set connection string PostgreSQL.
3. Jalankan PostgreSQL, misalnya lewat profile Docker Compose `postgres`.
4. Buat migrasi awal khusus PostgreSQL, sebaiknya dengan folder output migrasi yang jelas terpisah dari migrasi SQL Server.
5. Jalankan update database untuk provider PostgreSQL.

Jangan mencampur file migrasi dua provider dalam satu folder tanpa strategi yang jelas, karena snapshot model dan tipe kolomnya berbeda.

## Catatan perilaku

- Pengguna lama tidak terkunci oleh konfirmasi email selama `Auth:RequireEmailConfirmation` tetap `false`.
- Refresh token yang sudah dicabut lalu dipakai lagi akan mencabut semua refresh token aktif milik pengguna tersebut. Client harus login ulang.
- Daftar Products di-cache satu menit. Cache dibersihkan saat produk dibuat, diubah, atau dihapus oleh aplikasi yang sama.
- Background job bawaan berjalan di dalam proses aplikasi. Job yang belum sempat jalan akan hilang bila aplikasi berhenti. Untuk kebutuhan terjadwal, retry, dan dashboard, gunakan Hangfire atau Quartz.
- Upload bawaan menyimpan file di disk lokal. Untuk banyak instance aplikasi, gunakan storage bersama seperti S3-compatible.

## Syarat sebelum merge dan rilis

Merge `feat/v2` ke `main` dan rilis v2.0.0 menunggu semua ini terbukti di laptop pengelola:

1. `dotnet build` hijau.
2. `dotnet test` hijau.
3. Migrasi dibuat dan `database update` berhasil untuk provider yang dipakai.
4. `docker compose up --build` berhasil, Scalar bisa dibuka, login admin demo berhasil, dan alur produk serta upload dicoba.
5. File `.github/workflows/ci.yml` ditambahkan manual lewat web GitHub dan workflow pertama hijau.

Sampai syarat itu terpenuhi, jangan klaim CI hijau, test lolos, atau production-ready terbukti untuk v2.
