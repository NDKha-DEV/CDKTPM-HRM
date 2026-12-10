# Spike S2 - Kiểm chứng ranh giới module (ProjectReference/internal + test xUnit)

## 1) Mục tiêu
Kiểm chứng khả năng kiểm soát ranh giới giữa các module bằng `ProjectReference`, `internal` và một test xUnit đơn giản (đọc `.csproj`) cho spike S2. Không triển khai nghiệp vụ HRM, không dùng framework kiểm thử kiến trúc.

## 2) Cấu trúc/Project tối thiểu đã tạo
Solution (mới cho S2): `E:\CDKTPM-HRM\S2Spike.slnx`

Projects (tất cả `net10.0`):
- `spike/S2BoundaryCheck/Employee.Contracts` (`Employee.Contracts.csproj`)
  - `IEmployeeDirectory` (public interface)
- `spike/S2BoundaryCheck/Employee.Implementation` (`Employee.Implementation.csproj`)
  - Tham chiếu `Employee.Contracts`
  - `EmployeeDirectory : IEmployeeDirectory` (public)
  - `EmployeeInternalNote` (internal sealed) — dùng để minh chứng `internal` không thể bị module khác sử dụng qua assembly reference thông thường trong bối cảnh này
- `spike/S2BoundaryCheck/Leave.Contracts` (`Leave.Contracts.csproj`)
- `spike/S2BoundaryCheck/Leave.Implementation` (`Leave.Implementation.csproj`)
  - Tham chiếu `Employee.Contracts` (hợp lệ)
  - `LeaveRequester` sử dụng `IEmployeeDirectory` từ Contracts
- `spike/S2BoundaryCheck/S2BoundaryTests` (`S2BoundaryTests.csproj`, xUnit)
  - Test đọc `.csproj` để kiểm tra `ProjectReference` (không dùng NetArchTest)

## 3) Các bước đã chạy (thực tế)
1. Tạo các classlib `net10.0` và xUnit test project, tạo solution `S2Spike.slnx`, add tất cả project vào solution.
2. Thêm code minh họa:
   - `Employee.Contracts.IEmployeeDirectory`
   - `Employee.Implementation.EmployeeDirectory` (public) implement interface; `EmployeeInternalNote` là `internal`.
   - `Leave.Implementation.LeaveRequester` dùng `IEmployeeDirectory` (từ Contracts).
3. Thiết lập reference:
   - `Employee.Implementation` -> `Employee.Contracts`
   - `Leave.Implementation` -> `Employee.Contracts` (ban đầu)
4. Viết test xUnit (`S2BoundaryTests/UnitTest1.cs`) đọc `Leave.Implementation.csproj`:
   - `LeaveImplementation_Should_Not_Reference_EmployeeImplementation` (không được tham chiếu `Employee.Implementation`)
   - `LeaveImplementation_Should_Reference_EmployeeContracts` (phải tham chiếu `Employee.Contracts`)
5. Chạy `dotnet test ... S2Spike.slnx -c Release` (trạng thái hợp lệ): **2/2 passed**.
6. Thêm tham chiếu sai: `dotnet add Leave.Implementation reference Employee.Implementation.csproj` rồi chạy test lại: **1 failed, 1 passed** (test “không được tham chiếu Employee.Implementation” fail).
7. Gỡ tham chiếu sai: `dotnet remove ... Employee.Implementation.csproj` rồi chạy test lại: **2/2 passed**.
8. `dotnet build ... S2Spike.slnx -c Release`: **Build succeeded (0 Warning, 0 Error)**.

## 4) Kết quả thực tế (bằng chứng)
- Build solution S2: **thành công**.
- Test (trước khi thêm tham chiếu sai): **Passed: 2, Failed: 0**.
- Sau khi thêm `ProjectReference` từ `Leave.Implementation` -> `Employee.Implementation`:
  - Test `LeaveImplementation_Should_Not_Reference_EmployeeImplementation` **FAILED** (Assert.DoesNotContain phát hiện có reference tới `Employee.Implementation` trong `.csproj`).
- Sau khi gỡ reference sai: test trở lại **Passed: 2, Failed: 0**.
- Minh chứng compile-time boundary (tham chiếu):
  - `Leave.Implementation` **không** có `ProjectReference` tới `Employee.Implementation` ở trạng thái hợp lệ; chỉ có tới `Employee.Contracts`.
  - `LeaveRequester` dùng được `IEmployeeDirectory` (public) từ `Employee.Contracts`.
  - `EmployeeInternalNote` là `internal` trong `Employee.Implementation` — không thể truy cập từ project khác nếu không có cơ chế đặc biệt (ví dụ `InternalsVisibleTo` không được thêm). Trong thiết kế spike này, ranh giới `internal` được giữ nguyên (không thêm `InternalsVisibleTo`).

## 5) Giới hạn (quan trọng)
- **.NET/C# không tự ngăn việc thêm `ProjectReference` sai** vào `.csproj`. Bất kỳ developer nào cũng có thể thêm reference trái quy tắc nếu không có kiểm tra.
- Quy tắc ranh giới module phải được **bảo vệ bằng kiểm tra kiến trúc/tự động** (ở đây dùng test xUnit đơn giản đọc `.csproj`). Cần đưa kiểm tra này vào CI để ngăn regressions.
- Spike chỉ kiểm chứng bằng `ProjectReference` + `internal` + test đọc file; **chưa** dùng công cụ kiểm thử kiến trúc chuyên dụng (theo ràng buộc S2).

## 6) Trạng thái so với tiêu chí S2
- Build thành công: **đạt**.
- Test xanh sau khi loại bỏ tham chiếu sai: **đạt**.
- Có bằng chứng test đỏ khi thêm tham chiếu sai: **đạt**.
- Không triển khai nghiệp vụ Employee/Leave: **đạt**.
- Không chuyển sang S3: **đúng phạm vi**.
