
// using System.Collections;
// using System.Data;
// using System.Data.Common;
// using Google.Protobuf;
// using Google.Protobuf.Reflection;
// using Weckest.Database;

// namespace GameEngine.Data;

// public sealed class ProtoManager
// {
//     private readonly Func<DbConnection> connectionFactory_;
//     private readonly IReadOnlyList<MessageDescriptor> descriptors_;

//     public ProtoManager(
//         Func<DbConnection> connectionFactory,
//         IEnumerable<FileDescriptor> files)
//     {
//         connectionFactory_ = connectionFactory;

//         descriptors_ = files
//             .SelectMany(f => f.MessageTypes)
//             .Where(m => GetTableOptions(m)?.Enabled == true)
//             .ToList();
//     }

//     // =========================================================
//     // Public API
//     // =========================================================

//     public async Task<T?> GetByIdAsync<T>(
//         object id,
//         CancellationToken cancellationToken = default)
//         where T : IMessage<T>, new()
//     {
//         await using var connection = connectionFactory_();

//         await connection.OpenAsync(cancellationToken);

//         var context = new LoadContext(
//             connection,
//             cancellationToken);

//         return (T?)await LoadByIdAsync(
//             new T().Descriptor,
//             id,
//             context);
//     }

//     public async Task<List<T>> GetAllAsync<T>(
//         CancellationToken cancellationToken = default)
//         where T : IMessage<T>, new()
//     {
//         var descriptor = new T().Descriptor;
//         var primaryKey = RequirePrimaryKey(descriptor);

//         string sql =
//             $"SELECT {Quote(GetColumnName(primaryKey))} " +
//             $"FROM {Quote(GetTableName(descriptor))}";

//         await using var connection = connectionFactory_();

//         await connection.OpenAsync(cancellationToken);

//         var ids = await QueryValuesAsync(
//             connection,
//             null,
//             sql,
//             cancellationToken);

//         var context = new LoadContext(
//             connection,
//             cancellationToken);

//         var results = new List<T>();

//         foreach (var id in ids)
//         {
//             var entity = await LoadByIdAsync(
//                 descriptor,
//                 id,
//                 context);

//             if (entity is T typed)
//                 results.Add(typed);
//         }

//         return results;
//     }

//     public async Task<T> CreateAsync<T>(
//         T message,
//         CancellationToken cancellationToken = default)
//         where T : IMessage<T>, new()
//     {
//         ArgumentNullException.ThrowIfNull(message);

//         await using var connection = connectionFactory_();

//         await connection.OpenAsync(cancellationToken);

//         await using var transaction =
//             await connection.BeginTransactionAsync(cancellationToken);

//         try
//         {
//             await InsertEntityAsync(
//                 message,
//                 connection,
//                 transaction,
//                 null,
//                 cancellationToken);

//             await transaction.CommitAsync(cancellationToken);

//             return message;
//         }
//         catch
//         {
//             await transaction.RollbackAsync(CancellationToken.None);
//             throw;
//         }
//     }

//     public async Task<T> UpdateAsync<T>(
//         T message,
//         CancellationToken cancellationToken = default)
//         where T : IMessage<T>, new()
//     {
//         ArgumentNullException.ThrowIfNull(message);

//         await using var connection = connectionFactory_();

//         await connection.OpenAsync(cancellationToken);

//         await using var transaction =
//             await connection.BeginTransactionAsync(cancellationToken);

//         try
//         {
//             await UpdateEntityAsync(
//                 message,
//                 connection,
//                 transaction,
//                 cancellationToken);

//             await transaction.CommitAsync(cancellationToken);

//             return message;
//         }
//         catch
//         {
//             await transaction.RollbackAsync(CancellationToken.None);
//             throw;
//         }
//     }

//     public async Task<bool> DeleteAsync<T>(
//         object id,
//         CancellationToken cancellationToken = default)
//         where T : IMessage<T>, new()
//     {
//         var descriptor = new T().Descriptor;

//         await using var connection = connectionFactory_();

//         await connection.OpenAsync(cancellationToken);

//         await using var transaction =
//             await connection.BeginTransactionAsync(cancellationToken);

//         try
//         {
//             bool exists = await EntityExistsAsync(
//                 descriptor,
//                 id,
//                 connection,
//                 transaction,
//                 cancellationToken);

//             if (!exists)
//             {
//                 await transaction.CommitAsync(cancellationToken);
//                 return false;
//             }

//             var deleted = new HashSet<string>();

//             await DeleteEntityAsync(
//                 descriptor,
//                 id,
//                 connection,
//                 transaction,
//                 deleted,
//                 cancellationToken);

//             await transaction.CommitAsync(cancellationToken);

//             return true;
//         }
//         catch
//         {
//             await transaction.RollbackAsync(CancellationToken.None);
//             throw;
//         }
//     }

//     // =========================================================
//     // Loading
//     // =========================================================

//     private async Task<IMessage?> LoadByIdAsync(
//         MessageDescriptor descriptor,
//         object id,
//         LoadContext context)
//     {
//         context.CancellationToken.ThrowIfCancellationRequested();

