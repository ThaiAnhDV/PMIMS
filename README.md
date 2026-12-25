# PMIMS

Monorepo cho hệ thống quản lý tồn kho nhạc cụ, chứng từ nhập/xuất, sửa chữa và giao nhận. Bao gồm ASP.NET Core API, React SPA và Node.js Socket.IO relay. Persistence sử dụng MySQL 8 qua Entity Framework Core/Pomelo.

## Technology stack

Phiên bản trong bảng là dòng phiên bản được khai báo trong project. NuGet dùng Central Package Management; dependency JavaScript được khóa trong `package-lock.json` của từng ứng dụng.

| Layer / concern | Dependency | Sử dụng trong code |
|---|---|---|
| API runtime | C#, .NET 8, ASP.NET Core | Controller, middleware, dependency injection, hosted service |
| Command/query dispatch | MediatR 12 | ISender, IRequest và handler trong Application |
| Validation | FluentValidation 11 | Validator và ValidationBehavior trong MediatR pipeline |
| Mapping | Mapster 7 | Ánh xạ DTO/entity tại các handler sử dụng |
| Persistence | EF Core 8, Pomelo 8, MySQL 8 | DbContext, repository, transaction, migration |
| Authentication | JWT Bearer, BCrypt.Net-Next 4 | JWT HS256, kiểm tra token và băm/kiểm tra mật khẩu |
| API metadata | Swashbuckle 6 | OpenAPI và Swagger UI trong Development |
| Web client | React 18, React Router 7, Axios 1 | Component, lazy-loaded route, HTTP client |
| Frontend toolchain | Vite 5, ESLint 8 | Dev server, asset bundling, static analysis |
| PDF/OCR | PDF.js 6, Tesseract.js 6 | PDF session, render trang, text extraction và OCR tại trình duyệt |
| Document I/O | SheetJS/xlsx, jsPDF, html2canvas | Đọc bảng tính và xuất tài liệu theo từng module |
| Map UI | Leaflet 1.9, OpenStreetMap raster tiles | Tile layer, marker, chọn vị trí giao hàng |
| UI assets | CSS, Lucide React, Inter, Noto Serif | Styling, icon và font tiếng Việt |
| Realtime | Node.js 22+, Socket.IO 4, jose 6 | HTTP relay, WebSocket/polling và xác thực JWT |
| Email | MailKit 4, SMTP, Resend API | Password-reset email, chọn transport theo cấu hình |
| External data | Photon, ExchangeRate-API, currency-api | Geocoding và tra cứu tỷ giá |
| Backend tests | xUnit 2, Moq 4, FluentAssertions 6 | Unit test và assertions |
| Integration tests | MVC Testing, EF InMemory, Testcontainers.MySql 4 | Test host và relational integration test |
| Coverage | Coverlet, ReportGenerator | Coverage collection và HTML report |
| JavaScript tests | Node.js test runner | Parser, merge logic, service và Socket.IO tests |
| Container runtime | Docker, Compose, Nginx | Multi-stage build, service orchestration, static SPA hosting |

[NuGet versions](backend/Directory.Packages.props) · [Frontend dependencies](frontend/pianobeauty-web/package.json) · [Realtime dependencies](backend/PianoBeauty.Realtime/package.json)

## Project structure và dependency

```text
backend/
├── PianoBeauty.API/                  HTTP endpoints, middleware, hosting
├── PianoBeauty.Application/          Commands, queries, handlers, DTOs, interfaces
├── PianoBeauty.Domain/               Entities và domain rules
├── PianoBeauty.Infrastructure/       EF, repositories, storage, identity, email
├── PianoBeauty.Realtime/             Node.js Socket.IO server
├── tests/                           Domain/Application/API/Infrastructure tests
├── Directory.Build.props            Target framework và MSBuild defaults
├── Directory.Packages.props         Central NuGet versions
└── PianoBeauty.sln
frontend/
├── pianobeauty-web/src/
│   ├── api/                         Axios client, session và endpoint services
│   ├── services/                    Document parsing, OCR và client-side logic
│   ├── components/                  Shared UI và module components
│   ├── pages/                       Route components
│   └── assets/                      Image/font assets
├── nginx/                           Nginx configuration template
└── Dockerfile
specs/                               Implementation-aligned specifications
adrs/                                Architecture decisions
docs/                                Integration guides và verification reports
tasks/                               Backlog và task history
compose.yaml                         Local service topology
.env.example                         Compose variable template
```

