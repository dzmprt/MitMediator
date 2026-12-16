using System.Reflection;
using Books.Domain;
using Books.Domain.Events;
using Microsoft.EntityFrameworkCore;
using MitMediator;

namespace Books.Infrastructure;

/// <summary>
/// Application Db context.
/// </summary>
public class ApplicationDbContext : DbContext
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Authors.
    /// </summary>
    public DbSet<Author> Authors { get; set; }

    /// <summary>
    /// Genres.
    /// </summary>
    public DbSet<Genre> Genres { get; set; }

    /// <summary>
    /// Books.
    /// </summary>
    public DbSet<Book> Books { get; set; }

    /// <summary>
    /// Initializes a new instance of <see cref="ApplicationDbContext"/>.
    /// </summary>
    /// <param name="options"><see cref="DbContextOptions"/>.</param>
    /// <param name="mediator">Mediator used to publish domain events.</param>
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IMediator mediator) : base(options)
    {
        _mediator = mediator;
    }

    /// <inheritdoc/>
    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        var domainEvents = CollectDomainEvents();
        var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        await ClearAndPublishDomainEventsAsync(domainEvents, cancellationToken);
        return result;
    }

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }

    private INotification[][] CollectDomainEvents()
    {
        return ChangeTracker
            .Entries<Entity>()
            .Where(entry => entry.Entity.DomainEvents.Count > 0)
            .Select(entry => entry.Entity.DomainEvents.ToArray())
            .ToArray();
    }

    private async ValueTask ClearAndPublishDomainEventsAsync(INotification[][] domainEvents, CancellationToken cancellationToken)
    {
        ClearDomainEvents();
        foreach (var domainEvent in domainEvents.SelectMany(events => events))
        {
            await _mediator.PublishAsync((dynamic)domainEvent, cancellationToken);
        }
    }
    private void ClearDomainEvents()
    {
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            entry.Entity.ClearDomainEvents();
        }
    }
}