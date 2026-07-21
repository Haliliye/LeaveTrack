using MediatR;

namespace LeaveTrack.Application.Auth.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : IRequest<LoginResult>;

public sealed record LoginResult(string Token, Guid EmployeeId, string FullName, string Role, string? Department);
