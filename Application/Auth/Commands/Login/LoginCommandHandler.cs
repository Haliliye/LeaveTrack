using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.Auth.Commands.Login;

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResult>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public LoginCommandHandler(
        IEmployeeRepository employeeRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _employeeRepository = employeeRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<LoginResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByEmailAsync(request.Email, cancellationToken);

        // Deliberately identical error for "no such email" and "wrong
        // password" — distinguishing them lets an attacker enumerate
        // which emails have accounts.
        if (employee is null || !_passwordHasher.Verify(request.Password, employee.PasswordHash))
            throw new InvalidCredentialsException();

        var token = _jwtTokenGenerator.GenerateToken(employee);

        return new LoginResult(token, employee.Id, employee.FullName, employee.Role.ToString(), employee.Department);
    }
}
