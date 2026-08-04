using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Api.Tests.Infrastrucutre;

internal sealed class NoOpMongoClient : IMongoClient
{
    public IMongoDatabase GetDatabase(string name, MongoDatabaseSettings? settings = null)
        => throw new NotSupportedException("MongoDB não disponível em testes de integração.");

    public void DropDatabase(string name, CancellationToken ct = default)
        => throw new NotSupportedException();
    public Task DropDatabaseAsync(string name, CancellationToken ct = default)
        => throw new NotSupportedException();
    public IAsyncCursor<string> ListDatabaseNames(CancellationToken ct = default)
        => throw new NotSupportedException();
    public Task<IAsyncCursor<string>> ListDatabaseNamesAsync(CancellationToken ct = default)
        => throw new NotSupportedException();
    public Task<IAsyncCursor<string>> ListDatabaseNamesAsync(IClientSessionHandle session, CancellationToken ct = default)
        => throw new NotSupportedException();
    public IAsyncCursor<BsonDocument> ListDatabases(CancellationToken ct = default)
        => throw new NotSupportedException();
    public IAsyncCursor<BsonDocument> ListDatabases(ListDatabasesOptions options, CancellationToken ct = default)
        => throw new NotSupportedException();
    public IAsyncCursor<BsonDocument> ListDatabases(IClientSessionHandle session, CancellationToken ct = default)
        => throw new NotSupportedException();
    public IAsyncCursor<BsonDocument> ListDatabases(IClientSessionHandle session, ListDatabasesOptions options, CancellationToken ct = default)
        => throw new NotSupportedException();
    public Task<IAsyncCursor<BsonDocument>> ListDatabasesAsync(CancellationToken ct = default)
        => throw new NotSupportedException();
    public Task<IAsyncCursor<BsonDocument>> ListDatabasesAsync(ListDatabasesOptions options, CancellationToken ct = default)
        => throw new NotSupportedException();
    public Task<IAsyncCursor<BsonDocument>> ListDatabasesAsync(IClientSessionHandle session, CancellationToken ct = default)
        => throw new NotSupportedException();
    public Task<IAsyncCursor<BsonDocument>> ListDatabasesAsync(IClientSessionHandle session, ListDatabasesOptions options, CancellationToken ct = default)
        => throw new NotSupportedException();
    public IClientSessionHandle StartSession(ClientSessionOptions? options = null, CancellationToken ct = default)
        => throw new NotSupportedException();
    public Task<IClientSessionHandle> StartSessionAsync(ClientSessionOptions? options = null, CancellationToken ct = default)
        => throw new NotSupportedException();
    public IChangeStreamCursor<TResult> Watch<TResult>(PipelineDefinition<ChangeStreamDocument<BsonDocument>, TResult> pipeline, ChangeStreamOptions? options = null, CancellationToken ct = default)
        => throw new NotSupportedException();
    public IChangeStreamCursor<TResult> Watch<TResult>(IClientSessionHandle session, PipelineDefinition<ChangeStreamDocument<BsonDocument>, TResult> pipeline, ChangeStreamOptions? options = null, CancellationToken ct = default)
        => throw new NotSupportedException();
    public Task<IChangeStreamCursor<TResult>> WatchAsync<TResult>(PipelineDefinition<ChangeStreamDocument<BsonDocument>, TResult> pipeline, ChangeStreamOptions? options = null, CancellationToken ct = default)
        => throw new NotSupportedException();
    public Task<IChangeStreamCursor<TResult>> WatchAsync<TResult>(IClientSessionHandle session, PipelineDefinition<ChangeStreamDocument<BsonDocument>, TResult> pipeline, ChangeStreamOptions? options = null, CancellationToken ct = default)
        => throw new NotSupportedException();

    public ClientBulkWriteResult BulkWrite(IReadOnlyList<BulkWriteModel> models, ClientBulkWriteOptions options = null, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public ClientBulkWriteResult BulkWrite(IClientSessionHandle session, IReadOnlyList<BulkWriteModel> models, ClientBulkWriteOptions options = null, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<ClientBulkWriteResult> BulkWriteAsync(IReadOnlyList<BulkWriteModel> models, ClientBulkWriteOptions options = null, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<ClientBulkWriteResult> BulkWriteAsync(IClientSessionHandle session, IReadOnlyList<BulkWriteModel> models, ClientBulkWriteOptions options = null, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public void DropDatabase(IClientSessionHandle session, string name, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task DropDatabaseAsync(IClientSessionHandle session, string name, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public IAsyncCursor<string> ListDatabaseNames(ListDatabaseNamesOptions options, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public IAsyncCursor<string> ListDatabaseNames(IClientSessionHandle session, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public IAsyncCursor<string> ListDatabaseNames(IClientSessionHandle session, ListDatabaseNamesOptions options, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<IAsyncCursor<string>> ListDatabaseNamesAsync(ListDatabaseNamesOptions options, CancellationToken cancellationToken = default)
    {
        return Task.FromResult((IAsyncCursor<string>)null);
    }

    public Task<IAsyncCursor<string>> ListDatabaseNamesAsync(IClientSessionHandle session, ListDatabaseNamesOptions options, CancellationToken cancellationToken = default)
    {
        return Task.FromResult((IAsyncCursor<string>)null);
    }

    public IMongoClient WithReadConcern(ReadConcern readConcern)
    {
        throw new NotSupportedException();
    }

    public IMongoClient WithReadPreference(ReadPreference readPreference)
    {
        throw new NotSupportedException();
    }

    public IMongoClient WithWriteConcern(WriteConcern writeConcern)
    {
        throw new NotSupportedException();
    }

    public void Dispose() { }

    public MongoClientSettings Settings => throw new NotSupportedException();
    public ICluster Cluster => throw new NotSupportedException();
}

