using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Auth;

/// <summary>Dang ky, dang nhap, ho so ca nhan, doi mat khau (AU-01, 02, 03, 05).</summary>
public class AccountService
{
    private static string? s_dummyHash;

    private readonly IAppDbContext _db;
    private readonly IPasswordService _passwords;
    private readonly ITokenService _tokens;
    private readonly TimeProvider _time;

    public AccountService(IAppDbContext db, IPasswordService passwords, ITokenService tokens, TimeProvider time)
    {
        _db = db;
        _passwords = passwords;
        _tokens = tokens;
        _time = time;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public async Task<UserDto> RegisterAsync(RegisterRequest req, CancellationToken ct)
    {
        // Vai tro do SERVER quyet dinh tu AccountType (D03, D24); Admin khong bao gio tao duoc o day.
        var isWorker = req.AccountType == AccountType.Worker;
        var email = NormalizeEmail(req.Email);

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw EmailExists();

        var now = _time.GetUtcNow().UtcDateTime;
        var user = new User
        {
            Role = isWorker ? UserRole.Worker : UserRole.Customer,
            FullName = req.FullName.Trim(),
            Email = email,
            Phone = req.Phone.Trim(),
            PasswordHash = _passwords.Hash(req.Password),
            CreatedAt = now,
            UpdatedAt = now
        };

        // User + WorkerProfile duoc luu trong cung mot SaveChanges (mot transaction): hoac co ca hai, hoac khong co gi (AU-4).
        if (isWorker)
        {
            user.WorkerProfile = new WorkerProfile
            {
                ApprovalStatus = WorkerApprovalStatus.Pending,
                CreatedAt = now,
                UpdatedAt = now
            };
        }

        _db.Users.Add(user);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Hai request dang ky cung email cung luc: pre-check ben tren co the cung qua, unique index se chan request thu hai.
            if (await _db.Users.AsNoTracking().AnyAsync(u => u.Email == email, ct))
                throw EmailExists();
            throw;
        }

        return UserDto.From(user);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest req, CancellationToken ct)
    {
        var email = NormalizeEmail(req.Email);
        var user = await _db.Users.Include(u => u.WorkerProfile)
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null)
        {
            // Van bam/so sanh mot lan de thoi gian phan hoi khong lo email co ton tai hay khong.
            _passwords.Verify(s_dummyHash ??= _passwords.Hash(Guid.NewGuid().ToString("N")), req.Password);
            throw InvalidCredentials();
        }

        if (!_passwords.Verify(user.PasswordHash, req.Password))
            throw InvalidCredentials();

        // Chi bao "tai khoan bi khoa" sau khi mat khau dung, de khong lo thong tin tai khoan (D23).
        if (!user.IsActive)
            throw AppException.Forbidden("AUTH_ACCOUNT_DISABLED", "Tài khoản đã bị khoá. Vui lòng liên hệ quản trị viên.");

        var (token, expires) = _tokens.CreateToken(user);
        return new LoginResponse { AccessToken = token, ExpiresAtUtc = expires, User = UserDto.From(user) };
    }

    public async Task<UserDto> GetMeAsync(int userId, CancellationToken ct)
    {
        var user = await _db.Users.AsNoTracking().Include(u => u.WorkerProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw AppException.NotFound("Không tìm thấy tài khoản.");
        return UserDto.From(user);
    }

    public async Task<UserDto> UpdateProfileAsync(int userId, UpdateProfileRequest req, CancellationToken ct)
    {
        var user = await _db.Users.Include(u => u.WorkerProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw AppException.NotFound("Không tìm thấy tài khoản.");

        user.FullName = req.FullName.Trim();
        user.Phone = req.Phone.Trim();
        user.Address = string.IsNullOrWhiteSpace(req.Address) ? null : req.Address.Trim();
        user.UpdatedAt = _time.GetUtcNow().UtcDateTime;

        await _db.SaveChangesAsync(ct);
        return UserDto.From(user);
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordRequest req, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw AppException.NotFound("Không tìm thấy tài khoản.");

        if (!_passwords.Verify(user.PasswordHash, req.CurrentPassword))
            throw AppException.BadRequest("AUTH_WRONG_PASSWORD", "Mật khẩu hiện tại không đúng.");

        if (req.NewPassword == req.CurrentPassword)
            throw AppException.BadRequest("VALIDATION_FAILED", "Mật khẩu mới phải khác mật khẩu hiện tại.");

        user.PasswordHash = _passwords.Hash(req.NewPassword);
        user.UpdatedAt = _time.GetUtcNow().UtcDateTime;
        await _db.SaveChangesAsync(ct);
    }

    private static AppException EmailExists() =>
        AppException.Conflict("AUTH_EMAIL_EXISTS", "Email này đã được đăng ký.");

    private static AppException InvalidCredentials() =>
        AppException.Unauthorized("AUTH_INVALID_CREDENTIALS", "Email hoặc mật khẩu không đúng.");
}
