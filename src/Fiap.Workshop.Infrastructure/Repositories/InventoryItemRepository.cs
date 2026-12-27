using Fiap.Workshop.Application.Interfaces.Repositories;
using Fiap.Workshop.Domain.Entities;
using Fiap.Workshop.Infrastructure.Repositories.Mappers;
using Fiap.Workshop.Infrastructure.Repositories.Models;
using Microsoft.EntityFrameworkCore;

namespace Fiap.Workshop.Infrastructure.Repositories;

internal sealed class InventoryItemRepository(AppDbContext context) : Repository<InventoryItem>(context), IInventoryItemRepository
{
    // Concorrência otimista: o RowVersion lido no GetByIdAsync volta para o model no Update/Remove, e o EF
    // inclui esse valor no WHERE. Se outra requisição gravou o item no meio do caminho, o UPDATE não acha a
    // linha e o CommitAsync falha, em vez de sobrescrever a reserva da outra. O domínio não conhece o RowVersion.
    private readonly Dictionary<Guid, byte[]> _rowVersions = [];

    public override async Task<InventoryItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var model = await _context.InventoryItems
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (model is not null)
            _rowVersions[model.Id] = model.RowVersion;

        return model?.MapToDomain();
    }

    public override async Task AddAsync(InventoryItem entity, CancellationToken cancellationToken)
    {
        EnqueueEvents(entity);
        await _context.InventoryItems.AddAsync(entity.MapToModel(), cancellationToken);
    }

    public override void Update(InventoryItem entity)
    {
        EnqueueEvents(entity);
        Upsert(_context.InventoryItems, ToModelWithRowVersion(entity), entity.Id);
    }

    public override void Remove(InventoryItem entity) =>
        Delete(_context.InventoryItems, ToModelWithRowVersion(entity), entity.Id);

    public async Task<bool> ExistsWithCodeAsync(string code, CancellationToken cancellationToken)
    {
        return await _context.InventoryItems
            .AsNoTracking()
            .AnyAsync(x => x.Code == code, cancellationToken);
    }

    public async Task<IEnumerable<InventoryItem>> GetAllAsync(CancellationToken cancellationToken)
    {
        var inventoryItems = await _context.InventoryItems
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return inventoryItems.MapToDomain();
    }

    private InventoryItemModel ToModelWithRowVersion(InventoryItem entity)
    {
        var model = entity.MapToModel();

        if (_rowVersions.TryGetValue(entity.Id, out var rowVersion))
            model.RestoreRowVersion(rowVersion);

        return model;
    }
}
