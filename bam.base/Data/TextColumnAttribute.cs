namespace Bam.Data
{
    /// <summary>
    /// Declares how long a string property's column may be. Without it, a generated string column is
    /// <c>VarChar</c> with a maximum length of 4000.
    /// </summary>
    /// <remarks>
    /// <c>[TextColumn]</c> asks for an unbounded text column: <c>text</c> on PostgreSQL, <c>NVARCHAR(MAX)</c> on SQL
    /// Server, <c>LONGTEXT</c> on MySQL, <c>TEXT</c> on SQLite, <c>CLOB</c> on Oracle and
    /// <c>BLOB SUB_TYPE TEXT</c> on Firebird. <c>[TextColumn(MaxLength = n)]</c> asks for <c>VarChar(n)</c> instead.
    /// The schema provider carries the declaration into the generated DAO's column (bam.generators#44).
    /// <para>
    /// Prefer the unbounded form for long text. A bounded <c>VarChar(n)</c> longer than the provider's largest
    /// bounded string is rendered as that provider's unbounded text type instead, so it holds at least <c>n</c>
    /// characters but the length is no longer enforced: over 8000 on SQL Server, 4000 on Oracle, 8191 on Firebird
    /// (UTF8), 16383 on MySQL (utf8mb4, and MySQL's 65,535-byte limit is per row, so several long columns can still
    /// exceed it) and 10485760 on PostgreSQL. SQLite doesn't enforce lengths at all.
    /// </para>
    /// <para>
    /// An existing column isn't altered: the declaration shapes new tables and added columns only. Adding it to a
    /// property whose table already exists needs a migration (for example <c>ALTER COLUMN ... TYPE text</c>).
    /// </para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property)]
    public class TextColumnAttribute : Attribute
    {
        /// <summary>
        /// The database type name an unbounded text column carries. Each schema writer renders it as its provider's
        /// unbounded text type.
        /// </summary>
        public const string UnboundedDbDataType = "Text";

        /// <summary>
        /// The database type name a bounded text column carries.
        /// </summary>
        public const string BoundedDbDataType = "VarChar";

        private int _maxLength;

        /// <summary>
        /// Gets or sets the column's maximum length in characters. Zero, the default, means unbounded.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
        public int MaxLength
        {
            get => _maxLength;
            set
            {
                if (value < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(MaxLength), value, "A text column's MaxLength is zero (unbounded) or a positive number of characters.");
                }
                _maxLength = value;
            }
        }

        /// <summary>
        /// Gets whether the column is unbounded.
        /// </summary>
        public bool IsUnbounded => MaxLength == 0;

        /// <summary>
        /// Gets the database type name this declaration asks for: <see cref="UnboundedDbDataType"/> or
        /// <see cref="BoundedDbDataType"/>.
        /// </summary>
        public string DbDataType => IsUnbounded ? UnboundedDbDataType : BoundedDbDataType;

        /// <summary>
        /// Gets the column's maximum length as the schema carries it: empty when unbounded, otherwise
        /// <see cref="MaxLength"/>.
        /// </summary>
        public string DbMaxLength => IsUnbounded ? string.Empty : MaxLength.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