//         string identity = $"{descriptor.FullName}:{id}";

//         if (context.Entities.TryGetValue(identity, out var existing))
//             return existing;

//         var primaryKey = RequirePrimaryKey(descriptor);

//         string table = GetTableName(descriptor);
//         string primaryKeyName = GetColumnName(primaryKey);

//         string sql =
//             $"SELECT * FROM {Quote(table)} " +
//             $"WHERE {Quote(primaryKeyName)} = @id LIMIT 1";

//         Dictionary<string, object?>? row;

//         await using (var command = CreateCommand(
//             context.Connection,
//             null,
//             sql,
//             ("@id", id)))
//         {
//             await using var reader =
//                 await command.ExecuteReaderAsync(
//                     context.CancellationToken);

//             row = await ReadRowAsync(
//                 reader,
//                 context.CancellationToken);
//         }

//         if (row == null)
//             return null;

//         var message = (IMessage?)Activator.CreateInstance(
//             descriptor.ClrType);

//         if (message == null)
//         {
//             throw new InvalidOperationException(
//                 $"Could not create {descriptor.FullName}.");
//         }

//         // Cache before recursively loading relationships.
//         context.Entities[identity] = message;

//         // Scalar fields.
//         foreach (var field in descriptor.Fields.InFieldNumberOrder())
//         {
//             if (field.IsRepeated || IsMessageField(field))
//                 continue;

//             string column = GetColumnName(field);

//             if (!row.TryGetValue(column, out var value) ||
//                 value == null)
//             {
//                 continue;
//             }

//             field.Accessor.SetValue(
//                 message,
//                 ConvertFromDatabase(value, field));
//         }

//         // Message fields and collections.
//         foreach (var field in descriptor.Fields.InFieldNumberOrder())
//         {
//             if (IsMessageField(field) && !field.IsRepeated)
//             {
//                 await LoadReferenceAsync(
//                     message,
//                     field,
//                     row,
//                     context);

//                 continue;
//             }

//             if (!field.IsRepeated)
//                 continue;

//             if (IsMessageField(field))
//             {
//                 var relationship = GetRelationshipOptions(field);

//                 switch (relationship?.Type)
//                 {
//                     case RelationshipType.OneToMany:
//                         await LoadOneToManyAsync(
//                             message,
//                             field,
//                             context);
//                         break;

//                     case RelationshipType.ManyToMany:
//                         await LoadManyToManyAsync(
//                             message,
//                             field,
//                             context);
//                         break;

//                     // Unannotated repeated message fields are runtime-only.
//                 }
//             }
//             else
//             {
//                 await LoadPrimitiveCollectionAsync(
//                     message,
//                     field,
//                     context);
//             }
//         }

//         return message;
//     }

//     private async Task LoadReferenceAsync(
//         IMessage parent,
//         FieldDescriptor field,
//         Dictionary<string, object?> row,
//         LoadContext context)
//     {
//         var relationship = GetRelationshipOptions(field);

//         if (relationship?.Type != RelationshipType.Reference)
//             return;

//         string foreignKey = GetForeignKeyName(
//             relationship.ForeignKey,
//             $"{ToPascalCase(field.Name)}Id");

//         if (!row.TryGetValue(foreignKey, out var value) ||
//             value == null)
//             return;

//         var referenced = await LoadByIdAsync(
//             field.MessageType,
//             value,
//             context);

//         if (referenced != null)
//         {
//             field.Accessor.SetValue(parent, referenced);
//         }
//     }

//     private async Task LoadOneToManyAsync(
//         IMessage parent,
//         FieldDescriptor field,
//         LoadContext context)
//     {
//         var relationship = GetRelationshipOptions(field)!;

//         var parentDescriptor = parent.Descriptor;
//         var parentPrimaryKey = RequirePrimaryKey(parentDescriptor);

//         object parentId = parentPrimaryKey.Accessor.GetValue(parent);

//         string foreignKey = GetForeignKeyName(
//             relationship.ForeignKey,
//             $"{parentDescriptor.Name}Id");

//         var childDescriptor = field.MessageType;
//         var childPrimaryKey = RequirePrimaryKey(childDescriptor);

//         string sql =
//             $"SELECT {Quote(GetColumnName(childPrimaryKey))} " +
//             $"FROM {Quote(GetTableName(childDescriptor))} " +
//             $"WHERE {Quote(foreignKey)} = @parentId";

//         var ids = await QueryValuesAsync(
//             context.Connection,
//             null,
//             sql,
//             context.CancellationToken,
//             ("@parentId", parentId));

//         foreach (var id in ids)
//         {
//             var child = await LoadByIdAsync(
//                 childDescriptor,
//                 id,
//                 context);

//             if (child != null)
//                 AddRepeatedValue(parent, field, child);
//         }
//     }

//     private async Task LoadManyToManyAsync(
//         IMessage parent,
//         FieldDescriptor field,
//         LoadContext context)
//     {
//         var relationship = GetRelationshipOptions(field)!;

//         var parentDescriptor = parent.Descriptor;
//         var parentPrimaryKey = RequirePrimaryKey(parentDescriptor);

