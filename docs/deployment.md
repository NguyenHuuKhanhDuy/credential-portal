# Triển khai

Tài liệu cho môi trường thật. Dev hằng ngày xem [README](../README.md).

## Thành phần
| Thành phần | Image | Ghi chú |
|---|---|---|
| `Portal.Api` | `backend/Dockerfile` | ASP.NET Core 10, cổng 8080. Hangfire server chạy **trong** API. |
| Frontend | `frontend/Dockerfile` | nginx phục vụ SPA + proxy `/api`, `/auth`, `/me`, `/system`, `/files`, `/hubs` (WebSocket) tới API (cùng origin). |
| PostgreSQL 17 | | Dữ liệu + Hangfire storage. |
| Redis 7 | | Cache quyền. Mất Redis chỉ chậm hơn (đọc DB), không lỗi; `/health` báo *Degraded*. |

`deploy/docker-compose.example.yml` là mẫu ghép đủ bộ, chưa chạy tự động ở đâu cả.

## Bí mật (chỉ qua biến môi trường)
| Biến | Ý nghĩa |
|---|---|
| `Jwt__Key` | Khoá ký access token, ≥ 32 byte ngẫu nhiên. **Thiếu thì API không khởi động.** |
| `Encryption__Key` | Khoá mã hoá (link đặt lại mật khẩu), ≥ 32 byte ngẫu nhiên, mọi instance dùng chung. **Thiếu thì API không khởi động.** Đổi khoá thì link đang chờ hết dùng được. |
| `ConnectionStrings__Default` | Chuỗi nối PostgreSQL. |
| `Seed__AdminEmail`, `Seed__AdminPassword` | Quản trị viên đầu tiên, chỉ dùng ở lần khởi động đầu (khi chưa có người dùng). Đổi mật khẩu và bật 2FA ngay sau đó, rồi bỏ biến này. |
| `Redis__ConnectionString` | Mặc định `localhost:6390`; đặt theo hạ tầng thật. |
| `App__FrontendBaseUrl`, `Cors__AllowedOrigins__0` | URL công khai của site (dùng trong email mời/đặt lại và CORS). |

Không bí mật nào được đưa vào image, `appsettings.json` hay git.

## Migration và seed
- API tự chạy migration khi khởi động (`Database__MigrateOnStartup=true`, mặc định). Muốn tự kiểm soát: đặt `false` và chạy
  `dotnet ef database update -p backend/Portal.Infrastructure -s backend/Portal.Infrastructure` với `ConnectionStrings__Default`.
- Menu, quyền, nhãn và mẫu thông báo/email nằm sẵn trong database do migration chèn; khi khởi động API chỉ nạp chúng vào bộ nhớ, không tự đồng bộ theo code.
- Seeder idempotent: tạo vai trò hệ thống, cấp đủ quyền cho Quản trị viên, tạo quản trị viên đầu tiên (nếu chưa có).
  Chạy lại mỗi lần khởi động là an toàn.
- Nhiều bản API chạy song song: migration chạy ở mỗi bản, nên triển khai lần lượt (rolling) hoặc đặt `MigrateOnStartup=false` cho các bản còn lại.

## Reverse proxy / TLS
- Đặt TLS phía trước container `web` và bật HSTS ở đó (mẫu nằm trong `frontend/deploy/nginx.conf.template`).
- Cookie refresh là `HttpOnly; Secure; SameSite=Strict; Path=/auth`: SPA và API **phải cùng origin**. Nếu buộc phải khác site: `Auth__CrossSite=true`
  (cookie `SameSite=None`), API khi đó bắt buộc header `X-Requested-With` và kiểm tra `Origin` nằm trong `Cors:AllowedOrigins`.
- Đặt `Proxy__TrustForwardedHeaders=true` **chỉ** khi API nằm sau proxy tin cậy (nginx mẫu đã gửi `X-Forwarded-For/Proto`); nếu không, IP ghi audit và giới hạn tốc độ sẽ là IP của proxy.
- Swagger/Scalar tắt mặc định (`Swagger__Enabled=false`). Chỉ bật ở máy dev để xuất `openapi.json`.
- Có proxy TLS đứng trước container web: đặt `TRUSTED_PROXY` (IP hoặc CIDR của proxy đó) để API nhận đúng IP người dùng; proxy phải gửi `X-Forwarded-For` và `X-Forwarded-Proto`. Không đặt thì mọi người dùng chung IP của proxy.
- Kiểm tra sức khoẻ: `GET /health` (Unhealthy khi mất database, Degraded khi Redis lỗi).

## Quan sát (log, trace)
- Log JSON ra stdout (Serilog), mỗi dòng có `TraceId` và `UserId`; `traceId` cũng có trong mọi phản hồi lỗi để đối chiếu với "Mã sự cố" người dùng thấy.
- OpenTelemetry (ASP.NET Core, HttpClient, EF Core/Npgsql): đặt `Otel__Endpoint` tới OTLP collector (ví dụ `http://otel-collector:4317`). Để trống thì không xuất trace.
- Mức log chi tiết request (đã che mật khẩu/token/mã) chỉ có ở `Serilog__MinimumLevel__Default=Debug`.

## Email
Mặc định `Email:Provider = Logging`: chỉ ghi log, không gửi. `Email__LogLinks=true` ghi cả liên kết mời/đặt lại vào log — **chỉ dùng ở dev/test**.
Đổi nhà cung cấp chỉ cần sửa cấu hình (không đổi code):

