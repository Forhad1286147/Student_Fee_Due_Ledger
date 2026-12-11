using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Infrastructure.Persistence.Repositories;

public sealed class BranchReceiptCounterRepository : IBranchReceiptCounterRepository
{
    private readonly AppDbContext _dbContext;

    public BranchReceiptCounterRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<long> IncrementAndGetNextSequenceAsync(Guid branchId, CancellationToken ct = default)
    {
        var connection = _dbContext.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(ct);
        }

        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE branch_receipt_counters
            SET last_sequence = last_sequence + 1
            WHERE branch_id = @branchId
            RETURNING last_sequence;
            """;

        if (_dbContext.Database.CurrentTransaction is not null)
        {
            command.Transaction = _dbContext.Database.CurrentTransaction.GetDbTransaction();
        }

        command.Parameters.Add(new NpgsqlParameter("@branchId", branchId));

        var result = await command.ExecuteScalarAsync(ct);
        if (result is null || result is DBNull)
        {
            throw new NotFoundException($"Receipt counter for branch '{branchId}' was not found.");
        }

        return Convert.ToInt64(result);
    }
}