//         object parentId = parentPrimaryKey.Accessor.GetValue(parent);

//         var targetDescriptor = field.MessageType;
//         var targetPrimaryKey = RequirePrimaryKey(targetDescriptor);

//         string joinTable = GetJoinTableName(
//             parentDescriptor,
//             field,
//             relationship);

//         string parentForeignKey = GetForeignKeyName(
//             relationship.ForeignKey,
//             $"{parentDescriptor.Name}Id");

//         string targetForeignKey = GetForeignKeyName(
//             relationship.TargetForeignKey,
//             $"{targetDescriptor.Name}Id");

//         string targetPrimaryKeyName = GetColumnName(targetPrimaryKey);

//         string sql =
//             $"SELECT target.{Quote(targetPrimaryKeyName)} " +
//             $"FROM {Quote(GetTableName(targetDescriptor))} AS target " +
//             $"INNER JOIN {Quote(joinTable)} AS relation " +
//             $"ON target.{Quote(targetPrimaryKeyName)} = " +
//             $"relation.{Quote(targetForeignKey)} " +
//             $"WHERE relation.{Quote(parentForeignKey)} = @parentId " +
//             "ORDER BY relation.`Position`";

//         var ids = await QueryValuesAsync(
//             context.Connection,
//             null,
//             sql,
//             context.CancellationToken,
//             ("@parentId", parentId));

//         foreach (var id in ids)
//         {
//             var target = await LoadByIdAsync(
//                 targetDescriptor,
//                 id,
//                 context);

//             if (target != null)
//                 AddRepeatedValue(parent, field, target);
//         }
//     }

//     private async Task LoadPrimitiveCollectionAsync(
//         IMessage parent,
//         FieldDescriptor field,
//         LoadContext context)
//     {
//         var descriptor = parent.Descriptor;
//         var primaryKey = RequirePrimaryKey(descriptor);

//         object parentId = primaryKey.Accessor.GetValue(parent);

//         string table = GetTableName(descriptor);
//         string collectionTable =
//             $"{table}_{ToPascalCase(field.Name)}";

//         string foreignKey = $"{descriptor.Name}Id";

//         string sql =
//             $"SELECT `Value` FROM {Quote(collectionTable)} " +
//             $"WHERE {Quote(foreignKey)} = @parentId " +
//             "ORDER BY `Position`";

//         var values = await QueryValuesAsync(
//             context.Connection,
//             null,
//             sql,
//             context.CancellationToken,
//             ("@parentId", parentId));

//         foreach (var value in values)
//         {
//             AddRepeatedValue(
//                 parent,
//                 field,
//                 ConvertFromDatabase(value, field));
//         }
//     }

//     // =========================================================
//     // CREATE
//     // =========================================================

//     private async Task InsertEntityAsync(
//         IMessage message,
//         DbConnection connection,
//         DbTransaction transaction,
//         (string ForeignKey, object ParentId)? parent,
//         CancellationToken cancellationToken)
//     {
//         cancellationToken.ThrowIfCancellationRequested();

//         var descriptor = message.Descriptor;
//         var primaryKey = RequirePrimaryKey(descriptor);

//         var columns = new List<string>();
//         var parameters = new List<(string Name, object Value)>();

//         int parameterIndex = 0;

//         foreach (var field in descriptor.Fields.InFieldNumberOrder())
//         {
//             if (field.IsRepeated)
//                 continue;

//             string column;

//             object? value;

//             if (IsMessageField(field))
//             {
//                 var relationship = GetRelationshipOptions(field);

//                 if (relationship?.Type != RelationshipType.Reference)
//                     continue;

//                 column = GetForeignKeyName(
//                     relationship.ForeignKey,
//                     $"{ToPascalCase(field.Name)}Id");

//                 var reference = field.Accessor.GetValue(message);

//                 if (reference == null)
//                     value = null;
//                 else
//                 {
//                     var referenceMessage = (IMessage)reference;
//                     var referenceKey = RequirePrimaryKey(
//                         referenceMessage.Descriptor);

//                     value = referenceKey.Accessor.GetValue(
//                         referenceMessage);
//                 }
//             }
//             else
//             {
//                 column = GetColumnName(field);
//                 value = ConvertToDatabase(
//                     field.Accessor.GetValue(message),
//                     field);
//             }

//             if (field == primaryKey &&
//                 IsGeneratedIntegerKey(field) &&
//                 IsDefaultKey(value))
//             {
//                 continue;
//             }

//             string parameterName = $"@p{parameterIndex++}";

//             columns.Add(Quote(column));
//             parameters.Add((parameterName, value ?? DBNull.Value));
//         }

//         if (parent != null)
//         {
//             string parameterName = $"@p{parameterIndex++}";

//             columns.Add(Quote(parent.Value.ForeignKey));
//             parameters.Add((
//                 parameterName,
//                 parent.Value.ParentId));
//         }

//         string table = GetTableName(descriptor);

