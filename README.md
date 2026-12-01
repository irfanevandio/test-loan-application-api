# Loan Service API - PT. XYZ

Contoh implementasi assessment berdasarkan kontrak OpenAPI di `docs/loan-application-api.yaml`.
Project dibuat dengan ASP.NET Core Web API (.NET 10), in-memory storage, dan automated integration tests.

> **Penting:** Ini adalah simulasi untuk assessment, bukan layanan pinjaman produksi. Data disimpan di memory dan akan hilang saat aplikasi berhenti/restart. `demo-token` adalah token sandbox statis, bukan validasi JWT sesungguhnya. Tidak ada koneksi ke Core Banking.

## Persyaratan

- .NET 10 SDK
- Visual Studio Code (opsional) dengan ekstensi C# Dev Kit
- Git

Cek instalasi .NET:

```bash
dotnet --version
```

## Menjalankan API

Buka terminal pada folder utama repository:

```bash
dotnet restore LoanService.sln
dotnet build LoanService.sln
dotnet run --project src/LoanService.Api/LoanService.Api.csproj --urls http://localhost:5000
```

API berjalan di `http://localhost:5000`. OpenAPI JSON tersedia di `http://localhost:5000/openapi/v1.json`. Kontrak YAML ada di `docs/loan-application-api.yaml`.

Semua endpoint bisnis membutuhkan header:

```http
Authorization: Bearer demo-token
Content-Type: application/json
```

## Contoh pengujian manual dengan curl

### 1. Simulasi pinjaman

```bash
curl -X POST http://localhost:5000/loans/simulations \
  -H "Authorization: Bearer demo-token" \
  -H "Content-Type: application/json" \
  -d '{"amount":5000000,"tenorMonths":12}'
```

Hasil perkiraan: bunga flat 1,5% per bulan, total pembayaran Rp5.900.000, cicilan sekitar Rp491.666,67 per bulan.

### 2. Membuat pengajuan

Ganti UUID pada `Idempotency-Key` setiap kali membuat pengajuan baru.

```bash
curl -i -X POST http://localhost:5000/loans/applications \
  -H "Authorization: Bearer demo-token" \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: 7c6e3d18-9e8a-4c5b-ae50-9b6f4b9c2a10" \
  -d '{"amount":5000000,"tenorMonths":12,"purpose":"EDUCATION","disbursementAccount":{"bankCode":"014","accountNumber":"1234567890"}}'
```

Response sukses adalah HTTP `202 Accepted`. Simpan `applicationId` dari response untuk langkah berikutnya.

### 3. Menguji KYC belum lengkap

```bash
curl -i -X POST http://localhost:5000/loans/applications \
  -H "Authorization: Bearer demo-token" \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: 8d7e3d18-9e8a-4c5b-ae50-9b6f4b9c2a11" \
  -H "X-KYC-Status: INCOMPLETE" \
  -d '{"amount":5000000,"tenorMonths":12,"purpose":"EDUCATION"}'
```

Hasil yang diharapkan: HTTP `422 Unprocessable Entity` dengan kode `KYC_INCOMPLETE`.

### 4. Cek status pengajuan

```bash
curl http://localhost:5000/loans/applications/ISI_APPLICATION_ID \
  -H "Authorization: Bearer demo-token"
```

### 5. Simulasi callback pencairan

```bash
curl -X POST http://localhost:5000/webhooks/disbursement-result \
  -H "Authorization: Bearer demo-token" \
  -H "Content-Type: application/json" \
  -d '{"applicationId":"ISI_APPLICATION_ID","status":"DISBURSED","disbursedAt":"2026-12-02T10:00:00Z"}'
```

Status pengajuan akan berubah menjadi `DISBURSED`. Untuk simulasi gagal, kirim status `FAILED`.

## Menjalankan automated tests

Pastikan API tidak sedang dijalankan secara manual, lalu jalankan:

```bash
dotnet test LoanService.sln --configuration Release
```

Test menggunakan `WebApplicationFactory` sehingga aplikasi dijalankan otomatis selama test. Test mencakup simulasi valid/tidak valid, pengajuan, idempotency, KYC, callback, pencarian ID, dan autentikasi.

## Mengunggah ke GitHub

1. Buat repository baru di GitHub, misalnya `loan-service-api`.
2. Buka folder project ini di Visual Studio Code.
3. Buka Terminal > New Terminal, lalu jalankan:

```bash
git init
git add .
git commit -m "Initial Loan Service API implementation"
git branch -M main
git remote add origin https://github.com/USERNAME/loan-service-api.git
git push -u origin main
```

Ganti `USERNAME` dengan username GitHub kamu.

Setelah push, buka tab **Actions** pada repository. Workflow `Loan Service CI` akan menjalankan restore, build, dan test secara otomatis. Jika berhasil, penguji dapat melihat hasil build/test pada workflow tersebut.

## Catatan desain dan batasan

- Bunga simulasi menggunakan perhitungan flat sederhana sebesar 1,5% per bulan. Ini asumsi demo karena spesifikasi awal tidak menentukan metode perhitungan bunga.
- `Idempotency-Key` disimpan di memory dan key yang sama akan menghasilkan HTTP 409.
- Header `X-KYC-Status: INCOMPLETE` merupakan hook khusus sandbox agar skenario HTTP 422 dapat diuji tanpa sistem KYC eksternal.
- Autentikasi menerima `Bearer demo-token` untuk memudahkan pengujian. Ganti dengan validasi JWT sungguhan sebelum penggunaan produksi.
- Endpoint callback lokal tersedia di `/webhooks/disbursement-result`. Bagian `webhooks` pada OpenAPI juga dipertahankan sebagai deskripsi callback eksternal.
- Domain `api-sandbox.xyz-fintech.co.id` di YAML hanyalah placeholder dari contoh spesifikasi, bukan server yang sudah tersedia.
