namespace Bam.Data
{
    /// <summary>
    /// Declares a vector (embedding) column. Sets <see cref="ColumnAttribute.DbDataType"/> to <c>vector</c>. Vector
    /// columns allow null by default because approximate vector indexes (e.g. pgvector's ivfflat) skip null vectors
    /// rather than failing on them. <see cref="Dimensions"/> is the authoritative, typed surface;
    /// <see cref="ColumnAttribute.MaxLength"/> is an implementation detail of DDL rendering.
    /// <para>
    /// <b>Fixed width</b>, <c>[VectorColumn(1536)]</c>: <see cref="Dimensions"/> is mirrored into <c>MaxLength</c>, which
    /// the schema writer renders as the type's parameter (<c>vector(1536)</c>). Supported by the PostgreSQL (pgvector)
    /// provider; other providers fail fast at DDL time.
    /// </para>
    /// <para>
    /// <b>Open width</b>, <c>[VectorColumn]</c>: <see cref="Dimensions"/> is 0, <see cref="IsOpenWidth"/> is true and
    /// <c>MaxLength</c> is empty. Every value in a database must still have one width, but the database sets it, not the
    /// code, so embeddings from whatever model a host runs fit (bam.data#6). <b>No provider renders an open width yet:</b>
    /// SQLite support lands with bam.data#6, and PostgreSQL's (a bare <c>vector</c>) with bam.data#108. Code that
    /// validates a value's width must check <see cref="IsOpenWidth"/> before comparing against <see cref="Dimensions"/>.
    /// </para>
    /// </summary>
    public class VectorColumnAttribute : ColumnAttribute
    {
        /// <summary>
        /// Declares an open-width vector column: one width per database, set by the data rather than the code
        /// (bam.data#6).
        /// </summary>
        public VectorColumnAttribute()
        {
            this.Dimensions = 0;
            this.DbDataType = "vector";
            this.MaxLength = string.Empty;
            this.AllowNull = true;
        }

        /// <summary>
        /// Declares a vector column of the specified dimension.
        /// </summary>
        /// <param name="dimensions">The number of components each value in this column must have.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="dimensions"/> is less than 1.</exception>
        public VectorColumnAttribute(int dimensions)
        {
            if (dimensions < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(dimensions), "A vector column requires a dimension of at least 1.");
            }
            this.Dimensions = dimensions;
            this.DbDataType = "vector";
            this.MaxLength = dimensions.ToString();
            this.AllowNull = true;
        }

        /// <summary>
        /// Gets the number of components each value in this column must have, or 0 for an open-width column.
        /// </summary>
        public int Dimensions { get; }

        /// <summary>
        /// True when the column declares no width, so the database decides it (<see cref="Dimensions"/> is 0).
        /// </summary>
        public bool IsOpenWidth => Dimensions == 0;
    }
}
