using SystemPucharowyApi.Models;

namespace SystemPucharowyApi.GraphQL.Auth;

public record AuthPayload(string Token, User User);

public record LoginInput(string Email, string Password);

public record RegisterInput(string Email, string Password, string FirstName, string LastName);