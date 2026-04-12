using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.Models;

var candidateRoots = new[]
{
    Directory.GetCurrentDirectory(),
    Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..")),
    Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."))
};

var databasePath = candidateRoots
    .Select(root => Path.Combine(root, "SchedLex_Test", "schedlex.db"))
    .FirstOrDefault(File.Exists);

if (databasePath is null)
{
    throw new FileNotFoundException("Could not locate schedlex.db under the current workspace.");
}

var requestedEmails = new[]
{
    "datavoryan@mail.ru",
    "ognakan@mail.ru",
    "dataxazyan@mail.ru",
    "pashtpanyan@mail.ru",
    "pashtpan2@mail.ru",
    "pashtpan3@mail.ru"
};

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlite($"Data Source={databasePath}")
    .Options;

await using var dbContext = new AppDbContext(options);

var users = await dbContext.Users
    .Where(x => requestedEmails.Contains(x.Email) && x.IsActive)
    .OrderBy(x => x.Email)
    .ToListAsync();

var foundEmails = users.Select(x => x.Email).ToHashSet(StringComparer.OrdinalIgnoreCase);
var missingEmails = requestedEmails.Where(email => !foundEmails.Contains(email)).ToList();

foreach (var user in users)
{
    if (user.ParticipantId is not null || user.Role is UserRole.Admin or UserRole.Assistant)
    {
        continue;
    }

    var participantRole = user.Role switch
    {
        UserRole.Judge => ParticipantRole.Judge,
        UserRole.Prosecutor => ParticipantRole.Prosecutor,
        UserRole.Defender => ParticipantRole.Defender,
        _ => (ParticipantRole?)null
    };

    if (participantRole is null)
    {
        continue;
    }

    var participant = await dbContext.Participants
        .Where(x => x.Role == participantRole.Value && x.FullName == user.FullName)
        .OrderBy(x => x.Id)
        .FirstOrDefaultAsync();

    if (participant is null)
    {
        participant = new Participant
        {
            FullName = user.FullName,
            Role = participantRole.Value
        };

        dbContext.Participants.Add(participant);
        await dbContext.SaveChangesAsync();
    }

    user.ParticipantId = participant.Id;
}

await dbContext.SaveChangesAsync();

var foundUsers = users
    .Where(x => x.ParticipantId is not null)
    .ToDictionary(x => x.Email, x => x);

var rangeStart = new DateTime(2026, 4, 12, 0, 0, 0);
var rangeEndExclusive = new DateTime(2026, 4, 15, 0, 0, 0);

var existingBlocks = await dbContext.AvailabilityBlocks
    .Where(x => foundUsers.Values.Select(user => user.Id).Contains(x.UserId) &&
                x.StartTime < rangeEndExclusive &&
                x.EndTime >= rangeStart)
    .ToListAsync();

dbContext.AvailabilityBlocks.RemoveRange(existingBlocks);

var templates = new Dictionary<string, (DateTime Start, DateTime End, string Reason)[]>
{
    ["datavoryan@mail.ru"] =
    [
        (new DateTime(2026, 4, 12, 9, 0, 0), new DateTime(2026, 4, 12, 10, 30, 0), "Calendar review"),
        (new DateTime(2026, 4, 13, 13, 0, 0), new DateTime(2026, 4, 13, 14, 30, 0), "Case file prep"),
        (new DateTime(2026, 4, 14, 11, 15, 0), new DateTime(2026, 4, 14, 12, 45, 0), "Bench conference")
    ],
    ["dataxazyan@mail.ru"] =
    [
        (new DateTime(2026, 4, 12, 10, 0, 0), new DateTime(2026, 4, 12, 11, 0, 0), "Witness briefing"),
        (new DateTime(2026, 4, 13, 15, 0, 0), new DateTime(2026, 4, 13, 16, 30, 0), "Evidence review"),
        (new DateTime(2026, 4, 14, 9, 30, 0), new DateTime(2026, 4, 14, 10, 30, 0), "Motion drafting")
    ],
    ["pashtpanyan@mail.ru"] =
    [
        (new DateTime(2026, 4, 12, 11, 0, 0), new DateTime(2026, 4, 12, 12, 30, 0), "Client meeting"),
        (new DateTime(2026, 4, 13, 9, 15, 0), new DateTime(2026, 4, 13, 10, 15, 0), "Discovery review"),
        (new DateTime(2026, 4, 14, 14, 0, 0), new DateTime(2026, 4, 14, 15, 30, 0), "Hearing prep")
    ],
    ["pashtpan2@mail.ru"] =
    [
        (new DateTime(2026, 4, 12, 14, 15, 0), new DateTime(2026, 4, 12, 15, 15, 0), "Document review"),
        (new DateTime(2026, 4, 13, 11, 30, 0), new DateTime(2026, 4, 13, 13, 0, 0), "Strategy session"),
        (new DateTime(2026, 4, 14, 16, 0, 0), new DateTime(2026, 4, 14, 17, 0, 0), "Client call")
    ],
    ["pashtpan3@mail.ru"] =
    [
        (new DateTime(2026, 4, 12, 16, 0, 0), new DateTime(2026, 4, 12, 17, 0, 0), "Evidence check"),
        (new DateTime(2026, 4, 13, 10, 45, 0), new DateTime(2026, 4, 13, 12, 15, 0), "Case notes"),
        (new DateTime(2026, 4, 14, 13, 15, 0), new DateTime(2026, 4, 14, 14, 15, 0), "Client prep")
    ]
};

var insertedBlocks = new List<(string Email, DateTime Start, DateTime End, string Reason)>();

foreach (var (email, slots) in templates)
{
    if (!foundUsers.TryGetValue(email, out var user) || user.ParticipantId is null)
    {
        continue;
    }

    foreach (var slot in slots)
    {
        dbContext.AvailabilityBlocks.Add(new AvailabilityBlock
        {
            UserId = user.Id,
            ParticipantId = user.ParticipantId.Value,
            StartTime = slot.Start,
            EndTime = slot.End,
            Reason = slot.Reason
        });

        insertedBlocks.Add((email, slot.Start, slot.End, slot.Reason));
    }
}

await dbContext.SaveChangesAsync();

Console.WriteLine("FOUND");
foreach (var user in users)
{
    Console.WriteLine($"{user.Email} | {user.FullName} | {user.Role} | ParticipantId={user.ParticipantId?.ToString() ?? "null"}");
}

Console.WriteLine("MISSING");
foreach (var email in missingEmails)
{
    Console.WriteLine(email);
}

Console.WriteLine("BLOCKS");
foreach (var block in insertedBlocks.OrderBy(x => x.Email).ThenBy(x => x.Start))
{
    Console.WriteLine($"{block.Email} | {block.Start:yyyy-MM-dd HH:mm} -> {block.End:yyyy-MM-dd HH:mm} | {block.Reason}");
}