//         string sql = columns.Count == 0
//             ? $"INSERT INTO {Quote(table)} DEFAULT VALUES"
//             : $"INSERT INTO {Quote(table)} " +
//               $"({string.Join(", ", columns)}) " +
//               $"VALUES ({string.Join(", ", parameters.Select(p => p.Name))})";

//         await using (var command = CreateCommand(
//             connection,
//             transaction,
//             sql,
//             parameters.ToArray()))
//         {
//             await command.ExecuteNonQueryAsync(cancellationToken);
//         }

//         object id;

//         if (IsGeneratedIntegerKey(primaryKey) &&
//             IsDefaultKey(primaryKey.Accessor.GetValue(message)))
//         {
//             await using var command = CreateCommand(
//                 connection,
//                 transaction,
//                 "SELECT last_insert_rowid()");

//             id = await command.ExecuteScalarAsync(cancellationToken)
//                  ?? throw new InvalidOperationException(
//                      $"Could not retrieve generated ID for {descriptor.FullName}.");

//             primaryKey.Accessor.SetValue(
//                 message,
//                 ConvertFromDatabase(id, primaryKey));
//         }
//         else
//         {
//             id = primaryKey.Accessor.GetValue(message);
//         }

//         await PersistCollectionsAsync(
//             message,
//             id,
//             connection,
//             transaction,
//             true,
//             cancellationToken);
//     }

//     // =========================================================
//     // UPDATE
//     // =========================================================

//     private async Task UpdateEntityAsync(
//         IMessage message,
//         DbConnection connection,
//         DbTransaction transaction,
//         CancellationToken cancellationToken)
//     {
//         cancellationToken.ThrowIfCancellationRequested();

//         var descriptor = message.Descriptor;
//         var primaryKey = RequirePrimaryKey(descriptor);

//         object id = primaryKey.Accessor.GetValue(message);

//         var assignments = new List<string>();
//         var parameters = new List<(string Name, object Value)>();

//         int parameterIndex = 0;

//         foreach (var field in descriptor.Fields.InFieldNumberOrder())
//         {
//             if (field.IsRepeated || field == primaryKey)
//                 continue;

//             string column;
//             object? value;

//             if (IsMessageField(field))
//             {
//                 var relationship = GetRelationshipOptions(field);

//                 if (relationship?.Type != RelationshipType.Reference)
//                     continue;

//                 column = GetForeignKeyName(
//                     relationship.ForeignKey,
//                     $"{ToPascalCase(field.Name)}Id");

//                 var reference = field.Accessor.GetValue(message);

//                 if (reference == null)
//                     value = null;
//                 else
//                 {
//                     var referenceMessage = (IMessage)reference;
//                     var referenceKey = RequirePrimaryKey(
//                         referenceMessage.Descriptor);

//                     value = referenceKey.Accessor.GetValue(
//                         referenceMessage);
//                 }
//             }
//             else
//             {
//                 column = GetColumnName(field);
//                 value = ConvertToDatabase(
//                     field.Accessor.GetValue(message),
//                     field);
//             }

//             string parameterName = $"@p{parameterIndex++}";

//             assignments.Add(
//                 $"{Quote(column)} = {parameterName}");

//             parameters.Add((
//                 parameterName,
//                 value ?? DBNull.Value));
//         }

//         if (assignments.Count > 0)
//         {
//             string sql =
//                 $"UPDATE {Quote(GetTableName(descriptor))} " +
//                 $"SET {string.Join(", ", assignments)} " +
//                 $"WHERE {Quote(GetColumnName(primaryKey))} = @id";

//             parameters.Add(("@id", id));

//             await using var command = CreateCommand(
//                 connection,
//                 transaction,
//                 sql,
//                 parameters.ToArray());

//             int affected = await command.ExecuteNonQueryAsync(
//                 cancellationToken);

//             if (affected == 0)
//             {
//                 throw new InvalidOperationException(
//                     $"{descriptor.FullName} with ID {id} does not exist.");
//             }
//         }
//         else
//         {
//             await EnsureEntityExistsAsync(
//                 descriptor,
//                 id,
//                 connection,
//                 transaction,
//                 cancellationToken);
//         }

//         await PersistCollectionsAsync(
//             message,
//             id,
//             connection,
//             transaction,
//             false,
//             cancellationToken);
//     }

//     // =========================================================
//     // COLLECTION PERSISTENCE
//     // =========================================================

//     private async Task PersistCollectionsAsync(
//         IMessage message,
//         object parentId,
//         DbConnection connection,
//         DbTransaction transaction,
//         bool creating,
//         CancellationToken cancellationToken)
//     {
//         var descriptor = message.Descriptor;

//         foreach (var field in descriptor.Fields.InFieldNumberOrder())
//         {
//             if (!field.IsRepeated)
//                 continue;

//             if (!IsMessageField(field))
//             {
//                 await ReplacePrimitiveCollectionAsync(
//                     message,
//                     field,
//                     parentId,
//                     connection,
//                     transaction,
//                     cancellationToken);

//                 continue;
//             }

//             var relationship = GetRelationshipOptions(field);

