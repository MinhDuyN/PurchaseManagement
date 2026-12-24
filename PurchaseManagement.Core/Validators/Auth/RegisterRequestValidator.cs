using FluentValidation;
using PurchaseManagement.Shared.DTOs.Auth;

namespace PurchaseManagement.Core.Validators.Auth;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty()
            .MaximumLength(100)
            .WithMessage("Họ tên là bắt buộc và không quá 100 ký tự. / Full name is required and must not exceed 100 characters.")
            .WithErrorCode("USER_FULL_NAME_INVALID");

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(150)
            .WithMessage("Email không hợp lệ. / Email is invalid.")
            .WithErrorCode("USER_EMAIL_INVALID");

        // BCrypt chỉ dùng 72 byte đầu của mật khẩu.
        RuleFor(x => x.Password)
            .Must(p => p is { Length: >= 8 } && System.Text.Encoding.UTF8.GetByteCount(p) <= 72)
            .WithMessage("Mật khẩu phải có ít nhất 8 ký tự và không quá 72 byte. / Password must have at least 8 characters and at most 72 bytes.")
            .WithErrorCode("USER_PASSWORD_INVALID");

        RuleFor(x => x.RoleId)
            .GreaterThan(0)
            .WithMessage("Vai trò không hợp lệ. / Role is invalid.")
            .WithErrorCode("USER_ROLE_INVALID");
    }
}