| `Email__Provider` | Khoá bắt buộc |
|---|---|
| `Resend` | `Email__Resend__ApiKey` |
| `SendGrid` | `Email__SendGrid__ApiKey` |
| `Brevo` | `Email__Brevo__ApiKey` |
| `Postmark` | `Email__Postmark__ApiKey` (server token) |
| `Mailgun` | `Email__Mailgun__ApiKey`, `Email__Mailgun__Domain` (vùng EU: `Email__Mailgun__BaseUrl=https://api.eu.mailgun.net`) |
| `Smtp` | `Email__Smtp__Host` (+ `Port`, `Encryption` = `starttls`/`ssl`, `Username`, `Password`) |

Dùng chung: `Email__From` (địa chỉ gửi đã xác minh tại nhà cung cấp) và `Email__FromName`. Khoá API/mật khẩu đặt bằng biến môi trường, không để trong file.
Thiếu khoá của nhà cung cấp đã chọn thì API không khởi động (báo rõ khoá nào thiếu). Nhà cung cấp từ chối hoặc lỗi mạng thì job tự thử lại 5 lần.
Thêm nhà cung cấp mới: tạo lớp kế thừa `EmailSenderBase` (hoặc `HttpEmailSender`) trong `Portal.Infrastructure/Email/Providers/`, thêm giá trị vào `EmailProvider` và đăng ký trong `EmailProviderRegistration`.

## Lưu file (ảnh đại diện, logo)

Chọn bằng `Storage__Provider` (mặc định `Local`). Khoá bí mật chỉ đặt qua biến môi trường; thiếu khoá thì API không khởi động. File luôn được tải qua API (`/files/...`), nên bucket/container để riêng tư. Đường dẫn file là tên ngẫu nhiên và không cần đăng nhập để xem.

| `Storage__Provider` | Cấu hình |
|---|---|
| `Local` | `Storage__Local__Path` (mặc định `App_Data/files`). Gắn volume để giữ file; chạy nhiều instance thì dùng volume chung hoặc dịch vụ cloud. |
| `S3` | `Storage__S3__Bucket`, `Storage__S3__Region`, `Storage__S3__AccessKey`, `Storage__S3__SecretKey` (bỏ trống cả hai khoá để dùng IAM role). |
| `S3` (Cloudflare R2) | Thêm `Storage__S3__ServiceUrl=https://<account>.r2.cloudflarestorage.com`, `Storage__S3__Region=auto`. |
| `S3` (MinIO) | `Storage__S3__ServiceUrl=http://minio:9000`, `Storage__S3__ForcePathStyle=true`. |
| `AzureBlob` | `Storage__Azure__ConnectionString`, `Storage__Azure__Container` (container phải tạo sẵn). |

Đổi provider không tự chuyển file cũ: chép các thư mục `avatars/`, `logos/` sang nơi mới.

## Module Credentials

| Biến | Ý nghĩa |
|---|---|
| `Credentials__SecretStore` | `AzureKeyVault` hoặc `Database`. `Database` chỉ cho dev: môi trường Production **không khởi động** với giá trị này. |
| `Credentials__KeyVaultUri` | Địa chỉ https của vault. API đăng nhập bằng `DefaultAzureCredential` (managed identity, hoặc `AZURE_TENANT_ID`/`AZURE_CLIENT_ID`/`AZURE_CLIENT_SECRET`). Cần quyền get, set, delete secret. |
| `Credentials__FileContainer` | Bucket/container/thư mục riêng cho file đối tác gửi (file được mã hoá trước khi lưu). Để trống thì dùng chung nơi của `Storage`. |
| `App__PublicBaseUrl` | Địa chỉ dùng để tạo link `/c/...` gửi đối tác. Để trống thì dùng `App__FrontendBaseUrl`. |
| `RateLimiting__PublicPerMinute`, `RateLimiting__PublicPerLinkPerMinute` | Giới hạn trang công khai theo IP (60) và theo link (30) mỗi phút. |

- Khoá `Encryption__Key` còn ký token của link và mã hoá file: **đổi khoá làm mọi link đã gửi và file đã nhận không dùng được.**
- Key Vault bật soft delete nên secret đã xoá vẫn khôi phục được trong thời gian giữ của vault (7–90 ngày). Muốn mất hẳn sớm hơn thì chỉnh ở vault.
- Trang `/c/...` và `/api/public/...` mở cho người ngoài. nginx mẫu che token trong access log; proxy/CDN phía trước cũng cần che `/c/*`.
- Dùng tên miền riêng cho đối tác: trỏ về cùng container `web`, chỉ cho qua `/c/`, `/assets/`, `/api/public/`, rồi đặt `App__PublicBaseUrl`.
- Mã xác nhận gửi qua email: cần cấu hình nhà cung cấp email thật (mục Email).

## Danh sách kiểm tra trước khi mở ra ngoài
- [ ] `Credentials__SecretStore=AzureKeyVault`, `Email__Provider` không còn là `Logging`.
- [ ] `Jwt__Key`, `Encryption__Key`, mật khẩu DB, mật khẩu admin đã sinh ngẫu nhiên và nằm trong kho bí mật.
- [ ] TLS + HSTS ở lớp ngoài cùng; `Proxy__TrustForwardedHeaders` đúng với kiến trúc.
- [ ] `Cors__AllowedOrigins` chỉ gồm URL công khai của site.
- [ ] Đã đăng nhập bằng quản trị viên đầu tiên, đổi mật khẩu, bật 2FA, bỏ `Seed__AdminPassword`.
- [ ] `Email__LogLinks=false`, `Swagger__Enabled=false`.