//             switch (relationship?.Type)
//             {
//                 case RelationshipType.OneToMany:
//                     await ReplaceOneToManyAsync(
//                         message,
//                         field,
//                         parentId,
//                         connection,
//                         transaction,
//                         cancellationToken);
//                     break;

//                 case RelationshipType.ManyToMany:
//                     await ReplaceManyToManyAsync(
//                         message,
//                         field,
//                         parentId,
//                         connection,
//                         transaction,
//                         cancellationToken);
//                     break;

//                 // Unannotated repeated message fields are runtime-only.
//             }
//         }
//     }

//     private async Task ReplacePrimitiveCollectionAsync(
//         IMessage parent,
//         FieldDescriptor field,
//         object parentId,
//         DbConnection connection,
//         DbTransaction transaction,
//         CancellationToken cancellationToken)
//     {
//         var descriptor = parent.Descriptor;

//         string collectionTable =
//             $"{GetTableName(descriptor)}_{ToPascalCase(field.Name)}";

//         string foreignKey = $"{descriptor.Name}Id";

//         await ExecuteNonQueryAsync(
//             connection,
//             transaction,
//             $"DELETE FROM {Quote(collectionTable)} " +
//             $"WHERE {Quote(foreignKey)} = @id",
//             cancellationToken,
//             ("@id", parentId));

//         var collection = GetRepeatedItems(parent, field);

//         int position = 0;

//         foreach (var value in collection)
//         {
//             string sql =
//                 $"INSERT INTO {Quote(collectionTable)} " +
//                 $"({Quote(foreignKey)}, `Position`, `Value`) " +
//                 "VALUES (@parentId, @position, @value)";

//             await ExecuteNonQueryAsync(
//                 connection,
//                 transaction,
//                 sql,
//                 cancellationToken,
//                 ("@parentId", parentId),
//                 ("@position", position++),
//                 ("@value", ConvertToDatabase(value, field) ?? DBNull.Value));
//         }
//     }

//     private async Task ReplaceOneToManyAsync(
//         IMessage parent,
//         FieldDescriptor field,
//         object parentId,
//         DbConnection connection,
//         DbTransaction transaction,
//         CancellationToken cancellationToken)
//     {
//         var relationship = GetRelationshipOptions(field)!;
//         var parentDescriptor = parent.Descriptor;
//         var childDescriptor = field.MessageType;

//         string foreignKey = GetForeignKeyName(
//             relationship.ForeignKey,
//             $"{parentDescriptor.Name}Id");

//         // Remove previously owned children, including their own
//         // dependent records and collections.
//         var childPrimaryKey = RequirePrimaryKey(childDescriptor);

//         string selectSql =
//             $"SELECT {Quote(GetColumnName(childPrimaryKey))} " +
//             $"FROM {Quote(GetTableName(childDescriptor))} " +
//             $"WHERE {Quote(foreignKey)} = @parentId";

//         var oldIds = await QueryValuesAsync(
//             connection,
//             transaction,
//             selectSql,
//             cancellationToken,
//             ("@parentId", parentId));

//         var deleted = new HashSet<string>();

//         foreach (var oldId in oldIds)
//         {
//             await DeleteEntityAsync(
//                 childDescriptor,
//                 oldId,
//                 connection,
//                 transaction,
//                 deleted,
//                 cancellationToken);
//         }

//         int position = 0;

//         foreach (var child in GetRepeatedItems(parent, field))
//         {
//             if (child is not IMessage childMessage)
//                 continue;

//             // Persist owned child records.
//             await InsertEntityAsync(
//                 childMessage,
//                 connection,
//                 transaction,
//                 (foreignKey, parentId),
//                 cancellationToken);

//             position++;
//         }
//     }

//     private async Task ReplaceManyToManyAsync(
//         IMessage parent,
//         FieldDescriptor field,
//         object parentId,
//         DbConnection connection,
//         DbTransaction transaction,
//         CancellationToken cancellationToken)
//     {
//         var relationship = GetRelationshipOptions(field)!;

//         var parentDescriptor = parent.Descriptor;
//         var targetDescriptor = field.MessageType;

//         string joinTable = GetJoinTableName(
//             parentDescriptor,
//             field,
//             relationship);

//         string parentForeignKey = GetForeignKeyName(
//             relationship.ForeignKey,
//             $"{parentDescriptor.Name}Id");

//         string targetForeignKey = GetForeignKeyName(
//             relationship.TargetForeignKey,
//             $"{targetDescriptor.Name}Id");

//         await ExecuteNonQueryAsync(
//             connection,
//             transaction,
//             $"DELETE FROM {Quote(joinTable)} " +
//             $"WHERE {Quote(parentForeignKey)} = @id",
//             cancellationToken,
//             ("@id", parentId));

//         int position = 0;

//         foreach (var target in GetRepeatedItems(parent, field))
//         {
//             if (target is not IMessage targetMessage)
//                 continue;

//             var targetPrimaryKey = RequirePrimaryKey(
//                 targetMessage.Descriptor);

//             object targetId = targetPrimaryKey.Accessor.GetValue(
//                 targetMessage);