Sơ đồ sau biểu diễn `ProjectReference` của bốn project .NET.

```mermaid
flowchart TD
    API[PianoBeauty.API] --> Application[PianoBeauty.Application]
    API --> Infrastructure[PianoBeauty.Infrastructure]
    API --> Domain[PianoBeauty.Domain]
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
```

Application khai báo interface repository/service. Infrastructure cung cấp triển khai, được đăng ký qua `AddInfrastructure`. Application đăng ký handler và validator qua `AddApplicationServices`. Domain chứa entity và các helper quy tắc như `InventoryLifecycle`, `RoleCodes`.

[Application registration](backend/PianoBeauty.Application/DependencyInjection.cs) · [Infrastructure registration](backend/PianoBeauty.Infrastructure/DependencyInjection.cs)

## Request processing

```text
React route/component
  → Axios client + Authorization header
  → ASP.NET Core authentication/authorization
  → Controller → ISender.Send(command/query)
  → ValidationBehavior → Handler
  → Repository / UnitOfWork → EF Core → MySQL
  → DTO / ActionResult → JSON hoặc file response
```

API nghiệp vụ dùng prefix `/api/v1`. JSON dùng camelCase; DateTime response được chuyển sang UTC. Request body, query parameter, paging và response shape được định nghĩa theo endpoint.

Controller ánh xạ Result của handler sang HTTP status. Một số action dùng error object riêng hoặc ProblemDetails từ model validation. GlobalExceptionMiddleware ánh xạ business/concurrency conflict và duplicate key thành 409; response exception chứa `statusCode`, `message`, `detailed`, `traceId`.

[Entry point](backend/PianoBeauty.API/Program.cs) · [Controllers](backend/PianoBeauty.API/Controllers) · [API contracts](specs/api-contracts.md)

## Persistence và concurrency

| Cơ chế | Triển khai hiện tại |
|---|---|
| Instrument identity | InstrumentId, unique InventoryNumber, serial khi có, ModelId, Condition, Status và LocationId |
| Inventory ledger | InventoryTransaction ghi loại, đàn, vị trí đi/đến, reference type/ID, người thực hiện và thời gian |
| Transaction boundary | Repository hoặc UnitOfWork điều phối các thao tác ghi nhiều bản ghi theo workflow |
| Execution strategy | Các luồng transaction sử dụng EF execution strategy theo repository/UnitOfWork tương ứng |
| Optimistic concurrency | Instrument.Status được cấu hình concurrency token |
| Pessimistic locking | Các luồng như điều chỉnh kho khóa bản ghi bằng SELECT ... FOR UPDATE trong transaction |
| State validation | Handler/repository kiểm tra trạng thái và dữ liệu liên quan trước khi ghi |
| FIFO | Nhóm theo ModelId và condition đã chuẩn hóa, lọc đàn đủ điều kiện, sắp ReceivedAt ?? CreatedAt rồi InstrumentId |
| Schema evolution | EF migrations và executable migration bundle trong API image |
| File storage | File chứng từ được lưu qua storage service, Docker mount tại /app/App_Data |

Ví dụ, tạo StockAdjustment kiểm tra Pending trong transaction khóa theo đàn. Duyệt phiếu đọc lại trạng thái trước khi ghi Adjustment transaction và cập nhật Instrument. Smart arrangement tạo preview planId; apply khóa vị trí và kiểm tra lại plan trước khi ghi metadata/movement.

