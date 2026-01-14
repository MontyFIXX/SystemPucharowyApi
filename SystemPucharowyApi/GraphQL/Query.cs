using HotChocolate.Authorization;
using System.Security.Claims;
using SystemPucharowyApi.Data;
using SystemPucharowyApi.Models;

namespace SystemPucharowyApi.GraphQL;

public class Query
{
    [UseProjection]
    [UseFiltering]
    [UseSorting]
    public IQueryable<Tournament> GetTournaments([Service] AppDbContext context) => context.Tournaments;

    [Authorize]
    [UseProjection]
    [UseFiltering]
    public IQueryable<Match> GetMyMatches([Service] AppDbContext context, [GlobalState("currentUser")] ClaimsPrincipal user)
    {
        var userId = int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

        return context.Matches
            .Where(m => m.Player1Id == userId || m.Player2Id == userId);
    }

    [UseProjection]
    [UseFiltering]
    public IQueryable<Match> GetMatchesForRound(int bracketId, int round, [Service] AppDbContext context)
    {
        return context.Matches.Where(m => m.BracketId == bracketId && m.Round == round);
    }
}