//             string sql =
//                 $"INSERT INTO {Quote(joinTable)} " +
//                 $"({Quote(parentForeignKey)}, " +
//                 $"{Quote(targetForeignKey)}, `Position`) " +
//                 "VALUES (@parentId, @targetId, @position)";

//             await ExecuteNonQueryAsync(
//                 connection,
//                 transaction,
//                 sql,
//                 cancellationToken,
//                 ("@parentId", parentId),
//                 ("@targetId", targetId),
//                 ("@position", position++));
//         }
//     }

//     // =========================================================
//     // DELETE
//     // =========================================================

//     private async Task DeleteEntityAsync(
//         MessageDescriptor descriptor,
//         object id,
//         DbConnection connection,
//         DbTransaction transaction,
//         HashSet<string> deleted,
//         CancellationToken cancellationToken)
//     {
//         cancellationToken.ThrowIfCancellationRequested();

//         string identity = $"{descriptor.FullName}:{id}";

//         if (!deleted.Add(identity))
//             return;

//         var primaryKey = RequirePrimaryKey(descriptor);

//         // Delete outgoing relationships and owned children.
//         foreach (var field in descriptor.Fields.InFieldNumberOrder())
//         {
//             if (!field.IsRepeated)
//                 continue;

//             if (IsMessageField(field))
//             {
//                 var relationship = GetRelationshipOptions(field);

//                 if (relationship?.Type == RelationshipType.ManyToMany)
//                 {
//                     string joinTable = GetJoinTableName(
//                         descriptor,
//                         field,
//                         relationship);

//                     string parentForeignKey = GetForeignKeyName(
//                         relationship.ForeignKey,
//                         $"{descriptor.Name}Id");

//                     await ExecuteNonQueryAsync(
//                         connection,
//                         transaction,
//                         $"DELETE FROM {Quote(joinTable)} " +
//                         $"WHERE {Quote(parentForeignKey)} = @id",
//                         cancellationToken,
//                         ("@id", id));
//                 }
//                 else if (relationship?.Type == RelationshipType.OneToMany)
//                 {
//                     var childDescriptor = field.MessageType;
//                     var childPrimaryKey = RequirePrimaryKey(childDescriptor);

//                     string foreignKey = GetForeignKeyName(
//                         relationship.ForeignKey,
//                         $"{descriptor.Name}Id");

//                     string sql =
//                         $"SELECT {Quote(GetColumnName(childPrimaryKey))} " +
//                         $"FROM {Quote(GetTableName(childDescriptor))} " +
//                         $"WHERE {Quote(foreignKey)} = @id";

//                     var childIds = await QueryValuesAsync(
//                         connection,
//                         transaction,
//                         sql,
//                         cancellationToken,
//                         ("@id", id));

//                     foreach (var childId in childIds)
//                     {
//                         await DeleteEntityAsync(
//                             childDescriptor,
//                             childId,
//                             connection,
//                             transaction,
//                             deleted,
//                             cancellationToken);
//                     }
//                 }
//             }
//             else
//             {
//                 string collectionTable =
//                     $"{GetTableName(descriptor)}_{ToPascalCase(field.Name)}";

//                 string foreignKey = $"{descriptor.Name}Id";

//                 await ExecuteNonQueryAsync(
//                     connection,
//                     transaction,
//                     $"DELETE FROM {Quote(collectionTable)} " +
//                     $"WHERE {Quote(foreignKey)} = @id",
//                     cancellationToken,
//                     ("@id", id));
//             }
//         }

//         // Remove references from every many-to-many relationship
//         // where this entity is the target.
//         foreach (var ownerDescriptor in descriptors_)
//         {
//             foreach (var field in ownerDescriptor.Fields.InFieldNumberOrder())
//             {
//                 if (!field.IsRepeated ||
//                     !IsMessageField(field) ||
//                     field.MessageType != descriptor)
//                     continue;

//                 var relationship = GetRelationshipOptions(field);

//                 if (relationship?.Type != RelationshipType.ManyToMany)
//                     continue;

//                 string joinTable = GetJoinTableName(
//                     ownerDescriptor,
//                     field,
//                     relationship);

//                 string targetForeignKey = GetForeignKeyName(
//                     relationship.TargetForeignKey,
//                     $"{descriptor.Name}Id");

//                 await ExecuteNonQueryAsync(
//                     connection,
//                     transaction,
//                     $"DELETE FROM {Quote(joinTable)} " +
//                     $"WHERE {Quote(targetForeignKey)} = @id",
//                     cancellationToken,
//                     ("@id", id));
//             }
//         }

//         string deleteSql =
//             $"DELETE FROM {Quote(GetTableName(descriptor))} " +
//             $"WHERE {Quote(GetColumnName(primaryKey))} = @id";

//         await ExecuteNonQueryAsync(
//             connection,
//             transaction,
//             deleteSql,
//             cancellationToken,
//             ("@id", id));
//     }

//     // =========================================================
//     // Database helpers
//     // =========================================================

//     private async Task<bool> EntityExistsAsync(
//         MessageDescriptor descriptor,
//         object id,
//         DbConnection connection,
//         DbTransaction transaction,
//         CancellationToken cancellationToken)
//     {
//         var primaryKey = RequirePrimaryKey(descriptor);

