    /// <summary>Records statement kind and variable payload size without SQL or bound values.</summary>
    private static BinaryWriter statements;

    /// <summary>Times the existing Execute body in the isolated diagnostic build.</summary>
    public static LongTrace Command(string sql, object[] parameters, int id)
    {
        if (!active || Thread.CurrentThread.ManagedThreadId != owner)
            return default;

        int size = 0;
        if (parameters != null)
            foreach (object value in parameters)
            {
                if (value is byte[] blob)
                    size += blob.Length;
                else if (value is string text)
                    size += System.Text.Encoding.UTF8.GetByteCount(text);
            }

        int kind = sql.StartsWith("INSERT", StringComparison.OrdinalIgnoreCase) ? 1
            : sql.StartsWith("UPDATE", StringComparison.OrdinalIgnoreCase) ? 2
            : sql.StartsWith("DELETE", StringComparison.OrdinalIgnoreCase) ? 3
            : sql.StartsWith("REPLACE", StringComparison.OrdinalIgnoreCase) ? 4 : 0;
        statements.Write(frame);
        statements.Write(kind);
        statements.Write(size);
        return Enter(id);
    }