Các nhóm bảng đang phục vụ nghiệp vụ gồm danh mục, Instrument/InventoryTransaction, Contract/Invoice/Receiving, Outbound/Dispatch, Repair, SparePart/Lot/Issue, kiểm kê và Accounting. Kiểu dữ liệu và quan hệ cụ thể nằm trong EF configuration/migration.

[Persistence](backend/PianoBeauty.Infrastructure/Persistence) · [Domain model](specs/domains.md)

## Authentication và authorization

- `POST /api/v1/auth/login` nhận email/password, xác minh BCrypt và phát JWT HS256.
- Access token chứa subject, username, email và role. Thời hạn lấy từ `Jwt:AccessTokenMinutes`.
- API kiểm tra signature, issuer, audience, lifetime và role được hỗ trợ.
- Fallback authorization policy yêu cầu người dùng đã xác thực. AllowAnonymous và các action kiểm tra danh tính được cấu hình theo controller/handler.
- User liên kết một Role qua RoleId; permission được phân giải qua RolePermissions trong database.
- Attribute role/permission ở controller và action được kết hợp với kiểm tra trạng thái, phân công và ownership trong handler/repository.

Mã role đăng nhập được hỗ trợ gồm `BUSINESS_OWNER`, `ADMIN`, `SALE_STAFF`, `WAREHOUSE_STAFF`, `REPAIR_TECHNICIAN`. Chi tiết endpoint và permission nằm trong [user roles](specs/user-roles.md) và [API contracts](specs/api-contracts.md).

## Realtime transport

```text
API change feed
  → NotificationSocketRelay
  → HTTP request + X-Publish-Key
  → Socket.IO server
  → notifications:changed
  → Browser reloads affected data through API
```

Node server xác minh JWT qua jose, kiểm tra issuer/audience và allowed origin. Kết nối hỗ trợ WebSocket và HTTP polling. API và Node dùng cùng JWT secret và publish key theo cấu hình Compose.

[Relay](backend/PianoBeauty.API/Services/NotificationSocketRelay.cs) · [Socket.IO server](backend/PianoBeauty.Realtime/server.js)

## PDF/OCR pipeline

```text
File → PDF.js session → native text extraction
     → page review → OCR queue → Tesseract worker
     → merge results → editable draft → save document → upload original file
```

PDF.js và worker được lazy-load qua `pdfRuntime.js`. Session sở hữu loading task, callback mật khẩu và cơ chế dispose/cancel. OCR queue hỗ trợ một hoặc hai lane; kết quả được đặt theo thứ tự trang nguồn. Các module grid/table/dense xử lý bảng và ô; parser giá dùng quy tắc tiền tệ riêng.

OCR worker, WASM loader và dữ liệu ngôn ngữ được phục vụ qua `ocr-assets` cùng frontend. Bản nháp được đối chiếu/chỉnh sửa trước khi gọi API lưu. Upload file gốc sử dụng endpoint riêng sau khi tạo/lưu chứng từ.

[PDF session và queue](frontend/pianobeauty-web/src/services/pdfOcrBatchProcessor.js) · [OCR service](frontend/pianobeauty-web/src/services/pdfPageOcr.js) · [OCR specification](specs/inbound-scanned-pdf.md)

## Container topology và startup

### Prerequisites

- Git.
- Docker Engine hoặc Docker Desktop hỗ trợ Linux container.
- Docker Compose v2 hỗ trợ `--wait`.

Các lệnh dưới đây sử dụng nhánh `chore/frontend-unused`, đang chứa cấu hình Docker và giao diện được mô tả trong README.

```bash
git clone --branch chore/frontend-unused https://github.com/ThaiAnhDV/PMIMS.git
cd PMIMS
cp .env.example .env
```

Điền các giá trị trong `.env` trước khi chạy.

