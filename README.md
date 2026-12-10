# HRM Modular Monolith

Ứng dụng demo quản lý nhân sự bằng C#/.NET 10 Minimal API, EF Core và SQL Server. Một database `HrmDb` có ba schema do từng module sở hữu: `employee`, `leave`, `attendance`.

## Cấu trúc solution

```text
src/
  Hrm.Host/                 Composition root, OpenAPI và xử lý lỗi HTTP
  Hrm.Employee.Contracts/   IEmployeeDirectory, IEmployeeService và DTO
  Hrm.Employee/             Nhân viên: Entities, Services, Persistence, Endpoints
  Hrm.Leave.Contracts/      ILeaveService, ILeaveDirectory và DTO
  Hrm.Leave/                Nghỉ phép: Entities, Services, Persistence, Endpoints
  Hrm.Attendance/           Chấm công: Entities, Services, Persistence, Endpoints
  Hrm.Tests/                Kiểm tra ranh giới project và luồng API/SQL Server
```

Employee không phụ thuộc module khác; Leave chỉ dùng `Hrm.Employee.Contracts`; Attendance chỉ dùng `Hrm.Employee.Contracts` và `Hrm.Leave.Contracts`. Host tham chiếu ba implementation để đăng ký DI và map endpoints. Entity/DbContext không được chia sẻ giữa các module.

Mỗi module có DbContext và migration riêng. Employee và Attendance không ánh xạ entity của module Employee để tạo quan hệ EF; các FK xuyên schema được khai báo trực tiếp trong migration Leave/Attendance. Database có hai FK từ `leave.LeaveRequests` tới `employee.Employees` và một FK từ `attendance.AttendanceRecords` tới `employee.Employees`. Attendance không có FK tới Leave.

## Cấu hình SQL Server

Mặc định [appsettings.json](./src/Hrm.Host/appsettings.json) dùng Windows Authentication tới `DESKTOP-C3DJRCL`, database `HrmDb`, mã hóa kết nối và `TrustServerCertificate=True`. Sửa `ConnectionStrings:HrmDb` hoặc override bằng biến môi trường:

```powershell
$env:ConnectionStrings__HrmDb = "Server=DESKTOP-C3DJRCL;Database=HrmDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
```

Không cần Docker hoặc database giả lập. Tài khoản Windows hiện tại cần quyền tạo database khi chạy lần đầu và quyền tạo schema/bảng cho các migration.

## Migration, build, test và chạy

Chạy tại thư mục gốc solution:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet build Hrm.slnx
dotnet ef database update --project src/Hrm.Employee/Hrm.Employee.csproj --startup-project src/Hrm.Host/Hrm.Host.csproj --context Hrm.Employee.Persistence.EmployeeDbContext
dotnet ef database update --project src/Hrm.Leave/Hrm.Leave.csproj --startup-project src/Hrm.Host/Hrm.Host.csproj --context Hrm.Leave.Persistence.LeaveDbContext
dotnet ef database update --project src/Hrm.Attendance/Hrm.Attendance.csproj --startup-project src/Hrm.Host/Hrm.Host.csproj --context Hrm.Attendance.Persistence.AttendanceDbContext
dotnet test Hrm.slnx
dotnet run --project src/Hrm.Host/Hrm.Host.csproj
```

Migration phải chạy theo thứ tự Employee → Leave → Attendance để tạo bảng principal trước các FK. Test tích hợp dùng SQL Server thật và tạo/xóa dữ liệu test trong `HrmDb`. Có thể chỉ định database test riêng bằng `HRM_TEST_CONNECTION_STRING`.

Swagger UI: <http://localhost:5090/swagger>. OpenAPI JSON: <http://localhost:5090/openapi/v1.json>. Các request ví dụ nằm trong [Hrm.http](./Hrm.http).

## API demo

| Method | Route | Tác vụ |
|---|---|---|
| GET | `/api/employees` | Danh sách nhân viên |
| GET | `/api/employees/{id}` | Chi tiết nhân viên |
| POST | `/api/employees` | Tạo nhân viên |
| PUT | `/api/employees/{id}` | Chỉ sửa họ tên và email |
| GET | `/api/leave-requests` | Danh sách yêu cầu nghỉ |
| GET | `/api/leave-requests/{id}` | Chi tiết yêu cầu nghỉ |
| POST | `/api/leave-requests` | Tạo yêu cầu nghỉ Pending |
| POST | `/api/leave-requests/{id}/approve` | Duyệt yêu cầu Pending |
| POST | `/api/leave-requests/{id}/reject` | Từ chối yêu cầu Pending |
| POST | `/api/attendance` | Ghi nhận một lần chấm công/nhân viên/ngày |
| GET | `/api/attendance?date=yyyy-MM-dd` | Danh sách trạng thái chấm công theo ngày |

Attendance ưu tiên trạng thái theo thứ tự: `Đã chấm công`, `Nghỉ phép đã duyệt`, `Chưa có dữ liệu`. Ngày nghỉ Pending/Rejected không ảnh hưởng kết quả. API không cung cấp thao tác xóa nhân viên hay sửa chấm công.