//         string sql =
//             $"SELECT 1 FROM {Quote(GetTableName(descriptor))} " +
//             $"WHERE {Quote(GetColumnName(primaryKey))} = @id LIMIT 1";

//         await using var command = CreateCommand(
//             connection,
//             transaction,
//             sql,
//             ("@id", id));

//         return await command.ExecuteScalarAsync(cancellationToken) != null;
//     }

//     private async Task EnsureEntityExistsAsync(
//         MessageDescriptor descriptor,
//         object id,
//         DbConnection connection,
//         DbTransaction transaction,
//         CancellationToken cancellationToken)
//     {
//         if (!await EntityExistsAsync(
//             descriptor,
//             id,
//             connection,
//             transaction,
//             cancellationToken))
//         {
//             throw new InvalidOperationException(
//                 $"{descriptor.FullName} with ID {id} does not exist.");
//         }
//     }

//     private static async Task<List<object>> QueryValuesAsync(
//         DbConnection connection,
//         DbTransaction? transaction,
//         string sql,
//         CancellationToken cancellationToken,
//         params (string Name, object Value)[] parameters)
//     {
//         var values = new List<object>();

//         await using var command = CreateCommand(
//             connection,
//             transaction,
//             sql,
//             parameters);

//         await using var reader =
//             await command.ExecuteReaderAsync(cancellationToken);

//         while (await reader.ReadAsync(cancellationToken))
//         {
//             if (!reader.IsDBNull(0))
//                 values.Add(reader.GetValue(0));
//         }

//         return values;
//     }

//     private static async Task ExecuteNonQueryAsync(
//         DbConnection connection,
//         DbTransaction transaction,
//         string sql,
//         CancellationToken cancellationToken,
//         params (string Name, object Value)[] parameters)
//     {
//         await using var command = CreateCommand(
//             connection,
//             transaction,
//             sql,
//             parameters);

//         await command.ExecuteNonQueryAsync(cancellationToken);
//     }

//     private static DbCommand CreateCommand(
//         DbConnection connection,
//         DbTransaction? transaction,
//         string sql,
//         params (string Name, object Value)[] parameters)
//     {
//         var command = connection.CreateCommand();

//         command.CommandText = sql;
//         command.Transaction = transaction;

//         foreach (var (name, value) in parameters)
//         {
//             var parameter = command.CreateParameter();

//             parameter.ParameterName = name;
//             parameter.Value = value ?? DBNull.Value;

//             command.Parameters.Add(parameter);
//         }

//         return command;
//     }

//     private static async Task<Dictionary<string, object?>?> ReadRowAsync(
//         DbDataReader reader,
//         CancellationToken cancellationToken)
//     {
//         if (!await reader.ReadAsync(cancellationToken))
//             return null;

//         var row = new Dictionary<string, object?>(
//             StringComparer.OrdinalIgnoreCase);

//         for (int i = 0; i < reader.FieldCount; i++)
//         {
//             row[reader.GetName(i)] = reader.IsDBNull(i)
//                 ? null
//                 : reader.GetValue(i);
//         }

//         return row;
//     }

//     // =========================================================
//     // Protobuf conversion
//     // =========================================================

//     private static object ConvertFromDatabase(
//         object value,
//         FieldDescriptor field)
//     {
//         return field.FieldType switch
//         {
//             FieldType.Double => Convert.ToDouble(value),
//             FieldType.Float => Convert.ToSingle(value),

//             FieldType.Int64 or
//             FieldType.SInt64 or
//             FieldType.SFixed64 => Convert.ToInt64(value),

//             FieldType.UInt64 or
//             FieldType.Fixed64 => Convert.ToUInt64(value),

//             FieldType.Int32 or
//             FieldType.SInt32 or
//             FieldType.SFixed32 => Convert.ToInt32(value),

//             FieldType.UInt32 or
//             FieldType.Fixed32 => Convert.ToUInt32(value),

//             FieldType.Bool => Convert.ToBoolean(value),

//             FieldType.String =>
//                 Convert.ToString(value) ?? string.Empty,

//             FieldType.Bytes =>
//                 ByteString.CopyFrom((byte[])value),

//             FieldType.Enum =>
//                 Enum.ToObject(
//                     field.EnumType.ClrType,
//                     Convert.ToInt32(value)),

//             _ => throw new NotSupportedException(
//                 $"Unsupported field type: {field.FieldType}")
//         };
//     }

//     private static object? ConvertToDatabase(
//         object? value,
//         FieldDescriptor field)
//     {
//         if (value == null)
//             return null;

//         return field.FieldType switch
//         {
//             FieldType.Enum => Convert.ToInt32(value),
//             FieldType.Bytes => ((ByteString)value).ToByteArray(),
//             FieldType.Bool => (bool)value ? 1 : 0,
//             _ => value
//         };
//     }

//     // =========================================================
//     // Collection helpers
//     // =========================================================

//     private static IEnumerable<object> GetRepeatedItems(
//         IMessage message,
//         FieldDescriptor field)
//     {
//         var collection = field.Accessor.GetValue(message);

