using Microsoft.EntityFrameworkCore;
using Segma.Modules.Directory.Contracts;
using Segma.Modules.Directory.Domain;

namespace Segma.Modules.Directory.Infrastructure;

internal sealed class PeopleDirectory(DirectoryDbContext db) : IPeopleDirectory
{
    public async Task<Guid> UpsertLeadAsync(UpsertLeadRequest request, CancellationToken ct)
    {
        var email = Person.NormalizeEmail(request.Email);
        var person = await db.People.SingleOrDefaultAsync(p => p.Email == email, ct);
        if (person is null)
        {
            person = Person.CreateLead(request.FullName, email, request.Phone, request.Locale);
            db.People.Add(person);
        }
        else
        {
            person.UpdateContact(request.FullName, request.Phone, request.Locale);
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (db.Entry(person).State == EntityState.Added)
        {
            // Two concurrent sign-ups with the same email: the unique index wins, reuse the existing row.
            db.Entry(person).State = EntityState.Detached;
            return await db.People.Where(p => p.Email == email).Select(p => p.Id).SingleAsync(ct);
        }
        return person.Id;
    }

    public async Task<IReadOnlyDictionary<Guid, PersonSummary>> GetSummariesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        await db.People.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new PersonSummary(p.Id, p.FullName, p.Email, p.Phone))
            .ToDictionaryAsync(p => p.Id, ct);
}
