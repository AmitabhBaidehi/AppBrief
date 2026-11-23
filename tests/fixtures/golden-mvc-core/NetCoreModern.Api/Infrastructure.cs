namespace NetCoreModern.Api;
public interface ITokenService { }
public class TokenService : ITokenService { }
public interface IEmailSender { }
public class EmailSender : IEmailSender { }
public interface ICacheManager { }
public class CacheManager : ICacheManager { }
public class AppDbContext { }
public class CustomAuditMiddleware { public CustomAuditMiddleware(RequestDelegate next) {} public async Task InvokeAsync(HttpContext context) {} }
