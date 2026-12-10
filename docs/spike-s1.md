# Spike S1 - Kiểm chứng môi trường (HRM Modular Monolith)

## 1) Thông tin môi trường
- OS: Windows 10.0.26300 (win-x64), Process X64, Is64BitProcess=True.
- Từ `dotnet --info` (ban đầu): Host runtime .NET 10.0.16; SDKs cài lúc kiểm tra đầu: **8.0.134, 9.0.302** (lúc đó **chưa thấy .NET 10 SDK**). Sau đó `dotnet --list-sdks` cho thấy có thêm **10.0.405 [C:\Program Files\dotnet\sdk]**.
- Runtime app chạy thành công ở lần thử sau: **.NET 10.0.16** (`Runtime: .NET 10.0.16`).

Ghi chú theo ràng buộc spike: mục tiêu **C#/.NET 10 LTS**. Hiện máy có **.NET 10 SDK 10.0.405** (đã xác nhận bằng `dotnet --list-sdks`). Lần đầu kiểm tra `dotnet --info`/tạo project `net10.0` bị từ chối do môi trường/thiếu SDK tại thời điểm đó; sau khi có SDK 10.0.405, spike đã target `net10.0` thành công.

## 2) EF Core CLI (`dotnet ef`)
- Kiểm tra: `dotnet ef --version` -> **không tìm thấy lệnh/global tool** (`dotnet-ef` chưa được cài hoặc không có trong PATH).
- Trạng thái: **Chưa xác định/Chưa cài** (không tự cài theo ràng buộc).

## 3) SQL Server (qua kết nối thực tế từ app)
- Server/instance: `DESKTOP-C3DJRCL` (default instance), **Windows Authentication**.
- Connection string (kiểm tra):
  - `Server=DESKTOP-C3DJRCL;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;`
- Kết quả kết nối (lần chạy thành công, `net10.0`): **SUCCESS**.
  - DataSource: `DESKTOP-C3DJRCL`
  - Database: `master`
  - ServerVersion (từ SqlConnection): `17.00.1165`
- Truy vấn: `SELECT @@VERSION AS SqlVersion, DB_NAME() AS CurrentDatabase;`
  - `@@VERSION`: `Microsoft SQL Server 2025 (RTM-GDR) (KB5136058) - 17.0.1165.4 (X64) ... Enterprise Developer Edition (64-bit) on Windows 10 Home Single Language 10.0 <X64> (Build 26300) (Hypervisor)`
  - `DB_NAME()`: `master`
- **Phiên bản/Edition (từ kết quả thực tế):** SQL Server 2025 (RTM-GDR), KB5136058, 17.0.1165.4 (X64), **Enterprise Developer Edition (64-bit)**.

## 4) Workspace / Solution
- Solution: `E:\CDKTPM-HRM\S1Spike.sln` (`dotnet new sln -n S1Spike`).
- Project kiểm tra kết nối: `E:\CDKTPM-HRM\spike\S1ConnectionCheck\S1ConnectionCheck.csproj`
  - Ban đầu target: `net9.0` (khi chưa dùng được .NET 10 SDK cho bước tạo/target phù hợp). Sau đó đổi sang **`net10.0`**.
  - Package: `Microsoft.Data.SqlClient` **8.0.0**.
  - Code: `E:\CDKTPM-HRM\spike\S1ConnectionCheck\Program.cs`
    - In thông tin runtime/OS/process, mở kết nối Windows Auth tới `master`, chạy `SELECT @@VERSION, DB_NAME()` khi thành công; khi lỗi in full exception.

## 5) Lịch sử chạy (phân biệt rõ)
### Lần 1 (thất bại) - target `net9.0`, runtime app .NET 9.0.7
- Build: `dotnet build ... -c Release` (solution) **THÀNH CÔNG** (trước đó), output `net9.0\S1ConnectionCheck.dll`.
- Run: `dotnet run ... -c Release` -> **THẤT BẠI**.
- Lỗi:
  - `Status: FAILED`
  - `Error: System.PlatformNotSupportedException: Microsoft.Data.SqlClient is not supported on this platform.`
  - Stack trace (tóm tắt): `at Microsoft.Data.SqlClient.SqlConnection..ctor(String connectionString)` (Program.cs dòng khởi tạo connection trong bản log lần đó).
- Chẩn đoán (bằng chứng):
  - `Microsoft.Data.SqlClient` 8.0.0 package contents có `lib/net10.0`, `lib/net462`, `lib/netstandard2.0` (không có `lib/net9.0`). Khi app target `net9.0`, chọn TFM không có asset native/implementation phù hợp cho đường dẫn dùng trong bối cảnh này dẫn tới `PlatformNotSupportedException` khi khởi tạo/ sử dụng kết nối trên môi trường chạy.
  - Runtime process lúc đó: `.NET 9.0.7`, Windows x64 (đúng OS/arch) nhưng **TFM không tương thích** với lib shipping của package 8.0.0.

### Lần 2 (thành công) - target `net10.0`, .NET 10 SDK 10.0.405, runtime .NET 10.0.16
- Đổi `TargetFramework` sang `net10.0` (vì đã có SDK 10.0.405).
- Build: `dotnet build "E:\CDKTPM-HRM\spike\S1ConnectionCheck\S1ConnectionCheck.csproj" -c Release` **THÀNH CÔNG** (0 Warning, 0 Error), output `bin\Release\net10.0\S1ConnectionCheck.dll`.
- Run: `dotnet run ... -c Release` -> **THÀNH CÔNG**, kết nối SQL Server và chạy query trả kết quả ở mục 3.

## 6) Kết quả Build (trạng thái hiện tại)
- Lệnh: `dotnet build "E:\CDKTPM-HRM\spike\S1ConnectionCheck\S1ConnectionCheck.csproj" -c Release`
- Kết quả: **THÀNH CÔNG** (0 Warning(s), 0 Error(s)).

## 7) Những vấn đề chưa đạt / Ghi chú
- **EF Core CLI (`dotnet ef`) chưa có**: cần cài/global tool nếu S2+ yêu cầu; hiện **chưa kiểm chứng**.
- **Không tự cài SDK/tool**: đã tận dụng SDK 10.0.405 có sẵn trên máy để chạy S1 ở TFM `net10.0`; không cài thêm gì.
- **S1 chưa “hoàn thành” tuyệt đối theo yêu cầu ban đầu “xác nhận .NET 10 SDK có thể sử dụng”** nếu hiểu là bước đầu chưa có — nhưng hiện tại **đã có SDK 10.0.405 và đã dùng để build/run thành công**. Cần ghi rõ: môi trường có SDK 10.0.405 tại thời điểm hoàn tất S1 này.

## 8) Phân loại rõ ràng (đã chạy thành công / chưa kiểm chứng)
- Đã chạy thành công:
  - `dotnet --list-sdks` (xác nhận có 10.0.405), kiểm tra runtime/TFM.
  - Sửa tối thiểu project sang `net10.0`, build Release thành công.
  - Kết nối SQL Server thật `DESKTOP-C3DJRCL` (Windows Auth, `master`) thành công.
  - Truy vấn `SELECT @@VERSION, DB_NAME()` trả về phiên bản/edition SQL Server và DB `master`.
- Chưa kiểm chứng:
  - `dotnet ef --version` / EF Core CLI.
  - Các bước S2–S8 (không thực hiện).
