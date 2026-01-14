using HotChocolate.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using SystemPucharowyApi.Data;
using SystemPucharowyApi.Models;
using SystemPucharowyApi.GraphQL.Auth;

namespace SystemPucharowyApi.GraphQL;

public class Mutation
{

    public async Task<AuthPayload> Register(RegisterInput input, [Service] AppDbContext context)
    {
        if (await context.Users.AnyAsync(u => u.Email == input.Email))
            throw new GraphQLException("Email already taken");

        var user = new User
        {
            Email = input.Email,
            FirstName = input.FirstName,
            LastName = input.LastName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(input.Password)
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        return new AuthPayload(GenerateToken(user), user);
    }

    public async Task<AuthPayload> Login(LoginInput input, [Service] AppDbContext context)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Email == input.Email);

        if (user == null || !BCrypt.Net.BCrypt.Verify(input.Password, user.PasswordHash))
            throw new GraphQLException("Invalid email or password");

        return new AuthPayload(GenerateToken(user), user);
    }


    [Authorize]
    public async Task<Tournament> CreateTournament(string name, DateTime startDate, [Service] AppDbContext context)
    {
        var t = new Tournament { Name = name, StartDate = startDate };
        context.Tournaments.Add(t);
        await context.SaveChangesAsync();
        return t;
    }

    [Authorize]
    public async Task<Tournament> AddParticipant(int tournamentId, [Service] AppDbContext context, [GlobalState("currentUser")] ClaimsPrincipal claims)
    {
        var userId = int.Parse(claims.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var tournament = await context.Tournaments.Include(t => t.Participants).FirstOrDefaultAsync(t => t.Id == tournamentId);
        var user = await context.Users.FindAsync(userId);

        if (tournament == null) throw new GraphQLException("Tournament not found");
        if (tournament.Participants.Any(p => p.Id == userId)) throw new GraphQLException("User already joined");

        tournament.Participants.Add(user!);
        await context.SaveChangesAsync();

        return tournament;
    }

    [Authorize]
    public async Task<Bracket> StartTournament(int tournamentId, [Service] AppDbContext context)
    {
        var tournament = await context.Tournaments
            .Include(t => t.Participants)
            .Include(t => t.Bracket)
            .FirstOrDefaultAsync(t => t.Id == tournamentId);

        if (tournament == null) throw new GraphQLException("Not found");
        if (tournament.Participants.Count < 2) throw new GraphQLException("Need at least 2 players");

        tournament.Status = "Started";

        var bracket = new Bracket { Tournament = tournament };
        context.Brackets.Add(bracket);

        var participants = tournament.Participants.ToList();
        for (int i = 0; i < participants.Count; i += 2)
        {
            if (i + 1 < participants.Count)
            {
                bracket.Matches.Add(new Match
                {
                    Round = 1,
                    Player1 = participants[i],
                    Player2 = participants[i + 1],
                    Bracket = bracket
                });
            }
        }

        await context.SaveChangesAsync();
        return bracket;
    }

    [Authorize]
    public async Task<Tournament> FinishTournament(int tournamentId, [Service] AppDbContext context)
    {
        var tournament = await context.Tournaments.FindAsync(tournamentId);
        if (tournament == null) throw new GraphQLException("Not found");
        tournament.Status = "Finished";
        await context.SaveChangesAsync();
        return tournament;
    }

    [Authorize]
    public async Task<Match> PlayMatch(int matchId, int winnerId, [Service] AppDbContext context)
    {
        var match = await context.Matches.FindAsync(matchId);
        if (match == null) throw new GraphQLException("Match not found");

        if (match.Player1Id != winnerId && match.Player2Id != winnerId)
            throw new GraphQLException("User is not part of this match");

        match.WinnerId = winnerId;


        await context.SaveChangesAsync();
        return match;
    }

    private string GenerateToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("Jakistestowykluczboniewiemcowpisac!@#"));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()) };

        var token = new JwtSecurityToken(
            issuer: "TournamentApp",
            audience: "TournamentUsers",
            claims: claims,
            expires: DateTime.Now.AddDays(1),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}