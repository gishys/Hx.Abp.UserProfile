# UserProfile.Host 用户资料 Host 项目

## 项目说明

这是 UserProfile 模块的 Host 项目，用于运行和测试用户头像上传和管理功能。

## 功能特性

- 用户头像上传
- 用户头像获取
- 用户头像删除
- 头像文件访问（通过 HTTP API）

## 配置说明

### 1. Blob 存储配置

在 `appsettings.json` 中配置头像存储路径：

```json
{
  "BlobStoring": {
    "Avatars": {
      "BasePath": "D:\\Storage\\Avatars"
    }
  }
}
```

**注意**：请确保配置的路径存在，或者有创建目录的权限。如果路径不存在，系统会自动创建。

### 2. 数据库连接字符串

在 `appsettings.json` 中配置数据库连接：

```json
{
  "ConnectionStrings": {
    "Default": "Server=localhost;Database=UserProfileDb;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

## 运行项目

1. 确保已安装 .NET 8.0 SDK
2. 配置数据库连接字符串
3. 运行以下命令：

```bash
cd src/UserProfile.Host
dotnet run
```

或者使用 Visual Studio / Rider 直接运行项目。

## API 端点

项目启动后，可以通过以下端点访问 API：

- Swagger UI: `https://localhost:44300/swagger`
- 上传头像: `POST /api/user-profile/users/{userId}/avatar`
- 获取用户资料: `GET /api/user-profile/users/{userId}`
- 删除头像: `DELETE /api/user-profile/users/{userId}/avatar`
- 获取头像文件: `GET /api/user-profile/avatars/{blobName}`

## 关于头像链接访问配置

**重要说明**：本项目已经通过 HTTP API 层实现了头像文件的访问功能，这是 ABP vNext 的最佳实践：

1. **通过 Controller 提供文件访问**：`UserProfileController.GetAvatarAsync` 方法已经实现了头像文件的访问
2. **安全性更好**：可以通过授权策略控制访问权限
3. **灵活性更高**：可以添加缓存、CDN 等中间层
4. **无需静态文件中间件**：不需要配置额外的静态文件服务

头像访问端点：`GET /api/user-profile/avatars/{blobName}`，该端点已标记为 `[AllowAnonymous]`，允许匿名访问。

## 依赖模块

- `UserProfileHttpApiModule` - HTTP API 模块
- `AbpIdentityHttpApiModule` - ABP 身份认证模块
- `AbpBlobStoringModule` - ABP Blob 存储模块