//         if (collection is not IEnumerable enumerable)
//             yield break;

//         foreach (var item in enumerable)
//         {
//             if (item != null)
//                 yield return item;
//         }
//     }

//     private static void AddRepeatedValue(
//         IMessage message,
//         FieldDescriptor field,
//         object value)
//     {
//         var collection = field.Accessor.GetValue(message);

//         if (collection is not IList list)
//         {
//             throw new InvalidOperationException(
//                 $"Repeated field {field.Name} does not implement IList.");
//         }

//         list.Add(value);
//     }

//     // =========================================================
//     // Descriptor helpers
//     // =========================================================

//     private static bool IsMessageField(FieldDescriptor field)
//     {
//         return field.FieldType == FieldType.Message ||
//                field.FieldType == FieldType.Group;
//     }

//     private static TableOptions? GetTableOptions(
//         MessageDescriptor descriptor)
//     {
//         var options = descriptor.GetOptions();

//         if (options == null ||
//             !options.HasExtension(DatabaseOptionsExtensions.Table))
//             return null;

//         return options.GetExtension(
//             DatabaseOptionsExtensions.Table);
//     }

//     private static RelationshipOptions? GetRelationshipOptions(
//         FieldDescriptor field)
//     {
//         var options = field.GetOptions();

//         if (options == null ||
//             !options.HasExtension(DatabaseOptionsExtensions.Relationship))
//             return null;

//         return options.GetExtension(
//             DatabaseOptionsExtensions.Relationship);
//     }

//     private static ColumnOptions? GetColumnOptions(
//         FieldDescriptor field)
//     {
//         var options = field.GetOptions();

//         if (options == null ||
//             !options.HasExtension(DatabaseOptionsExtensions.Column))
//             return null;

//         return options.GetExtension(
//             DatabaseOptionsExtensions.Column);
//     }

//     private static string GetTableName(
//         MessageDescriptor descriptor)
//     {
//         var options = GetTableOptions(descriptor);

//         if (options?.Enabled != true)
//         {
//             throw new InvalidOperationException(
//                 $"{descriptor.FullName} is not configured as a database table.");
//         }

//         return string.IsNullOrWhiteSpace(options.Name)
//             ? descriptor.Name
//             : options.Name;
//     }

//     private static FieldDescriptor RequirePrimaryKey(
//         MessageDescriptor descriptor)
//     {
//         return GetPrimaryKey(descriptor)
//             ?? throw new InvalidOperationException(
//                 $"{descriptor.FullName} has no configured primary key.");
//     }

//     private static FieldDescriptor? GetPrimaryKey(
//         MessageDescriptor descriptor)
//     {
//         return descriptor.Fields
//             .InFieldNumberOrder()
//             .FirstOrDefault(field =>
//                 GetColumnOptions(field)?.PrimaryKey == true);
//     }

//     private static string GetColumnName(FieldDescriptor field)
//     {
//         var options = GetColumnOptions(field);

//         return !string.IsNullOrWhiteSpace(options?.Name)
//             ? options.Name
//             : field.Name;
//     }

//     private static string GetForeignKeyName(
//         string configuredName,
//         string defaultName)
//     {
//         return !string.IsNullOrWhiteSpace(configuredName)
//             ? configuredName
//             : defaultName;
//     }

//     private static string GetJoinTableName(
//         MessageDescriptor parent,
//         FieldDescriptor field,
//         RelationshipOptions relationship)
//     {
//         return !string.IsNullOrWhiteSpace(relationship.JoinTable)
//             ? relationship.JoinTable
//             : $"{GetTableName(parent)}_{ToPascalCase(field.Name)}";
//     }

//     private static bool IsGeneratedIntegerKey(FieldDescriptor field)
//     {
//         return field.FieldType is
//             FieldType.Int32 or
//             FieldType.SInt32 or
//             FieldType.SFixed32 or
//             FieldType.Int64 or
//             FieldType.SInt64 or
//             FieldType.SFixed64;
//     }

//     private static bool IsDefaultKey(object? value)
//     {
//         return value == null ||
//                Convert.ToInt64(value) == 0;
//     }

//     private static string ToPascalCase(string value)
//     {
//         return string.Concat(
//             value.Split(
//                 new[] { '_', '-' },
//                 StringSplitOptions.RemoveEmptyEntries)
//             .Select(part =>
//                 char.ToUpperInvariant(part[0]) + part[1..]));
//     }

//     private static string Quote(string identifier)
//     {
//         return $"`{identifier.Replace("`", "``")}`";
//     }

//     // =========================================================
//     // Per-operation load context
//     // =========================================================

//     private sealed class LoadContext
//     {
//         public DbConnection Connection { get; }

//         public CancellationToken CancellationToken { get; }

//         public Dictionary<string, IMessage> Entities { get; } = new();

//         public LoadContext(
//             DbConnection connection,
//             CancellationToken cancellationToken)
//         {
//             Connection = connection;
//             CancellationToken = cancellationToken;
//         }
//     }
// }