| Biến | Mục đích |
|---|---|
| `DB_PASSWORD` | Mật khẩu user MySQL của ứng dụng |
| `DB_ROOT_PASSWORD` | Mật khẩu root MySQL khi khởi tạo database |
| `JWT_SECRET` | Khóa ký JWT, dùng cùng giá trị cho API và realtime; tối thiểu 32 byte |
| `PUBLISH_KEY` | Khóa xác thực API với dịch vụ relay; tối thiểu 32 ký tự |
| `VITE_MAP_TILE_URL` | URL template raster tile tùy chọn, có `{z}`, `{x}`, `{y}` |
| `VITE_MAP_ATTRIBUTION` | Attribution tương ứng nhà cung cấp tile tùy chọn |

```bash
docker compose up -d --build --wait
docker compose ps
```

| Dịch vụ | Địa chỉ local |
|---|---|
| Landing page và ứng dụng | [http://localhost:8080](http://localhost:8080) |
| Đăng nhập | [http://localhost:8080/login](http://localhost:8080/login) |
| API health | [http://localhost:5080/health](http://localhost:5080/health) |
| Swagger | [http://localhost:5080/swagger](http://localhost:5080/swagger) |
| Realtime health | [http://localhost:5001/health](http://localhost:5001/health) |

| Service | Image / build context | Startup và health |
|---|---|---|
| db | mysql:8.0 | Kiểm tra kết nối bằng SELECT 1 |
| api | backend/Dockerfile | Chờ db healthy, chạy efbundle, khởi động API, probe /health |
| realtime | backend/PianoBeauty.Realtime/Dockerfile | Khởi động Node server, probe /health |
| web | frontend/Dockerfile | Chờ api/realtime healthy, chạy Nginx, probe /health |

MySQL dùng volume `mysql-data`; file chứng từ dùng volume `uploaded-files`. Database mới được tạo schema; tài khoản và dữ liệu nghiệp vụ cần được chuẩn bị theo môi trường triển khai.

Compose hiện dùng `Development` cho API, bind các cổng truy cập vào loopback và nhúng URL localhost khi build frontend. Cấu hình domain, HTTPS, origin và URL API/realtime cần được điều chỉnh khi triển khai trên máy chủ khác.

Các lệnh vận hành thường dùng từ thư mục gốc.

```bash
docker compose logs --tail=100 api web realtime
docker compose stop
docker compose up -d --wait
```

## Build và test

Để chạy công cụ ngoài Docker, cần .NET 8 SDK và Node.js từ 22.15 trở lên. Các bộ integration test dùng MySQL Testcontainers cần Docker daemon hoạt động.

### Backend

Chạy từ thư mục gốc repository.

```bash
dotnet restore backend/PianoBeauty.sln
dotnet build backend/PianoBeauty.sln --configuration Release --no-restore -m:1
dotnet test backend/PianoBeauty.sln --configuration Release --no-restore -m:1
```

Với Docker Desktop trên Windows, nếu Testcontainers chưa nhận đúng daemon, đặt `DOCKER_HOST` trong PowerShell trước khi chạy test.

```powershell
$env:DOCKER_HOST = 'npipe://./pipe/dockerDesktopLinuxEngine'
```

Các project test bao phủ Domain, Application, Infrastructure và API. Test API dùng cả WebApplicationFactory/EF InMemory cho các tình huống phù hợp và MySQL container cho các kiểm tra cần relational provider. Có thể thu thập coverage bằng collector đã cấu hình.

```bash
dotnet test backend/PianoBeauty.sln --collect:"XPlat Code Coverage" --settings backend/tests/coverage.runsettings -m:1
```

### Frontend

Chạy trong thư mục `frontend/pianobeauty-web`.

```bash
npm ci
node --test
npm run lint
npm run build
npm run dev
```

Vite dev server sử dụng proxy `/api` tới `http://localhost:5000`; Axios có cấu hình base URL theo `VITE_API_BASE_URL`. Khi dùng API Docker ở cổng 5080, đặt `VITE_API_BASE_URL=http://localhost:5080` trong `.env.local` của frontend. `VITE_SOCKET_IO_URL` và `VITE_SOCKET_IO_PATH` điều khiển kết nối realtime.

### Realtime

Chạy trong thư mục `backend/PianoBeauty.Realtime`.

```bash
npm ci
npm test
```

Để khởi động dịch vụ bằng `npm start`, cung cấp `JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE`, `SOCKET_IO_PUBLISH_KEY`, `SOCKET_IO_ALLOWED_ORIGINS` và cổng khi cần. Compose đã nối các giá trị tương ứng cho môi trường local.

## Configuration

Backend đọc cấu hình qua ASP.NET Core configuration. Các biến môi trường dùng dấu `__` để biểu diễn cấu trúc lồng nhau.

| Component | Cấu hình |
|---|---|
| API persistence | ConnectionStrings__DefaultConnection |
| API JWT | Jwt__Secret, Jwt__Issuer, Jwt__Audience, Jwt__AccessTokenMinutes |
| API relay | Realtime__ServerUrl, Realtime__PublishKey, Realtime__AutoStart |
| API email | Smtp__Host, Smtp__Port, Smtp__Username, Smtp__Password, Smtp__FromEmail, Smtp__FrontendBaseUrl, Smtp__ResendApiKey |
| API geocoding | Geocoding__BaseUrl |
| Node relay | JWT_SECRET, JWT_ISSUER, JWT_AUDIENCE, SOCKET_IO_PUBLISH_KEY, SOCKET_IO_ALLOWED_ORIGINS, PORT |
| Frontend build | VITE_API_BASE_URL, VITE_SOCKET_IO_URL, VITE_SOCKET_IO_PATH, VITE_MAP_TILE_URL, VITE_MAP_ATTRIBUTION |

Khi chạy API trực tiếp, có thể dùng user-secrets theo [SETUP_GUIDE](SETUP_GUIDE.md).

Email dùng cấu hình `Smtp` gồm host, port, thông tin tài khoản, địa chỉ gửi và URL frontend. Khi có `Smtp__ResendApiKey`, service chọn Resend API; nếu dùng SMTP, cung cấp host và các thông tin tương ứng. Địa chỉ gửi được cấu hình qua `Smtp__FromEmail`. File `.env` gốc phục vụ nội suy Compose; các biến bổ sung cần được truyền vào container qua cấu hình Compose tương ứng.

Bản đồ giao hàng dùng OpenStreetMap raster tiles mặc định và có attribution. Có thể thay nhà cung cấp qua `VITE_MAP_TILE_URL`, `VITE_MAP_ATTRIBUTION` rồi build lại web. Các biến Vite được nhúng tại thời điểm build. Khi tile không tải được, giao diện vẫn hỗ trợ nhập địa chỉ thủ công và dùng tọa độ đã lưu. Chính sách nhà cung cấp cần được áp dụng theo [OSM tile usage policy](https://operations.osmfoundation.org/policies/tiles/).

## Reference documentation

| Tài liệu | Nội dung |
|---|---|
| [Product vision](specs/product-vision.md) | Mục tiêu và phạm vi hiện hành |
| [Features](specs/features.md) | Chức năng và các luồng nghiệp vụ |
| [Domains](specs/domains.md) | Entity, trạng thái và quy tắc dữ liệu |
| [API contracts](specs/api-contracts.md) | Endpoint, phân quyền và schema request |
| [User roles](specs/user-roles.md) | Vai trò, permission và xác thực |
| [ADRs](adrs/README.md) | Các quyết định kiến trúc đã ghi nhận |
| [Hướng dẫn thiết lập](SETUP_GUIDE.md) | Cấu hình phát triển trực tiếp trên máy |
| [Báo cáo kiểm tra](docs/reports) | Kết quả và phạm vi xác minh của từng lượt kiểm tra |
