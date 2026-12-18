namespace Bam.Data
{
    /// <summary>
    /// Declares a vector (embedding) column of a fixed dimension. Sets <see cref="ColumnAttribute.DbDataType"/>
    /// to <c>vector</c> and mirrors <see cref="Dimensions"/> into <see cref="ColumnAttribute.MaxLength"/>,
    /// which the schema writer renders as the type's parameter (e.g. <c>vector(1536)</c>).
    /// <see cref="Dimensions"/> is the authoritative, typed surface; <c>MaxLength</c> is an implementation
    /// detail of DDL rendering. Vector columns allow null by default because approximate vector indexes
    /// (e.g. pgvector's ivfflat) skip null vectors rather than failing on them.
    /// Currently supported by the PostgreSQL (pgvector) provider only; other providers fail fast at DDL time.
    /// <para>
    /// The parameterless form declares an <em>open-width</em> column (<see cref="Dimensions"/> is 0): every value in a
    /// database must have the same width, but that width is set by the database, not the code, so embeddings from
    /// whatever model a host runs fit (bam.data#6). <see cref="ColumnAttribute.MaxLength"/> is then empty, and the
    /// column renders as a bare <c>vector</c>.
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
