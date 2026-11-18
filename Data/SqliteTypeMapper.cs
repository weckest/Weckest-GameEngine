using Google.Protobuf.Reflection;

namespace GameEngine.Data
{
    public static class SqliteTypeMapper
    {
        public static string GetSqlType(FieldDescriptor field)
        {
            return field.FieldType switch
            {
                FieldType.String => "TEXT",
                FieldType.Bytes => "BLOB",

                FieldType.Bool => "INTEGER",

                FieldType.Int32 => "INTEGER",
                FieldType.Int64 => "INTEGER",
                FieldType.UInt32 => "INTEGER",
                FieldType.UInt64 => "INTEGER",
                FieldType.SInt32 => "INTEGER",
                FieldType.SInt64 => "INTEGER",
                FieldType.SFixed32 => "INTEGER",
                FieldType.SFixed64 => "INTEGER",
                FieldType.Fixed32 => "INTEGER",
                FieldType.Fixed64 => "INTEGER",

                FieldType.Float => "REAL",
                FieldType.Double => "REAL",

                FieldType.Enum => "INTEGER",

                FieldType.Message => "TEXT",

                _ => throw new NotSupportedException(
                    $"Unsupported protobuf field type: {field.FieldType}")
            };
        }
    }
}